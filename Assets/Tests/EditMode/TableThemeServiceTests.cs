using System;
using System.Text.RegularExpressions;
using Data.Table;
using Model.Table;
using NUnit.Framework;
using Service.TableThemeService;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    [TestFixture]
    public class TableThemeServiceTests
    {
        private static readonly TableThemeId Green = new TableThemeId("felt-green");
        private static readonly TableThemeId Shader = new TableThemeId("felt-green-shader");

        private FakeTableThemeCatalog catalog;
        private FakeTableThemeAssetGateway gateway;
        private TableThemeAssetReference greenRef;
        private TableThemeAssetReference shaderRef;

        [SetUp]
        public void SetUp()
        {
            greenRef = new TableThemeAssetReference("felt-green-guid");
            shaderRef = new TableThemeAssetReference("felt-green-shader-guid");
            catalog = new FakeTableThemeCatalog()
                .Add(new TableThemeCatalogEntry("felt-green", "table.felt-green", null, greenRef))
                .Add(new TableThemeCatalogEntry("felt-green-shader", "table.felt-green-shader", null, shaderRef));
            gateway = new FakeTableThemeAssetGateway();
        }

        private TableThemeService NewService(ITableThemePreferenceStore prefs) => new TableThemeService(catalog, gateway, prefs);

        [Test]
        public void Initialize_DefaultsToGreen_WhenNoPreference()
        {
            var svc = NewService(new InMemoryTableThemePreferenceStore());
            svc.InitializeAsync().GetAwaiter().GetResult();
            Assert.AreEqual(Green, svc.CurrentThemeId.CurrentValue);
            Assert.IsNotNull(svc.CurrentTheme.CurrentValue);
        }

        [Test]
        public void Initialize_RestoresSavedTheme()
        {
            var svc = NewService(new InMemoryTableThemePreferenceStore(Shader));
            svc.InitializeAsync().GetAwaiter().GetResult();
            Assert.AreEqual(Shader, svc.CurrentThemeId.CurrentValue);
        }

        [Test]
        public void Initialize_FallsBackToGreen_WhenSavedThemeMissingFromCatalog()
        {
            var svc = NewService(new InMemoryTableThemePreferenceStore(new TableThemeId("ghost")));
            LogAssert.Expect(LogType.Warning, new Regex("not in catalog"));
            svc.InitializeAsync().GetAwaiter().GetResult();
            Assert.AreEqual(Green, svc.CurrentThemeId.CurrentValue);
        }

        [Test]
        public void Initialize_UsesGreenAndKeepsPreference_WhenSavedThemeFailsToLoad()
        {
            var prefs = new InMemoryTableThemePreferenceStore(Shader);
            gateway.Failing.Add(shaderRef);
            var svc = NewService(prefs);
            LogAssert.Expect(LogType.Warning, new Regex("failed to load"));

            svc.InitializeAsync().GetAwaiter().GetResult();

            Assert.AreEqual(Green, svc.CurrentThemeId.CurrentValue);
            Assert.IsNotNull(svc.CurrentTheme.CurrentValue);
            Assert.AreEqual(0, prefs.SaveCalls);
            Assert.IsTrue(prefs.TryLoad(out var saved));
            Assert.AreEqual(Shader, saved);
        }

        [Test]
        public void Initialize_Throws_WhenDefaultThemeFailsToLoad()
        {
            gateway.Failing.Add(greenRef);
            var svc = NewService(new InMemoryTableThemePreferenceStore());

            var ex = Assert.Throws<InvalidOperationException>(() => svc.InitializeAsync().GetAwaiter().GetResult());
            StringAssert.Contains("Simulated load failure", ex.Message);
            Assert.IsNull(svc.CurrentTheme.CurrentValue);
        }

        [Test]
        public void Initialize_Throws_WhenSavedAndDefaultThemesBothFailToLoad()
        {
            gateway.Failing.Add(shaderRef);
            gateway.Failing.Add(greenRef);
            var svc = NewService(new InMemoryTableThemePreferenceStore(Shader));
            LogAssert.Expect(LogType.Warning, new Regex("failed to load"));

            var ex = Assert.Throws<InvalidOperationException>(() => svc.InitializeAsync().GetAwaiter().GetResult());
            StringAssert.Contains("felt-green-guid", ex.Message);
        }

        [Test]
        public void SelectTheme_KeepsCurrentThemeAndPreference_WhenLoadFails()
        {
            var prefs = new InMemoryTableThemePreferenceStore();
            var svc = NewService(prefs);
            svc.InitializeAsync().GetAwaiter().GetResult();
            var greenAsset = svc.CurrentTheme.CurrentValue;
            gateway.Failing.Add(shaderRef);

            var ex = Assert.Throws<InvalidOperationException>(() => svc.SelectThemeAsync(Shader).GetAwaiter().GetResult());
            StringAssert.Contains("Simulated load failure", ex.Message);

            Assert.AreEqual(Green, svc.CurrentThemeId.CurrentValue);
            Assert.AreSame(greenAsset, svc.CurrentTheme.CurrentValue);
            Assert.AreEqual(0, prefs.SaveCalls);
        }

        [Test]
        public void SelectTheme_UpdatesCurrentThemeAndAsset()
        {
            var svc = NewService(new InMemoryTableThemePreferenceStore());
            svc.InitializeAsync().GetAwaiter().GetResult();
            var greenAsset = svc.CurrentTheme.CurrentValue;

            svc.SelectThemeAsync(Shader).GetAwaiter().GetResult();

            Assert.AreEqual(Shader, svc.CurrentThemeId.CurrentValue);
            Assert.AreNotSame(greenAsset, svc.CurrentTheme.CurrentValue);
        }

        [Test]
        public void SelectTheme_ReleasesPreviousReference()
        {
            var svc = NewService(new InMemoryTableThemePreferenceStore());
            svc.InitializeAsync().GetAwaiter().GetResult();

            svc.SelectThemeAsync(Shader).GetAwaiter().GetResult();

            CollectionAssert.Contains(gateway.Released, greenRef);
        }

        [Test]
        public void SelectTheme_PersistsSelection()
        {
            var prefs = new InMemoryTableThemePreferenceStore();
            var svc = NewService(prefs);
            svc.InitializeAsync().GetAwaiter().GetResult();

            svc.SelectThemeAsync(Shader).GetAwaiter().GetResult();

            Assert.AreEqual(1, prefs.SaveCalls);
            Assert.IsTrue(prefs.TryLoad(out var saved));
            Assert.AreEqual(Shader, saved);
        }

        [Test]
        public void SelectTheme_SameId_IsNoOp()
        {
            var svc = NewService(new InMemoryTableThemePreferenceStore());
            svc.InitializeAsync().GetAwaiter().GetResult();
            int loadsAfterInit = gateway.LoadCalls;

            svc.SelectThemeAsync(Green).GetAwaiter().GetResult();

            Assert.AreEqual(loadsAfterInit, gateway.LoadCalls);
            Assert.IsEmpty(gateway.Released);
        }

        [Test]
        public void SelectTheme_PersistsDefault_AfterStartupFallback()
        {
            var prefs = new InMemoryTableThemePreferenceStore(Shader);
            gateway.Failing.Add(shaderRef);
            var svc = NewService(prefs);
            LogAssert.Expect(LogType.Warning, new Regex("failed to load"));
            svc.InitializeAsync().GetAwaiter().GetResult();
            int loadsAfterInit = gateway.LoadCalls;

            svc.SelectThemeAsync(Green).GetAwaiter().GetResult();

            Assert.AreEqual(Green, svc.CurrentThemeId.CurrentValue);
            Assert.AreEqual(1, prefs.SaveCalls);
            Assert.IsTrue(prefs.TryLoad(out var saved));
            Assert.AreEqual(Green, saved);
            Assert.AreEqual(loadsAfterInit, gateway.LoadCalls);
        }

        [Test]
        public void SelectTheme_RapidSelections_EndOnLastRequested()
        {
            var prefs = new InMemoryTableThemePreferenceStore();
            var svc = NewService(prefs);
            svc.InitializeAsync().GetAwaiter().GetResult();

            var toShader = svc.SelectThemeAsync(Shader);
            var toGreen = svc.SelectThemeAsync(Green);
            toShader.GetAwaiter().GetResult();
            toGreen.GetAwaiter().GetResult();

            Assert.AreEqual(Green, svc.CurrentThemeId.CurrentValue);
            Assert.IsTrue(prefs.TryLoad(out var saved));
            Assert.AreEqual(Green, saved);
        }
    }
}
