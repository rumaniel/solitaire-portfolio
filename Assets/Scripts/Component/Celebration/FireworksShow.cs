using System.Collections.Generic;
using System.Linq;
using Data.Audio;
using Model.Card;
using UnityEngine;

namespace Component.Celebration
{
    /// <summary>The cards fly up and burst into sparks of their own suit, the last twelve all at once.</summary>
    public sealed class FireworksShow : IWinShow
    {
        private const int FinaleCards = 12;
        private const int SingleCards = FlyerDeck.Count - FinaleCards;

        private const float FirstLaunch = 0.2f;
        private const float LaunchStep = 0.078f;
        private const float ShortestFlight = 0.5f;
        private const float LongestFlight = 0.62f;
        private const float FinaleLaunch = 3.3f;
        private const float FinaleLaunchStep = 0.02f;
        private const float FinaleBurst = 3.95f;

        private const float BurstScale = 0.72f;
        private const float FlightArc = 90f;
        private const float MaxSpin = 2.5f * Mathf.Rad2Deg;
        private const float TrailRadius = 150f;
        private const float TrailAlpha = 0.75f;

        private const float FlashSeconds = 0.28f;
        private const float FlashRadius = 120f;
        private const float FlashGrowth = 900f;

        private const int SparksPerCard = 24;
        private const float DotShare = 0.45f;
        private const float DotSize = 0.47f;
        private const float Drag = 2.9f;
        private const float Reach = 1.35f;
        private const float Gravity = 300f;
        private const float FadeShare = 0.55f;
        private const float ShortestLife = 0.8f;
        private const float LongestLife = 1.4f;

        private const float BurstSoundGap = 0.15f;

        private static readonly Rect SingleArea = Rect.MinMaxRect(-410f, -550f, 410f, 530f);
        private static readonly Vector2 FinaleCentre = new Vector2(0f, 30f);
        private static readonly Vector2 FinaleRadius = new Vector2(330f, 400f);

        private static readonly Color[] RedCardColors = { ShowColors.Red, ShowColors.Pink, ShowColors.Gold };
        private static readonly Color[] BlackCardColors = { ShowColors.Gold, ShowColors.Ivory, ShowColors.Mint };

        private readonly struct SparkPath
        {
            public readonly Vector2 Velocity;
            public readonly float Life;
            public readonly float Size;
            public readonly float Spin;
            public readonly bool IsDot;
            public readonly Color Color;

            public SparkPath(System.Random random, bool inFinale, Color[] colors)
            {
                float direction = random.Range(0f, 2f * Mathf.PI);
                float speed = inFinale ? random.Range(560f, 1320f) : random.Range(430f, 1050f);
                Velocity = new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * speed;
                Life = random.Range(ShortestLife, LongestLife);
                Size = random.Range(14f, 38f);
                Spin = random.Range(-4f, 4f) * Mathf.Rad2Deg;
                IsDot = random.NextDouble() < DotShare;
                Color = colors[random.Next(colors.Length)];
            }
        }

        private readonly struct Rocket
        {
            public readonly Vector2 Target;
            public readonly float BurstTime;
            public readonly float Spin;
            public readonly SparkShape Suit;
            public readonly SparkPath[] Sparks;

            public Rocket(Vector2 target, float burstTime, float spin, SparkShape suit, SparkPath[] sparks)
            {
                Target = target;
                BurstTime = burstTime;
                Spin = spin;
                Suit = suit;
                Sparks = sparks;
            }
        }

        private readonly IReadOnlyList<FlyerStart> flyers;
        private readonly Rocket[] rockets;

        public float Duration => 5f;
        public float ScrimAlpha => 0.5f;
        public IReadOnlyList<ShowSound> Sounds { get; }

        public FireworksShow(IReadOnlyList<FlyerStart> flyers, int seed)
        {
            this.flyers = flyers;
            var random = new System.Random(seed);
            rockets = new Rocket[flyers.Count];
            for (int i = 0; i < rockets.Length; i++) rockets[i] = Load(i, random);
            Sounds = BurstSounds();
        }

        public float LaunchTime(int flyer) => (flyer < SingleCards)
            ? (FirstLaunch + (LaunchStep * flyer))
            : (FinaleLaunch + (FinaleLaunchStep * (flyer - SingleCards)));

        public CardPose CardAt(int flyer, float time)
        {
            float flight = FlightOf(flyer, time);
            if ((flight <= 0f) || (flight >= 1f)) return CardPose.Hidden;

            var start = flyers[flyer];
            var rocket = rockets[flyer];
            float travelled = ShowEasing.OutCubic(flight);
            return new CardPose(
                Vector2.Lerp(start.Position, rocket.Target, travelled) + new Vector2(0f, FlightArc * ShowEasing.Arch(flight)),
                rocket.Spin * travelled,
                Mathf.Lerp(start.Scale, BurstScale, flight),
                1f,
                isRaised: true);
        }

        public EmblemPose EmblemAt(float time) => EmblemPose.Hidden;

        public void AddLight(float time, List<Spark> behindCards, List<Spark> inFrontOfCards)
        {
            for (int i = 0; i < rockets.Length; i++)
            {
                var card = CardAt(i, time);
                if (card.IsVisible) behindCards.Add(Spark.Glow(card.Position, TrailRadius, TrailAlpha * FlightOf(i, time)));

                float sinceBurst = time - rockets[i].BurstTime;
                if ((sinceBurst >= 0f) && (sinceBurst < LongestLife)) AddBurst(rockets[i], sinceBurst, inFrontOfCards);
            }
        }

        private float FlightOf(int flyer, float time)
        {
            float launch = LaunchTime(flyer);
            return ShowEasing.Progress(time, launch, rockets[flyer].BurstTime - launch);
        }

        private static void AddBurst(in Rocket rocket, float seconds, List<Spark> sparks)
        {
            if (seconds < FlashSeconds)
                sparks.Add(Spark.Glow(rocket.Target, FlashRadius + (FlashGrowth * seconds), 1f - (seconds / FlashSeconds)));

            float travelled = Reach * ((1f - Mathf.Exp(-Drag * seconds)) / Drag);
            var fallen = Vector2.down * (0.5f * Gravity * seconds * seconds);
            foreach (var path in rocket.Sparks)
            {
                if (seconds >= path.Life) continue;

                var color = path.Color;
                color.a = Mathf.Clamp01((path.Life - seconds) / (path.Life * FadeShare));
                float size = path.IsDot ? (path.Size * DotSize) : path.Size;
                sparks.Add(new Spark(path.IsDot ? SparkShape.Dot : rocket.Suit, rocket.Target + (path.Velocity * travelled) + fallen,
                    new Vector2(size, size), path.Spin * seconds, color));
            }
        }

        private Rocket Load(int flyer, System.Random random)
        {
            bool inFinale = flyer >= SingleCards;
            var suit = flyers[flyer].Card.Suit;
            var colors = ((suit == Suit.Heart) || (suit == Suit.Diamond)) ? RedCardColors : BlackCardColors;
            var sparks = new SparkPath[SparksPerCard];
            for (int i = 0; i < sparks.Length; i++) sparks[i] = new SparkPath(random, inFinale, colors);

            return new Rocket(
                inFinale ? FinaleSpot(flyer - SingleCards) : SingleSpot(random),
                inFinale ? FinaleBurst : (LaunchTime(flyer) + random.Range(ShortestFlight, LongestFlight)),
                random.Range(-MaxSpin, MaxSpin),
                ShapeOf(suit),
                sparks);
        }

        private static Vector2 SingleSpot(System.Random random)
            => new Vector2(random.Range(SingleArea.xMin, SingleArea.xMax), random.Range(SingleArea.yMin, SingleArea.yMax));

        private static Vector2 FinaleSpot(int index)
        {
            float angle = (index / (float)FinaleCards) * 2f * Mathf.PI;
            return FinaleCentre + new Vector2(Mathf.Cos(angle) * FinaleRadius.x, Mathf.Sin(angle) * FinaleRadius.y);
        }

        private static SparkShape ShapeOf(Suit suit) => suit switch
        {
            Suit.Heart => SparkShape.Heart,
            Suit.Diamond => SparkShape.Diamond,
            Suit.Club => SparkShape.Club,
            _ => SparkShape.Spade
        };

        /// <summary>Single bursts come about thirteen a second; a sound for each would run together, so they keep a gap.</summary>
        private ShowSound[] BurstSounds()
        {
            var sounds = new List<ShowSound>();
            float next = 0f;
            foreach (float burst in rockets.Take(SingleCards).Select(rocket => rocket.BurstTime).OrderBy(time => time))
            {
                if (burst < next) continue;
                sounds.Add(new ShowSound(burst, AudioCatalog.Win.CardBurst));
                next = burst + BurstSoundGap;
            }

            sounds.Add(new ShowSound(FinaleBurst, AudioCatalog.Win.Finale));
            return sounds.ToArray();
        }
    }
}
