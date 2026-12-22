using System;
using System.Text.RegularExpressions;
using Data.Skin;
using Model.Skin;
using NUnit.Framework;
using Service.SkinService;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    [TestFixture]
    public class SkinServiceTests
    {
        private static readonly SkinId Classic = new SkinId("classic");
        private static readonly SkinId Dark = new SkinId("dark");

        private FakeSkinCatalog catalog;
        private FakeSkinAssetGateway gateway;
        private CardSpriteSetReference classicRef;
        private CardSpriteSetReference darkRef;

        [SetUp]
        public void SetUp()
        {
            classicRef = new CardSpriteSetReference("classic-guid");
            darkRef = new CardSpriteSetReference("dark-guid");
            catalog = new FakeSkinCatalog()
                .Add(new SkinCatalogEntry("classic", "skin.classic", null, classicRef))
                .Add(new SkinCatalogEntry("dark", "skin.dark", null, darkRef));
            gateway = new FakeSkinAssetGateway();
        }

        private SkinService NewService(ISkinPreferenceStore prefs) => new SkinService(catalog, gateway, prefs);

        [Test]
        public void Initialize_DefaultsToClassic_WhenNoPreference()
        {
            var svc = NewService(new InMemorySkinPreferenceStore());
            svc.InitializeAsync().GetAwaiter().GetResult();
            Assert.AreEqual(Classic, svc.CurrentSkinId.CurrentValue);
            Assert.IsNotNull(svc.CurrentSpriteSet.CurrentValue);
        }

        [Test]
        public void Initialize_RestoresSavedSkin()
        {
            var svc = NewService(new InMemorySkinPreferenceStore(Dark));
            svc.InitializeAsync().GetAwaiter().GetResult();
            Assert.AreEqual(Dark, svc.CurrentSkinId.CurrentValue);
        }

        [Test]
        public void Initialize_FallsBackToClassic_WhenSavedSkinMissingFromCatalog()
        {
            var svc = NewService(new InMemorySkinPreferenceStore(new SkinId("ghost")));
            LogAssert.Expect(LogType.Warning, new Regex("not in catalog"));
            svc.InitializeAsync().GetAwaiter().GetResult();
            Assert.AreEqual(Classic, svc.CurrentSkinId.CurrentValue);
        }

        [Test]
        public void Initialize_UsesClassicAndKeepsPreference_WhenSavedSkinFailsToLoad()
        {
            var prefs = new InMemorySkinPreferenceStore(Dark);
            gateway.Failing.Add(darkRef);
            var svc = NewService(prefs);
            LogAssert.Expect(LogType.Warning, new Regex("failed to load"));

            svc.InitializeAsync().GetAwaiter().GetResult();

            Assert.AreEqual(Classic, svc.CurrentSkinId.CurrentValue);
            Assert.IsNotNull(svc.CurrentSpriteSet.CurrentValue);
            Assert.AreEqual(0, prefs.SaveCalls);
            Assert.IsTrue(prefs.TryLoad(out var saved));
            Assert.AreEqual(Dark, saved);
        }

        [Test]
        public void Initialize_Throws_WhenDefaultSkinFailsToLoad()
        {
            gateway.Failing.Add(classicRef);
            var svc = NewService(new InMemorySkinPreferenceStore());

            var ex = Assert.Throws<InvalidOperationException>(() => svc.InitializeAsync().GetAwaiter().GetResult());
            StringAssert.Contains("Simulated load failure", ex.Message);
            Assert.IsNull(svc.CurrentSpriteSet.CurrentValue);
        }

        [Test]
        public void Initialize_Throws_WhenSavedAndDefaultSkinsBothFailToLoad()
        {
            gateway.Failing.Add(darkRef);
            gateway.Failing.Add(classicRef);
            var svc = NewService(new InMemorySkinPreferenceStore(Dark));
            LogAssert.Expect(LogType.Warning, new Regex("failed to load"));

            var ex = Assert.Throws<InvalidOperationException>(() => svc.InitializeAsync().GetAwaiter().GetResult());
            StringAssert.Contains("classic-guid", ex.Message);
        }

        [Test]
        public void SelectSkin_KeepsCurrentSkinAndPreference_WhenLoadFails()
        {
            var prefs = new InMemorySkinPreferenceStore();
            var svc = NewService(prefs);
            svc.InitializeAsync().GetAwaiter().GetResult();
            var classicSet = svc.CurrentSpriteSet.CurrentValue;
            gateway.Failing.Add(darkRef);

            var ex = Assert.Throws<InvalidOperationException>(() => svc.SelectSkinAsync(Dark).GetAwaiter().GetResult());
            StringAssert.Contains("Simulated load failure", ex.Message);

            Assert.AreEqual(Classic, svc.CurrentSkinId.CurrentValue);
            Assert.AreSame(classicSet, svc.CurrentSpriteSet.CurrentValue);
            Assert.AreEqual(0, prefs.SaveCalls);
        }

        [Test]
        public void SelectSkin_UpdatesCurrentSkinAndSpriteSet()
        {
            var svc = NewService(new InMemorySkinPreferenceStore());
            svc.InitializeAsync().GetAwaiter().GetResult();
            var classicSet = svc.CurrentSpriteSet.CurrentValue;

            svc.SelectSkinAsync(Dark).GetAwaiter().GetResult();

            Assert.AreEqual(Dark, svc.CurrentSkinId.CurrentValue);
            Assert.AreNotSame(classicSet, svc.CurrentSpriteSet.CurrentValue);
        }

        [Test]
        public void SelectSkin_ReleasesPreviousReference()
        {
            var svc = NewService(new InMemorySkinPreferenceStore());
            svc.InitializeAsync().GetAwaiter().GetResult();

            svc.SelectSkinAsync(Dark).GetAwaiter().GetResult();

            CollectionAssert.Contains(gateway.Released, classicRef);
        }

        [Test]
        public void SelectSkin_PersistsSelection()
        {
            var prefs = new InMemorySkinPreferenceStore();
            var svc = NewService(prefs);
            svc.InitializeAsync().GetAwaiter().GetResult();

            svc.SelectSkinAsync(Dark).GetAwaiter().GetResult();

            Assert.AreEqual(1, prefs.SaveCalls);
            Assert.IsTrue(prefs.TryLoad(out var saved));
            Assert.AreEqual(Dark, saved);
        }

        [Test]
        public void SelectSkin_PersistsDefault_AfterStartupFallback()
        {
            var prefs = new InMemorySkinPreferenceStore(Dark);
            gateway.Failing.Add(darkRef);
            var svc = NewService(prefs);
            LogAssert.Expect(LogType.Warning, new Regex("failed to load"));
            svc.InitializeAsync().GetAwaiter().GetResult();
            int loadsAfterInit = gateway.LoadCalls;

            svc.SelectSkinAsync(Classic).GetAwaiter().GetResult();

            Assert.AreEqual(Classic, svc.CurrentSkinId.CurrentValue);
            Assert.AreEqual(1, prefs.SaveCalls);
            Assert.IsTrue(prefs.TryLoad(out var saved));
            Assert.AreEqual(Classic, saved);
            Assert.AreEqual(loadsAfterInit, gateway.LoadCalls);
        }

        [Test]
        public void SelectSkin_SameId_IsNoOp()
        {
            var svc = NewService(new InMemorySkinPreferenceStore());
            svc.InitializeAsync().GetAwaiter().GetResult();
            int loadsAfterInit = gateway.LoadCalls;

            svc.SelectSkinAsync(Classic).GetAwaiter().GetResult();

            Assert.AreEqual(loadsAfterInit, gateway.LoadCalls);
            Assert.IsEmpty(gateway.Released);
        }
    }
}
