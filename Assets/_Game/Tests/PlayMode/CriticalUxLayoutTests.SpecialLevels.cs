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
    /// <summary>Critical UX: the special level types (tile badge, level pop-up, run intro, One Life, No Power-ups, Keep Moving) and the level chip in the top strip.</summary>
    public partial class CriticalUxLayoutTests
    {
        // ---- special level types (owner Final Change 1, 2026-11-22): tile badge, level popup, run intro, One Life (no revive), No Power-ups (no buttons), Keep Moving (ring + cue) ----
        // Region 1 placement (Final Change 6): L6 No Wall Touch, L8 Sky Hoops, L9 One Life, L12 Rival Race, L14 No Power-ups, L16 Keep Moving, L21 Sprint and Rest, L24 Sky Hoops (Combo Gates was retired 2026-11-26).

        [UnityTest]
        public IEnumerator SpecialLevelTilesAndPopupsFitEveryAspect() { return SpecialLevelMetaAudit(100); }

        [UnityTest]
        public IEnumerator SpecialLevelTilesAndPopupsSurvive130PercentText() { return SpecialLevelMetaAudit(130); }

        IEnumerator SpecialLevelMetaAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            int mode = GameSettings.Difficulty;
            for (int i = 1; i <= 23; i++)   // levels 1 to 24 are open on the selected setting (24 is the last special level; 25 stays locked so no region unlock pops up)
                GameSession.Progress.ApplyRun("lvl_001_" + i.ToString("D2"), new RunOutcome { Completed = true, StarMask = 7, Score = 100, CoinsCollected = 10, Mode = mode });
            // A medal on two two-digit tiles (16 carries the special badge, 20 the gem badge): the medal is the top left corner pip and must stay clear of the number at 130 percent text.
            string[] medalLevels = { "lvl_001_16", "lvl_001_20" };
            foreach (string id in medalLevels)
            {
                RunRecord fast = TimedRun(id, GameSession.Repo.GetRegionByIndex(1).Id, 120, 3600);   // 2.0 plat/s: above the bronze line of every setting
                fast.Mode = mode;
                GameSession.Progress.RecordRun(fast);
                Assert.AreNotEqual(MedalLevel.None, GameSession.Progress.Medal(id, mode), id + ": the fast run earned a medal (medal targets are loaded)");
            }
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
            var levels = GameSession.Repo.LevelsOf(r1.Id);
            var problems = new List<string>();
            yield return CheckScreen("levels-special-badges", () => meta.ShowLevels(r1), problems);

            // Tiles: a badge on exactly the nine special levels of 1 to 24, never next to a gem badge, labelled, a corner pip to the right of the level number and clear of the medal and
            // the stars (CUX-3, CUX-6). The gem badge of the gem levels follows the same corner rule.
            meta.ShowLevels(r1);
            yield return null;
            yield return null;   // the path is laid out one frame after the screen opens
            Canvas.ForceUpdateCanvases();
            Rect pathView = CanvasBox(FindRt("PathViewport"));
            int badges = 0, gemBadges = 0, medalBadges = 0;
            foreach (LevelDef level in levels)
            {
                if (level.Index > 24) continue;
                RectTransform node = FindRt("Level" + level.Index);
                Assert.IsNotNull(node, "level node " + level.Index);
                Transform badge = node.Find(MetaController.SpecialBadgeName);
                SpecialLevelType type = level.SpecialType;
                Transform medalPip = node.Find(MetaController.MedalBadgeName);
                if (medalPip != null)
                {
                    // the mirrored corner pip (MetaController.CornerPipPositionLeft): left of the number's own box, inside the height of the tile, inside the scroll view
                    medalBadges++;
                    Rect tile = CanvasBox(node), mb = CanvasBox((RectTransform)medalPip);
                    Text num = node.Find("Num") != null ? node.Find("Num").GetComponent<Text>() : null;
                    if (num != null)
                    {
                        float numberLeft = tile.center.x - num.preferredWidth * node.localScale.x * 0.5f;
                        Assert.LessOrEqual(mb.xMax, numberLeft + 1f, "level " + level.Index + ": the medal ends left of the level number (number starts " + numberLeft.ToString("F0") + ", medal ends " + mb.xMax.ToString("F0") + ")");
                    }
                    Assert.IsTrue(mb.yMax <= tile.yMax + 1f && mb.yMin >= tile.yMin - 1f, "level " + level.Index + ": the medal stays inside the height of the tile (the stars of the next row are above it)");
                    Assert.IsTrue(mb.xMin >= pathView.xMin - 1f && mb.xMax <= pathView.xMax + 1f, "level " + level.Index + ": the medal is inside the path view");
                }
                Transform pip = badge != null ? badge : node.Find(MetaController.GemBadgeName);
                if (pip != null)
                {
                    // the corner pip rule (MetaController.CornerPipPosition): right of the number's own box at this text size, inside the height of the tile, inside the scroll view
                    Rect tile = CanvasBox(node), pb = CanvasBox((RectTransform)pip);
                    Text num = node.Find("Num") != null ? node.Find("Num").GetComponent<Text>() : null;
                    if (num != null)
                    {
                        float numberRight = tile.center.x + num.preferredWidth * node.localScale.x * 0.5f;
                        Assert.GreaterOrEqual(pb.xMin, numberRight - 1f, "level " + level.Index + ": the " + pip.name + " starts right of the level number (number ends " + numberRight.ToString("F0") + ", badge starts " + pb.xMin.ToString("F0") + ")");
                    }
                    Assert.IsTrue(pb.yMax <= tile.yMax + 1f && pb.yMin >= tile.yMin - 1f, "level " + level.Index + ": the " + pip.name + " stays inside the height of the tile (the stars of the next row are above it)");
                    Assert.IsTrue(pb.xMin >= pathView.xMin - 1f && pb.xMax <= pathView.xMax + 1f, "level " + level.Index + ": the " + pip.name + " is inside the path view");
                    if (badge == null) gemBadges++;
                }
                if (type == SpecialLevelType.None) { Assert.IsNull(badge, "level " + level.Index + " is a Regular Run: no special badge"); continue; }
                badges++;
                Assert.IsNotNull(badge, "level " + level.Index + " is a " + SpecialLevels.Name(type) + " level: badge on the tile");
                Assert.IsNull(node.Find(MetaController.GemBadgeName), "a special level is never a gem level");
                string spoken = badge.GetComponent<A11yLabel>().Text;
                StringAssert.Contains(SpecialLevels.Name(type), spoken);
                StringAssert.Contains(SpecialLevels.RuleText(type), spoken);
                StringAssert.Contains(SpecialLevels.Name(type), node.GetComponent<A11yLabel>().Text, "the tile itself names the type too");
                Transform paintedIcon = badge.Find("Icon");   // Final Change 6: the painted types carry their own round icon, the others the letter glyph (never colour alone)
                if (paintedIcon != null) Assert.IsNotNull(paintedIcon.GetComponent<Image>().sprite, "level " + level.Index + ": the painted " + SpecialLevels.Name(type) + " icon has its sprite");
                else Assert.AreEqual(SpecialLevels.Glyph(type), badge.Find("Glyph").GetComponent<Text>().text, "the type's own glyph (never colour alone)");
                Rect bb = CanvasBox((RectTransform)badge);
                Transform medal = node.Find(MetaController.MedalBadgeName);
                if (medal != null) Assert.IsFalse(CanvasBox((RectTransform)medal).Overlaps(bb), "level " + level.Index + ": badge over the medal");
                for (int s = 0; s < 3; s++)
                {
                    Transform star = node.Find("S" + s);
                    if (star != null) Assert.IsFalse(CanvasBox((RectTransform)star).Overlaps(bb), "level " + level.Index + ": badge over star " + s);
                }
            }
            Assert.AreEqual(SpecialLevels.Count + 1, badges, "one tile per special level among the open levels 1 to 24: seven types, Sky Hoops twice (Boss Rise was removed 2026-11-26)");
            Assert.AreEqual(medalLevels.Length, medalBadges, "the two-digit tiles 16 and 20 show their medal");
            if (GameSession.Art != null && GameSession.Art.GemIcon != null) Assert.AreEqual(4, gemBadges, "the open gem levels 5, 10, 15 and 20 carry the gem badge");

            // Popups: the type name is the second line of the title, its one-sentence rule sits between the goal and the stars; nothing overlaps on any aspect.
            foreach (LevelDef level in levels)
            {
                SpecialLevelType type = level.SpecialType;
                if (type == SpecialLevelType.None || level.Index > 24) continue;   // level 25 stays locked here (no popup)
                LevelDef l = level;
                yield return CheckScreen("level-popup-special-" + type, () => { meta.ShowLevels(r1); meta.OnLevelTapped(l); }, problems);
                RectTransform panel = FindRt("Popup").Find("Panel") as RectTransform;
                Text titleText = panel.Find("Title").GetComponent<Text>(), ruleText = panel.Find("Rule").GetComponent<Text>();
                Assert.AreEqual("Level " + l.Index + "\n" + SpecialLevels.Name(type), titleText.text, "the title names the level and its special type");
                Assert.AreEqual(MetaController.SpecialPopupTitleFont, titleText.fontSize, "the two-line title keeps one fixed size at every text scale");
                Assert.GreaterOrEqual(titleText.fontSize, UiKit.MinBodyTextPx - 1f);
                LevelSpec spec = LevelSpecFactory.Build(l, r1);
                Assert.AreEqual(RunSession.GoalRule(spec), ruleText.text);
                Assert.AreEqual(SpecialLevels.RuleText(type), ruleText.text);
                Assert.AreEqual(RunSession.DescribeGoal(spec), panel.Find("Goal").GetComponent<Text>().text);
                Canvas.ForceUpdateCanvases();
                // stacked top to bottom with real gaps: the boxes of title, goal, rule and stars do not intersect, and each text fits the height of its own box
                Rect titleBox = CanvasBox(titleText.rectTransform), goalBox = CanvasBox((RectTransform)panel.Find("Goal")), ruleBox = CanvasBox(ruleText.rectTransform), starBox = CanvasBox((RectTransform)panel.Find("Star0"));
                Assert.IsTrue(titleBox.yMin >= goalBox.yMax - 1f, type + ": the goal line starts below the title box");
                Assert.IsTrue(goalBox.yMin >= ruleBox.yMax + 1f, type + ": the rule starts below the goal line");
                Assert.IsTrue(ruleBox.yMin >= starBox.yMax + 1f, type + ": the stars start below the rule");
                Assert.LessOrEqual(titleText.preferredHeight, titleBox.height + 1f, type + ": the two title lines fit the title box");
                Assert.LessOrEqual(panel.Find("Goal").GetComponent<Text>().preferredHeight, goalBox.height + 1f, type + ": the goal fits its line (one line at this text size)");
                Assert.LessOrEqual(ruleText.preferredHeight, ruleBox.height + 6f, type + ": the rule fits its two-line box");
            }
            meta.ShowLevels(r1);
            meta.OnLevelTapped(levels[0]);
            yield return null;
            RectTransform plain = FindRt("Popup").Find("Panel") as RectTransform;
            Assert.AreEqual("Level " + levels[0].Index, plain.Find("Title").GetComponent<Text>().text, "a Regular Run keeps the plain title");
            Assert.IsNull(plain.Find("Rule"), "a Regular Run has no rule line");
            Report(problems);
        }

        /// <summary>
        /// Puts the hero of a running session onto a plain platform a few rows up, as if he had just landed there after his first jump (test helper for the Keep Moving timer:
        /// a plain platform cannot throw, drop or carry him, and the danger line is a full kill distance below, so only the timer can end the run in the next 3 seconds).
        /// </summary>
        static int StandOnAPlainPlatform(RunSession s)
        {
            Platform[] ps = s.Data.Platforms;
            for (int i = 1; i < ps.Length; i++)
            {
                if (ps[i].Kind != PlatformKind.Normal || ps[i].Row < 3) continue;
                s.State.X = ps[i].X; s.State.Y = ps[i].Y; s.State.Vx = Fx.Zero; s.State.Vy = Fx.Zero;
                s.State.Grounded = true; s.State.GroundId = i; s.State.BestGroundId = i; s.State.Row = ps[i].Row;
                s.State.MaxY = ps[i].Y; s.State.KillY = ps[i].Y - s.Cfg.KillDistance;
                s.State.StartTick = s.State.Tick; s.State.StandTicks = 0;
                return i;
            }
            return -1;
        }

        static bool HasReviveButton(RectTransform overlay)
        {
            foreach (Button b in overlay.GetComponentsInChildren<Button>(false))
                if (b.name.IndexOf("revive", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // ---- owner 2026-11-26: ALL level text (Gates, Rings, Rival, Shelter, Keep Moving) sits in ONE dark glass chip in the top strip, right beside the run timer ----

        static readonly string[] LevelChipLevels = { "lvl_001_08", "lvl_001_12", "lvl_001_16", "lvl_001_21" };   // Sky Hoops, Rival Race, Keep Moving, Sprint and Rest

        [UnityTest]
        public IEnumerator LevelChipSitsInTheTopStripNextToTheTimerOnEveryAspect() { return LevelChipAudit(100, false); }

        [UnityTest]
        public IEnumerator LevelChipSurvives130PercentTextLeftHandedAndReducedMotion() { return LevelChipAudit(130, true); }

        IEnumerator LevelChipAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            var problems = new List<string>();
            var holder = new RenderTexture[1];
            foreach (string levelId in LevelChipLevels)
            {
                GameSession.CurrentLevelId = levelId;
                yield return Load("Run");
                var rc = Object.FindFirstObjectByType<RunController>();
                rc.Hud.SkipIntro();
                for (int f = 0; f < 5; f++) yield return null;
                foreach (UxAspect a in Aspects)
                {
                    if (a.Name == "3x4") continue;   // wide tablets: the strips shrink to keep a play field (RunLayout.MinPlayUnits), see RunHudAndPadsStayInTheirStripsAndCameraAgrees
                    string tag = levelId + " " + a.Name + ": ";
                    UiKit.SafeAreaNormalized = () => FullSafe;
                    yield return ApplyAspect(a, holder);
                    yield return null;
                    RectTransform chip = FindRt(RunHud.LevelChipName), timer = FindRt("TimerPill"), top = FindRt("TopStrip");
                    if (chip == null || timer == null || top == null) { problems.Add(tag + "level chip, timer or top strip missing"); continue; }
                    if (FindRt("Time") != null) problems.Add(tag + "the old bottom text chip ('Time') still exists");
                    Rect cb = CanvasBox(chip), tb = CanvasBox(timer), sb = CanvasBox(top);
                    if (cb.yMin < sb.yMin - 1.5f) problems.Add(tag + "the chip reaches into the play field (" + cb.yMin.ToString("F0") + " < " + sb.yMin.ToString("F0") + ")");
                    if (cb.yMax > sb.yMax + 1.5f) problems.Add(tag + "the chip leaves the top strip upwards");
                    if (Mathf.Abs(cb.height - tb.height) > 1.5f) problems.Add(tag + "the chip is not the height of the timer chip (" + cb.height.ToString("F0") + " vs " + tb.height.ToString("F0") + ")");
                    if (Mathf.Abs(cb.center.y - tb.center.y) > 1.5f) problems.Add(tag + "the chip is not on the timer's row");
                    if (cb.Overlaps(tb)) problems.Add(tag + "the chip overlaps the timer chip");
                    else if (leftHanded ? cb.xMax > tb.xMin + 0.5f : cb.xMin < tb.xMax - 0.5f) problems.Add(tag + "the chip is not on the " + (leftHanded ? "left" : "right") + " of the timer (mirror " + leftHanded + ")");
                    foreach (string n in new[] { "FloorPill", "GoalPill", "GemPill", "Gauge", "Pause", "Star0", "Star1", "Star2", "DeltaPill", "BestPill", "PadLeft", "PadRight", "PadJump" })
                    {
                        RectTransform other = FindRt(n);
                        if (other == null || !other.gameObject.activeInHierarchy) continue;
                        if (cb.Overlaps(CanvasBox(other))) problems.Add(tag + "the chip overlaps " + n);
                    }
                    Text t = rc.Hud.LevelChipText;
                    if (t == null || string.IsNullOrEmpty(t.text)) { problems.Add(tag + "the chip shows no text"); continue; }
                    if (t.color.r < 0.9f || t.color.g < 0.7f) problems.Add(tag + "the chip text is not light on the dark glass");
                    Rect xb = CanvasBox((RectTransform)t.transform);
                    if (xb.xMin < cb.xMin - 1.5f || xb.xMax > cb.xMax + 1.5f || xb.yMin < cb.yMin - 1.5f || xb.yMax > cb.yMax + 1.5f) problems.Add(tag + "the chip text rect leaves the chip");
                    if (t.verticalOverflow != VerticalWrapMode.Truncate || !t.resizeTextForBestFit) problems.Add(tag + "the chip text can grow out of the fixed height");
                }
            }
            Restore(holder);
            Report(problems);
        }

        [UnityTest]
        public IEnumerator KeepMovingLevelShowsTheRingAndTheMoveCueForTheLastTwoSeconds() { return KeepMovingAudit(100, false); }

        [UnityTest]
        public IEnumerator KeepMovingLevelSurvives130PercentTextLeftHandedAndReducedMotion() { return KeepMovingAudit(130, true); }

        IEnumerator KeepMovingAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            GameSession.Progress.AddGems(500);
            GameSession.Progress.GrantPowerUp("pw_safety_net", 1);
            GameSession.CurrentLevelId = "lvl_001_16";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            Assert.AreEqual(SpecialLevelType.KeepMoving, rc.Session.SpecialType);
            var problems = new List<string>();
            yield return CheckScreen("run-intro-keep-moving", () => { }, problems);
            Assert.AreEqual("Keep Moving", FindRt("Intro").Find("Special").GetComponent<Text>().text);
            Assert.AreEqual("Over 3 seconds on one platform ends the run.", FindRt("Intro").Find("Rule").GetComponent<Text>().text);
            rc.Hud.SkipIntro();
            // Owner 2026-11-22: the Safety Net stays available here (it rescues real falls) but never rescues the timeout.
            Assert.AreEqual(1, rc.Hud.Powers.ButtonCount, "the owned Safety Net has its button on a Keep Moving level");
            yield return null;
            rc.Input.LatchPower(PowerUp.SafetyNet);
            for (int f = 0; f < 5; f++) yield return null;
            Assert.IsTrue(rc.Session.State.SafetyNetArmed, "the net is armed");
            // owner 2026-11-26: the MOVE! cue lives in the level chip at the top, next to the timer (no centre banner any more)
            RectTransform chip = FindRt(RunHud.LevelChipName);
            Assert.IsNotNull(chip, "the level chip is built once");
            Text chipText = rc.Hud.LevelChipText;
            Assert.AreEqual(RunHud.KeepMovingChipText, chipText.text, "the chip names the rule until the warning");
            Assert.IsNull(FindRt("KeepMovingBanner"), "no centre banner any more");

            // waiting on the start platform never starts the timer
            for (int f = 0; f < 240; f++) yield return null;
            Assert.IsFalse(rc.Session.Over, "no timer before the first jump");
            Assert.IsFalse(rc.View.KeepMovingRingShown);
            Assert.AreEqual(RunHud.KeepMovingChipText, chipText.text);

            // standing on a platform after the first jump: the ring and the cue appear for the last 2 seconds only
            int frame = 0;
            Assert.Greater(StandOnAPlainPlatform(rc.Session), 0);
            int warnFrames = 0, firstLeft = -1;
            float firstDiameter = 0f, lastDiameter = 0f;
            for (frame = 1; frame <= 400 && !rc.Session.Over; frame++)
            {
                yield return null;
                SimState st = rc.Session.State;
                bool warn = rc.Session.Sim.KeepMovingWarning(in st) && !rc.Session.Over;
                if (!rc.Session.Over) Assert.AreEqual(warn, rc.View.KeepMovingRingShown, "ring follows the warning at frame " + frame);
                if (!warn) continue;
                if (warnFrames == 0) { firstLeft = rc.Session.Sim.KeepMovingTicksLeft(in st); firstDiameter = rc.View.KeepMovingRingDiameter; }
                warnFrames++;
                lastDiameter = rc.View.KeepMovingRingDiameter;
                StringAssert.StartsWith("MOVE!", chipText.text, "the text cue shows in the top chip with the ring (never the ring alone)");
                if (warnFrames == 30)
                {
                    rc.enabled = false;   // freeze the run for the layout audit
                    yield return CheckScreen("run-keep-moving-warning", () => { }, problems);
                    rc.enabled = true;
                }
            }
            Assert.IsTrue(firstLeft > 100 && firstLeft <= rc.Session.Cfg.KeepMovingWarnTicks, "the warning starts 2 seconds before the end (ticks left " + firstLeft + ")");
            Assert.Greater(warnFrames, 60);
            if (GameSettings.ReducedMotion)
            {
                Assert.AreEqual(RunView.KeepMovingRingStill, firstDiameter, 0.01f, "reduced motion: a still ring");
                Assert.AreEqual(RunView.KeepMovingRingStill, lastDiameter, 0.01f);
            }
            else
            {
                Assert.Greater(firstDiameter, lastDiameter + 0.5f, "the ring closes in on the hero as the time runs out");
                Assert.LessOrEqual(firstDiameter, RunView.KeepMovingRingMax + 0.01f);
                Assert.GreaterOrEqual(lastDiameter, RunView.KeepMovingRingMin - 0.01f);
            }
            Assert.IsTrue(rc.Session.State.Dead, "more than 3 seconds on one platform ends the run, also with an armed Safety Net");
            Assert.IsTrue(rc.Session.KeepMovingTimedOut);
            Assert.AreEqual(0, rc.Session.State.SafetyNetCatches, "the Safety Net does not rescue the timeout");
            for (int f = 0; f < 60 && !rc.Hud.OverlayOpen; f++) yield return null;
            RectTransform overlay = FindRt("Overlay");
            Assert.IsNotNull(overlay);
            Assert.IsTrue(HasReviveButton(overlay), "Keep Moving allows a revive");
            Assert.AreEqual(rc.Session.FailReason, FindRt("Reason", overlay).GetComponent<Text>().text);
            Assert.IsFalse(rc.View.KeepMovingRingShown, "no ring once the run is over");
            yield return CheckScreen("run-keep-moving-failed", () => rc.Hud.ShowFailed(rc.Session, 500, true), problems);
            Report(problems);
        }
    }
}
