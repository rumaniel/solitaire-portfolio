using System.Collections.Generic;
using Model.Table;

namespace Data.Table
{
    /// <summary>Read-only access to available table themes. Implemented by TableThemeCatalogAsset (and test doubles).</summary>
    public interface ITableThemeCatalog
    {
        IReadOnlyList<TableThemeInfo> Themes { get; }
        bool TryGet(TableThemeId id, out TableThemeCatalogEntry entry);
        bool Contains(TableThemeId id);
    }
}
