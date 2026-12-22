using System.Collections.Generic;
using Model.Card;
using Model.Game;

namespace Component.Card.Events
{
    /// <summary>
    /// Raised when a dragged card is released over one or more piles.
    /// </summary>
    public readonly struct CardDroppedOnPile
    {
        public UICard CardView { get; }
        public PlayingCard Card { get; }
        public PileId SourcePileId { get; }
        public int SourceIndex { get; }
        /// <summary>Piles the card was released over, most-covered first. Try them in order against the rules.</summary>
        public IReadOnlyList<PileId> TargetCandidates { get; }
        /// <summary>Number of cards in the dragged stack. 1 for single-card drops.</summary>
        public int Count { get; }

        public CardDroppedOnPile(
            UICard cardView,
            PlayingCard card,
            PileId sourcePileId,
            int sourceIndex,
            IReadOnlyList<PileId> targetCandidates,
            int count = 1)
        {
            CardView = cardView;
            Card = card;
            SourcePileId = sourcePileId;
            SourceIndex = sourceIndex;
            TargetCandidates = targetCandidates;
            Count = count;
        }
    }
}
