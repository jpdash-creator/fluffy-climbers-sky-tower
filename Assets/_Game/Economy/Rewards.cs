using System;
using FluffyClimbers.Content;
using FluffyClimbers.Simulation;

namespace FluffyClimbers.Economy
{
    /// <summary>Tunables that doc 08 leaves open. Defaults are assumptions; they will move to Remote Config.</summary>
    public static class EconomyRules
    {
        /// <summary>Extra coin payout percent per star beyond the first (doc 08: "base + star bonus", amount unspecified).</summary>
        public const int StarBonusPercentPerExtraStar = 10;

        // Economy review 2026-11-13 (owner): clear 56 + 48 per star + 4 per combo step (20 percent below economy v3), times the region coin factor.
        public const int ClearCoins = CoinPayoutRules.ClearCoins;
        public const int StarCoins = CoinPayoutRules.StarCoins;
    }

    /// <summary>What a finished run reports to the economy. Build it from SimState and StarEvaluator.</summary>
    public struct RunOutcome
    {
        public bool Completed;
        /// <summary>Bits earned: bit 0 = star 1 (clear), bit 1 = star 2, bit 2 = star 3 (StarEvaluator.Earned).</summary>
        public int StarMask;
        public int Score;
        /// <summary>Gameplay setting 0..4 the run was played in (Relaxed..Insane); the crown (CrownScore) is the base Score with its bonus. 0 when a caller does not fill it.</summary>
        public int Mode;
        /// <summary>Coins picked up and earned by landing rules during the run (SimState.Coins).</summary>
        public int CoinsCollected;
        /// <summary>Gem value of the collectible gems taken in the run (SimState.Gems). Levels 5/10/15/20/25 hold 0, 2 or 3 (GemLevels.GemsInLevel); the reward calculator pays exactly this on a completed run (0 on a reduced replay).</summary>
        public int GemsCollected;
        /// <summary>Hidden gems collected in the run (SimState.HiddenGems): the goal object of level 15. It pays no gem of its own (level 15's 2 gems are the fixed first-clear reward).</summary>
        public int HiddenGems;
        /// <summary>Id of the hero SELECTED for the run (RunSession.HeroId). It pays the hero milestone bonus on a first clear of levels 5/10/15/20/25; empty or unknown = a Common hero.</summary>
        public string HeroId;
        // Reward statistics (docs/26 section 4); zero when a caller does not fill them. The combo and power-up numbers are the NEW ones since the last report.
        /// <summary>Gem pickups the level holds (after a replay strips them) and how many of them the run collected: all taken = "collect all gems".</summary>
        public int GemPickupsTotal, GemPickupsTaken;
        /// <summary>Combo chains that reached 3 landings or more, and the best chain length.</summary>
        public int ComboChains, BestCombo;
        /// <summary>Power-up units used.</summary>
        public int PowerUpsUsed;
        /// <summary>Per-region statistics (Bug List 5 F1.a): the region index the run was played in (0 = unknown, the level's own region is used for a completed run) and the jumps made since the last report.</summary>
        public int Region, Jumps;
        /// <summary>Floors reached (the platform row counter). Stored with the best crown for the crown calculation pop-up; 0 when a caller does not fill it.</summary>
        public int Floors;
        /// <summary>Every chain length of the run (chains of 2+ landings), for the crown pop-up. Null when a caller does not fill it (the crown never depends on it, only on Score).</summary>
        public int[] Chains;

        public int Stars
        {
            get
            {
                int n = 0;
                for (int m = StarMask & 7; m != 0; m >>= 1) n += m & 1;
                return n;
            }
        }
    }

    public struct RewardResult
    {
        /// <summary>First clear of the level IN THE GAMEPLAY SETTING OF THIS RUN (Final Change 1, 2026-11-22: every setting has its own path). The reward-task replay cap reads it.</summary>
        public bool FirstClear;
        /// <summary>First clear of the level in ANY setting: gems are paid once per level (fixed first-clear gems, hero milestone bonus, collectible gems).</summary>
        public bool FirstClearEver;
        public int Stars;
        /// <summary>Gameplay setting 0..4 the run was paid for (RunOutcome.Mode, clamped).</summary>
        public int Mode;
        /// <summary>Coin bonus percent of that setting (Relaxed 0, Easy 5, Normal 10, Hard 15, Insane 25; CoinPayoutRules.SettingBonusPercent).</summary>
        public int SettingBonusPercent;
        /// <summary>The coins the setting bonus added to <see cref="PayoutCoins"/> (both totals rounded to 10; 0 on Relaxed). Not part of PayoutCoins; part of <see cref="TotalCoins"/>. The hero bonus coins get no bonus.</summary>
        public int SettingBonusCoins;
        public int PayoutCoins;      // what the run pays without the Gameplay setting bonus: region factor, 50 percent raise, pay percent (RunPayRates), rounded to 10 (SettingBonusCoins comes on top)
        public int StarBonusCoins;   // share of PayoutCoins from the stars (informational: the payout itself is rounded as a whole)
        public int ComboCoins;       // share of PayoutCoins from combo steps (informational: region factor and raise applied)
        public int PickupCoins;      // always 0 in economy v2 (kept for old callers)
        public int RewardGems;       // FIXED first-clear gems of levels 5/10/15/20/25 (1/2/2/3/4, GemLevels.FixedFirstClearGems), no pickup needed; 0 on a replay and on other levels
        public int PickupGems;       // the collectible gems the run took (levels 5/10/15/20/25, extra to the fixed gems), 0 on a reduced replay
        public int HiddenGemReward;  // always 0 since 2026-11-13 (the level 15 hidden gem is the goal object, it pays no gem)
        public int HeroBonusCoins;   // the selected hero's milestone bonus (levels 5/10/15/20/25, first clear), fixed coins by rarity
        public int HeroBonusGems;    // the selected hero's milestone bonus gems (sure gems plus the seeded 50 percent extra one)
        public string UnlockedRegionId;
        /// <summary>The level already paid its 10 coin runs today in this Gameplay setting (owner 2026-12-19): the level coins of this result are 0 (stars, clear, gems unchanged). The results screen can tell the player.</summary>
        public bool DailyLimitReached;
        /// <summary>The percent of the full level formula this completed run paid (<see cref="RunPayRates.Percent"/>: 100 first 3-star clear, 75 first clear below 3 stars, 50 repeat).</summary>
        public int PayPercent;

        /// <summary>Everything the run paid in coins (the "+N" of the results screen; the x2 ad pays this once more): payout + setting bonus + pickups + hero bonus.</summary>
        public int TotalCoins { get { long t = (long)PayoutCoins + SettingBonusCoins + PickupCoins + HeroBonusCoins; return t > int.MaxValue ? int.MaxValue : (t < 0 ? 0 : (int)t); } }   // saturates (an absurd combo count never wraps the total negative)
        public int TotalGems { get { return RewardGems + PickupGems + HiddenGemReward + HeroBonusGems; } }
    }

    /// <summary>
    /// Doc 08 section 7 reward rules, deterministic (rolls use the Simulation Rng seeded from the level seed and clear count,
    /// so a server can recompute them).
    /// Main Bug List 7 item 2 (2026-11-17): a failed run pays nothing; levels 5/10/15/20/25 pay FIXED gems (1/2/2/3/4) on the first clear, plus (seeded 50 percent chance per level) hold 2 or 3 COLLECTIBLE gems of value 1,
    /// placed by LevelBuilder (<see cref="GemLevels.GemsInLevel"/>); only gems the completed run picked up pay, nothing for uncollected ones, a level cleared before drops none; the hidden gem
    /// of level 15 pays nothing. The selected hero adds its milestone bonus on first clears of levels 5/10/15/20/25 (<see cref="CoinPayoutRules.HeroBonusCoins"/>, <see cref="CoinPayoutRules.HeroBonusGems"/>).
    /// Final Change 1 (2026-11-22): stars and clears are per Gameplay setting (RunOutcome.Mode). The coin percent follows RunPayRates (first clear in the setting 100/75, repeat 50); the
    /// Gameplay setting bonus (<see cref="CoinPayoutRules.ApplySettingBonus"/>) is added to the payout; every gem (fixed, hero bonus, collectible) pays on the first clear in ANY setting only.
    /// </summary>
    public static class RewardCalculator
    {
        public static bool IsMilestone(LevelDef level)
        {
            // Bug List 6 item 4: the class follows the difficulty score now (complex = 75+), so the gem milestones are the special levels 5, 10, 15, 20 and 25 (levels 5, 10, 15 in the 15-level regions).
            return level.Index > 0 && level.Index % 5 == 0;
        }

        /// <summary>The FIXED first-clear gems of this level (1/2/2/3/4 on levels 5/10/15/20/25, 0 elsewhere). The level tile badge and the level pop-up show it, so every milestone level shows the gem again.</summary>
        public static int MilestoneGemsOf(LevelDef level)
        {
            return level == null ? 0 : GemLevels.FixedFirstClearGems(level.Index);
        }

        /// <summary>The number of collectible gems the level holds (0, 2 or 3 on levels 5/10/15/20/25; extra to the fixed gems).</summary>
        public static int GemsInLevel(LevelDef level)
        {
            return level == null ? 0 : GemLevels.GemsInLevel(level.Index, level.Seed);
        }

        static int Percent(double chance)
        {
            return (int)Math.Round(chance * 100.0);
        }

        public static RewardResult Compute(LevelDef level, RegionDef region, RunOutcome run, LevelProgress before)
        {
            var result = new RewardResult();
            if (!run.Completed) return result;

            // Final Change 1 (owner 2026-11-22): stars and clears are per Gameplay setting. Coins judge "first clear" and "already 3 stars" in the setting of THIS run;
            // gems stay once per level, so they ask for the first clear in ANY setting.
            int mode = TimeRecords.ClampMode(run.Mode);
            bool firstClear = before == null || before.ClearsIn(mode) == 0;
            bool firstClearEver = before == null || !before.ClearedAny();
            int stars = run.Stars;
            result.FirstClear = firstClear;
            result.FirstClearEver = firstClearEver;
            result.Stars = stars;
            result.Mode = mode;

            // Payout (one source of truth: CoinPayoutRules.Payout): (clear 56 + 48 per star + 4 per combo step) x region factor, the setting bonus, 50 percent more, rounded to 10,
            // then the percent of the ONE rate table RunPayRates (owner 2026-12-19): by stars and whether the level was already cleared in THIS setting before this run.
            int comboRaw = run.CoinsCollected < 0 ? 0 : run.CoinsCollected;
            int percent = RunPayRates.Percent(true, stars, !firstClear);
            long combo = CoinPayoutRules.Scale(CoinPayoutRules.ComboCoins(comboRaw), region.CoinFactor) * CoinPayoutRules.PayoutBoostPercent / 100 * percent / 100;
            long starPart = CoinPayoutRules.Scale((long)EconomyRules.StarCoins * stars, region.CoinFactor) * CoinPayoutRules.PayoutBoostPercent / 100 * percent / 100;
            result.PayPercent = percent;
            result.PayoutCoins = RunPayRates.Apply(CoinPayoutRules.Payout(stars, comboRaw, region.CoinFactor, false), percent);
            result.StarBonusCoins = (int)starPart;
            result.ComboCoins = (int)combo;
            result.PickupCoins = 0;
            // The part of the paid total that the Gameplay setting bonus added (the fixed hero milestone coins below get no bonus and no raise).
            result.SettingBonusPercent = CoinPayoutRules.SettingBonusPercent(mode);
            result.SettingBonusCoins = RunPayRates.Apply(CoinPayoutRules.Payout(stars, comboRaw, region.CoinFactor, false, mode), percent) - result.PayoutCoins;
            // Gems, ONCE PER LEVEL whatever the setting: the collectible gems the run took (the pickups are stripped from a level that was cleared before in any setting,
            // so only the first clear can hold them). Fixed first-clear gems below (no pickup needed); no gem for the hidden gem.
            int held = GemsInLevel(level);
            result.PickupGems = firstClearEver && held > 0 && run.GemsCollected > 0 ? Math.Min(run.GemsCollected, held) : 0;   // anti-tamper: never more than the level holds
            result.HiddenGemReward = 0;
            result.RewardGems = 0;
            if (firstClearEver && IsMilestone(level))
            {
                result.RewardGems = GemLevels.FixedFirstClearGems(level.Index);
                // The hero selected for the run adds its rarity bonus on the same first clears: fixed coins (no region factor) and gems with a seeded 50 percent extra one.
                CharacterSpec hero = CharacterDefs.Get(run.HeroId);
                int rarity = hero == null ? (int)CharacterRarity.Common : (int)hero.Rarity;
                result.HeroBonusCoins = CoinPayoutRules.HeroBonusCoins(rarity);
                result.HeroBonusGems = CoinPayoutRules.HeroBonusGems(rarity, level.Seed, hero == null ? "" : hero.Id);
            }
            return result;
        }
    }

    /// <summary>What an endless run paid (doc 08 section 7, D3).</summary>
    public struct EndlessReward
    {
        public int Floors;
        public int BestBefore;
        public bool NewBest;
        /// <summary>What the run pays at full rate (no daily cap): floors and combo coins x region factor, the Gameplay setting bonus, 50 percent more, rounded to 10.</summary>
        public int FullRateCoins;
        /// <summary>Share of the coins that came from combo landings (5 each, region factor and the 50 percent raise applied, before the setting bonus; informational).</summary>
        public int ComboCoins;
        /// <summary>Coins actually paid (the setting bonus included, the daily cap applied).</summary>
        public int Coins;
        /// <summary>Gameplay setting 0..4 the run was paid for.</summary>
        public int Mode;
        /// <summary>Coin bonus percent of that setting (Relaxed 0, Easy 5, Normal 10, Hard 15, Insane 25).</summary>
        public int SettingBonusPercent;
        /// <summary>The part of <see cref="Coins"/> (the coins actually paid, so after the daily cap) that the setting bonus added; 0 on Relaxed.</summary>
        public int SettingBonusCoins;
        /// <summary>True when the daily full-rate runs were used up and the over-cap multiplier applied.</summary>
        public bool OverCap;
        /// <summary>Paying runs finished today including this one.</summary>
        public int RunsToday;
    }

    /// <summary>
    /// Endless coin rules (owner decision 2026-10-20, doc 08 section 7 and D3): +1 coin per 2 floors and +50 coins for every full 100 floors,
    /// times the region coin factor (rounded half up). The per-landing coin rule does not apply in endless. Per UTC day the first
    /// <c>endlessCoinDailyFullRateRuns</c> (3) paying runs pay in full, later runs pay <c>endlessCoinOverCapMultiplier</c> (0.5) of that.
    /// Final Bugs 3 (owner 2026-11-28): the final total (after the cap) is 50 percent higher, rounded to the nearest 10 (CoinPayoutRules.Boost); owner 2026-12-19: x1.5 again, so the one constant PayoutBoostPercent is 225 (x2.25).
    /// A run that pays 0 coins at full rate (a very short run) is not counted against the cap. Pure integer math, so a server can recompute it.
    /// </summary>
    public static class EndlessRewards
    {
        public const int FloorsPerCoin = 2;
        public const int HundredFloorBonus = 50;

        public static int RawCoins(int floors)
        {
            if (floors <= 0) return 0;
            return floors / FloorsPerCoin + HundredFloorBonus * (floors / 100);
        }

        public static int FullRateCoins(int floors, double regionCoinFactor)
        {
            return FullRateCoins(floors, 0, regionCoinFactor);
        }

        /// <summary>What a full-rate run pays on Relaxed (the 50 percent raise included).</summary>
        public static int FullRateCoins(int floors, int comboCoins, double regionCoinFactor)
        {
            return PaidCoins(floors, comboCoins, regionCoinFactor, 0, false, 1.0);
        }

        /// <summary>The table amount before the setting bonus, the daily cap and the raise: floor coins plus the run's combo coins (SimState.Coins in endless), both scaled by the region factor.</summary>
        public static int TableCoins(int floors, int comboCoins, double regionCoinFactor)
        {
            long factor = (long)Math.Round(regionCoinFactor * 10000);
            long raw = RawCoins(floors) + (comboCoins < 0 ? 0 : comboCoins);
            return (int)((raw * factor + 5000) / 10000);
        }

        /// <summary>
        /// Full-rate coins of an Endless or Time Attack run in a Gameplay setting: the table (floors and combo coins x region factor), the setting bonus
        /// (Relaxed 0, Easy 5, Normal 10, Hard 15, Insane 25 percent, half up), then 50 percent more rounded to 10.
        /// </summary>
        public static int FullRateCoins(int floors, int comboCoins, double regionCoinFactor, int mode)
        {
            return PaidCoins(floors, comboCoins, regionCoinFactor, mode, false, 1.0);
        }

        /// <summary>
        /// What the run is paid: table x setting bonus, then the daily-cap multiplier when <paramref name="overCap"/>, then the 50 percent raise rounded to the nearest 10
        /// (applied last, to the final total).
        /// </summary>
        public static int PaidCoins(int floors, int comboCoins, double regionCoinFactor, int mode, bool overCap, double overCapMultiplier)
        {
            int coins = CoinPayoutRules.ApplySettingBonus(TableCoins(floors, comboCoins, regionCoinFactor), mode);
            if (overCap) coins = OverCapCoins(coins, overCapMultiplier);
            return CoinPayoutRules.Boost(coins);
        }

        public static int OverCapCoins(int fullRateCoins, double overCapMultiplier)
        {
            long pct = (long)Math.Round(overCapMultiplier * 100);
            return (int)(((long)fullRateCoins * pct + 50) / 100);
        }

        /// <summary>UTC day key of a moment, "yyyyMMdd".</summary>
        public static string DayKey(DateTime utc)
        {
            return DayKeys.Key(utc);
        }
    }
}
