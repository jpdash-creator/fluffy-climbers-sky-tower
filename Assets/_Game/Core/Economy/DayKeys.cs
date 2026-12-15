using System;
using System.Globalization;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// GENERIC CORE: the two day identifiers the economy uses for "once a day" rules: a text key "yyyyMMdd" (reward periods, subscription claim day, Endless daily cap) and a running day number
    /// (days since 1970-01-01, for the bundle offer, notifications and the review rules). Hook: the caller decides whether the moment is UTC or the player's local time. Pure, no Unity types.
    /// </summary>
    public static class DayKeys
    {
        /// <summary>"yyyyMMdd" of the date of <paramref name="t"/> (no time zone conversion).</summary>
        public static string Key(DateTime t) { return t.ToString("yyyyMMdd", CultureInfo.InvariantCulture); }

        /// <summary>Calendar day as a running number: days since 1970-01-01 of the date of <paramref name="t"/>.</summary>
        public static int Number(DateTime t) { return (int)(t.Date - new DateTime(1970, 1, 1)).TotalDays; }
    }
}
