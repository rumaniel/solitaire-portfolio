using System;
using System.Collections.Generic;
using Model.Game;

namespace Component.Celebration
{
    /// <summary>Makes the show for a kind.</summary>
    public static class WinShowFactory
    {
        /// <param name="flyers">The 52 cards in the order they leave.</param>
        public static IWinShow Create(WinShowKind kind, IReadOnlyList<FlyerStart> flyers, int seed) => kind switch
        {
            WinShowKind.Tower => new TowerShow(flyers, seed),
            WinShowKind.Carousel => new CarouselShow(flyers),
            WinShowKind.Fireworks => new FireworksShow(flyers, seed),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "No win show of this kind.")
        };
    }
}
