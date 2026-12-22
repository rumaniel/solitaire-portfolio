using System.Collections.Generic;
using System.Linq;
using Component.Celebration;
using Model.Card;
using NUnit.Framework;

namespace Tests.EditMode
{
    [TestFixture]
    public class FlyerDeckTests
    {
        private static List<IReadOnlyList<PlayingCard>> Piles(int count, bool aceAtTheBottom)
        {
            var ranks = Enumerable.Range((int)Rank.Ace, 13).Select(rank => (Rank)rank);
            if (!aceAtTheBottom) ranks = ranks.Reverse();
            return Enumerable.Range(0, count)
                .Select(pile => (IReadOnlyList<PlayingCard>)ranks.Select(rank => new PlayingCard(rank, (Suit)((pile % 4) + 1))).ToList())
                .ToList();
        }

        [TestCase(52, 1)]
        [TestCase(104, 2)]
        public void Shares_CoverEveryEntryOnce(int entryCount, int expectedShare)
        {
            int next = 0;
            for (int flyer = 0; flyer < FlyerDeck.Count; flyer++)
            {
                Assert.AreEqual(next, FlyerDeck.FirstEntry(flyer, entryCount), $"flyer {flyer} leaves a gap or an overlap");
                next = FlyerDeck.FirstEntry(flyer + 1, entryCount);
                Assert.AreEqual(expectedShare, next - FlyerDeck.FirstEntry(flyer, entryCount), $"flyer {flyer}");
            }

            Assert.AreEqual(entryCount, next);
        }

        [Test]
        public void TopsFirst_FromSuitPiles_GoesFromKingsToAces()
        {
            var order = FlyerDeck.TopsFirst(Piles(4, aceAtTheBottom: true));

            Assert.AreEqual(52, order.Count);
            Assert.IsTrue(order.Take(4).All(card => card.Rank == Rank.King));
            Assert.AreEqual(4, order.Take(4).Select(card => card.Suit).Distinct().Count(), "one from each pile in turn");
            Assert.IsTrue(order.Skip(48).All(card => card.Rank == Rank.Ace));
        }

        [Test]
        public void TopsFirst_FromSpiderRuns_EndsOnKings()
        {
            var order = FlyerDeck.TopsFirst(Piles(8, aceAtTheBottom: false));

            Assert.AreEqual(104, order.Count);
            Assert.IsTrue(order.Skip(96).All(card => card.Rank == Rank.King));
        }

        [Test]
        public void TopsFirst_PilesOfUnequalHeight_LosesNothing()
        {
            var piles = new List<IReadOnlyList<int>> { new[] { 1, 2, 3 }, new int[0], new[] { 4 } };

            CollectionAssert.AreEqual(new[] { 3, 4, 2, 1 }, FlyerDeck.TopsFirst(piles));
        }

        [Test]
        public void StandardDeck_HasEveryCardOnce()
        {
            var deck = FlyerDeck.StandardDeck();

            Assert.AreEqual(FlyerDeck.Count, deck.Count);
            Assert.AreEqual(FlyerDeck.Count, deck.Distinct().Count());
        }

        [TestCase(1920f)]
        [TestCase(2400f)]
        public void FromBelow_StartsOffTheScreen(float stageHeight)
        {
            const float halfACard = 100f;

            foreach (var flyer in FlyerDeck.FromBelow(stageHeight))
                Assert.Less(flyer.Position.y + halfACard, -(stageHeight * 0.5f));
        }
    }
}
