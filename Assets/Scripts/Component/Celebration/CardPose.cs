using UnityEngine;

namespace Component.Celebration
{
    /// <summary>Where one card of a win show is at one moment.</summary>
    public readonly struct CardPose
    {
        /// <summary>Not on the stage: not launched yet, or gone.</summary>
        public static readonly CardPose Hidden = default;

        public Vector2 Position { get; }

        /// <summary>Degrees, counter-clockwise.</summary>
        public float Angle { get; }

        public float Scale { get; }
        public float Alpha { get; }

        /// <summary>Drawn above the cards that have settled.</summary>
        public bool IsRaised { get; }

        public bool IsVisible => Alpha > 0f;

        public CardPose(Vector2 position, float angle, float scale, float alpha, bool isRaised)
        {
            Position = position;
            Angle = angle;
            Scale = scale;
            Alpha = alpha;
            IsRaised = isRaised;
        }
    }
}
