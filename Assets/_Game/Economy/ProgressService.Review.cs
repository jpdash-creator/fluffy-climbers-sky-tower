using System;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// When the game may ask for a Play Store review (owner 2026-12-10, Quick Fixes 3). Google decides whether its card appears and never tells the app whether a player
    /// reviewed, so the game only limits how often it asks: after at least <see cref="MinLevelsWon"/> levels won and <see cref="MinPlaySeconds"/> of play, never on the
    /// first day, at most <see cref="MaxAsks"/> times, <see cref="DaysBetweenAsks"/> days apart.
    /// </summary>
    public static class ReviewRules
    {
        public const int MinLevelsWon = 5, MinPlaySeconds = 15 * 60, MaxAsks = 3, DaysBetweenAsks = 30;

        public static int DayNumber(DateTime utc) { return (int)(utc.Date - new DateTime(1970, 1, 1)).TotalDays; }

        public static bool Due(int levelsWon, int playSeconds, int today, int firstDay, int asks, int lastAskDay)
        {
            if (levelsWon < MinLevelsWon || playSeconds < MinPlaySeconds) return false;
            if (firstDay <= 0 || today <= firstDay) return false;
            if (asks >= MaxAsks) return false;
            return asks == 0 || today - lastAskDay >= DaysBetweenAsks;
        }
    }

    public sealed partial class ProgressService
    {
        /// <summary>Remembers the first day the review rules saw this save (called at every menu start; saves only once).</summary>
        public void NoteReviewFirstDay(DateTime utc)
        {
            if (Data.ReviewFirstDay > 0) return;
            Data.ReviewFirstDay = ReviewRules.DayNumber(utc);
            CommitQuiet();
        }

        public int LevelsWonCount()
        {
            int n = 0;
            foreach (LevelProgress p in Data.Levels.Values) if (p != null && p.ClearedAny()) n++;
            return n;
        }

        public bool ReviewDue(DateTime utc)
        {
            int seconds = 0;
            for (int r = 1; r <= 5; r++) seconds += RegionStatsOf(r).PlaySeconds;
            return ReviewRules.Due(LevelsWonCount(), seconds, ReviewRules.DayNumber(utc), Data.ReviewFirstDay, Data.ReviewAsks, Data.ReviewLastDay);
        }

        /// <summary>Counts one ask, whether or not Google showed its card (the app cannot know).</summary>
        public void MarkReviewAsked(DateTime utc)
        {
            Data.ReviewAsks++;
            Data.ReviewLastDay = ReviewRules.DayNumber(utc);
            Commit();
        }
    }
}
