using System;
using Cysharp.Threading.Tasks;
using Gateway.Notification;
using Model.Daily;
using Model.Stats;
using R3;
using Service.LocalizationService;
using Service.StatsService;
using UnityEngine;

namespace Service.DailyService
{
    public sealed class DailyReminderService : IDailyReminderService, IDisposable
    {
        public const string Table = "UI";
        public const string TitleKey = "reminder.title";
        public const string BodyKey = "reminder.body";
        public const string StreakKey = "reminder.streak";
        public const string ToastOnKey = "toast.reminder.on";
        public const string ToastDeniedKey = "toast.reminder.denied";

        public const string EnabledKey = "daily.reminder.enabled";
        public const string PromptShownKey = "daily.reminder.prompted";

        // The fire is added here, not in the table: the in-game preview of the same lines uses a font without emoji.
        private const string StreakPrefix = "\uD83D\uDD25 ";

        private readonly INotificationGateway gateway;
        private readonly IDailyStatsService dailyStats;
        private readonly ILocalizationService localization;
        private readonly Subject<bool> onEnabledChanged = new();
        private readonly CompositeDisposable disposable = new();

        private bool enabled;
        private int rescheduleVersion;
        private UniTaskCompletionSource<bool> pendingEnable;

        public DailyReminderService(INotificationGateway gateway, IDailyStatsService dailyStats,
            ILocalizationService localization)
        {
            this.gateway = gateway;
            this.dailyStats = dailyStats;
            this.localization = localization;
            enabled = gateway.IsSupported && (PlayerPrefs.GetInt(EnabledKey, 0) == 1);

            // Stats emit once when loaded and again on every recorded result, so the plan never names a cleared
            // day; the text is fixed when scheduled, so a language change schedules it again.
            dailyStats.OnStatsChanged.Subscribe(_ => RescheduleAsync().Forget()).AddTo(disposable);
            localization.OnLocaleChanged.Subscribe(_ => RescheduleAsync().Forget()).AddTo(disposable);
        }

        public bool IsSupported => gateway.IsSupported;
        public bool IsEnabled => enabled;
        public Observable<bool> OnEnabledChanged => onEnabledChanged;

        public bool ShouldOfferPrompt
            => gateway.IsSupported && !enabled && (PlayerPrefs.GetInt(PromptShownKey, 0) == 0);

        public void MarkPromptShown() => PlayerPrefs.SetInt(PromptShownKey, 1);

        /// <summary>The words of one reminder in the current language.</summary>
        /// <returns>The streak line is null when the reminder has no streak to keep.</returns>
        public static async UniTask<(string title, string body, string streak)> TextAsync(
            ILocalizationService localization, DailyReminder reminder)
        {
            string title = await localization.GetStringAsync(Table, TitleKey);
            string body = await localization.GetStringAsync(Table, BodyKey, reminder.PuzzleNumber);
            string streak = (reminder.StreakAtRisk > 0)
                ? await localization.GetStringAsync(Table, StreakKey, reminder.StreakAtRisk)
                : null;
            return (title, body, streak);
        }

        public async UniTask<bool> EnableAsync()
        {
            if (!gateway.IsSupported) return false;
            if (enabled) return true;
            // A second tap while the system dialog is open waits for the same answer instead of asking again.
            if (pendingEnable != null) return await pendingEnable.Task;

            pendingEnable = new UniTaskCompletionSource<bool>();
            bool granted = false;
            try
            {
                granted = await gateway.RequestPermissionAsync();
                if (granted)
                {
                    SetEnabled(true);
                    await dailyStats.LoadAsync();
                    await RescheduleAsync();
                }
                return granted;
            }
            finally
            {
                var pending = pendingEnable;
                pendingEnable = null;
                pending.TrySetResult(granted);
            }
        }

        public void Disable()
        {
            if (!enabled) return;
            SetEnabled(false);
            rescheduleVersion++;
            gateway.CancelAllScheduled();
        }

        private void SetEnabled(bool value)
        {
            enabled = value;
            PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
            onEnabledChanged.OnNext(value);
        }

        private async UniTask RescheduleAsync()
        {
            if (!enabled) return;
            int version = ++rescheduleVersion;
            try
            {
                DailyStats stats = dailyStats.Stats;
                var now = DateTime.UtcNow;
                var plan = DailyReminderPlanner.Plan(now, TimeZoneInfo.Local.GetUtcOffset(now),
                    stats.LastCompletedDateKey, stats.CurrentStreak);

                string title = null;
                var bodies = new string[plan.Count];
                for (int i = 0; i < plan.Count; i++)
                {
                    var text = await TextAsync(localization, plan[i]);
                    title = text.title;
                    bodies[i] = (text.streak == null) ? text.body : (text.body + "\n" + StreakPrefix + text.streak);
                }

                // A newer call (or Disable) started while the strings loaded: its plan wins.
                if ((version != rescheduleVersion) || !enabled) return;

                gateway.CancelAllScheduled();
                for (int i = 0; i < plan.Count; i++)
                {
                    gateway.Schedule(i + 1, title, bodies[i], plan[i].FireUtc);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public void Dispose()
        {
            disposable.Dispose();
            onEnabledChanged.Dispose();
        }
    }
}
