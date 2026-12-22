using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Component.Card;
using Model.Game;

namespace Tests.EditMode
{
    [TestFixture]
    public class DropTargetRankingTests
    {
        private static readonly PileId ColumnA = new PileId(PileType.Tableau, 0);
        private static readonly PileId ColumnB = new PileId(PileType.Tableau, 1);
        private static readonly PileId Foundation = new PileId(PileType.Foundation, 0);

        // Two 100-wide columns with a 10 gap; each zone spans placeholder top to last card bottom.
        private List<DropZone> zones;

        [SetUp]
        public void SetUp()
        {
            zones = new List<DropZone>
            {
                new DropZone(ColumnA, new Rect(0f, 0f, 100f, 300f)),
                new DropZone(ColumnB, new Rect(110f, 0f, 100f, 300f)),
                new DropZone(Foundation, new Rect(0f, 600f, 100f, 140f)),
            };
        }

        private static Rect Card(float x, float y) => new Rect(x, y, 100f, 140f);

        [Test]
        public void Rank_CardSquarelyOnColumn_ReturnsThatColumn()
        {
            var ranked = DropTargetRanking.Rank(Card(110f, 50f), Foundation, zones);

            CollectionAssert.AreEqual(new[] { ColumnB }, ranked);
        }

        [Test]
        public void Rank_CardStraddlingTwoColumns_LargerOverlapFirst()
        {
            var ranked = DropTargetRanking.Rank(Card(40f, 50f), Foundation, zones);

            CollectionAssert.AreEqual(new[] { ColumnA, ColumnB }, ranked);
        }

        [Test]
        public void Rank_CardCentredInColumnGap_StillFindsBothColumns()
        {
            var ranked = DropTargetRanking.Rank(Card(55f, 50f), Foundation, zones);

            CollectionAssert.AreEquivalent(new[] { ColumnA, ColumnB }, ranked);
        }

        [Test]
        public void Rank_CardMostlyBelowColumnEnd_StillFindsColumn()
        {
            var ranked = DropTargetRanking.Rank(Card(0f, 280f), ColumnB, zones);

            CollectionAssert.AreEqual(new[] { ColumnA }, ranked);
        }

        [Test]
        public void Rank_SourcePile_IsNeverACandidate()
        {
            var ranked = DropTargetRanking.Rank(Card(0f, 50f), ColumnA, zones);

            CollectionAssert.IsEmpty(ranked);
        }

        [Test]
        public void Rank_MostlyOverOwnEmptySlot_StillOffersNeighbour()
        {
            // A lone card dragged off column B and released a third onto column A: B's empty slot
            // is covered more, but the player is clearly stacking onto A.
            var ranked = DropTargetRanking.Rank(Card(65f, 50f), ColumnB, zones);

            CollectionAssert.AreEqual(new[] { ColumnA }, ranked);
        }

        [Test]
        public void Rank_EdgeTouchOnly_IsNotAnOverlap()
        {
            var ranked = DropTargetRanking.Rank(Card(210f, 50f), Foundation, zones);

            CollectionAssert.IsEmpty(ranked);
        }

        [Test]
        public void Rank_NoOverlap_ReturnsEmpty()
        {
            var ranked = DropTargetRanking.Rank(Card(500f, 900f), Foundation, zones);

            CollectionAssert.IsEmpty(ranked);
        }
    }
}
