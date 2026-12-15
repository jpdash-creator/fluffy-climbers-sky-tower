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
    /// <summary>Critical UX: timed gameplay (doc 46): level pop-up with medals and records, the timer row with delta and Pace Ghost, the result screens and Time Attack.</summary>
    public partial class CriticalUxLayoutTests
    {
        // ---- timed gameplay (doc 46): level popup with medals and records, the HUD timer row with delta and Pace Ghost, result screens, Time Attack ----

        [UnityTest]
        public IEnumerator TimedGameplayScreensFitEveryAspect() { return TimedAudit(100, false); }

        [UnityTest]
        public IEnumerator TimedGameplayScreensSurvive130PercentTextAndLeftHandedLayout() { return TimedAudit(130, true); }

        /// <summary>
        /// Bug List 8: a NEW BEST ribbon must be a wide banner (at least 600 x 130 ref px, stretched over its whole rect, not aspect-locked into a small graphic) and its image rect must fully contain
        /// the label text rect with a margin on every side; the label is one line and may shrink to 20 px at the least.
        /// </summary>
        static void AssertRibbonCoversLabel(string badgeName)
        {
            GameObject badge = GameObject.Find(badgeName);
            Assert.IsNotNull(badge, badgeName);
            var img = badge.GetComponent<UnityEngine.UI.Image>();
            Assert.IsNotNull(img, badgeName + " has the ribbon image");
            Assert.IsFalse(img.preserveAspect, badgeName + ": the ribbon graphic fills its rect (no aspect lock shrinking it below the label)");
            var rt = (RectTransform)badge.transform;
            Assert.GreaterOrEqual(rt.rect.width, 600f, badgeName + " ribbon width (ref px)");
            Assert.GreaterOrEqual(rt.rect.height, 130f, badgeName + " ribbon height (ref px)");
            var label = badge.GetComponentInChildren<UnityEngine.UI.Text>();
            Assert.IsNotNull(label, badgeName + " label");
            Assert.IsTrue(label.resizeTextForBestFit && label.resizeTextMinSize <= 20, badgeName + " label shrinks to fit down to 20 (one line)");
            var lrt = (RectTransform)label.transform;
            var rc = new Vector3[4];
            var lc = new Vector3[4];
            rt.GetWorldCorners(rc);
            lrt.GetWorldCorners(lc);
            float mx = 0.04f * Mathf.Abs(rc[2].x - rc[0].x);   // at least 4 percent of the ribbon width left and right
            float my = 0.08f * Mathf.Abs(rc[2].y - rc[0].y);   // and 8 percent of its height above and below
            Assert.Greater(lc[0].x - rc[0].x, mx, badgeName + " left margin");
            Assert.Greater(rc[2].x - lc[2].x, mx, badgeName + " right margin");
            Assert.Greater(lc[0].y - rc[0].y, my, badgeName + " bottom margin");
            Assert.Greater(rc[2].y - lc[2].y, my, badgeName + " top margin");
        }

        static bool IsCentred(TextAnchor a) { return a == TextAnchor.UpperCenter || a == TextAnchor.MiddleCenter || a == TextAnchor.LowerCenter; }

        /// <summary>
        /// Bug List 8 items 2b and 5: the level popup and the endless popup are centred. The title sits on the middle of the panel, every text in them is centre aligned, the medal strip
        /// has its caption, the words Bronze / Silver / Gold under the icons and a "plat/s" target under each word, and START and Time Attack are two green buttons on one row.
        /// </summary>
        [UnityTest]
        public IEnumerator LevelAndEndlessPopupsAreCentredWithMedalWords()
        {
            IMedalTargetSource savedTargets = MedalTargets.Source;
            var targets = new DictionaryMedalTargets();
            targets.Set("lvl_001_01", 0, 900);
            MedalTargets.Source = targets;
            var problems = new List<string>();
            try
            {
                foreach (int percent in new[] { 100, 130 })
                {
                    GameSettings.TextPercent = percent;
                    GameSettings.Difficulty = 0;
                    yield return Load("Meta");
                    var meta = Object.FindFirstObjectByType<MetaController>();
                    RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
                    var levels = GameSession.Repo.LevelsOf(r1.Id);
                    var holder = new RenderTexture[1];
                    foreach (UxAspect a in Aspects)
                    {
                        UiKit.SafeAreaNormalized = () => FullSafe;
                        for (int popup = 0; popup < 2; popup++)
                        {
                            meta.ShowLevels(r1);
                            if (popup == 0) meta.OnLevelTapped(levels[0]); else meta.OnEndlessTapped(r1);
                            yield return ApplyAspect(a, holder);
                            string tag = a.Name + "@" + percent + (popup == 0 ? " level popup: " : " endless popup: ");
                            RectTransform panel = FindRt("Panel"), title = panel != null ? FindRt("Title", panel) : null;
                            if (panel == null || title == null) { problems.Add(tag + "panel or title missing"); continue; }
                            Rect pb = CanvasBox(panel);
                            if (Mathf.Abs(CanvasBox(title).center.x - pb.center.x) > 3f) problems.Add(tag + "the title is not centred on the panel");
                            foreach (Text t in panel.GetComponentsInChildren<Text>())
                            {
                                if (!t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text)) continue;
                                if (!IsCentred(t.alignment)) problems.Add(tag + t.name + " is not centre aligned");
                                Rect tb = CanvasBox(t.rectTransform);
                                if (tb.xMin < pb.xMin - 1f || tb.xMax > pb.xMax + 1f) problems.Add(tag + t.name + " leaves the panel");
                            }
                            if (popup == 0)
                            {
                                RectTransform strip = FindRt(MedalStrip.RowName, panel);
                                if (strip == null) { problems.Add(tag + "medal strip missing"); continue; }
                                RectTransform cap = FindRt(MedalStrip.CaptionName, strip);
                                if (cap == null || cap.GetComponent<Text>().text != MedalStrip.CaptionText) problems.Add(tag + "the medal strip needs its caption");
                                else if (Mathf.Abs(CanvasBox(cap).center.x - pb.center.x) > 3f) problems.Add(tag + "the medal caption is not centred");
                                foreach (string tier in new[] { "Bronze", "Silver", "Gold" })
                                {
                                    RectTransform icon = FindRt(tier + "Medal", strip), word = FindRt(tier + "Name", strip), pace = FindRt(tier + "Caption", strip);
                                    if (icon == null || word == null || pace == null) { problems.Add(tag + tier + " icon, word or pace missing"); continue; }
                                    if (word.GetComponent<Text>().text != tier) problems.Add(tag + tier + " word is wrong");
                                    if (!pace.GetComponent<Text>().text.EndsWith("plat/s")) problems.Add(tag + tier + " target must read like 0.90 plat/s");
                                    Rect ib = CanvasBox(icon), wb = CanvasBox(word), cb = CanvasBox(pace);
                                    if (Mathf.Abs(wb.center.x - ib.center.x) > 3f || Mathf.Abs(cb.center.x - ib.center.x) > 3f) problems.Add(tag + tier + " word and target are not centred under the icon");
                                    if (wb.yMax > ib.yMin + 1f || cb.yMax > wb.yMin + 1f) problems.Add(tag + tier + " icon, word and target overlap or are out of order");
                                }
                            }
                            else
                            {
                                RectTransform start = FindRt("START", panel), ta = FindRt(MetaController.TimeAttackButtonName, panel);
                                if (start == null || ta == null) { problems.Add(tag + "START or Time Attack button missing"); continue; }
                                Rect sb = CanvasBox(start), tb = CanvasBox(ta);
                                if (Mathf.Abs(sb.center.y - tb.center.y) > 2f) problems.Add(tag + "START and Time Attack must be on the same row");
                                if (sb.Overlaps(tb)) problems.Add(tag + "START and Time Attack overlap");
                                if (sb.width < UiKit.MinTouchPx - 1f || tb.width < UiKit.MinTouchPx - 1f) problems.Add(tag + "action buttons below 48 dp");
                                if (start.GetComponent<Image>().sprite != ta.GetComponent<Image>().sprite) problems.Add(tag + "Time Attack must use the same green plate as START");
                                bool stopwatch = false;
                                foreach (Image im in ta.GetComponentsInChildren<Image>()) if (im.sprite == TimedIcons.Stopwatch) stopwatch = true;
                                if (!stopwatch) problems.Add(tag + "Time Attack must carry the stopwatch icon");
                                if (FindRt(MetaController.TimeAttackCaptionName, panel) == null || FindRt(MetaController.EndlessCaptionName, panel) == null) problems.Add(tag + "captions under the two buttons missing");
                            }
                        }
                    }
                    Restore(holder);
                }
            }
            finally { MedalTargets.Source = savedTargets; GameSettings.TextPercent = 100; }
            Report(problems);
        }

        /// <summary>Bug List 8 item 2c: the intro popup of Time Attack / Endless is centred vertically (and horizontally) in the safe area at every aspect.</summary>
        [UnityTest]
        public IEnumerator RunIntroPopupIsCentredInSafeArea()
        {
            var problems = new List<string>();
            foreach (bool timeAttack in new[] { true, false })
            {
                yield return Load("Meta");
                RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
                if (timeAttack) GameSession.SelectTimeAttack(r1.Id); else GameSession.SelectEndless(r1.Id);
                yield return Load("Run");
                var holder = new RenderTexture[1];
                foreach (UxAspect a in Aspects)
                {
                    UiKit.SafeAreaNormalized = () => FullSafe;
                    yield return ApplyAspect(a, holder);
                    string tag = a.Name + (timeAttack ? " time attack: " : " endless: ");
                    RectTransform intro = FindRt("Intro");
                    if (intro == null) { problems.Add(tag + "intro popup missing"); continue; }
                    Rect ib = CanvasBox(intro), sb = CanvasBox((RectTransform)intro.parent);
                    if (Mathf.Abs(ib.center.y - sb.center.y) > 3f) problems.Add(tag + "the intro popup is not centred vertically in the safe area");
                    if (Mathf.Abs(ib.center.x - sb.center.x) > 3f) problems.Add(tag + "the intro popup is not centred horizontally");
                    if (ib.yMin < sb.yMin || ib.yMax > sb.yMax || ib.xMin < sb.xMin || ib.xMax > sb.xMax) problems.Add(tag + "the intro popup leaves the safe area");
                }
                Restore(holder);
            }
            Report(problems);
        }

        static RunRecord TimedRun(string levelId, string regionId, int floors, int ticks, bool revived = false)
        {
            return new RunRecord { Kind = RunKind.Level, LevelId = levelId, RegionId = regionId, Floors = floors, Ticks = ticks, Mode = 0, HeroId = "momo", GameVersion = "test", Revived = revived, Curve = new[] { 4, 9, 14, 19, 24, 29 } };
        }

        IEnumerator TimedAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.PaceGhost = true;
            IMedalTargetSource savedTargets = MedalTargets.Source;
            var targets = new DictionaryMedalTargets();
            targets.Set("lvl_001_03", 0, 900);
            MedalTargets.Source = targets;
            var problems = new List<string>();
            try
            {
                RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
                for (int i = 1; i <= 2; i++)
                    GameSession.Progress.ApplyRun("lvl_001_0" + i, new RunOutcome { Completed = true, StarMask = 1, Score = 100, CoinsCollected = 10 });
                GameSession.Progress.RecordRun(TimedRun("lvl_001_03", r1.Id, 30, 1800));   // 1.00 plat/s: the best record the screens compare with
                GameSession.Progress.RecordRun(new RunRecord { Kind = RunKind.Endless, RegionId = r1.Id, Floors = 142, Ticks = 4200, Mode = 0, HeroId = "momo", GameVersion = "test", Curve = new[] { 3, 6, 9, 12 }, Splits = new[] { 2400 } });

                yield return Load("Meta");
                var meta = Object.FindFirstObjectByType<MetaController>();
                var levels = GameSession.Repo.LevelsOf(r1.Id);
                yield return CheckScreen("level-popup-timed", () => { meta.ShowLevels(r1); meta.OnLevelTapped(levels[2]); }, problems);
                yield return CheckScreen("level-popup-no-record", () => { meta.ShowLevels(r1); meta.OnLevelTapped(levels[1]); }, problems);
                yield return CheckScreen("endless-popup-timed", () => { meta.ShowLevels(r1); meta.OnEndlessTapped(r1); }, problems);
                // audit gap 2: the Time Attack line carries the best pace (and the time of a run that ended early) as a second line; it must not overlap at any aspect or at 130 percent
                GameSession.Progress.RecordRun(new RunRecord { Kind = RunKind.TimeAttack, RegionId = r1.Id, Floors = 96, Ticks = 9100, Mode = 0, HeroId = "momo", GameVersion = "test", Curve = new[] { 3, 6, 9 } });
                Assert.IsNotNull(GameSession.Progress.TimeAttackBest(r1.Id, 0), "a Time Attack record exists for the popup");
                yield return CheckScreen("endless-popup-timeattack-pace", () => { meta.ShowLevels(r1); meta.OnEndlessTapped(r1); }, problems);
                Assert.IsNotNull(GameObject.Find("TimeAttackBest"), "the Time Attack record line is shown");

                GameSession.CurrentLevelId = "lvl_001_03";
                yield return Load("Run");
                var rc = Object.FindFirstObjectByType<RunController>();
                Assert.IsTrue(rc.Hud.GhostActive, "the ghost is on (Settings) and a best curve exists");
                rc.Hud.SkipIntro();
                int frame = 0;
                rc.Input.ScriptedMove = () => SimInput.Right;
                rc.Input.ScriptedJump = () => frame % 45 == 0;
                for (frame = 1; frame <= 150; frame++) yield return null;
                yield return CheckScreen("run-hud-timed", () => { }, problems);
                var reward = GameSession.Progress.ApplyRun(GameSession.CurrentLevelId, rc.Session.BuildOutcome());
                RecordResult better = GameSession.Progress.RecordRun(TimedRun("lvl_001_03", r1.Id, 30, 1500));
                GameSession.LastResult = new RunResult { LevelId = "lvl_001_03", Completed = true, Floors = 30, Ticks = 1500, Record = better };
                yield return CheckScreen("run-results-new-best", () => rc.Hud.ShowResults(rc.Session, reward, true), problems);
                if (GameObject.Find("NewBestTimeBadge") != null) AssertRibbonCoversLabel("NewBestTimeBadge");
                if (GameObject.Find("NewBestBadge") != null) AssertRibbonCoversLabel("NewBestBadge");
                rc.Hud.CloseOverlay();
                // audit gap 6: a run with a new best Time AND a new best Pace shows two separate ribbons (NEW BEST TIME and NEW BEST PACE), stacked without overlap
                var both = new RecordResult { Kind = RunKind.Level, Floors = 30, Ticks = 1400, Counted = true, NewBestTime = true, NewBestPace = true, HasPrevTime = true, HasPrevPace = true, DeltaTicks = -100, DeltaPaceHundredths = 7 };
                GameSession.LastResult = new RunResult { LevelId = "lvl_001_03", Completed = true, Floors = 30, Ticks = 1400, Record = both };
                yield return CheckScreen("run-results-new-best-time-and-pace", () => rc.Hud.ShowResults(rc.Session, reward, true), problems);
                Assert.IsNotNull(GameObject.Find("NewBestTimeBadge"), "NEW BEST TIME ribbon");
                Assert.IsNotNull(GameObject.Find("NewBestPaceBadge"), "NEW BEST PACE ribbon");
                Assert.IsNull(GameObject.Find("NewBestBadge"), "no generic ribbon when Time and Pace are named");
                AssertRibbonCoversLabel("NewBestTimeBadge");
                AssertRibbonCoversLabel("NewBestPaceBadge");
                var tr = (RectTransform)GameObject.Find("NewBestTimeBadge").transform;
                var pr = (RectTransform)GameObject.Find("NewBestPaceBadge").transform;
                Assert.GreaterOrEqual(tr.position.y - pr.position.y, tr.rect.height * tr.lossyScale.y - 0.5f, "stacked ribbons do not overlap");
                rc.Hud.CloseOverlay();
                RecordResult worse = GameSession.Progress.RecordRun(TimedRun("lvl_001_03", r1.Id, 30, 2100));
                GameSession.LastResult = new RunResult { LevelId = "lvl_001_03", Completed = true, Floors = 30, Ticks = 2100, Record = worse };
                yield return CheckScreen("run-results-slower", () => rc.Hud.ShowResults(rc.Session, reward, true), problems);
                rc.Hud.CloseOverlay();
                RecordResult revived = GameSession.Progress.RecordRun(TimedRun("lvl_001_03", r1.Id, 30, 1000, true));
                GameSession.LastResult = new RunResult { LevelId = "lvl_001_03", Completed = true, Floors = 30, Ticks = 1000, Revived = true, Record = revived };
                yield return CheckScreen("run-results-revived", () => rc.Hud.ShowResults(rc.Session, reward, true), problems);
                rc.Hud.CloseOverlay();

                // endless and Time Attack: the HUD (ghost pill, countdown) and the end screen
                rc.StartTimeAttackRun(r1.Id);
                rc.Hud.SkipIntro();
                yield return CheckScreen("run-timeattack-hud", () => { }, problems);
                var er = new EndlessReward { Floors = 142, BestBefore = 120, NewBest = true, FullRateCoins = 121, Coins = 61, RunsToday = 1 };
                GameSession.LastResult = new RunResult { Endless = true, TimeAttack = true, RegionId = r1.Id, Floors = 142, Ticks = 10800, Record = new RecordResult { Kind = RunKind.TimeAttack, Floors = 142, Ticks = 10800, Counted = true, NewBestFloors = true } };
                yield return CheckScreen("run-timeattack-end", () => rc.Hud.ShowEndlessFailed(rc.Session, er), problems);
                AssertRibbonCoversLabel("NewBestBadge");   // (NewBestFloors only, so the generic ribbon) the endless / Time Attack end screens use the same ribbon sizes
                rc.Hud.CloseOverlay();
                rc.StartEndlessRun(r1.Id);
                rc.Hud.SkipIntro();
                yield return CheckScreen("run-endless-hud-timed", () => { }, problems);
                var rec2 = GameSession.Progress.RecordRun(new RunRecord { Kind = RunKind.Endless, RegionId = r1.Id, Floors = 160, Ticks = 4000, Mode = 0, HeroId = "momo", GameVersion = "test", Curve = new[] { 3, 6, 9 } });
                GameSession.LastResult = new RunResult { Endless = true, RegionId = r1.Id, Floors = 160, Ticks = 4000, Record = rec2 };
                yield return CheckScreen("run-endless-end-timed", () => rc.Hud.ShowEndlessFailed(rc.Session, er), problems);
            }
            finally
            {
                MedalTargets.Source = savedTargets;
            }
            Report(problems);
        }

        /// <summary>
        /// Audit gap 5 (doc 46): the medal badge on a level node is the medal of the CURRENT Gameplay mode, not the best over all five, and it follows a mode change in place
        /// (a tap on a setting of the level screen, no new screen). Since Final Change 1 every setting has its own path, so levels 1 and 2 are cleared on Relaxed AND on Hard:
        /// level 3 is open in both, the medal run exists on Relaxed only.
        /// </summary>
        [UnityTest]
        public IEnumerator LevelNodeMedalFollowsTheGameplayMode()
        {
            IMedalTargetSource savedTargets = MedalTargets.Source;
            var targets = new DictionaryMedalTargets();
            targets.Set("lvl_001_03", 0, 900);
            targets.Set("lvl_001_03", 3, 900);
            MedalTargets.Source = targets;
            try
            {
                RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
                foreach (int mode in new[] { 0, 3 })
                    for (int i = 1; i <= 2; i++)
                        GameSession.Progress.ApplyRun("lvl_001_0" + i, new RunOutcome { Completed = true, StarMask = 1, Score = 100, CoinsCollected = 10, Mode = mode });
                GameSession.Progress.RecordRun(TimedRun("lvl_001_03", r1.Id, 30, 1800));   // Relaxed (mode 0) only: 1.00 plat/s against a 0.90 target
                Assert.AreNotEqual(MedalLevel.None, GameSession.Progress.Medal("lvl_001_03", 0), "the Relaxed run earned a medal");
                Assert.AreEqual(MedalLevel.None, GameSession.Progress.Medal("lvl_001_03", 3), "nothing in Hard yet");
                GameSettings.Difficulty = 0;
                yield return Load("Meta");
                var meta = Object.FindFirstObjectByType<MetaController>();
                meta.ShowLevels(r1);
                yield return null;
                yield return null;
                Transform node = FindRt("Level3");
                Assert.IsNotNull(node, "level 3 node");
                Assert.IsNotNull(node.Find("Num"), "level 3 is open on Relaxed");
                Assert.IsNotNull(node.Find(MetaController.MedalBadgeName), "Relaxed shows the Relaxed medal");
                FindRt("GameplayHard").GetComponent<Button>().onClick.Invoke();   // in place: the level screen redraws its nodes for Hard
                yield return null;
                Assert.AreEqual(3, GameSettings.Difficulty, "the tap selected Hard");
                node = FindRt("Level3");
                Assert.IsNotNull(node, "level 3 node after the change");
                Assert.IsNotNull(node.Find("Num"), "level 3 is open on Hard too (levels 1 and 2 are cleared on Hard)");
                Assert.IsNull(node.Find(MetaController.MedalBadgeName), "Hard has no medal: the best over all modes is NOT shown");
                FindRt("GameplayRelaxed").GetComponent<Button>().onClick.Invoke();
                yield return null;
                node = FindRt("Level3");
                Assert.IsNotNull(node.Find(MetaController.MedalBadgeName), "back on Relaxed the Relaxed medal shows again");
            }
            finally
            {
                MedalTargets.Source = savedTargets;
                GameSettings.Difficulty = 0;
                GameSession.ApplyDifficulty();
            }
        }

        /// <summary>The Pace Ghost is OFF by default; Settings carries its switch without a scroll view.</summary>
        [UnityTest]
        public IEnumerator PaceGhostIsOffByDefaultAndTheSettingsSwitchWorks()
        {
            Assert.IsFalse(GameSettings.PaceGhost, "default OFF (owner 2026-11-09)");
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            meta.ShowSettings();
            yield return null;
            RectTransform toggle = FindRt("Pace ghostToggle");
            Assert.IsNotNull(toggle, "the Settings screen has the Pace ghost switch");
            Assert.IsNull(FindRt("Content").GetComponentInParent<ScrollRect>(), "Settings stays non-scrolling");
            toggle.GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(GameSettings.PaceGhost, "the switch turns it on");
            toggle.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(GameSettings.PaceGhost, "and off again");
        }
    }
}
