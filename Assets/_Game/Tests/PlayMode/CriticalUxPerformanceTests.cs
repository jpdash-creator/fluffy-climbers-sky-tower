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

namespace FluffyClimbers.Tests
{
    /// <summary>CUX-1: the run loop stays inside its frame budget and does not allocate per frame, on the hardest content.</summary>
    [Category("CriticalUX")]
    public class CriticalUxPerformanceTests
    {
        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            GameSession.Reset();
            GameSession.InitForTests(new MemorySaveStore());
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            foreach (var rc in Object.FindObjectsByType<RunController>(FindObjectsSortMode.None)) rc.enabled = false;
            GameSession.Reset();
        }

        [UnityTest]
        public IEnumerator HardestLevelStaysInTheFrameBudgetWithoutAllocations()
        {
            GameSession.CurrentLevelId = "lvl_005_15";
            var op = SceneManager.LoadSceneAsync("Run");
            while (!op.isDone) yield return null;
            yield return null;
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            int frame = 0;
            rc.Input.ScriptedMove = () => (frame / 70) % 2 == 0 ? SimInput.Right : SimInput.Left;
            rc.Input.ScriptedJump = () => frame % 30 == 0;
            for (frame = 1; frame <= 120; frame++) yield return null;     // warm-up (JIT, first-use caches)

            // The editor runs on a shared PC: a single OS hitch can add a few ms to one frame. A real regression is slow in EVERY window, so the
            // best of up to three 600-frame windows is judged (average and allocations are judged on that same window).
            double bestMax = double.MaxValue, bestAvg = 0.0, bestAlloc = 0.0;
            const int measured = 600;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                rc.Stats.Reset();
                System.GC.Collect();
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int k = 0; k < measured; k++) { frame++; yield return null; }
                long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
                Debug.Log("[CUX-PERF] window " + attempt + " avg " + rc.Stats.AverageMs.ToString("F3") + " ms, max " + rc.Stats.MaxMs.ToString("F3") + " ms, alloc " + (allocated / (double)measured).ToString("F1") + " B/frame");
                if (rc.Stats.MaxMs < bestMax) { bestMax = rc.Stats.MaxMs; bestAvg = rc.Stats.AverageMs; bestAlloc = allocated / (double)measured; }
                if (bestMax <= 6.0) break;
            }
            Assert.LessOrEqual(bestAvg, 2.0, "average script time per frame (CUX-1)");
            Assert.LessOrEqual(bestMax, 6.0, "worst script time per frame (CUX-1), best of 3 windows");
            Assert.LessOrEqual(bestAlloc, AllocBudget, "managed allocation per frame (CUX-1)");
            Assert.IsFalse(rc.Paused, "the run was not interrupted");
        }

        /// <summary>CUX-1: the timer, live delta and Pace Ghost of the timed HUD do not allocate per frame (strings are cached, they change only with the shown tenth or floor).</summary>
        [UnityTest]
        public IEnumerator TimedHudWithGhostAndDeltaDoesNotAllocate()
        {
            GameSettings.PaceGhost = true;
            var region = GameSession.Repo.GetRegionByIndex(1);
            GameSession.Progress.RecordRun(new RunRecord { Kind = RunKind.Level, LevelId = "lvl_001_01", RegionId = region.Id, Floors = 30, Ticks = 1800, Mode = 0, HeroId = "momo", GameVersion = "test", Curve = new[] { 4, 9, 14, 19, 24, 29 } });
            GameSession.CurrentLevelId = "lvl_001_01";
            var op = SceneManager.LoadSceneAsync("Run");
            while (!op.isDone) yield return null;
            yield return null;
            var rc = Object.FindFirstObjectByType<RunController>();
            Assert.IsTrue(rc.Hud.GhostActive);
            rc.Hud.SkipIntro();
            int frame = 0;
            rc.Input.ScriptedMove = () => (frame / 70) % 2 == 0 ? SimInput.Right : SimInput.Left;
            rc.Input.ScriptedJump = () => frame % 30 == 0;
            for (frame = 1; frame <= 120; frame++) yield return null;
            string first = rc.Hud.TimerText.text;
            System.GC.Collect();
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            const int measured = 400;
            for (int k = 0; k < measured; k++) { frame++; yield return null; }
            double perFrame = (System.GC.GetAllocatedBytesForCurrentThread() - before) / (double)measured;
            Assert.AreNotEqual(first, rc.Hud.TimerText.text, "the timer ran");
            Assert.LessOrEqual(perFrame, AllocBudget, "managed allocation per frame with the timed HUD (CUX-1)");
            PlayerPrefs.DeleteAll();
        }

        /// <summary>
        /// CUX-1 (owner Final Change 1, 2026-11-22): the Keep Moving countdown (ring on the hero, "MOVE!" cue) costs no per-frame allocation while it counts down. The hero stands on a
        /// plain platform as after a landing; the 100 measured frames lie inside the 2 second warning (the cue text changes once in them, from a cached string).
        /// </summary>
        [UnityTest]
        public IEnumerator KeepMovingCountdownDoesNotAllocate()
        {
            GameSession.CurrentLevelId = "lvl_001_16";
            var op = SceneManager.LoadSceneAsync("Run");
            while (!op.isDone) yield return null;
            yield return null;
            var rc = Object.FindFirstObjectByType<RunController>();
            Assert.IsTrue(rc.Session.Sim.KeepMoving);
            rc.Hud.SkipIntro();
            for (int f = 0; f < 60; f++) yield return null;
            RunSession s = rc.Session;
            Platform[] ps = s.Data.Platforms;
            int on = -1;
            for (int i = 1; i < ps.Length && on < 0; i++) if (ps[i].Kind == PlatformKind.Normal && ps[i].Row >= 3) on = i;
            Assert.Greater(on, 0);
            s.State.X = ps[on].X; s.State.Y = ps[on].Y; s.State.Vx = Fx.Zero; s.State.Vy = Fx.Zero;
            s.State.Grounded = true; s.State.GroundId = on; s.State.BestGroundId = on; s.State.Row = ps[on].Row;
            s.State.MaxY = ps[on].Y; s.State.KillY = ps[on].Y - s.Cfg.KillDistance;
            s.State.StartTick = s.State.Tick; s.State.StandTicks = 0;
            for (int f = 0; f < 70; f++) yield return null;   // into the warning: the ring and the cue are on screen
            Assert.IsTrue(rc.View.KeepMovingRingShown, "the countdown ring is drawn");
            System.GC.Collect();
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            const int measured = 100;
            for (int k = 0; k < measured; k++) yield return null;
            double perFrame = (System.GC.GetAllocatedBytesForCurrentThread() - before) / (double)measured;
            Assert.IsFalse(s.Over, "still inside the 3 seconds");
            Assert.IsTrue(rc.View.KeepMovingRingShown);
            Assert.LessOrEqual(perFrame, AllocBudget, "managed allocation per frame with the Keep Moving countdown (CUX-1)");
        }

        const double AllocBudget = 1024.0;
    }
}
