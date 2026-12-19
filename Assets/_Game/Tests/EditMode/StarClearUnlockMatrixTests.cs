using System;
using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Simulation;
using Newtonsoft.Json;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// Owner 2026-12-19 coverage matrix for STARS, CLEARS, UNLOCKS and GEMS over every region and Gameplay setting (notes: Planning/test-coverage/stars-gems-unlock.md).
    /// Rules: 3 collectible stars per level saved per setting as bits (OR, never twice, 75 per region per setting, 375 over 5 settings); a failed run keeps the stars it took;
    /// failed with 0-1 stars = stars only (LevelProgress.StarOnlyModes), no clear, no unlock, no gems; failed with 2+ stars = a CLEAR like a completion (unlocks the next level,
    /// the next region when all 25 levels are cleared in ONE setting, pays the first-clear gems and the hero bonus once per level); a completed run (any stars) is a clear.
    /// </summary>
    public class StarClearUnlockMatrixTests
    {
        static ContentRepository repo;

        [OneTimeSetUp]
        public void LoadContent() { repo = ContentRepository.LoadFromResources(); }

        [SetUp]
        public void Reset() { ProgressService.TestUnlockAll = false; }

        // ---- helpers ----

        static ProgressService NewSvc(ISaveStore store = null)
        {
            DateTime now = new DateTime(2026, 12, 21, 12, 0, 0);
            return TestSave.Service(repo, store, clock: () => now, weekClock: () => now);
        }

        static RunOutcome Out(bool completed, int mask, int mode = 0, int gems = 0, string hero = null, int floors = 20)
        {
            return new RunOutcome { Completed = completed, StarMask = mask, Mode = mode, GemsCollected = gems, HeroId = hero, Floors = floors, Score = 100 };
        }

        static int Pop(int mask) { int n = 0; for (int m = mask & 7; m != 0; m >>= 1) n += m & 1; return n; }

        static List<LevelDef> Levels(int region) { return new List<LevelDef>(repo.LevelsOf(repo.GetRegionByIndex(region).Id)); }

        static RewardResult Play(ProgressService s, LevelDef l, RunOutcome r) { return r.Completed ? s.ApplyRun(l.Id, r) : s.ApplyFailedRun(l.Id, r); }

        // The six kinds that CLEAR a level: failed 2 stars, failed 3 stars, completed with 0 / 1 / 2 / 3 stars.
        static readonly bool[] KDone = { false, false, true, true, true, true };
        static readonly int[] KMask = { 3, 7, 0, 1, 3, 7 };
        static string KName(int k) { return (KDone[k] ? "completed " : "failed ") + Pop(KMask[k]) + " stars"; }

        static RewardResult PlayKind(ProgressService s, LevelDef l, int k, int mode = 0, int gems = 0, string hero = null)
        {
            return Play(s, l, Out(KDone[k], KMask[k], mode, gems, hero));
        }

        /// <summary>Opens a level in a setting WITHOUT paying anything: its region joins the unlocked list and the previous level is marked cleared in that setting.</summary>
        static void OpenLevel(ProgressService s, LevelDef level, int mode = 0)
        {
            RegionDef reg = repo.GetRegion(level.Region);
            if (reg.Index > 1 && !s.Data.UnlockedRegions.Contains(reg.Id)) s.Data.UnlockedRegions.Add(reg.Id);
            if (level.Index <= 1) return;
            string prev = reg.Levels[level.Index - 2];
            LevelProgress p;
            if (!s.Data.Levels.TryGetValue(prev, out p) || p == null) { p = new LevelProgress(); s.Data.Levels[prev] = p; }
            if (!p.ClearedIn(mode)) p.AddClear(mode, 1);
        }

        /// <summary>Marks the first <paramref name="count"/> levels of a region cleared in a setting (no payout), skipping the index in <paramref name="hole"/> (1-based, 0 = none).</summary>
        static void MarkCleared(ProgressService s, int region, int count, int mode = 0, int hole = 0)
        {
            List<LevelDef> ls = Levels(region);
            for (int i = 0; i < count; i++)
            {
                if (hole == i + 1) continue;
                LevelProgress p;
                if (!s.Data.Levels.TryGetValue(ls[i].Id, out p) || p == null) { p = new LevelProgress(); s.Data.Levels[ls[i].Id] = p; }
                p.AddClear(mode, 1);
            }
        }

        static void OpenRegion(ProgressService s, int region)
        {
            RegionDef r = repo.GetRegionByIndex(region);
            if (region > 1 && !s.Data.UnlockedRegions.Contains(r.Id)) s.Data.UnlockedRegions.Add(r.Id);
        }

        // ================= star bits: OR, never twice, order independent =================

        [Test]
        public void StarBitsOrAcrossRunsInEveryOrderAndNeverExceedThree()
        {
            int[][] perms = { new[] { 1, 2, 4 }, new[] { 1, 4, 2 }, new[] { 2, 1, 4 }, new[] { 2, 4, 1 }, new[] { 4, 1, 2 }, new[] { 4, 2, 1 } };
            foreach (int[] perm in perms)
            {
                var s = NewSvc();
                LevelDef l1 = Levels(1)[0];
                int or = 0;
                foreach (int m in perm)
                {
                    s.ApplyFailedRun(l1.Id, Out(false, m));
                    or |= m;
                    Assert.AreEqual(Pop(or), s.StarsOf(l1.Id, 0), "order " + string.Join(",", perm) + " after " + m);
                    Assert.AreEqual(or, s.StarMaskOf(l1.Id, 0));
                }
                Assert.AreEqual(3, s.StarsOf(l1.Id, 0));
                Assert.AreEqual(7, s.StarMaskOf(l1.Id, 0));
            }
        }

        [Test]
        public void ThirtyMixedRunsNeverGoAboveThreeStarsAndEqualTheOrOfTheMasks()
        {
            var s = NewSvc();
            LevelDef l1 = Levels(1)[0];
            int or = 0;
            for (int i = 0; i < 30; i++)
            {
                int mask = (i * 5 + 3) % 8;   // every mask 0..7 shows up
                bool completed = i % 3 == 0;
                Play(s, l1, Out(completed, mask));
                or |= mask;
                Assert.AreEqual(Pop(or), s.StarsOf(l1.Id, 0), "run " + i);
                Assert.LessOrEqual(s.StarsOf(l1.Id, 0), 3);
            }
            Assert.AreEqual(7, s.StarMaskOf(l1.Id, 0));
        }

        [Test]
        public void BitsAboveThreeAreIgnoredAndTheSameStarNeverAddsTwice()
        {
            var s = NewSvc();
            LevelDef l1 = Levels(1)[0];
            s.ApplyFailedRun(l1.Id, Out(false, 8));
            Assert.AreEqual(0, s.StarsOf(l1.Id, 0), "bit 3 is no star");
            s.ApplyFailedRun(l1.Id, Out(false, 15));
            Assert.AreEqual(3, s.StarsOf(l1.Id, 0), "mask 15 = stars 1..3");
            s.ApplyFailedRun(l1.Id, Out(false, 15));
            s.ApplyRun(l1.Id, Out(true, 15));
            Assert.AreEqual(3, s.StarsOf(l1.Id, 0));
            Assert.AreEqual(7, s.StarMaskOf(l1.Id, 0));
        }

        [Test]
        public void FailedThenCompletedKeepsAllStarsAndTheCompletionIsTheFirstClear()
        {
            var s = NewSvc();
            List<LevelDef> ls = Levels(1);
            s.ApplyFailedRun(ls[0].Id, Out(false, 1));
            Assert.AreEqual(1, s.StarsOf(ls[0].Id, 0));
            Assert.IsFalse(s.IsLevelCleared(ls[0].Id, 0));
            Assert.AreEqual(1, s.GetProgress(ls[0].Id).StarOnlyModes);
            RewardResult w = s.ApplyRun(ls[0].Id, Out(true, 6));
            Assert.IsTrue(w.FirstClear, "the completion is the first clear");
            Assert.AreEqual(3, s.StarsOf(ls[0].Id, 0));
            Assert.AreEqual(7, s.StarMaskOf(ls[0].Id, 0));
            Assert.AreEqual(1, s.GetProgress(ls[0].Id).ClearsIn(0));
            Assert.AreEqual(0, s.GetProgress(ls[0].Id).StarOnlyModes, "the star-only flag is gone after the clear");
            Assert.IsTrue(s.IsLevelUnlocked(ls[1], 0));
        }

        [Test]
        public void CompletedThenFailedKeepsStarsAndOnlyTwoStarsAddAClear()
        {
            var s = NewSvc();
            LevelDef l1 = Levels(1)[0];
            s.ApplyRun(l1.Id, Out(true, 1));
            Assert.AreEqual(1, s.GetProgress(l1.Id).ClearsIn(0));
            s.ApplyFailedRun(l1.Id, Out(false, 6));   // 2 stars: another clear, stars join
            Assert.AreEqual(3, s.StarsOf(l1.Id, 0));
            Assert.AreEqual(2, s.GetProgress(l1.Id).ClearsIn(0));
            s.ApplyFailedRun(l1.Id, Out(false, 4));   // 1 star: no clear, nothing new
            Assert.AreEqual(2, s.GetProgress(l1.Id).ClearsIn(0));
            Assert.AreEqual(7, s.StarMaskOf(l1.Id, 0));
            Assert.AreEqual(0, s.GetProgress(l1.Id).StarOnlyModes, "a cleared setting never becomes star-only");
            Assert.IsTrue(s.IsLevelCleared(l1.Id, 0));
        }

        [Test]
        public void OutOfRangeSettingIsClampedLikeEverywhereElse()
        {
            var s = NewSvc();
            LevelDef l1 = Levels(1)[0];
            s.ApplyFailedRun(l1.Id, Out(false, 3, 9));
            Assert.AreEqual(2, s.StarsOf(l1.Id, 4), "mode 9 = Insane");
            s.ApplyFailedRun(l1.Id, Out(false, 4, -3));
            Assert.AreEqual(1, s.StarsOf(l1.Id, 0), "mode -3 = Relaxed");
            Assert.AreEqual(2, s.StarsOf(l1.Id, 9));
        }

        // ================= LevelProgress: star-only state machine =================

        [Test]
        public void AddStarsReturnsNewBitsSetsStarOnlyAndAddClearRemovesIt()
        {
            var p = new LevelProgress();
            Assert.AreEqual(0, p.AddStars(2, 0), "no stars: nothing happens");
            Assert.AreEqual(0, p.StarOnlyModes);
            Assert.AreEqual(1, p.AddStars(2, 1));
            Assert.AreEqual(1 << 2, p.StarOnlyModes);
            Assert.AreEqual(1, p.StarsIn(2));
            Assert.IsFalse(p.ClearedIn(2), "stars without a clear");
            Assert.AreEqual(0, p.ClearsIn(2));
            Assert.AreEqual(0, p.AddStars(2, 1), "the same star twice adds nothing");
            Assert.AreEqual(2, p.AddStars(2, 7), "two new bits");
            Assert.AreEqual(3, p.StarsIn(2));
            Assert.IsFalse(p.ClearedAny());
            Assert.AreEqual(1, p.AddStars(4, 4));
            Assert.AreEqual((1 << 2) | (1 << 4), p.StarOnlyModes, "each setting has its own flag");
            Assert.IsFalse(p.ClearedIn(0));
            p.AddClear(2, 0);
            Assert.AreEqual(1 << 4, p.StarOnlyModes, "only setting 2 left the star-only state");
            Assert.IsTrue(p.ClearedIn(2));
            Assert.AreEqual(1, p.ClearsIn(2));
            Assert.AreEqual(3, p.StarsIn(2), "the clear keeps the stars");
            Assert.IsFalse(p.ClearedIn(4));
            Assert.IsTrue(p.ClearedAny());
        }

        [Test]
        public void AddStarsOnAClearedSettingNeverSetsTheFlag()
        {
            var p = new LevelProgress();
            p.AddClear(1, 0);
            Assert.AreEqual(2, p.AddStars(1, 3));
            Assert.AreEqual(0, p.StarOnlyModes);
            Assert.AreEqual(1, p.ClearsIn(1), "no extra clear from stars");
            Assert.AreEqual(2, p.StarsIn(1));
        }

        [Test]
        public void LegacyAggregateFollowsThePerSettingArrays()
        {
            var p = new LevelProgress();
            p.AddStars(0, 1);                      // star-only Relaxed
            p.AddClear(3, 6);                      // clear Hard with stars 2 and 3
            Assert.AreEqual(1, p.Clears, "the legacy total counts clears only");
            Assert.AreEqual(7, p.StarMask);
            Assert.AreEqual(3, p.Stars);
            Assert.AreEqual(new[] { 1, 0, 0, 2, 0 }, p.ModeStars);
            Assert.AreEqual(new[] { 1, 0, 0, 6, 0 }, p.ModeStarMasks);
            Assert.AreEqual(new[] { 0, 0, 0, 1, 0 }, p.ModeClears);
            Assert.AreEqual(3, p.TotalStars());
            Assert.AreEqual(2, p.BestStars());
        }

        // ================= per setting independence =================

        [Test]
        public void EverySettingKeepsItsOwnStarsClearsAndPath()
        {
            for (int m = 0; m < TimeRecords.ModeCount; m++)
            {
                var s = NewSvc();
                List<LevelDef> ls = Levels(1);
                s.ApplyFailedRun(ls[0].Id, Out(false, 3, m));
                for (int k = 0; k < TimeRecords.ModeCount; k++)
                {
                    Assert.AreEqual(k == m ? 2 : 0, s.StarsOf(ls[0].Id, k), "stars, run in " + m + " read in " + k);
                    Assert.AreEqual(k == m, s.IsLevelCleared(ls[0].Id, k), "clear, run in " + m + " read in " + k);
                    Assert.AreEqual(k == m, s.IsLevelUnlocked(ls[1], k), "level 2, run in " + m + " read in " + k);
                    Assert.IsFalse(s.IsLevelUnlocked(ls[2], k));
                    Assert.AreEqual(k == m ? 1 : 0, s.LevelsClearedInRegion(repo.GetRegionByIndex(1), k));
                    Assert.AreEqual(k == m ? 2 : 0, s.StarsInRegion(repo.GetRegionByIndex(1), k));
                }
                Assert.IsTrue(s.IsLevelCleared(ls[0].Id), "cleared in ANY setting");
            }
        }

        [Test]
        public void FiveSettingsOnOneLevelHoldFiveSeparateResults()
        {
            var s = NewSvc();
            List<LevelDef> ls = Levels(1);
            Play(s, ls[0], Out(false, 7, 0));   // failed 3 stars: clear
            Play(s, ls[0], Out(true, 3, 1));    // completed 2 stars
            Play(s, ls[0], Out(false, 3, 2));   // failed 2 stars: clear
            Play(s, ls[0], Out(false, 1, 3));   // failed 1 star: star only
            Play(s, ls[0], Out(true, 0, 4));    // completed 0 stars: clear
            int[] stars = { 3, 2, 2, 1, 0 };
            bool[] cleared = { true, true, true, false, true };
            for (int m = 0; m < 5; m++)
            {
                Assert.AreEqual(stars[m], s.StarsOf(ls[0].Id, m), "stars " + m);
                Assert.AreEqual(cleared[m], s.IsLevelCleared(ls[0].Id, m), "cleared " + m);
                Assert.AreEqual(cleared[m], s.IsLevelUnlocked(ls[1], m), "level 2 open " + m);
            }
            Assert.AreEqual(8, s.GetProgress(ls[0].Id).TotalStars());
            Assert.AreEqual(8, s.TotalStars());
            Assert.AreEqual(3, s.GetProgress(ls[0].Id).BestStars());
            Assert.AreEqual(8, s.StarsInRegion(repo.GetRegionByIndex(1)));
            Assert.AreEqual(4, s.GetProgress(ls[0].Id).TotalClears());
        }

        // ================= clear flag matrix: stars 0..3 x failed/completed x not cleared/cleared =================

        [Test]
        public void ClearFlagMatrix([Values(false, true)] bool completed, [Values(0, 1, 2, 3)] int stars, [Values(false, true)] bool alreadyCleared)
        {
            var s = NewSvc();
            List<LevelDef> ls = Levels(1);
            if (alreadyCleared) s.ApplyRun(ls[0].Id, Out(true, 0));
            int clearsBefore = alreadyCleared ? 1 : 0;
            int mask = stars == 0 ? 0 : (1 << stars) - 1;
            bool counts = completed || stars >= 2;
            string tag = (completed ? "completed " : "failed ") + stars + " stars, cleared before " + alreadyCleared;

            if (!completed)
            {
                FailedRunPreview pv = s.PreviewFailedRun(ls[0].Id, Out(false, mask));
                Assert.IsTrue(pv.Valid, tag);
                Assert.AreEqual(stars >= 2, pv.CountsAsClear, tag);
                Assert.AreEqual(stars >= 2 && !alreadyCleared, pv.FirstClear, tag);
                Assert.AreEqual(alreadyCleared, pv.Mastered, tag);
            }
            Play(s, ls[0], Out(completed, mask));
            LevelProgress p = s.GetProgress(ls[0].Id);
            bool clearedAfter = alreadyCleared || counts;
            Assert.AreEqual(clearedAfter, s.IsLevelCleared(ls[0].Id, 0), tag);
            Assert.AreEqual(clearsBefore + (counts ? 1 : 0), p == null ? 0 : p.ClearsIn(0), tag + " clears");
            Assert.AreEqual(stars, s.StarsOf(ls[0].Id, 0), tag + " stars");
            Assert.AreEqual(clearedAfter, s.IsLevelUnlocked(ls[1], 0), tag + " next level");
            Assert.IsFalse(s.IsLevelUnlocked(ls[2], 0), tag + " level 3 stays shut");
            bool starOnly = stars > 0 && !clearedAfter;
            Assert.AreEqual(starOnly ? 1 : 0, p == null ? 0 : p.StarOnlyModes, tag + " star-only flag");
            Assert.IsFalse(s.IsLevelCleared(ls[0].Id, 1), tag + " other setting untouched");
        }

        [Test]
        public void EveryTwoStarMaskIsAClearAndEveryOneStarMaskIsNot()
        {
            foreach (int mask in new[] { 3, 5, 6, 7 })
            {
                Assert.IsTrue(FailedRunRules.CountsAsClear(mask), "mask " + mask);
                var s = NewSvc();
                Assert.IsTrue(s.PreviewFailedRun(Levels(1)[0].Id, Out(false, mask)).CountsAsClear);
            }
            foreach (int mask in new[] { 0, 1, 2, 4, 8, 16 })
            {
                Assert.IsFalse(FailedRunRules.CountsAsClear(mask), "mask " + mask);
                var s = NewSvc();
                Assert.IsFalse(s.PreviewFailedRun(Levels(1)[0].Id, Out(false, mask)).CountsAsClear);
            }
            Assert.IsTrue(FailedRunRules.CountsAsClear(15), "bits above 3 do not change the count");
        }

        // ================= unlock of the next level =================

        [Test]
        public void EveryClearKindOpensTheNextLevelAlongTheWholeRegion([Values(0, 1, 2, 3, 4, 5)] int kind)
        {
            var s = NewSvc();
            List<LevelDef> ls = Levels(1);
            for (int i = 0; i < ls.Count - 1; i++)
            {
                Assert.IsTrue(s.IsLevelUnlocked(ls[i], 0), "level " + (i + 1) + " open before " + KName(kind));
                Assert.IsFalse(s.IsLevelUnlocked(ls[i + 1], 0), "level " + (i + 2) + " shut before");
                RewardResult r = PlayKind(s, ls[i], kind);
                Assert.IsTrue(s.IsLevelCleared(ls[i].Id, 0), "level " + (i + 1) + " " + KName(kind));
                Assert.IsTrue(s.IsLevelUnlocked(ls[i + 1], 0), "level " + (i + 2) + " open after " + KName(kind));
                if (i + 2 < ls.Count) Assert.IsFalse(s.IsLevelUnlocked(ls[i + 2], 0), "no skipping");
                Assert.AreEqual(i + 1, s.LevelsClearedInRegion(repo.GetRegionByIndex(1), 0));
                Assert.IsNull(r.UnlockedRegionId, "no region before the 25th");
            }
        }

        [Test]
        public void NoClearKindEverOpensTheNextLevel([Values(0, 1, 2, 4)] int mask)
        {
            var s = NewSvc();
            List<LevelDef> ls = Levels(1);
            for (int i = 0; i < 4; i++) s.ApplyFailedRun(ls[0].Id, Out(false, mask));
            Assert.IsFalse(s.IsLevelCleared(ls[0].Id, 0));
            Assert.IsFalse(s.IsLevelUnlocked(ls[1], 0));
            Assert.AreEqual(0, s.LevelsClearedInRegion(repo.GetRegionByIndex(1), 0));
            FailedRunPreview pv = s.PreviewFailedRun(ls[0].Id, Out(false, mask));
            Assert.IsNull(pv.UnlockedLevelId);
            Assert.IsNull(pv.UnlockedRegionId);
            Assert.IsFalse(pv.FirstClear);
        }

        [Test]
        public void PreviewNamesTheNextLevelAndChangesNothing()
        {
            var s = NewSvc();
            List<LevelDef> ls = Levels(1);
            FailedRunPreview pv = s.PreviewFailedRun(ls[0].Id, Out(false, 3));
            Assert.AreEqual(ls[1].Id, pv.UnlockedLevelId);
            Assert.IsFalse(s.IsLevelCleared(ls[0].Id, 0));
            Assert.IsNull(s.GetProgress(ls[0].Id));
            Assert.IsFalse(s.IsLevelUnlocked(ls[1], 0));
            s.ApplyFailedRun(ls[0].Id, Out(false, 3));
            Assert.IsNull(s.PreviewFailedRun(ls[0].Id, Out(false, 3)).UnlockedLevelId, "already open: no new level");
        }

        // ================= unlock of the next region, every pair =================

        [Test]
        public void The25thLevelOpensTheNextRegionForEveryPairAndEveryClearKind([Values(1, 2, 3, 4)] int region, [Values(0, 1, 2, 3, 4, 5)] int kind)
        {
            var s = NewSvc();
            OpenRegion(s, region);
            MarkCleared(s, region, 24);
            RegionDef next = repo.GetRegionByIndex(region + 1);
            List<LevelDef> ls = Levels(region);
            Assert.AreEqual(25, ls.Count);
            Assert.IsFalse(s.IsRegionUnlocked(next), "locked before");
            Assert.IsFalse(s.IsRegionCompleteInAnySetting(repo.GetRegionByIndex(region)));
            LevelDef nextFirst = Levels(region + 1)[0];
            for (int m = 0; m < 5; m++) Assert.IsFalse(s.IsLevelUnlocked(nextFirst, m), "next region closed in setting " + m);
            if (!KDone[kind])
            {
                FailedRunPreview pv = s.PreviewFailedRun(ls[24].Id, Out(false, KMask[kind]));
                Assert.AreEqual(next.Id, pv.UnlockedRegionId, "preview names the region");
                Assert.IsFalse(s.IsRegionUnlocked(next), "preview changes nothing");
            }
            RewardResult r = PlayKind(s, ls[24], kind);
            Assert.AreEqual(next.Id, r.UnlockedRegionId, "region " + region + ", " + KName(kind));
            Assert.IsTrue(s.IsRegionUnlocked(next));
            Assert.IsTrue(s.IsRegionCompleteInAnySetting(repo.GetRegionByIndex(region)));
            Assert.AreEqual(25, s.LevelsClearedInRegion(repo.GetRegionByIndex(region), 0));
            int count = 0;
            foreach (string id in s.Data.UnlockedRegions) if (id == next.Id) count++;
            Assert.AreEqual(1, count, "listed once");
            for (int m = 0; m < 5; m++) Assert.IsTrue(s.IsLevelUnlocked(nextFirst, m), "open for every setting " + m);
        }

        [Test]
        public void Region5Level25ClearsButOpensNothingAndNeverThrows([Values(0, 1, 2, 3, 4, 5)] int kind)
        {
            var s = NewSvc();
            OpenRegion(s, 5);
            MarkCleared(s, 5, 24);
            List<LevelDef> ls = Levels(5);
            RegionDef r6 = repo.GetRegionByIndex(6);
            Assert.IsFalse(s.IsRegionPlayable(r6), "region 6 is a teaser");
            int unlockedBefore = s.Data.UnlockedRegions.Count;
            if (!KDone[kind])
            {
                FailedRunPreview pv = s.PreviewFailedRun(ls[24].Id, Out(false, KMask[kind]));
                Assert.IsTrue(pv.CountsAsClear);
                Assert.IsNull(pv.UnlockedRegionId);
                Assert.IsNull(pv.UnlockedLevelId, "level 25 has no next level");
            }
            RewardResult r = default(RewardResult);
            Assert.DoesNotThrow(() => { RewardResult tmp = PlayKind(s, ls[24], kind); r = tmp; });
            Assert.IsNull(r.UnlockedRegionId);
            Assert.IsTrue(s.IsLevelCleared(ls[24].Id, 0));
            Assert.AreEqual(25, s.LevelsClearedInRegion(repo.GetRegionByIndex(5), 0));
            Assert.IsTrue(s.IsRegionCompleteInAnySetting(repo.GetRegionByIndex(5)));
            Assert.AreEqual(unlockedBefore, s.Data.UnlockedRegions.Count);
            Assert.IsFalse(s.Data.UnlockedRegions.Contains(r6.Id));
            Assert.IsFalse(s.IsRegionUnlocked(r6));
        }

        [Test]
        public void RegionSixLevelsAreLockedInEverySettingAndNothingIsPaidOrWritten()
        {
            var s = NewSvc();
            RegionDef r6 = repo.GetRegionByIndex(6);
            LevelDef l = repo.LevelsOf(r6.Id)[0];
            for (int m = 0; m < 5; m++)
            {
                Assert.IsFalse(s.IsLevelUnlocked(l, m), "setting " + m);
                Assert.IsFalse(s.PreviewFailedRun(l.Id, Out(false, 7, m)).Valid);
                RewardResult r = s.ApplyFailedRun(l.Id, Out(false, 7, m));
                Assert.AreEqual(0, r.TotalCoins);
                Assert.AreEqual(0, r.TotalGems);
                Assert.Throws<InvalidOperationException>(() => s.ApplyRun(l.Id, Out(true, 7)));
            }
            Assert.IsNull(s.GetProgress(l.Id));
            Assert.AreEqual(0, s.TotalStars());
        }

        // ================= negatives for the region rule =================

        [Test]
        public void ZeroOrOneStarFailedRunsOnThe25thNeverOpenTheRegionHoweverOftenRepeated([Values(0, 1, 2, 4)] int mask)
        {
            var s = NewSvc();
            MarkCleared(s, 1, 24);
            List<LevelDef> ls = Levels(1);
            RegionDef r2 = repo.GetRegionByIndex(2);
            for (int i = 0; i < 3; i++)
            {
                RewardResult r = s.ApplyFailedRun(ls[24].Id, Out(false, mask));
                Assert.IsNull(r.UnlockedRegionId);
            }
            Assert.IsFalse(s.IsRegionUnlocked(r2));
            Assert.IsFalse(s.IsLevelCleared(ls[24].Id, 0));
            Assert.AreEqual(24, s.LevelsClearedInRegion(repo.GetRegionByIndex(1), 0));
            Assert.AreEqual(Pop(mask), s.StarsOf(ls[24].Id, 0), "the stars are kept");
        }

        [Test]
        public void TwentyFourInTwoSettingsIsNotEnoughAndTheSettingThatReaches25Opens()
        {
            var s = NewSvc();
            MarkCleared(s, 1, 24, 0);
            MarkCleared(s, 1, 24, 1);
            List<LevelDef> ls = Levels(1);
            RegionDef r2 = repo.GetRegionByIndex(2);
            Assert.IsFalse(s.IsRegionUnlocked(r2));
            s.ApplyFailedRun(ls[24].Id, Out(false, 1, 1));       // 1 star in setting 1: no clear
            Assert.IsFalse(s.IsRegionUnlocked(r2));
            s.ApplyFailedRun(ls[24].Id, Out(false, 7, 0));       // 3 stars in setting 0: the 25th of setting 0
            Assert.IsTrue(s.IsRegionUnlocked(r2));
            Assert.AreEqual(25, s.LevelsClearedInRegion(repo.GetRegionByIndex(1), 0));
            Assert.AreEqual(24, s.LevelsClearedInRegion(repo.GetRegionByIndex(1), 1));
        }

        [Test]
        public void A25thLevelWithOnlyStarsInSettingZeroAndFullPathInSettingOneOpensOnSettingOnesCompletion()
        {
            var s = NewSvc();
            MarkCleared(s, 1, 24, 0);
            MarkCleared(s, 1, 24, 1);
            List<LevelDef> ls = Levels(1);
            RegionDef r2 = repo.GetRegionByIndex(2);
            s.ApplyFailedRun(ls[24].Id, Out(false, 1, 0));   // star-only in setting 0
            Assert.IsFalse(s.IsRegionCompleteInAnySetting(repo.GetRegionByIndex(1)));
            RewardResult r = s.ApplyRun(ls[24].Id, Out(true, 1, 1));
            Assert.AreEqual(r2.Id, r.UnlockedRegionId);
            Assert.AreEqual(24, s.LevelsClearedInRegion(repo.GetRegionByIndex(1), 0), "setting 0 still holds a star-only 25th");
        }

        [Test]
        public void AHoleAtLevelTwelveKeepsTheRegionShutEvenWithTheLastLevelCleared()
        {
            var s = NewSvc();
            MarkCleared(s, 1, 24, 0, hole: 12);
            List<LevelDef> ls = Levels(1);
            RewardResult r = s.ApplyFailedRun(ls[24].Id, Out(false, 7));   // level 25 itself is open (level 24 cleared)
            Assert.IsNull(r.UnlockedRegionId, "24 cleared, one missing");
            Assert.IsFalse(s.IsRegionUnlocked(repo.GetRegionByIndex(2)));
            Assert.AreEqual(24, s.LevelsClearedInRegion(repo.GetRegionByIndex(1), 0));
            RewardResult last = s.ApplyFailedRun(ls[11].Id, Out(false, 3));   // closing the hole opens it
            Assert.AreEqual(repo.GetRegionByIndex(2).Id, last.UnlockedRegionId);
        }

        [Test]
        public void ARegionOpenedByGemsOrAnotherSettingIsNeverUnlockedTwice()
        {
            var s = NewSvc();
            MarkCleared(s, 1, 24, 0);
            MarkCleared(s, 1, 24, 1);
            List<LevelDef> ls = Levels(1);
            RegionDef r2 = repo.GetRegionByIndex(2);
            Assert.AreEqual(r2.Id, s.ApplyFailedRun(ls[24].Id, Out(false, 3, 0)).UnlockedRegionId);
            FailedRunPreview pv = s.PreviewFailedRun(ls[24].Id, Out(false, 3, 1));
            Assert.IsNull(pv.UnlockedRegionId, "already open");
            Assert.IsNull(s.ApplyRun(ls[24].Id, Out(true, 7, 1)).UnlockedRegionId);
            Assert.AreEqual(1, s.Data.UnlockedRegions.FindAll(id => id == r2.Id).Count);

            var t = NewSvc();
            OpenRegion(t, 2);   // as if bought with gems
            MarkCleared(t, 1, 24);
            Assert.IsNull(t.ApplyFailedRun(ls[24].Id, Out(false, 7)).UnlockedRegionId);
            Assert.AreEqual(1, t.Data.UnlockedRegions.FindAll(id => id == r2.Id).Count);
        }

        // ================= caps: 75 per region per setting, 375 per region, 1875 in all =================

        [Test]
        public void Region1HoldsExactly75StarsPerSettingAnd375OverFiveSettings()
        {
            var s = NewSvc();
            RegionDef r1 = repo.GetRegionByIndex(1);
            List<LevelDef> ls = Levels(1);
            for (int m = 0; m < 5; m++)
            {
                for (int i = 0; i < 25; i++) s.ApplyFailedRun(ls[i].Id, Out(false, 7, m));
                Assert.AreEqual(75, s.StarsInRegion(r1, m), "setting " + m);
                Assert.AreEqual(25, s.LevelsClearedInRegion(r1, m));
                Assert.AreEqual(75 * (m + 1), s.StarsInRegion(r1));
            }
            Assert.AreEqual(375, s.StarsInRegion(r1));
            Assert.AreEqual(375, s.TotalStars());
            // more runs of every kind change nothing
            for (int m = 0; m < 5; m++)
                for (int i = 0; i < 25; i++) { s.ApplyFailedRun(ls[i].Id, Out(false, 7, m)); s.ApplyRun(ls[i].Id, Out(true, 7, m)); }
            Assert.AreEqual(375, s.StarsInRegion(r1));
            Assert.AreEqual(375, s.TotalStars());
            for (int i = 0; i < 25; i++) Assert.AreEqual(15, s.GetProgress(ls[i].Id).TotalStars());
        }

        [Test]
        public void AllFiveRegionsAllSettingsClearedByFailedThreeStarRunsGive1875StarsAndOpenTheChain()
        {
            var s = NewSvc();
            for (int region = 1; region <= 5; region++)
            {
                RegionDef rd = repo.GetRegionByIndex(region);
                List<LevelDef> ls = Levels(region);
                Assert.AreEqual(25, ls.Count);
                for (int m = 0; m < 5; m++)
                {
                    for (int i = 0; i < 25; i++)
                    {
                        RewardResult r = s.ApplyFailedRun(ls[i].Id, Out(false, 7, m));
                        if (i == 24 && m == 0 && region < 5) Assert.AreEqual(repo.GetRegionByIndex(region + 1).Id, r.UnlockedRegionId, "region " + region + " opens the next");
                        else Assert.IsNull(r.UnlockedRegionId, "region " + region + " mode " + m + " level " + (i + 1));
                    }
                    Assert.AreEqual(75, s.StarsInRegion(rd, m), "region " + region + " setting " + m);
                    Assert.AreEqual(25, s.LevelsClearedInRegion(rd, m));
                }
                Assert.AreEqual(375, s.StarsInRegion(rd), "region " + region);
            }
            Assert.AreEqual(5 * 375, s.TotalStars());
            Assert.AreEqual(4, s.Data.UnlockedRegions.Count, "regions 2 to 5");
            Assert.IsFalse(s.Data.UnlockedRegions.Contains(repo.GetRegionByIndex(6).Id));
            // nothing above 3 per level and setting: 625 level slots x 3
            int sum = 0;
            foreach (LevelProgress p in s.Data.Levels.Values) for (int m = 0; m < 5; m++) { Assert.LessOrEqual(p.StarsIn(m), 3); sum += p.StarsIn(m); }
            Assert.AreEqual(1875, sum);
        }

        // ================= star pills (n/25, n/75) after failed runs =================

        [Test]
        public void PillsCountStarsOfStarOnlyLevelsButNotTheirClears()
        {
            var s = NewSvc();
            RegionDef r1 = repo.GetRegionByIndex(1);
            List<LevelDef> ls = Levels(1);
            s.ApplyRun(ls[0].Id, Out(true, 7));        // level 1: clear, 3 stars
            s.ApplyFailedRun(ls[1].Id, Out(false, 3)); // level 2: failed 2 stars, a clear
            s.ApplyFailedRun(ls[2].Id, Out(false, 1)); // level 3: failed 1 star, stars only
            Assert.IsFalse(s.IsLevelUnlocked(ls[3], 0));
            Assert.AreEqual(2, s.LevelsClearedInRegion(r1, 0), "n/25 pill");
            Assert.AreEqual(6, s.StarsInRegion(r1, 0), "n/75 pill takes the star-only star");
            Assert.AreEqual(6, s.TotalStars(), "wallet pill");
            Assert.AreEqual(6, s.StarsInRegion(r1), "world map badge");
            Assert.AreEqual(0, s.StarsInRegion(r1, 1));
            s.ApplyFailedRun(ls[0].Id, Out(false, 7, 1));
            Assert.AreEqual(3, s.StarsInRegion(r1, 1));
            Assert.AreEqual(9, s.StarsInRegion(r1));
            Assert.AreEqual(9, s.TotalStars());
            s.ApplyFailedRun(ls[2].Id, Out(false, 7));   // the star-only level gets its other stars: now it IS a clear (3 stars)
            Assert.AreEqual(3, s.LevelsClearedInRegion(r1, 0));
            Assert.AreEqual(8, s.StarsInRegion(r1, 0));
            Assert.IsTrue(s.IsLevelUnlocked(ls[3], 0));
        }

        [Test]
        public void StarsInOneRegionNeverLeakIntoAnother()
        {
            var s = NewSvc();
            OpenRegion(s, 2);
            s.ApplyFailedRun(Levels(1)[0].Id, Out(false, 7));
            s.ApplyFailedRun(Levels(2)[0].Id, Out(false, 3));
            Assert.AreEqual(3, s.StarsInRegion(repo.GetRegionByIndex(1)));
            Assert.AreEqual(2, s.StarsInRegion(repo.GetRegionByIndex(2)));
            Assert.AreEqual(0, s.StarsInRegion(repo.GetRegionByIndex(3)));
            Assert.AreEqual(5, s.TotalStars());
        }

        // ================= gems =================

        static readonly int[] GemIndexes = { 5, 10, 15, 20, 25 };

        [Test]
        public void FixedGemsFollowTheTable()
        {
            Assert.AreEqual(1, GemLevels.FixedFirstClearGems(5));
            Assert.AreEqual(2, GemLevels.FixedFirstClearGems(10));
            Assert.AreEqual(2, GemLevels.FixedFirstClearGems(15));
            Assert.AreEqual(3, GemLevels.FixedFirstClearGems(20));
            Assert.AreEqual(4, GemLevels.FixedFirstClearGems(25));
            for (int i = 1; i <= 25; i++) if (i % 5 != 0) Assert.AreEqual(0, GemLevels.FixedFirstClearGems(i), "level " + i);
            for (int region = 1; region <= 5; region++)
                foreach (int idx in GemIndexes)
                {
                    LevelDef l = Levels(region)[idx - 1];
                    Assert.AreEqual(idx, l.Index);
                    Assert.AreEqual(GemLevels.FixedFirstClearGems(idx), RewardCalculator.MilestoneGemsOf(l));
                    int held = RewardCalculator.GemsInLevel(l);
                    Assert.That(held, Is.EqualTo(0).Or.EqualTo(2).Or.EqualTo(3), l.Id);
                }
        }

        [Test]
        public void EveryGemLevelOfEveryRegionPaysFixedAndCollectedGemsOnAClearingRunOfEveryKind()
        {
            for (int region = 1; region <= 5; region++)
                foreach (int idx in GemIndexes)
                {
                    LevelDef l = Levels(region)[idx - 1];
                    int fixedG = GemLevels.FixedFirstClearGems(idx);
                    int held = RewardCalculator.GemsInLevel(l);
                    for (int k = 0; k < KDone.Length; k++)
                        foreach (int taken in new[] { 0, held, held + 4 })
                        {
                            var s = NewSvc();
                            OpenLevel(s, l);
                            int gemsBefore = s.Data.Gems;
                            RewardResult r = PlayKind(s, l, k, 0, taken);
                            int pick = held > 0 ? Math.Min(taken, held) : 0;
                            string tag = l.Id + " " + KName(k) + " taken " + taken + " held " + held;
                            Assert.AreEqual(fixedG, r.RewardGems, tag);
                            Assert.AreEqual(pick, r.PickupGems, tag);
                            Assert.AreEqual(0, r.HeroBonusGems, tag + " (Common hero)");
                            Assert.AreEqual(fixedG + pick, r.TotalGems, tag);
                            Assert.AreEqual(gemsBefore + fixedG + pick, s.Data.Gems, tag);
                            Assert.IsTrue(s.IsLevelCleared(l.Id, 0), tag);
                        }
                }
        }

        [Test]
        public void ZeroAndOneStarFailedRunsOnAGemLevelPayNoGemsEvenWithGemsTaken()
        {
            for (int region = 1; region <= 5; region++)
                foreach (int idx in GemIndexes)
                {
                    LevelDef l = Levels(region)[idx - 1];
                    int held = RewardCalculator.GemsInLevel(l);
                    foreach (int mask in new[] { 0, 1, 2, 4 })
                    {
                        var s = NewSvc();
                        OpenLevel(s, l);
                        int before = s.Data.Gems;
                        FailedRunPreview pv = s.PreviewFailedRun(l.Id, Out(false, mask, 0, held + 1));
                        Assert.AreEqual(0, pv.Gems, l.Id);
                        RewardResult r = s.ApplyFailedRun(l.Id, Out(false, mask, 0, held + 1));
                        Assert.AreEqual(0, r.TotalGems, l.Id + " mask " + mask);
                        Assert.AreEqual(0, r.HeroBonusCoins, l.Id + " no hero bonus without a clear");
                        Assert.AreEqual(before, s.Data.Gems);
                        Assert.IsFalse(s.IsLevelCleared(l.Id, 0));
                        // the first real completion afterwards still pays the fixed gems (and the gems it takes)
                        RewardResult w = s.ApplyRun(l.Id, Out(true, 7, 0, held));
                        Assert.AreEqual(GemLevels.FixedFirstClearGems(idx), w.RewardGems, l.Id);
                        Assert.AreEqual(held, w.PickupGems, l.Id);
                        Assert.IsTrue(w.FirstClearEver);
                    }
                }
        }

        [Test]
        public void GemsPayOncePerLevelWhateverOrderTheClearsComeIn()
        {
            for (int region = 1; region <= 5; region++)
                foreach (int idx in GemIndexes)
                {
                    LevelDef l = Levels(region)[idx - 1];
                    int held = RewardCalculator.GemsInLevel(l);
                    int fixedG = GemLevels.FixedFirstClearGems(idx);
                    // failed 3 stars first, then every other kind of run: nothing more
                    var s = NewSvc();
                    OpenLevel(s, l);
                    RewardResult first = s.ApplyFailedRun(l.Id, Out(false, 7, 0, held));
                    Assert.AreEqual(fixedG + held, first.TotalGems, l.Id);
                    int gems = s.Data.Gems;
                    for (int k = 0; k < KDone.Length; k++)
                    {
                        RewardResult again = PlayKind(s, l, k, 0, held);
                        Assert.AreEqual(0, again.TotalGems, l.Id + " " + KName(k) + " after the failed clear");
                        Assert.IsFalse(again.FirstClearEver);
                        Assert.IsFalse(again.FirstClear, "cleared in this setting already");
                    }
                    Assert.AreEqual(gems, s.Data.Gems);
                    // completed first, then failed clears: nothing more
                    var t = NewSvc();
                    OpenLevel(t, l);
                    Assert.AreEqual(fixedG + held, t.ApplyRun(l.Id, Out(true, 7, 0, held)).TotalGems);
                    int tg = t.Data.Gems;
                    Assert.AreEqual(0, t.ApplyFailedRun(l.Id, Out(false, 7, 0, held)).TotalGems, l.Id);
                    Assert.AreEqual(0, t.ApplyFailedRun(l.Id, Out(false, 3, 0, held)).TotalGems, l.Id);
                    Assert.AreEqual(tg, t.Data.Gems);
                }
        }

        [Test]
        public void ASecondSettingPaysCoinsButNoGemsAndNoHeroBonus()
        {
            LevelDef l = Levels(1)[4];
            var s = NewSvc();
            OpenLevel(s, l, 0);
            OpenLevel(s, l, 1);
            RewardResult a = s.ApplyFailedRun(l.Id, Out(false, 7, 0, 0));
            Assert.AreEqual(GemLevels.FixedFirstClearGems(5), a.RewardGems);
            Assert.AreEqual(75, a.HeroBonusCoins);
            int gems = s.Data.Gems;
            RewardResult b = s.ApplyRun(l.Id, Out(true, 7, 1, RewardCalculator.GemsInLevel(l)));
            Assert.IsTrue(b.FirstClear, "first clear in setting 1");
            Assert.IsFalse(b.FirstClearEver);
            Assert.AreEqual(0, b.TotalGems);
            Assert.AreEqual(0, b.HeroBonusCoins);
            Assert.Greater(b.PayoutCoins, 0, "coins are per setting");
            Assert.AreEqual(gems, s.Data.Gems);
        }

        [Test]
        public void HeroMilestoneBonusPaysOnceOnTheFirstClearOfLevels5To25AndOnlyThere()
        {
            for (int region = 1; region <= 5; region++)
            {
                List<LevelDef> ls = Levels(region);
                foreach (int idx in new[] { 4, 5, 6, 10, 15, 20, 24, 25 })
                {
                    LevelDef l = ls[idx - 1];
                    var s = NewSvc();
                    OpenLevel(s, l);
                    int coins = s.Data.Coins;
                    RewardResult r = s.ApplyFailedRun(l.Id, Out(false, 3));
                    bool milestone = idx % 5 == 0;
                    Assert.AreEqual(milestone ? CoinPayoutRules.HeroBonusCoins(0) : 0, r.HeroBonusCoins, l.Id);
                    Assert.AreEqual(coins + r.TotalCoins, s.Data.Coins, l.Id + " the wallet gets exactly the reported coins");
                    RewardResult again = s.ApplyFailedRun(l.Id, Out(false, 3));
                    Assert.AreEqual(0, again.HeroBonusCoins, l.Id + " once");
                    Assert.AreEqual(0, s.ApplyRun(l.Id, Out(true, 7)).HeroBonusCoins, l.Id + " not again on a completion");
                }
            }
        }

        [Test]
        public void HeroBonusOfEveryRarityPaysOnAFailedTwoStarClear()
        {
            string[] ids = { "momo", null, null, null, null };
            foreach (CharacterSpec c in CharacterDefs.All)
                if (c.Rarity != CharacterRarity.Common && ids[(int)c.Rarity] == null) ids[(int)c.Rarity] = c.Id;
            for (int rarity = 0; rarity <= 4; rarity++)
            {
                if (ids[rarity] == null) continue;
                LevelDef l = Levels(1)[4];
                var s = NewSvc();
                OpenLevel(s, l);
                int coins = s.Data.Coins, gems = s.Data.Gems;
                RewardResult r = s.ApplyFailedRun(l.Id, Out(false, 3, 0, 0, ids[rarity]));
                Assert.AreEqual(CoinPayoutRules.HeroBonusCoinsByRarity[rarity], r.HeroBonusCoins, "rarity " + rarity);
                int sure = CoinPayoutRules.HeroBonusGemsByRarity[rarity];
                Assert.That(r.HeroBonusGems, Is.EqualTo(sure).Or.EqualTo(sure + 1), "rarity " + rarity);
                Assert.AreEqual(coins + r.TotalCoins, s.Data.Coins);
                Assert.AreEqual(gems + r.TotalGems, s.Data.Gems);
                Assert.AreEqual(GemLevels.FixedFirstClearGems(5) + r.HeroBonusGems, r.TotalGems);
                // a zero or one star failed run never pays it
                var t = NewSvc();
                OpenLevel(t, l);
                RewardResult n = t.ApplyFailedRun(l.Id, Out(false, 1, 0, 0, ids[rarity]));
                Assert.AreEqual(0, n.HeroBonusCoins);
                Assert.AreEqual(0, n.HeroBonusGems);
            }
        }

        [Test]
        public void ALevelOneAndOtherNonGemLevelsPayNoGemsOnAnyClear()
        {
            for (int region = 1; region <= 5; region++)
            {
                List<LevelDef> ls = Levels(region);
                for (int i = 0; i < ls.Count; i++)
                {
                    if (ls[i].Index % 5 == 0) continue;
                    var s = NewSvc();
                    OpenLevel(s, ls[i]);
                    Assert.AreEqual(0, s.ApplyFailedRun(ls[i].Id, Out(false, 7, 0, 3)).TotalGems, ls[i].Id);
                    Assert.AreEqual(0, RewardCalculator.GemsInLevel(ls[i]), ls[i].Id);
                    Assert.AreEqual(0, RewardCalculator.MilestoneGemsOf(ls[i]), ls[i].Id);
                }
            }
        }

        // ================= every special level type, real levels from the content =================

        [Test]
        public void EverySpecialLevelOfEveryRegionFollowsTheSameClearRules()
        {
            var seen = new HashSet<SpecialLevelType>();
            int levelsChecked = 0;
            for (int region = 1; region <= 5; region++)
                foreach (LevelDef l in Levels(region))
                {
                    SpecialLevelType type = l.SpecialType;
                    if (type == SpecialLevelType.None) continue;
                    seen.Add(type);
                    levelsChecked++;
                    string tag = l.Id + " " + type;
                    List<LevelDef> ls = Levels(region);
                    LevelDef next = l.Index < ls.Count ? ls[l.Index] : null;

                    var s = NewSvc();
                    OpenLevel(s, l);
                    FailedRunPreview pv = s.PreviewFailedRun(l.Id, Out(false, 3));
                    Assert.IsTrue(pv.CountsAsClear, tag);
                    Assert.AreEqual(next == null ? null : next.Id, pv.UnlockedLevelId, tag);
                    s.ApplyFailedRun(l.Id, Out(false, 3));
                    Assert.IsTrue(s.IsLevelCleared(l.Id, 0), tag + " failed 2 stars = clear");
                    Assert.AreEqual(2, s.StarsOf(l.Id, 0), tag);
                    if (next != null) Assert.IsTrue(s.IsLevelUnlocked(next, 0), tag + " next level open");

                    var z = NewSvc();
                    OpenLevel(z, l);
                    z.ApplyFailedRun(l.Id, Out(false, 0));
                    Assert.IsFalse(z.IsLevelCleared(l.Id, 0), tag + " failed 0 stars = no clear");
                    z.ApplyFailedRun(l.Id, Out(false, 1));
                    Assert.IsFalse(z.IsLevelCleared(l.Id, 0), tag + " failed 1 star = no clear");
                    Assert.AreEqual(1, z.StarsOf(l.Id, 0), tag);
                    if (next != null) Assert.IsFalse(z.IsLevelUnlocked(next, 0), tag + " next level shut");

                    var w = NewSvc();
                    OpenLevel(w, l);
                    w.ApplyRun(l.Id, Out(true, 7));
                    Assert.IsTrue(w.IsLevelCleared(l.Id, 0), tag + " completed");
                    Assert.AreEqual(3, w.StarsOf(l.Id, 0), tag);
                    if (next != null) Assert.IsTrue(w.IsLevelUnlocked(next, 0), tag);
                }
            foreach (SpecialLevelType t in SpecialLevels.All) Assert.IsTrue(seen.Contains(t), "no real level of type " + t + " in regions 1 to 5");
            Assert.AreEqual(SpecialLevels.Count, SpecialLevels.All.Length);
            Assert.AreEqual(5 * 8, levelsChecked, "eight special levels in each of the five regions");
        }

        // ================= save round trip, old saves, cloud =================

        [Test]
        public void StarOnlyAndPerSettingArraysSurviveTheSaveFileAndReload()
        {
            var store = new MemorySaveStore();
            var s = NewSvc(store);
            List<LevelDef> ls = Levels(1);
            s.ApplyFailedRun(ls[0].Id, Out(false, 1, 0));       // star-only Relaxed
            s.ApplyFailedRun(ls[0].Id, Out(false, 4, 3));       // star-only Hard
            s.ApplyFailedRun(ls[0].Id, Out(false, 7, 2));       // clear Normal
            string json = JsonConvert.SerializeObject(s.Data.Levels[ls[0].Id]);
            StringAssert.Contains("\"starOnly\":9", json);
            StringAssert.Contains("\"starMaskByMode\":[1,0,7,4,0]", json);
            StringAssert.Contains("\"starsByMode\":[1,0,3,1,0]", json);
            StringAssert.Contains("\"clearsByMode\":[0,0,1,0,0]", json);

            var again = NewSvc(store);
            LevelProgress p = again.GetProgress(ls[0].Id);
            Assert.AreEqual(9, p.StarOnlyModes);
            Assert.AreEqual(1, again.StarsOf(ls[0].Id, 0));
            Assert.AreEqual(3, again.StarsOf(ls[0].Id, 2));
            Assert.AreEqual(1, again.StarsOf(ls[0].Id, 3));
            Assert.IsFalse(again.IsLevelCleared(ls[0].Id, 0), "still not cleared after the reload");
            Assert.IsFalse(again.IsLevelCleared(ls[0].Id, 3));
            Assert.IsTrue(again.IsLevelCleared(ls[0].Id, 2));
            Assert.IsFalse(again.IsLevelUnlocked(ls[1], 0));
            Assert.IsTrue(again.IsLevelUnlocked(ls[1], 2));
            Assert.AreEqual(1, again.GetProgress(ls[0].Id).TotalClears());

            // the real clear removes the flag in the file as well
            again.ApplyRun(ls[0].Id, Out(true, 1, 0));
            string json2 = JsonConvert.SerializeObject(again.Data.Levels[ls[0].Id]);
            StringAssert.Contains("\"starOnly\":8", json2);
            var third = NewSvc(store);
            Assert.IsTrue(third.IsLevelCleared(ls[0].Id, 0));
            Assert.IsFalse(third.IsLevelCleared(ls[0].Id, 3));
            third.ApplyRun(ls[0].Id, Out(true, 0, 3));
            Assert.IsFalse(JsonConvert.SerializeObject(third.Data.Levels[ls[0].Id]).Contains("starOnly"), "no flag left: the field is not written");
        }

        [Test]
        public void ASaveWithPerSettingStarsButNoStarOnlyFieldCountsStarsAsAClear()
        {
            // written by a build before 2026-12-19: stars needed a completed run, so a setting with stars counts as cleared
            var store = new MemorySaveStore();
            store.Save(JsonConvert.DeserializeObject<SaveData>(
                "{\"version\":3,\"levels\":{\"lvl_001_01\":{\"stars\":3,\"starMask\":7,\"bestScore\":50,\"clears\":0,"
                + "\"starsByMode\":[3,0,0,0,0],\"starMaskByMode\":[7,0,0,0,0],\"clearsByMode\":[0,0,0,0,0]}},\"unlockedRegions\":[]}"));
            var s = NewSvc(store);
            Assert.AreEqual(3, s.StarsOf("lvl_001_01", 0));
            Assert.IsTrue(s.IsLevelCleared("lvl_001_01", 0), "stars imply one clear");
            Assert.AreEqual(1, s.GetProgress("lvl_001_01").ClearsIn(0));
            Assert.IsFalse(s.IsLevelCleared("lvl_001_01", 1));
            Assert.IsTrue(s.IsLevelUnlocked(Levels(1)[1], 0));
            Assert.AreEqual(0, s.GetProgress("lvl_001_01").StarOnlyModes);
        }

        [Test]
        public void ASaveThatKeptOnlyTheStarCountsPerSettingIsRepairedToBitsAndAClear()
        {
            var store = new MemorySaveStore();
            store.Save(JsonConvert.DeserializeObject<SaveData>(
                "{\"version\":3,\"levels\":{\"lvl_001_01\":{\"starsByMode\":[2,0,3,0,0]}},\"unlockedRegions\":[]}"));
            var s = NewSvc(store);
            Assert.AreEqual(2, s.StarsOf("lvl_001_01", 0));
            Assert.AreEqual(3, s.StarsOf("lvl_001_01", 2));
            Assert.AreEqual(3, s.StarMaskOf("lvl_001_01", 0), "two stars = bits 1 and 2");
            Assert.AreEqual(7, s.StarMaskOf("lvl_001_01", 2));
            Assert.IsTrue(s.IsLevelCleared("lvl_001_01", 0));
            Assert.IsFalse(s.IsLevelCleared("lvl_001_01", 1));
        }

        [Test]
        public void ALegacyOnlyEntryWithoutPerSettingArraysHoldsNothing()
        {
            // SaveData.cs documents it: "An entry without the per-setting arrays holds no stars and no clears". The one-time migration to Relaxed was never kept in the code.
            var store = new MemorySaveStore();
            store.Save(JsonConvert.DeserializeObject<SaveData>(
                "{\"version\":3,\"levels\":{\"lvl_001_01\":{\"stars\":3,\"starMask\":7,\"bestScore\":50,\"clears\":2}},\"unlockedRegions\":[]}"));
            var s = NewSvc(store);
            Assert.AreEqual(0, s.StarsOf("lvl_001_01", 0));
            Assert.IsFalse(s.IsLevelCleared("lvl_001_01"));
            Assert.IsFalse(s.IsLevelUnlocked(Levels(1)[1], 0));
            Assert.AreEqual(0, s.TotalStars());
        }

        [Test]
        public void DamagedArraysAreRepairedOnLoad()
        {
            var p = new LevelProgress { ModeStars = new[] { 9, 9, 9, 9, 9 }, ModeStarMasks = new[] { 15, 8, 0, 0, 0 }, ModeClears = new[] { -3, 0, 2, 0, 0 } };
            p.Normalize();
            Assert.AreEqual(7, p.MaskIn(0), "bits above 3 are cut");
            Assert.AreEqual(3, p.StarsIn(0));
            Assert.AreEqual(0, p.MaskIn(1));
            Assert.AreEqual(1, p.ClearsIn(0), "a negative clear count is repaired and the stars imply one");
            Assert.AreEqual(2, p.ClearsIn(2));
            Assert.AreEqual(0, p.ClearsIn(1));
            var shortArrays = new LevelProgress { ModeStarMasks = new[] { 1, 2 }, ModeClears = new[] { 1 }, ModeStars = new[] { 1, 1 } };
            shortArrays.Normalize();
            Assert.AreEqual(5, shortArrays.ModeClears.Length);
            Assert.AreEqual(5, shortArrays.ModeStarMasks.Length);
            Assert.AreEqual(2, shortArrays.MaskIn(1));
            Assert.AreEqual(0, shortArrays.MaskIn(4));
            Assert.AreEqual(0, new LevelProgress().MaskIn(7), "an invalid mode reads as empty");
            Assert.AreEqual(0, new LevelProgress().ClearsIn(-1));
        }

        [Test]
        public void TheCloudEnvelopeCarriesStarsStarOnlyAndAdoptsCleanly()
        {
            var s = NewSvc();
            List<LevelDef> ls = Levels(1);
            s.ApplyFailedRun(ls[0].Id, Out(false, 1, 0));
            s.ApplyRun(ls[0].Id, Out(true, 3, 1));
            s.ApplyFailedRun(ls[1].Id, Out(false, 5, 1));
            byte[] bytes = SaveSync.Serialize(s.Data);
            SaveEnvelope env = SaveSync.TryDeserialize(bytes);
            Assert.IsNotNull(env);
            Assert.IsTrue(SaveSync.IsReadable(env));
            LevelProgress p = env.Data.Levels[ls[0].Id];
            Assert.AreEqual(1, p.MaskIn(0));
            Assert.AreEqual(3, p.MaskIn(1));
            Assert.AreEqual(1, p.StarOnlyModes);
            Assert.AreEqual(1, p.ClearsIn(1));
            Assert.AreEqual(0, p.ClearsIn(0));
            Assert.AreEqual(2, env.Summary.LevelsCleared, "levels 1 (setting 1) and 2 (setting 1); the star-only setting 0 does not count");
            Assert.AreEqual(SaveSync.Fingerprint(s.Data), SaveSync.Fingerprint(env.Data));

            var store = new MemorySaveStore();
            store.Save(env.Data);
            var adopted = NewSvc(store);
            Assert.IsFalse(adopted.IsLevelCleared(ls[0].Id, 0));
            Assert.IsTrue(adopted.IsLevelCleared(ls[0].Id, 1));
            Assert.AreEqual(1, adopted.StarsOf(ls[0].Id, 0));
            Assert.AreEqual(2, adopted.StarsOf(ls[0].Id, 1));
            Assert.AreEqual(2, adopted.StarsOf(ls[1].Id, 1));
            Assert.AreEqual(s.TotalStars(), adopted.TotalStars());
            Assert.AreEqual(1, adopted.GetProgress(ls[0].Id).StarOnlyModes);
        }

        [Test]
        public void TheSaveFingerprintChangesWithEveryNewStarAndOnlyThen()
        {
            var s = NewSvc();
            List<LevelDef> ls = Levels(1);
            string f0 = SaveSync.Fingerprint(s.Data);
            s.ApplyFailedRun(ls[0].Id, Out(false, 1));
            string f1 = SaveSync.Fingerprint(s.Data);
            Assert.AreNotEqual(f0, f1, "first star");
            s.ApplyFailedRun(ls[0].Id, Out(false, 1));
            Assert.AreEqual(f1, SaveSync.Fingerprint(s.Data), "the same star again changes nothing");
            s.ApplyFailedRun(ls[0].Id, Out(false, 3));
            string f2 = SaveSync.Fingerprint(s.Data);
            Assert.AreNotEqual(f1, f2, "second star");
            s.ApplyFailedRun(ls[0].Id, Out(false, 3, 2));
            string f3 = SaveSync.Fingerprint(s.Data);
            Assert.AreNotEqual(f2, f3, "the same stars in another setting are new stars");
            s.ApplyFailedRun(ls[0].Id, Out(false, 7, 2));
            Assert.AreNotEqual(f3, SaveSync.Fingerprint(s.Data), "third star in setting 2");
        }
    }
}
