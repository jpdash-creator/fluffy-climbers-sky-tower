using System.Collections;
using System.Collections.Generic;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static FluffyClimbers.Tests.UxHarness;

namespace FluffyClimbers.Tests
{
    /// <summary>Critical UX (owner 2026-12-19): the failed LEVEL pop-up with what it pays (coins, stars, clear line) fits on every aspect, also at 130 percent text and left-handed.</summary>
    public partial class CriticalUxLayoutTests
    {
        [UnityTest]
        public IEnumerator FailedLevelPopupWithPayoutSitsCleanlyOnEveryAspect() { return FailedLevelAudit(100, false); }

        [UnityTest]
        public IEnumerator FailedLevelPopupWithPayoutSurvives130PercentTextAndLeftHandedLayout() { return FailedLevelAudit(130, true); }

        IEnumerator FailedLevelAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            GameSession.Progress.AddGems(500);
            var problems = new List<string>();
            GameSession.CurrentLevelId = "lvl_001_03";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            yield return null;
            rc.enabled = false;
            rc.Session.State.Grounded = false;
            rc.Session.State.Y = Fx.FromInt(-200);
            rc.Session.Step(0);
            Assert.IsTrue(rc.Session.Over);
            var cleared = new FailedRunInfo { Valid = true, Coins = 1230, Percent = 75, StarsInRun = 3, StarsGained = 2, CountsAsClear = true };
            var notCleared = new FailedRunInfo { Valid = true, Coins = 60, Percent = 50, StarsInRun = 1, StarsGained = 0, CountsAsClear = false };
            yield return CheckScreen("run-failed-level-cleared", () => rc.Hud.ShowFailed(rc.Session, 500, true, cleared), problems);
            Assert.IsNotNull(FindRt(RunHud.CoinNoteName, FindRt("Overlay")), "the payout note is there");
            yield return CheckScreen("run-failed-level-not-cleared", () => rc.Hud.ShowFailed(rc.Session, 500, true, notCleared), problems);
            var limited = new FailedRunInfo { Valid = true, Coins = 0, Percent = 75, StarsInRun = 2, StarsGained = 1, CountsAsClear = true, DailyLimitReached = true };
            int[] percents = { 25, 25, 50, 75 };
            foreach (int stars in new[] { 0, 1, 2, 3 })
            {
                var info = new FailedRunInfo { Valid = true, Coins = 1230, Percent = percents[stars], StarsInRun = stars, StarsGained = stars, CountsAsClear = stars >= 2 };
                yield return CheckScreen("run-failed-level-" + stars + "-stars", () => rc.Hud.ShowFailed(rc.Session, 500, true, info), problems);
            }
            var tooShort = new FailedRunInfo { Valid = true, Coins = 0, Percent = 25, StarsInRun = 0, StarsGained = 0, TooShortForCoins = true };
            yield return CheckScreen("run-failed-level-0-stars-short", () => rc.Hud.ShowFailed(rc.Session, 500, true, tooShort), problems);
            var fifteen = new FailedRunInfo { Valid = true, Coins = 20, Percent = 15, StarsInRun = 0, StarsGained = 0 };
            yield return CheckScreen("run-failed-level-0-stars-15", () => rc.Hud.ShowFailed(rc.Session, 500, true, fifteen), problems);
            var twentyFive = new FailedRunInfo { Valid = true, Coins = 30, Percent = 25, StarsInRun = 0, StarsGained = 0 };
            yield return CheckScreen("run-failed-level-0-stars-25", () => rc.Hud.ShowFailed(rc.Session, 500, true, twentyFive), problems);
            var repeat = new FailedRunInfo { Valid = true, Coins = 30, Percent = 40, StarsInRun = 3, StarsGained = 0, CountsAsClear = true };
            yield return CheckScreen("run-failed-level-repeat", () => rc.Hud.ShowFailed(rc.Session, 500, true, repeat), problems);
            yield return CheckScreen("run-failed-level-daily-limit", () => rc.Hud.ShowFailed(rc.Session, 500, true, limited), problems);
            Assert.IsNotNull(FindRt(RunHud.CoinNoteName, FindRt("Overlay")));
            // the level-complete card with the same note
            rc.Session.State.Y = Fx.FromInt(0);
            var limitedReward = new FluffyClimbers.Economy.RewardResult { DailyLimitReached = true, Stars = 3 };
            yield return CheckScreen("run-results-daily-limit", () => rc.Hud.ShowResults(rc.Session, limitedReward, true, false), problems);
            Assert.IsNotNull(FindRt(RunHud.DailyLimitLineName, FindRt("Overlay")), "the results card names the daily limit");
            // results with a percent below 100 (repeat 50, first time 2 stars 75): the grey "Paid at P%" line, then the full-rate card has none
            var repeatReward = new FluffyClimbers.Economy.RewardResult { Stars = 3, PayPercent = 50 };
            yield return CheckScreen("run-results-paid-at-percent", () => rc.Hud.ShowResults(rc.Session, repeatReward, true, false), problems);
            Assert.IsNotNull(FindRt(RunHud.PayPercentLineName, FindRt("Overlay")), "the results card names the paid percent");
            var firstTwoStars = new FluffyClimbers.Economy.RewardResult { Stars = 2, PayPercent = 75, FirstClear = true };
            yield return CheckScreen("run-results-paid-at-75", () => rc.Hud.ShowResults(rc.Session, firstTwoStars, true, false), problems);
            var fullReward = new FluffyClimbers.Economy.RewardResult { Stars = 3, PayPercent = 100, FirstClear = true };
            yield return CheckScreen("run-results-paid-in-full", () => rc.Hud.ShowResults(rc.Session, fullReward, true, false), problems);
            Assert.IsNull(FindRt(RunHud.PayPercentLineName, FindRt("Overlay")), "no percent line at 100");
            yield return CheckScreen("run-failed-level-dimmed", () => { rc.Hud.ShowFailed(rc.Session, 0, false, cleared); rc.Hud.ShowAdNotReady(); }, problems);
            Report(problems);
        }
    }
}
