using System;
using UnityEngine.AddressableAssets;

namespace Data.Table
{
    /// <summary>
    /// Typed Addressable reference to a <see cref="TableThemeAsset"/>. Concrete subclass so the
    /// Inspector draws a type-filtered object picker (raw AssetReferenceT&lt;T&gt; does not).
    /// </summary>
    [Serializable]
    public class TableThemeAssetReference : AssetReferenceT<TableThemeAsset>
    {
        public TableThemeAssetReference(string guid) : base(guid) { }
    }
}
