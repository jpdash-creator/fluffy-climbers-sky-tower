using System.Collections;
using System.Reflection;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// The flow matrix of a failed LEVEL run (owner 2026-12-19): paid once, on leaving the pop-up, through every exit (Retry, Home, back key, next attempt, scene destroy, app quit),
    /// for stars 0..3 x floors, every special type, regions 1 to 5, a revive in between, the 10-a-day limit, and Endless / Time Attack unaffected.
    /// The expected percents are written out from the owner's table; the payout formula is CoinPayoutRules.
    /// </summary>
    public class FailedLevelFlowMatrixTests
    {
        bool savedUnlockAll;

        [SetUp]
        public void SetUp()
        {
            savedUnlockAll = ProgressService.TestUnlockAll;
            GameSession.InitForTests(new MemorySaveStore());
            GameSettings.ReducedMotion = true;
            ProgressService.TestUnlockAll = true;   // levels of any region and number are open (the rules under test do not depend on the path)
            FailedLevelSettlement.Discard();
        }

        [TearDown]
        public void TearDown()
        {
            // a run left on a pop-up settles when its scene is destroyed (RunController.OnDestroy): do it now, into THIS test's save, so it cannot leak into the next test's fresh save
            var rc = Rc();
            if (rc != null) { rc.SettleFailedLevel(); rc.SettleEndlessRun(); }
            FailedLevelSettlement.Discard();
            GameSettings.ReducedMotion = false;
            ProgressService.TestUnlockAll = savedUnlockAll;
        }

        // ---------------- helpers ----------------

        static IEnumerator LoadRun(string levelId)
        {
            GameSession.CurrentLevelId = levelId;
            SceneManager.LoadScene("Run");
            yield return null;
            yield return null;
        }

        static int MaskOf(int stars) { return stars <= 0 ? 0 : stars == 1 ? 1 : stars == 2 ? 3 : 7; }

        /// <summary>The run climbed <paramref name="floors"/> rows and took <paramref name="stars"/> star pickups, then falls out of the bottom.</summary>
        static IEnumerator Fall(RunController rc, int floors, int stars)
        {
            rc.Session.State.StarMask = MaskOf(stars);
            rc.Session.State.Coins = 0;
            rc.Session.State.Row = floors;
            rc.Session.State.Grounded = false;
            rc.Session.State.Y = Fx.FromInt(-200);
            for (int f = 0; f < 120 && !rc.Session.Over; f++) yield return null;
            for (int f = 0; f < 5; f++) yield return null;
            Assert.IsTrue(rc.Session.Over && !rc.Session.GoalReached, "the run ended in a fall");
        }

        static int ExpectedPercent(int stars, int floors, bool clearedBefore)
        {
            if (stars == 0) return floors < 5 ? 0 : floors <= 10 ? 15 : 25;
            if (clearedBefore) return 25;
            return stars == 1 ? 25 : stars == 2 ? 50 : 75;
        }

        static int ExpectedCoins(RunController rc, int stars, int floors, bool clearedBefore)
        {
            RegionDef region = GameSession.Repo.GetRegion(rc.Session.Level.Region);
            int full = CoinPayoutRules.Payout(stars, 0, region.CoinFactor, false, rc.Session.Mode);
            return CoinPayoutRules.RoundToTen((long)full * ExpectedPercent(stars, floors, clearedBefore) / 100);
        }

        static RunController Rc() { return Object.FindFirstObjectByType<RunController>(); }

        static string LevelOfType(SpecialLevelType type, int regionIndex)
        {
            foreach (string id in GameSession.Repo.GetRegionByIndex(regionIndex).Levels)
                if (GameSession.Repo.GetLevel(id).SpecialType == type) return id;
            return null;
        }

        static string RegularLevel(int regionIndex)
        {
            foreach (string id in GameSession.Repo.GetRegionByIndex(regionIndex).Levels)
            {
                LevelDef l = GameSession.Repo.GetLevel(id);
                if (l.SpecialType == SpecialLevelType.None && l.Index != 5 && l.Index != 10 && l.Index != 15 && l.Index != 20 && l.Index != 25 && l.Index > 1) return id;   // not a gem level: no hero bonus in the expected coins
            }
            return null;
        }

        static string CoinNote()
        {
            GameObject go = GameObject.Find(RunHud.CoinNoteName);
            return go == null ? null : go.GetComponent<Text>().text;
        }

        static void CallPrivate(object target, string method)
        {
            MethodInfo mi = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(mi, method + " exists");
            mi.Invoke(target, null);
        }

        /// <summary>One fall and one leave, with the checks every case shares. Returns the paid coins.</summary>
        static IEnumerator FallAndSettle(string levelId, int stars, int floors, bool clearedBefore, System.Action<int> paid)
        {
            yield return LoadRun(levelId);
            var rc = Rc();
            rc.Hud.SkipIntro();
            int mode = rc.Session.Mode;
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, floors, stars);
            Assert.AreEqual(coins, GameSession.Progress.Coins, levelId + ": nothing is paid at the fall");
            Assert.IsTrue(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), levelId + ": kept on the device until the player leaves");
            rc.SettleFailedLevel();
            int delta = GameSession.Progress.Coins - coins;
            Assert.AreEqual(ExpectedCoins(rc, stars, floors, clearedBefore), delta, levelId + " stars " + stars + " floors " + floors);
            Assert.AreEqual(stars, GameSession.Progress.StarsOf(levelId, mode), levelId + ": stars saved");
            Assert.AreEqual(stars >= 2 || clearedBefore, GameSession.Progress.IsLevelCleared(levelId, mode), levelId + ": clear");
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), levelId + ": stash forgotten");
            rc.SettleFailedLevel();
            Assert.AreEqual(coins + delta, GameSession.Progress.Coins, levelId + ": a second settle pays nothing");
            if (paid != null) paid(delta);
        }

        // ---------------- stars x floors on the first level ----------------

        [UnityTest]
        public IEnumerator FallingWithZeroToThreeStarsAtThreeAndTwelveFloorsPaysTheTableOnceOnLeaving()
        {
            foreach (int floors in new[] { 3, 12 })
                for (int stars = 0; stars <= 3; stars++)
                {
                    GameSession.InitForTests(new MemorySaveStore());
                    yield return FallAndSettle("lvl_001_01", stars, floors, false, null);
                }
        }

        [UnityTest]
        public IEnumerator FloorBoundariesForAZeroStarFallAreFourFiveTenAndEleven()
        {
            int[] floors = { 4, 5, 10, 11 };
            int[] expectedPct = { 0, 15, 15, 25 };
            for (int i = 0; i < floors.Length; i++)
            {
                GameSession.InitForTests(new MemorySaveStore());
                yield return FallAndSettle("lvl_001_01", 0, floors[i], false, delta =>
                {
                    Assert.AreEqual(expectedPct[i] == 0, delta == 0);
                });
            }
        }

        [UnityTest]
        public IEnumerator ASecondFailureOnAClearedLevelPaysTwentyFivePercentAndNoNewStars()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            yield return Fall(rc, 12, 3);
            rc.SettleFailedLevel();
            Assert.IsTrue(GameSession.Progress.IsLevelCleared("lvl_001_01", rc.Session.Mode));
            rc.StartRun("lvl_001_01");
            yield return null;
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 3);
            rc.SettleFailedLevel();
            Assert.AreEqual(ExpectedCoins(rc, 3, 12, true), GameSession.Progress.Coins - coins);
            Assert.AreEqual(3, GameSession.Progress.StarsOf("lvl_001_01", rc.Session.Mode));
        }

        // ---------------- every way of leaving ----------------

        [UnityTest]
        public IEnumerator LeavingThroughRetryPaysOnceAndTheNewAttemptStartsClean()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 2);
            rc.Hud.OnRetry();
            yield return null;
            int paid = GameSession.Progress.Coins - coins;
            Assert.AreEqual(ExpectedCoins(rc, 2, 12, false), paid);
            Assert.IsFalse(rc.Session.Over, "a new attempt runs");
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
            rc.SettleFailedLevel();
            Assert.AreEqual(coins + paid, GameSession.Progress.Coins);
        }

        [UnityTest]
        public IEnumerator LeavingThroughHomePaysOnce()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 3);
            int expected = ExpectedCoins(rc, 3, 12, false);
            rc.Hud.OnMenu();
            for (int f = 0; f < 10; f++) yield return null;
            Assert.AreEqual(coins + expected, GameSession.Progress.Coins, "paid exactly once by Home (and not again when the run scene is destroyed)");
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }

        [UnityTest]
        public IEnumerator LeavingThroughTheBackKeyPaysOnce()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 3);
            int expected = ExpectedCoins(rc, 3, 12, false);
            Assert.IsTrue(rc.Back(), "back on the failed pop-up leaves it");
            for (int f = 0; f < 10; f++) yield return null;
            Assert.AreEqual(coins + expected, GameSession.Progress.Coins);
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }

        [UnityTest]
        public IEnumerator TheAppQuitPathPaysOnceAndTheSceneDestroyAfterwardsPaysNothingMore()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 3);
            int expected = ExpectedCoins(rc, 3, 12, false);
            CallPrivate(rc, "OnApplicationQuit");
            Assert.AreEqual(coins + expected, GameSession.Progress.Coins);
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
            CallPrivate(rc, "OnApplicationQuit");
            Assert.AreEqual(coins + expected, GameSession.Progress.Coins, "quit twice pays once");
            SceneManager.LoadScene("Meta");
            for (int f = 0; f < 5; f++) yield return null;
            Assert.AreEqual(coins + expected, GameSession.Progress.Coins, "destroy after quit pays nothing more");
        }

        [UnityTest]
        public IEnumerator DestroyingTheRunSceneSettlesTheFailedAttempt()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 3);
            int expected = ExpectedCoins(rc, 3, 12, false);
            SceneManager.LoadScene("Meta");
            for (int f = 0; f < 5; f++) yield return null;
            Assert.AreEqual(coins + expected, GameSession.Progress.Coins);
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }

        [UnityTest]
        public IEnumerator RetryTwiceInARowPaysTheFirstAttemptOnceAndTheSecondNever()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 2);
            int expected = ExpectedCoins(rc, 2, 12, false);
            rc.StartRun("lvl_001_01");
            rc.StartRun("lvl_001_01");
            Assert.AreEqual(coins + expected, GameSession.Progress.Coins, "two quick retries: the failed attempt is paid once");
            yield return null;
            rc.SettleFailedLevel();
            Assert.AreEqual(coins + expected, GameSession.Progress.Coins);
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }

        [UnityTest]
        public IEnumerator TheShopOpensInsideTheRunAndDoesNotSettle()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 3);
            CallPrivate(rc.Hud, "OpenShop");
            yield return null;
            Assert.AreEqual(coins, GameSession.Progress.Coins, "not paid while the shop is open");
            Assert.IsTrue(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), "still pending");
            rc.SettleFailedLevel();
            Assert.Greater(GameSession.Progress.Coins, coins);
        }

        // ---------------- revive ----------------

        [UnityTest]
        public IEnumerator ReviveThenFailAgainSettlesOnceWithTheFinalStars()
        {
            GameSession.Progress.AddGems(500);
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 1);
            rc.Hud.OnRevive();
            Assert.IsFalse(rc.Session.Over);
            Assert.AreEqual(coins, GameSession.Progress.Coins, "the revive pays nothing");
            rc.Resume();
            yield return Fall(rc, 15, 3);   // two more stars after the revive
            Assert.AreEqual(coins, GameSession.Progress.Coins, "the second fall is not paid before leaving either");
            rc.SettleFailedLevel();
            Assert.AreEqual(coins + ExpectedCoins(rc, 3, 15, false), GameSession.Progress.Coins, "one payout at the final 3 stars");
            Assert.AreEqual(3, GameSession.Progress.StarsOf("lvl_001_01", rc.Session.Mode));
            rc.SettleFailedLevel();
            Assert.AreEqual(coins + ExpectedCoins(rc, 3, 15, false), GameSession.Progress.Coins);
        }

        [UnityTest]
        public IEnumerator LeavingFromThePausePopupAfterARevivePaysTheWholeRunSoFar()
        {
            GameSession.Progress.AddGems(500);
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 0);
            rc.Hud.OnRevive();
            rc.Session.State.StarMask = MaskOf(2);   // two stars taken after the revive
            rc.Session.State.Row = 14;
            rc.SettleFailedLevel();
            Assert.AreEqual(coins + ExpectedCoins(rc, 2, 14, false), GameSession.Progress.Coins);
            Assert.AreEqual(2, GameSession.Progress.StarsOf("lvl_001_01", rc.Session.Mode));
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }

        [UnityTest]
        public IEnumerator ReviveThenCompleteKeepsTheStashOutAndPaysOnlyTheReward()
        {
            GameSession.Progress.AddGems(500);
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            yield return Fall(rc, 12, 3);
            int coins = GameSession.Progress.Coins;
            rc.Hud.OnRevive();
            rc.Resume();
            rc.Session.State.Row = rc.Session.Spec.TargetRow();
            for (int f = 0; f < 120 && !rc.Session.GoalReached; f++) { rc.Session.Step(0); yield return null; }
            Assert.IsTrue(rc.Session.GoalReached);
            for (int f = 0; f < 10; f++) yield return null;
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
            Assert.AreEqual(coins + rc.LastReward.TotalCoins, GameSession.Progress.Coins);
            rc.SettleFailedLevel();
            Assert.AreEqual(coins + rc.LastReward.TotalCoins, GameSession.Progress.Coins, "leaving afterwards pays no failure on top");
        }

        // ---------------- every special type, several regions ----------------

        IEnumerator SpecialType(SpecialLevelType type)
        {
            int[] regions = { 1, 2, 3, 5 };
            int[] stars = { 3, 2, 0, 1 };
            for (int i = 0; i < regions.Length; i++)
            {
                GameSession.InitForTests(new MemorySaveStore());
                string id = LevelOfType(type, regions[i]);
                Assert.IsNotNull(id, "region " + regions[i] + " has a " + SpecialLevels.Name(type) + " level");
                yield return FallAndSettle(id, stars[i], 12, false, null);
            }
        }

        [UnityTest] public IEnumerator NoWallTouchLevelsFailUnderTheSameRules() { return SpecialType(SpecialLevelType.NoWallTouch); }
        [UnityTest] public IEnumerator NoPowerUpsLevelsFailUnderTheSameRules() { return SpecialType(SpecialLevelType.NoPowerUps); }
        [UnityTest] public IEnumerator OneLifeLevelsFailUnderTheSameRules() { return SpecialType(SpecialLevelType.OneLife); }
        [UnityTest] public IEnumerator KeepMovingLevelsFailUnderTheSameRules() { return SpecialType(SpecialLevelType.KeepMoving); }
        [UnityTest] public IEnumerator SkyHoopsLevelsFailUnderTheSameRules() { return SpecialType(SpecialLevelType.SkyHoops); }
        [UnityTest] public IEnumerator SprintAndRestLevelsFailUnderTheSameRules() { return SpecialType(SpecialLevelType.SprintRest); }
        [UnityTest] public IEnumerator RivalRaceLevelsFailUnderTheSameRules() { return SpecialType(SpecialLevelType.RivalRace); }

        [UnityTest]
        public IEnumerator RegularLevelsOfRegionsTwoAndFiveFailUnderTheSameRules()
        {
            foreach (int region in new[] { 2, 5 })
                for (int stars = 0; stars <= 3; stars++)
                {
                    GameSession.InitForTests(new MemorySaveStore());
                    yield return FallAndSettle(RegularLevel(region), stars, 12, false, null);
                }
        }

        [UnityTest]
        public IEnumerator AFailedTwoStarRunOnTheLastLevelOfARegionOpensTheNextRegionWhenTheRestIsCleared()
        {
            ProgressService.TestUnlockAll = false;
            RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
            for (int i = 0; i < r1.Levels.Count - 1; i++)
            {
                var cleared = new LevelProgress();
                cleared.AddClear(0, 1);   // cleared in Relaxed (TestSave lives in the EditMode assembly)
                GameSession.Progress.Data.Levels[r1.Levels[i]] = cleared;
            }
            string last = r1.Levels[r1.Levels.Count - 1];
            yield return LoadRun(last);
            var rc = Rc();
            rc.Hud.SkipIntro();
            yield return Fall(rc, 12, 2);
            rc.SettleFailedLevel();
            Assert.IsTrue(GameSession.Progress.IsRegionUnlocked(GameSession.Repo.GetRegionByIndex(2)));
        }

        // ---------------- the pop-up text of a real fall ----------------

        [UnityTest]
        public IEnumerator ThePopupNamesWhatIsPaidTheStarsAndTheClearLine()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            yield return Fall(rc, 12, 2);
            string note = CoinNote();
            Assert.IsNotNull(note);
            StringAssert.Contains("Paid when you leave: +" + ExpectedCoins(rc, 2, 12, false) + " coins (50%)", note);
            StringAssert.Contains("Level cleared! +2 new stars saved", note);
        }

        [UnityTest]
        public IEnumerator ThePopupOfAShortZeroStarRunExplainsTheFiveFloorRule()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            yield return Fall(rc, 3, 0);
            string note = CoinNote();
            Assert.IsNotNull(note);
            StringAssert.Contains("Climb at least 5 floors to earn coins", note);
            StringAssert.DoesNotContain("Paid when you leave", note);
        }

        [UnityTest]
        public IEnumerator ThePopupOfAMidZeroStarRunShowsFifteenPercent()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            yield return Fall(rc, 7, 0);
            StringAssert.Contains("(15%)", CoinNote());
        }

        [UnityTest]
        public IEnumerator TheEleventhPaidRunOnTheSameLevelShowsTheLimitAndPaysNothing()
        {
            var done = new RunOutcome { Completed = false, StarMask = 0, Score = 10, Floors = 12, Mode = 0, HeroId = "", Region = 1 };
            for (int i = 0; i < 10; i++) GameSession.Progress.ApplyFailedRun("lvl_001_01", done);
            Assert.IsTrue(GameSession.Progress.PayLimitReached("lvl_001_01", 0));
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 12, 2);
            StringAssert.Contains(RunHud.DailyLimitNote, CoinNote());
            rc.SettleFailedLevel();
            Assert.AreEqual(coins, GameSession.Progress.Coins, "no coins after the 10th paid run");
            Assert.AreEqual(2, GameSession.Progress.StarsOf("lvl_001_01", rc.Session.Mode), "stars still count");
            Assert.IsTrue(GameSession.Progress.IsLevelCleared("lvl_001_01", rc.Session.Mode), "and so does the clear");
        }

        // ---------------- Endless and Time Attack are unaffected ----------------

        [UnityTest]
        public IEnumerator EndlessGameOverUsesItsOwnSettlementAndLeavesNoFailedLevelStash()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.StartEndlessRun(GameSession.Repo.GetRegionByIndex(1).Id);
            yield return null;
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 60, 0);
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), "no failed-level stash for Endless");
            Assert.IsTrue(PlayerPrefs.HasKey(EndlessSettlement.PrefKey), "Endless keeps its own");
            Assert.AreEqual(coins, GameSession.Progress.Coins, "not paid before leaving");
            rc.SettleFailedLevel();
            Assert.AreEqual(coins, GameSession.Progress.Coins, "the level settlement does nothing for Endless");
            rc.SettleEndlessRun();
            Assert.Greater(GameSession.Progress.Coins, coins, "Endless pays as before");
            Assert.IsNull(GameSession.Progress.GetProgress("lvl_001_01"), "no level progress from Endless");
        }

        [UnityTest]
        public IEnumerator TimeAttackGameOverUsesItsOwnSettlementAndLeavesNoFailedLevelStash()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.StartTimeAttackRun(GameSession.Repo.GetRegionByIndex(1).Id);
            yield return null;
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 60, 0);
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
            rc.SettleFailedLevel();
            Assert.AreEqual(coins, GameSession.Progress.Coins);
            rc.SettleEndlessRun();
            Assert.GreaterOrEqual(GameSession.Progress.Coins, coins);
            Assert.IsNull(GameSession.Progress.GetProgress("lvl_001_01"));
        }

        // ---------------- the stash survives a restart ----------------

        [UnityTest]
        public IEnumerator TheStashOfAFallSurvivesARestartAndIsPaidOnceByTheNextStart()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Rc();
            rc.Hud.SkipIntro();
            yield return Fall(rc, 12, 3);
            int expected = ExpectedCoins(rc, 3, 12, false);
            // the app is killed here: a new process starts with a fresh save service on the same device storage
            var restarted = new ProgressService(GameSession.Repo, new MemorySaveStore(), 5);
            int coins = restarted.Coins;
            Assert.IsTrue(FailedLevelSettlement.Recover(restarted));
            Assert.AreEqual(coins + expected, restarted.Coins);
            Assert.AreEqual(3, restarted.StarsOf("lvl_001_01", 0));
            Assert.IsFalse(FailedLevelSettlement.Recover(restarted), "once");
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }
    }
}
