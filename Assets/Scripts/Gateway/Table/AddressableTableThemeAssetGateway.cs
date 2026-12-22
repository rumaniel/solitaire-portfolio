using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Data.Table;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Gateway.Table
{
    /// <summary>
    /// Loads TableThemeAsset assets through each entry's AssetReference using the Addressables
    /// load/release idiom (LoadAssetAsync + ReleaseAsset). Caches the in-flight
    /// <see cref="AsyncOperationHandle{T}"/> per reference so concurrent loads share the same
    /// operation, and clears the cache on failure so a retry is possible.
    /// </summary>
    public class AddressableTableThemeAssetGateway : ITableThemeAssetGateway
    {
        private readonly Dictionary<TableThemeAssetReference, AsyncOperationHandle<TableThemeAsset>> handles = new();

        public async UniTask<TableThemeAsset> LoadAsync(TableThemeAssetReference reference)
        {
            // Awaiting the cached handle avoids both the "already loaded" error from a second
            // LoadAssetAsync and returning reference.Asset (null) before the first load completes.
            if (handles.TryGetValue(reference, out var existing))
                return await existing.ToUniTask();

            var handle = reference.LoadAssetAsync<TableThemeAsset>();
            handles[reference] = handle;
            try
            {
                return await handle.ToUniTask();
            }
            catch
            {
                // Drop the entry so a retry can issue a fresh load, and release the
                // AssetReference's internal handle so it isn't stuck half-loaded.
                handles.Remove(reference);
                reference.ReleaseAsset();
                throw;
            }
        }

        public void Release(TableThemeAssetReference reference)
        {
            if (!handles.Remove(reference)) return;
            reference.ReleaseAsset();
        }
    }
}
