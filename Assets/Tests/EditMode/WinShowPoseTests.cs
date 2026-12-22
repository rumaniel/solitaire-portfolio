using System.Collections.Generic;
using System.Linq;
using Component.Celebration;
using Model.Game;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The shows are pure functions of time, so their frames are checked without playing them.</summary>
    [TestFixture]
    public class WinShowPoseTests
    {
        private const float CardWidth = 147f;
        private const float CardHeight = 199.5f;
        private const float HalfScreenWidth = 540f;
        private const float HalfScreenHeight = 960f;
        private const float Step = 1f / 60f;

        private static readonly WinShowKind[] Kinds = { WinShowKind.Tower, WinShowKind.Carousel, WinShowKind.Fireworks };

        private static IWinShow Create(WinShowKind kind, int seed = 7) => WinShowFactory.Create(kind, FlyerDeck.FromBelow(1920f), seed);

        private static List<CardPose> CardsAt(IWinShow show, float time)
            => Enumerable.Range(0, FlyerDeck.Count).Select(flyer => show.CardAt(flyer, time)).ToList();

        private static List<Spark> LightAt(IWinShow show, float time)
        {
            var light = new List<Spark>();
            show.AddLight(time, light, light);
            return light;
        }

        [TestCaseSource(nameof(Kinds))]
        public void SameSeed_SamePicture(WinShowKind kind)
        {
            var one = Create(kind);
            var other = Create(kind);

            for (float time = 0f; time < (one.Duration + 1f); time += 0.25f)
            {
                CollectionAssert.AreEqual(CardsAt(one, time), CardsAt(other, time), $"cards at {time}");
                CollectionAssert.AreEqual(LightAt(one, time), LightAt(other, time), $"light at {time}");
            }
        }

        [TestCaseSource(nameof(Kinds))]
        public void CardsWaitForTheirLaunch(WinShowKind kind)
        {
            var show = Create(kind);

            for (int flyer = 0; flyer < FlyerDeck.Count; flyer++)
            {
                Assert.IsFalse(show.CardAt(flyer, show.LaunchTime(flyer) - 0.01f).IsVisible, $"flyer {flyer} is out early");
                Assert.IsTrue(show.CardAt(flyer, show.LaunchTime(flyer) + 0.05f).IsVisible, $"flyer {flyer} does not leave");
            }
        }

        /// <summary>The real cards are hidden from the top of the piles down to the last launched flyer, so launches must keep the order.</summary>
        [TestCaseSource(nameof(Kinds))]
        public void LaunchTimes_NeverGoBack(WinShowKind kind)
        {
            var show = Create(kind);

            for (int flyer = 1; flyer < FlyerDeck.Count; flyer++)
                Assert.GreaterOrEqual(show.LaunchTime(flyer), show.LaunchTime(flyer - 1), $"flyer {flyer}");
            Assert.Less(show.LaunchTime(FlyerDeck.Count - 1), show.Duration);
        }

        /// <summary>A card that jumps in one frame reads as a glitch: the fastest flight crosses the screen in about half a second.</summary>
        [TestCaseSource(nameof(Kinds))]
        public void CardsNeverJump(WinShowKind kind)
        {
            const float longestStep = 180f;
            var show = Create(kind);

            for (int flyer = 0; flyer < FlyerDeck.Count; flyer++)
            {
                var previous = show.CardAt(flyer, 0f);
                for (float time = Step; time <= show.Duration; time += Step)
                {
                    var pose = show.CardAt(flyer, time);
                    if (pose.IsVisible && previous.IsVisible)
                        Assert.Less(Vector2.Distance(previous.Position, pose.Position), longestStep, $"flyer {flyer} at {time}");
                    previous = pose;
                }
            }
        }

        [TestCaseSource(nameof(Kinds))]
        public void NoCardIsLeftAtTheEnd(WinShowKind kind)
        {
            var show = Create(kind);

            Assert.IsFalse(CardsAt(show, show.Duration).Any(card => card.IsVisible));
        }

        [TestCaseSource(nameof(Kinds))]
        public void LightDiesAfterTheEnd(WinShowKind kind)
        {
            var show = Create(kind);

            Assert.IsNotEmpty(LightAt(show, show.Duration - 0.2f), "no light in the finale");
            Assert.IsEmpty(LightAt(show, show.Duration + 1.5f));
        }

        [TestCaseSource(nameof(Kinds))]
        public void Sounds_AreInOrderAndBeforeTheEnd(WinShowKind kind)
        {
            var times = Create(kind).Sounds.Select(sound => sound.Time).ToList();

            CollectionAssert.IsOrdered(times);
            Assert.Less(times.Last(), Create(kind).Duration);
        }

        [TestCase(WinShowKind.Tower, 3.5f)]
        [TestCase(WinShowKind.Carousel, 3.5f)]
        public void WhenFormed_EveryCardHasItsOwnSpotOnTheScreen(WinShowKind kind, float time)
        {
            var cards = CardsAt(Create(kind), time);

            Assert.IsTrue(cards.All(card => card.IsVisible));
            for (int i = 0; i < cards.Count; i++)
            {
                float reach = 0.5f * cards[i].Scale * Mathf.Sqrt((CardWidth * CardWidth) + (CardHeight * CardHeight));
                Assert.Less(Mathf.Abs(cards[i].Position.x) + reach, HalfScreenWidth, $"flyer {i} leaves the side");
                Assert.Less(Mathf.Abs(cards[i].Position.y) + reach, HalfScreenHeight, $"flyer {i} leaves the top or bottom");
                for (int j = 0; j < i; j++)
                    Assert.Greater(Vector2.Distance(cards[i].Position, cards[j].Position), 30f, $"flyers {i} and {j} share a spot");
            }
        }

        [TestCase(WinShowKind.Tower, 9)]
        [TestCase(WinShowKind.Carousel, 3)]
        public void Sounds_OnePerPart(WinShowKind kind, int parts) => Assert.AreEqual(parts, Create(kind).Sounds.Count);

        [TestCase(WinShowKind.Tower, 1f)]
        [TestCase(WinShowKind.Carousel, 0.9f)]
        public void Emblem_IsAllThereAtTheEnd(WinShowKind kind, float scale)
        {
            var show = Create(kind);
            var emblem = show.EmblemAt(show.Duration);

            Assert.AreEqual(1f, emblem.Alpha, 0.001f);
            Assert.AreEqual(scale, emblem.Scale, 0.001f);
            Assert.AreEqual(new Vector2(0f, 60f), emblem.Position);
            Assert.IsFalse(show.EmblemAt(0.5f).IsVisible);
        }

        /// <summary>The tower's lower rows stand in front; the last four cards are its battlements.</summary>
        [Test]
        public void Tower_LastFourCardsAreTheBattlements()
        {
            var cards = CardsAt(Create(WinShowKind.Tower), 3.5f);

            Assert.IsTrue(cards.Skip(48).All(card => Mathf.Approximately(card.Position.y, 230f)));
            Assert.Less(cards.Take(48).Max(card => card.Position.y), 230f);
        }

        [Test]
        public void Carousel_CardsPointOutward()
        {
            var centre = new Vector2(0f, 60f);

            foreach (var card in CardsAt(Create(WinShowKind.Carousel), 3.5f))
            {
                Vector2 up = Quaternion.Euler(0f, 0f, card.Angle) * Vector3.up;
                Assert.Greater(Vector2.Dot(up, (card.Position - centre).normalized), 0.999f);
            }
        }

        [Test]
        public void Fireworks_LastTwelveBurstTogether()
        {
            var show = Create(WinShowKind.Fireworks);

            Assert.AreEqual(12, CardsAt(show, 3.94f).Count(card => card.IsVisible));
            Assert.AreEqual(0, CardsAt(show, 3.95f).Count(card => card.IsVisible));
            Assert.AreEqual(12, LightAt(show, 3.955f).Count(spark => (spark.Shape == SparkShape.Glow) && (spark.Size.x < 260f)),
                "one flash each, still smaller than those of the cards before");
        }

        [Test]
        public void Fireworks_SparksCarryTheCardsSuit()
        {
            var show = Create(WinShowKind.Fireworks);
            float firstBurst = show.Sounds[0].Time;
            var suits = LightAt(show, firstBurst + 0.01f).Select(spark => spark.Shape)
                .Where(shape => (shape != SparkShape.Glow) && (shape != SparkShape.Dot)).Distinct();

            CollectionAssert.AreEqual(new[] { SparkShape.Spade }, suits, "the first card of the deck is a spade");
        }

        [Test]
        public void Fireworks_BurstSounds_KeepTheirDistance()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var sounds = Create(WinShowKind.Fireworks, seed).Sounds;
                for (int i = 1; i < (sounds.Count - 1); i++)
                    Assert.GreaterOrEqual(sounds[i].Time - sounds[i - 1].Time, 0.1499f, $"seed {seed}");
                Assert.AreEqual(3.95f, sounds[sounds.Count - 1].Time);
            }
        }

        [Test]
        public void Fireworks_HasNoEmblem()
        {
            var show = Create(WinShowKind.Fireworks);

            for (float time = 0f; time < 6f; time += 0.1f) Assert.IsFalse(show.EmblemAt(time).IsVisible);
        }
    }
}
