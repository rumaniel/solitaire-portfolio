using System.Collections.Generic;
using Data.Audio;
using UnityEngine;

namespace Component.Celebration
{
    /// <summary>The cards form three rings turning around the emblem, then spin into it.</summary>
    public sealed class CarouselShow : IWinShow
    {
        private readonly struct Ring
        {
            public readonly int First;
            public readonly int Count;
            public readonly float Radius;
            public readonly float CardScale;

            /// <summary>Radians a second; positive turns clockwise.</summary>
            public readonly float Spin;

            public Ring(int first, int count, float radius, float cardScale, float spin)
            {
                First = first;
                Count = count;
                Radius = radius;
                CardScale = cardScale;
                Spin = spin;
            }

            public int Last => (First + Count) - 1;
        }

        private static readonly Ring[] Rings =
        {
            new Ring(0, 8, 182f, 0.76f, 0.62f),
            new Ring(8, 16, 318f, 0.69f, -0.44f),
            new Ring(24, 28, 450f, 0.6f, 0.32f)
        };

        private const float FirstLaunch = 0.12f;
        private const float LaunchStep = 0.046f;
        private const float FlightSeconds = 0.62f;

        private const float EmblemStart = 0.9f;
        private const float EmblemSeconds = 0.5f;
        private const float EmblemScale = 0.72f;
        private const float EmblemGrowth = 0.25f;

        private const float GatherStart = 4.05f;
        private const float GatherSeconds = 0.6f;
        private const float GatherExtraTurn = 2.4f;
        private const float GatherShrink = 0.62f;
        private const float CardsFadeFrom = 0.8f;

        private const float HaloStart = 1f;
        private const float HaloSeconds = 1.5f;
        private const float HaloRadius = 620f;
        private const float HaloAlpha = 0.35f;
        private const float HaloGatherAlpha = 0.5f;
        private const float HaloFadeSeconds = 0.5f;

        private const float FlashStart = 4.35f;
        private const float FlashSeconds = 0.7f;
        private const float FlashRadius = 700f;
        private const float FlashAlpha = 0.9f;

        private static readonly Vector2 Centre = new Vector2(0f, 60f);

        private readonly IReadOnlyList<FlyerStart> flyers;

        public float Duration => 4.75f;
        public float ScrimAlpha => 0.38f;
        public IReadOnlyList<ShowSound> Sounds { get; }

        public CarouselShow(IReadOnlyList<FlyerStart> flyers)
        {
            this.flyers = flyers;
            var sounds = new ShowSound[Rings.Length];
            for (int i = 0; i < sounds.Length; i++)
                sounds[i] = new ShowSound(LaunchTime(Rings[i].Last) + FlightSeconds, AudioCatalog.Win.RingClosed);
            Sounds = sounds;
        }

        public float LaunchTime(int flyer) => FirstLaunch + (LaunchStep * flyer);

        public CardPose CardAt(int flyer, float time)
        {
            float flight = ShowEasing.Progress(time, LaunchTime(flyer), FlightSeconds);
            float gathered = Gathered(time);
            if ((flight <= 0f) || (gathered >= 1f)) return CardPose.Hidden;

            var ring = RingOf(flyer);
            float travelled = ShowEasing.OutCubic(flight);
            float fromTop = ClockwiseFromTop(ring, flyer, time);
            var outward = new Vector2(Mathf.Sin(fromTop), Mathf.Cos(fromTop));
            var start = flyers[flyer];
            return new CardPose(
                Vector2.Lerp(start.Position, Centre + (outward * (ring.Radius * (1f - gathered))), travelled),
                -(fromTop * travelled) * Mathf.Rad2Deg,
                Mathf.Lerp(start.Scale, ring.CardScale, travelled) * (1f - (GatherShrink * gathered)),
                1f - ShowEasing.Progress(gathered, CardsFadeFrom, 1f - CardsFadeFrom),
                isRaised: false);
        }

        public EmblemPose EmblemAt(float time)
        {
            float shown = ShowEasing.Progress(time, EmblemStart, EmblemSeconds);
            if (shown <= 0f) return EmblemPose.Hidden;

            return new EmblemPose(Centre, EmblemScale * ShowEasing.OutBack(shown) * (1f + (EmblemGrowth * Gathered(time))), 1f);
        }

        public void AddLight(float time, List<Spark> behindCards, List<Spark> inFrontOfCards)
        {
            float halo = ((HaloAlpha * ShowEasing.Progress(time, HaloStart, HaloSeconds)) + (HaloGatherAlpha * Gathered(time)))
                * (1f - ShowEasing.Progress(time, Duration, HaloFadeSeconds));
            if (halo > 0f) behindCards.Add(Spark.Glow(Centre, HaloRadius, halo));

            float flash = ShowEasing.Progress(time, FlashStart, FlashSeconds);
            if ((flash > 0f) && (flash < 1f)) inFrontOfCards.Add(Spark.Glow(Centre, FlashRadius, FlashAlpha * ShowEasing.Arch(flash)));
        }

        private static float Gathered(float time) => ShowEasing.InCubic(GatherProgress(time));

        private static float GatherProgress(float time) => ShowEasing.Progress(time, GatherStart, GatherSeconds);

        /// <summary>A card's place on its ring in radians. The rings turn faster as they gather.</summary>
        private static float ClockwiseFromTop(in Ring ring, int flyer, float time)
        {
            float gathering = GatherProgress(time);
            float turned = time + (GatherExtraTurn * gathering * gathering);
            return (((flyer - ring.First) / (float)ring.Count) * 2f * Mathf.PI) + (ring.Spin * turned);
        }

        private static Ring RingOf(int flyer)
        {
            int ring = 0;
            while (flyer > Rings[ring].Last) ring++;
            return Rings[ring];
        }
    }
}
