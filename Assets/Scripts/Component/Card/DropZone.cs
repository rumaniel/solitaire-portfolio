using UnityEngine;
using Model.Game;

namespace Component.Card
{
    /// <summary>A pile's drop area in screen space: for a tableau, placeholder top to last card bottom.</summary>
    public readonly struct DropZone
    {
        public PileId PileId { get; }
        public Rect Bounds { get; }

        public DropZone(PileId pileId, Rect bounds)
        {
            PileId = pileId;
            Bounds = bounds;
        }
    }
}
