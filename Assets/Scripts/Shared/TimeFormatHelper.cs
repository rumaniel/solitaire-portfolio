using System;

namespace Shared
{
    /// <summary>
    /// Elapsed-time string formatting used across scenes (HUD, panels, Lobby
    /// tile, share text). Lives in Shared so Lobby views don't have to
    /// reach into Scene.Ingame for a pure formatter.
    /// </summary>
    public static class TimeFormatHelper
    {
        /// <summary>Width of one digit cell in <see cref="FormatFixedWidth"/>, as a TextMeshPro mspace value.</summary>
        public const string DigitWidth = "0.6em";

        private const string DigitRunOpen = "<mspace=" + DigitWidth + ">";
        private const string DigitRunClose = "</mspace>";

        /// <summary>
        /// Formats elapsed seconds as "h:mm:ss" when >= 1 hour, otherwise "m:ss".
        /// </summary>
        public static string Format(float seconds)
        {
            var ts = TimeSpan.FromSeconds(seconds);
            return ts.TotalHours >= 1
                ? ts.ToString(@"h\:mm\:ss")
                : ts.ToString(@"m\:ss");
        }

        /// <summary>
        /// Same text as <see cref="Format"/>, with each digit run in a TextMeshPro mspace tag so a ticking value does not shift sideways.
        /// </summary>
        public static string FormatFixedWidth(float seconds)
        {
            return DigitRunOpen + Format(seconds).Replace(":", DigitRunClose + ":" + DigitRunOpen) + DigitRunClose;
        }
    }
}
