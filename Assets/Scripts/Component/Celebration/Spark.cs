using UnityEngine;

namespace Component.Celebration
{
    /// <summary>One small picture of a <see cref="SparkGraphic"/>: a suit, a dot or a glow.</summary>
    public readonly struct Spark
    {
        public SparkShape Shape { get; }
        public Vector2 Position { get; }
        public Vector2 Size { get; }

        /// <summary>Degrees, counter-clockwise.</summary>
        public float Angle { get; }

        public Color Color { get; }

        public Spark(SparkShape shape, Vector2 position, Vector2 size, float angle, Color color)
        {
            Shape = shape;
            Position = position;
            Size = size;
            Angle = angle;
            Color = color;
        }

        /// <summary>A round glow in its own colours.</summary>
        public static Spark Glow(Vector2 position, float radius, float alpha)
            => new Spark(SparkShape.Glow, position, new Vector2(radius * 2f, radius * 2f), 0f, new Color(1f, 1f, 1f, alpha));
    }
}
