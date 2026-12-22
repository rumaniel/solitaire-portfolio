using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Data.Card;
using Data.Skin;
using Gateway.Skin;
using Model.Skin;
using R3;
using UnityEngine;

namespace Service.SkinService
{
    public class SkinService : ISkinService, IDisposable
    {
        public static readonly SkinId DefaultSkinId = new SkinId("classic");

        private readonly ISkinCatalog catalog;
        private readonly ISkinAssetGateway gateway;
        private readonly ISkinPreferenceStore preferences;

        private readonly ReactiveProperty<SkinId> currentSkinId = new(default);
        private readonly ReactiveProperty<CardSpriteSet> currentSpriteSet = new(null);
        private CardSpriteSetReference currentReference;

        // Serializes ApplySkinAsync so rapid taps run FIFO instead of racing — without this,
        // out-of-order completions can leave currentSkinId/Reference/SpriteSet mismatched and
        // release the wrong AssetReference.
        private readonly SemaphoreSlim applyGate = new SemaphoreSlim(1, 1);

        public SkinService(ISkinCatalog catalog, ISkinAssetGateway gateway, ISkinPreferenceStore preferences)
        {
            this.catalog = catalog;
            this.gateway = gateway;
            this.preferences = preferences;
        }

        public IReadOnlyList<SkinInfo> AvailableSkins => catalog.Skins;
        public ReadOnlyReactiveProperty<SkinId> CurrentSkinId => currentSkinId;
        public ReadOnlyReactiveProperty<CardSpriteSet> CurrentSpriteSet => currentSpriteSet;

        public async UniTask InitializeAsync()
        {
            var initialId = ResolveInitialSkinId();
            if (initialId.Equals(DefaultSkinId))
            {
                await ApplySkinAsync(DefaultSkinId, persist: false);
                return;
            }

            try
            {
                await ApplySkinAsync(initialId, persist: false);
            }
            catch (Exception e)
            {
                // Startup boundary: a saved remote skin whose bundle isn't cached can't load on an
                // offline cold start, and a null sprite set leaves every card showing the prefab's
                // placeholder face. Show the bundled default but keep the saved preference so the
                // next online launch restores it. A failing default is a build bug and propagates.
                Debug.LogWarning($"[SkinService] Saved skin '{initialId}' failed to load — using default '{DefaultSkinId}'. {e.Message}");
                await ApplySkinAsync(DefaultSkinId, persist: false);
            }
        }

        public async UniTask SelectSkinAsync(SkinId id)
        {
            if (IsApplied(id) && IsPersisted(id))
                return;
            await ApplySkinAsync(id, persist: true);
        }

        private bool IsApplied(SkinId id) => id.Equals(currentSkinId.Value) && currentSpriteSet.Value != null;

        private bool IsPersisted(SkinId id) => preferences.TryLoad(out var saved) && saved.Equals(id);

        private SkinId ResolveInitialSkinId()
        {
            if (!preferences.TryLoad(out var saved))
                return DefaultSkinId;
            if (catalog.Contains(saved))
                return saved;

            // Persisted user state is a system boundary: a previously-selected skin may have been
            // removed from the catalog. Validating it here and defaulting is boundary input handling,
            // NOT a failover that masks a code bug.
            Debug.LogWarning($"[SkinService] Saved skin '{saved}' not in catalog — using default '{DefaultSkinId}'.");
            return DefaultSkinId;
        }

        private async UniTask ApplySkinAsync(SkinId id, bool persist)
        {
            await applyGate.WaitAsync();
            try
            {
                // Re-check INSIDE the gate: an earlier queued call may have already applied this id.
                // After a startup fallback the applied skin can differ from the saved one, so an
                // explicit pick of the applied skin still has to be persisted — without reloading.
                if (persist && IsApplied(id))
                {
                    if (!IsPersisted(id))
                        preferences.Save(id);
                    return;
                }

                if (!catalog.TryGet(id, out var entry))
                    throw new KeyNotFoundException($"[SkinService] Skin id '{id}' not found in catalog.");

                // Load the new set BEFORE releasing the old one to avoid a blank frame.
                var newSet = await gateway.LoadAsync(entry.SpriteSetRef);
                if (newSet == null)
                    throw new InvalidOperationException(
                        $"[SkinService] Gateway returned null CardSpriteSet for skin '{id}' — likely a failed/incomplete Addressables load.");

                var previousReference = currentReference;
                currentReference = entry.SpriteSetRef;
                if (previousReference != null && previousReference != entry.SpriteSetRef)
                    gateway.Release(previousReference);

                currentSpriteSet.Value = newSet;
                currentSkinId.Value = id;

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
            // Release the live Addressables handle so the gateway doesn't keep the last
            // CardSpriteSet loaded across an editor domain reload / scope re-creation.
            if (currentReference != null)
                gateway.Release(currentReference);
            currentSkinId.Dispose();
            currentSpriteSet.Dispose();
            applyGate.Dispose();
        }
    }
}
