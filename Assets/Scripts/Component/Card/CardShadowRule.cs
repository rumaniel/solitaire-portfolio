using UnityEngine;

namespace Component.Card
{
    /// <summary>Decides which cards of a pile draw their drop shadow.</summary>
    public static class CardShadowRule
    {
        /// <summary>True when the card at <paramref name="index"/> should draw its shadow.</summary>
        /// <param name="index">Card index in the pile (0 = bottom).</param>
        /// <param name="count">Number of cards in the pile.</param>
        /// <param name="pileOffset">Per-card stacking offset of the pile.</param>
        /// <param name="uncoveredTopCount">Top cards laid out apart from the stack (e.g. a fanned waste).</param>
        public static bool IsVisible(int index, int count, Vector2 pileOffset, int uncoveredTopCount = 1)
        {
            // Cards stacked at one spot would layer their translucent shadows into an opaque slab;
            // only cards that are not exactly under another card keep theirs.
            if (pileOffset != Vector2.zero) return true;
            return index >= (count - Mathf.Max(1, uncoveredTopCount));
        }
    }
}
