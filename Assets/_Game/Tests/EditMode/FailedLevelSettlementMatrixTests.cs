using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// The matrix behind the failed LEVEL settlement (owner 2026-12-19): stars 0..3 x floors boundaries x cleared before or not, damaged / partial / old stashes, unknown or locked levels,
    /// two stashes in a row, idempotent Recover, Discard, the exact pop-up wording for every combination, and the Preview to FailedRunInfo mapping.
    /// Expected percents are written out here from the owner's table, not read from RunPayRates.
    /// </summary>
    public class FailedLevelSettlementMatrixTests
    {
        const string L1 = "lvl_001_01";

        ContentRepository repo;
        string savedStash;
        bool savedUnlockAll;

        [SetUp]
        public void SetUp()
        {
            repo = ContentRepository.LoadFromResources();
            savedStash = PlayerPrefs.GetString(FailedLevelSettlement.PrefKey, null);
            savedUnlockAll = ProgressService.TestUnlockAll;
            ProgressService.TestUnlockAll = false;
            FailedLevelSettlement.Discard();
        }

        [TearDown]
        public void TearDown()
        {
            FailedLevelSettlement.Discard();
            ProgressService.TestUnlockAll = savedUnlockAll;
            if (!string.IsNullOrEmpty(savedStash)) PlayerPrefs.SetString(FailedLevelSettlement.PrefKey, savedStash);
        }

        static int MaskOf(int stars) { return stars <= 0 ? 0 : stars == 1 ? 1 : stars == 2 ? 3 : 7; }

        static RunOutcome Failed(int stars, int floors, int mode = 0)
        {
            return new RunOutcome { Completed = false, StarMask = MaskOf(stars), Score = 40, Floors = floors, Mode = mode, HeroId = "", Region = 1 };
        }

        static PendingFailedLevel Run(string levelId, RunOutcome o) { return new PendingFailedLevel { LevelId = levelId, Outcome = o }; }

        ProgressService Fresh() { return TestSave.Service(repo); }

        /// <summary>The owner's percent table for a FAILED run (first time or already cleared in the setting).</summary>
        static int ExpectedPercent(int stars, int floors, bool clearedBefore)
        {
            if (stars == 0) return floors < 5 ? 0 : floors <= 10 ? 15 : 25;
            if (clearedBefore) return 25;
            return stars == 1 ? 25 : stars == 2 ? 50 : 75;
        }

        int FullPayout(string levelId, int stars, int mode)
        {
            RegionDef region = repo.GetRegion(repo.GetLevel(levelId).Region);
            return CoinPayoutRules.Payout(stars, 0, region.CoinFactor, false, mode);
        }

        static int Pct(int full, int percent) { return CoinPayoutRules.RoundToTen((long)full * percent / 100); }

        // ---- the Preview matrix: stars x floors x cleared ----

        [Test]
        public void PreviewPercentAndCoinsFollowTheOwnerTableForEveryStarAndFloorBoundary()
        {
            int[] floorsSet = { 0, 4, 5, 10, 11 };
            foreach (bool cleared in new[] { false, true })
                for (int stars = 0; stars <= 3; stars++)
                    foreach (int floors in floorsSet)
                    {
                        var progress = Fresh();
                        if (cleared) progress.Data.Levels[L1] = TestSave.Cleared(MaskOf(3));
                        FailedRunInfo info = FailedLevelSettlement.Preview(progress, L1, Failed(stars, floors));
                        string tag = "stars " + stars + " floors " + floors + " cleared " + cleared;
                        Assert.IsTrue(info.Valid, tag);
                        int pct = ExpectedPercent(stars, floors, cleared);
                        Assert.AreEqual(pct, info.Percent, tag + " percent");
                        Assert.AreEqual(stars == 0 && floors < 5, info.TooShortForCoins, tag + " too short");
                        Assert.AreEqual(Pct(FullPayout(L1, stars, 0), pct), info.Coins, tag + " coins");
                        Assert.AreEqual(stars, info.StarsInRun, tag + " stars in run");
                        Assert.AreEqual(stars >= 2, info.CountsAsClear, tag + " clear");
                        Assert.IsFalse(info.DailyLimitReached, tag);
                    }
        }

        [Test]
        public void RegionOneCoinsArePinnedForTheFourStarCounts()
        {
            var progress = Fresh();
            Assert.AreEqual(30, FailedLevelSettlement.Preview(progress, L1, Failed(0, 12)).Coins, "0 stars: 25% of 130");
            Assert.AreEqual(60, FailedLevelSettlement.Preview(progress, L1, Failed(1, 12)).Coins, "1 star: 25% of 230");
            Assert.AreEqual(170, FailedLevelSettlement.Preview(progress, L1, Failed(2, 12)).Coins, "2 stars: 50% of 340");
            Assert.AreEqual(340, FailedLevelSettlement.Preview(progress, L1, Failed(3, 12)).Coins, "3 stars: 75% of 450");
        }

        [Test]
        public void TheSettingBonusAppliesToEveryGameplaySetting()
        {
            for (int mode = 0; mode <= 4; mode++)
            {
                var progress = Fresh();
                FailedRunInfo info = FailedLevelSettlement.Preview(progress, L1, Failed(3, 12, mode));
                Assert.IsTrue(info.Valid, "mode " + mode);
                Assert.AreEqual(Pct(FullPayout(L1, 3, mode), 75), info.Coins, "mode " + mode);
            }
        }

        [Test]
        public void PreviewNewStarsCountOnlyTheBitsThatAreNewInTheSetting()
        {
            var progress = Fresh();
            Assert.AreEqual(2, FailedLevelSettlement.Preview(progress, L1, Failed(2, 12)).StarsGained);
            progress.Data.Levels[L1] = TestSave.Cleared(1);   // star 1 already held in Relaxed
            Assert.AreEqual(1, FailedLevelSettlement.Preview(progress, L1, Failed(2, 12)).StarsGained);
            Assert.AreEqual(2, FailedLevelSettlement.Preview(progress, L1, Failed(3, 12)).StarsGained);
            Assert.AreEqual(2, FailedLevelSettlement.Preview(progress, L1, Failed(3, 12, 0)).StarsGained);
            Assert.AreEqual(3, FailedLevelSettlement.Preview(progress, L1, Failed(3, 12, 1)).StarsGained, "stars are per setting: Easy holds none yet");
            progress.Data.Levels[L1] = TestSave.Cleared(7);
            Assert.AreEqual(0, FailedLevelSettlement.Preview(progress, L1, Failed(3, 12)).StarsGained);
        }

        [Test]
        public void PreviewIsInvalidForNoProgressUnknownLockedAndCompletedRuns()
        {
            var progress = Fresh();
            Assert.IsFalse(FailedLevelSettlement.Preview(null, L1, Failed(3, 12)).Valid);
            Assert.IsFalse(FailedLevelSettlement.Preview(progress, null, Failed(3, 12)).Valid);
            Assert.IsFalse(FailedLevelSettlement.Preview(progress, "", Failed(3, 12)).Valid);
            Assert.IsFalse(FailedLevelSettlement.Preview(progress, "lvl_999_99", Failed(3, 12)).Valid, "unknown level");
            Assert.IsFalse(FailedLevelSettlement.Preview(progress, "lvl_001_05", Failed(3, 12)).Valid, "locked level");
            Assert.IsFalse(FailedLevelSettlement.Preview(progress, "lvl_002_01", Failed(3, 12)).Valid, "region 2 still closed");
            RunOutcome done = Failed(3, 12);
            done.Completed = true;
            Assert.IsFalse(FailedLevelSettlement.Preview(progress, L1, done).Valid, "a completed run is no failure");
        }

        [Test]
        public void PreviewNeverChangesTheSave()
        {
            var progress = Fresh();
            int coins = progress.Coins, gems = progress.Gems;
            for (int stars = 0; stars <= 3; stars++) FailedLevelSettlement.Preview(progress, L1, Failed(stars, 12));
            Assert.AreEqual(coins, progress.Coins);
            Assert.AreEqual(gems, progress.Gems);
            Assert.IsNull(progress.GetProgress(L1));
            Assert.IsFalse(progress.PayLimitReached(L1, 0));
        }

        // ---- Settle: pays what the preview showed, for every combination ----

        [Test]
        public void SettlePaysExactlyThePreviewForEveryStarAndFloorBoundary()
        {
            int[] floorsSet = { 0, 4, 5, 10, 11 };
            foreach (bool cleared in new[] { false, true })
                for (int stars = 0; stars <= 3; stars++)
                    foreach (int floors in floorsSet)
                    {
                        var progress = Fresh();
                        if (cleared) progress.Data.Levels[L1] = TestSave.Cleared(MaskOf(3));
                        FailedRunInfo shown = FailedLevelSettlement.Preview(progress, L1, Failed(stars, floors));
                        int before = progress.Coins;
                        FailedLevelSettlement.Settle(progress, Run(L1, Failed(stars, floors)));
                        Assert.AreEqual(before + shown.Coins, progress.Coins, "stars " + stars + " floors " + floors + " cleared " + cleared);
                    }
        }

        [Test]
        public void ATooShortRunIsNoPaidRunAndEveryOtherFailedRunIsOne()
        {
            var progress = Fresh();
            for (int i = 0; i < 12; i++) FailedLevelSettlement.Settle(progress, Run(L1, Failed(0, 4)));
            Assert.IsFalse(progress.PayLimitReached(L1, 0), "short runs never use up the 10");
            var p2 = Fresh();
            for (int i = 0; i < 9; i++) FailedLevelSettlement.Settle(p2, Run(L1, Failed(0, 12)));
            Assert.IsFalse(p2.PayLimitReached(L1, 0), "nine paid runs");
            FailedLevelSettlement.Settle(p2, Run(L1, Failed(0, 12)));
            Assert.IsTrue(p2.PayLimitReached(L1, 0), "the tenth was the last paid one");
        }

        [Test]
        public void TheEleventhPaidRunPaysNoCoinsButKeepsStarsAndShowsTheLimit()
        {
            var progress = Fresh();
            for (int i = 0; i < 10; i++) FailedLevelSettlement.Settle(progress, Run(L1, Failed(0, 12)));
            int coins = progress.Coins;
            FailedRunInfo info = FailedLevelSettlement.Preview(progress, L1, Failed(2, 12));
            Assert.IsTrue(info.DailyLimitReached);
            Assert.AreEqual(0, info.Coins);
            FailedLevelSettlement.Settle(progress, Run(L1, Failed(2, 12)));
            Assert.AreEqual(coins, progress.Coins, "no coins after the 10th");
            Assert.AreEqual(2, progress.StarsOf(L1, 0), "stars still count");
            Assert.IsTrue(progress.IsLevelCleared(L1, 0), "a 2-star failure still clears");
            StringAssert.Contains(RunHud.DailyLimitNote, FailedLevelSettlement.NoteText(info));
        }

        [Test]
        public void ThePayLimitIsPerSettingAndPerLevel()
        {
            var progress = Fresh();
            for (int i = 0; i < 10; i++) FailedLevelSettlement.Settle(progress, Run(L1, Failed(0, 12, 0)));
            Assert.IsTrue(progress.PayLimitReached(L1, 0));
            Assert.IsFalse(progress.PayLimitReached(L1, 1), "another setting has its own 10");
            Assert.IsFalse(progress.PayLimitReached("lvl_001_02", 0), "another level has its own 10");
            Assert.IsFalse(FailedLevelSettlement.Preview(progress, L1, Failed(0, 12, 1)).DailyLimitReached);
        }

        [Test]
        public void ATwoStarFailureClearsTheLevelAndOpensTheNextOneButOneStarDoesNot()
        {
            var progress = Fresh();
            LevelDef next = repo.GetLevel("lvl_001_02");
            FailedLevelSettlement.Settle(progress, Run(L1, Failed(1, 12)));
            Assert.IsFalse(progress.IsLevelCleared(L1, 0));
            Assert.IsFalse(progress.IsLevelUnlocked(next, 0));
            Assert.AreEqual(1, progress.StarsOf(L1, 0), "the star is saved");
            FailedLevelSettlement.Settle(progress, Run(L1, Failed(2, 12)));
            Assert.IsTrue(progress.IsLevelCleared(L1, 0));
            Assert.IsTrue(progress.IsLevelUnlocked(next, 0));
            Assert.IsFalse(progress.IsLevelUnlocked(next, 1), "per setting: Easy is still closed");
        }

        [Test]
        public void AThreeStarFailureOnTheLastLevelOpensTheNextRegion()
        {
            var progress = Fresh();
            RegionDef r1 = repo.GetRegionByIndex(1);
            RegionDef r2 = repo.GetRegionByIndex(2);
            for (int i = 0; i < r1.Levels.Count - 1; i++) progress.Data.Levels[r1.Levels[i]] = TestSave.Cleared(1);
            Assert.IsFalse(progress.IsRegionUnlocked(r2));
            string last = r1.Levels[r1.Levels.Count - 1];
            FailedRunInfo shown = FailedLevelSettlement.Preview(progress, last, Failed(3, 12));
            Assert.IsTrue(shown.Valid);
            FailedLevelSettlement.Settle(progress, Run(last, Failed(3, 12)));
            Assert.IsTrue(progress.IsRegionUnlocked(r2), "the failed 3-star run counts as the last clear");
        }

        [Test]
        public void TheFirstClearGemsComeWithAFailedClearOnAGemLevelOnlyOnce()
        {
            var progress = Fresh();
            RegionDef r1 = repo.GetRegionByIndex(1);
            for (int i = 0; i < 4; i++) progress.Data.Levels[r1.Levels[i]] = TestSave.Cleared(1);
            string gemLevel = r1.Levels[4];   // level 5
            int gems = progress.Gems;
            FailedLevelSettlement.Settle(progress, Run(gemLevel, Failed(2, 12)));
            int afterFirst = progress.Gems;
            Assert.Greater(afterFirst, gems, "level 5 pays its fixed first-clear gems with a 2-star failure");
            FailedLevelSettlement.Settle(progress, Run(gemLevel, Failed(3, 12)));
            Assert.AreEqual(afterFirst, progress.Gems, "the second clear pays no gems again");
        }

        [Test]
        public void AOneStarFailurePaysNoGemsEvenOnAGemLevel()
        {
            var progress = Fresh();
            RegionDef r1 = repo.GetRegionByIndex(1);
            for (int i = 0; i < 4; i++) progress.Data.Levels[r1.Levels[i]] = TestSave.Cleared(1);
            int gems = progress.Gems;
            FailedLevelSettlement.Settle(progress, Run(r1.Levels[4], Failed(1, 12)));
            Assert.AreEqual(gems, progress.Gems);
        }

        // ---- the stash: Stash / Recover / Discard ----

        [Test]
        public void StashThenRecoverPaysTheSameAsSettlingDirectlyForEveryStarAndFloorBoundary()
        {
            int[] floorsSet = { 0, 4, 5, 10, 11 };
            foreach (bool cleared in new[] { false, true })
                for (int stars = 0; stars <= 3; stars++)
                    foreach (int floors in floorsSet)
                    {
                        var direct = Fresh();
                        var viaStash = Fresh();
                        if (cleared) { direct.Data.Levels[L1] = TestSave.Cleared(7); viaStash.Data.Levels[L1] = TestSave.Cleared(7); }
                        FailedLevelSettlement.Settle(direct, Run(L1, Failed(stars, floors)));
                        FailedLevelSettlement.Stash(Run(L1, Failed(stars, floors)));
                        Assert.IsTrue(FailedLevelSettlement.Recover(viaStash), "stash found");
                        string tag = "stars " + stars + " floors " + floors + " cleared " + cleared;
                        Assert.AreEqual(direct.Coins, viaStash.Coins, tag + " coins");
                        Assert.AreEqual(direct.StarsOf(L1, 0), viaStash.StarsOf(L1, 0), tag + " stars");
                        Assert.AreEqual(direct.IsLevelCleared(L1, 0), viaStash.IsLevelCleared(L1, 0), tag + " clear");
                        Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), tag + " forgotten");
                    }
        }

        [Test]
        public void StashKeepsTheWholeOutcomeThroughTheRoundTrip()
        {
            RunOutcome o = Failed(3, 17, 4);
            o.Score = 1234;
            o.CoinsCollected = 6;
            o.BestCombo = 9;
            FailedLevelSettlement.Stash(Run(L1, o));
            var progress = Fresh();
            Assert.IsTrue(FailedLevelSettlement.Recover(progress));
            LevelProgress lp = progress.GetProgress(L1);
            Assert.IsNotNull(lp);
            Assert.AreEqual(7, lp.MaskIn(4), "stars saved in the setting of the run (Insane)");
            Assert.AreEqual(0, lp.MaskIn(0), "and not in another setting");
            Assert.AreEqual(1234, lp.BestScore);
        }

        [Test]
        public void TwoStashesInARowTheSecondOverwritesTheFirst()
        {
            FailedLevelSettlement.Stash(Run(L1, Failed(3, 12)));
            FailedLevelSettlement.Stash(Run(L1, Failed(0, 12)));
            var progress = Fresh();
            Assert.IsTrue(FailedLevelSettlement.Recover(progress));
            Assert.AreEqual(Pct(FullPayout(L1, 0, 0), 25), progress.Coins, "only the second attempt is paid");
            Assert.AreEqual(0, progress.StarsOf(L1, 0));
            Assert.IsFalse(FailedLevelSettlement.Recover(progress), "and the first is gone");
        }

        [Test]
        public void RecoverIsIdempotentAndHarmlessWithoutAStash()
        {
            var progress = Fresh();
            Assert.IsFalse(FailedLevelSettlement.Recover(progress));
            Assert.IsFalse(FailedLevelSettlement.Recover(null));
            FailedLevelSettlement.Stash(Run(L1, Failed(2, 12)));
            Assert.IsFalse(FailedLevelSettlement.Recover(null), "no progress service yet: the stash is kept for the real start");
            Assert.IsTrue(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
            Assert.IsTrue(FailedLevelSettlement.Recover(progress));
            int coins = progress.Coins;
            for (int i = 0; i < 3; i++) Assert.IsFalse(FailedLevelSettlement.Recover(progress));
            Assert.AreEqual(coins, progress.Coins);
        }

        [Test]
        public void DiscardRemovesTheStashAndNeverThrowsWithoutOne()
        {
            Assert.DoesNotThrow(FailedLevelSettlement.Discard);
            FailedLevelSettlement.Stash(Run(L1, Failed(3, 12)));
            Assert.IsTrue(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
            FailedLevelSettlement.Discard();
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
            Assert.IsFalse(FailedLevelSettlement.Recover(Fresh()), "a discarded attempt is never paid");
        }

        [Test]
        public void DamagedOrEmptyStashesNeverThrowNeverPayAndAreForgotten()
        {
            string[] garbage = { "", "null", "{}", "[]", "{not json", "42", "\"text\"", "{\"LevelId\":\"\"}", "{\"Outcome\":{\"StarMask\":7}}",
                                 "{\"LevelId\":\"lvl_001_01\",\"Outcome\":\"abc\"}", "{\"LevelId\":[1,2],\"Outcome\":{}}", "{\"LevelId\":\"lvl_001_01\",\"Outcome\":{\"StarMask\":\"x\"}}" };
            foreach (string g in garbage)
            {
                PlayerPrefs.SetString(FailedLevelSettlement.PrefKey, g);
                var progress = Fresh();
                int coins = progress.Coins;
                bool result = false;
                Assert.DoesNotThrow(() => result = FailedLevelSettlement.Recover(progress), "stash: " + g);
                Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), "forgotten: " + g);
                Assert.AreEqual(coins, progress.Coins, "nothing paid: " + g);
                Assert.IsFalse(result && coins != progress.Coins);
            }
        }

        [Test]
        public void APartialStashWithOnlyTheLevelIdSettlesAsAShortZeroStarRun()
        {
            PlayerPrefs.SetString(FailedLevelSettlement.PrefKey, "{\"LevelId\":\"lvl_001_01\"}");
            var progress = Fresh();
            Assert.IsTrue(FailedLevelSettlement.Recover(progress));
            Assert.AreEqual(0, progress.Coins, "0 stars and 0 floors: too short");
            Assert.IsFalse(progress.PayLimitReached(L1, 0));
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }

        [Test]
        public void AStashFromAnOlderSaveVersionWithFewerOrExtraFieldsStillSettles()
        {
            // an older build wrote only these outcome fields; a newer or older one may add or drop others
            PlayerPrefs.SetString(FailedLevelSettlement.PrefKey,
                "{\"LevelId\":\"lvl_001_01\",\"Outcome\":{\"Completed\":false,\"StarMask\":7,\"Score\":40,\"Floors\":12,\"Mode\":0,\"FutureField\":123},\"AlsoNew\":true}");
            var progress = Fresh();
            Assert.IsTrue(FailedLevelSettlement.Recover(progress));
            Assert.AreEqual(Pct(FullPayout(L1, 3, 0), 75), progress.Coins);
            Assert.AreEqual(3, progress.StarsOf(L1, 0));
        }

        [Test]
        public void AStashForAnUnknownLevelNeverThrowsPaysNothingAndIsForgotten()
        {
            FailedLevelSettlement.Stash(Run("lvl_999_99", Failed(3, 12)));
            var progress = Fresh();
            int coins = progress.Coins;
            bool result = false;
            Assert.DoesNotThrow(() => result = FailedLevelSettlement.Recover(progress));
            Assert.IsTrue(result, "an entry was found and handled");
            Assert.AreEqual(coins, progress.Coins);
            Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey));
        }

        [Test]
        public void AStashForALockedLevelPaysNothingAndNeverBlocksTheStart()
        {
            foreach (string locked in new[] { "lvl_001_07", "lvl_002_01", "lvl_005_25" })
            {
                FailedLevelSettlement.Stash(Run(locked, Failed(3, 12)));
                var progress = Fresh();
                int coins = progress.Coins;
                Assert.DoesNotThrow(() => FailedLevelSettlement.Recover(progress), locked);
                Assert.AreEqual(coins, progress.Coins, locked);
                Assert.IsNull(progress.GetProgress(locked), locked + ": nothing recorded");
                Assert.IsFalse(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), locked);
            }
        }

        [Test]
        public void AStashForALaterRegionLevelPaysOnceTheRegionAndLevelAreOpen()
        {
            RegionDef r2 = repo.GetRegionByIndex(2);
            string id = r2.Levels[0];
            var progress = Fresh();
            progress.Data.UnlockedRegions.Add(r2.Id);
            FailedLevelSettlement.Stash(Run(id, Failed(3, 12)));
            Assert.IsTrue(FailedLevelSettlement.Recover(progress));
            Assert.AreEqual(Pct(FullPayout(id, 3, 0), 75), progress.Coins);
            Assert.AreEqual(3, progress.StarsOf(id, 0));
        }

        [Test]
        public void ASettledAttemptCanBeStashedAgainForTheNextAttempt()
        {
            var progress = Fresh();
            FailedLevelSettlement.Stash(Run(L1, Failed(0, 12)));
            Assert.IsTrue(FailedLevelSettlement.Recover(progress));
            int coins = progress.Coins;
            FailedLevelSettlement.Stash(Run(L1, Failed(0, 12)));
            Assert.IsTrue(FailedLevelSettlement.Recover(progress));
            Assert.Greater(progress.Coins, coins, "a new attempt pays again (repeat rate)");
        }

        // ---- the pop-up wording ----

        static FailedRunInfo Info(int stars, int percent, int coins, int gained, bool clear, bool limit = false, bool tooShort = false)
        {
            return new FailedRunInfo { Valid = true, Coins = coins, Percent = percent, StarsInRun = stars, StarsGained = gained, CountsAsClear = clear, DailyLimitReached = limit, TooShortForCoins = tooShort };
        }

        [Test]
        public void NoteTextExactWordingForEveryStarsPercentAndClearCombination()
        {
            int[] percents = { 15, 25, 50, 75 };
            foreach (int stars in new[] { 0, 1, 2, 3 })
                foreach (int percent in percents)
                    foreach (bool clear in new[] { false, true })
                        for (int gained = 0; gained <= stars; gained++)
                        {
                            string text = FailedLevelSettlement.NoteText(Info(stars, percent, 40, gained, clear));
                            string pay = "Paid when you leave: +40 coins (" + percent + "%)";
                            string g = gained == 0 ? null : "+" + gained + (gained == 1 ? " new star" : " new stars") + " saved";
                            string second = clear ? "Level cleared!" + (g != null ? " " + g : "") : (g != null ? g + ". " : "") + "2 stars clear the level";
                            Assert.AreEqual(pay + "\n" + second, text, "stars " + stars + " pct " + percent + " clear " + clear + " gained " + gained);
                        }
        }

        [Test]
        public void NoteTextLiteralExamples()
        {
            Assert.AreEqual("Paid when you leave: +230 coins (75%)\nLevel cleared! +3 new stars saved", FailedLevelSettlement.NoteText(Info(3, 75, 230, 3, true)));
            Assert.AreEqual("Paid when you leave: +120 coins (50%)\nLevel cleared! +1 new star saved", FailedLevelSettlement.NoteText(Info(2, 50, 120, 1, true)));
            Assert.AreEqual("Paid when you leave: +40 coins (25%)\n+1 new star saved. 2 stars clear the level", FailedLevelSettlement.NoteText(Info(1, 25, 40, 1, false)));
            Assert.AreEqual("Paid when you leave: +20 coins (25%)\n2 stars clear the level", FailedLevelSettlement.NoteText(Info(0, 25, 20, 0, false)));
            Assert.AreEqual("Paid when you leave: +10 coins (15%)\n2 stars clear the level", FailedLevelSettlement.NoteText(Info(0, 15, 10, 0, false)));
            Assert.AreEqual("Paid when you leave: +30 coins (25%)\nLevel cleared!", FailedLevelSettlement.NoteText(Info(3, 25, 30, 0, true)), "a repeat clear with no new star");
        }

        [Test]
        public void NoteTextForTheLimitAndTheShortRunReplacesTheCoinLine()
        {
            string limit = FailedLevelSettlement.NoteText(Info(2, 50, 0, 2, true, limit: true));
            Assert.AreEqual(RunHud.DailyLimitNote + "\nLevel cleared! +2 new stars saved", limit);
            string limitNo = FailedLevelSettlement.NoteText(Info(1, 25, 0, 0, false, limit: true));
            Assert.AreEqual(RunHud.DailyLimitNote + "\n2 stars clear the level", limitNo);
            string tooShort = FailedLevelSettlement.NoteText(Info(0, 0, 0, 0, false, tooShort: true));
            Assert.AreEqual(RunHud.TooShortNote + "\n2 stars clear the level", tooShort);
            Assert.AreEqual("Climb at least 5 floors to earn coins. Stars and crown still count.", RunHud.TooShortNote);
            Assert.AreEqual("Daily coin limit reached for this level (10 a day). Stars and crown still count.", RunHud.DailyLimitNote);
            StringAssert.DoesNotContain("Paid when you leave", limit);
            StringAssert.DoesNotContain("Paid when you leave", tooShort);
        }

        [Test]
        public void TooShortWinsOverTheLimitWhenBothAreSet()
        {
            string both = FailedLevelSettlement.NoteText(Info(0, 0, 0, 0, false, limit: true, tooShort: true));
            StringAssert.StartsWith(RunHud.TooShortNote, both);
            StringAssert.DoesNotContain("Daily coin limit", both);
        }

        [Test]
        public void NoteTextIsAlwaysTwoLinesAndNeverMentionsAnObsoleteStarMinimum()
        {
            foreach (bool limit in new[] { false, true })
                foreach (bool tooShort in new[] { false, true })
                    foreach (bool clear in new[] { false, true })
                    {
                        string t = FailedLevelSettlement.NoteText(Info(1, 25, 20, 1, clear, limit, tooShort));
                        Assert.AreEqual(2, t.Split('\n').Length, t);
                        StringAssert.DoesNotContain("Collect 2 stars", t);
                    }
        }

        [Test]
        public void NoteTextFromARealPreviewMatchesWhatTheSettlementPays()
        {
            var progress = Fresh();
            FailedRunInfo info = FailedLevelSettlement.Preview(progress, L1, Failed(3, 12));
            string text = FailedLevelSettlement.NoteText(info);
            StringAssert.Contains("+" + info.Coins + " coins (75%)", text);
            StringAssert.Contains("Level cleared! +3 new stars saved", text);
            FailedRunInfo shortInfo = FailedLevelSettlement.Preview(progress, L1, Failed(0, 3));
            StringAssert.StartsWith(RunHud.TooShortNote, FailedLevelSettlement.NoteText(shortInfo));
            FailedRunInfo midInfo = FailedLevelSettlement.Preview(progress, L1, Failed(0, 7));
            StringAssert.Contains("(15%)", FailedLevelSettlement.NoteText(midInfo));
        }

        [Test]
        public void PreviewMapsEveryFieldIntoFailedRunInfo()
        {
            var progress = Fresh();
            progress.Data.Levels[L1] = TestSave.Cleared(1);
            FailedRunPreview raw = progress.PreviewFailedRun(L1, Failed(3, 12));
            FailedRunInfo info = FailedLevelSettlement.Preview(progress, L1, Failed(3, 12));
            Assert.AreEqual(raw.Valid, info.Valid);
            Assert.AreEqual(raw.Coins, info.Coins);
            Assert.AreEqual(raw.Percent, info.Percent);
            Assert.AreEqual(raw.StarsInRun, info.StarsInRun);
            Assert.AreEqual(raw.StarsGained, info.StarsGained);
            Assert.AreEqual(raw.CountsAsClear, info.CountsAsClear);
            Assert.AreEqual(raw.DailyLimitReached, info.DailyLimitReached);
            Assert.AreEqual(raw.TooShortForCoins, info.TooShortForCoins);
            Assert.AreEqual(25, info.Percent, "already cleared: a failed run pays 25 percent");
        }
    }

    /// <summary>SafeExit edge cases beyond SafeExitTests: no progress service, a throwing device, two exits in a row, the Terminate seam.</summary>
    public class SafeExitMatrixTests
    {
        sealed class Device : INotificationDevice
        {
            public bool Throws;
            public int Cancels;
            public bool NeedsPermission { get { return false; } }
            public bool Allowed { get { if (Throws) throw new System.InvalidOperationException("boom"); return true; } }
            public bool BlockedInSettings { get { return false; } }
            public string InstallStamp { get { return ""; } }
            public void RequestPermission(System.Action<PermissionAnswer> answered) { }
            public void OpenSettings() { }
            public void CancelAll() { Cancels++; if (Throws) throw new System.InvalidOperationException("boom"); }
            public void Schedule(PlannedNotification n, int id) { }
        }

        Device device;

        [SetUp]
        public void SetUp()
        {
            SafeExit.Reset();
            GameSession.Reset();
            device = new Device();
            NotificationService.Device = device;
        }

        [TearDown]
        public void TearDown()
        {
            NotificationService.Device = null;
            SafeExit.Reset();
            GameSession.Reset();
        }

        [Test]
        public void QuitWithNoProgressServiceStillEndsTheProcessOnce()
        {
            Assert.IsNull(GameSession.Progress);
            int ended = 0;
            SafeExit.Terminate = () => ended++;
            Assert.DoesNotThrow(SafeExit.Quit);
            Assert.AreEqual(1, ended);
            Assert.IsTrue(SafeExit.Quitting);
        }

        [Test]
        public void QuitWithAThrowingDeviceAndNoProgressStillEnds()
        {
            device.Throws = true;
            bool ended = false;
            SafeExit.Terminate = () => ended = true;
            Assert.DoesNotThrow(SafeExit.Quit);
            Assert.IsTrue(ended);
        }

        [Test]
        public void QuittingTwiceInARowNeverThrowsAndKeepsTheFlag()
        {
            GameSession.InitForTests(new MemorySaveStore());
            int ended = 0;
            SafeExit.Terminate = () => ended++;
            Assert.DoesNotThrow(SafeExit.Quit);
            Assert.DoesNotThrow(SafeExit.Quit);
            Assert.AreEqual(2, ended, "each call reaches the final step (the real one ends the process on the first)");
            Assert.IsTrue(SafeExit.Quitting);
        }

        [Test]
        public void TheFlagIsSetBeforeTheFinalStepRuns()
        {
            bool seen = false;
            SafeExit.Terminate = () => seen = SafeExit.Quitting;
            SafeExit.Quit();
            Assert.IsTrue(seen, "AccountSync must see Quitting before anything ends");
        }

        [Test]
        public void ResetRestoresTheRealFinalStepSeam()
        {
            SafeExit.Terminate = () => { };
            SafeExit.Quit();
            SafeExit.Reset();
            Assert.IsNull(SafeExit.Terminate, "null = the real step (end the process / Application.Quit)");
            Assert.IsFalse(SafeExit.Quitting);
        }

        [Test]
        public void QuitDoesNotTouchAPendingFailedLevelStash()
        {
            // the stash is settled by the run scene or by the next start, never by the exit path
            GameSession.InitForTests(new MemorySaveStore());
            FailedLevelSettlement.Stash(new PendingFailedLevel { LevelId = "lvl_001_01", Outcome = new RunOutcome { StarMask = 7, Floors = 12, Score = 10 } });
            try
            {
                SafeExit.Terminate = () => { };
                SafeExit.Quit();
                Assert.IsTrue(PlayerPrefs.HasKey(FailedLevelSettlement.PrefKey), "kept for the next start");
            }
            finally { FailedLevelSettlement.Discard(); }
        }
    }
}
