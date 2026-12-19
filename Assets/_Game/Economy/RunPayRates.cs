namespace FluffyClimbers.Economy
{
    /// <summary>
    /// THE level-coin rate table (owner 2026-12-19, final): the percent of the full formula (<c>CoinPayoutRules.Payout</c> for the stars and combo steps really collected) that a
    /// level run pays, by run kind, stars and whether the level was already CLEARED in the run's Gameplay setting BEFORE the run (a completed run, or a failed run with 2+ stars).
    /// Used by both <c>ProgressService.ApplyRun</c> (via RewardCalculator) and <c>ApplyFailedRun/PreviewFailedRun</c>. Pure integer math.
    /// <code>
    ///                       first time (not cleared yet)   repeat (already cleared)
    ///  completed, 3 stars   100                            50
    ///  completed, 2 stars    75                            50
    ///  completed, 0-1 star   25                            25
    ///  failed, 3 stars       75 (clear)                    25
    ///  failed, 2 stars       50 (clear)                    25
    ///  failed, 1 star        25 (no clear)                 25
    ///  failed, 0 stars       25 (no clear)                 25   (under 5 floors 0, 5-10 floors 15)
    /// </code>
    /// Every PAID run counts toward <see cref="FailedRunRules.MaxPaidRunsPerLevelPerDay"/> per (level, setting) and reward day; the 11th pays 0 coins.
    /// </summary>
    public static class RunPayRates
    {
        public const int CompletedFirst3 = 100, CompletedFirst2 = 75, CompletedRepeat = 50, CompletedLess = 25;
        public const int FailedFirst3 = 75, FailedFirst2 = 50, FailedFirstLess = 25;
        public const int FailedRepeat = 25;

        /// <summary>A FAILED run with 0 stars that reached fewer floors than this pays 0 coins (and is not a paid run).</summary>
        public const int ShortRunFloors = 5;
        /// <summary>A failed 0-star run with at most this many floors (and at least <see cref="ShortRunFloors"/>) pays <see cref="MidRunPercent"/>; more floors pay the normal 25.</summary>
        public const int MidRunFloors = 10;
        public const int MidRunPercent = 15;

        /// <summary>True when a failed 0-star run is too short to pay anything.</summary>
        public static bool TooShort(bool completed, int stars, int floors)
        {
            return !completed && stars <= 0 && floors < ShortRunFloors;
        }

        /// <summary>
        /// The percent of the full formula this run pays. <paramref name="stars"/> is 0..3 (clamped). <paramref name="floors"/> (run.Floors) only matters for a FAILED run with 0 stars
        /// (owner 2026-12-19): under 5 floors 0, 5 to 10 floors 15, 11 or more the normal 25 (first time and repeat alike); the default means long enough.
        /// </summary>
        public static int Percent(bool completed, int stars, bool clearedBefore, int floors = int.MaxValue)
        {
            int s = stars < 0 ? 0 : (stars > 3 ? 3 : stars);
            if (!completed && s == 0)
            {
                if (floors < ShortRunFloors) return 0;
                if (floors <= MidRunFloors) return MidRunPercent;
                return FailedRepeat;
            }
            if (completed)
            {
                if (s <= 1) return CompletedLess;   // owner 2026-12-19: 0-1 star completions always pay 25 percent (still a clear)
                return clearedBefore ? CompletedRepeat : (s >= 3 ? CompletedFirst3 : CompletedFirst2);
            }
            if (clearedBefore)
                return FailedRepeat;   // owner 2026-12-19: a failed run on an already cleared level pays 25 percent whatever the stars
            return s >= 3 ? FailedFirst3 : (s == 2 ? FailedFirst2 : FailedFirstLess);
        }

        /// <summary>The coins from a full-formula amount: percent applied, rounded half up to 10 (100 percent returns the amount unchanged).</summary>
        public static int Apply(int fullPayout, int percent)
        {
            if (percent >= 100) return fullPayout;
            return FluffyClimbers.Simulation.CoinPayoutRules.RoundToTen((long)fullPayout * percent / 100);
        }
    }
}
