using System;
using System.Collections.Generic;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// The one daily bundle offer (owner 2026-12-12): one 60-minute offer a day at a random local time from 08:00 to 22:00, at least one hour away
    /// from every other notification, 30 / 40 / 50 percent off on 40 / 30 / 30 percent of days. Everything follows from the save's bundle seed and the
    /// local date, so the offer can be announced by a notification scheduled days ahead. Pure integer logic, no clock of its own.
    /// </summary>
    public static class BundleSchedule
    {
        public const int DurationMinutes = 60;
        public const int FirstStartMinute = 8 * 60;
        public const int LastStartMinute = 22 * 60;
        public const int SpacingMinutes = 60;

        /// <summary>Local minutes of the day used by the other notifications (NotificationPlanner).</summary>
        public const int VipMinute = 9 * 60;
        public const int TasksMinute = 10 * 60;
        public const int PowerUpMinute = 14 * 60;
        public const int EveningMinute = 19 * 60 + 30;
        public const int LastCallMinute = 22 * 60;

        static readonly int[] Starts = BuildStarts();

        static int[] BuildStarts()
        {
            int[] taken = { VipMinute, TasksMinute, PowerUpMinute, EveningMinute, LastCallMinute };
            var list = new List<int>(LastStartMinute - FirstStartMinute + 1);
            for (int m = FirstStartMinute; m <= LastStartMinute; m++)
            {
                bool free = true;
                for (int i = 0; i < taken.Length; i++)
                    if (Math.Abs(m - taken[i]) < SpacingMinutes) { free = false; break; }
                if (free) list.Add(m);
            }
            return list.ToArray();
        }

        /// <summary>Calendar day as a running number (days since 1970-01-01) of a local time.</summary>
        public static int DayNumber(DateTime local) { return (int)(local.Date - new DateTime(1970, 1, 1)).TotalDays; }

        static ulong Mix(int seed, int day, ulong salt)
        {
            ulong z = (((ulong)(uint)seed << 32) | (uint)day) ^ salt;
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>Local start of that day's offer.</summary>
        public static DateTime StartLocal(int seed, DateTime localDate)
        {
            int m = Starts[(int)(Mix(seed, DayNumber(localDate), 0x51A27UL) % (ulong)Starts.Length)];
            return localDate.Date.AddMinutes(m);
        }

        public static int PercentOff(int seed, int day)
        {
            int r = (int)(Mix(seed, day, 0x0FF5UL) % 100UL);
            return r < 40 ? 30 : r < 70 ? 40 : 50;
        }

        /// <summary>0 or 1: which of the two notification texts that day uses.</summary>
        public static int TextVariant(int seed, int day) { return (int)(Mix(seed, day, 0x7E87UL) & 1UL); }

        /// <summary>Index of that day's bundle among <paramref name="count"/>; two days in a row never give the same one.</summary>
        public static int BundleIndex(int seed, int day, int count)
        {
            if (count <= 1) return 0;
            long start = (long)(Mix(seed, 0, 0xB0FFUL) % (ulong)count);
            long stride = 1 + (long)(Mix(seed, 0, 0x57E9UL) % (ulong)(count - 1));
            return (int)((start + stride * day) % count);
        }

        /// <summary>Whole seconds left (rounded up) of the offer running at <paramref name="local"/>, 0 when none runs.</summary>
        public static int SecondsLeft(int seed, DateTime local)
        {
            DateTime start = StartLocal(seed, local);
            long ticks = start.AddMinutes(DurationMinutes).Ticks - local.Ticks;
            if (local < start || ticks <= 0) return 0;
            return (int)((ticks + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond);
        }
    }
}
