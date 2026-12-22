using System;
using NUnit.Framework;
using Service.DailyService;

namespace Tests.EditMode
{
    /// <summary>Which evenings get a Daily Challenge reminder.</summary>
    [TestFixture]
    public class DailyReminderPlannerTests
    {
        private static readonly TimeSpan Seoul = TimeSpan.FromHours(9);
        private static readonly TimeSpan LosAngeles = TimeSpan.FromHours(-8);

        private static DateTime Utc(int day, int hour) => new DateTime(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

        [Test]
        public void NothingCleared_StartsThisEvening_OnePerDay()
        {
            // 12:00 in Seoul on the 5th; 20:00 there is 11:00 UTC.
            var plan = DailyReminderPlanner.Plan(Utc(5, 3), Seoul, null, 0);

            Assert.AreEqual(DailyReminderPlanner.DaysAhead, plan.Count);
            Assert.AreEqual(Utc(5, 11), plan[0].FireUtc);
            Assert.AreEqual(Utc(6, 11), plan[1].FireUtc);
            Assert.AreEqual(DateTimeKind.Utc, plan[0].FireUtc.Kind);
            Assert.AreEqual(5, plan[0].PuzzleNumber, "the 5th of December is deal 5");
            Assert.AreEqual(6, plan[1].PuzzleNumber);
        }

        [Test]
        public void EveningAlreadyPassed_StartsTomorrow()
        {
            // 21:00 in Seoul on the 5th.
            var plan = DailyReminderPlanner.Plan(Utc(5, 12), Seoul, null, 0);

            Assert.AreEqual(Utc(6, 11), plan[0].FireUtc);
        }

        [Test]
        public void TodayCleared_SkipsToday_AndTomorrowCarriesTheStreak()
        {
            var plan = DailyReminderPlanner.Plan(Utc(5, 3), Seoul, "2026-12-05", 4);

            Assert.AreEqual(Utc(6, 11), plan[0].FireUtc);
            Assert.AreEqual(4, plan[0].StreakAtRisk);
            Assert.AreEqual(0, plan[1].StreakAtRisk, "a day later the streak is already lost");
        }

        [Test]
        public void YesterdayCleared_TonightCarriesTheStreak()
        {
            var plan = DailyReminderPlanner.Plan(Utc(5, 3), Seoul, "2026-12-04", 2);

            Assert.AreEqual(Utc(5, 11), plan[0].FireUtc);
            Assert.AreEqual(2, plan[0].StreakAtRisk);
        }

        [Test]
        public void OldCompletion_NoStreakToKeep()
        {
            var plan = DailyReminderPlanner.Plan(Utc(5, 3), Seoul, "2026-12-01", 3);

            Assert.AreEqual(Utc(5, 11), plan[0].FireUtc);
            Assert.AreEqual(0, plan[0].StreakAtRisk);
        }

        [Test]
        public void WestOfUtc_EveningBelongsToTheNextUtcDay()
        {
            // 10:00 in Los Angeles on the 5th (18:00 UTC); 20:00 there is 04:00 UTC on the 6th, deal 6.
            var plan = DailyReminderPlanner.Plan(Utc(5, 18), LosAngeles, "2026-12-05", 7);

            Assert.AreEqual(Utc(6, 4), plan[0].FireUtc);
            Assert.AreEqual(6, plan[0].PuzzleNumber);
            Assert.AreEqual(7, plan[0].StreakAtRisk, "deal 5 is cleared, so tonight's deal 6 keeps the streak");
        }

        [Test]
        public void WestOfUtc_TonightsDealAlreadyCleared_IsSkipped()
        {
            // 17:00 in Los Angeles on the 5th is 01:00 UTC on the 6th: deal 6 is open and already cleared.
            var plan = DailyReminderPlanner.Plan(Utc(6, 1), LosAngeles, "2026-12-06", 1);

            Assert.AreEqual(Utc(7, 4), plan[0].FireUtc);
            Assert.AreEqual(7, plan[0].PuzzleNumber);
        }
    }
}
