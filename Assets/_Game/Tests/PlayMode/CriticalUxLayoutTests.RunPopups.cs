using System.Collections;
using System.Collections.Generic;
using System.Text;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Monetization;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static FluffyClimbers.Tests.UxHarness;

namespace FluffyClimbers.Tests
{
    /// <summary>Critical UX: the one run pop-up (pause and every game over) and the "Not ranked" note of the level-complete pop-up.</summary>
    public partial class CriticalUxLayoutTests
    {
        // ---- owner 2026-11-30: ONE run pop-up for every pause and game over (RunHud.Popup.cs) ----

        [UnityTest]
        public IEnumerator EveryGameOverIsTheSamePopupOnEveryAspect() { return GameOverVariantsAudit(100, false); }

        [UnityTest]
        public IEnumerator EveryGameOverSurvives130PercentTextAndLeftHandedLayout() { return GameOverVariantsAudit(130, true); }

        static void AssertRunPopup(string what, bool gameOver, bool revive)
        {
            RectTransform overlay = FindRt("Overlay");
            Assert.IsNotNull(overlay, what);
            Assert.IsNull(FindRt("CloseX", overlay), what + ": no close X");
            foreach (string part in new[] { RunHud.ReasonName, RunHud.FloorsRowName, "Progress", RunHud.CoinsValueName, RunHud.CoinNoteName })
                Assert.IsNotNull(FindRt(part, overlay), what + ": " + part);
            foreach (string button in gameOver ? new[] { "Try again", "Shop", "Level select" } : new[] { "Resume", "Restart", "Shop", "Level select" })
                Assert.IsNotNull(FindRt(button, overlay), what + ": button " + button);
            Assert.AreEqual(revive, HasReviveButton(overlay), what + ": revive buttons");
        }

        IEnumerator GameOverVariantsAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            GameSession.Progress.AddGems(500);
            var problems = new List<string>();
            // No Wall Touch, Sky Hoops, Rival Race, One Life: the same component, with the revive everywhere but One Life
            foreach (string levelId in new[] { "lvl_001_06", "lvl_001_08", "lvl_001_12", "lvl_001_09" })
            {
                GameSession.CurrentLevelId = levelId;
                yield return Load("Run");
                var rc = Object.FindFirstObjectByType<RunController>();
                rc.Hud.SkipIntro();
                yield return null;
                rc.enabled = false;
                if (levelId == "lvl_001_06") { rc.Session.State.WallBounces = 1; rc.Session.Step(0); }
                else if (levelId == "lvl_001_08") { rc.Session.State.Row = rc.Session.Spec.TargetRow(); rc.Session.Step(0); }
                else if (levelId == "lvl_001_12") { rc.Session.State.RivalWon = true; rc.Session.Step(0); }
                else { rc.Session.State.Grounded = false; rc.Session.State.Y = Fx.FromInt(-200); rc.Session.Step(0); }
                Assert.IsTrue(rc.Session.Over, levelId);
                bool revive = levelId != "lvl_001_09";
                yield return CheckScreen("run-over-" + levelId, () => rc.Hud.ShowFailed(rc.Session, 500, true), problems);
                AssertRunPopup(levelId, true, revive);
                if (revive)
                {
                    yield return CheckScreen("run-over-dimmed-" + levelId, () => { rc.Hud.ShowFailed(rc.Session, 0, false); rc.Hud.ShowAdNotReady(); }, problems);
                    rc.Hud.CloseOverlay();
                }
                yield return CheckScreen("run-pause-" + levelId, () => rc.Hud.ShowPause(), problems);
                AssertRunPopup(levelId + " pause", false, false);
                rc.Hud.CloseOverlay();
            }
            // Endless and Time Attack: pause and game over, with the unranked note
            foreach (bool timeAttack in new[] { false, true })
            {
                yield return Load("Run");
                var rc = Object.FindFirstObjectByType<RunController>();
                string region = GameSession.Repo.GetRegionByIndex(1).Id;
                if (timeAttack) rc.StartTimeAttackRun(region); else rc.StartEndlessRun(region);
                rc.Hud.SkipIntro();
                yield return null;
                rc.enabled = false;
                string tag = timeAttack ? "timeattack" : "endless";
                yield return CheckScreen("run-pause-" + tag, () => rc.Hud.ShowPause(), problems);
                AssertRunPopup(tag + " pause", false, false);
                var er = new EndlessReward { Floors = 12345, BestBefore = 12000, NewBest = true, FullRateCoins = 9990, Coins = 9990, RunsToday = 1 };
                GameSession.LastResult = new RunResult { Endless = true, TimeAttack = timeAttack, RegionId = region, Floors = 12345, Ticks = 10800, Record = new RecordResult { Kind = timeAttack ? RunKind.TimeAttack : RunKind.Endless, Floors = 12345, Ticks = 10800, Counted = true, NewBestPace = true, NewBestSurvived = true } };
                yield return CheckScreen("run-over-" + tag, () => { rc.Hud.UnrankedNote = "Not ranked: no connection"; rc.Hud.ShowEndlessFailed(rc.Session, er, false); }, problems);
                AssertRunPopup(tag, true, true);
                Assert.IsNotNull(FindRt(RunHud.GameOverCrownName), tag + ": the score stays");
                rc.Hud.CloseOverlay();
            }
            Report(problems);
        }

        // ---- the "Not ranked: no connection" line of the level-complete pop-up (2026-11-30): one line, inside the panel, on every aspect ----

        [UnityTest]
        public IEnumerator ResultsNotRankedNoteSitsCleanlyOnEveryAspect() { return ResultsNoteAudit(100, false); }

        [UnityTest]
        public IEnumerator ResultsNotRankedNoteSurvives130PercentTextAndLeftHandedLayout() { return ResultsNoteAudit(130, true); }

        IEnumerator ResultsNoteAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            const string id = "lvl_001_03", note = "Not ranked: no connection";
            for (int i = 1; i <= 2; i++)
                GameSession.Progress.ApplyRun("lvl_001_0" + i, new RunOutcome { Completed = true, StarMask = 1, Score = 100, CoinsCollected = 10 });
            GameSession.CurrentLevelId = id;
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            yield return null;
            rc.enabled = false;
            RewardResult reward = GameSession.Progress.ApplyRun(id, new RunOutcome { Completed = true, StarMask = 7, Score = 300, CoinsCollected = 20 });
            // the tallest results card: both NEW BEST ribbons with their differences
            var both = new RecordResult { Kind = RunKind.Level, Floors = 30, Ticks = 1400, Counted = true, NewBestTime = true, NewBestPace = true, HasPrevTime = true, HasPrevPace = true, DeltaTicks = -100, DeltaPaceHundredths = 7 };
            var problems = new List<string>();
            foreach (bool doubleOffer in new[] { false, true })
            {
                GameSession.LastResult = new RunResult { LevelId = id, Completed = true, Floors = 30, Ticks = 1400, Record = both };
                yield return CheckScreen(doubleOffer ? "run-results-unranked-x2" : "run-results-unranked", () => { rc.Hud.UnrankedNote = note; rc.Hud.ShowResults(rc.Session, reward, true, doubleOffer); }, problems);
                RectTransform overlay = FindRt("Overlay");
                RectTransform line = FindRt(RunHud.UnrankedLineName, overlay);
                Assert.IsNotNull(line, "the note is shown");
                Assert.AreEqual("Panel", line.parent.name, "the note is a row of the panel, not a box under it");
                Text t = line.GetComponent<Text>();
                Assert.AreEqual(note, t.text);
                Assert.Less(t.preferredHeight, t.fontSize * 1.8f, "one line, never wrapped into two");
                Assert.LessOrEqual(t.preferredWidth, line.rect.width + 1f, "the line fits its width");
                rc.Hud.CloseOverlay();
                yield return null;
            }
            // without a note the card has no such row
            rc.Hud.ShowResults(rc.Session, reward, true);
            yield return null;
            Assert.IsNull(FindRt(RunHud.UnrankedLineName, FindRt("Overlay")));
            Report(problems);
        }

        static IEnumerator FallUntilFailedPopup(RunController rc)
        {
            rc.Session.State.Grounded = false;
            rc.Session.State.Y = Fx.FromInt(-200);   // far below the danger line
            for (int f = 0; f < 120 && !rc.Hud.OverlayOpen; f++) yield return null;
            Assert.IsTrue(rc.Hud.OverlayOpen, "the failed popup opens");
        }

        [UnityTest]
        public IEnumerator OneLifeLevelOffersNoReviveAndKeepsTheOneTapRetry() { return OneLifeAudit(100, false); }

        [UnityTest]
        public IEnumerator OneLifeLevelSurvives130PercentTextAndLeftHandedLayout() { return OneLifeAudit(130, true); }

        IEnumerator OneLifeAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            GameSession.Progress.AddGems(500);   // gems are not the reason: the level has no revive at all
            GrantAllPowerUps(2);                 // the player owns every power-up, the Safety Net included
            GameSession.CurrentLevelId = "lvl_001_09";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            Assert.AreEqual(SpecialLevelType.OneLife, rc.Session.SpecialType);
            var problems = new List<string>();
            yield return CheckScreen("run-intro-one-life", () => { }, problems);
            RectTransform intro = FindRt("Intro");
            Assert.AreEqual("One Life", intro.Find("Special").GetComponent<Text>().text, "the intro names the level type");
            Assert.AreEqual("No revive, no Safety Net: one fall ends the run.", intro.Find("Rule").GetComponent<Text>().text);
            Assert.AreEqual(SpecialLevels.RuleText(SpecialLevelType.OneLife), intro.Find("Rule").GetComponent<Text>().text);
            // Owner 2026-11-22: the Safety Net is off on a One Life level: no button for it (a button that does nothing is never shown), every other owned power-up keeps its button.
            Assert.AreEqual(PowerUps.Implemented.Length - 1, rc.Hud.Powers.ButtonCount, "every owned type but the Safety Net");
            foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.AreNotEqual("Power" + PowerUp.SafetyNet, rt.name, "no Safety Net button on a One Life level");
            rc.Hud.SkipIntro();
            yield return null;
            rc.Input.LatchPower(PowerUp.SafetyNet);   // a stray activation reaches nothing
            rc.Input.LatchPower(PowerUp.Shield);      // the other power-ups work
            for (int f = 0; f < 10; f++) yield return null;
            Assert.IsFalse(rc.Session.State.SafetyNetArmed, "the Safety Net cannot be armed");
            Assert.Greater(rc.Session.State.ShieldTicks, 0, "the Shield works on a One Life level");
            Assert.AreEqual(2, rc.Session.PowerStock(PowerUp.SafetyNet), "no Safety Net unit was taken");
            yield return CheckScreen("run-one-life-hud", () => { }, problems);
            int gemsBefore = GameSession.Progress.Gems;
            yield return FallUntilFailedPopup(rc);
            RectTransform overlay = FindRt("Overlay");
            Assert.IsFalse(rc.Session.CanRevive);
            Assert.IsFalse(HasReviveButton(overlay), "One Life: no ad revive and no gem revive button");
            Assert.IsNotNull(FindRt("Try again", overlay), "Retry stays one tap away (CUX-7)");
            Assert.AreEqual("One Life: no revive and no Safety Net.", FindRt("Reason", overlay).GetComponent<Text>().text);
            Assert.AreEqual(0, rc.Session.State.SafetyNetCatches, "one fall ended the run: no rescue");
            Assert.AreEqual(gemsBefore, GameSession.Progress.Gems);
            yield return CheckScreen("run-one-life-failed", () => rc.Hud.ShowFailed(rc.Session, 500, true), problems);
            Assert.IsFalse(HasReviveButton(FindRt("Overlay")), "also with an ad ready");
            rc.Hud.CloseOverlay();

            // a plain level right after it does offer both revives again
            GameSession.CurrentLevelId = "lvl_001_08";
            yield return Load("Run");
            rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            yield return null;
            yield return FallUntilFailedPopup(rc);
            Assert.IsTrue(HasReviveButton(FindRt("Overlay")), "a Regular Run keeps its revive");
            Assert.AreEqual(RunSession.FellReason, FindRt("Reason", FindRt("Overlay")).GetComponent<Text>().text, "every game over names its reason");
            Report(problems);
        }

        [UnityTest]
        public IEnumerator NoPowerUpsLevelShowsNoPowerButtonsAndUsesNoUnit() { return NoPowerUpsAudit(100, false); }

        [UnityTest]
        public IEnumerator NoPowerUpsLevelSurvives130PercentTextAndLeftHandedLayout() { return NoPowerUpsAudit(130, true); }

        IEnumerator NoPowerUpsAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            GrantAllPowerUps(3);
            RunController.HeroOverride = LegendaryTestHero();   // a hero WITH free powers: they are off here too
            GameSession.CurrentLevelId = "lvl_001_14";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            Assert.AreEqual(SpecialLevelType.NoPowerUps, rc.Session.SpecialType);
            Assert.IsTrue(rc.Session.PowersOff);
            Assert.IsNull(rc.Session.Hero, "the hero's own power is off on this level");
            Assert.AreEqual(0, rc.Hud.Powers.ButtonCount, "no power button at all: neither bought nor hero");
            var problems = new List<string>();
            yield return CheckScreen("run-intro-no-powerups", () => { }, problems);
            RectTransform intro = FindRt("Intro");
            Assert.AreEqual("No Power-ups", intro.Find("Special").GetComponent<Text>().text);
            Assert.AreEqual(SpecialLevels.RuleText(SpecialLevelType.NoPowerUps), intro.Find("Rule").GetComponent<Text>().text);
            rc.Hud.SkipIntro();
            int frame = 0;
            rc.Input.ScriptedMove = () => SimInput.Right;
            rc.Input.ScriptedJump = () => frame % 45 == 0;
            for (frame = 1; frame <= 40; frame++) yield return null;
            // even a latched activation (a stray key, an automation script) reaches nothing
            foreach (PowerUp t in PowerUps.Implemented) rc.Input.LatchPower(t);
            for (frame = 41; frame <= 80; frame++) yield return null;
            Assert.AreEqual(0, rc.Session.State.PwUsed, "no activation reaches the simulation");
            // a power-up bought in the shop during the run does not bring a button either
            GameSession.Progress.GrantPowerUp("pw_flight", 2);
            for (frame = 81; frame <= 100; frame++) yield return null;
            Assert.AreEqual(0, rc.Hud.Powers.ButtonCount);
            foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.IsFalse(rt.name.StartsWith("Power") && rt.GetComponent<Button>() != null, "a power button exists: " + rt.name);
            yield return CheckScreen("run-no-powerups-hud", () => { }, problems);
            rc.Session.SettlePowerUps(GameSession.Progress);
            Assert.AreEqual(5, GameSession.Progress.PowerUpCount("pw_flight"), "no unit was used (3 granted + 2 bought)");
            Assert.AreEqual(3, GameSession.Progress.PowerUpCount("pw_shield"));
            Report(problems);
        }
    }
}
