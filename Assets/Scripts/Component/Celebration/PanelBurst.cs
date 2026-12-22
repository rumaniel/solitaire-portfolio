using System.Collections.Generic;
using UnityEngine;

namespace Component.Celebration
{
    /// <summary>The suits that burst once from behind a result panel as it opens, as a function of time.</summary>
    public sealed class PanelBurst
    {
        /// <summary>The last piece is gone by then, in seconds.</summary>
        public const float Duration = LongestLife;

        private const int PieceCount = 70;
        private const float SlowestSpeed = 900f;
        private const float FastestSpeed = 2400f;
        private const float Drag = 2.1f;
        private const float Gravity = 620f;
        private const float SmallestSize = 26f;
        private const float LargestSize = 52f;
        private const float ShortestLife = 1.5f;
        private const float LongestLife = 2.3f;
        private const float FadeSeconds = 0.5f;
        private const float FastestSpin = 4f;

        private static readonly Vector2 Origin = new Vector2(0f, 30f);

        private readonly struct Piece
        {
            public readonly float Direction;
            public readonly float Speed;
            public readonly float Life;
            public readonly float Size;
            public readonly float Spin;

            public Piece(System.Random random)
            {
                Direction = random.Range(0f, 2f * Mathf.PI);
                Speed = random.Range(SlowestSpeed, FastestSpeed);
                Life = random.Range(ShortestLife, LongestLife);
                Size = random.Range(SmallestSize, LargestSize);
                Spin = random.Range(-FastestSpin, FastestSpin);
            }
        }

        private readonly Piece[] pieces = new Piece[PieceCount];

        public PanelBurst(int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < pieces.Length; i++) pieces[i] = new Piece(random);
        }

        /// <summary>Adds the pieces still alive at a moment after the panel started to open.</summary>
        public void AddPieces(float time, List<Spark> sparks)
        {
            float travelled = (1f - Mathf.Exp(-Drag * time)) / Drag;
            float fallen = 0.5f * Gravity * time * time;
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = pieces[i];
                if (time >= piece.Life) continue;

                var direction = new Vector2(Mathf.Cos(piece.Direction), Mathf.Sin(piece.Direction));
                var position = Origin + (direction * (piece.Speed * travelled)) + (Vector2.down * fallen);
                var (shape, color) = LookOf(i);
                color.a = Mathf.Clamp01((piece.Life - time) / FadeSeconds);
                sparks.Add(new Spark(shape, position, new Vector2(piece.Size, piece.Size),
                    (piece.Direction + (piece.Spin * time)) * Mathf.Rad2Deg, color));
            }
        }

        private static (SparkShape shape, Color color) LookOf(int piece) => (piece % 4) switch
        {
            0 => (SparkShape.Spade, ShowColors.Gold),
            1 => (SparkShape.Diamond, ShowColors.Ivory),
            2 => (SparkShape.Heart, ShowColors.Red),
            _ => (SparkShape.Club, ShowColors.Gold)
        };
    }
}
