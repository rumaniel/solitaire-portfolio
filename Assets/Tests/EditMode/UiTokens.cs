using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The look's colours that more than one test checks, as the design spec names them.</summary>
    public static class UiTokens
    {
        public static readonly Color32 Accent = new(242, 184, 36, 255);
        public static readonly Color32 OnAccent = new(27, 20, 5, 255);
        public static readonly Color32 Scrim = new(3, 12, 10, 168);
        public static readonly Color32 SecondaryText = new(255, 255, 255, 158);
        public static readonly Color32 TileFill = new(6, 24, 21, 107);
        public static readonly Color32 TileLine = new(255, 255, 255, 23);

        /// <summary>The studio logo's own purple: the splash and the boot screen only.</summary>
        public static readonly Color32 StudioPurple = new(74, 30, 107, 255);
    }
}
