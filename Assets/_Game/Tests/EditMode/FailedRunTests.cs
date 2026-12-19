using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Simulation;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>Owner 2026-12-19: a level run that ends without the goal still pays (coins by the one rate table RunPayRates, stars kept, 2+ stars = a clear, crown best-of-slot, no best time).</summary>
    public class FailedRunTests
    {
        ContentRepository repo;
        ProgressService svc;
        List<LevelDef> levels;

        [SetUp]
        public void SetUp()
        {
            repo = ContentRepository.LoadFromResources();
            svc = TestSave.Service(repo, clock: () => new System.DateTime(2026, 12, 21, 12, 0, 0), weekClock: () => new System.DateTime(2026, 12, 21, 12, 0, 0));
            levels = new List<LevelDef>(repo.LevelsOf(repo.GetRegionByIndex(1).Id));
        }

        static RunOutcome Failed(int mask, int combo = 0, int score = 100, int mode = 0, int floors = 20)
        {
            return new RunOutcome { Completed = false, StarMask = mask, CoinsCollected = combo, Score = score, Mode = mode, Floors = floors };
        }

        static RunOutcome Won(int mask, int mode = 0) { return new RunOutcome { Completed = true, StarMask = mask, Score = 100, Mode = mode }; }

        void ClearUpTo(int count) { for (int i = 0; i < count; i++) svc.ApplyRun(levels[i].Id, Won(1)); }

        // Region 1, Relaxed, full formula by stars 0..3: 130 / 230 / 340 / 450 (x2.25 boost, owner 2026-12-19).
        static readonly int[] Full = { 130, 230, 340, 450 };
        static int MaskOf(int stars) { return stars == 0 ? 0 : (1 << stars) - 1; }

        [Test]
        public void FullFormulaForRegion1IsTheKnownTable()
        {
            for (int st = 0; st < 4; st++) Assert.AreEqual(Full[st], CoinPayoutRules.Payout(st, 0, 1.0, false, 0), "stars " + st);
        }

        [Test]
        public void RateTableEveryRow()
        {
            // first time (not cleared)
            Assert.AreEqual(25, RunPayRates.Percent(false, 0, false));
            Assert.AreEqual(25, RunPayRates.Percent(false, 1, false));
            Assert.AreEqual(50, RunPayRates.Percent(false, 2, false));
            Assert.AreEqual(75, RunPayRates.Percent(false, 3, false));
            Assert.AreEqual(100, RunPayRates.Percent(true, 3, false));
            Assert.AreEqual(75, RunPayRates.Percent(true, 2, false));
            Assert.AreEqual(25, RunPayRates.Percent(true, 1, false));
            Assert.AreEqual(25, RunPayRates.Percent(true, 0, false));
            // already cleared
            Assert.AreEqual(25, RunPayRates.Percent(true, 0, true));
            Assert.AreEqual(25, RunPayRates.Percent(true, 1, true));
            Assert.AreEqual(50, RunPayRates.Percent(true, 2, true));
            Assert.AreEqual(50, RunPayRates.Percent(true, 3, true));
            Assert.AreEqual(25, RunPayRates.Percent(false, 3, true));
            Assert.AreEqual(25, RunPayRates.Percent(false, 2, true));
            Assert.AreEqual(25, RunPayRates.Percent(false, 1, true));
            Assert.AreEqual(25, RunPayRates.Percent(false, 0, true));
        }

        [Test]
        public void FirstTimeFailedCoinsPerStarRegion1()
        {
            int[] expected = { 30, 60, 170, 340 };   // 25% of 130 = 32.5 -> 30, 25% of 230 = 57.5 -> 60, 50% of 340 = 170, 75% of 450 = 337.5 -> 340 (x2.25 table, owner 2026-12-19)
            for (int st = 0; st < 4; st++)
            {
                var s = TestSave.Service(repo);
                RewardResult r = s.ApplyFailedRun(levels[0].Id, Failed(MaskOf(st)));
                Assert.AreEqual(expected[st], r.TotalCoins, "stars " + st);
                Assert.AreEqual(RunPayRates.Percent(false, st, false), r.PayPercent);
                Assert.AreEqual(r.TotalCoins, TestSave.Service(repo).PreviewFailedRun(levels[0].Id, Failed(MaskOf(st))).Coins, "preview equals apply");
            }
        }

        [Test]
        public void FirstTimeCompletedCoinsPerStarRegion1()
        {
            int[] expected = { 30, 60, 260, 450 };   // 25% of 130 / 230, 75% of 340 = 255 -> 260, 100% of 450
            for (int st = 0; st < 4; st++)
            {
                var s = TestSave.Service(repo);
                RewardResult r = s.ApplyRun(levels[0].Id, Won(MaskOf(st)));
                Assert.AreEqual(expected[st], r.TotalCoins, "stars " + st);
                Assert.AreEqual(RunPayRates.Percent(true, st, false), r.PayPercent);
            }
        }

        [Test]
        public void RepeatCompletedPays50PercentFromTwoStarsAnd25Below()
        {
            svc.ApplyRun(levels[0].Id, Won(7));
            int[] expected = { 30, 60, 170, 230 };   // 25% of 130 / 230, 50% of 340, 50% of 450 = 225 -> 230
            for (int st = 0; st < 4; st++)
            {
                RewardResult r = svc.ApplyRun(levels[0].Id, Won(MaskOf(st)));
                Assert.AreEqual(expected[st], r.TotalCoins, "stars " + st);
                Assert.AreEqual(RunPayRates.Percent(true, st, true), r.PayPercent);
            }
        }

        [Test]
        public void RepeatFailedPays25PercentWhateverTheStars()
        {
            svc.ApplyRun(levels[0].Id, Won(1));   // cleared
            int[] expected = { 30, 60, 90, 110 };   // 25% of 130 / 230 (57.5 -> 60) / 340 (85 -> 90) / 450 (112.5 -> 110)
            for (int st = 0; st < 4; st++)
            {
                FailedRunPreview pv = svc.PreviewFailedRun(levels[0].Id, Failed(MaskOf(st)));
                Assert.IsTrue(pv.Mastered, "repeat");
                Assert.AreEqual(expected[st], svc.ApplyFailedRun(levels[0].Id, Failed(MaskOf(st))).TotalCoins, "stars " + st);
                Assert.AreEqual(25, pv.Percent);
            }
        }

        [Test]
        public void ZeroStarFailedRunPaysByFloorsFirstTimeAndRepeat()
        {
            int[] floors = { 0, 4, 5, 10, 11 };
            int[] pct = { 0, 0, 15, 15, 25 };
            int[] coins = { 0, 0, 20, 20, 30 };   // 15% of 130 = 19.5 -> 20, 25% of 130 = 32.5 -> 30
            for (int i = 0; i < floors.Length; i++)
            {
                Assert.AreEqual(pct[i], RunPayRates.Percent(false, 0, false, floors[i]), "first, floors " + floors[i]);
                Assert.AreEqual(pct[i], RunPayRates.Percent(false, 0, true, floors[i]), "repeat, floors " + floors[i]);
                var s = TestSave.Service(repo);
                FailedRunPreview pv = s.PreviewFailedRun(levels[0].Id, Failed(0, 0, 100, 0, floors[i]));
                Assert.AreEqual(floors[i] < 5, pv.TooShortForCoins, "floors " + floors[i]);
                Assert.AreEqual(coins[i], s.ApplyFailedRun(levels[0].Id, Failed(0, 0, 100, 0, floors[i])).TotalCoins, "floors " + floors[i]);
            }
            // one star and more ignore the floors
            Assert.AreEqual(25, RunPayRates.Percent(false, 1, false, 0));
            Assert.AreEqual(50, RunPayRates.Percent(false, 2, false, 0));
            Assert.AreEqual(100, RunPayRates.Percent(true, 3, false, 0));
            Assert.AreEqual(25, RunPayRates.Percent(true, 0, false, 0), "a completed run ignores the floors");
            Assert.IsFalse(svc.PreviewFailedRun(levels[0].Id, Failed(1, 0, 100, 0, 0)).TooShortForCoins);
        }

        [Test]
        public void TooShortZeroStarRunIsNotAPaidRun()
        {
            for (int i = 0; i < 15; i++) Assert.AreEqual(0, svc.ApplyFailedRun(levels[0].Id, Failed(0, 0, 100, 0, 3)).TotalCoins);
            Assert.IsFalse(svc.PayLimitReached(levels[0].Id, 0));
            Assert.IsFalse(svc.PreviewFailedRun(levels[0].Id, Failed(3)).DailyLimitReached);
            Assert.AreEqual(170, svc.ApplyFailedRun(levels[0].Id, Failed(3)).TotalCoins, "still the first-time 50 percent of 340");
            for (int i = 0; i < 10; i++) svc.ApplyFailedRun(levels[0].Id, Failed(0, 0, 100, 0, 8));   // 15 percent runs ARE paid runs
            Assert.IsTrue(svc.PayLimitReached(levels[0].Id, 0), "1 + 10 paid runs");
        }

        [Test]
        public void FirstTimeBecomesRepeatAfterAFailedClearAndGemsPayOnce()
        {
            ClearUpTo(4);
            LevelDef gem = levels[4];
            RewardResult f = svc.ApplyFailedRun(gem.Id, Failed(3));   // 2 stars: first time, 50 percent, clears
            Assert.AreEqual(50, f.PayPercent);
            Assert.Greater(f.RewardGems, 0);
            RewardResult w = svc.ApplyRun(gem.Id, Won(7));            // cleared before: repeat 50 percent, no gems again
            Assert.AreEqual(50, w.PayPercent);
            Assert.AreEqual(0, w.RewardGems);
            Assert.AreEqual(0, w.PickupGems);
            Assert.AreEqual(RunPayRates.Apply(CoinPayoutRules.Payout(3, 0, 1.0, false, 0), 50) + w.HeroBonusCoins, w.TotalCoins);
        }

        [Test]
        public void ZeroStarFailedRunIsNotAClearAndDoesNotUnlock()
        {
            Assert.AreEqual(25, svc.PreviewFailedRun(levels[0].Id, Failed(0)).Percent);
            svc.ApplyFailedRun(levels[0].Id, Failed(0));
            Assert.IsFalse(svc.GetProgress(levels[0].Id).ClearedIn(0));
            Assert.IsFalse(svc.IsLevelUnlocked(levels[1], 0));
            // still first time afterwards: another 0 star failure pays 25 again, a 2 star failure the first-time 50
            Assert.AreEqual(25, svc.PreviewFailedRun(levels[0].Id, Failed(0)).Percent);
            Assert.AreEqual(50, svc.PreviewFailedRun(levels[0].Id, Failed(3)).Percent);
        }

        [Test]
        public void OtherLevelAndSettingAreFirstTimeIndependently()
        {
            svc.ApplyRun(levels[0].Id, Won(7));
            Assert.AreEqual(25, svc.PreviewFailedRun(levels[0].Id, Failed(0, 0, 100, 0)).Percent, "cleared in Relaxed: repeat");
            Assert.IsFalse(svc.PreviewFailedRun(levels[0].Id, Failed(3, 0, 100, 1)).Mastered, "Easy is a fresh path");
            Assert.AreEqual(50, svc.PreviewFailedRun(levels[0].Id, Failed(3, 0, 100, 1)).Percent);
            Assert.AreEqual(100, RunPayRates.Percent(true, 3, false));
            Assert.AreEqual(100, svc.ApplyRun(levels[0].Id, Won(7, 1)).PayPercent, "Easy first clear is full");
        }

        [Test]
        public void ApplyAndPreviewShareTheRoundingOfTheHelper()
        {
            Assert.AreEqual(120, RunPayRates.Apply(230, 50));
            Assert.AreEqual(230, RunPayRates.Apply(300, 75));
            Assert.AreEqual(170, RunPayRates.Apply(230, 75));
            Assert.AreEqual(300, RunPayRates.Apply(300, 100));
        }

        [Test]
        public void ComboStepsCountAndSettingBonusIsInsideTheFullFormula()
        {
            int full = CoinPayoutRules.Payout(2, 25, 1.0, false, 4);
            int exp = RunPayRates.Apply(full, 50);   // 2 stars, first time
            RewardResult r = svc.ApplyFailedRun(levels[0].Id, Failed(3, 25, 100, 4));
            // Insane is only reachable on level 1 (always open)
            Assert.AreEqual(exp, r.TotalCoins);
            Assert.Greater(r.SettingBonusCoins, 0);
        }

        [Test]
        public void ThreeStarLevelPaysTwentyFivePercentOnAFailedRun()
        {
            svc.ApplyRun(levels[0].Id, Won(7));
            RewardResult r = svc.ApplyFailedRun(levels[0].Id, Failed(3));
            Assert.AreEqual(RunPayRates.Apply(CoinPayoutRules.Payout(2, 0, 1.0, false, 0), 25), r.TotalCoins);
            Assert.AreEqual(90, r.TotalCoins);
        }

        [Test]
        public void TenPaidRunsOfAnyKindThenZeroButStarsAndCrownStillSave()
        {
            Assert.AreEqual(170, svc.ApplyFailedRun(levels[0].Id, Failed(3)).TotalCoins, "first: 50 percent of 340");
            for (int i = 1; i < FailedRunRules.MaxPaidRunsPerLevelPerDay - 1; i++)
                Assert.AreEqual(90, svc.ApplyFailedRun(levels[0].Id, Failed(3)).TotalCoins, "run " + i);
            Assert.AreEqual(30, svc.ApplyFailedRun(levels[0].Id, Failed(0)).TotalCoins, "10th paid run: a 0 star run pays 25 percent (repeat) and counts");
            RewardResult r = svc.ApplyFailedRun(levels[0].Id, Failed(3, 0, 700));
            Assert.AreEqual(0, r.TotalCoins);
            Assert.IsTrue(r.DailyLimitReached);
            Assert.AreEqual(2, svc.StarsOf(levels[0].Id, 0), "stars still saved");
            Assert.AreEqual(CrownScore.FromScore(700, 0), svc.BestCrown(levels[0].Id, 0), "crown still saved");
            FailedRunPreview pv = svc.PreviewFailedRun(levels[0].Id, Failed(3));
            Assert.AreEqual(0, pv.Coins);
            Assert.IsTrue(pv.DailyLimitReached);
            Assert.AreEqual(0, svc.ApplyRun(levels[0].Id, Won(7)).TotalCoins, "completed runs share the limit");
        }

        [Test]
        public void CompletedRunsShareTheLimitAndOtherLevelOrSettingStillPays()
        {
            for (int i = 0; i < 6; i++) Assert.Greater(svc.ApplyRun(levels[0].Id, Won(1)).TotalCoins, 0);
            for (int i = 0; i < 4; i++) Assert.Greater(svc.ApplyFailedRun(levels[0].Id, Failed(3)).TotalCoins, 0);
            RewardResult c = svc.ApplyRun(levels[0].Id, Won(1));
            Assert.AreEqual(0, c.TotalCoins, "11th paid run (completed) pays 0");
            Assert.IsTrue(c.DailyLimitReached);
            Assert.IsTrue(svc.GetProgress(levels[0].Id).ClearedIn(0));
            Assert.AreEqual(0, svc.ApplyFailedRun(levels[0].Id, Failed(3)).TotalCoins);
            Assert.Greater(svc.ApplyRun(levels[0].Id, Won(1, 1)).TotalCoins, 0, "another setting pays");
            Assert.Greater(svc.ApplyRun(levels[1].Id, Won(1)).TotalCoins, 0, "another level pays");
        }

        [Test]
        public void EveryFailedRunIsPaidAndUsesThePayLimit()
        {
            for (int i = 0; i < 10; i++) Assert.Greater(svc.ApplyFailedRun(levels[0].Id, Failed(i % 2)).TotalCoins, 0);
            Assert.IsTrue(svc.PayLimitReached(levels[0].Id, 0), "0 and 1 star runs use the pay limit now");
            Assert.AreEqual(0, svc.ApplyFailedRun(levels[0].Id, Failed(3)).TotalCoins);
        }

        [Test]
        public void TheLimitIsFreshTheNextDay()
        {
            System.DateTime now = new System.DateTime(2026, 12, 21, 12, 0, 0);
            var s = TestSave.Service(repo, clock: () => now, weekClock: () => now);
            for (int i = 0; i < 10; i++) s.ApplyFailedRun(levels[0].Id, Failed(3));
            Assert.AreEqual(0, s.ApplyFailedRun(levels[0].Id, Failed(3)).TotalCoins);
            now = now.AddDays(1);
            Assert.AreEqual(90, s.ApplyFailedRun(levels[0].Id, Failed(3)).TotalCoins, "cleared already: repeat 25 percent of 340");
        }

        [Test]
        public void StarsNeverAddTwiceAndStayWithinThree()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(1));
            svc.ApplyFailedRun(levels[0].Id, Failed(1));
            Assert.AreEqual(1, svc.StarsOf(levels[0].Id, 0));
            FailedRunPreview pv = svc.PreviewFailedRun(levels[0].Id, Failed(3));
            Assert.AreEqual(1, pv.StarsGained);
            Assert.AreEqual(2, pv.StarsTotalAfter);
            svc.ApplyFailedRun(levels[0].Id, Failed(7));
            svc.ApplyFailedRun(levels[0].Id, Failed(7));
            Assert.AreEqual(3, svc.StarsOf(levels[0].Id, 0));
            Assert.AreEqual(0, svc.StarsOf(levels[0].Id, 1), "other settings keep their own stars");
        }

        [Test]
        public void OneStarIsNoClearAndDoesNotUnlock()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(1));
            LevelProgress p = svc.GetProgress(levels[0].Id);
            Assert.IsFalse(p.ClearedIn(0));
            Assert.IsFalse(svc.IsLevelUnlocked(levels[1], 0));
            Assert.AreEqual(1, svc.StarsOf(levels[0].Id, 0));
        }

        [Test]
        public void TwoStarsIsAClearUnlocksNextLevelAndPaysFirstClearGems()
        {
            ClearUpTo(4);
            LevelDef gem = levels[4];
            Assert.Greater(RewardCalculator.MilestoneGemsOf(gem), 0);
            int gemsBefore = svc.Data.Gems;
            FailedRunPreview pv = svc.PreviewFailedRun(gem.Id, Failed(3));
            Assert.IsTrue(pv.CountsAsClear);
            Assert.AreEqual(levels[5].Id, pv.UnlockedLevelId);
            RewardResult r = svc.ApplyFailedRun(gem.Id, Failed(3));
            Assert.AreEqual(RewardCalculator.MilestoneGemsOf(gem), r.RewardGems);
            Assert.AreEqual(gemsBefore + r.TotalGems, svc.Data.Gems);
            Assert.IsTrue(svc.GetProgress(gem.Id).ClearedIn(0));
            Assert.IsTrue(svc.IsLevelUnlocked(levels[5], 0));
            // a later real completion pays no first-clear gems again
            RewardResult w = svc.ApplyRun(gem.Id, Won(7));
            Assert.AreEqual(0, w.RewardGems);
            Assert.IsFalse(w.FirstClearEver);
        }

        [Test]
        public void StarsOnlyRunThenRealCompletionStillCountsAsFirstClear()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(1));
            RewardResult w = svc.ApplyRun(levels[0].Id, Won(1));
            Assert.IsTrue(w.FirstClear);
            Assert.IsTrue(svc.GetProgress(levels[0].Id).ClearedIn(0));
        }

        [Test]
        public void CrownKeepsTheBestOfTheSlotWhateverTheRunEndedWith()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(0, 0, 400));
            int high = svc.BestCrown(levels[0].Id, 0);
            Assert.AreEqual(CrownScore.FromScore(400, 0), high);
            svc.ApplyFailedRun(levels[0].Id, Failed(0, 0, 100));
            Assert.AreEqual(high, svc.BestCrown(levels[0].Id, 0), "a lower failed run does not replace it");
            svc.ApplyFailedRun(levels[0].Id, Failed(0, 0, 900));
            Assert.AreEqual(CrownScore.FromScore(900, 0), svc.BestCrown(levels[0].Id, 0));
        }

        [Test]
        public void FailedClearRecordsPaceAndMedalButNeverABestTime()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(3));
            var rec = new RunRecord { Kind = RunKind.Level, LevelId = levels[0].Id, Floors = 20, Ticks = 1800, Mode = 0, Failed = true };
            RecordResult res = svc.RecordRun(rec);
            Assert.IsTrue(res.Counted);
            Assert.IsTrue(res.NewBestPace);
            Assert.IsFalse(res.NewBestTime);
            Assert.IsFalse(res.PaceClear);
            Assert.AreEqual(0, svc.BestTime(levels[0].Id, 0));
            Assert.IsTrue(svc.BestPace(levels[0].Id, 0).IsValid);
        }

        [Test]
        public void CountersTakeCoinsAndStarsButNotLevelCompletions()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(3));
            Assert.AreEqual(2, svc.RewardStatValue(RewardTab.Daily, RewardStat.StarsEarned));
            Assert.Greater(svc.RewardStatValue(RewardTab.Daily, RewardStat.CoinsEarned), 0);
            Assert.AreEqual(0, svc.RewardStatValue(RewardTab.Daily, RewardStat.Levels));
        }

        // ---- clear and region unlock (owner 2026-12-19): failed or completed with 2 or 3 stars clears; the 25th level in ONE setting opens the next region ----

        void ClearAll24(ProgressService s, int mode)
        {
            for (int i = 0; i < levels.Count - 1; i++) s.ApplyRun(levels[i].Id, Won(1, mode));
        }

        RegionDef NextRegionOrIgnore()
        {
            RegionDef r1 = repo.GetRegionByIndex(1);
            RegionDef r2 = repo.TryGetRegionByIndex(2);
            if (r2 == null || !svc.IsRegionPlayable(r2)) Assert.Ignore("region 2 is not playable in the test content");
            Assert.IsFalse(svc.IsRegionUnlocked(r2), "region 2 starts locked");
            Assert.AreEqual(25, r1.Levels.Count, "region 1 has 25 levels");
            return r2;
        }

        // kind: 0 failed 2 stars, 1 failed 3 stars, 2 completed 2 stars, 3 completed 3 stars
        static RunOutcome KindRun(int kind, int mode)
        {
            switch (kind)
            {
                case 0: return Failed(3, 0, 100, mode);
                case 1: return Failed(7, 0, 100, mode);
                case 2: return Won(3, mode);
                default: return Won(7, mode);
            }
        }

        RewardResult Apply25th(ProgressService s, int kind, int mode)
        {
            LevelDef last = levels[levels.Count - 1];
            RunOutcome run = KindRun(kind, mode);
            return run.Completed ? s.ApplyRun(last.Id, run) : s.ApplyFailedRun(last.Id, run);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void TwoOrThreeStarsOnThe25thLevelOpensTheNextRegion(int kind)
        {
            RegionDef r2 = NextRegionOrIgnore();
            ClearAll24(svc, 0);
            Assert.IsFalse(svc.IsRegionUnlocked(r2), "24 of 25 cleared: still locked");
            LevelDef last = levels[levels.Count - 1];
            RunOutcome run = KindRun(kind, 0);
            if (!run.Completed)
            {
                FailedRunPreview pv = svc.PreviewFailedRun(last.Id, run);
                Assert.IsTrue(pv.CountsAsClear);
                Assert.AreEqual(r2.Id, pv.UnlockedRegionId, "preview names the region");
                Assert.IsFalse(svc.IsRegionUnlocked(r2), "preview changes nothing");
            }
            RewardResult r = Apply25th(svc, kind, 0);
            Assert.AreEqual(r2.Id, r.UnlockedRegionId);
            Assert.IsTrue(svc.IsRegionUnlocked(r2));
            Assert.IsTrue(svc.Data.UnlockedRegions.Contains(r2.Id));
            Assert.IsTrue(svc.GetProgress(last.Id).ClearedIn(0));
            Assert.AreEqual(25, svc.LevelsClearedInRegion(repo.GetRegionByIndex(1), 0));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void FailedRunWithZeroOrOneStarOnThe25thLevelDoesNotOpenTheRegion(int stars)
        {
            RegionDef r2 = NextRegionOrIgnore();
            ClearAll24(svc, 0);
            LevelDef last = levels[levels.Count - 1];
            RunOutcome run = Failed(MaskOf(stars));
            Assert.IsNull(svc.PreviewFailedRun(last.Id, run).UnlockedRegionId);
            RewardResult r = svc.ApplyFailedRun(last.Id, run);
            Assert.IsNull(r.UnlockedRegionId);
            Assert.IsFalse(svc.IsRegionUnlocked(r2));
            Assert.IsFalse(svc.GetProgress(last.Id).ClearedIn(0));
            Assert.AreEqual(24, svc.LevelsClearedInRegion(repo.GetRegionByIndex(1), 0));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Twenty4InOneSettingAndThe25thInAnotherDoesNotOpenTheRegion(int kind)
        {
            RegionDef r2 = NextRegionOrIgnore();
            ClearAll24(svc, 0);
            LevelDef last = levels[levels.Count - 1];
            // Setting 1 has its own path: its 25th level is locked, so the run there pays and unlocks nothing.
            Assert.IsFalse(svc.IsLevelUnlocked(last, 1), "setting 1 path is separate");
            RunOutcome other = KindRun(kind, 1);
            Assert.IsFalse(svc.PreviewFailedRun(last.Id, Failed(7, 0, 100, 1)).Valid, "locked in setting 1");
            if (!other.Completed) Assert.IsNull(svc.ApplyFailedRun(last.Id, other).UnlockedRegionId);
            Assert.IsFalse(svc.IsRegionUnlocked(r2), "24 in setting 0 are not enough");
            Assert.AreEqual(24, svc.LevelsClearedInRegion(repo.GetRegionByIndex(1), 0));
            Assert.AreEqual(0, svc.LevelsClearedInRegion(repo.GetRegionByIndex(1), 1));
        }

        [Test]
        public void Setting1Level25ClearedAfter24InSetting1WhileSetting0Has24DoesOpen()
        {
            RegionDef r2 = NextRegionOrIgnore();
            ClearAll24(svc, 0);
            ClearAll24(svc, 1);
            Assert.IsFalse(svc.IsRegionUnlocked(r2), "24 + 24 across two settings is not 25 in one");
            RewardResult r = Apply25th(svc, 1, 1);   // failed 3 stars in setting 1
            Assert.AreEqual(r2.Id, r.UnlockedRegionId);
            Assert.IsTrue(svc.IsRegionUnlocked(r2));
        }

        [Test]
        public void MixedSettingsCountPerSettingNotInTotal()
        {
            RegionDef r2 = NextRegionOrIgnore();
            ClearAll24(svc, 0);
            // level 1..12 of setting 1 only, then the 25th in setting 0 is the single 25th clear of that setting
            for (int i = 0; i < 12; i++) svc.ApplyRun(levels[i].Id, Won(1, 1));
            Assert.IsFalse(svc.IsRegionUnlocked(r2));
            Apply25th(svc, 0, 0);
            Assert.IsTrue(svc.IsRegionUnlocked(r2), "25 in setting 0 opens it for every setting");
            Assert.IsTrue(svc.IsRegionUnlocked(r2));
        }

        [Test]
        public void CompletedRunAndLockedLevelGiveNothing()
        {
            Assert.IsFalse(svc.PreviewFailedRun(levels[0].Id, Won(7)).Valid);
            int coins = svc.Data.Coins;
            Assert.AreEqual(0, svc.ApplyFailedRun(levels[3].Id, Failed(7)).TotalCoins, "locked");
            Assert.AreEqual(coins, svc.Data.Coins);
        }
    }
}
