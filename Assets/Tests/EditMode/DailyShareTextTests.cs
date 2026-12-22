using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Model.Stats;
using NUnit.Framework;
using R3;
using Service.DailyService;
using Service.GameService;
using Service.LocalizationService;
using UnityEditor;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Tests.EditMode
{
    /// <summary>The Daily Challenge share text, built from the project's own Share tables in each locale.</summary>
    [TestFixture]
    public class DailyShareTextTests
    {
        private const string Url = "https://example.com/daily";

        private const string Map =
            "🟩🟨🟨🟨🟧🟥\n" +
            "⬛🟩🟨🟨🟨🟥\n" +
            "⬛⬛🟩🟨🟧🟧\n" +
            "⬛⬛⬛🟩🟩🟧\n" +
            "⬛⬛⬛⬛🟩🟨\n" +
            "⬛⬛⬛⬛⬛🟩";

        /// <summary>The map above counted by colour; the four counts add up to the 21 cards dealt face down.</summary>
        private const string Tally = "🟩 7 · 🟨 8 · 🟧 4 · 🟥 2";

        /// <summary>Formats the Share table of one locale as the game's localization service does.</summary>
        private sealed class ShareTable : ILocalizationService
        {
            private readonly StringTable table;

            public ShareTable(string locale)
            {
                table = AssetDatabase.LoadAssetAtPath<StringTable>($"Assets/Localization/Tables/Share_{locale}.asset");
                Assert.IsNotNull(table, $"no Share table for {locale}");
            }

            public UniTask<string> GetStringAsync(string tableName, string key, params object[] args)
            {
                Assert.AreEqual(DailyShareTextBuilder.Table, tableName);
                var entry = table.GetEntry(key);
                Assert.IsNotNull(entry, $"{key} is missing");
                Assert.IsTrue(entry.IsSmart, $"{key} is not marked smart, so its braces would be shown as they are");
                return UniTask.FromResult(entry.GetLocalizedString(args));
            }

            public UniTask<string> GetStringAsync(LocalizedString entry, params object[] args) => throw new NotSupportedException();
            public UniTask InitializeAsync() => throw new NotSupportedException();
            public Locale CurrentLocale => throw new NotSupportedException();
            public IReadOnlyList<Locale> AvailableLocales => throw new NotSupportedException();
            public Observable<Locale> OnLocaleChanged => throw new NotSupportedException();
            public UniTask SetLocaleAsync(Locale locale) => throw new NotSupportedException();
        }

        /// <summary>Daily #212 won in 9:24 and 100 moves, with the reveals of <see cref="Map"/>.</summary>
        private static DailyRecord Record(int undos, int recycles) => new DailyRecord
        {
            DateKey = DailySeed.DateKey(DailyPuzzle.FirstDay.AddDays(211)),
            Won = true,
            Score = 470,
            MoveCount = 100,
            ElapsedSeconds = 564f,
            Trace = RunTraceDto.From(new RunTrace(new IReadOnlyList<int>[]
            {
                new int[0],
                new[] { 10 },
                new[] { 30, 20 },
                new[] { 40, 30, 5 },
                new[] { 45, 40, 26, 25 },
                new[] { 60, 50, 51, 12, 3 },
                new[] { 101, 76, 75, 70, 33, 1 },
            }, undos, recycles)),
        };

        private static string Build(string locale, DailyRecord record, int streak = 3) =>
            DailyShareTextBuilder.BuildAsync(new ShareTable(locale), record, streak, Url).GetAwaiter().GetResult();

        /// <summary>NUnit's StringAssert compares by culture, which skips emoji and symbols.</summary>
        private static void AssertContains(string expected, string text) =>
            Assert.IsTrue(text.Contains(expected, StringComparison.Ordinal), text);

        [Test]
        public void Korean_ShowsTheNumberTheRunAndTheMap()
        {
            Assert.AreEqual(
                "망루 솔리테어 #212\n" +
                "⏱️ 9:24  👣 100수\n" +
                "↩️ 되돌리기 2  🃏 덱 3바퀴\n\n" +
                Map + "\n" + Tally + "\n\n" +
                "🔥 3일 연속\n" +
                Url + "\n\n#MangruSolitaire",
                Build("ko", Record(undos: 2, recycles: 2)));
        }

        [Test]
        public void English_ShowsTheNumberTheRunAndTheMap()
        {
            Assert.AreEqual(
                "Mangru Solitaire #212\n" +
                "⏱️ 9:24  👣 100 moves\n" +
                "↩️ 2 undos  🃏 3 deck passes\n\n" +
                Map + "\n" + Tally + "\n\n" +
                "🔥 3-day streak\n" +
                Url + "\n\n#MangruSolitaire",
                Build("en", Record(undos: 2, recycles: 2)));
        }

        [TestCase("ko", "↩️ 되돌리기 없음 ✨  🃏 덱 1바퀴")]
        [TestCase("en", "↩️ No undos ✨  🃏 1 deck pass")]
        public void NoUndos_GetTheSparkle(string locale, string line)
        {
            AssertContains(line + "\n", Build(locale, Record(undos: 0, recycles: 0)));
        }

        [Test]
        public void English_OneUndoIsSingular()
        {
            AssertContains("↩️ 1 undo  🃏 2 deck passes\n", Build("en", Record(undos: 1, recycles: 1)));
        }

        [TestCase("ko", "망루 솔리테어 #212\n⏱️ 9:24  👣 100수\n🔥 3일 연속\n")]
        [TestCase("en", "Mangru Solitaire #212\n⏱️ 9:24  👣 100 moves\n🔥 3-day streak\n")]
        public void ADayRecordedBeforeTraces_ShowsNoUndoDeckOrMapLine(string locale, string start)
        {
            var record = Record(undos: 0, recycles: 0);
            record.Trace = null;

            var text = Build(locale, record);

            Assert.IsTrue(text.StartsWith(start, StringComparison.Ordinal), text);
            Assert.IsFalse(text.Contains("↩", StringComparison.Ordinal), text);
            Assert.IsFalse(text.Contains("🟩", StringComparison.Ordinal), text);
            Assert.IsFalse(text.Contains("⬛", StringComparison.Ordinal), text);
        }

        [Test]
        public void TheWholePost_FitsATweet()
        {
            // X counts an emoji as two and any link as 23; the post must leave room under 280.
            foreach (var locale in new[] { "ko", "en" })
            {
                var text = Build(locale, Record(undos: 12, recycles: 9), streak: 365).Replace(Url, new string('x', 23));
                int weighted = 0;
                for (int i = 0; i < text.Length; i += char.IsHighSurrogate(text[i]) ? 2 : 1)
                    weighted += (char.ConvertToUtf32(text, i) >= 0x1100) ? 2 : 1;
                Assert.Less(weighted, 280, locale);
            }
        }
    }
}
