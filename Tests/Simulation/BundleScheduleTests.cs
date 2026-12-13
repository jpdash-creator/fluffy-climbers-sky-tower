using System;
using System.Collections.Generic;
using FluffyClimbers.Economy;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>The one daily bundle offer (owner 2026-12-12): window, spacing from the other notifications, percent odds and the bundle of the day.</summary>
    public class BundleScheduleTests
    {
        static readonly DateTime Day0 = new DateTime(2026, 12, 12);
        static readonly int[] Seeds = { 1, 7, 12345, 987654321, int.MaxValue };

        [Fact]
        public void StartsInTheWindowAtLeastAnHourFromEveryOtherNotification()
        {
            int[] taken = { BundleSchedule.VipMinute, BundleSchedule.TasksMinute, BundleSchedule.PowerUpMinute, BundleSchedule.EveningMinute, BundleSchedule.LastCallMinute };
            var seen = new HashSet<int>();
            foreach (int seed in Seeds)
                for (int d = 0; d < 1000; d++)
                {
                    DateTime date = Day0.AddDays(d);
                    DateTime start = BundleSchedule.StartLocal(seed, date);
                    Assert.Equal(date, start.Date);
                    int m = (int)start.TimeOfDay.TotalMinutes;
                    Assert.InRange(m, BundleSchedule.FirstStartMinute, BundleSchedule.LastStartMinute);
                    foreach (int t in taken) Assert.True(Math.Abs(m - t) >= BundleSchedule.SpacingMinutes, m + " is too close to " + t);
                    Assert.Equal(start, BundleSchedule.StartLocal(seed, date.AddHours(23)));   // the date decides, not the time of day
                    seen.Add(m);
                }
            Assert.True(seen.Count > 100, "the start time varies: " + seen.Count);
        }

        [Fact]
        public void RunsForExactlySixtyMinutes()
        {
            foreach (int seed in Seeds)
            {
                DateTime start = BundleSchedule.StartLocal(seed, Day0);
                Assert.Equal(0, BundleSchedule.SecondsLeft(seed, start.AddSeconds(-1)));
                Assert.Equal(3600, BundleSchedule.SecondsLeft(seed, start));
                Assert.Equal(900, BundleSchedule.SecondsLeft(seed, start.AddMinutes(45)));
                Assert.Equal(1, BundleSchedule.SecondsLeft(seed, start.AddSeconds(3599.5)));
                Assert.Equal(0, BundleSchedule.SecondsLeft(seed, start.AddMinutes(60)));
                Assert.Equal(0, BundleSchedule.SecondsLeft(seed, start.AddHours(1.5)));
            }
        }

        [Fact]
        public void ThirtyFortyAndFiftyPercentOnFortyThirtyAndThirtyPercentOfDays()
        {
            int n30 = 0, n40 = 0, n50 = 0, total = 0;
            int first = BundleSchedule.DayNumber(Day0);
            foreach (int seed in Seeds)
                for (int d = 0; d < 20000; d++)
                {
                    int p = BundleSchedule.PercentOff(seed, first + d);
                    total++;
                    if (p == 30) n30++;
                    else if (p == 40) n40++;
                    else if (p == 50) n50++;
                    else Assert.Fail("percent " + p);
                }
            Assert.InRange(100.0 * n30 / total, 39.0, 41.0);
            Assert.InRange(100.0 * n40 / total, 29.0, 31.0);
            Assert.InRange(100.0 * n50 / total, 29.0, 31.0);
        }

        [Fact]
        public void TwoDaysInARowNeverGiveTheSameBundle()
        {
            int first = BundleSchedule.DayNumber(Day0);
            foreach (int count in new[] { 2, 3, 6, 100, 2000 })
                foreach (int seed in Seeds)
                {
                    int last = -1;
                    for (int d = 0; d < 3000; d++)
                    {
                        int i = BundleSchedule.BundleIndex(seed, first + d, count);
                        Assert.InRange(i, 0, count - 1);
                        Assert.NotEqual(last, i);
                        last = i;
                    }
                }
            Assert.Equal(0, BundleSchedule.BundleIndex(5, first, 1));
            Assert.Equal(0, BundleSchedule.BundleIndex(5, first, 0));
        }

        [Fact]
        public void DayNumberCountsCalendarDays()
        {
            Assert.Equal(0, BundleSchedule.DayNumber(new DateTime(1970, 1, 1, 23, 59, 59)));
            Assert.Equal(BundleSchedule.DayNumber(Day0) + 1, BundleSchedule.DayNumber(Day0.AddDays(1)));
        }
    }
}
