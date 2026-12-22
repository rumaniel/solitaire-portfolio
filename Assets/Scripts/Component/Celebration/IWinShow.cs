using System.Collections.Generic;

namespace Component.Celebration
{
    /// <summary>
    /// A win show as a function of time: the same flyers, seed and time always give the same picture, so a frame can be
    /// tested, repeated and jumped to. Positions are in stage coordinates: the screen centre is the origin and up is positive.
    /// </summary>
    public interface IWinShow
    {
        /// <summary>When the result panel opens, in seconds. No card is left by then.</summary>
        float Duration { get; }

        /// <summary>How dark the table gets behind the show, 0 to 1.</summary>
        float ScrimAlpha { get; }

        /// <summary>The show's sounds in order of time.</summary>
        IReadOnlyList<ShowSound> Sounds { get; }

        /// <summary>When a flyer leaves its pile; never earlier than the flyer before it.</summary>
        float LaunchTime(int flyer);

        CardPose CardAt(int flyer, float time);

        /// <summary>Hidden for a show that has no emblem.</summary>
        EmblemPose EmblemAt(float time);

        /// <summary>Adds the light and the sparks of a moment; they go on for a while after <see cref="Duration"/>.</summary>
        void AddLight(float time, List<Spark> behindCards, List<Spark> inFrontOfCards);
    }
}
