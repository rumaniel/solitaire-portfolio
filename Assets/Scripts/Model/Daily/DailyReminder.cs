using System;

namespace Model.Daily
{
    /// <summary>One evening reminder for a Daily Challenge that is not cleared yet.</summary>
    public sealed class DailyReminder : IEquatable<DailyReminder>
    {
        public DateTime FireUtc { get; }
        public int PuzzleNumber { get; }

        /// <summary>The streak the deal would extend; 0 when there is none to keep.</summary>
        public int StreakAtRisk { get; }

        public DailyReminder(DateTime fireUtc, int puzzleNumber, int streakAtRisk)
        {
            FireUtc = fireUtc;
            PuzzleNumber = puzzleNumber;
            StreakAtRisk = streakAtRisk;
        }

        public bool Equals(DailyReminder other)
            => (other != null)
               && (FireUtc == other.FireUtc)
               && (PuzzleNumber == other.PuzzleNumber)
               && (StreakAtRisk == other.StreakAtRisk);

        public override bool Equals(object obj) => Equals(obj as DailyReminder);

        public override int GetHashCode() => HashCode.Combine(FireUtc, PuzzleNumber, StreakAtRisk);
    }
}
