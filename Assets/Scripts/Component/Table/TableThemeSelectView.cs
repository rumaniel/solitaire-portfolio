using System.Collections.Generic;
using Data.Table;
using Model.Table;
using R3;
using UnityEngine;

namespace Component.Table
{
    /// <summary>
    /// Builds a grid of TableThemeTileView from the available themes and surfaces selection clicks.
    /// Highlights the current theme. Thumbnails come from the catalog (already bundled).
    /// </summary>
    public class TableThemeSelectView : MonoBehaviour
    {
        [SerializeField] private Transform tileParent;
        [SerializeField] private TableThemeTileView tilePrefab;

        private readonly List<TableThemeTileView> tiles = new List<TableThemeTileView>();
        private readonly Subject<TableThemeId> onThemeSelectedSubject = new Subject<TableThemeId>();
        private readonly Dictionary<TableThemeTileView, TableThemeId> tileIds = new Dictionary<TableThemeTileView, TableThemeId>();

        public Observable<TableThemeId> OnThemeSelectedObservable() => onThemeSelectedSubject;

        public void Build(IReadOnlyList<TableThemeInfo> themes)
        {
            Clear();
            if (tilePrefab == null || tileParent == null) return;

            foreach (var info in themes)
            {
                var tile = Instantiate(tilePrefab, tileParent);
                tile.Bind(info);
                tileIds[tile] = info.Id;
                tile.OnClickedObservable()
                    .Subscribe(id => onThemeSelectedSubject.OnNext(id))
                    .AddTo(tile);
                tiles.Add(tile);
            }
        }

        public void SetSelected(TableThemeId currentId)
        {
            foreach (var tile in tiles)
            {
                if (tile == null) continue;
                tile.SetSelected(tileIds.TryGetValue(tile, out var id) && id.Equals(currentId));
            }
        }

        private void Clear()
        {
            foreach (var tile in tiles)
                if (tile != null) Destroy(tile.gameObject);
            tiles.Clear();
            tileIds.Clear();
        }

        private void OnDestroy()
        {
            onThemeSelectedSubject.Dispose();
        }
    }
}
