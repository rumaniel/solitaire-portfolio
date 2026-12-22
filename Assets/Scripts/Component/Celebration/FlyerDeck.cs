using System.Collections.Generic;
using Model.Card;
using UnityEngine;

namespace Component.Celebration
{
    /// <summary>Decides which cards the flyers of a win show are. There are always 52 flyers, however many cards the game was played with.</summary>
    public static class FlyerDeck
    {
        public const int Count = 52;

        private const float BelowTheEdge = 140f;
        private const float SpreadStep = 14f;
        private const int SpreadSlots = 7;

        private static readonly Suit[] Suits = { Suit.Spade, Suit.Diamond, Suit.Heart, Suit.Club };

        /// <summary>The order piles empty in: one card from each pile in turn, tops first.</summary>
        /// <param name="piles">Cards of each pile, bottom first.</param>
        public static List<T> TopsFirst<T>(IReadOnlyList<IReadOnlyList<T>> piles)
        {
            var order = new List<T>();
            bool found = true;
            for (int depth = 1; found; depth++)
            {
                found = false;
                foreach (var pile in piles)
                {
                    if (pile.Count < depth) continue;
                    order.Add(pile[pile.Count - depth]);
                    found = true;
                }
            }

            return order;
        }

        /// <summary>The first of <paramref name="entryCount"/> real cards that <paramref name="flyer"/> stands for; its share ends where the next flyer's starts.</summary>
        public static int FirstEntry(int flyer, int entryCount) => (flyer * entryCount) / Count;

        /// <summary>Kings to aces, four suits at a time: what a board game's show flies, as it leaves no cards to take.</summary>
        public static IReadOnlyList<PlayingCard> StandardDeck()
        {
            var deck = new List<PlayingCard>(Count);
            for (var rank = Rank.King; rank >= Rank.Ace; rank--)
                foreach (var suit in Suits)
                    deck.Add(new PlayingCard(rank, suit));
            return deck;
        }

        /// <summary>A standard deck waiting just below the bottom edge.</summary>
        public static IReadOnlyList<FlyerStart> FromBelow(float stageHeight)
        {
            var deck = StandardDeck();
            var flyers = new FlyerStart[deck.Count];
            for (int i = 0; i < flyers.Length; i++)
            {
                float x = ((i % SpreadSlots) - (SpreadSlots / 2)) * SpreadStep;
                flyers[i] = new FlyerStart(deck[i], new Vector2(x, -(stageHeight * 0.5f) - BelowTheEdge), 1f);
            }

            return flyers;
        }
    }
}
