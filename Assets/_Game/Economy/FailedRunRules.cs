namespace FluffyClimbers.Economy
{
    /// <summary>
    /// Rewards of a LEVEL run that ended without reaching the goal (owner 2026-12-19, "Prod Bug Fixes 2"). One rule set for every level type and region (no special cases).
    /// The payout is the normal level formula (<c>CoinPayoutRules.Payout</c>, region factor, setting bonus, x1.5 to 10) for the stars and combo steps actually collected, times
    /// the percent of <see cref="RunPayRates"/> (owner 2026-12-19 final table). Pure integer math.
    /// </summary>
    public static class FailedRunRules
    {
        /// <summary>A failed run with at least this many stars counts as a clear (the CLEAR rule only; coins follow <see cref="RunPayRates"/>).</summary>
        public const int MinClearStars = 2;
        /// <summary>Paid runs (completed or failed, any stars, every run is paid) per level per Gameplay setting per reward day; the 11th and later pay 0 coins (stars, clear, crown, gems unaffected).</summary>
        public const int MaxPaidRunsPerLevelPerDay = 10;

        /// <summary>True when a failed run with this star mask counts as a clear.</summary>
        public static bool CountsAsClear(int starMask)
        {
            int n = 0;
            for (int m = starMask & 7; m != 0; m >>= 1) n += m & 1;
            return n >= MinClearStars;
        }
    }

    /// <summary>What a failed level run would pay and unlock (side-effect free; for the failed pop-up).</summary>
    public struct FailedRunPreview
    {
        /// <summary>False when nothing can be paid (unknown or locked level, or the run completed).</summary>
        public bool Valid;
        /// <summary>The percent of the full formula applied (<see cref="RunPayRates.Percent"/>).</summary>
        public int Percent;
        /// <summary>Total coins that would be paid (payout + setting bonus + hero milestone bonus when it is a first clear).</summary>
        public int Coins;
        /// <summary>Gems of a first clear (fixed gems, collectible gems, hero bonus gems); 0 unless <see cref="CountsAsClear"/>.</summary>
        public int Gems;
        /// <summary>Star bits of the run that are NEW in this setting, and how many.</summary>
        public int NewStarMask, StarsGained;
        /// <summary>Stars the run collected (0..3), and the stars the level will hold in this setting afterwards.</summary>
        public int StarsInRun, StarsTotalAfter;
        /// <summary>2 or more stars: the run counts as a clear in this setting.</summary>
        public bool CountsAsClear;
        /// <summary>This clear is the first in this setting: the next level opens (id in <see cref="UnlockedLevelId"/>, null on the last level or when it was open already).</summary>
        public bool FirstClear;
        public string UnlockedLevelId;
        /// <summary>The next region this clear would open, else null.</summary>
        public string UnlockedRegionId;
        /// <summary>The level was already CLEARED in this setting before this run (repeat rates), and the daily pay limit of this level and setting is used up (coins 0).</summary>
        public bool Mastered, DailyLimitReached;
        /// <summary>A failed run with 0 stars and fewer than <see cref="RunPayRates.ShortRunFloors"/> floors: it pays 0 coins and is NOT a paid run (the pop-up explains it).</summary>
        public bool TooShortForCoins;
        /// <summary>OBSOLETE since 2026-12-19 (final table): always false, every failed run pays at least 25 percent. Kept so callers still compile.</summary>
        public bool NeedsStarsForCoins;
    }
}
