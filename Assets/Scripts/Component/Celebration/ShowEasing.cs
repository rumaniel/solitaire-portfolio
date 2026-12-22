using UnityEngine;

namespace Component.Celebration
{
    /// <summary>The easing curves the win shows and the panel opening share. Input and end value are 0 to 1.</summary>
    internal static class ShowEasing
    {
        /// <summary>How far <paramref name="time"/> is into a stretch that starts at <paramref name="start"/>, 0 to 1.</summary>
        public static float Progress(float time, float start, float seconds) => Mathf.Clamp01((time - start) / seconds);

        public static float InCubic(float t) => t * t * t;

        public static float OutCubic(float t) => 1f - InCubic(1f - t);

        public static float InOutQuad(float t) => (t < 0.5f) ? (2f * t * t) : (1f - (2f * (1f - t) * (1f - t)));

        /// <summary>Starts and ends at a standstill.</summary>
        public static float SmoothInOut(float t) => t * t * (3f - (2f * t));

        /// <summary>Overshoots by about 7 % and comes back.</summary>
        public static float OutBack(float t)
        {
            float back = t - 1f;
            return 1f + (2.2f * back * back * back) + (1.2f * back * back);
        }

        /// <summary>Rises from 0 to 1 and returns to 0.</summary>
        public static float Arch(float t) => Mathf.Sin(t * Mathf.PI);
    }
}
