using System;
using System.Globalization;

namespace Service.DailyService
{
    /// <summary>Numbers the Daily Challenges from the game's first public day, so a shared result names its deal
    /// without a date.</summary>
    public static class DailyPuzzle
    {
        /// <summary>The UTC day of Daily Challenge #1. Changing it renumbers every result already shared.</summary>
        public static readonly DateTime FirstDay = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>The number of the deal of <paramref name="dateKey"/> (yyyy-MM-dd, UTC).</summary>
        public static int Number(string dateKey)
        {
            var day = DateTime.ParseExact(dateKey, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
            return (day - FirstDay).Days + 1;
        }
    }
}
