using System;
using Model.Table;
using UnityEngine;

namespace Data.Table
{
    /// <summary>One table theme's serialized metadata + Addressable reference. Inspector-bindable; public ctor for tests.</summary>
    [Serializable]
    public class TableThemeCatalogEntry
    {
        [SerializeField] private string id;
        [SerializeField] private string displayNameKey;
        [SerializeField] private Sprite thumbnail;
        [SerializeField] private TableThemeAssetReference assetRef;

        public TableThemeCatalogEntry() { }

        public TableThemeCatalogEntry(string id, string displayNameKey, Sprite thumbnail, TableThemeAssetReference assetRef)
        {
            this.id = id;
            this.displayNameKey = displayNameKey;
            this.thumbnail = thumbnail;
            this.assetRef = assetRef;
        }

        public TableThemeId Id => new TableThemeId(id);
        public string DisplayNameKey => displayNameKey;
        public Sprite Thumbnail => thumbnail;
        public TableThemeAssetReference AssetRef => assetRef;

        public TableThemeInfo ToInfo() => new TableThemeInfo(Id, displayNameKey, thumbnail);
    }
}
