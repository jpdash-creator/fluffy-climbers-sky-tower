using System;
using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Simulation;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// The coin payout MATRIX (owner 2026-12-19, final table): every run kind (completed / failed) x stars 0..3 x cleared-before or not x all five Gameplay settings x regions 1..5
    /// (first level and levels 5 and 25 of each) for ApplyRun, ApplyFailedRun and PreviewFailedRun, floors and combo boundaries, rounding, the 10-paid-runs-per-day limit
    /// (levels, settings, midnight), absurd inputs, locked and unknown levels, API misuse, and the "never worth dying on purpose" invariants.
    /// The expected numbers come from an INDEPENDENT oracle in this file (integer percent math written from the owner table), never from RunPayRates or CoinPayoutRules.
    /// Coverage notes: Planning/test-coverage/coins.md.
    /// </summary>
    public class CoinPayoutMatrixTests
    {
        ContentRepository repo;
        DateTime now;

        [OneTimeSetUp]
        public void LoadContent() { repo = ContentRepository.LoadFromResources(); }

        [SetUp]
        public void SetUp() { now = new DateTime(2026, 12, 21, 12, 0, 0); }

        // ------------------------------------------------------------------ independent oracle

        static readonly int[] FactorPct = { 100, 105, 105, 105, 105 };   // regions 1..5
        static readonly int[] BonusPct = { 0, 5, 10, 15, 25 };           // Relaxed .. Insane
        static readonly int[] FixedGems = { 1, 2, 2, 3, 4 };             // levels 5/10/15/20/25

        /// <summary>The full level formula: (56 + 48 per star + 4 per combo step) x region factor, setting bonus, x2.25 rounded to 10 (owner 2026-12-19: x1.5 on top of the 50 percent raise).</summary>
        static int FullPayout(int region, int stars, int steps, int mode)
        {
            long f = FactorPct[region - 1];
            long baseCoins = 56 + 48L * stars;
            long combo = 4L * steps;
            long gross = (baseCoins * f + 50) / 100 + (combo * f + 50) / 100;
            long withBonus = (gross * (100 + BonusPct[mode]) + 50) / 100;
            return (int)((withBonus * 225 + 500) / 1000 * 10);   // x2.25 (own constant: the oracle never reads CoinPayoutRules)
        }

        /// <summary>Percent of the owner table; floors only matter for a failed 0-star run.</summary>
        static int Pct(bool completed, int stars, bool cleared, int floors)
        {
            if (completed)
            {
                if (stars <= 1) return 25;
                if (cleared) return 50;
                return stars >= 3 ? 100 : 75;
            }
            if (stars <= 0)
            {
                if (floors < 5) return 0;
                if (floors <= 10) return 15;
                return 25;
            }
            if (cleared) return 25;
            return stars >= 3 ? 75 : (stars == 2 ? 50 : 25);
        }

        /// <summary>percent of the full amount, rounded half up to the nearest 10.</summary>
        static int Pay(int full, int pct)
        {
            if (pct >= 100) return full;
            return (int)(((long)full * pct + 500) / 1000 * 10);
        }

        static int MaskOf(int stars) { return stars <= 0 ? 0 : (1 << stars) - 1; }

        static int PopCount3(int mask)
        {
            int n = 0;
            for (int m = mask & 7; m != 0; m >>= 1) n += m & 1;
            return n;
        }

        static RunOutcome Run(bool completed, int stars, int steps, int mode, int floors = 30, int score = 500)
        {
            return new RunOutcome { Completed = completed, StarMask = MaskOf(stars), CoinsCollected = steps * 5, Mode = mode, Floors = floors, Score = score };
        }

        static int LevelCoins(RewardResult r) { return r.PayoutCoins + r.SettingBonusCoins; }

        static string Tag(string what, int region, int index, int mode, bool completed, int stars, bool cleared, int steps, int floors)
        {
            return what + " r" + region + " lvl" + index + " mode" + mode + (completed ? " completed " : " failed ") + stars + "*" + (cleared ? " cleared" : " first") + " steps" + steps + " floors" + floors;
        }

        // ------------------------------------------------------------------ state builders

        sealed class Ctx
        {
            public ProgressService Svc;
            public RegionDef Region;
            public string Id;
            public int Index;
            public int RegionIndex;
        }

        /// <summary>
        /// A fresh save with region <paramref name="region"/> open, every level before <paramref name="index"/> cleared in <paramref name="runMode"/>, and the level itself
        /// cleared in <paramref name="clearedMode"/> (-1 = not cleared in any setting). Uses the injected clock <see cref="now"/>.
        /// </summary>
        Ctx Make(int region, int index, int runMode, int clearedMode)
        {
            RegionDef rd = repo.GetRegionByIndex(region);
            Assert.AreEqual(25, rd.Levels.Count, "region " + region + " has 25 levels");
            ProgressService svc = TestSave.Service(repo, clock: () => now, weekClock: () => now);
            if (region > 1) svc.Data.UnlockedRegions.Add(rd.Id);
            for (int i = 0; i < index - 1; i++) svc.Data.Levels[rd.Levels[i]] = TestSave.Cleared(1, runMode);
            string id = rd.Levels[index - 1];
            if (clearedMode >= 0) svc.Data.Levels[id] = TestSave.Cleared(1, clearedMode);
            return new Ctx { Svc = svc, Region = rd, Id = id, Index = index, RegionIndex = region };
        }

        static RewardResult Play(ProgressService s, string id, RunOutcome run)
        {
            return run.Completed ? s.ApplyRun(id, run) : s.ApplyFailedRun(id, run);
        }

        /// <summary>Plays one run on a prepared context and asserts everything the final table says about it. Returns the result.</summary>
        RewardResult PlayAndCheck(Ctx c, RunOutcome run, bool cleared, int clearedOther = -1)
        {
            ProgressService s = c.Svc;
            int mode = Math.Min(Math.Max(run.Mode, 0), 4);
            int stars = PopCount3(run.StarMask);
            int steps = run.CoinsCollected < 0 ? 0 : run.CoinsCollected / 5;
            string tag = Tag("", c.RegionIndex, c.Index, mode, run.Completed, stars, cleared, steps, run.Floors);

            int pct = Pct(run.Completed, stars, cleared, run.Floors);
            int expectTotal = Pay(FullPayout(c.RegionIndex, stars, steps, mode), pct);
            int expectBase = Pay(FullPayout(c.RegionIndex, stars, steps, 0), pct);
            bool clearAfter = cleared || run.Completed || stars >= 2;
            bool firstEver = !cleared && clearedOther < 0;
            int coinsBefore = s.Data.Coins, gemsBefore = s.Data.Gems;

            FailedRunPreview pv = default(FailedRunPreview);
            if (!run.Completed) pv = s.PreviewFailedRun(c.Id, run);
            RewardResult r = Play(s, c.Id, run);

            Assert.AreEqual(pct, r.PayPercent, "percent " + tag);
            Assert.AreEqual(expectBase, r.PayoutCoins, "base coins " + tag);
            Assert.AreEqual(expectTotal, LevelCoins(r), "level coins " + tag);
            Assert.AreEqual(BonusPct[mode], r.SettingBonusPercent, "setting bonus percent " + tag);
            Assert.AreEqual(mode, r.Mode, "mode " + tag);
            Assert.IsFalse(r.DailyLimitReached, "one run is never limited " + tag);
            Assert.GreaterOrEqual(r.HeroBonusCoins, 0, "hero bonus " + tag);
            if (!(firstEver && clearAfter && c.Index % 5 == 0)) Assert.AreEqual(0, r.HeroBonusCoins, "hero bonus only on a first clear of a milestone level " + tag);
            Assert.AreEqual(coinsBefore + r.TotalCoins, s.Data.Coins, "wallet coins " + tag);
            Assert.AreEqual(gemsBefore + r.TotalGems, s.Data.Gems, "wallet gems " + tag);

            // gems: once per level, first clear in any setting, milestone levels only
            int expectGems = firstEver && clearAfter && c.Index % 5 == 0 ? FixedGems[c.Index / 5 - 1] : 0;
            Assert.AreEqual(expectGems, r.RewardGems, "fixed gems " + tag);
            Assert.AreEqual(0, r.PickupGems, "no pickups taken " + tag);

            // clear, stars, unlocks
            Assert.AreEqual(clearAfter, s.IsLevelCleared(c.Id, mode), "cleared after " + tag);
            int expectMask = (cleared ? 1 : 0) | (run.StarMask & 7);
            Assert.AreEqual(expectMask, s.StarMaskOf(c.Id, mode), "star mask " + tag);
            for (int m = 0; m < 5; m++)
                if (m != mode)
                {
                    Assert.AreEqual(m == clearedOther ? 1 : 0, s.StarMaskOf(c.Id, m), "other setting " + m + " keeps its own stars " + tag);
                    Assert.AreEqual(m == clearedOther, s.IsLevelCleared(c.Id, m), "other setting " + m + " keeps its own clear " + tag);
                }
            if (c.Index < 25)
            {
                LevelDef next = repo.GetLevel(c.Region.Levels[c.Index]);
                Assert.AreEqual(clearAfter, s.IsLevelUnlocked(next, mode), "next level unlocked " + tag);
                for (int m = 0; m < 5; m++) if (m != mode) Assert.AreEqual(m == clearedOther, s.IsLevelUnlocked(next, m), "next level of setting " + m + " " + tag);
            }
            else if (!cleared)
            {
                RegionDef nextRegion = repo.TryGetRegionByIndex(c.RegionIndex + 1);
                bool opens = clearAfter && c.RegionIndex < 5;   // regions above 5 are not playable
                Assert.AreEqual(opens ? nextRegion.Id : null, r.UnlockedRegionId, "unlocked region id " + tag);
                if (nextRegion != null) Assert.AreEqual(opens, s.IsRegionUnlocked(nextRegion), "next region unlocked " + tag);
            }

            if (!run.Completed)
            {
                Assert.IsTrue(pv.Valid, "preview valid " + tag);
                Assert.AreEqual(r.PayPercent, pv.Percent, "preview percent " + tag);
                Assert.AreEqual(r.TotalCoins, pv.Coins, "preview coins " + tag);
                Assert.AreEqual(r.TotalGems, pv.Gems, "preview gems " + tag);
                Assert.AreEqual(stars >= 2, pv.CountsAsClear, "preview clear " + tag);
                Assert.AreEqual(stars >= 2 && !cleared, pv.FirstClear, "preview first clear " + tag);
                Assert.AreEqual(cleared, pv.Mastered, "preview mastered " + tag);
                Assert.AreEqual(stars == 0 && run.Floors < 5, pv.TooShortForCoins, "preview too short " + tag);
                Assert.IsFalse(pv.DailyLimitReached, "preview limit " + tag);
                Assert.IsFalse(pv.NeedsStarsForCoins, "obsolete flag " + tag);
                Assert.AreEqual(stars, pv.StarsInRun, "preview stars " + tag);
                Assert.AreEqual(PopCount3(expectMask), pv.StarsTotalAfter, "preview total stars after " + tag);
                if (c.Index < 25 && pv.FirstClear) Assert.AreEqual(c.Region.Levels[c.Index], pv.UnlockedLevelId, "preview next level " + tag);
                else if (!pv.FirstClear) Assert.IsNull(pv.UnlockedLevelId, "preview no next level " + tag);
                Assert.AreEqual(r.UnlockedRegionId, pv.UnlockedRegionId, "preview region " + tag);
            }
            return r;
        }

        // ------------------------------------------------------------------ 0. the content the oracle assumes

        [Test]
        public void ContentRegionsHaveThePinnedCoinFactorsAnd25Levels()
        {
            for (int r = 1; r <= 5; r++)
            {
                RegionDef rd = repo.GetRegionByIndex(r);
                Assert.AreEqual(FactorPct[r - 1] / 100.0, rd.CoinFactor, 1e-9, "region " + r);
                Assert.AreEqual(FactorPct[r - 1], CoinPayoutRules.RegionFactorPercentOf(r), "table region " + r);
                Assert.AreEqual(25, rd.Levels.Count);
                for (int i = 0; i < 25; i++) Assert.AreEqual(i + 1, repo.GetLevel(rd.Levels[i]).Index, "level order region " + r);
            }
        }

        [Test]
        public void OracleReproducesTheKnownRegion1Table()
        {
            int[] full = { 130, 230, 340, 450 };
            for (int st = 0; st < 4; st++) Assert.AreEqual(full[st], FullPayout(1, st, 0, 0), "stars " + st);
            Assert.AreEqual(Pay(FullPayout(1, 3, 0, 0), 75), 340);
            Assert.AreEqual(120, Pay(230, 50));
            Assert.AreEqual(60, Pay(230, 25));
            Assert.AreEqual(110, Pay(450, 25));
        }

        // ------------------------------------------------------------------ 1. the matrix

        [Test]
        public void CompletedRunMatrix_AllRegionsSettingsStarsAndClearedStates()
        {
            foreach (int region in new[] { 1, 2, 3, 4, 5 })
                foreach (int index in new[] { 1, 5, 25 })
                    foreach (int mode in new[] { 0, 1, 2, 3, 4 })
                        foreach (bool cleared in new[] { false, true })
                            foreach (int stars in new[] { 0, 1, 2, 3 })
                                foreach (int steps in new[] { 0, 3 })
                                {
                                    Ctx c = Make(region, index, mode, cleared ? mode : -1);
                                    PlayAndCheck(c, Run(true, stars, steps, mode), cleared);
                                }
        }

        [Test]
        public void FailedRunMatrix_AllRegionsSettingsStarsAndClearedStates_PreviewEqualsApply()
        {
            foreach (int region in new[] { 1, 2, 3, 4, 5 })
                foreach (int index in new[] { 1, 5, 25 })
                    foreach (int mode in new[] { 0, 1, 2, 3, 4 })
                        foreach (bool cleared in new[] { false, true })
                            foreach (int stars in new[] { 0, 1, 2, 3 })
                                foreach (int steps in new[] { 0, 3 })
                                {
                                    Ctx c = Make(region, index, mode, cleared ? mode : -1);
                                    PlayAndCheck(c, Run(false, stars, steps, mode, 30), cleared);
                                }
        }

        [Test]
        public void ClearedInAnotherSettingIsStillFirstTimeInThisOne()
        {
            foreach (int region in new[] { 1, 3 })
                foreach (int mode in new[] { 0, 1, 2, 3, 4 })
                    foreach (bool completed in new[] { false, true })
                        foreach (int stars in new[] { 0, 1, 2, 3 })
                        {
                            int other = (mode + 1) % 5;
                            Ctx c = Make(region, 1, mode, other);
                            RewardResult r = PlayAndCheck(c, Run(completed, stars, 2, mode), false, other);
                            Assert.IsTrue(c.Svc.IsLevelCleared(c.Id, other), "the other setting keeps its clear");
                            Assert.AreEqual(Pct(completed, stars, false, 30), r.PayPercent);
                        }
        }

        [Test]
        public void ComboStepsAcrossEveryPercentAndSetting()
        {
            foreach (int steps in new[] { 0, 1, 5, 50, 1000 })
                foreach (int region in new[] { 1, 2, 5 })
                    foreach (int mode in new[] { 0, 1, 2, 3, 4 })
                        foreach (bool completed in new[] { false, true })
                            foreach (bool cleared in new[] { false, true })
                                foreach (int stars in new[] { 0, 1, 2, 3 })
                                {
                                    Ctx c = Make(region, 1, mode, cleared ? mode : -1);
                                    PlayAndCheck(c, Run(completed, stars, steps, mode, 30), cleared);
                                }
        }

        [Test]
        public void ComboStepsAre4CoinsEachBeforeFactors()
        {
            // region 1, Relaxed, 3 stars completed first: (56 + 144 + 4 x steps) x 2.25 rounded to 10
            int[] steps = { 0, 1, 5, 50 };
            int[] expect = { 450, 460, 500, 900 };   // 200 -> 450, 204 -> 459 -> 460, 220 -> 495 -> 500, 400 -> 900
            for (int i = 0; i < steps.Length; i++)
            {
                Ctx c = Make(1, 1, 0, -1);
                Assert.AreEqual(expect[i], c.Svc.ApplyRun(c.Id, Run(true, 3, steps[i], 0)).TotalCoins, "steps " + steps[i]);
            }
        }

        // ------------------------------------------------------------------ 2. floors boundaries (failed 0 stars only)

        static readonly int[] FloorValues = { int.MinValue, -1, 0, 1, 4, 5, 6, 9, 10, 11, 12, 100, int.MaxValue };

        [Test]
        public void ZeroStarFailedRunByFloors_Boundaries()
        {
            foreach (int region in new[] { 1, 5 })
                foreach (int mode in new[] { 0, 2, 4 })
                    foreach (bool cleared in new[] { false, true })
                        foreach (int floors in FloorValues)
                        {
                            Ctx c = Make(region, 1, mode, cleared ? mode : -1);
                            RewardResult r = PlayAndCheck(c, Run(false, 0, 0, mode, floors), cleared);
                            int expectPct = floors < 5 ? 0 : (floors <= 10 ? 15 : 25);
                            Assert.AreEqual(expectPct, r.PayPercent, "floors " + floors);
                            if (floors < 5) Assert.AreEqual(0, r.TotalCoins, "too short pays nothing, floors " + floors);
                            Assert.IsFalse(c.Svc.PayLimitReached(c.Id, mode), "one run");
                        }
        }

        [Test]
        public void ZeroStarFloorsAt5_10_AreFifteenPercentRoundedToTen()
        {
            // region 1 Relaxed 0 stars full 130: 15% = 19.5 -> 20, 25% = 32.5 -> 30; Insane 0 stars: (56 x 1.25 = 70) x 2.25 = 157.5 -> 160: 15% = 24 -> 20, 25% = 40
            int[] floors = { 4, 5, 10, 11 };
            int[] relaxed = { 0, 20, 20, 30 };
            int[] insane = { 0, 20, 20, 40 };
            Assert.AreEqual(160, FullPayout(1, 0, 0, 4), "oracle: Insane 0 stars");
            for (int i = 0; i < floors.Length; i++)
            {
                Ctx a = Make(1, 1, 0, -1);
                Assert.AreEqual(relaxed[i], a.Svc.ApplyFailedRun(a.Id, Run(false, 0, 0, 0, floors[i])).TotalCoins, "Relaxed floors " + floors[i]);
                Ctx b = Make(1, 1, 4, -1);
                Assert.AreEqual(insane[i], b.Svc.ApplyFailedRun(b.Id, Run(false, 0, 0, 4, floors[i])).TotalCoins, "Insane floors " + floors[i]);
            }
        }

        [Test]
        public void StarsOneToThreeIgnoreFloorsAndCompletedRunsIgnoreFloors()
        {
            foreach (int floors in FloorValues)
                foreach (bool completed in new[] { false, true })
                    foreach (int stars in new[] { 1, 2, 3 })
                    {
                        Ctx c = Make(2, 1, 1, -1);
                        RewardResult r = PlayAndCheck(c, Run(completed, stars, 1, 1, floors), false);
                        Assert.AreEqual(Pct(completed, stars, false, 30), r.PayPercent, "floors " + floors);
                    }
            foreach (int floors in new[] { int.MinValue, 0, 4 })
            {
                Ctx c = Make(1, 1, 0, -1);
                Assert.AreEqual(30, c.Svc.ApplyRun(c.Id, Run(true, 0, 0, 0, floors)).TotalCoins, "completed 0 stars, floors " + floors);
            }
        }

        // ------------------------------------------------------------------ 3. percent table and rounding (pure)

        [Test]
        public void RatePercentTableEveryCellAndClamps()
        {
            foreach (bool completed in new[] { false, true })
                foreach (bool cleared in new[] { false, true })
                    foreach (int stars in new[] { 0, 1, 2, 3 })
                        foreach (int floors in new[] { 0, 4, 5, 10, 11, 1000 })
                            Assert.AreEqual(Pct(completed, stars, cleared, floors), RunPayRates.Percent(completed, stars, cleared, floors), completed + " " + stars + " " + cleared + " " + floors);
            // stars are clamped to 0..3
            Assert.AreEqual(RunPayRates.Percent(true, 3, false), RunPayRates.Percent(true, 9, false));
            Assert.AreEqual(RunPayRates.Percent(true, 0, false), RunPayRates.Percent(true, -4, false));
            Assert.AreEqual(RunPayRates.Percent(false, 3, true), RunPayRates.Percent(false, int.MaxValue, true));
            // the default floors argument means "long enough"
            Assert.AreEqual(25, RunPayRates.Percent(false, 0, false));
            Assert.AreEqual(25, RunPayRates.Percent(false, 0, true));
        }

        [Test]
        public void TooShortOnlyForAFailedZeroStarRunUnderFiveFloors()
        {
            foreach (int floors in FloorValues)
            {
                Assert.AreEqual(floors < 5, RunPayRates.TooShort(false, 0, floors), "failed 0 stars " + floors);
                Assert.AreEqual(floors < 5, RunPayRates.TooShort(false, -3, floors), "negative stars " + floors);
                Assert.IsFalse(RunPayRates.TooShort(false, 1, floors));
                Assert.IsFalse(RunPayRates.TooShort(false, 3, floors));
                Assert.IsFalse(RunPayRates.TooShort(true, 0, floors));
            }
        }

        [Test]
        public void ApplyRoundsHalfUpToTenAtEveryPercent()
        {
            int[] pcts = { 0, 15, 25, 50, 75, 100 };
            for (int amount = 0; amount <= 3000; amount += 5)
                foreach (int pct in pcts)
                    Assert.AreEqual(Pay(amount, pct), RunPayRates.Apply(amount, pct), amount + " x " + pct);
        }

        [TestCase(10, 15, 0)]    // 1.5
        [TestCase(30, 15, 0)]    // 4.5
        [TestCase(40, 15, 10)]   // 6.0
        [TestCase(50, 15, 10)]   // 7.5
        [TestCase(70, 15, 10)]   // 10.5
        [TestCase(110, 15, 20)]  // 16.5
        [TestCase(10, 25, 0)]    // 2.5
        [TestCase(20, 25, 10)]   // 5.0 half up
        [TestCase(30, 25, 10)]   // 7.5
        [TestCase(70, 25, 20)]   // 17.5
        [TestCase(230, 25, 60)]  // 57.5
        [TestCase(300, 25, 80)]  // 75
        [TestCase(10, 50, 10)]   // 5.0 half up
        [TestCase(230, 50, 120)] // 115
        [TestCase(10, 75, 10)]   // 7.5
        [TestCase(230, 75, 170)] // 172.5
        [TestCase(300, 100, 300)]
        [TestCase(75, 50, 40)]   // odd amount 37.5 -> 40 (37 + 5 = 42)
        [TestCase(25, 50, 10)]   // 12.5 -> 10
        [TestCase(15, 25, 0)]    // 3.75
        [TestCase(35, 25, 10)]   // 8.75
        [TestCase(0, 25, 0)]
        [TestCase(-100, 25, 0)]  // negative pays nothing
        public void ApplyKnownRoundingValues(int full, int pct, int expected)
        {
            Assert.AreEqual(expected, RunPayRates.Apply(full, pct));
        }

        [Test]
        public void ApplyAtHugeAmountsNeverOverflows()
        {
            foreach (int pct in new[] { 15, 25, 50, 75 })
            {
                int v = RunPayRates.Apply(int.MaxValue, pct);
                Assert.GreaterOrEqual(v, 0);
                Assert.LessOrEqual(v, int.MaxValue);
                Assert.AreEqual(0, v % 10, "a multiple of 10 at " + pct);
            }
            Assert.AreEqual(int.MaxValue, RunPayRates.Apply(int.MaxValue, 100));
        }

        [Test]
        public void FailedClearThresholdIsTwoStarBits()
        {
            int[] clears = { 3, 5, 6, 7, 15, 255, -1, int.MaxValue };
            int[] noClears = { 0, 1, 2, 4, 8, 16, 9, 0xF8, int.MinValue };
            foreach (int m in clears) Assert.IsTrue(FailedRunRules.CountsAsClear(m), "mask " + m);
            foreach (int m in noClears) Assert.IsFalse(FailedRunRules.CountsAsClear(m), "mask " + m);
            Assert.AreEqual(10, FailedRunRules.MaxPaidRunsPerLevelPerDay);
        }

        // ------------------------------------------------------------------ 4. the owner's example and clear semantics

        [Test]
        public void OwnerSequenceFailed2_Failed3_Completed3_Completed2()
        {
            Ctx c = Make(1, 1, 0, -1);
            ProgressService s = c.Svc;
            RewardResult a = s.ApplyFailedRun(c.Id, Run(false, 2, 0, 0));   // first time: 50 percent of 340, a clear
            Assert.AreEqual(170, a.TotalCoins); Assert.AreEqual(50, a.PayPercent); Assert.IsTrue(s.IsLevelCleared(c.Id, 0));
            RewardResult b = s.ApplyFailedRun(c.Id, Run(false, 3, 0, 0));   // already cleared: failed = 25 percent of 450 = 112.5 -> 110
            Assert.AreEqual(110, b.TotalCoins); Assert.AreEqual(25, b.PayPercent);
            RewardResult d = s.ApplyRun(c.Id, Run(true, 3, 0, 0));          // cleared: repeat 50 percent of 450 = 225 -> 230
            Assert.AreEqual(230, d.TotalCoins); Assert.AreEqual(50, d.PayPercent);
            RewardResult e = s.ApplyRun(c.Id, Run(true, 2, 0, 0));          // repeat: 50 percent of 340 = 170
            Assert.AreEqual(170, e.TotalCoins); Assert.AreEqual(50, e.PayPercent);
            Assert.IsFalse(s.PayLimitReached(c.Id, 0), "4 paid runs");
        }

        [Test]
        public void ZeroAndOneStarCompletionClearsButStaysAtTwentyFivePercentThenThreeStarsPaysRepeat()
        {
            foreach (int first in new[] { 0, 1 })
            {
                Ctx c = Make(1, 1, 0, -1);
                RewardResult a = c.Svc.ApplyRun(c.Id, Run(true, first, 0, 0));
                Assert.AreEqual(25, a.PayPercent);
                Assert.IsTrue(c.Svc.IsLevelCleared(c.Id, 0), "a completion is a clear");
                RewardResult b = c.Svc.ApplyRun(c.Id, Run(true, 3, 0, 0));
                Assert.AreEqual(50, b.PayPercent, "level was cleared, so no first-time 100 percent any more");
                Assert.AreEqual(230, b.TotalCoins);
            }
        }

        [Test]
        public void FailedWithOneStarNeverClearsSoACompletionAfterwardsIsFirstTime()
        {
            Ctx c = Make(1, 1, 0, -1);
            c.Svc.ApplyFailedRun(c.Id, Run(false, 1, 0, 0));
            c.Svc.ApplyFailedRun(c.Id, Run(false, 0, 0, 0, 30));
            Assert.IsFalse(c.Svc.IsLevelCleared(c.Id, 0));
            RewardResult w = c.Svc.ApplyRun(c.Id, Run(true, 3, 0, 0));
            Assert.AreEqual(100, w.PayPercent);
            Assert.AreEqual(450, w.TotalCoins);
        }

        [Test]
        public void GemLevelsPayFixedGemsOnceOnTheFirstClearOfAnyKindAndSettingForEveryRegion()
        {
            foreach (int region in new[] { 1, 2, 3, 4, 5 })
                foreach (int index in new[] { 5, 10, 15, 20, 25 })
                    foreach (int kind in new[] { 0, 1, 2 })   // 0 failed 2 stars, 1 failed 3 stars, 2 completed 0 stars
                    {
                        Ctx c = Make(region, index, 0, -1);
                        RunOutcome first = kind == 0 ? Run(false, 2, 0, 0) : (kind == 1 ? Run(false, 3, 0, 0) : Run(true, 0, 0, 0));
                        int gems = c.Svc.Data.Gems;
                        RewardResult r = Play(c.Svc, c.Id, first);
                        Assert.AreEqual(FixedGems[index / 5 - 1], r.RewardGems, "r" + region + " lvl" + index + " kind " + kind);
                        Assert.AreEqual(gems + FixedGems[index / 5 - 1], c.Svc.Data.Gems);
                        // a second clear (any kind) and another setting's first clear pay no gems again
                        Assert.AreEqual(0, c.Svc.ApplyRun(c.Id, Run(true, 3, 0, 0)).RewardGems, "repeat");
                        Assert.AreEqual(0, c.Svc.ApplyFailedRun(c.Id, Run(false, 3, 0, 0)).RewardGems, "repeat failed");
                    }
            // a failed 0 or 1 star run on a gem level pays no gems and does not clear
            foreach (int stars in new[] { 0, 1 })
            {
                Ctx c = Make(1, 5, 0, -1);
                RewardResult r = c.Svc.ApplyFailedRun(c.Id, Run(false, stars, 0, 0));
                Assert.AreEqual(0, r.TotalGems);
                Assert.IsFalse(c.Svc.IsLevelCleared(c.Id, 0));
            }
            // gems are once per LEVEL: a clear in another setting first, then this setting's first clear pays none
            Ctx d = Make(1, 5, 1, 0);
            Assert.AreEqual(0, d.Svc.ApplyFailedRun(d.Id, Run(false, 3, 0, 1)).RewardGems);
        }

        // ------------------------------------------------------------------ 5. the paid-run limit

        static readonly bool[] SeqCompleted = { true, false, false, true, false, true, false, true, false, true, false, true };
        static readonly int[] SeqStars = { 3, 2, 0, 1, 3, 2, 0, 0, 1, 3, 2, 3 };
        static readonly int[] SeqFloors = { 30, 30, 30, 30, 30, 30, 8, 30, 30, 30, 30, 30 };

        [TestCase(9)]
        [TestCase(10)]
        [TestCase(11)]
        [TestCase(12)]
        public void LimitBoundaryWithInterleavedRunKinds(int runs)
        {
            foreach (int region in new[] { 1, 4 })
                foreach (int mode in new[] { 0, 3 })
                {
                    Ctx c = Make(region, 1, mode, -1);
                    for (int i = 0; i < runs; i++)
                    {
                        bool cleared = c.Svc.IsLevelCleared(c.Id, mode);
                        RunOutcome run = Run(SeqCompleted[i], SeqStars[i], 2, mode, SeqFloors[i]);
                        int pct = Pct(SeqCompleted[i], SeqStars[i], cleared, SeqFloors[i]);
                        int expect = i < 10 ? Pay(FullPayout(region, SeqStars[i], 2, mode), pct) : 0;
                        RewardResult r = Play(c.Svc, c.Id, run);
                        Assert.AreEqual(expect, LevelCoins(r), "run " + (i + 1) + " r" + region + " mode" + mode);
                        Assert.AreEqual(i >= 10, r.DailyLimitReached, "limit flag on run " + (i + 1));
                    }
                    Assert.AreEqual(runs >= 10, c.Svc.PayLimitReached(c.Id, mode), "limit after " + runs + " runs");
                    // preview of the next failed run tells the limit
                    FailedRunPreview pv = c.Svc.PreviewFailedRun(c.Id, Run(false, 3, 0, mode));
                    Assert.AreEqual(runs >= 10, pv.DailyLimitReached);
                    if (runs >= 10) Assert.AreEqual(0, pv.Coins);
                }
        }

        [Test]
        public void EveryRunKindIsAPaidRunWhenItPaysSomething()
        {
            // each of the 8 kinds (failed/completed x 0..3 stars) is one paid run: 9 do not reach the limit, the 10th does
            for (int kind = 0; kind < 8; kind++)
            {
                Ctx c = Make(1, 1, 0, -1);
                bool completed = kind >= 4;
                int stars = kind % 4;
                for (int i = 0; i < 9; i++)
                {
                    Play(c.Svc, c.Id, Run(completed, stars, 0, 0, 30));
                    Assert.IsFalse(c.Svc.PayLimitReached(c.Id, 0), "kind " + kind + " after " + (i + 1));
                }
                Play(c.Svc, c.Id, Run(completed, stars, 0, 0, 30));
                Assert.IsTrue(c.Svc.PayLimitReached(c.Id, 0), "kind " + kind + " after 10");
            }
        }

        [Test]
        public void LimitIsPerLevelAndPerSettingNotShared()
        {
            Ctx c = Make(1, 3, 0, -1);
            ProgressService s = c.Svc;
            for (int i = 0; i < 10; i++) s.ApplyFailedRun(c.Id, Run(false, 2, 0, 0));
            Assert.IsTrue(s.PayLimitReached(c.Id, 0));
            Assert.AreEqual(0, LevelCoins(s.ApplyRun(c.Id, Run(true, 3, 0, 0))), "same level same setting, completed");
            Assert.AreEqual(0, LevelCoins(s.ApplyFailedRun(c.Id, Run(false, 3, 0, 0))), "same level same setting, failed");
            // another level, same setting: pays
            string other = c.Region.Levels[1];
            Assert.IsFalse(s.PayLimitReached(other, 0));
            Assert.Greater(LevelCoins(s.ApplyRun(other, Run(true, 3, 0, 0))), 0, "other level pays");
            Assert.Greater(LevelCoins(s.ApplyFailedRun(other, Run(false, 3, 0, 0))), 0, "other level pays (failed)");
            // same level, other setting: pays (open that setting's path first)
            for (int m = 1; m < 5; m++)
            {
                s.Data.Levels[c.Region.Levels[0]] = Combine(s.Data.Levels[c.Region.Levels[0]], m);
                s.Data.Levels[other] = Combine(s.Data.Levels[other], m);
                Assert.IsFalse(s.PayLimitReached(c.Id, m), "setting " + m);
                Assert.Greater(LevelCoins(s.ApplyFailedRun(c.Id, Run(false, 3, 0, m))), 0, "setting " + m + " failed pays");
                Assert.Greater(LevelCoins(s.ApplyRun(c.Id, Run(true, 3, 0, m))), 0, "setting " + m + " completed pays");
            }
            Assert.IsTrue(s.PayLimitReached(c.Id, 0), "setting 0 is still used up");
        }

        static LevelProgress Combine(LevelProgress p, int mode)
        {
            if (p == null) p = new LevelProgress();
            p.AddClear(mode, 1);
            return p;
        }

        [Test]
        public void LimitOfALevelInOneRegionDoesNotTouchTheSameIndexInAnotherRegion()
        {
            Ctx a = Make(1, 1, 0, -1);
            for (int i = 0; i < 10; i++) a.Svc.ApplyFailedRun(a.Id, Run(false, 3, 0, 0));
            Assert.IsTrue(a.Svc.PayLimitReached(a.Id, 0));
            string r2 = repo.GetRegionByIndex(2).Levels[0];
            a.Svc.Data.UnlockedRegions.Add(repo.GetRegionByIndex(2).Id);
            Assert.IsFalse(a.Svc.PayLimitReached(r2, 0));
            Assert.Greater(a.Svc.ApplyFailedRun(r2, Run(false, 3, 0, 0)).TotalCoins, 0);
        }

        [TestCase("2026-12-21T23:59:59.998", "2026-12-21T23:59:59.999", "2026-12-22T00:00:00")]
        [TestCase("2026-12-31T23:59:59.000", "2026-12-31T23:59:59.999", "2027-01-01T00:00:00")]
        [TestCase("2028-02-28T23:30:00.000", "2028-02-28T23:59:59.999", "2028-02-29T00:00:00")]
        [TestCase("2026-12-20T00:00:00.000", "2026-12-20T00:00:00.001", "2026-12-21T00:00:00")]
        public void LimitResetsExactlyAtLocalMidnight(string start, string sameDay, string nextDay)
        {
            foreach (bool useCompleted in new[] { false, true })
            {
                now = DateTime.Parse(start, System.Globalization.CultureInfo.InvariantCulture);
                Ctx c = Make(1, 1, 0, -1);
                for (int i = 0; i < 10; i++) Play(c.Svc, c.Id, Run(useCompleted, 3, 0, 0));
                Assert.IsTrue(c.Svc.PayLimitReached(c.Id, 0));
                now = DateTime.Parse(sameDay, System.Globalization.CultureInfo.InvariantCulture);
                Assert.IsTrue(c.Svc.PayLimitReached(c.Id, 0), "still the same day");
                Assert.AreEqual(0, LevelCoins(Play(c.Svc, c.Id, Run(useCompleted, 3, 0, 0))), "last millisecond: 0 coins");
                now = DateTime.Parse(nextDay, System.Globalization.CultureInfo.InvariantCulture);
                Assert.IsFalse(c.Svc.PayLimitReached(c.Id, 0), "new day");
                for (int i = 0; i < 10; i++) Assert.Greater(LevelCoins(Play(c.Svc, c.Id, Run(useCompleted, 3, 0, 0))), 0, "run " + (i + 1) + " of the new day pays");
                Assert.IsTrue(c.Svc.PayLimitReached(c.Id, 0), "10 on the new day");
                Assert.AreEqual(0, LevelCoins(Play(c.Svc, c.Id, Run(useCompleted, 3, 0, 0))), "11th of the new day");
            }
        }

        [Test]
        public void ARunBeforeMidnightDoesNotCountOnTheNextDay()
        {
            now = new DateTime(2026, 12, 21, 23, 59, 0);
            Ctx c = Make(1, 1, 0, -1);
            for (int i = 0; i < 9; i++) c.Svc.ApplyFailedRun(c.Id, Run(false, 3, 0, 0));
            now = new DateTime(2026, 12, 22, 0, 1, 0);
            for (int i = 0; i < 10; i++) Assert.Greater(c.Svc.ApplyFailedRun(c.Id, Run(false, 3, 0, 0)).TotalCoins, 0, "day 2 run " + (i + 1));
            Assert.IsTrue(c.Svc.PayLimitReached(c.Id, 0));
        }

        [Test]
        public void MovingTheClockBackwardsDoesNotGiveAFreshLimit()
        {
            Ctx c = Make(1, 1, 0, -1);
            for (int i = 0; i < 10; i++) c.Svc.ApplyFailedRun(c.Id, Run(false, 3, 0, 0));
            now = now.AddDays(-1);
            Assert.IsTrue(c.Svc.PayLimitReached(c.Id, 0), "the day key only moves forward");
            Assert.AreEqual(0, c.Svc.ApplyFailedRun(c.Id, Run(false, 3, 0, 0)).TotalCoins);
        }

        [Test]
        public void TooShortRunsDoNotCountTowardTheLimit()
        {
            Ctx c = Make(1, 1, 0, -1);
            ProgressService s = c.Svc;
            for (int i = 0; i < 40; i++) Assert.AreEqual(0, s.ApplyFailedRun(c.Id, Run(false, 0, 0, 0, i % 5)).TotalCoins, "short run " + i);
            Assert.IsFalse(s.PayLimitReached(c.Id, 0));
            for (int i = 0; i < 9; i++)
            {
                Assert.Greater(s.ApplyFailedRun(c.Id, Run(false, 1, 0, 0, 0)).TotalCoins, 0, "paid " + i);   // stars: floors are ignored
                Assert.AreEqual(0, s.ApplyFailedRun(c.Id, Run(false, 0, 0, 0, 2)).TotalCoins, "short between paid runs");
            }
            Assert.IsFalse(s.PayLimitReached(c.Id, 0), "9 paid + many short");
            Assert.Greater(s.ApplyFailedRun(c.Id, Run(false, 1, 0, 0)).TotalCoins, 0, "the 10th paid run pays");
            Assert.IsTrue(s.PayLimitReached(c.Id, 0));
            Assert.AreEqual(0, s.ApplyFailedRun(c.Id, Run(false, 1, 0, 0)).TotalCoins, "11th pays 0");
            // a short run at the limit is harmless
            RewardResult short1 = s.ApplyFailedRun(c.Id, Run(false, 0, 0, 0, 1));
            Assert.AreEqual(0, short1.TotalCoins);
            Assert.IsTrue(s.PreviewFailedRun(c.Id, Run(false, 0, 0, 0, 1)).TooShortForCoins);
        }

        [Test]
        public void FifteenPercentRunsAreStillPaidRuns()
        {
            Ctx c = Make(1, 1, 0, -1);
            for (int i = 0; i < 10; i++) Assert.AreEqual(20, c.Svc.ApplyFailedRun(c.Id, Run(false, 0, 0, 0, 5 + i % 6)).TotalCoins, "5..10 floors pay 15 percent of 130 -> 20");
            Assert.IsTrue(c.Svc.PayLimitReached(c.Id, 0));
        }

        [Test]
        public void LimitReachedRunStillSavesStarsCrownClearGemsAndUnlocks()
        {
            foreach (int region in new[] { 1, 2, 3, 4, 5 })
                foreach (bool completed in new[] { false, true })
                {
                    // gem level 5: exhaust the limit with 0-star failed runs (25 percent, paid), then the first clear
                    Ctx g = Make(region, 5, 0, -1);
                    for (int i = 0; i < 10; i++) g.Svc.ApplyFailedRun(g.Id, Run(false, 0, 0, 0, 30, 100));
                    Assert.IsTrue(g.Svc.PayLimitReached(g.Id, 0));
                    Assert.IsFalse(g.Svc.IsLevelCleared(g.Id, 0), "0 star failures never cleared it");
                    int gems = g.Svc.Data.Gems, coins = g.Svc.Data.Coins;
                    RunOutcome run = completed ? Run(true, 2, 5, 0, 30, 900) : Run(false, 2, 5, 0, 30, 900);
                    RewardResult r = Play(g.Svc, g.Id, run);
                    Assert.AreEqual(0, LevelCoins(r), "limit: no level coins, r" + region + (completed ? " completed" : " failed"));
                    Assert.IsTrue(r.DailyLimitReached);
                    Assert.AreEqual(r.HeroBonusCoins, r.TotalCoins, "only the fixed hero bonus can remain");
                    Assert.AreEqual(coins + r.TotalCoins, g.Svc.Data.Coins);
                    Assert.AreEqual(1, r.RewardGems, "fixed first-clear gems of level 5 still pay");
                    Assert.AreEqual(gems + r.TotalGems, g.Svc.Data.Gems);
                    Assert.IsTrue(g.Svc.IsLevelCleared(g.Id, 0), "clear still counts");
                    Assert.IsTrue(g.Svc.IsLevelUnlocked(repo.GetLevel(g.Region.Levels[5]), 0), "next level opens");
                    Assert.AreEqual(2, g.Svc.StarsOf(g.Id, 0), "stars still saved");
                    Assert.AreEqual(CrownScore.FromScore(900, 0), g.Svc.BestCrown(g.Id, 0), "crown still saved");

                    // level 25: the region opens at the limit too
                    Ctx l = Make(region, 25, 0, -1);
                    for (int i = 0; i < 10; i++) l.Svc.ApplyFailedRun(l.Id, Run(false, 0, 0, 0, 30));
                    RewardResult r25 = Play(l.Svc, l.Id, completed ? Run(true, 0, 0, 0) : Run(false, 3, 0, 0));
                    Assert.AreEqual(0, LevelCoins(r25));
                    Assert.AreEqual(4, r25.RewardGems);
                    if (region < 5)
                    {
                        Assert.AreEqual(repo.GetRegionByIndex(region + 1).Id, r25.UnlockedRegionId, "region opens at the limit");
                        Assert.IsTrue(l.Svc.IsRegionUnlocked(repo.GetRegionByIndex(region + 1)));
                    }
                    else Assert.IsNull(r25.UnlockedRegionId, "region 6 is not playable");
                }
        }

        [Test]
        public void ModeOutOfRangeIsClampedForPayAndForTheLimit()
        {
            int[] bad = { -1, int.MinValue, 5, 99, int.MaxValue };
            int[] clamped = { 0, 0, 4, 4, 4 };
            for (int i = 0; i < bad.Length; i++)
                foreach (bool completed in new[] { false, true })
                {
                    int m = clamped[i];
                    Ctx c = Make(1, 1, m, -1);
                    RewardResult r = Play(c.Svc, c.Id, Run(completed, 3, 4, bad[i]));
                    Assert.AreEqual(m, r.Mode, "mode " + bad[i]);
                    Assert.AreEqual(Pay(FullPayout(1, 3, 4, m), completed ? 100 : 75), LevelCoins(r), "mode " + bad[i]);
                    Assert.AreEqual(3, c.Svc.StarsOf(c.Id, m), "stars land in setting " + m);
                    for (int k = 1; k < 10; k++) Play(c.Svc, c.Id, Run(completed, 3, 0, bad[i]));
                    Assert.IsTrue(c.Svc.PayLimitReached(c.Id, m), "limit lands on setting " + m);
                    Assert.IsTrue(c.Svc.PayLimitReached(c.Id, bad[i]), "PayLimitReached clamps too");
                    Assert.IsFalse(c.Svc.PayLimitReached(c.Id, 4 - m), "the other end is untouched");
                }
        }

        // ------------------------------------------------------------------ 6. absurd inputs

        [Test]
        public void StarMaskBeyondThreeBitsIsMaskedLikeTheLowThreeBits()
        {
            int[] masks = { 0, 8, 16, 0xF8, 9, 15, 255, -1, 5, 6, 2, 4, int.MinValue, int.MaxValue, 0x7FFFFFF8 };
            foreach (int mask in masks)
                foreach (bool completed in new[] { false, true })
                {
                    Ctx c = Make(2, 1, 1, -1);
                    var run = new RunOutcome { Completed = completed, StarMask = mask, CoinsCollected = 10, Mode = 1, Floors = 30, Score = 100 };
                    int stars = PopCount3(mask);
                    RewardResult r = Play(c.Svc, c.Id, run);
                    Assert.AreEqual(Pay(FullPayout(2, stars, 2, 1), Pct(completed, stars, false, 30)), LevelCoins(r), "mask " + mask + (completed ? " completed" : " failed"));
                    Assert.AreEqual(mask & 7, c.Svc.StarMaskOf(c.Id, 1) & 7, "stored mask " + mask);
                    Assert.LessOrEqual(c.Svc.StarMaskOf(c.Id, 1), 7, "never stores bits above 3 stars");
                    Assert.AreEqual(stars, c.Svc.StarsOf(c.Id, 1));
                    Assert.AreEqual(completed || stars >= 2, c.Svc.IsLevelCleared(c.Id, 1));
                }
        }

        [Test]
        public void NegativeFloorsCoinsAndScoreAreHarmless()
        {
            foreach (bool completed in new[] { false, true })
            {
                Ctx a = Make(1, 1, 0, -1);
                Ctx b = Make(1, 1, 0, -1);
                var neg = new RunOutcome { Completed = completed, StarMask = 7, CoinsCollected = -500, Mode = 0, Floors = -9, Score = -100 };
                var zero = new RunOutcome { Completed = completed, StarMask = 7, CoinsCollected = 0, Mode = 0, Floors = 30, Score = 0 };
                RewardResult rn = Play(a.Svc, a.Id, neg), rz = Play(b.Svc, b.Id, zero);
                Assert.AreEqual(rz.TotalCoins, rn.TotalCoins, "negative combo coins count as 0 (completed " + completed + ")");
                Assert.AreEqual(0, a.Svc.BestCrown(a.Id, 0), "no crown for a negative score");
                Assert.GreaterOrEqual(rn.TotalCoins, 0);
            }
            // negative floors with 0 stars = too short; with stars they are ignored
            Ctx z = Make(1, 1, 0, -1);
            Assert.AreEqual(0, z.Svc.ApplyFailedRun(z.Id, Run(false, 0, 0, 0, -5)).TotalCoins);
            Assert.IsTrue(z.Svc.PreviewFailedRun(z.Id, Run(false, 0, 0, 0, -5)).TooShortForCoins);
            Assert.AreEqual(170, z.Svc.ApplyFailedRun(z.Id, Run(false, 2, 0, 0, -5)).TotalCoins);
        }

        [Test]
        public void WalletSaturatesAtInt32OnEveryPayingPath()
        {
            foreach (bool completed in new[] { false, true })
            {
                Ctx c = Make(1, 1, 0, -1);
                c.Svc.Data.Coins = int.MaxValue - 5;
                Play(c.Svc, c.Id, Run(completed, 3, 0, 0));
                Assert.AreEqual(int.MaxValue, c.Svc.Data.Coins, "saturates (completed " + completed + ")");
                Play(c.Svc, c.Id, Run(completed, 3, 0, 0));
                Assert.AreEqual(int.MaxValue, c.Svc.Data.Coins, "stays at the ceiling");
            }
        }

        [Test]
        public void HugeComboAndFloorsAndScoreNeverGoNegativeOrThrow()
        {
            foreach (bool completed in new[] { false, true })
                foreach (int mode in new[] { 0, 4 })
                {
                    Ctx c = Make(5, 1, mode, -1);
                    int before = c.Svc.Data.Coins;
                    var run = new RunOutcome { Completed = completed, StarMask = 7, CoinsCollected = int.MaxValue, Mode = mode, Floors = int.MaxValue, Score = int.MaxValue };
                    RewardResult r = Play(c.Svc, c.Id, run);
                    Assert.GreaterOrEqual(r.TotalCoins, 0, "total (completed " + completed + ", mode " + mode + ")");
                    Assert.GreaterOrEqual(c.Svc.Data.Coins, before, "wallet never shrinks");
                    Assert.Greater(r.TotalCoins, Pay(FullPayout(5, 3, 1000, mode), completed ? 100 : 75) - 1, "pays at least a normal big combo");
                    Assert.AreEqual(int.MaxValue, c.Svc.BestCrown(c.Id, mode), "crown saturates");
                }
        }

        /// <summary>
        /// SUSPECTED PRODUCTION BUG (absurd input only): on a milestone level (5/10/15/20/25) the fixed hero bonus coins are added to a payout that is already saturated at
        /// int.MaxValue, so <c>RewardResult.TotalCoins</c> wraps negative and the wallet would shrink. Unreachable with real combo counts; expresses "never negative".
        /// </summary>
        [Test]
        public void HugeComboOnAMilestoneLevelFirstClearKeepsTotalCoinsNonNegative()
        {
            Ctx c = Make(1, 5, 4, -1);
            var run = new RunOutcome { Completed = true, StarMask = 7, CoinsCollected = int.MaxValue, Mode = 4, Floors = 30, Score = 100 };
            int before = c.Svc.Data.Coins;
            RewardResult r = c.Svc.ApplyRun(c.Id, run);
            Assert.GreaterOrEqual(r.TotalCoins, 0, "TotalCoins wrapped negative (payout + hero bonus overflow)");
            Assert.GreaterOrEqual(c.Svc.Data.Coins, before);
        }

        // ------------------------------------------------------------------ 7. locked, unknown, misuse

        [Test]
        public void LockedLevels_ApplyRunThrows_FailedApplyReturnsEmptyAndChangesNothing()
        {
            var cases = new List<KeyValuePair<string, int>>();
            RegionDef r1 = repo.GetRegionByIndex(1), r2 = repo.GetRegionByIndex(2), r5 = repo.GetRegionByIndex(5);
            cases.Add(new KeyValuePair<string, int>(r1.Levels[1], 0));    // level 2, previous not cleared
            cases.Add(new KeyValuePair<string, int>(r1.Levels[24], 0));   // level 25
            cases.Add(new KeyValuePair<string, int>(r2.Levels[0], 0));    // region 2 still locked
            cases.Add(new KeyValuePair<string, int>(r5.Levels[0], 4));
            foreach (var kv in cases)
            {
                ProgressService s = TestSave.Service(repo, clock: () => now, weekClock: () => now);
                int coins = s.Data.Coins, gems = s.Data.Gems;
                foreach (bool useStars in new[] { false, true })
                {
                    RunOutcome ok = Run(true, 3, 1, kv.Value);
                    RunOutcome bad = Run(false, useStars ? 3 : 0, 1, kv.Value, 30);
                    Assert.Throws<InvalidOperationException>(() => s.ApplyRun(kv.Key, ok), "locked " + kv.Key);
                    FailedRunPreview pv = s.PreviewFailedRun(kv.Key, bad);
                    Assert.IsFalse(pv.Valid, "preview invalid " + kv.Key);
                    RewardResult r = s.ApplyFailedRun(kv.Key, bad);
                    Assert.AreEqual(0, r.TotalCoins); Assert.AreEqual(0, r.TotalGems); Assert.AreEqual(0, r.PayPercent);
                    Assert.IsNull(r.UnlockedRegionId);
                }
                Assert.AreEqual(coins, s.Data.Coins); Assert.AreEqual(gems, s.Data.Gems);
                Assert.IsNull(s.GetProgress(kv.Key), "no progress written");
                Assert.IsFalse(s.PayLimitReached(kv.Key, kv.Value));
            }
        }

        [Test]
        public void LevelOpenInOneSettingIsLockedInAnother()
        {
            Ctx c = Make(1, 2, 0, -1);   // level 1 cleared in Relaxed only
            Assert.Greater(c.Svc.ApplyFailedRun(c.Id, Run(false, 2, 0, 0)).TotalCoins, 0);
            Ctx d = Make(1, 2, 0, -1);
            Assert.Throws<InvalidOperationException>(() => d.Svc.ApplyRun(d.Id, Run(true, 3, 0, 1)), "Easy path is separate");
            Assert.IsFalse(d.Svc.PreviewFailedRun(d.Id, Run(false, 3, 0, 1)).Valid);
            Assert.AreEqual(0, d.Svc.ApplyFailedRun(d.Id, Run(false, 3, 0, 1)).TotalCoins);
        }

        [Test]
        public void UnknownOrEmptyLevelIds()
        {
            ProgressService s = TestSave.Service(repo, clock: () => now, weekClock: () => now);
            int coins = s.Data.Coins;
            foreach (string id in new string[] { "lvl_999_99", "", null, "region_001" })
            {
                Assert.Catch<Exception>(() => s.ApplyRun(id, Run(true, 3, 0, 0)), "ApplyRun " + (id ?? "null"));
                Assert.IsFalse(s.PreviewFailedRun(id, Run(false, 3, 0, 0)).Valid, "preview " + (id ?? "null"));
                Assert.AreEqual(0, s.ApplyFailedRun(id, Run(false, 3, 0, 0)).TotalCoins, "failed " + (id ?? "null"));
            }
            Assert.AreEqual(coins, s.Data.Coins);
        }

        [Test]
        public void CompletedFlagAndTheFailedApiMismatchChangeNothing()
        {
            Ctx c = Make(1, 1, 0, -1);
            ProgressService s = c.Svc;
            int coins = s.Data.Coins;
            // completed run into ApplyFailedRun
            Assert.IsFalse(s.PreviewFailedRun(c.Id, Run(true, 3, 0, 0)).Valid);
            RewardResult a = s.ApplyFailedRun(c.Id, Run(true, 3, 0, 0));
            Assert.AreEqual(0, a.TotalCoins);
            Assert.IsNull(s.GetProgress(c.Id));
            Assert.IsFalse(s.PayLimitReached(c.Id, 0));
            // failed run into ApplyRun
            RewardResult b = s.ApplyRun(c.Id, Run(false, 3, 0, 0));
            Assert.AreEqual(0, b.TotalCoins); Assert.AreEqual(0, b.PayPercent);
            Assert.IsNull(s.GetProgress(c.Id));
            Assert.AreEqual(coins, s.Data.Coins);
            for (int i = 0; i < 12; i++) { s.ApplyFailedRun(c.Id, Run(true, 3, 0, 0)); s.ApplyRun(c.Id, Run(false, 3, 0, 0)); }
            Assert.IsFalse(s.PayLimitReached(c.Id, 0), "misuse is never a paid run");
            Assert.AreEqual(170, s.ApplyFailedRun(c.Id, Run(false, 2, 0, 0)).TotalCoins, "still a first-time run afterwards");
        }

        [Test]
        public void PreviewHasNoSideEffects()
        {
            foreach (int stars in new[] { 0, 1, 2, 3 })
            {
                Ctx c = Make(3, 5, 2, -1);
                ProgressService s = c.Svc;
                int coins = s.Data.Coins, gems = s.Data.Gems;
                FailedRunPreview first = s.PreviewFailedRun(c.Id, Run(false, stars, 3, 2));
                for (int i = 0; i < 25; i++)
                {
                    FailedRunPreview again = s.PreviewFailedRun(c.Id, Run(false, stars, 3, 2));
                    Assert.AreEqual(first.Coins, again.Coins); Assert.AreEqual(first.Percent, again.Percent); Assert.AreEqual(first.Gems, again.Gems);
                }
                Assert.AreEqual(coins, s.Data.Coins); Assert.AreEqual(gems, s.Data.Gems);
                Assert.IsNull(s.GetProgress(c.Id)); Assert.IsFalse(s.PayLimitReached(c.Id, 2));
                Assert.IsFalse(s.IsLevelCleared(c.Id, 2));
                Assert.AreEqual(first.Coins, s.ApplyFailedRun(c.Id, Run(false, stars, 3, 2)).TotalCoins, "apply pays what the preview showed");
            }
        }

        // ------------------------------------------------------------------ 8. invariants: no reason to die on purpose

        [Test]
        public void FailingNeverPaysMoreThanCompletingTheSameStars_AndMoreStarsNeverPayLess()
        {
            foreach (int region in new[] { 1, 2, 3, 4, 5 })
                foreach (int mode in new[] { 0, 1, 2, 3, 4 })
                    foreach (int steps in new[] { 0, 4 })
                    {
                        int prevFailedFirst = -1, prevCompletedFirst = -1, prevCompletedRepeat = -1;
                        for (int stars = 0; stars <= 3; stars++)
                        {
                            int failedFirst = LevelCoins(Make(region, 1, mode, -1).Svc.ApplyFailedRun(repo.GetRegionByIndex(region).Levels[0], Run(false, stars, steps, mode, 30)));
                            int completedFirst = LevelCoins(Make(region, 1, mode, -1).Svc.ApplyRun(repo.GetRegionByIndex(region).Levels[0], Run(true, stars, steps, mode)));
                            int failedRepeat = LevelCoins(Make(region, 1, mode, mode).Svc.ApplyFailedRun(repo.GetRegionByIndex(region).Levels[0], Run(false, stars, steps, mode, 30)));
                            int completedRepeat = LevelCoins(Make(region, 1, mode, mode).Svc.ApplyRun(repo.GetRegionByIndex(region).Levels[0], Run(true, stars, steps, mode)));
                            string t = "r" + region + " mode" + mode + " steps" + steps + " stars" + stars;
                            Assert.LessOrEqual(failedFirst, completedFirst, "failed first <= completed first, " + t);
                            Assert.LessOrEqual(failedRepeat, completedRepeat, "failed repeat <= completed repeat, " + t);
                            Assert.LessOrEqual(failedRepeat, failedFirst, "failed repeat <= failed first, " + t);
                            Assert.LessOrEqual(completedRepeat, completedFirst, "completed repeat <= completed first, " + t);
                            Assert.GreaterOrEqual(failedFirst, prevFailedFirst, "monotone in stars (failed first), " + t);
                            Assert.GreaterOrEqual(completedFirst, prevCompletedFirst, "monotone in stars (completed first), " + t);
                            Assert.GreaterOrEqual(completedRepeat, prevCompletedRepeat, "monotone in stars (completed repeat), " + t);
                            prevFailedFirst = failedFirst; prevCompletedFirst = completedFirst; prevCompletedRepeat = completedRepeat;
                        }
                    }
        }

        [Test]
        public void ARunNeverPaysMoreThanTheFullFormulaAndSettingsNeverPayLess()
        {
            foreach (int region in new[] { 1, 2, 5 })
                foreach (bool completed in new[] { false, true })
                    foreach (bool cleared in new[] { false, true })
                        foreach (int stars in new[] { 0, 1, 2, 3 })
                        {
                            int prev = -1;
                            for (int mode = 0; mode < 5; mode++)
                            {
                                Ctx c = Make(region, 1, mode, cleared ? mode : -1);
                                int coins = LevelCoins(Play(c.Svc, c.Id, Run(completed, stars, 3, mode, 30)));
                                Assert.LessOrEqual(coins, FullPayout(region, stars, 3, mode), "never above the full formula");
                                Assert.GreaterOrEqual(coins, prev, "a harder setting never pays less");
                                prev = coins;
                            }
                        }
        }
    }
}
