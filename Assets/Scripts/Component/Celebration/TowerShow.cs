using System;
using System.Collections.Generic;
using Data.Audio;
using UnityEngine;

namespace Component.Celebration
{
    /// <summary>The cards are laid like bricks into a tower with battlements, shine once and shrink into the emblem.</summary>
    public sealed class TowerShow : IWinShow
    {
        private const float FirstLaunch = 0.12f;
        private const float LaunchStep = 0.052f;
        private const float FlightSeconds = 0.5f;
        private const float MaxBend = 260f;
        private const float MaxTilt = 1.5f * Mathf.Rad2Deg;

        private const int Columns = 6;
        private const int Rows = 8;
        private const int WallCards = Columns * Rows;
        private const float CardScale = 0.79f;
        private const float ColumnStep = 117f;
        private const float RowStep = 106f;
        private const float BottomRowY = -630f;
        private const float BattlementStep = 196f;
        private const float BattlementY = 230f;

        private const float LandingPop = 0.07f;
        private const float LandingSeconds = 0.16f;

        private const float ShineStart = 3.45f;
        private const float ShineSeconds = 0.6f;
        private const float ShineAlpha = 0.75f;

        private const float ShrinkStart = 4.2f;
        private const float ShrinkSeconds = 0.6f;
        private const float ShrunkScale = 0.22f;
        private const float CardsFadeFrom = 0.7f;
        private const float EmblemFrom = 0.6f;

        private const float GlowStart = 4.5f;
        private const float GlowSeconds = 0.7f;
        private const float GlowRadius = 620f;

        private static readonly Vector2 TowerCentre = new Vector2(0f, -210f);
        private static readonly Vector2 EmblemPosition = new Vector2(0f, 60f);
        private static readonly Vector2 ShineSize = new Vector2(880f, 320f);
        private const float ShineFromY = -740f;
        private const float ShineToY = 360f;

        private readonly IReadOnlyList<FlyerStart> flyers;
        private readonly float[] bends;
        private readonly float[] tilts;

        public float Duration => 4.95f;
        public float ScrimAlpha => 0.3f;
        public IReadOnlyList<ShowSound> Sounds { get; }

        public TowerShow(IReadOnlyList<FlyerStart> flyers, int seed)
        {
            this.flyers = flyers;
            var random = new System.Random(seed);
            bends = new float[flyers.Count];
            tilts = new float[flyers.Count];
            for (int i = 0; i < flyers.Count; i++)
            {
                bends[i] = random.Range(-MaxBend, MaxBend);
                tilts[i] = random.Range(-MaxTilt, MaxTilt);
            }

            Sounds = RowSounds();
        }

        public float LaunchTime(int flyer) => FirstLaunch + (LaunchStep * flyer);

        public CardPose CardAt(int flyer, float time)
        {
            float flight = (time - LaunchTime(flyer)) / FlightSeconds;
            if (flight <= 0f) return CardPose.Hidden;
            return (flight < 1f) ? FlyingAt(flyer, flight) : LaidAt(flyer, time);
        }

        public EmblemPose EmblemAt(float time)
        {
            float shown = ShowEasing.Progress(ShrinkProgress(time), EmblemFrom, 1f - EmblemFrom);
            return new EmblemPose(EmblemPosition, Mathf.Lerp(0.8f, 1f, shown), Mathf.Clamp01(shown / 0.75f));
        }

        public void AddLight(float time, List<Spark> behindCards, List<Spark> inFrontOfCards)
        {
            float shine = ShowEasing.Progress(time, ShineStart, ShineSeconds);
            if ((shine > 0f) && (shine < 1f))
                inFrontOfCards.Add(new Spark(SparkShape.Glow, new Vector2(0f, Mathf.Lerp(ShineFromY, ShineToY, shine)), ShineSize, 0f,
                    new Color(1f, 1f, 1f, ShineAlpha)));

            float glow = ShowEasing.Progress(time, GlowStart, GlowSeconds);
            if ((glow > 0f) && (glow < 1f)) inFrontOfCards.Add(Spark.Glow(EmblemPosition, GlowRadius, ShowEasing.Arch(glow)));
        }

        private CardPose FlyingAt(int flyer, float flight)
        {
            float travelled = ShowEasing.InOutQuad(flight);
            float swing = ShowEasing.Arch(flight);
            var start = flyers[flyer];
            var position = Vector2.Lerp(start.Position, SlotOf(flyer), travelled) + new Vector2(swing * bends[flyer], 0f);
            float angle = tilts[flyer] * (1f - travelled) * swing * 2f;
            return new CardPose(position, angle, Mathf.Lerp(start.Scale, CardScale, travelled), 1f, isRaised: true);
        }

        private CardPose LaidAt(int flyer, float time)
        {
            float shrink = ShrinkProgress(time);
            float eased = ShowEasing.InCubic(shrink);
            float towerScale = Mathf.Lerp(1f, ShrunkScale, eased);
            var towerPosition = Vector2.Lerp(TowerCentre, EmblemPosition, eased);
            float landing = ShowEasing.Progress(time, LaunchTime(flyer) + FlightSeconds, LandingSeconds);
            float pop = 1f + (LandingPop * ShowEasing.Arch(landing));

            return new CardPose(
                towerPosition + ((SlotOf(flyer) - TowerCentre) * towerScale),
                0f,
                CardScale * pop * towerScale,
                1f - ShowEasing.Progress(shrink, CardsFadeFrom, 1f - CardsFadeFrom),
                isRaised: false);
        }

        private static float ShrinkProgress(float time) => ShowEasing.Progress(time, ShrinkStart, ShrinkSeconds);

        private static Vector2 SlotOf(int flyer)
        {
            if (flyer >= WallCards)
                return new Vector2(((flyer - WallCards) - 1.5f) * BattlementStep, BattlementY);

            return new Vector2(((flyer % Columns) - 2.5f) * ColumnStep, BottomRowY + ((flyer / Columns) * RowStep));
        }

        /// <summary>One sound as the last card of each row lands, the battlements counting as a row.</summary>
        private ShowSound[] RowSounds()
        {
            var sounds = new ShowSound[Rows + 1];
            for (int row = 0; row <= Rows; row++)
            {
                int lastOfRow = Math.Min(((row + 1) * Columns), FlyerDeck.Count) - 1;
                sounds[row] = new ShowSound(LaunchTime(lastOfRow) + FlightSeconds, AudioCatalog.Win.RowPlaced);
            }

            return sounds;
        }
    }
}
