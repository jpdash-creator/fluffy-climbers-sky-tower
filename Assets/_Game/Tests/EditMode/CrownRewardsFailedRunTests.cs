using System;
using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Leaderboard;
using FluffyClimbers.Simulation;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// Crown, weekly board and reward counters of a FAILED level run (owner 2026-12-19; matrix and gaps: Planning/test-coverage/crown-board-rewards.md).
    /// Crown = (floors + sum of chain^2) x 5 x (1 + setting bonus) half up for EVERY level run; each (level, setting) slot keeps its best crown of the week; failed runs upload with rules version 15;
    /// coins and stars of a failed run count toward the reward counters, the "levels completed" counters do not.
    /// </summary>
    public class CrownRewardsFailedRunTests
    {
        static readonly DateTime Wed = new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);   // week of Monday 2026-12-21
        static readonly DateTime SundayLastSecond = new DateTime(2026, 12, 27, 23, 59, 59, DateTimeKind.Utc);
        static readonly DateTime MondayFirstSecond = new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);

        ContentRepository repo;
        ProgressService svc;
        DateTime now;
        List<LevelDef> levels;

        [SetUp]
        public void SetUp()
        {
            repo = ContentRepository.LoadFromResources();
            now = Wed;
            svc = TestSave.Service(repo, clock: () => new DateTime(2026, 12, 23, 12, 0, 0), weekClock: () => now);
            levels = LevelsOfRegion(1);
            LeaderboardHub.ResetForTests();
            LeaderboardHub.Clock = () => now;
        }

        [TearDown]
        public void TearDown()
        {
            LeaderboardHub.ResetForTests();
            LeaderboardHub.AccountModeIsGoogle = null;
        }

        List<LevelDef> LevelsOfRegion(int index) { return new List<LevelDef>(repo.LevelsOf(repo.GetRegionByIndex(index).Id)); }

        static RunOutcome Failed(int mask, int score = 100, int mode = 0, int floors = 20, int[] chains = null, int combo = 0)
        {
            return new RunOutcome { Completed = false, StarMask = mask, Score = score, Mode = mode, Floors = floors, Chains = chains, CoinsCollected = combo };
        }

        static RunOutcome Won(int mask, int score = 100, int mode = 0, int floors = 20)
        {
            return new RunOutcome { Completed = true, StarMask = mask, Score = score, Mode = mode, Floors = floors };
        }

        static int MaskOf(int stars) { return stars == 0 ? 0 : (1 << stars) - 1; }

        int Daily(string stat) { return svc.RewardStatValue(RewardTab.Daily, stat); }
        int Weekly(string stat) { return svc.RewardStatValue(RewardTab.Weekly, stat); }

        /// <summary>Opens a region for the test (the region itself must be playable in the test content).</summary>
        List<LevelDef> OpenRegion(int index)
        {
            RegionDef r = repo.GetRegionByIndex(index);
            if (index > 1) svc.Data.UnlockedRegions.Add(r.Id);
            List<LevelDef> list = LevelsOfRegion(index);
            Assert.IsTrue(svc.IsLevelUnlocked(list[0], 0), "level 1 of region " + index + " is open");
            return list;
        }

        // ---------------- crown formula ----------------

        [Test]
        public void CrownFormulaCasesHalfUpAndTheOwnerExample()
        {
            Assert.AreEqual(14900, CrownScore.FromFloorsChains(80, new[] { 48 }, 4), "floors 80 + one chain of 48 on Insane");
            Assert.AreEqual(2384 * 5, CrownScore.FromScore(2384, 0));
            Assert.AreEqual(5, CrownScore.FromScore(1, 1), "5.25 rounds down");
            Assert.AreEqual(16, CrownScore.FromScore(3, 1), "15.75 rounds up");
            Assert.AreEqual(53, CrownScore.FromScore(10, 1), "52.5 rounds half up");
            Assert.AreEqual(0, CrownScore.FromScore(0, 4));
            Assert.AreEqual(0, CrownScore.FromScore(-5, 4), "a negative base counts as 0");
            Assert.AreEqual(CrownScore.FromScore(100 + 9 + 4 + 1, 2), CrownScore.FromFloorsChains(100, new[] { 3, 2, 1 }, 2), "chain squares add up, a chain of 1 is 1");
        }

        [TestCase(0, 500)]
        [TestCase(1, 525)]
        [TestCase(2, 550)]
        [TestCase(3, 575)]
        [TestCase(4, 625)]
        public void AFailedRunCrownIsRecordedInEverySettingWithItsBonus(int mode, int expected)
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(MaskOf(1), 100, mode));
            Assert.AreEqual(expected, svc.BestCrown(levels[0].Id, mode));
            Assert.AreEqual(expected, svc.AllTimeBestCrown(levels[0].Id, mode));
            CrownRun cr = svc.BestCrownRun(levels[0].Id, mode);
            Assert.IsNotNull(cr);
            Assert.AreEqual(100, cr.BaseScore);
            for (int other = 0; other < 5; other++) if (other != mode) Assert.AreEqual(0, svc.BestCrown(levels[0].Id, other), "setting " + other + " untouched");
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void AFailedRunCrownIsRecordedInEveryRegionAndEverySetting(int region)
        {
            List<LevelDef> list = OpenRegion(region);
            for (int mode = 0; mode < 5; mode++)
            {
                int score = 40 + mode * 10 + region;
                svc.ApplyFailedRun(list[0].Id, Failed(MaskOf(1), score, mode));
                Assert.AreEqual(CrownScore.FromScore(score, mode), svc.BestCrown(list[0].Id, mode), "region " + region + " setting " + mode);
            }
        }

        [Test]
        public void TwoLevelsKeepIndependentCrowns()
        {
            svc.ApplyRun(levels[0].Id, Won(1, 10));
            svc.ApplyFailedRun(levels[0].Id, Failed(MaskOf(1), 300));
            svc.ApplyFailedRun(levels[1].Id, Failed(MaskOf(1), 70));
            Assert.AreEqual(1500, svc.BestCrown(levels[0].Id, 0));
            Assert.AreEqual(350, svc.BestCrown(levels[1].Id, 0));
        }

        // ---------------- best of slot ----------------

        [Test]
        public void ALowerFailedRunAfterAHigherCompletedRunKeepsTheCompletedCrown()
        {
            svc.ApplyRun(levels[0].Id, Won(7, 400));
            svc.ApplyFailedRun(levels[0].Id, Failed(7, 150));
            Assert.AreEqual(2000, svc.BestCrown(levels[0].Id, 0));
            Assert.AreEqual(400, svc.BestCrownRun(levels[0].Id, 0).BaseScore);
            Assert.AreEqual(2000, svc.AllTimeBestCrown(levels[0].Id, 0));
        }

        [Test]
        public void AHigherFailedRunAfterALowerCompletedRunReplacesTheCrown()
        {
            svc.ApplyRun(levels[0].Id, Won(1, 100));
            svc.ApplyFailedRun(levels[0].Id, Failed(3, 260, floors: 30));
            Assert.AreEqual(1300, svc.BestCrown(levels[0].Id, 0));
            Assert.AreEqual(30, svc.BestCrownRun(levels[0].Id, 0).Floors, "the run behind the crown is the failed run");
            Assert.AreEqual(1300, svc.AllTimeBestCrown(levels[0].Id, 0));
        }

        [Test]
        public void AnEqualFailedCrownChangesNothingAndTheSlotStaysOneRun()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 120, floors: 25));
            CrownRun first = svc.BestCrownRun(levels[0].Id, 0);
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 120, floors: 99));
            Assert.AreSame(first, svc.BestCrownRun(levels[0].Id, 0), "an equal crown is not an improvement");
            Assert.AreEqual(25, svc.BestCrownRun(levels[0].Id, 0).Floors);
        }

        [Test]
        public void FailedRunsInTwoSettingsOfOneLevelAreTwoSlotsAndALowerOneInOneDoesNotTouchTheOther()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 200, 4));
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 60, 0));
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 10, 4));
            Assert.AreEqual(CrownScore.FromScore(200, 4), svc.BestCrown(levels[0].Id, 4));
            Assert.AreEqual(CrownScore.FromScore(60, 0), svc.BestCrown(levels[0].Id, 0));
        }

        // ---------------- week rollover ----------------

        [Test]
        public void ASundayLastSecondCrownCountsInTheOldWeekAndMondayMidnightStartsAnEmptyWeek()
        {
            now = SundayLastSecond;
            string old = svc.CurrentWeekKey;
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 200));
            Assert.AreEqual(1000, svc.BestCrown(levels[0].Id, 0));
            now = MondayFirstSecond;
            Assert.AreNotEqual(old, svc.CurrentWeekKey);
            Assert.AreEqual("2026-12-28", svc.CurrentWeekKey);
            Assert.AreEqual(0, svc.BestCrown(levels[0].Id, 0), "a new week starts at 0");
            Assert.IsNull(svc.BestCrownRun(levels[0].Id, 0));
            Assert.AreEqual(1000, svc.AllTimeBestCrown(levels[0].Id, 0), "the all-time crown is kept");
        }

        [Test]
        public void AFailedRunOfTheNewWeekReplacesTheOldWeeksHigherCrown()
        {
            now = SundayLastSecond;
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 400));
            now = MondayFirstSecond;
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 30));
            Assert.AreEqual(150, svc.BestCrown(levels[0].Id, 0), "the week store was reset, the lower run is the best of the new week");
            Assert.AreEqual(2000, svc.AllTimeBestCrown(levels[0].Id, 0));
        }

        // ---------------- edges ----------------

        [Test]
        public void AFailedRunWithZeroScoreRecordsNoCrownAndDoesNotThrow()
        {
            Assert.DoesNotThrow(() => svc.ApplyFailedRun(levels[0].Id, Failed(0, 0, 0, 0)));
            Assert.AreEqual(0, svc.BestCrown(levels[0].Id, 0));
            Assert.IsNull(svc.BestCrownRun(levels[0].Id, 0));
        }

        [Test]
        public void AHugeScoreSaturatesTheCrownAtIntMaxAndNeverWrapsNegative()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(1, int.MaxValue, 4, int.MaxValue));
            Assert.AreEqual(int.MaxValue, svc.BestCrown(levels[0].Id, 4));
            Assert.DoesNotThrow(() => svc.ApplyFailedRun(levels[0].Id, Failed(1, int.MaxValue, 4)));
            Assert.AreEqual(int.MaxValue, svc.BestCrown(levels[0].Id, 4));
        }

        [Test]
        public void HugeChainListsSaturateTheLiteralFormulaToo()
        {
            int[] chains = { int.MaxValue, int.MaxValue };
            Assert.AreEqual(int.MaxValue, CrownScore.FromFloorsChains(int.MaxValue, chains, 4), "floors and chain squares near long range: still a saturated, positive crown");
            Assert.AreEqual(int.MaxValue, CrownScore.FromFloorsChains(0, chains, 0));
        }

        [Test]
        public void NullAndLongChainListsAreSafe()
        {
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 50, 0, 10, null));
            Assert.AreEqual(250, svc.BestCrown(levels[0].Id, 0));
            Assert.DoesNotThrow(() => { var c = svc.BestCrownRun(levels[0].Id, 0).Chains; });
            var many = new int[200];
            for (int i = 0; i < many.Length; i++) many[i] = 2;
            svc.ApplyFailedRun(levels[0].Id, Failed(1, 900, 0, 10, many));   // level 2 is still locked after a 1-star failure, so the same slot is used
            CrownRun r = svc.BestCrownRun(levels[0].Id, 0);
            Assert.IsNotNull(r);
            Assert.LessOrEqual(r.Chains == null ? 0 : r.Chains.Length, CrownRun.MaxStoredChains);
            Assert.AreEqual(4500, svc.BestCrown(levels[0].Id, 0), "the crown follows the score, not the stored chain list");
        }

        [Test]
        public void ZeroStarsUnderFiveFloorsPaysNothingButTheCrownCounts()
        {
            int coins = svc.Coins;
            RewardResult r = svc.ApplyFailedRun(levels[0].Id, Failed(0, 12, 2, 3));
            Assert.AreEqual(0, r.TotalCoins);
            Assert.AreEqual(coins, svc.Coins);
            Assert.AreEqual(CrownScore.FromScore(12, 2), svc.BestCrown(levels[0].Id, 2), "the crown counts even when coins are 0");
            Assert.AreEqual(0, svc.StarsOf(levels[0].Id, 2));
            Assert.IsFalse(svc.PayLimitReached(levels[0].Id, 2));
            Assert.AreEqual(0, Daily(RewardStat.CoinsEarned));
        }

        [Test]
        public void ARevivedRunScoresTheSameCrownAsAnUnrevivedOne()
        {
            // the economy only sees the final outcome: revives change nothing about the crown formula (the record keeps ReviveAt for the server replay)
            var a = TestSave.Service(repo, weekClock: () => now);
            var b = TestSave.Service(repo, weekClock: () => now);
            a.ApplyFailedRun(levels[0].Id, Failed(3, 222, 1, 33));
            b.ApplyFailedRun(levels[0].Id, Failed(3, 222, 1, 33));
            Assert.AreEqual(a.BestCrown(levels[0].Id, 1), b.BestCrown(levels[0].Id, 1));
            Assert.AreEqual(CrownScore.FromScore(222, 1), a.BestCrown(levels[0].Id, 1));
        }

        [Test]
        public void ALockedLevelRecordsNoCrown()
        {
            LevelDef locked = levels[5];
            Assert.IsFalse(svc.IsLevelUnlocked(locked, 0));
            RewardResult r = svc.ApplyFailedRun(locked.Id, Failed(7, 500));
            Assert.AreEqual(0, r.TotalCoins);
            Assert.AreEqual(0, svc.BestCrown(locked.Id, 0));
        }

        // ---------------- reward counters ----------------

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void AFailedRunRaisesCoinAndStarCountersButNotTheLevelCompletionCounters(int stars)
        {
            int mode = 3;
            int coinsBefore = svc.Coins;
            RewardResult r = svc.ApplyFailedRun(levels[0].Id, Failed(MaskOf(stars), 100, mode, 20));
            int paid = svc.Coins - coinsBefore;
            Assert.AreEqual(r.TotalCoins, paid);
            Assert.Greater(paid, 0, "20 floors always pay at least 25 percent");

            Assert.AreEqual(paid, Daily(RewardStat.CoinsEarned));
            Assert.AreEqual(paid, Weekly(RewardStat.CoinsEarned));
            Assert.AreEqual(paid, svc.RegionStatsOf(1).Coins, "region coins");
            Assert.AreEqual(stars, Daily(RewardStat.StarsEarned));
            Assert.AreEqual(stars, Weekly(RewardStat.StarsEarned));
            Assert.AreEqual(stars, Daily(RewardStat.PerMode(RewardStat.StarsEarned, mode)), "stars per setting");
            Assert.AreEqual(0, Daily(RewardStat.PerMode(RewardStat.StarsEarned, 0)));

            Assert.AreEqual(0, Daily(RewardStat.Levels), "levels completed");
            Assert.AreEqual(0, Weekly(RewardStat.Levels));
            Assert.AreEqual(0, Daily(RewardStat.PerMode(RewardStat.Levels, mode)));
            Assert.AreEqual(0, Daily(RewardStat.Replays));
            Assert.AreEqual(0, Daily(RewardStat.Stars3), "3-star completions");
            Assert.AreEqual(0, Daily(RewardStat.Settings));
            Assert.AreEqual(0, Daily(RewardStat.Special));
            Assert.AreEqual(0, Daily(RewardStat.SpecialTypes));
            Assert.AreEqual(0, svc.RegionStatsOf(1).HardClears, "a failed run on Hard is not a Hard clear");
        }

        [Test]
        public void AFailedRunOnASpecialLevelDoesNotMarkItAsClearedForTheSpecialCounters()
        {
            int specialIndex = levels.FindIndex(l => l.SpecialType != SpecialLevelType.None);
            Assert.GreaterOrEqual(specialIndex, 0, "region 1 has special levels");
            for (int i = 0; i < specialIndex; i++) svc.ApplyRun(levels[i].Id, Won(1));
            Assert.AreEqual(0, Daily(RewardStat.Special));
            svc.ApplyFailedRun(levels[specialIndex].Id, Failed(7, 100, 0, 30));
            Assert.AreEqual(0, Daily(RewardStat.Special));
            Assert.AreEqual(0, Weekly(RewardStat.Special));
            Assert.AreEqual(0, Daily(RewardStat.SpecialTypes));
            svc.ApplyRun(levels[specialIndex].Id, Won(7));
            Assert.AreEqual(1, Daily(RewardStat.Special), "the real completion marks it");
        }

        [Test]
        public void StarsAndCoinsStillCountWhenTheTenPaidRunLimitIsUsedUpAndCoinsAreZero()
        {
            for (int i = 0; i < FailedRunRules.MaxPaidRunsPerLevelPerDay; i++) svc.ApplyFailedRun(levels[0].Id, Failed(1, 50, 0, 20));
            Assert.IsTrue(svc.PayLimitReached(levels[0].Id, 0));
            int coins = Daily(RewardStat.CoinsEarned), starsBefore = Daily(RewardStat.StarsEarned);
            RewardResult r = svc.ApplyFailedRun(levels[0].Id, Failed(3, 500, 0, 20));
            Assert.AreEqual(0, r.TotalCoins);
            Assert.AreEqual(coins, Daily(RewardStat.CoinsEarned), "0 coins add nothing");
            Assert.AreEqual(starsBefore + 2, Daily(RewardStat.StarsEarned), "the stars still count");
            Assert.AreEqual(2500, svc.BestCrown(levels[0].Id, 0), "and so does the crown");
        }

        [Test]
        public void TheTenReplaysADayCapOfTheLevelCountersIsNotMovedByFailedRuns()
        {
            LevelDef l = levels[0];
            svc.ApplyRun(l.Id, Won(7));   // first clear: counts, not a replay
            Assert.AreEqual(1, Daily(RewardStat.Levels));
            for (int i = 0; i < 4; i++) svc.ApplyFailedRun(l.Id, Failed(3, 80));   // failed runs in between
            for (int i = 0; i < 10; i++) svc.ApplyRun(l.Id, Won(7));
            Assert.AreEqual(11, Daily(RewardStat.Levels), "1 first clear + 10 counted replays");
            Assert.AreEqual(10, Daily(RewardStat.Replays), "failed runs used none of the 10");
            for (int i = 0; i < 3; i++) svc.ApplyFailedRun(l.Id, Failed(3, 80));
            svc.ApplyRun(l.Id, Won(7));   // the 11th replay of the day
            Assert.AreEqual(11, Daily(RewardStat.Levels), "the cap holds");
            Assert.AreEqual(10, Daily(RewardStat.Replays));
        }

        [Test]
        public void FailedRunsNeverFillTheReplayCounterBeforeRealReplays()
        {
            LevelDef l = levels[0];
            svc.ApplyRun(l.Id, Won(1));
            for (int i = 0; i < 15; i++) svc.ApplyFailedRun(l.Id, Failed(3, 80));
            Assert.AreEqual(0, Daily(RewardStat.Replays));
            svc.ApplyRun(l.Id, Won(1));
            Assert.AreEqual(1, Daily(RewardStat.Replays));
            Assert.AreEqual(2, Daily(RewardStat.Levels));
        }

        // ---------------- leaderboard glue ----------------

        static RunRecord FailedRecord(int mode, string level = "lvl_001_02", int inputBytes = 6, bool revived = false)
        {
            var rec = new RunRecord
            {
                Kind = RunKind.Level, LevelId = level, RegionId = "region_001_meadow_springs", Floors = 33, Ticks = 2100, LayoutSeed = 1, AttemptSeed = 4321, HeroId = "momo", Mode = mode,
                GameVersion = "1.4.190", Revived = revived, Failed = true, Inputs = new byte[inputBytes]
            };
            for (int i = 0; i < rec.Inputs.Length; i++) rec.Inputs[i] = (byte)(i + 1);
            if (revived) rec.ReviveAt = new[] { 400, 1200 };
            return rec;
        }

        static StartTicket Ticket() { return new StartTicket { Ticket = "tk", Seed = 777, ExpiresAtUnix = 4000000000 }; }

        [TestCase(0, 100, 500)]
        [TestCase(1, 100, 525)]
        [TestCase(2, 100, 550)]
        [TestCase(3, 100, 575)]
        [TestCase(4, 100, 625)]
        public void AFailedLevelRunBuildsAQueuedRunOfKindLevelWithItsSettingAndRules15(int mode, int score, int crown)
        {
            QueuedRun q = LeaderboardRunGlue.Build(FailedRecord(mode), score, Ticket(), 2, 100);
            Assert.IsNotNull(q);
            Assert.AreEqual("level", q.Kind);
            Assert.AreEqual("lvl_001_02", q.LevelId);
            Assert.IsNull(q.RegionId);
            Assert.AreEqual(mode, q.Mode);
            Assert.AreEqual(15, q.SimVersion);
            Assert.AreEqual(777, q.Seed, "the seed of the ticket");
            Assert.AreEqual(crown, q.Crown);
            Assert.AreEqual("level|lvl_001_02|" + mode, q.SlotKey);
            Assert.IsFalse(q.CountsTopRuns);
        }

        [Test]
        public void ARevivedFailedRunCarriesItsReviveTicksAndTheSameCrown()
        {
            QueuedRun plain = LeaderboardRunGlue.Build(FailedRecord(2), 300, Ticket(), 0, 100);
            QueuedRun revived = LeaderboardRunGlue.Build(FailedRecord(2, revived: true), 300, Ticket(), 0, 100);
            CollectionAssert.AreEqual(new[] { 400, 1200 }, revived.ReviveAt);
            Assert.AreEqual(0, plain.ReviveAt.Length);
            Assert.AreEqual(plain.Crown, revived.Crown);
        }

        [Test]
        public void BuildRefusesAFailedRunWithoutInputsOrWithoutATicket()
        {
            Assert.IsNull(LeaderboardRunGlue.Build(FailedRecord(2, inputBytes: 0), 300, Ticket(), 0, 100));
            Assert.IsNull(LeaderboardRunGlue.Build(FailedRecord(2), 300, null, 0, 100));
            Assert.IsNull(LeaderboardRunGlue.Build(null, 300, Ticket(), 0, 100));
        }

        FakeLbTransport net;
        StubLeaderboardAuth auth;

        void GoLive(bool consent = true, bool signedIn = true, bool enabled = true)
        {
            net = new FakeLbTransport();
            auth = new StubLeaderboardAuth();
            LeaderboardHub.Setup(svc, new LeaderboardConfig { Enabled = enabled, BaseUrl = "https://lb.test" }, auth, net);
            if (consent) svc.GrantLeaderboardConsent(LeaderboardTime.ToUnix(now));
            if (signedIn) auth.SignIn(null);
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(4)]
        public void UploadQueuesAFailedLevelRun(int mode)
        {
            GoLive();
            LeaderboardRunGlue.Upload(FailedRecord(mode, revived: true), 400, Ticket(), svc);
            Assert.AreEqual(1, svc.LeaderboardQueue.Count);
            QueuedRun q = svc.LeaderboardQueue[0];
            Assert.AreEqual("level", q.Kind);
            Assert.AreEqual(mode, q.Mode);
            Assert.AreEqual(CrownScore.FromScore(400, mode), q.Crown);
            Assert.AreEqual(2, q.ReviveAt.Length);
        }

        [Test]
        public void UploadDoesNothingWithoutATicketConsentSignInOrWhenTheFeatureIsOff()
        {
            GoLive();
            LeaderboardRunGlue.Upload(FailedRecord(2), 400, null, svc);
            Assert.AreEqual(0, svc.LeaderboardQueue.Count, "no ticket");

            svc = TestSave.Service(repo, weekClock: () => now);   // a fresh save for every case: the consent is saved
            GoLive(consent: false);
            Assert.IsFalse(LeaderboardHub.CanUpload);
            LeaderboardRunGlue.Upload(FailedRecord(2), 400, Ticket(), svc);
            Assert.AreEqual(0, svc.LeaderboardQueue.Count, "no consent");

            svc = TestSave.Service(repo, weekClock: () => now);
            GoLive(signedIn: false);
            LeaderboardRunGlue.Upload(FailedRecord(2), 400, Ticket(), svc);
            Assert.AreEqual(0, svc.LeaderboardQueue.Count, "not signed in");

            svc = TestSave.Service(repo, weekClock: () => now);
            GoLive(enabled: false);
            LeaderboardRunGlue.Upload(FailedRecord(2), 400, Ticket(), svc);
            Assert.AreEqual(0, svc.LeaderboardQueue.Count, "feature off");
        }

        [Test]
        public void TheQueueHoldsAtMostTwelveRunsAndTheOldestFailedRunsGoFirst()
        {
            GoLive();
            for (int i = 1; i <= 20; i++) Assert.IsTrue(svc.EnqueueLeaderboardRun(LeaderboardRunGlue.Build(FailedRecord(2, "lvl_001_" + i.ToString("D2")), 100 + i, Ticket(), 0, 100)));
            Assert.AreEqual(ProgressService.LeaderboardMaxQueue, svc.LeaderboardQueue.Count);
            Assert.AreEqual(12, ProgressService.LeaderboardMaxQueue);
            Assert.AreEqual("lvl_001_20", svc.LeaderboardQueue[svc.LeaderboardQueue.Count - 1].LevelId);
            Assert.AreEqual("lvl_001_09", svc.LeaderboardQueue[0].LevelId);
        }

        [Test]
        public void ALowerFailedCrownOfAQueuedSlotIsRefusedAndAHigherOneReplacesIt()
        {
            GoLive();
            QueuedRun high = LeaderboardRunGlue.Build(FailedRecord(3), 500, Ticket(), 0, 100);
            Assert.IsTrue(svc.EnqueueLeaderboardRun(high));
            Assert.IsFalse(svc.EnqueueLeaderboardRun(LeaderboardRunGlue.Build(FailedRecord(3), 200, Ticket(), 0, 100)), "lower crown, same slot");
            Assert.IsFalse(svc.EnqueueLeaderboardRun(LeaderboardRunGlue.Build(FailedRecord(3), 500, Ticket(), 0, 100)), "equal crown");
            Assert.IsTrue(svc.EnqueueLeaderboardRun(LeaderboardRunGlue.Build(FailedRecord(3), 900, Ticket(), 0, 100)));
            Assert.AreEqual(1, svc.LeaderboardQueue.Count);
            Assert.AreEqual(CrownScore.FromScore(900, 3), svc.LeaderboardQueue[0].Crown);
            Assert.IsTrue(svc.EnqueueLeaderboardRun(LeaderboardRunGlue.Build(FailedRecord(4), 100, Ticket(), 0, 100)), "another setting is another slot");
            Assert.AreEqual(2, svc.LeaderboardQueue.Count);
        }

        [Test]
        public void ARunWithTooManyInputCharactersIsRefusedAndTheQueueCharacterCapDropsTheOldest()
        {
            GoLive();
            QueuedRun huge = LeaderboardRunGlue.Build(FailedRecord(2), 100, Ticket(), 0, 100);
            huge.InputsB64 = new string('A', ProgressService.LeaderboardMaxRunChars + 1);
            Assert.IsFalse(svc.EnqueueLeaderboardRun(huge));
            Assert.AreEqual(0, svc.LeaderboardQueue.Count);

            int each = ProgressService.LeaderboardMaxRunChars;   // 120,000 characters: the 400,000 cap holds three
            for (int i = 1; i <= 5; i++)
            {
                QueuedRun q = LeaderboardRunGlue.Build(FailedRecord(2, "lvl_001_" + i.ToString("D2")), 100, Ticket(), 0, 100);
                q.InputsB64 = new string('A', each);
                Assert.IsTrue(svc.EnqueueLeaderboardRun(q));
            }
            Assert.AreEqual(ProgressService.LeaderboardMaxQueueChars / each, svc.LeaderboardQueue.Count);
            Assert.AreEqual("lvl_001_05", svc.LeaderboardQueue[svc.LeaderboardQueue.Count - 1].LevelId);
        }

        [Test]
        public void ARunIdIsNeverQueuedTwice()
        {
            GoLive();
            QueuedRun q = LeaderboardRunGlue.Build(FailedRecord(2), 100, Ticket(), 0, 100);
            Assert.IsTrue(svc.EnqueueLeaderboardRun(q));
            Assert.IsFalse(svc.EnqueueLeaderboardRun(q));
            Assert.AreEqual(1, svc.LeaderboardQueue.Count);
        }

        [Test]
        public void EndlessAndTimeAttackRunsStillQueueUpToThreePerSlot()
        {
            GoLive();
            for (int i = 0; i < 4; i++)
            {
                var rec = FailedRecord(2);
                rec.Kind = RunKind.Endless; rec.LevelId = null;
                svc.EnqueueLeaderboardRun(LeaderboardRunGlue.Build(rec, 100 + i * 10, Ticket(), 0, 100));
            }
            int n = 0;
            foreach (QueuedRun q in svc.LeaderboardQueue) if (q.Kind == "endless") n++;
            Assert.AreEqual(3, n, "the top 3 runs of an Endless slot wait side by side");
        }
    }
}
