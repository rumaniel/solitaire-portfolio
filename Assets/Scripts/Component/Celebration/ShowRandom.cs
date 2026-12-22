using UnityEngine;

namespace Component.Celebration
{
    internal static class ShowRandom
    {
        /// <summary>A value between <paramref name="min"/> and <paramref name="max"/> from a seeded source.</summary>
        public static float Range(this System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
