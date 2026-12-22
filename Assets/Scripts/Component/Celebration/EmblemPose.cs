using UnityEngine;

namespace Component.Celebration
{
    /// <summary>Where the brand emblem of a win show is at one moment. Scale 1 is its size on the win panel.</summary>
    public readonly struct EmblemPose
    {
        public static readonly EmblemPose Hidden = default;

        public Vector2 Position { get; }
        public float Scale { get; }
        public float Alpha { get; }

        public bool IsVisible => Alpha > 0f;

        public EmblemPose(Vector2 position, float scale, float alpha)
        {
            Position = position;
            Scale = scale;
            Alpha = alpha;
        }
    }
}
