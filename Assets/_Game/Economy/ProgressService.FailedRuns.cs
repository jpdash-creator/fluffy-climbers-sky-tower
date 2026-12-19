using System;
using FluffyClimbers.Content;
using FluffyClimbers.Simulation;

namespace FluffyClimbers.Economy
{
    public sealed partial class ProgressService
    {
        /// <summary>
        /// What <see cref="ApplyFailedRun"/> would pay for this run, without changing anything (the failed pop-up shows it). <c>run.StarMask</c> carries the star pickups taken,
        /// <c>run.CoinsCollected</c> the simulation's combo coins, <c>run.Mode</c> the setting. Invalid (Valid = false) for an unknown level, a locked level or a completed run.
        /// </summary>
        public FailedRunPreview PreviewFailedRun(string levelId, RunOutcome run)
        {
            RewardResult unused;
            return PlanFailedRun(levelId, run, out unused);
        }

        /// <summary>
        /// Pays a LEVEL run that ended without reaching the goal (owner 2026-12-19). CONTRACT: call it ONCE per attempt, when the player leaves the failed pop-up; if the run was revived and
        /// then completed, call <see cref="ApplyRun"/> instead and never this (the caller keeps the stash). A second call for the same attempt would pay again (the progress is idempotent:
        /// stars OR, crowns best-of, but coins are paid per call).
        /// Pays the percent of <see cref="RunPayRates"/> (first time: 25/50/75 for 0-1/2/3 stars; level already cleared in the setting: 25 for 0-1, 40 for 2-3 stars) of the normal payout of the collected stars and combo steps (at most
        /// <see cref="FailedRunRules.MaxPaidRunsPerLevelPerDay"/> paid runs, completed or failed, any stars, per level and setting per day, then 0 coins), saves the star bits (never twice), records crown and this week's
        /// slot crown. With 2+ stars it also counts as a clear in the setting: unlocks the next level/region and pays the first-clear gems and hero bonus (once per level, like a completed first clear).
        /// Reward counters: coins and stars count (earn coins, stars earned, region coins); the level-completion counters, replays, special-level marks and 3-star counter do NOT (not a completion).
        /// Records: the caller sets <c>RunRecord.Failed = true</c> and calls RecordRun for a clear (pace and medal, never a best time). Locked or unknown level, or run.Completed: returns an empty result.
        /// </summary>
        public RewardResult ApplyFailedRun(string levelId, RunOutcome run)
        {
            RewardResult reward;
            FailedRunPreview pv = PlanFailedRun(levelId, run, out reward);
            if (!pv.Valid) return new RewardResult();

            LevelDef level = repo.GetLevel(levelId);
            RegionDef region = repo.GetRegion(level.Region);
            int mode = TimeRecords.ClampMode(run.Mode);
            LevelProgress p = GetProgress(levelId) ?? new LevelProgress();

            if (pv.CountsAsClear) p.AddClear(mode, run.StarMask);   // clear + stars of this setting
            else p.AddStars(mode, run.StarMask);                    // stars only, no clear
            if (run.Score > p.BestScore) p.BestScore = run.Score;
            RecordCrown(p, run.Score, run.Mode, run.Floors, run.BestCombo, run.Chains);
            RecordWeekCrown(WeekKind.Level, levelId, run.Score, run.Mode, run.Floors, run.BestCombo, run.Chains);
            Data.Levels[levelId] = p;

            Data.Coins = SaturatingAdd(Data.Coins, reward.TotalCoins);
            Data.Gems = SaturatingAdd(Data.Gems, reward.TotalGems);

            if (pv.UnlockedRegionId != null) Data.UnlockedRegions.Add(pv.UnlockedRegionId);
            reward.UnlockedRegionId = pv.UnlockedRegionId;

            // reward statistics: coins and stars only
            RolloverRewards();
            int coins = reward.TotalCoins;
            if (coins > 0) AddBoth(RewardStat.CoinsEarned, coins);
            int regionIndex = region.Index;
            if (coins > 0 && regionIndex > 0) { RegionStats rs = RegionStatsFor(regionIndex, true); if (rs != null) rs.Coins = SaturatingAdd(rs.Coins, coins); }
            int stars = run.Stars;
            if (stars > 0)
            {
                AddBoth(RewardStat.StarsEarned, stars);
                AddBoth(RewardStat.PerMode(RewardStat.StarsEarned, mode), stars);
            }
            if (!pv.TooShortForCoins) CountPaidRun(levelId, mode, pv.DailyLimitReached);   // every failed run is one paid run of the shared limit, except a too short 0-star run (0 coins)
            Commit();
            return reward;
        }

        /// <summary>The shared plan of preview and apply: everything is computed from the CURRENT save, nothing is written.</summary>
        FailedRunPreview PlanFailedRun(string levelId, RunOutcome run, out RewardResult reward)
        {
            reward = new RewardResult();
            var pv = new FailedRunPreview();
            if (run.Completed || string.IsNullOrEmpty(levelId)) return pv;
            LevelDef level;
            try { level = repo.GetLevel(levelId); } catch (Exception) { return pv; }
            if (level == null) return pv;
            RegionDef region = repo.GetRegion(level.Region);
            int mode = TimeRecords.ClampMode(run.Mode);
            if (!IsLevelUnlocked(level, mode)) return pv;
            RolloverRewards();

            LevelProgress before = GetProgress(levelId);
            int mask = run.StarMask & 7;
            int stars = run.Stars;
            int prevMask = before == null ? 0 : before.MaskIn(mode);
            bool clearedBefore = before != null && before.ClearsIn(mode) > 0;   // read BEFORE the run changes the progress
            bool clear = FailedRunRules.CountsAsClear(mask);
            bool firstClear = clear && !clearedBefore;
            int percent = RunPayRates.Percent(false, stars, clearedBefore, run.Floors);
            bool tooShort = RunPayRates.TooShort(false, stars, run.Floors);

            // Full formula for the stars and combo steps really collected (region factor, setting bonus, x1.5 to 10), then the failed-run percent.
            int comboRaw = run.CoinsCollected < 0 ? 0 : run.CoinsCollected;
            int full = CoinPayoutRules.Payout(stars, comboRaw, region.CoinFactor, false, mode);
            int full0 = CoinPayoutRules.Payout(stars, comboRaw, region.CoinFactor, false, 0);
            bool limit = PayLimitReached(levelId, mode);   // every failed run is a paid run now (owner 2026-12-19 final table)
            int total = limit ? 0 : RunPayRates.Apply(full, percent);
            int baseCoins = limit ? 0 : RunPayRates.Apply(full0, percent);
            if (baseCoins > total) baseCoins = total;

            reward.Mode = mode;
            reward.DailyLimitReached = limit;
            reward.PayPercent = percent;
            reward.Stars = stars;
            reward.SettingBonusPercent = CoinPayoutRules.SettingBonusPercent(mode);
            reward.PayoutCoins = baseCoins;
            reward.SettingBonusCoins = total - baseCoins;
            reward.FirstClear = firstClear;
            reward.FirstClearEver = clear && (before == null || !before.ClearedAny());

            if (clear)
            {
                // first-clear gems and hero bonus exactly like a completed run (RewardCalculator: once per level, any setting); the coin parts of that result are ignored
                RunOutcome asClear = run;
                asClear.Completed = true;
                RewardResult g = RewardCalculator.Compute(level, region, asClear, before);
                reward.RewardGems = g.RewardGems;
                reward.PickupGems = g.PickupGems;
                reward.HeroBonusCoins = g.HeroBonusCoins;
                reward.HeroBonusGems = g.HeroBonusGems;
            }

            pv.Valid = true;
            pv.Coins = reward.TotalCoins;
            pv.Gems = reward.TotalGems;
            pv.NewStarMask = mask & ~prevMask;
            pv.StarsGained = CountBits(pv.NewStarMask);
            pv.StarsInRun = stars;
            pv.StarsTotalAfter = CountBits(prevMask | mask);
            pv.CountsAsClear = clear;
            pv.FirstClear = firstClear;
            pv.Percent = percent;
            pv.TooShortForCoins = tooShort;
            pv.Mastered = clearedBefore;
            pv.DailyLimitReached = limit;
            pv.NeedsStarsForCoins = false;   // obsolete: every failed run pays
            if (firstClear)
            {
                if (level.Index < region.Levels.Count) pv.UnlockedLevelId = region.Levels[level.Index];   // Index is 1-based: the next level is at Levels[Index]
                if (LevelsClearedInRegion(region, mode) + 1 == region.Levels.Count)
                {
                    RegionDef next = repo.TryGetRegionByIndex(region.Index + 1);
                    if (next != null && IsRegionPlayable(next) && !IsRegionUnlocked(next)) pv.UnlockedRegionId = next.Id;
                }
            }
            return pv;
        }

        // ---- the shared PAY LIMIT (owner 2026-12-19): completed and failed runs share it ----

        static string PaidRunKey(string levelId, int mode) { return RewardStat.PaidRuns + ":" + levelId + ":" + mode; }

        /// <summary>True when this level in this Gameplay setting already paid <see cref="FailedRunRules.MaxPaidRunsPerLevelPerDay"/> runs (completed or failed) on the current reward day.</summary>
        public bool PayLimitReached(string levelId, int mode)
        {
            RolloverRewards();
            return StatOf(Rw.Day, PaidRunKey(levelId, TimeRecords.ClampMode(mode))) >= FailedRunRules.MaxPaidRunsPerLevelPerDay;
        }

        /// <summary>Counts one paid run (nothing when the limit was already reached, that run paid 0). Saved by the caller's Commit.</summary>
        void CountPaidRun(string levelId, int mode, bool wasLimited)
        {
            if (!wasLimited) AddStat(Rw.Day, PaidRunKey(levelId, TimeRecords.ClampMode(mode)), 1);
        }

        /// <summary>Applies the pay limit to a computed level result: all level coins become 0 (hero milestone coins and every gem stay). Returns true when the limit was reached.</summary>
        bool ApplyPayLimit(ref RewardResult reward, string levelId, int mode)
        {
            if (!PayLimitReached(levelId, mode)) return false;
            reward.PayoutCoins = 0; reward.SettingBonusCoins = 0; reward.StarBonusCoins = 0; reward.ComboCoins = 0; reward.PickupCoins = 0;
            reward.DailyLimitReached = true;
            return true;
        }

        static int CountBits(int mask)
        {
            int n = 0;
            for (int m = mask & 7; m != 0; m >>= 1) n += m & 1;
            return n;
        }
    }
}
