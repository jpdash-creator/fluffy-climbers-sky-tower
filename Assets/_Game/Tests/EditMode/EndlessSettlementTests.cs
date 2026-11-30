using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>Owner 2026-11-30: an Endless / Time Attack game over can be revived, so the run is paid and recorded once, when the player leaves it.</summary>
    public class EndlessSettlementTests
    {
        ContentRepository repo;
        string saved;

        [SetUp]
        public void SetUp()
        {
            repo = ContentRepository.LoadFromResources();
            saved = PlayerPrefs.GetString(EndlessSettlement.PrefKey, null);
            EndlessSettlement.Discard();
        }

        [TearDown]
        public void TearDown()
        {
            EndlessSettlement.Discard();
            if (!string.IsNullOrEmpty(saved)) PlayerPrefs.SetString(EndlessSettlement.PrefKey, saved);
        }

        RunRecord Run(int floors)
        {
            return new RunRecord { Kind = RunKind.Endless, RegionId = repo.GetRegionByIndex(1).Id, Floors = floors, Ticks = floors * 40, Mode = 0, HeroId = "momo", GameVersion = "test", Curve = new[] { 3, 6, 9 } };
        }

        [Test]
        public void ThePreviewShowsWhatTheSettlementPaysAndChangesNothing()
        {
            var progress = new ProgressService(repo, new MemorySaveStore(), 5);
            string region = repo.GetRegionByIndex(1).Id;
            int coins = progress.Coins;
            RecordResult rec;
            EndlessReward shown = EndlessSettlement.Preview(progress, repo, Run(120), "20261130", out rec);
            Assert.Greater(shown.Coins, 0);
            Assert.IsTrue(shown.NewBest);
            Assert.AreEqual(coins, progress.Coins, "the preview pays nothing");
            Assert.AreEqual(0, progress.EndlessBestFloor(region));

            var pending = new PendingEndlessRun { Record = Run(120), DayKey = "20261130" };
            EndlessReward paid = EndlessSettlement.Settle(progress, pending, out rec);
            Assert.AreEqual(shown.Coins, paid.Coins);
            Assert.AreEqual(coins + paid.Coins, progress.Coins);
            Assert.AreEqual(120, progress.EndlessBestFloor(region));
        }

        [Test]
        public void ARevivedRunSettlesItsTimePaceAndPerMinuteRecords()
        {
            var progress = new ProgressService(repo, new MemorySaveStore(), 5);
            string region = repo.GetRegionByIndex(1).Id;
            RunRecord endless = Run(120);
            endless.Revived = true;
            endless.Gems = 4;
            RecordResult rec;
            EndlessSettlement.Settle(progress, new PendingEndlessRun { Record = endless, DayKey = "20261130" }, out rec);
            Assert.IsTrue(rec.Counted && rec.NewBestPace && rec.NewBestSurvived);
            Assert.AreEqual(120 * 40, progress.EndlessBestSurvived(region, 0));
            Assert.IsTrue(progress.EndlessBestPace(region, 0).IsValid);
            Assert.Greater(progress.BestGemsPerMinX100(region), 0);

            RunRecord ta = Run(90);
            ta.Kind = RunKind.TimeAttack;
            ta.Revived = true;
            EndlessSettlement.Settle(progress, new PendingEndlessRun { Record = ta, DayKey = "20261130" }, out rec);
            Assert.IsTrue(rec.Counted && rec.NewBestFloors);
            Assert.AreEqual(90, progress.TimeAttackBestFloors(region, 0));
            Assert.AreEqual(90 * 40, progress.TimeAttackBest(region, 0).Ticks);
        }

        [Test]
        public void AGameOverTheAppWasClosedOnIsSettledOnceAtTheNextStart()
        {
            var progress = new ProgressService(repo, new MemorySaveStore(), 5);
            string region = repo.GetRegionByIndex(1).Id;
            EndlessSettlement.Stash(new PendingEndlessRun { Record = Run(80), DayKey = "20261130" });
            Assert.IsTrue(EndlessSettlement.Recover(progress));
            int coins = progress.Coins;
            Assert.AreEqual(80, progress.EndlessBestFloor(region));
            Assert.IsFalse(EndlessSettlement.Recover(progress), "once only");
            Assert.AreEqual(coins, progress.Coins);
        }

        [Test]
        public void ADamagedStashNeverBlocksTheStart()
        {
            var progress = new ProgressService(repo, new MemorySaveStore(), 5);
            PlayerPrefs.SetString(EndlessSettlement.PrefKey, "{not json");
            Assert.DoesNotThrow(() => EndlessSettlement.Recover(progress));
            Assert.IsFalse(PlayerPrefs.HasKey(EndlessSettlement.PrefKey));
        }
    }
}
