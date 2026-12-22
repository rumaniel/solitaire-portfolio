using Cysharp.Threading.Tasks;
using Data.Table;

namespace Gateway.Table
{
    /// <summary>Loads/releases TableThemeAsset assets via Addressables. Isolates Addressables from theme selection logic.</summary>
    public interface ITableThemeAssetGateway
    {
        /// <summary>Loads the TableThemeAsset for the reference. Throws on Addressables failure (no fallback).</summary>
        UniTask<TableThemeAsset> LoadAsync(TableThemeAssetReference reference);

        /// <summary>Releases the handle previously acquired for the reference. No-op if not currently loaded.</summary>
        void Release(TableThemeAssetReference reference);
    }
}
