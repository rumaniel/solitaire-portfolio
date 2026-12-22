using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Model.Game;
using NUnit.Framework;
using R3;
using Service.LocalizationService;
using Service.ShareService;
using UnityEditor;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Tests.EditMode
{
    /// <summary>The challenge share text of a won normal game, built from the project's own Share and UI tables.</summary>
    [TestFixture]
    public class ChallengeShareTextTests
    {
        private const string BaseUrl = "https://www.mangru.dev/deeplink/solitaire/play/";
        private const string Code = "KL3-1A2B3C4D";

        /// <summary>Formats the tables of one locale as the game's localization service does.</summary>
        private sealed class Tables : ILocalizationService
        {
            private readonly string locale;

            public Tables(string locale) => this.locale = locale;

            public UniTask<string> GetStringAsync(string tableName, string key, params object[] args)
            {
                var table = AssetDatabase.LoadAssetAtPath<StringTable>($"Assets/Localization/Tables/{tableName}_{locale}.asset");
                Assert.IsNotNull(table, $"no {tableName} table for {locale}");
                var entry = table.GetEntry(key);
                Assert.IsNotNull(entry, $"{key} is missing");
                if (tableName == "Share")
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

        private static string Build(string locale, GameType type, int variant, int? undos) =>
            ChallengeShareTextBuilder.BuildAsync(new Tables(locale), type, variant, 400f, 142, undos, Code, BaseUrl)
                .GetAwaiter().GetResult();

        [Test]
        public void Build_Klondike3_Ko()
        {
            Assert.AreEqual(
                "망루 솔리테어 · 클론다이크 드로 3\n⏱️ 6:40  👣 142수  ↩️ 2\n이 판, 깰 수 있어?\n" +
                "🔗 https://www.mangru.dev/deeplink/solitaire/play/?c=KL3-1A2B3C4D\n코드 KL3-1A2B3C4D\n\n#MangruSolitaire",
                Build("ko", GameType.Klondike, 3, 2));
        }

        [Test]
        public void Build_ZeroUndos_En()
        {
            var text = Build("en", GameType.Klondike, 3, 0);
            Assert.IsTrue(text.Contains("  ↩️ No undos ✨\n", StringComparison.Ordinal), text);
        }

        [Test]
        public void Build_BoardGame_NoUndoSegment()
        {
            var text = Build("ko", GameType.Pyramid, 1, null);
            Assert.AreEqual("⏱️ 6:40  👣 142수", text.Split('\n')[1]);
        }

        [TestCase("ko", GameType.Klondike, 1)]
        [TestCase("ko", GameType.Klondike, 3)]
        [TestCase("ko", GameType.Easthaven, 1)]
        [TestCase("ko", GameType.Spider, 1)]
        [TestCase("ko", GameType.Pyramid, 1)]
        [TestCase("ko", GameType.TriPeaks, 1)]
        [TestCase("en", GameType.Klondike, 1)]
        [TestCase("en", GameType.Klondike, 3)]
        [TestCase("en", GameType.Easthaven, 1)]
        [TestCase("en", GameType.Spider, 1)]
        [TestCase("en", GameType.Pyramid, 1)]
        [TestCase("en", GameType.TriPeaks, 1)]
        public void GameName_HasNoNewline(string locale, GameType type, int variant)
        {
            var lines = Build(locale, type, variant, 0).Split('\n');
            Assert.IsTrue(lines[0].StartsWith("망루 솔리테어 · ") || lines[0].StartsWith("Mangru Solitaire · "), lines[0]);
            Assert.IsTrue(lines[1].StartsWith("⏱️"), lines[1]);
        }

        [Test]
        public void CanShare_NullSeed_False()
        {
            Assert.IsFalse(ChallengeShareTextBuilder.CanShare(null));
            Assert.IsTrue(ChallengeShareTextBuilder.CanShare(0));
        }

        [Test]
        public void Link_AppendsTheCode()
        {
            Assert.AreEqual(BaseUrl + "?c=" + Code, ChallengeShareTextBuilder.Link(BaseUrl, Code));
        }
    }
}
