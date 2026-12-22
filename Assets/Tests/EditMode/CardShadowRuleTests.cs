using NUnit.Framework;
using UnityEngine;
using Component.Card;

namespace Tests.EditMode
{
    [TestFixture]
    public class CardShadowRuleTests
    {
        [Test]
        public void ZeroOffsetPile_OnlyTopCardShowsShadow()
        {
            Assert.IsFalse(CardShadowRule.IsVisible(0, 24, Vector2.zero));
            Assert.IsFalse(CardShadowRule.IsVisible(22, 24, Vector2.zero));
            Assert.IsTrue(CardShadowRule.IsVisible(23, 24, Vector2.zero));
        }

        [Test]
        public void ZeroOffsetPile_SingleCardShowsShadow()
        {
            Assert.IsTrue(CardShadowRule.IsVisible(0, 1, Vector2.zero));
        }

        [Test]
        public void OffsetPile_EveryCardShowsShadow()
        {
            var offset = new Vector2(0f, -40f);
            for (int i = 0; i < 7; i++)
                Assert.IsTrue(CardShadowRule.IsVisible(i, 7, offset));
        }

        [Test]
        public void FannedTop_UncoveredTopCardsShowShadow()
        {
            Assert.IsFalse(CardShadowRule.IsVisible(6, 10, Vector2.zero, uncoveredTopCount: 3));
            Assert.IsTrue(CardShadowRule.IsVisible(7, 10, Vector2.zero, uncoveredTopCount: 3));
            Assert.IsTrue(CardShadowRule.IsVisible(9, 10, Vector2.zero, uncoveredTopCount: 3));
        }
    }
}
