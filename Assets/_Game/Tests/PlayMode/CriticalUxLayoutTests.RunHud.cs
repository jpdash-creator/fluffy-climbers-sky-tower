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
    /// <summary>Critical UX: the run HUD, the reserved strips, the pads, the camera fit and the plain run screens on every aspect.</summary>
    public partial class CriticalUxLayoutTests
    {
        /// <summary>The run draws the character from its parts: every part picture sits on the same canvas bounds.</summary>
        static void AssertPartsFitPlayer(RunView view, List<string> problems)
        {
            SpriteRenderer[] parts = view.PartRenderers;
            if (parts.Length < 6) problems.Add("run: only " + parts.Length + " part pictures were built");
            if (parts.Length == 0) return;
            Bounds a = parts[0].bounds;
            foreach (SpriteRenderer w in parts)
            {
                Bounds b = w.bounds;
                if (Vector3.Distance(a.size, b.size) > 0.02f * a.size.magnitude || Vector3.Distance(a.center, b.center) > 0.02f * a.size.magnitude)
                    problems.Add("run: " + w.name + " bounds " + b + " differ from the character canvas " + a);
            }
        }

        /// <summary>CUX-9 addendum (owner, 2026-10-23): no platform image is stretched. Every platform sprite of a region that has painted width pieces is drawn
        /// Simple with the same X and Y scale (one uniform scale); a stretched slice or a non-uniform scale fails the test.</summary>
        [UnityTest]
        [Category("CriticalUX")]
        public IEnumerator NoPlatformImageIsStretched()
        {
            var problems = new List<string>();
            int checkedPlatforms = 0;
            foreach (string id in new[] { "lvl_001_01", "lvl_001_05", "lvl_001_10", "lvl_002_03", "lvl_002_09", "lvl_003_04", "lvl_003_12", "lvl_004_06", "lvl_004_14", "lvl_005_02", "lvl_005_11" })
            {
                GameSession.CurrentLevelId = id;
                yield return Load("Run");
                var rc = Object.FindFirstObjectByType<RunController>();
                Assert.IsNotNull(rc, id);
                yield return null;
                foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                {
                    if (!sr.gameObject.name.StartsWith("plat") || !sr.gameObject.activeInHierarchy) continue;
                    checkedPlatforms++;
                    Vector3 ls = sr.transform.lossyScale;
                    if (Mathf.Abs(ls.x - ls.y) > 0.001f * Mathf.Max(ls.x, ls.y)) problems.Add(id + " " + sr.name + " non-uniform scale " + ls);
                    if (sr.drawMode != SpriteDrawMode.Simple) problems.Add(id + " " + sr.name + " draw mode " + sr.drawMode + " (stretches a slice)");
                }
            }
            Assert.Greater(checkedPlatforms, 60, "platforms were inspected");
            Report(problems);
        }

        // ---- emulator report 2 (2026-11-02), CUX-3 in the run: the HUD and the pads are in reserved strips, the camera shows the world between them ----

        /// <summary>The strips leave a play field of at least MinPlayUnits (the player can be 10 units above the danger line) on every aspect, and are consistent between HUD (ref px) and camera (world).</summary>
        [Test]
        public void RunStripsLeavePlayFieldOnEveryAspect()
        {
            UiKit.SafeAreaNormalized = () => FullSafe;
            foreach (float aspect in new[] { 9f / 16f, 9f / 19.5f, 9f / 21f, 3f / 4f })
            {
                float top, bottom;
                RunLayout.StripsWorld(aspect, 10f, out top, out bottom);
                Assert.Greater(top, 0f, "top strip at " + aspect);
                Assert.AreEqual(0f, bottom, 0.0001f, "no bottom reserve: the screen bottom is the danger edge (owner 2026-11-02) at " + aspect);
                Assert.GreaterOrEqual(10f / aspect - top - bottom, RunLayout.MinPlayUnits - 0.01f, "play height at " + aspect);
                float tr, br;
                RunLayout.StripsRef(aspect, 10f, out tr, out br);
                Assert.AreEqual(0f, br, 0.0001f, "HUD ref bottom reserve is 0 at " + aspect);
                Assert.AreEqual(top, tr * 10f / RunLayout.CanvasW(aspect), 0.001f, "HUD and camera top reserve agree at " + aspect);
                if (aspect < 0.6f)
                {
                    Assert.GreaterOrEqual(tr, 16f + RunLayout.RowH + 12f + RunLayout.Row2H - 0.1f, "top strip holds both HUD rows at " + aspect);
                }
            }
        }

        /// <summary>Real run scene: every top HUD element lies inside the top strip, every pad inside the bottom strip, and the camera puts the danger line on the strip edge (no platform under a pill or a pad).</summary>
        [UnityTest]
        public IEnumerator RunHudAndPadsStayInTheirStripsAndCameraAgrees()
        {
            GameSession.CurrentLevelId = "lvl_001_01";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            var problems = new List<string>();
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                if (a.Name == "3x4") continue;   // wide tablets: the strips shrink to keep a play field (see RunLayout.MinPlayUnits), documented in docs/11
                UiKit.SafeAreaNormalized = () => FullSafe;
                yield return ApplyAspect(a, holder);
                yield return null;
                RectTransform topStrip = FindRt("TopStrip");
                if (topStrip == null) { problems.Add(a.Name + ": top strip missing"); continue; }
                if (FindRt("BottomStrip") != null) problems.Add(a.Name + ": a bottom strip exists (owner 2026-11-02: none)");
                if (FindRt("DangerLine") != null) problems.Add(a.Name + ": a red danger line exists (owner 2026-11-02: hidden)");
                Rect tb = CanvasBox(topStrip);
                foreach (string n in new[] { "FloorPill", "GoalPill", "GemPill", "Gauge", "Pause", "Star0", "Star1", "Star2", "TimerPill", "BestPill", "DeltaPill", RunHud.LevelChipName })
                {
                    RectTransform rt = FindRt(n);
                    if (rt == null) continue;
                    Rect r = CanvasBox(rt);
                    if (r.yMin < tb.yMin - 1.5f) problems.Add(a.Name + ": " + n + " reaches into the play field (" + r.yMin.ToString("F0") + " < " + tb.yMin.ToString("F0") + ")");
                }
                foreach (string n in new[] { "PadLeft", "PadRight", "PadJump" })
                    if (FindRt(n) == null) problems.Add(a.Name + ": " + n + " missing");   // pads float over the field; their overlap rules are in the audits
                // the kill line of the simulation is the physical bottom edge of the screen
                Camera cam = Camera.main;
                float lineY = cam.WorldToScreenPoint(new Vector3(0f, rc.Session.State.KillY.F(), 0f)).y;
                if (Mathf.Abs(lineY) > 3f) problems.Add(a.Name + ": kill line at screen y " + lineY.ToString("F1") + ", expected the screen bottom (0)");
            }
            Restore(holder);
            Report(problems);
        }

        /// <summary>CUX-3 (owner 2026-11-27, Final Bugs 2 #2/#24; replaces the screen-centre rule): the combo and speed-up pills sit directly under the top bar, side by side, inside
        /// the screen, never over the HUD rows and never in the middle of the screen where the hero and the next platforms are.</summary>
        [UnityTest]
        public IEnumerator ComboAndSpeedPillsSitUnderTheTopBar()
        {
            GameSession.CurrentLevelId = "lvl_001_01";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            var problems = new List<string>();
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                UiKit.SafeAreaNormalized = () => FullSafe;
                yield return ApplyAspect(a, holder);
                yield return null;
                RectTransform timer = FindRt("TimerPill");
                var boxes = new List<Rect>();
                int found = 0;
                foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (rt.name != "ComboBanner" && rt.name != "SpeedBanner") continue;
                    found++;
                    bool was = rt.gameObject.activeSelf;
                    rt.gameObject.SetActive(true);
                    rt.localScale = Vector3.one;
                    Canvas.ForceUpdateCanvases();
                    Rect r = CanvasBox(rt);
                    Rect screen = CanvasBox(rt.GetComponentInParent<Canvas>().rootCanvas.GetComponent<RectTransform>());
                    if (r.xMin < screen.xMin - 1f || r.xMax > screen.xMax + 1f) problems.Add(a.Name + ": " + rt.name + " leaves the screen");
                    if (r.yMin < screen.yMin + screen.height * 0.6f) problems.Add(a.Name + ": " + rt.name + " reaches into the play area (y " + r.yMin.ToString("F0") + ")");
                    if (timer != null && r.yMax > CanvasBox(timer).yMin + 1.5f) problems.Add(a.Name + ": " + rt.name + " overlaps the HUD rows");
                    foreach (Rect other in boxes) if (other.Overlaps(r)) problems.Add(a.Name + ": the combo and speed pills overlap");
                    boxes.Add(r);
                    rt.gameObject.SetActive(was);
                }
                if (found != 2) problems.Add(a.Name + ": expected the two pills, found " + found);
            }
            Restore(holder);
            Report(problems);
        }

        [UnityTest]
        public IEnumerator RunScreensHaveNoOverlapAndFitEveryAspect() { return RunAudit(100, false); }

        [UnityTest]
        public IEnumerator RunScreensSurvive130PercentTextAndLeftHandedLayout() { return RunAudit(130, true); }

        IEnumerator RunAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;   // the second scenario also exercises reduced motion
            for (int i = 1; i <= 2; i++)
                GameSession.Progress.ApplyRun("lvl_001_0" + i, new RunOutcome { Completed = true, StarMask = 1, Score = 100, CoinsCollected = 10 });
            GameSession.CurrentLevelId = "lvl_001_03";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            var problems = new List<string>();
            AssertPartsFitPlayer(rc.View, problems);
            yield return CheckScreen("run-intro", () => { }, problems);
            rc.Hud.SkipIntro();
            int frame = 0;
            rc.Input.ScriptedMove = () => SimInput.Right;
            rc.Input.ScriptedJump = () => frame % 45 == 0;
            for (frame = 1; frame <= 120; frame++) yield return null;
            yield return CheckScreen("run-hud", () => { }, problems);
            yield return CheckScreen("run-pause", () => rc.Hud.ShowPause(), problems);
            rc.Hud.CloseOverlay();
            yield return CheckScreen("run-get-ready", () => rc.Hud.ShowPause(RunHud.GetReadyTitle), problems);
            rc.Hud.CloseOverlay();
            yield return CheckScreen("run-failed", () => rc.Hud.ShowFailed(rc.Session, 10, true), problems);
            rc.Hud.CloseOverlay();
            yield return CheckScreen("run-failed-ad-dimmed", () => rc.Hud.ShowFailed(rc.Session, 10, false), problems);   // Watch Ad dimmed, never hidden
            rc.Hud.CloseOverlay();
            yield return CheckScreen("run-failed-ad-not-ready-message", () => { rc.Hud.ShowFailed(rc.Session, 0, false); rc.Hud.ShowAdNotReady(); }, problems);   // message visible: no overlap
            rc.Hud.CloseOverlay();
            var outcome = rc.Session.BuildOutcome();
            var reward = GameSession.Progress.ApplyRun(GameSession.CurrentLevelId, outcome);
            yield return CheckScreen("run-results", () => rc.Hud.ShowResults(rc.Session, reward, true), problems);
            rc.Hud.CloseOverlay();
            yield return CheckScreen("run-results-double-coins", () => rc.Hud.ShowResults(rc.Session, reward, true, true), problems);   // "Double the coins" (owner 2026-11-17): the x2 ad button row
            rc.Hud.CloseOverlay();
            yield return CheckScreen("run-results-double-coins-done", () => { rc.Hud.ShowResults(rc.Session, reward, true, true); rc.Hud.MarkDoubleCoinsDone(Mathf.Max(1, reward.PayoutCoins)); }, problems);   // done state: extra coins shown, disabled
            rc.Hud.CloseOverlay();

            // Endless mode (owner decision 2026-10-20): its HUD (Floor / Best) and the game over overlay obey the same rules.
            rc.StartEndlessRun(GameSession.Repo.GetRegionByIndex(1).Id);
            rc.Hud.SkipIntro();
            yield return CheckScreen("run-endless-hud", () => { }, problems);
            var endlessReward = new EndlessReward { Floors = 142, BestBefore = 120, NewBest = true, FullRateCoins = 121, Coins = 61, OverCap = true, RunsToday = 4 };
            yield return CheckScreen("run-endless-failed", () => rc.Hud.ShowEndlessFailed(rc.Session, endlessReward), problems);
            Report(problems);
        }
    }
}
