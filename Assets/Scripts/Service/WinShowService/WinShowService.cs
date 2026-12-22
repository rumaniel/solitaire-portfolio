using System;
using Model.Game;

namespace Service.WinShowService
{
    /// <summary>Deals the shows from a shuffled bag and shuffles again when it runs out.</summary>
    public sealed class WinShowService : IWinShowService
    {
        private readonly Random random;
        private readonly WinShowKind[] bag = { WinShowKind.Tower, WinShowKind.Carousel, WinShowKind.Fireworks };
        private int taken;

        public WinShowService(Random random)
        {
            this.random = random;
            Shuffle();
        }

        public WinShowKind Next()
        {
            if (taken == bag.Length)
            {
                var lastShown = bag[^1];
                Shuffle();
                if (bag[0] == lastShown) (bag[0], bag[^1]) = (bag[^1], bag[0]);
                taken = 0;
            }

            return bag[taken++];
        }

        private void Shuffle()
        {
            for (int i = bag.Length - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (bag[i], bag[other]) = (bag[other], bag[i]);
            }
        }
    }
}
