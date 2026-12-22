using UnityEngine;

namespace Component.Card
{
    /// <summary>Root scale, Z tilt and shadow offset a card shows at rest or while lifted by a drag.</summary>
    public readonly struct CardLiftPose
    {
        public float Scale { get; }
        public float AngleZ { get; }
        public Vector2 ShadowOffset { get; }

        private CardLiftPose(float scale, float angleZ, Vector2 shadowOffset)
        {
            Scale = scale;
            AngleZ = angleZ;
            ShadowOffset = shadowOffset;
        }

        /// <summary>Resting pose: unit scale, no tilt.</summary>
        public static CardLiftPose Rest(Vector2 restShadowOffset) => new CardLiftPose(1f, 0f, restShadowOffset);

        /// <summary>Lifted pose; <paramref name="tilt"/> false keeps the card upright (runs never tilt).</summary>
        public static CardLiftPose Lifted(bool tilt, float liftScale, float liftAngle, Vector2 liftedShadowOffset)
            => new CardLiftPose(liftScale, tilt ? liftAngle : 0f, liftedShadowOffset);
    }
}
