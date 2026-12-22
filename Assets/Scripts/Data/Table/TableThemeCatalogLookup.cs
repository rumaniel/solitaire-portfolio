using System.Collections.Generic;
using Model.Table;
using UnityEngine;

namespace Data.Table
{
    /// <summary>Builds id→entry and ordered TableThemeInfo lookups from catalog entries. Pure, testable. Mirrors SkinCatalogLookup.</summary>
    public sealed class TableThemeCatalogLookup
    {
        private readonly List<TableThemeInfo> infos = new List<TableThemeInfo>();
        private readonly Dictionary<string, TableThemeCatalogEntry> byId = new Dictionary<string, TableThemeCatalogEntry>();

        public TableThemeCatalogLookup(IReadOnlyList<TableThemeCatalogEntry> entries)
        {
            if (entries == null) return;

            foreach (var entry in entries)
            {
                if (entry == null) continue;
                var key = entry.Id.Value ?? string.Empty;
                if (byId.ContainsKey(key))
                {
                    Debug.LogWarning($"[TableThemeCatalog] Duplicate table theme id detected: '{key}'");
                    continue;
                }
                byId[key] = entry;
                infos.Add(entry.ToInfo());
            }
        }

        public IReadOnlyList<TableThemeInfo> Themes => infos;

        public bool TryGet(TableThemeId id, out TableThemeCatalogEntry entry)
            => byId.TryGetValue(id.Value ?? string.Empty, out entry);

        public bool Contains(TableThemeId id) => byId.ContainsKey(id.Value ?? string.Empty);
    }
}
