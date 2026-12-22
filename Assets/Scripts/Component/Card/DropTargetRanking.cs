using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Model.Game;

namespace Component.Card
{
    /// <summary>Picks drop candidates by how much of the dragged card covers each pile, not by a single point.</summary>
    public static class DropTargetRanking
    {
        /// <summary>Piles the dragged card overlaps, largest overlap first (ties keep zone order).
        /// The source pile is never a candidate, however much it is still covered: a card lifted off
        /// a column leaves that column's empty slot under it, which would otherwise outvote the target.</summary>
        /// <param name="dragged">Screen bounds of the dragged lead card.</param>
        /// <param name="source">Pile the drag started from.</param>
        /// <param name="zones">Every pile's drop zone on the table.</param>
        /// <returns>Candidate piles for the rule check to try in order; empty when nothing but the source overlaps.</returns>
        public static List<PileId> Rank(Rect dragged, PileId source, IReadOnlyList<DropZone> zones) =>
            zones
                .Where(zone => !zone.PileId.Equals(source))
                .Select(zone => (zone.PileId, Area: OverlapArea(dragged, zone.Bounds)))
                .Where(scored => scored.Area > 0f)
                .OrderByDescending(scored => scored.Area)
                .Select(scored => scored.PileId)
                .ToList();

        private static float OverlapArea(Rect a, Rect b)
        {
            var width = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            var height = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return ((width > 0f) && (height > 0f)) ? (width * height) : 0f;
        }
    }
}
