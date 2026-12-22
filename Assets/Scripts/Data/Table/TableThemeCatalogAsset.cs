using System.Collections.Generic;
using Model.Table;
using UnityEngine;

namespace Data.Table
{
    [CreateAssetMenu(fileName = "TableThemeCatalog", menuName = "Solitaire/Table/Catalog")]
    public class TableThemeCatalogAsset : ScriptableObject, ITableThemeCatalog
    {
        [SerializeField] private List<TableThemeCatalogEntry> themes = new List<TableThemeCatalogEntry>();

        private TableThemeCatalogLookup lookup;

        public IReadOnlyList<TableThemeInfo> Themes
        {
            get { EnsureLookup(); return lookup.Themes; }
        }

        public bool TryGet(TableThemeId id, out TableThemeCatalogEntry entry)
        {
            EnsureLookup();
            return lookup.TryGet(id, out entry);
        }

        public bool Contains(TableThemeId id)
        {
            EnsureLookup();
            return lookup.Contains(id);
        }

        private void OnEnable() => Build();
        private void OnValidate() => Build();

        private void EnsureLookup()
        {
            if (lookup == null) Build();
        }

        private void Build() => lookup = new TableThemeCatalogLookup(themes);
    }
}
