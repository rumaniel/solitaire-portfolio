using System.Collections.Generic;
using Data.Table;
using Model.Table;

namespace Tests.EditMode
{
    /// <summary>Programmatic ITableThemeCatalog for tests — no ScriptableObject required.</summary>
    internal class FakeTableThemeCatalog : ITableThemeCatalog
    {
        private readonly List<TableThemeInfo> infos = new();
        private readonly Dictionary<string, TableThemeCatalogEntry> byId = new();

        public FakeTableThemeCatalog Add(TableThemeCatalogEntry entry)
        {
            infos.Add(entry.ToInfo());
            byId[entry.Id.Value ?? string.Empty] = entry;
            return this;
        }

        public IReadOnlyList<TableThemeInfo> Themes => infos;
        public bool TryGet(TableThemeId id, out TableThemeCatalogEntry entry) => byId.TryGetValue(id.Value ?? string.Empty, out entry);
        public bool Contains(TableThemeId id) => byId.ContainsKey(id.Value ?? string.Empty);
    }
}
