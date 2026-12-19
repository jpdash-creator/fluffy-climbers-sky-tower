using System.Collections;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FluffyClimbers.Tests
{
    /// <summary>Owner 2026-12-19: a failed level run is paid once, when the player leaves the pop-up; a revive that ends in a clear pays only the clear.</summary>
    public class FailedLevelRunTests
    {
        [SetUp]
        public void SetUp()
        {
            GameSession.InitForTests(new MemorySaveStore());
            GameSettings.ReducedMotion = true;   // no warp wait before the results
            FailedLevelSettlement.Discard();
        }

        [TearDown]
        public void TearDown() { FailedLevelSettlement.Discard(); GameSettings.ReducedMotion = false; }

        static IEnumerator LoadRun(string levelId)
        {
            GameSession.CurrentLevelId = levelId;
            SceneManager.LoadScene("Run");
            yield return null;
            yield return null;
        }

        /// <summary>The run climbed <paramref name="floors"/> rows, then falls (0 stars: under 5 floors pays nothing, 5 to 10 pays 15 percent, 11+ pays 25 percent).</summary>
        static IEnumerator Fall(RunController rc, int floors = 12)
        {
            rc.Session.State.Row = floors;
            rc.Session.State.Grounded = false;
            rc.Session.State.Y = Fx.FromInt(-200);
            for (int f = 0; f < 120 && !rc.Session.Over; f++) yield return null;
            for (int f = 0; f < 5; f++) yield return null;
            Assert.IsTrue(rc.Session.Over && !rc.Session.GoalReached);
        }

        [UnityTest]
        public IEnumerator AFailedLevelRunIsNotPaidAtTheFallAndPaidOnceOnLeaving()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc);
            Assert.AreEqual(coins, GameSession.Progress.Coins, "not paid while a revive is still possible");
            Assert.IsTrue(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), "kept on the device meanwhile");
            rc.SettleFailedLevel();
            int paid = GameSession.Progress.Coins;
            Assert.Greater(paid, coins);
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
            rc.SettleFailedLevel();
            rc.StartRun("lvl_001_01");   // Retry: the new attempt settles the previous one first, which is already done
            Assert.AreEqual(paid, GameSession.Progress.Coins, "exactly once");
        }

        [UnityTest]
        public IEnumerator AFallUnderFiveFloorsWithNoStarsPaysNothingAndIsNoPaidRun()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc, 3);
            Assert.IsTrue(FailedLevelSettlement.Preview(GameSession.Progress, "lvl_001_01", rc.Session.BuildOutcome()).TooShortForCoins);
            rc.SettleFailedLevel();
            Assert.AreEqual(coins, GameSession.Progress.Coins, "too short: no coins");
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }

        [UnityTest]
        public IEnumerator RetryWithoutLeavingSettlesThePreviousAttemptOnce()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            int coins = GameSession.Progress.Coins;
            yield return Fall(rc);
            rc.StartRun("lvl_001_01");
            int paid = GameSession.Progress.Coins;
            Assert.Greater(paid, coins);
            rc.SettleFailedLevel();
            Assert.AreEqual(paid, GameSession.Progress.Coins);
        }

        [UnityTest]
        public IEnumerator ReviveThenCompletePaysOnlyTheCompletedReward()
        {
            GameSession.Progress.AddGems(500);
            yield return LoadRun("lvl_001_01");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            yield return Fall(rc);
            int coins = GameSession.Progress.Coins;
            rc.Hud.OnRevive();   // gem revive: the run goes on, nothing is paid for the fall
            Assert.AreEqual(coins, GameSession.Progress.Coins);
            Assert.IsFalse(rc.Session.Over);
            rc.Resume();
            rc.Session.State.Row = rc.Session.Spec.TargetRow();
            for (int f = 0; f < 120 && !rc.Session.GoalReached; f++) { rc.Session.Step(0); yield return null; }
            Assert.IsTrue(rc.Session.GoalReached);
            for (int f = 0; f < 10; f++) yield return null;
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), "the pending failure is dropped");
            int afterClear = GameSession.Progress.Coins;
            Assert.AreEqual(coins + rc.LastReward.TotalCoins, afterClear, "only the completed reward");
            rc.SettleFailedLevel();
            Assert.AreEqual(afterClear, GameSession.Progress.Coins);
        }
    }
}
