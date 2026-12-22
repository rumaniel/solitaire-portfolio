using System;
using System.Linq;
using Model.Game;
using NUnit.Framework;
using Service.WinShowService;

namespace Tests.EditMode
{
    [TestFixture]
    public class WinShowServiceTests
    {
        private static readonly WinShowKind[] AllShows = { WinShowKind.Tower, WinShowKind.Carousel, WinShowKind.Fireworks };

        [Test]
        public void Next_ThreeInARow_AreAllThree()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var service = new WinShowService(new Random(seed));
                for (int round = 0; round < 4; round++)
                    CollectionAssert.AreEquivalent(AllShows, Enumerable.Range(0, 3).Select(_ => service.Next()), $"seed {seed}, round {round}");
            }
        }

        [Test]
        public void Next_NeverRepeats()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var service = new WinShowService(new Random(seed));
                var previous = service.Next();
                for (int i = 0; i < 300; i++)
                {
                    var next = service.Next();
                    Assert.AreNotEqual(previous, next, $"seed {seed}, win {i + 2}");
                    previous = next;
                }
            }
        }
    }
}
