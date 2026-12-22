using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Gateway.Notification;
using Model.Stats;
using NUnit.Framework;
using R3;
using Service.DailyService;
using Service.LocalizationService;
using Service.StatsService;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Tests.EditMode
{
    /// <summary>The Daily reminder: off until allowed, then a week of evenings kept in step with the stats.</summary>
    [TestFixture]
    public class DailyReminderServiceTests
    {
        private sealed class FakeGateway : INotificationGateway
        {
            public bool Supported = true;
            public bool Grant = true;
            public int PermissionRequests;
            public int Cancels;
            public readonly Dictionary<int, (string title, string body, DateTime fireUtc)> Scheduled = new();

            public bool IsSupported => Supported;

            public UniTask<bool> RequestPermissionAsync()
            {
                PermissionRequests++;
                return UniTask.FromResult(Grant);
            }

            public void Schedule(int id, string title, string body, DateTime fireUtc)
                => Scheduled[id] = (title, body, fireUtc);

            public void CancelAllScheduled()
            {
                Cancels++;
                Scheduled.Clear();
            }
        }

        /// <summary>Formats the project's own UI table of one locale.</summary>
        private sealed class UiTable : ILocalizationService
        {
            private readonly StringTable table;
            public readonly Subject<Locale> LocaleChanged = new();

            public UiTable(string locale)
            {
                table = AssetDatabase.LoadAssetAtPath<StringTable>($"Assets/Localization/Tables/UI_{locale}.asset");
                Assert.IsNotNull(table, $"no UI table for {locale}");
            }

            public UniTask<string> GetStringAsync(string tableName, string key, params object[] args)
            {
                Assert.AreEqual(DailyReminderService.Table, tableName);
                var entry = table.GetEntry(key);
                Assert.IsNotNull(entry, $"{key} is missing");
                return UniTask.FromResult(entry.GetLocalizedString(args));
            }

            public Observable<Locale> OnLocaleChanged => LocaleChanged;
            public UniTask<string> GetStringAsync(LocalizedString entry, params object[] args) => throw new NotSupportedException();
            public UniTask InitializeAsync() => throw new NotSupportedException();
            public Locale CurrentLocale => throw new NotSupportedException();
            public IReadOnlyList<Locale> AvailableLocales => throw new NotSupportedException();
            public UniTask SetLocaleAsync(Locale locale) => throw new NotSupportedException();
        }

        private FakeGateway gateway;
        private DailyStatsService stats;
        private UiTable localization;
        private static readonly string[] PrefKeys = { DailyReminderService.EnabledKey, DailyReminderService.PromptShownKey };
        private readonly Dictionary<string, int> savedPrefs = new();

        [SetUp]
        public void SetUp()
        {
            savedPrefs.Clear();
            foreach (var key in PrefKeys)
            {
                if (PlayerPrefs.HasKey(key)) savedPrefs[key] = PlayerPrefs.GetInt(key);
                PlayerPrefs.DeleteKey(key);
            }

            gateway = new FakeGateway();
            stats = new DailyStatsService(new MockDailyStatsRepository(), new MockAppConfig { DailyStatsHistoryLimit = 30 });
            localization = new UiTable("en");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var key in PrefKeys)
            {
                if (savedPrefs.TryGetValue(key, out int value)) PlayerPrefs.SetInt(key, value);
                else PlayerPrefs.DeleteKey(key);
            }
        }

        private DailyReminderService Create() => new DailyReminderService(gateway, stats, localization);

        private static bool Run(UniTask<bool> task) => task.GetAwaiter().GetResult();

        [Test]
        public void OffByDefault_SchedulesNothing()
        {
            using var service = Create();
            Run(stats.LoadAsync().ContinueWith(() => true));

            Assert.IsFalse(service.IsEnabled);
            Assert.AreEqual(0, gateway.Scheduled.Count);
            Assert.AreEqual(0, gateway.PermissionRequests, "permission is asked only when the player turns it on");
        }

        [Test]
        public void Enable_Granted_SchedulesAWeekOfEvenings()
        {
            using var service = Create();

            Assert.IsTrue(Run(service.EnableAsync()));

            Assert.IsTrue(service.IsEnabled);
            Assert.AreEqual(DailyReminderPlanner.DaysAhead, gateway.Scheduled.Count);
            foreach (var (title, body, fireUtc) in gateway.Scheduled.Values)
            {
                Assert.AreEqual("Mangru Solitaire", title);
                StringAssert.StartsWith("Today's deal #", body);
                StringAssert.DoesNotContain("{", body);
                Assert.Greater(fireUtc, DateTime.UtcNow);
            }
        }

        [Test]
        public void Enable_Refused_StaysOff()
        {
            gateway.Grant = false;
            using var service = Create();

            Assert.IsFalse(Run(service.EnableAsync()));

            Assert.IsFalse(service.IsEnabled);
            Assert.AreEqual(0, gateway.Scheduled.Count);
        }

        [Test]
        public void Unsupported_NeverAsksOrEnables()
        {
            gateway.Supported = false;
            PlayerPrefs.SetInt(DailyReminderService.EnabledKey, 1);
            using var service = Create();

            Assert.IsFalse(service.IsSupported);
            Assert.IsFalse(service.IsEnabled);
            Assert.IsFalse(Run(service.EnableAsync()));
            Assert.AreEqual(0, gateway.PermissionRequests);
        }

        [Test]
        public void EnabledChoice_IsRemembered_AndScheduledWhenStatsLoad()
        {
            using (var first = Create()) Run(first.EnableAsync());
            gateway.Scheduled.Clear();
            stats = new DailyStatsService(new MockDailyStatsRepository(), new MockAppConfig { DailyStatsHistoryLimit = 30 });

            using var second = Create();
            Assert.IsTrue(second.IsEnabled);
            Assert.AreEqual(0, gateway.Scheduled.Count, "nothing is planned before the stats are known");

            Run(stats.LoadAsync().ContinueWith(() => true));
            Assert.AreEqual(DailyReminderPlanner.DaysAhead, gateway.Scheduled.Count);
        }

        [Test]
        public void ClearingTodaysDeal_DropsTodaysReminder_AndTomorrowNamesTheStreak()
        {
            using var service = Create();
            Run(service.EnableAsync());
            var now = DateTime.UtcNow;

            Run(stats.RecordResultAsync(now, won: true, new SessionStats()).ContinueWith(() => true));

            Assert.AreEqual(DailyReminderPlanner.DaysAhead, gateway.Scheduled.Count);
            foreach (var (_, _, fireUtc) in gateway.Scheduled.Values)
            {
                Assert.Greater(fireUtc.Date, now.Date, "today's deal is cleared, so no reminder falls on its UTC day");
            }
            StringAssert.Contains("1-day streak", gateway.Scheduled[1].body);
            StringAssert.DoesNotContain("streak", gateway.Scheduled[2].body);
        }

        [Test]
        public void Disable_CancelsEverything_AndStaysOff()
        {
            using var service = Create();
            Run(service.EnableAsync());

            service.Disable();
            Run(stats.RecordResultAsync(DateTime.UtcNow, won: true, new SessionStats()).ContinueWith(() => true));

            Assert.IsFalse(service.IsEnabled);
            Assert.AreEqual(0, gateway.Scheduled.Count);
            Assert.AreEqual(0, PlayerPrefs.GetInt(DailyReminderService.EnabledKey, 0));
        }

        [Test]
        public void LanguageChange_SchedulesTheTextAgain()
        {
            using var service = Create();
            Run(service.EnableAsync());
            int cancelsBefore = gateway.Cancels;

            localization.LocaleChanged.OnNext(null);

            Assert.Greater(gateway.Cancels, cancelsBefore);
            Assert.AreEqual(DailyReminderPlanner.DaysAhead, gateway.Scheduled.Count);
        }

        [Test]
        public void Prompt_IsOwedOnce_WhileTheReminderIsOff()
        {
            using var service = Create();
            Assert.IsTrue(service.ShouldOfferPrompt);

            service.MarkPromptShown();

            Assert.IsFalse(service.ShouldOfferPrompt);
            using var later = Create();
            Assert.IsFalse(later.ShouldOfferPrompt, "the prompt is remembered as shown");
        }

        [Test]
        public void Prompt_IsNotOwed_WhenAlreadyOnOrUnsupported()
        {
            using (var service = Create())
            {
                Run(service.EnableAsync());
                Assert.IsFalse(service.ShouldOfferPrompt);
                service.Disable();
                Assert.IsTrue(service.ShouldOfferPrompt, "turned off again and never prompted");
            }

            gateway.Supported = false;
            using var unsupported = Create();
            Assert.IsFalse(unsupported.ShouldOfferPrompt);
        }

        [Test]
        public void StreakLine_CarriesTheFireOnlyInTheNotification()
        {
            using var service = Create();
            Run(service.EnableAsync());
            Run(stats.RecordResultAsync(DateTime.UtcNow, won: true, new SessionStats()).ContinueWith(() => true));

            StringAssert.Contains("\n\uD83D\uDD25 Keep your 1-day streak going", gateway.Scheduled[1].body);
            var text = DailyReminderService.TextAsync(localization, new Model.Daily.DailyReminder(DateTime.UtcNow, 5, 3))
                .GetAwaiter().GetResult();
            Assert.AreEqual("Keep your 3-day streak going", text.streak, "the in-game preview font has no emoji");
            Assert.AreEqual("Today's deal #5 is waiting", text.body);
        }

        [Test]
        public void Korean_HasEveryReminderString()
        {
            localization = new UiTable("ko");
            using var service = Create();
            Run(service.EnableAsync());
            Run(stats.RecordResultAsync(DateTime.UtcNow, won: true, new SessionStats()).ContinueWith(() => true));

            Assert.AreEqual("망루 솔리테어", gateway.Scheduled[1].title);
            StringAssert.Contains("1일 연속", gateway.Scheduled[1].body);
        }
    }
}
