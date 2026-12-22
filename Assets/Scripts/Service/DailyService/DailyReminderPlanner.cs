using System;
using System.Collections.Generic;
using Model.Daily;
using Service.GameService;

namespace Service.DailyService
{
    /// <summary>Decides which evenings get a Daily Challenge reminder.</summary>
    public static class DailyReminderPlanner
    {
        public const int EveningHour = 20;
        public const int DaysAhead = 7;

        /// <summary>
        /// The next <paramref name="count"/> local evenings whose deal is not cleared. A deal belongs to a UTC day,
        /// so each evening is judged by the UTC day it falls on, not by the local date.
        /// </summary>
        /// <param name="utcOffset">The player's offset from UTC, taken as fixed for the planned days.</param>
        /// <param name="lastCompletedDateKey">UTC day (yyyy-MM-dd) of the last cleared deal, or null.</param>
        public static IReadOnlyList<DailyReminder> Plan(DateTime utcNow, TimeSpan utcOffset,
            string lastCompletedDateKey, int currentStreak, int count = DaysAhead)
        {
            var reminders = new List<DailyReminder>(count);
            var localNow = utcNow + utcOffset;
            var evening = localNow.Date.AddHours(EveningHour);
            if (evening <= localNow) evening = evening.AddDays(1);

            bool hasLast = DailySeed.TryParseDateKey(lastCompletedDateKey, out var lastCompleted);
            while (reminders.Count < count)
            {
                var fireUtc = DateTime.SpecifyKind(evening - utcOffset, DateTimeKind.Utc);
                evening = evening.AddDays(1);

                int daysSinceLast = hasLast ? (fireUtc.Date - lastCompleted).Days : int.MaxValue;
                if (hasLast && (daysSinceLast <= 0)) continue;

                int streakAtRisk = (daysSinceLast == 1) ? currentStreak : 0;
                reminders.Add(new DailyReminder(fireUtc, DailyPuzzle.Number(DailySeed.DateKey(fireUtc)), streakAtRisk));
            }
            return reminders;
        }
    }
}
