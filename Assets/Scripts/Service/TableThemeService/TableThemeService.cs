using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Data.Table;
using Gateway.Table;
using Model.Table;
using R3;
using UnityEngine;

namespace Service.TableThemeService
{
    public class TableThemeService : ITableThemeService, IDisposable
    {
        public static readonly TableThemeId DefaultThemeId = new TableThemeId("felt-green");

        private readonly ITableThemeCatalog catalog;
        private readonly ITableThemeAssetGateway gateway;
        private readonly ITableThemePreferenceStore preferences;

        private readonly ReactiveProperty<TableThemeId> currentThemeId = new(default);
        private readonly ReactiveProperty<TableThemeAsset> currentTheme = new(null);
        private TableThemeAssetReference currentReference;

        // Serializes ApplyThemeAsync so rapid taps run FIFO instead of racing — without this,
        // out-of-order completions can leave id/reference/asset mismatched and release the
        // wrong AssetReference.
        private readonly SemaphoreSlim applyGate = new SemaphoreSlim(1, 1);

        public TableThemeService(ITableThemeCatalog catalog, ITableThemeAssetGateway gateway, ITableThemePreferenceStore preferences)
        {
            this.catalog = catalog;
            this.gateway = gateway;
            this.preferences = preferences;
        }

        public IReadOnlyList<TableThemeInfo> AvailableThemes => catalog.Themes;
        public ReadOnlyReactiveProperty<TableThemeId> CurrentThemeId => currentThemeId;
        public ReadOnlyReactiveProperty<TableThemeAsset> CurrentTheme => currentTheme;

        public async UniTask InitializeAsync()
        {
            var initialId = ResolveInitialThemeId();
            if (initialId.Equals(DefaultThemeId))
            {
                await ApplyThemeAsync(DefaultThemeId, persist: false);
                return;
            }

            try
            {
                await ApplyThemeAsync(initialId, persist: false);
            }
            catch (Exception e)
            {
                // Startup boundary: a saved remote theme whose bundle isn't cached can't load on an
                // offline cold start, and a null theme leaves the table without a backdrop. Show the
                // bundled default but keep the saved preference so the next online launch restores it.
                // A failing default is a build bug and propagates.
                Debug.LogWarning($"[TableThemeService] Saved theme '{initialId}' failed to load — using default '{DefaultThemeId}'. {e.Message}");
                await ApplyThemeAsync(DefaultThemeId, persist: false);
            }
        }

        public async UniTask SelectThemeAsync(TableThemeId id)
        {
            if (IsApplied(id) && IsPersisted(id))
                return;
            await ApplyThemeAsync(id, persist: true);
        }

        private bool IsApplied(TableThemeId id) => id.Equals(currentThemeId.Value) && currentTheme.Value != null;

        private bool IsPersisted(TableThemeId id) => preferences.TryLoad(out var saved) && saved.Equals(id);

        private TableThemeId ResolveInitialThemeId()
        {
            if (!preferences.TryLoad(out var saved))
                return DefaultThemeId;
            if (catalog.Contains(saved))
                return saved;

            // Persisted user state is a system boundary: a previously-selected theme may have been
            // removed from the catalog. Validating it here and defaulting is boundary input handling,
            // NOT a failover that masks a code bug.
            Debug.LogWarning($"[TableThemeService] Saved theme '{saved}' not in catalog — using default '{DefaultThemeId}'.");
            return DefaultThemeId;
        }

        private async UniTask ApplyThemeAsync(TableThemeId id, bool persist)
        {
            await applyGate.WaitAsync();
            try
            {
                // Re-check INSIDE the gate: an earlier queued call may have already applied this id.
                // After a startup fallback the applied theme can differ from the saved one, so an
                // explicit pick of the applied theme still has to be persisted — without reloading.
                if (persist && IsApplied(id))
                {
                    if (!IsPersisted(id))
                        preferences.Save(id);
                    return;
                }

                if (!catalog.TryGet(id, out var entry))
                    throw new KeyNotFoundException($"[TableThemeService] Theme id '{id}' not found in catalog.");

                // Load the new theme BEFORE releasing the old one to avoid a blank frame.
                var newTheme = await gateway.LoadAsync(entry.AssetRef);
                if (newTheme == null)
                    throw new InvalidOperationException(
                        $"[TableThemeService] Gateway returned null TableThemeAsset for theme '{id}' — likely a failed/incomplete Addressables load.");

                var previousReference = currentReference;
                currentReference = entry.AssetRef;
                if (previousReference != null && previousReference != entry.AssetRef)
                    gateway.Release(previousReference);

                currentTheme.Value = newTheme;
                currentThemeId.Value = id;

                if (persist)
                    preferences.Save(id);
            }
            finally
            {
                // App teardown can dispose applyGate while an apply is mid-await; guard the release
                // so the finally doesn't throw on an already-disposed semaphore.
                try { applyGate.Release(); }
                catch (ObjectDisposedException) { }
            }
        }

        public void Dispose()
        {
            if (currentReference != null)
                gateway.Release(currentReference);
            currentThemeId.Dispose();
            currentTheme.Dispose();
            applyGate.Dispose();
        }
    }
}
