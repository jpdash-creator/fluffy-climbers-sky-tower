using System;
using System.Collections.Generic;

namespace FluffyClimbers.Economy
{
    /// <summary>What a local notification is about. The glue picks the large icon from it.</summary>
    public enum NotificationKind { Vip, Tasks, PowerUp, SoClose, Momo, LastCall, Bundle }

    /// <summary>One local notification to schedule.</summary>
    public sealed class PlannedNotification
    {
        public DateTime FireLocal;
        public string Title, Body;
        public NotificationKind Kind;
    }

    /// <summary>Everything the plan depends on, read from the save at the moment the game leaves the screen. All times are local.</summary>
    public sealed class NotificationSnapshot
    {
        /// <summary>The moment of planning. Its day is the day the game was opened last; every later day of the plan is an unopened day.</summary>
        public DateTime Now;
        public int BundleSeed;
        /// <summary><see cref="BundleSchedule.DayNumber"/> of the last daily offer that was bought or closed, 0 = none.</summary>
        public int BundleDoneDay;
        /// <summary>False = there is no daily offer to announce.</summary>
        public bool BundleOffers = true;
        /// <summary>A run was played today.</summary>
        public bool PlayedToday;
        public int DailyPoints;
        public bool PowerUpClaimedToday;
        public bool AdsRemoved;
        public bool VipClaimedToday;
        /// <summary>End of the running subscription; MinValue when there is none.</summary>
        public DateTime VipExpiresLocal = DateTime.MinValue;
        public int VipClaimsLeft;
        /// <summary>Notifications (the VIP one not counted) already shown today.</summary>
        public int DeliveredToday;
    }

    /// <summary>
    /// The local notification schedule (owner 2026-12-12). Pure logic without a clock of its own: the whole plan of the next 30 days follows from the snapshot.
    /// Days 0 to 7 get the full set, days 8 to 30 only the evening "Momo misses you", later nothing. At most <see cref="DailyLimit"/> a day, the VIP one not counted.
    /// </summary>
    public static class NotificationPlanner
    {
        public const int FullDays = 7, LastDay = 30, DailyLimit = 4;
        public const int DailyStep = 100, DailyTop = 500, CloseEnough = 40;

        public static List<PlannedNotification> Plan(NotificationSnapshot s)
        {
            var all = new List<PlannedNotification>();
            if (s == null) return all;
            var day = new List<PlannedNotification>(6);
            for (int d = 0; d <= LastDay; d++)
            {
                day.Clear();
                PlanDay(s, d, day);
                Limit(day, DailyLimit - (d == 0 ? Math.Max(0, s.DeliveredToday) : 0));
                day.Sort((a, b) => a.FireLocal.CompareTo(b.FireLocal));
                all.AddRange(day);
            }
            return all;
        }

        static void PlanDay(NotificationSnapshot s, int d, List<PlannedNotification> day)
        {
            DateTime date = s.Now.Date.AddDays(d);
            bool today = d == 0;
            if (d > FullDays)
            {
                Momo(s, date, day);
                return;
            }

            DateTime vip = date.AddMinutes(BundleSchedule.VipMinute);
            if (s.VipClaimsLeft > 0 && vip < s.VipExpiresLocal && !(today && s.VipClaimedToday))
                Add(s, day, vip, NotificationKind.Vip, "👑 Your VIP gift is ready", "Claim today's subscriber reward.");

            if (!today)
                Add(s, day, date.AddMinutes(BundleSchedule.TasksMinute), NotificationKind.Tasks, "🎯 Fresh tasks are here!", "30 new tasks. Fill the track for coins, gems and a power-up.");

            bool powerUpOpen = !(today && s.PowerUpClaimedToday);
            if (today && s.PlayedToday && powerUpOpen)
                Add(s, day, date.AddMinutes(BundleSchedule.PowerUpMinute), NotificationKind.PowerUp, "⚡ Free power-up today",
                    s.AdsRemoved ? "Your free power-up is waiting." : "Watch a short ad and get a power-up.");

            if (!today) Momo(s, date, day);
            else if (s.PlayedToday)
            {
                int need = PointsToNextStep(s.DailyPoints);
                if (need > 0 && need <= CloseEnough)
                    Add(s, day, date.AddMinutes(BundleSchedule.EveningMinute), NotificationKind.SoClose, "🌟 So close!", "Just " + need + " points to your next daily reward.");
            }

            if (powerUpOpen)
                Add(s, day, date.AddMinutes(BundleSchedule.LastCallMinute), NotificationKind.LastCall, "⏰ Last call for your power-up", "Claim it before midnight.");

            int number = BundleSchedule.DayNumber(date);
            if (s.BundleOffers && number > s.BundleDoneDay)
            {
                DateTime start = BundleSchedule.StartLocal(s.BundleSeed, date);
                int off = BundleSchedule.PercentOff(s.BundleSeed, number);
                if (BundleSchedule.TextVariant(s.BundleSeed, number) == 0)
                    Add(s, day, start, NotificationKind.Bundle, "🔥 " + off + "% off for 60 minutes!", "A surprise bundle is waiting for Momo. Grab it before it's gone.");
                else
                    Add(s, day, start, NotificationKind.Bundle, "🎁 Momo found a deal!", "A bundle is " + off + "% off right now. 60 minutes only.");
            }
        }

        /// <summary>Points missing to the next daily reward step; 0 when the track is full.</summary>
        public static int PointsToNextStep(int points)
        {
            if (points < 0) points = 0;
            if (points >= DailyTop) return 0;
            return (points / DailyStep + 1) * DailyStep - points;
        }

        static void Momo(NotificationSnapshot s, DateTime date, List<PlannedNotification> day)
        {
            Add(s, day, date.AddMinutes(BundleSchedule.EveningMinute), NotificationKind.Momo, "🐾 Momo misses you", "The tower is waiting. Come jump!");
        }

        static void Add(NotificationSnapshot s, List<PlannedNotification> day, DateTime fire, NotificationKind kind, string title, string body)
        {
            if (fire <= s.Now) return;
            day.Add(new PlannedNotification { FireLocal = fire, Kind = kind, Title = title, Body = body });
        }

        /// <summary>Drops notifications until at most <paramref name="limit"/> besides the VIP one are left: the 14:00 power-up first, then the latest of the day.</summary>
        static void Limit(List<PlannedNotification> day, int limit)
        {
            while (true)
            {
                int count = 0, drop = -1;
                for (int i = 0; i < day.Count; i++)
                {
                    if (day[i].Kind == NotificationKind.Vip) continue;
                    count++;
                    if (drop < 0 || (day[drop].Kind != NotificationKind.PowerUp && (day[i].Kind == NotificationKind.PowerUp || day[i].FireLocal > day[drop].FireLocal))) drop = i;
                }
                if (drop < 0 || count <= limit) return;
                day.RemoveAt(drop);
            }
        }
    }

    public enum NotificationAskKind { None, SystemBox, BellCard }

    /// <summary>
    /// When the game asks to be allowed to send notifications (owner 2026-12-17): on Home, at most once per local day, during the 7 days that start with the first ask, then
    /// never again. The ask is Android's Allow / Don't allow box where Android can still show one; a refusal, or a phone that shows no box, gets the card that points to the
    /// bell in Settings.
    /// </summary>
    public static class NotificationAsk
    {
        public const int Days = 7;
        /// <summary>Stored day of an ask that never happened.</summary>
        public const int Never = -1;

        /// <param name="firstDay">Local day number of the first ask, or <see cref="Never"/>.</param>
        /// <param name="lastDay">Local day number of the last ask, or <see cref="Never"/>.</param>
        public static NotificationAskKind Next(bool allowed, bool needsPermission, bool blockedInSettings, bool switchOn, int firstDay, int lastDay, int today)
        {
            if (allowed || !switchOn) return NotificationAskKind.None;
            if (firstDay != Never && (today < firstDay || today - firstDay >= Days)) return NotificationAskKind.None;
            if (lastDay != Never && today <= lastDay) return NotificationAskKind.None;
            return needsPermission && !blockedInSettings ? NotificationAskKind.SystemBox : NotificationAskKind.BellCard;
        }
    }
}
