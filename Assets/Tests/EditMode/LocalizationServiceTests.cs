using System.Linq;
using NUnit.Framework;
using Service.LocalizationService;
using UnityEngine;
using UnityEngine.Localization;

namespace Tests.EditMode
{
    /// <summary>EditMode-safe tests — only the pure parts that don't spin up LocalizationSettings.</summary>
    [TestFixture]
    public class LocalizationServiceTests
    {
        [Test]
        public void PlayerLocales_LeaveOutThePseudoLocale()
        {
            var locales = new[] { "en", "ko", LocalizationService.PseudoLocaleCode }.Select(Locale.CreateLocale).ToList();
            try
            {
                var offered = LocalizationService.PlayerLocales(locales).Select(l => l.Identifier.Code).ToList();

                CollectionAssert.AreEqual(new[] { "en", "ko" }, offered);
            }
            finally
            {
                locales.ForEach(Object.DestroyImmediate);
            }
        }

        [Test]
        public void PlayerLocales_AreEmpty_WhenNothingIsLoaded()
            => Assert.IsEmpty(LocalizationService.PlayerLocales(null));

        [Test]
        public void MapSystemLanguage_MapsKorean()
            => Assert.AreEqual("ko", LocalizationService.MapSystemLanguage(SystemLanguage.Korean));

        [Test]
        public void MapSystemLanguage_MapsJapanese()
            => Assert.AreEqual("ja", LocalizationService.MapSystemLanguage(SystemLanguage.Japanese));

        [Test]
        public void MapSystemLanguage_MapsChineseSimplified()
            => Assert.AreEqual("zh-Hans", LocalizationService.MapSystemLanguage(SystemLanguage.ChineseSimplified));

        [Test]
        public void MapSystemLanguage_MapsChineseTraditional()
            => Assert.AreEqual("zh-Hant", LocalizationService.MapSystemLanguage(SystemLanguage.ChineseTraditional));

        [Test]
        public void MapSystemLanguage_FallsBackToEnglish()
        {
            Assert.AreEqual("en", LocalizationService.MapSystemLanguage(SystemLanguage.English));
            Assert.AreEqual("en", LocalizationService.MapSystemLanguage(SystemLanguage.Unknown));
            Assert.AreEqual("en", LocalizationService.MapSystemLanguage(SystemLanguage.Vietnamese));
            Assert.AreEqual("en", LocalizationService.MapSystemLanguage(SystemLanguage.Arabic));
        }

        [Test]
        public void PlayerPrefsRoundTrip()
        {
            PlayerPrefs.DeleteKey(LocalizationService.PlayerPrefsLocaleKey);
            Assert.IsEmpty(PlayerPrefs.GetString(LocalizationService.PlayerPrefsLocaleKey, string.Empty));

            PlayerPrefs.SetString(LocalizationService.PlayerPrefsLocaleKey, "ko");
            Assert.AreEqual("ko", PlayerPrefs.GetString(LocalizationService.PlayerPrefsLocaleKey, string.Empty));

            PlayerPrefs.DeleteKey(LocalizationService.PlayerPrefsLocaleKey);
        }
    }
}
