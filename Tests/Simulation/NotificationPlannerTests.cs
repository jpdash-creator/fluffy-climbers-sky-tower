using System;
using System.Collections.Generic;
using System.Linq;
using FluffyClimbers.Economy;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>The local notification schedule and the permission asks (owner 2026-12-12).</summary>
    public class NotificationPlannerTests
    {
        static readonly DateTime Today = new DateTime(2026, 12, 12);

        static NotificationSnapshot Snap(int hour = 7, int minute = 0)
        {
            return new NotificationSnapshot { Now = Today.AddHours(hour).AddMinutes(minute), BundleSeed = 12345 };
        }

        static List<PlannedNotification> Day(NotificationSnapshot s, int d)
        {
            return NotificationPlanner.Plan(s).Where(n => n.FireLocal.Date == Today.AddDays(d)).ToList();
        }

        static NotificationKind[] Kinds(NotificationSnapshot s, int d) { return Day(s, d).Select(n => n.Kind).OrderBy(k => k).ToArray(); }

        static NotificationKind[] K(params NotificationKind[] kinds) { return kinds.OrderBy(k => k).ToArray(); }

        [Fact]
        public void UnopenedDaysOfTheFirstWeekGetTasksBundleMomoAndLastCall()
        {
            for (int d = 1; d <= 7; d++)
                Assert.Equal(K(NotificationKind.Tasks, NotificationKind.Bundle, NotificationKind.Momo, NotificationKind.LastCall), Kinds(Snap(), d));
        }

        [Fact]
        public void DaysEightToThirtyOnlyMomoAtHalfPastSevenThenNothing()
        {
            NotificationSnapshot s = Snap();
            s.VipClaimsLeft = 90;
            s.VipExpiresLocal = Today.AddDays(90);
            for (int d = 8; d <= 30; d++)
            {
                PlannedNotification n = Assert.Single(Day(s, d));
                Assert.Equal(NotificationKind.Momo, n.Kind);
                Assert.Equal(new TimeSpan(19, 30, 0), n.FireLocal.TimeOfDay);
                Assert.Equal("🐾 Momo misses you", n.Title);
                Assert.Equal("The tower is waiting. Come jump!", n.Body);
            }
            Assert.True(NotificationPlanner.Plan(s).All(n => n.FireLocal.Date <= Today.AddDays(30)));
        }

        [Fact]
        public void TheOpenedDayHasNoTasksAndNoMomo()
        {
            Assert.Equal(K(NotificationKind.Bundle, NotificationKind.LastCall), Kinds(Snap(), 0));
            NotificationSnapshot s = Snap();
            s.PlayedToday = true;
            Assert.Equal(K(NotificationKind.PowerUp, NotificationKind.Bundle, NotificationKind.LastCall), Kinds(s, 0));
            s.PowerUpClaimedToday = true;
            Assert.Equal(K(NotificationKind.Bundle), Kinds(s, 0));
        }

        [Fact]
        public void PastTimesAreNeverPlanned()
        {
            NotificationSnapshot s = Snap(23);
            s.PlayedToday = true;
            Assert.Empty(Day(s, 0));
            Assert.True(NotificationPlanner.Plan(s).All(n => n.FireLocal > s.Now));
        }

        [Fact]
        public void RemoveAdsOwnersGetTheOtherPowerUpText()
        {
            NotificationSnapshot s = Snap();
            s.PlayedToday = true;
            Assert.Equal("Watch a short ad and get a power-up.", Day(s, 0).Single(n => n.Kind == NotificationKind.PowerUp).Body);
            s.AdsRemoved = true;
            Assert.Equal("Your free power-up is waiting.", Day(s, 0).Single(n => n.Kind == NotificationKind.PowerUp).Body);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(50, false)]
        [InlineData(60, true)]
        [InlineData(99, true)]
        [InlineData(100, false)]
        [InlineData(470, true)]
        [InlineData(500, false)]
        public void SoCloseOnlyWithinFortyPointsOfTheNextStep(int points, bool expected)
        {
            NotificationSnapshot s = Snap();
            s.PlayedToday = true;
            s.DailyPoints = points;
            PlannedNotification n = Day(s, 0).SingleOrDefault(x => x.Kind == NotificationKind.SoClose);
            Assert.Equal(expected, n != null);
            if (n != null) Assert.Equal("Just " + (100 - points % 100) + " points to your next daily reward.", n.Body);
        }

        [Fact]
        public void AtMostFourADayAndThePowerUpGoesFirst()
        {
            NotificationSnapshot s = Snap();
            s.PlayedToday = true;
            s.DailyPoints = 90;
            Assert.Equal(4, Day(s, 0).Count);   // power-up, so close, bundle, last call
            s.DeliveredToday = 1;               // the 10:00 one already came
            Assert.Equal(K(NotificationKind.SoClose, NotificationKind.Bundle, NotificationKind.LastCall), Kinds(s, 0));
            s.DeliveredToday = 4;
            Assert.Empty(Day(s, 0));
            Assert.Equal(4, Day(s, 1).Count);   // the count belongs to today only
        }

        [Fact]
        public void VipDoesNotCountInTheLimitAndNeedsClaimsAndTime()
        {
            NotificationSnapshot s = Snap();
            s.VipClaimsLeft = 3;
            s.VipExpiresLocal = Today.AddDays(2).AddHours(8);
            s.DeliveredToday = 4;
            Assert.Equal(K(NotificationKind.Vip), Kinds(s, 0));
            Assert.Equal(5, Day(s, 1).Count);
            Assert.DoesNotContain(NotificationKind.Vip, Kinds(s, 2));   // expired before 09:00
            s.VipClaimedToday = true;
            Assert.Empty(Day(s, 0));
            Assert.Contains(NotificationKind.Vip, Kinds(s, 1));
            s.VipClaimsLeft = 0;
            Assert.DoesNotContain(NotificationKind.Vip, Kinds(s, 1));
        }

        [Fact]
        public void TheBundleFollowsTheScheduleAndSkipsADoneDay()
        {
            NotificationSnapshot s = Snap();
            s.BundleDoneDay = BundleSchedule.DayNumber(Today);
            Assert.DoesNotContain(NotificationKind.Bundle, Kinds(s, 0));
            var variants = new HashSet<string>();
            foreach (PlannedNotification n in NotificationPlanner.Plan(s).Where(x => x.Kind == NotificationKind.Bundle))
            {
                Assert.Equal(BundleSchedule.StartLocal(s.BundleSeed, n.FireLocal), n.FireLocal);
                int off = BundleSchedule.PercentOff(s.BundleSeed, BundleSchedule.DayNumber(n.FireLocal));
                Assert.Contains(off + "%", n.Title + n.Body);
                variants.Add(n.Title.Substring(0, 2));
            }
            Assert.Equal(2, variants.Count);
            s.BundleOffers = false;
            Assert.DoesNotContain(NotificationPlanner.Plan(s), n => n.Kind == NotificationKind.Bundle);
        }

        [Theory]
        [InlineData(false, true, false, true, -1, -1, 100, NotificationAskKind.SystemBox)]   // first ask ever
        [InlineData(false, true, false, true, 100, 100, 100, NotificationAskKind.None)]      // already asked today
        [InlineData(false, true, false, true, 100, 100, 101, NotificationAskKind.SystemBox)]  // next day
        [InlineData(false, true, false, true, 100, 105, 106, NotificationAskKind.SystemBox)]  // day 7, the last one
        [InlineData(false, true, false, true, 100, 106, 107, NotificationAskKind.None)]       // day 8: over
        [InlineData(false, true, false, true, 100, 100, 99, NotificationAskKind.None)]        // clock set back
        [InlineData(false, true, true, true, 100, 100, 102, NotificationAskKind.BellCard)]    // blocked in the phone settings
        [InlineData(false, false, false, true, -1, -1, 100, NotificationAskKind.BellCard)]    // Android 12 and older: there is no box
        [InlineData(true, true, false, true, -1, -1, 100, NotificationAskKind.None)]          // already allowed
        [InlineData(false, true, false, false, -1, -1, 100, NotificationAskKind.None)]        // the player switched the bell off
        public void PermissionAsks(bool allowed, bool needs, bool blocked, bool on, int first, int last, int today, NotificationAskKind expected)
        {
            Assert.Equal(expected, NotificationAsk.Next(allowed, needs, blocked, on, first, last, today));
        }
    }
}
