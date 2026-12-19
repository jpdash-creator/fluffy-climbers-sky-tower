using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>Owner 2026-12-19: a failed level run is paid ONCE (coins, stars, clear); the pending attempt survives an app kill; the pop-up note carries the numbers.</summary>
    public class FailedLevelSettlementTests
    {
        static RunOutcome FailedAt(int floors) { var o = Failed(0); o.Floors = floors; return o; }

        [Test]
        public void ZeroStarsUnderFiveFloorsPaysNothingAndIsNoPaidRun()
        {
            var progress = TestSave.Service(repo);
            int coins = progress.Coins;
            Assert.IsTrue(FailedLevelSettlement.Preview(progress, "lvl_001_01", FailedAt(3)).TooShortForCoins);
            for (int i = 0; i < 12; i++) FailedLevelSettlement.Settle(progress, new PendingFailedLevel { LevelId = "lvl_001_01", Outcome = FailedAt(3) });
            Assert.AreEqual(coins, progress.Coins, "short falls pay nothing");
            Assert.IsFalse(progress.PayLimitReached("lvl_001_01", 0), "and never use up the 10 paid runs");
            FailedRunInfo ok = FailedLevelSettlement.Preview(progress, "lvl_001_01", FailedAt(12));
            Assert.IsFalse(ok.TooShortForCoins);
            Assert.Greater(ok.Coins, 0);
        }

        [Test]
        public void ZeroStarsPercentFollowsTheFloors()
        {
            var progress = TestSave.Service(repo);
            Assert.AreEqual(15, FailedLevelSettlement.Preview(progress, "lvl_001_01", FailedAt(7)).Percent, "5 to 10 floors: 15 percent");
            Assert.AreEqual(25, FailedLevelSettlement.Preview(progress, "lvl_001_01", FailedAt(11)).Percent, "11+ floors: 25 percent");
        }

        [Test]
        public void TheShortRunNoteReplacesTheCoinLine()
        {
            string t = FailedLevelSettlement.NoteText(new FailedRunInfo { Valid = true, Coins = 0, Percent = 25, TooShortForCoins = true });
            StringAssert.Contains("Climb at least 5 floors to earn coins. Stars and crown still count.", t);
            StringAssert.DoesNotContain("coins (", t);
            StringAssert.Contains("+15 coins (15%)", FailedLevelSettlement.NoteText(new FailedRunInfo { Valid = true, Coins = 15, Percent = 15 }));
        }

        [Test]
        public void AZeroStarFailedRunNowPaysAndThePreviewCarriesThePercent()
        {
            var progress = TestSave.Service(repo);
            int coins = progress.Coins;
            FailedRunInfo shown = FailedLevelSettlement.Preview(progress, "lvl_001_01", FailedAt(12));
            Assert.IsTrue(shown.Valid);
            Assert.Greater(shown.Coins, 0, "0 stars over 10 floors still pays (25 percent)");
            Assert.AreEqual(25, shown.Percent);
            FailedLevelSettlement.Settle(progress, new PendingFailedLevel { LevelId = "lvl_001_01", Outcome = FailedAt(12) });
            Assert.AreEqual(coins + shown.Coins, progress.Coins);
        }

        ContentRepository repo;
        string saved;

        [SetUp]
        public void SetUp()
        {
            repo = ContentRepository.LoadFromResources();
            saved = PlayerPrefs.GetString(FailedLevelSettlement.PrefKey, null);
            FailedLevelSettlement.Discard();
        }

        [TearDown]
        public void TearDown()
        {
            FailedLevelSettlement.Discard();
            if (!string.IsNullOrEmpty(saved)) PlayerPrefs.SetString(FailedLevelSettlement.PrefKey, saved);
        }

        static RunOutcome Failed(int starMask) { return new RunOutcome { Completed = false, StarMask = starMask, Score = 40, Floors = 9, Mode = 0, HeroId = "", Region = 1 }; }

        [Test]
        public void ThePreviewShowsWhatTheSettlementPaysAndChangesNothing()
        {
            var progress = TestSave.Service(repo);
            int coins = progress.Coins;
            FailedRunInfo shown = FailedLevelSettlement.Preview(progress, "lvl_001_01", Failed(3));
            Assert.IsTrue(shown.Valid);
            Assert.Greater(shown.Coins, 0);
            Assert.AreEqual(coins, progress.Coins, "the preview pays nothing");
            FailedLevelSettlement.Settle(progress, new PendingFailedLevel { LevelId = "lvl_001_01", Outcome = Failed(3) });
            Assert.AreEqual(coins + shown.Coins, progress.Coins);
        }

        [Test]
        public void AnAttemptTheAppWasClosedOnIsSettledOnceAtTheNextStart()
        {
            var progress = TestSave.Service(repo);
            int coins = progress.Coins;
            FailedLevelSettlement.Stash(new PendingFailedLevel { LevelId = "lvl_001_01", Outcome = Failed(3) });               Assert.IsTrue(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
            Assert.IsTrue(FailedLevelSettlement.Recover(progress));
            Assert.Greater(progress.Coins, coins);
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), "forgotten once settled");
            int after = progress.Coins;
            Assert.IsFalse(FailedLevelSettlement.Recover(progress), "a second start finds nothing");
            Assert.AreEqual(after, progress.Coins);
        }

        [Test]
        public void ADamagedStashNeverBlocksTheStart()
        {
            PlayerPrefs.SetString(FailedLevelSettlement.PrefKey, "{not json");
            Assert.IsFalse(FailedLevelSettlement.Recover(TestSave.Service(repo)));
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }

        [Test]
        public void ThePopupNoteNamesCoinsPercentStarsAndTheClear()
        {
            string clear = FailedLevelSettlement.NoteText(new FailedRunInfo { Valid = true, Coins = 60, Percent = 75, StarsGained = 2, CountsAsClear = true });
            StringAssert.Contains("+60 coins (75%)", clear);
            StringAssert.Contains("Level cleared!", clear);
            StringAssert.Contains("+2 new stars saved", clear);
            string no = FailedLevelSettlement.NoteText(new FailedRunInfo { Valid = true, Coins = 60, Percent = 75, StarsGained = 1, CountsAsClear = false });
            StringAssert.DoesNotContain("Level cleared", no);
            StringAssert.Contains("+1 new star saved", no);
            string limit = FailedLevelSettlement.NoteText(new FailedRunInfo { Valid = true, Coins = 0, Percent = 75, StarsGained = 1, CountsAsClear = false, DailyLimitReached = true });
            StringAssert.Contains(RunHud.DailyLimitNote, limit);
            StringAssert.DoesNotContain("coins (", limit);
            StringAssert.Contains("+1 new star saved", limit);
            // 0, 1, 2, 3 stars: every one pays, the percent shown is the one the economy gave (no 2-star minimum any more)
            int[] percents = { 25, 25, 50, 75 };
            for (int stars = 0; stars <= 3; stars++)
            {
                string line = FailedLevelSettlement.NoteText(new FailedRunInfo { Valid = true, Coins = 20 + stars * 10, Percent = percents[stars], StarsInRun = stars, StarsGained = stars, CountsAsClear = stars >= 2 });
                StringAssert.Contains("+" + (20 + stars * 10) + " coins (" + percents[stars] + "%)", line);
                StringAssert.DoesNotContain("Collect 2 stars", line);
            }
            string repeat = FailedLevelSettlement.NoteText(new FailedRunInfo { Valid = true, Coins = 30, Percent = 40, StarsInRun = 3, StarsGained = 0, CountsAsClear = true });
            StringAssert.Contains("+30 coins (40%)", repeat);
            Assert.AreEqual("Daily coin limit reached for this level (10 a day). Stars and crown still count.", RunHud.DailyLimitNote);
        }
    }
}
