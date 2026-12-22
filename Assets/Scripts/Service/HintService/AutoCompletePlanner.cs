using System.Collections.Generic;
using System.Linq;
using Model.Card;
using Model.Game;
using Service.CardService;

namespace Service.HintService
{
    /// <summary>
    /// Plans the endgame finish once every tableau card is face-up: a greedy, foundation-only
    /// simulation that cycles a waste-drawing stock exactly like SolitaireGameService.DrawFromStock.
    /// </summary>
    internal static class AutoCompletePlanner
    {
        private const int StockDrawPriority = 10;
        private const int FoundationPriority = 100;

        /// <summary>Plans every move needed to drain stock, waste and tableaus onto the foundations.</summary>
        /// <returns>The ordered moves, or null when the greedy finish would strand a card.</returns>
        public static List<HintMove> Plan(TableState state, IDealRule dealRule)
        {
            // Auto-collect games finish themselves run by run; the Klondike endgame doesn't apply.
            if (dealRule.AutoCollectCompletedRuns) return null;
            if (state.Tableaus.Any(t => (t.Cards.Count > 0) && (t.FaceUpFromIndex > 0))) return null;
            // A tableau deal buries the face-up columns under unsorted cards, so no finish is guaranteed.
            if (dealRule.StockDealsToTableau && (state.Stock.Cards.Count > 0)) return null;

            var tableaus = state.Tableaus.Select(t => new List<PlayingCard>(t.Cards)).ToList();
            var stock = new List<PlayingCard>(state.Stock.Cards);
            var waste = new List<PlayingCard>(state.Waste.Cards);
            var foundationTops = state.Foundations.Select(f => (f.Cards.Count > 0) ? f.Cards[(f.Cards.Count - 1)] : null).ToArray();

            var moves = new List<HintMove>();
            int recyclesSincePlacement = 0;

            while ((stock.Count > 0) || (waste.Count > 0) || tableaus.Any(t => t.Count > 0))
            {
                if (TryPlaceTableauTop(state, tableaus, foundationTops, moves)
                    || TryPlaceTop(waste, state.Waste.Id, state, foundationTops, moves, HintMoveType.WasteToFoundation))
                {
                    recyclesSincePlacement = 0;
                    continue;
                }

                if (stock.Count > 0)
                {
                    // A rule that draws nothing can never empty the stock.
                    if (dealRule.StockDrawCount <= 0) return null;
                    Draw(stock, waste, dealRule.StockDrawCount);
                    moves.Add(new HintMove(default, StockDrawPriority, HintMoveType.StockDraw));
                    continue;
                }

                if (!dealRule.CanRecycleStock || (waste.Count == 0)) return null;
                // A second recycle with nothing placed in between means a full pass offered no playable card.
                if ((++recyclesSincePlacement) == 2) return null;

                Recycle(stock, waste);
                moves.Add(new HintMove(default, StockDrawPriority, HintMoveType.StockDraw));
            }

            return moves;
        }

        private static bool TryPlaceTableauTop(
            TableState state, List<List<PlayingCard>> tableaus, PlayingCard[] foundationTops, List<HintMove> moves)
        {
            for (int t = 0; t < tableaus.Count; t++)
            {
                if (TryPlaceTop(tableaus[t], state.Tableaus[t].Id, state, foundationTops, moves, HintMoveType.TableauToFoundation))
                    return true;
            }
            return false;
        }

        private static bool TryPlaceTop(
            List<PlayingCard> pile, PileId pileId, TableState state, PlayingCard[] foundationTops,
            List<HintMove> moves, HintMoveType moveType)
        {
            if (pile.Count == 0) return false;

            int topIndex = (pile.Count - 1);
            var card = pile[topIndex];
            for (int f = 0; f < foundationTops.Length; f++)
            {
                if (!CanPlaceOnFoundation(card, foundationTops[f])) continue;

                var request = new MoveCardRequest(card, pileId, topIndex, state.Foundations[f].Id);
                moves.Add(new HintMove(request, FoundationPriority, moveType));
                pile.RemoveAt(topIndex);
                foundationTops[f] = card;
                return true;
            }
            return false;
        }

        private static void Draw(List<PlayingCard> stock, List<PlayingCard> waste, int drawCount)
        {
            int count = System.Math.Min(drawCount, stock.Count);
            for (int i = 0; i < count; i++)
            {
                waste.Add(stock[(stock.Count - 1)]);
                stock.RemoveAt((stock.Count - 1));
            }
        }

        private static void Recycle(List<PlayingCard> stock, List<PlayingCard> waste)
        {
            stock.AddRange(Enumerable.Reverse(waste));
            waste.Clear();
        }

        private static bool CanPlaceOnFoundation(PlayingCard card, PlayingCard foundationTop)
        {
            if (foundationTop == null)
                return card.Rank == Rank.Ace;

            return (card.Suit == foundationTop.Suit)
                && ((int)card.Rank == ((int)foundationTop.Rank + 1));
        }
    }
}
