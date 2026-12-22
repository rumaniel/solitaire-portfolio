using NUnit.Framework;
using UnityEngine;
using Component.Card;

namespace Tests.EditMode
{
    [TestFixture]
    public class CardLiftPoseTests
    {
        [Test]
        public void Rest_HasUnitScaleAndNoAngle()
        {
            var pose = CardLiftPose.Rest(new Vector2(0f, -6f));

            Assert.AreEqual(1f, pose.Scale);
            Assert.AreEqual(0f, pose.AngleZ);
            Assert.AreEqual(new Vector2(0f, -6f), pose.ShadowOffset);
        }

        [Test]
        public void Lifted_SingleCard_TiltsAndScales()
        {
            var pose = CardLiftPose.Lifted(true, 1.05f, -2f, new Vector2(0f, -14f));

            Assert.AreEqual(1.05f, pose.Scale);
            Assert.AreEqual(-2f, pose.AngleZ);
            Assert.AreEqual(new Vector2(0f, -14f), pose.ShadowOffset);
        }

        [Test]
        public void Lifted_Run_ScalesWithoutTilt()
        {
            var pose = CardLiftPose.Lifted(false, 1.05f, -2f, new Vector2(0f, -14f));

            Assert.AreEqual(0f, pose.AngleZ);
            Assert.AreEqual(1.05f, pose.Scale);
        }
    }
}
