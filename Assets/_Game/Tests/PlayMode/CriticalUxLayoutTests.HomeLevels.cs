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
    /// <summary>Critical UX: the Home screen, the level screen with the Gameplay settings row, the level and locked-level pop-ups and the progress per setting.</summary>
    public partial class CriticalUxLayoutTests
    {
        /// <summary>
        /// Bug List 1 B1.a to B1.e: Home has no tab bar, no Heroes/Rewards/Shop buttons, no round Account button and no wallet; ONE Play button (icon only, no text)
        /// runs end to end (safe width minus the 16 unit side margins) at the bottom; the blue Settings button sits just above it; Momo and the version label stay.
        /// </summary>
        [UnityTest]
        public IEnumerator HomeHasOneBigPlayButtonAndSettingsAboveIt()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                UiKit.SafeAreaNormalized = () => FullSafe;
                meta.ShowMenu();
                yield return ApplyAspect(a, holder);
                yield return null;
                foreach (string gone in new[] { "TabBar", "TabShop", "TabPlay", "TabCharacters", "TabVIP", "Rewards", "Account", "CurrencyBar", "CoinsPill", "GemsPill", "StarsPill", "WalletPanel" })
                    if (FindRt(gone) != null) problems.Add(a.Name + ": " + gone + " must not be on Home");
                RectTransform play = FindRt("Play"), settings = FindRt("Settings"), safe = FindRt("Safe");
                if (play == null || settings == null) { problems.Add(a.Name + ": Home needs Play and Settings"); continue; }
                Rect pb = CanvasBox(play), sb = CanvasBox(settings);
                Rect screenBox = safe != null ? CanvasBox(safe) : new Rect(0f, 0f, UiKit.CanvasSizeRef().x, UiKit.CanvasSizeRef().y);
                if (Mathf.Abs(pb.xMin - screenBox.xMin - 16f) > 1.5f || Mathf.Abs(screenBox.xMax - pb.xMax - 16f) > 1.5f) problems.Add(a.Name + ": Play does not run end to end (" + pb + " in " + screenBox + ")");
                if (pb.height < UiKit.MinTouchPx - 1f) problems.Add(a.Name + ": Play is below 48 dp");
                if (pb.yMin - screenBox.yMin > 40f) problems.Add(a.Name + ": Play must sit at the bottom");
                if (play.Find("Label") != null || play.GetComponentInChildren<Text>() != null) problems.Add(a.Name + ": Play must have no text");
                Transform icon = play.Find("Icon");
                if (icon == null) problems.Add(a.Name + ": Play needs its icon");
                else
                {
                    Rect ib = CanvasBox((RectTransform)icon);
                    if (Mathf.Abs(ib.center.x - pb.center.x) > 1.5f || Mathf.Abs(ib.center.y - pb.center.y) > 1.5f) problems.Add(a.Name + ": the Play icon is not centred");
                }
                if (play.GetComponent<A11yLabel>() == null || play.GetComponent<A11yLabel>().Text != "Play") problems.Add(a.Name + ": Play needs the label Play");
                if (sb.width < UiKit.MinTouchPx - 1f || sb.height < UiKit.MinTouchPx - 1f) problems.Add(a.Name + ": Settings is below 48 dp");
                if (sb.yMin < pb.yMax) problems.Add(a.Name + ": Settings must sit above Play");
                if (sb.Overlaps(pb)) problems.Add(a.Name + ": Settings overlaps Play");
                if (settings.Find("Icon") == null) problems.Add(a.Name + ": Settings needs its icon image named Icon");
                if (settings.GetComponent<A11yLabel>() == null || settings.GetComponent<A11yLabel>().Text != "Settings") problems.Add(a.Name + ": Settings needs the label Settings");
                if (FindRt("Logo") == null) problems.Add(a.Name + ": Home keeps the logo");
                if (FindRt("Momo") != null || FindRt("Hero") != null) problems.Add(a.Name + ": Home has no big hero any more (owner 2026-11-12)");
                if (FindRt("Version") != null) problems.Add(a.Name + ": Home has no version label any more (owner 2026-11-12)");
                if (FindRt("Logo") != null && CanvasBox(FindRt("Logo")).Overlaps(sb)) problems.Add(a.Name + ": the logo overlaps Settings");

                // the heroes bar has no crown any more (Bug List 1, B5.d)
                meta.ShowCharacters();
                yield return null;
                if (FindRt("TabVIP") != null) problems.Add(a.Name + ": the crown is in the Shop now, not on the heroes bar");
            }
            Restore(holder);
            Report(problems);
        }

        /// <summary>Owner 2026-11-12: the title banner sits at exactly the same rect on Home and on the login screen (centre or just above), neither screen has a big hero, Home has no version label.</summary>
        [UnityTest]
        public IEnumerator HomeAndLoginShareTheBannerAndHaveNoHeroOrVersion()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                UiKit.SafeAreaNormalized = () => FullSafe;
                MetaUiActive(true);
                DropLoginCanvas();
                meta.ShowMenu();
                yield return ApplyAspect(a, holder);
                yield return null;
                RectTransform homeLogo = FindRt("Logo");
                if (homeLogo == null) { problems.Add(a.Name + ": Home needs the logo"); continue; }
                Rect homeBox = CanvasBox(homeLogo);
                if (FindRt("Momo") != null || FindRt("Hero") != null) problems.Add(a.Name + ": Home must not show a big hero");
                if (FindRt("Version") != null) problems.Add(a.Name + ": Home must not show the version label");

                ShowLoginTest(false, true);   // hides the Meta UI, so only the login's Logo is active
                yield return ApplyAspect(a, holder);
                yield return null;
                RectTransform loginLogo = FindRt("Logo");
                if (loginLogo == null) problems.Add(a.Name + ": Login needs the logo");
                else
                {
                    Rect loginBox = CanvasBox(loginLogo);
                    if (Mathf.Abs(loginBox.x - homeBox.x) > 1f || Mathf.Abs(loginBox.y - homeBox.y) > 1f || Mathf.Abs(loginBox.width - homeBox.width) > 1f || Mathf.Abs(loginBox.height - homeBox.height) > 1f)
                        problems.Add(a.Name + ": the banner differs between Home " + homeBox + " and Login " + loginBox);
                }
                if (FindRt("Hero") != null || FindRt("Momo") != null) problems.Add(a.Name + ": Login must not show a hero");
                if (FindRt("Version") != null) problems.Add(a.Name + ": Login must not show the version label");
                if (FindRt("Bg") == null) problems.Add(a.Name + ": Login needs the same meadow background as Home");
                DropLoginCanvas();
                MetaUiActive(true);
            }
            Restore(holder);
            Report(problems);
        }

        /// <summary>The sign-in reminder is the sign-in notice itself: Privacy Policy, "Agree and sign in", "Not now"; "Not now" closes it and stays on Home.</summary>
        [UnityTest]
        public IEnumerator SignInReminderIsTheNoticeWithPolicyAgreeAndNotNow()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            meta.ShowMenu();
            meta.ShowGooglePrompt();
            yield return null;
            RectTransform policy = FindRt(SignInNotice.PolicyName), agree = FindRt(SignInNotice.AgreeName), notNow = FindRt(SignInNotice.NotNowName);
            Assert.IsNotNull(policy); Assert.IsNotNull(agree); Assert.IsNotNull(notNow);
            foreach (RectTransform r in new[] { policy, agree, notNow }) Assert.GreaterOrEqual(CanvasBox(r).height, UiKit.MinTouchPx - 1f, "48 dp target");
            notNow.GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsNull(FindRt(SignInNotice.AgreeName), "Not now closes the pop-up");
            Assert.AreEqual("Menu", meta.CurrentScreen);
        }

        /// <summary>The automatic prompt on Home: after a completed level, as a guest, once; never for a fresh player.</summary>
        [UnityTest]
        public IEnumerator GooglePromptShowsOnHomeOnlyAfterAFirstCompletedLevelAndOncePerSession()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            AccountScenario("guest");
            GoogleConnectPrompt.ResetForTests();
            meta.ShowMenu();
            yield return null;
            Assert.IsNull(FindRt(SignInNotice.AgreeName), "nothing completed yet: no prompt");
            GameSession.Progress.ApplyRun("lvl_001_01", new RunOutcome { Completed = true, StarMask = 7, Score = 100, CoinsCollected = 5 });
            meta.ShowMenu();
            yield return null;
            Assert.IsNotNull(FindRt(SignInNotice.AgreeName), "guest after a completed level: the prompt shows");
            Assert.IsTrue(GoogleConnectPrompt.ShownThisSession);
            Assert.IsNotEmpty(GameSession.Progress.Data.LastGooglePromptUtc, "the day is stored");
            FindRt(SignInNotice.NotNowName).GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            meta.ShowMenu();
            yield return null;
            Assert.IsNull(FindRt(SignInNotice.AgreeName), "once per session");
            AccountCleanup();
            GoogleConnectPrompt.ResetForTests();
            GoogleConnectPrompt.AutoShow = false;
        }

        /// <summary>Level popup: exactly one close control, PLAY and the close X at least 48 dp, and no big empty middle between the pills and PLAY.</summary>
        [UnityTest]
        public IEnumerator LevelPopupHasOneCloseAndNoEmptyMiddle()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
            var levels = GameSession.Repo.LevelsOf(r1.Id);
            var problems = new List<string>();
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                UiKit.SafeAreaNormalized = () => FullSafe;
                meta.ShowLevels(r1);
                meta.OnLevelTapped(levels[0]);
                yield return ApplyAspect(a, holder);
                yield return null;
                RectTransform popup = FindRt("Popup");
                RectTransform panel = popup != null ? popup.Find("Panel") as RectTransform : null;
                if (panel == null) { problems.Add(a.Name + ": level popup missing"); continue; }
                int closes = 0;
                Rect playBox = default(Rect);
                foreach (Button b in panel.GetComponentsInChildren<Button>(false))
                {
                    Rect bb = CanvasBox((RectTransform)b.transform);
                    if (b.name == "Close" || b.name == "CloseX") closes++;
                    if (b.name == "PLAY") playBox = bb;
                    if (bb.width < UiKit.MinTouchPx - 1f || bb.height < UiKit.MinTouchPx - 1f) problems.Add(a.Name + ": popup button " + b.name + " below 48 dp");
                }
                if (closes != 1) problems.Add(a.Name + ": level popup has " + closes + " close buttons, expected 1");
                if (playBox.height <= 0f) { problems.Add(a.Name + ": PLAY missing"); continue; }
                // the lowest content row (pills) to PLAY: a gap, not a void
                float lowestContent = float.MaxValue;
                foreach (Transform t in panel)
                {
                    if (t.name == CrownInfoUi.RowName || t.name == "PaysLine" || t.name.StartsWith("Star")) lowestContent = Mathf.Min(lowestContent, CanvasBox((RectTransform)t).yMin);
                }
                float gapToPlay = lowestContent - playBox.yMax;
                if (gapToPlay > 160f) problems.Add(a.Name + ": empty middle of " + gapToPlay.ToString("F0") + " between the content and PLAY");
                if (gapToPlay < 16f) problems.Add(a.Name + ": content touches PLAY (" + gapToPlay.ToString("F0") + ")");
            }
            Restore(holder);
            Report(problems);
        }

        /// <summary>
        /// Final Bugs 1 item 4 (owner 2026-11-26): a locked level tile keeps its number and badges under a translucent black layer of its own shape, with the small padlock bottom right
        /// INSIDE the tile and clear of the badges; tapping it opens the normal level popup whose PLAY is disabled (still 48 dp), with a "Clear level N first" line that sits inside the
        /// panel, between the content and PLAY, on every aspect, with and without a notch, at 100 and 130 percent text.
        /// </summary>
        [UnityTest]
        public IEnumerator LockedLevelTileAndPopupFitEveryAspectAt100And130Percent()
        {
            int prevPct = GameSettings.TextPercent;
            var problems = new List<string>();
            foreach (int pct in new[] { 100, 130 })
            {
                GameSettings.TextPercent = pct;
                yield return Load("Meta");
                var meta = Object.FindFirstObjectByType<MetaController>();
                RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
                var levels = GameSession.Repo.LevelsOf(r1.Id);
                int last = GameSession.Progress.LastOpenLevelIndex(r1, GameSettings.Difficulty);
                var holder = new RenderTexture[1];
                foreach (UxAspect a in Aspects)
                {
                    foreach (Rect safe in new[] { FullSafe, NotchSafe })
                    {
                        Rect sf = safe;
                        UiKit.SafeAreaNormalized = () => sf;
                        string tag = "locked@" + a.Name + (safe == NotchSafe ? "+notch" : "") + "/" + pct;
                        meta.ShowLevels(r1);
                        yield return ApplyAspect(a, holder);
                        yield return null;
                        // every locked tile of the region: number, black layer of the tile's own shape, padlock inside the tile and clear of the corner badges
                        for (int i = last; i < levels.Count; i++)
                        {
                            RectTransform node = FindRt("Level" + levels[i].Index);
                            if (node == null) { problems.Add(tag + ": no tile for level " + levels[i].Index); continue; }
                            string who = tag + " level " + levels[i].Index;
                            RectTransform shade = node.Find(MetaController.LockedShadeName) as RectTransform, lk = node.Find(MetaController.LockedIconName) as RectTransform;
                            bool crown = levels[i].LevelClass == LevelDef.ClassHighlyComplex;   // the crown bubble carries a crown instead of the number
                            if (!crown && node.Find("Num") == null) problems.Add(who + ": a locked tile lost its number");
                            if (shade == null || lk == null) { problems.Add(who + ": black layer or padlock missing"); continue; }
                            Rect nb = CanvasBox(node), sb = CanvasBox(shade), lb = CanvasBox(lk);
                            if (Mathf.Abs(sb.width - nb.width) > 1f || Mathf.Abs(sb.height - nb.height) > 1f || Mathf.Abs(sb.center.x - nb.center.x) > 1f || Mathf.Abs(sb.center.y - nb.center.y) > 1f) problems.Add(who + ": the black layer is not the tile's shape");
                            if (Mathf.Abs(shade.localScale.x - shade.localScale.y) > 0.001f || Mathf.Abs(lk.localScale.x - lk.localScale.y) > 0.001f) problems.Add(who + ": non-uniform scale");
                            if (!nb.Contains(lb.center) && Mathf.Abs(lb.center.x - nb.xMax) > 4f && Mathf.Abs(lb.center.y - nb.yMin) > 4f) problems.Add(who + ": the padlock is not on the tile corner");   // it hangs off the bottom right corner like the lock of a region pin (half outside)
                            if (lb.center.x < nb.center.x || lb.center.y > nb.center.y) problems.Add(who + ": the padlock is not at the bottom right");
                            foreach (string badge in new[] { MetaController.GemBadgeName, MetaController.SpecialBadgeName, "MedalBadge" })
                            {
                                RectTransform bt = node.Find(badge) as RectTransform;
                                if (bt != null && CanvasBox(bt).Overlaps(lb)) problems.Add(who + ": the padlock overlaps the " + badge);
                            }
                        }
                        // the popup of the first locked level
                        meta.OnLevelTapped(levels[last]);
                        yield return null;
                        RectTransform popup = FindRt("Popup");
                        RectTransform panel = popup != null ? popup.Find("Panel") as RectTransform : null;
                        if (panel == null) { problems.Add(tag + ": the locked level opens no level popup"); continue; }
                        RectTransform playRt = FindRt("PLAY", panel), lineRt = FindRt(MetaController.LockedLineName, panel);
                        if (playRt == null || lineRt == null) { problems.Add(tag + ": PLAY or the lock line is missing"); continue; }
                        Button play = playRt.GetComponent<Button>();
                        if (play == null || play.interactable) problems.Add(tag + ": PLAY must be disabled on a locked level");
                        string lineText = lineRt.GetComponent<Text>().text;
                        if (lineText != LevelLockText.ClearFirst(last)) problems.Add(tag + ": the line says '" + lineText + "', expected '" + LevelLockText.ClearFirst(last) + "'");
                        Rect pb = CanvasBox(panel), playBox = CanvasBox(playRt), lineBox = CanvasBox(lineRt);
                        if (playBox.width < UiKit.MinTouchPx - 1f || playBox.height < UiKit.MinTouchPx - 1f) problems.Add(tag + ": the disabled PLAY is below 48 dp");
                        if (lineBox.xMin < pb.xMin - 0.5f || lineBox.xMax > pb.xMax + 0.5f || lineBox.yMin < pb.yMin - 0.5f || lineBox.yMax > pb.yMax + 0.5f) problems.Add(tag + ": the lock line leaves the panel");
                        if (lineBox.yMin < playBox.yMax - 0.5f) problems.Add(tag + ": the lock line overlaps PLAY");
                        foreach (Transform t in panel)
                        {
                            bool content = t.name == "Goal" || t.name == "Rule" || t.name.StartsWith("Star") || t.name == CrownInfoUi.RowName;
                            if (content && t.gameObject.activeInHierarchy && CanvasBox((RectTransform)t).Overlaps(lineBox)) problems.Add(tag + ": the lock line overlaps " + t.name);
                        }
                        meta.ShowLevels(r1);   // closes the popup for the next round
                    }
                }
                Restore(holder);
            }
            GameSettings.TextPercent = prevPct;
            Report(problems);
        }

        /// <summary>
        /// Level screen (owner Final Change 1, 2026-11-22). From the top: the wallet and progress pills, THEN the five Gameplay settings (Relaxed, Easy, Normal, Hard, Insane),
        /// THEN the region name row with the Endless button, then the level path. The settings have NO button plates: each slot (icon plus name) is the button, at least 48 dp
        /// with 8 dp between neighbours. Exactly one is selected and it is told apart three ways (never colour alone): a white ring around its icon, a larger icon and a bold
        /// white name; the other four are smaller and slightly faded. Every name has an outline over the art, sits under its icon and never touches its neighbour or leaves the
        /// safe area. The accessibility text names the setting, its speed rule and its reward bonus. The Endless button is wider than the old 136 square and carries the
        /// infinity and the stopwatch glyph side by side (one button: it opens the Endless popup with START and Time Attack). Checked at 100 and 130 percent text, on every
        /// aspect, with and without a notch. Picking a setting stores it and moves the mark.
        /// </summary>
        [UnityTest]
        public IEnumerator LevelScreenHasGameplayRowAboveRegionName()
        {
            foreach (int percent in new[] { 100, 130 })
            {
                GameSettings.TextPercent = percent;
                yield return Load("Meta");
                var meta = Object.FindFirstObjectByType<MetaController>();
                RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
                var problems = new List<string>();
                var holder = new RenderTexture[1];
                string[] names = GameSettings.DifficultyNames;
                bool popupChecked = false;
                foreach (UxAspect a in Aspects)
                {
                    foreach (Rect safe in new[] { FullSafe, NotchSafe })
                    {
                        Rect safeNow = safe;
                        UiKit.SafeAreaNormalized = () => safeNow;
                        GameSettings.Difficulty = 0;
                        meta.ShowLevels(r1);
                        yield return ApplyAspect(a, holder);
                        yield return null;
                        string tag = a.Name + (safe == NotchSafe ? "+notch" : "") + "@" + percent + ": ";
                        RectTransform row = FindRt(MetaController.GameplayRowName), header = FindRt("Header"), titleRow = FindRt("TitleRow"), path = FindRt("PathViewport");
                        RectTransform pills = FindRt("RegionBar"), endless = FindRt("Endless");
                        if (row == null || header == null || titleRow == null || path == null || pills == null || endless == null) { problems.Add(tag + "Gameplay row, region name row, Endless button, progress pills or path missing"); continue; }
                        Rect rb = CanvasBox(row), hb = CanvasBox(header), tb = CanvasBox(titleRow), pb = CanvasBox(path), qb = CanvasBox(pills), eb = CanvasBox(endless);
                        float canvasScale = row.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
                        float safeLeft = safe.xMin * a.W / canvasScale, safeRight = safe.xMax * a.W / canvasScale;

                        // order from the top: pills, Gameplay row, region name row, path (canvas y grows upward)
                        if (rb.yMax > qb.yMin + 1f) problems.Add(tag + "the Gameplay row must be below the progress pills");
                        if (qb.yMin - rb.yMax > 40f) problems.Add(tag + "the Gameplay row is not directly below the progress pills (" + Mathf.RoundToInt(qb.yMin - rb.yMax) + " gap)");
                        if (tb.yMax > rb.yMin + 1f) problems.Add(tag + "the region name row must be below the Gameplay row");
                        if (rb.yMin - tb.yMax > 40f) problems.Add(tag + "the region name row is not directly below the Gameplay row (" + Mathf.RoundToInt(rb.yMin - tb.yMax) + " gap)");
                        if (pb.yMax > tb.yMin + 1f) problems.Add(tag + "the level path must start below the region name row");
                        if (rb.xMin < safeLeft - 2f || rb.xMax > safeRight + 2f) problems.Add(tag + "the Gameplay row leaves the safe area");

                        // region name row: the name (even on two lines) stays inside its row and left of the Endless button
                        Text headerText = header.GetComponent<Text>();
                        if (headerText.preferredHeight > tb.height + 1f) problems.Add(tag + "the region name (" + Mathf.RoundToInt(headerText.preferredHeight) + " high) does not fit its row (" + Mathf.RoundToInt(tb.height) + ")");
                        if (hb.xMax > eb.xMin - 4f) problems.Add(tag + "the region name runs under the Endless button");
                        if (hb.center.x >= eb.center.x) problems.Add(tag + "the region name must be on the left, the Endless button on the right");
                        if (eb.yMin < tb.yMin - 1f || eb.yMax > tb.yMax + 1f || eb.xMax > tb.xMax + 1f) problems.Add(tag + "the Endless button leaves the region name row");

                        // Endless button: wider than the old 136 x 136, two glyphs side by side, one accessibility label
                        if (eb.height < UiKit.MinTouchPx - 1f) problems.Add(tag + "the Endless button is below 48 dp");
                        if (eb.width < 137f || eb.width < eb.height + 20f) problems.Add(tag + "the Endless button must be wider than the old 136 square (" + Mathf.RoundToInt(eb.width) + "x" + Mathf.RoundToInt(eb.height) + ")");
                        RectTransform infinity = FindRt(MetaController.EndlessGlyphName, endless), stopwatch = FindRt(MetaController.TimeAttackGlyphName, endless);
                        if (infinity == null || stopwatch == null || infinity.GetComponent<Image>().sprite != Glyphs.Infinity || stopwatch.GetComponent<Image>().sprite != TimedIcons.Stopwatch)
                            problems.Add(tag + "the Endless button must carry the infinity glyph and the stopwatch glyph");
                        else
                        {
                            Rect ib2 = CanvasBox(infinity), sb2 = CanvasBox(stopwatch);
                            if (ib2.Overlaps(sb2)) problems.Add(tag + "the two glyphs of the Endless button overlap");
                            if (Mathf.Abs(ib2.center.y - sb2.center.y) > 1f || ib2.center.x >= sb2.center.x) problems.Add(tag + "the glyphs must sit side by side, infinity left, stopwatch right");
                            if (ib2.xMin < eb.xMin - 0.5f || sb2.xMax > eb.xMax + 0.5f || ib2.yMin < eb.yMin - 0.5f || ib2.yMax > eb.yMax + 0.5f) problems.Add(tag + "a glyph leaves the Endless button");
                            if (Mathf.Abs(ib2.width - ib2.height) > 0.5f || Mathf.Abs(sb2.width - sb2.height) > 0.5f || !infinity.GetComponent<Image>().preserveAspect || !stopwatch.GetComponent<Image>().preserveAspect)
                                problems.Add(tag + "the glyphs of the Endless button must not be stretched");
                        }
                        A11yLabel endlessLabel = endless.GetComponent<A11yLabel>();
                        if (endlessLabel == null || endlessLabel.Text != "Endless and Time Attack") problems.Add(tag + "the Endless button needs the accessibility label \"Endless and Time Attack\"");

                        // the five settings
                        var boxes = new List<Rect>();
                        var nameBoxes = new List<Rect>();
                        float left = float.MaxValue, right = float.MinValue, selectedIcon = 0f, biggestOther = 0f;
                        for (int i = 0; i < names.Length; i++)
                        {
                            RectTransform b = FindRt("Gameplay" + names[i], row);
                            if (b == null) { problems.Add(tag + "button " + names[i] + " missing"); continue; }
                            Rect bb = CanvasBox(b);
                            boxes.Add(bb);
                            left = Mathf.Min(left, bb.xMin);
                            right = Mathf.Max(right, bb.xMax);
                            if (b.GetComponent<Button>() == null) problems.Add(tag + names[i] + " slot is not a button");
                            if (bb.width < UiKit.MinTouchPx - 1f || bb.height < UiKit.MinTouchPx - 1f) problems.Add(tag + names[i] + " below 48 dp");
                            if (bb.xMin < rb.xMin - 1f || bb.xMax > rb.xMax + 1f || bb.yMin < rb.yMin - 1f || bb.yMax > rb.yMax + 1f) problems.Add(tag + names[i] + " leaves the row");
                            Image plate = b.GetComponent<Image>();
                            if (plate != null && (plate.sprite != null || plate.color.a > 0.05f)) problems.Add(tag + names[i] + " must have no button plate (no green or yellow plate any more)");
                            Transform iconT = b.Find(MetaController.GameplayIconName), labelT = b.Find(MetaController.GameplayLabelName);
                            if (iconT == null || labelT == null) { problems.Add(tag + names[i] + " needs an icon and a name"); continue; }
                            if (b.Find(MetaController.GameplayRingName) != null) problems.Add(tag + names[i] + " must have no white ring any more (Final Change 3)");
                            Image icon = iconT.GetComponent<Image>();
                            Text label = labelT.GetComponent<Text>();
                            bool on = i == GameSettings.Difficulty;   // the selected one is the bigger icon with the bold white name (no ring since Final Change 3)
                            if (b.Find("Check") != null) problems.Add(tag + names[i] + " must not have a tick mark (Bug List 8 item 2a)");

                            // icon: present, never stretched, clearly larger than the old 88 px; the selected one is full strength, the others slightly faded
                            if (icon.sprite == null) problems.Add(tag + names[i] + " has no icon (fallback glyph missing)");
                            Rect ib = CanvasBox(icon.rectTransform);
                            if (Mathf.Abs(ib.width - ib.height) > 0.5f || !icon.preserveAspect) problems.Add(tag + names[i] + " icon must not be stretched");
                            if (ib.width < 100f) problems.Add(tag + names[i] + " icon must be clearly larger than the old 88 px (" + Mathf.RoundToInt(ib.width) + ")");
                            if (ib.xMin < bb.xMin - UiKit.MinSpacingPx || ib.xMax > bb.xMax + UiKit.MinSpacingPx || ib.yMax > bb.yMax + 0.5f) problems.Add(tag + names[i] + " icon leaves its slot");
                            if (on)
                            {
                                selectedIcon = ib.width;
                                if (icon.color.a < 0.99f) problems.Add(tag + names[i] + " is selected: its icon must not be faded");
                                if (Mathf.Abs(ib.width - MetaController.GameplaySelectedIconPx) > 1f) problems.Add(tag + names[i] + " the selected icon must fill the old ring box (" + Mathf.RoundToInt(ib.width) + " vs " + MetaController.GameplaySelectedIconPx + ")");
                                if (label.fontStyle != FontStyle.Bold) problems.Add(tag + names[i] + " is selected: its name must be bold");
                                if (label.color.r < 0.99f || label.color.g < 0.99f || label.color.b < 0.99f || label.color.a < 0.99f) problems.Add(tag + names[i] + " is selected: its name must be white");
                            }
                            else
                            {
                                biggestOther = Mathf.Max(biggestOther, ib.width);
                                if (icon.color.a > 0.9f || icon.color.a < 0.5f) problems.Add(tag + names[i] + " is not selected: its icon must be slightly faded (alpha " + icon.color.a.ToString("F2") + ")");
                                if (label.fontStyle == FontStyle.Bold) problems.Add(tag + names[i] + " is not selected: its name must not be bold");
                            }

                            // name: 16 sp, outlined (it sits on the art without a plate), under the icon and the ring
                            if (label.text != names[i]) problems.Add(tag + names[i] + " name text is \"" + label.text + "\"");
                            if (label.fontSize < UiKit.MinBodyTextPx - 1f) problems.Add(tag + names[i] + " name below 16 sp");
                            var outline = label.GetComponent<Outline>();
                            if (outline == null || !outline.enabled || outline.effectColor.a < 0.5f) problems.Add(tag + names[i] + " name needs an outline over the art (CUX-5)");
                            Rect lb = CanvasBox(label.rectTransform);
                            if (lb.yMax > ib.yMin + 1f) problems.Add(tag + names[i] + " name must sit under its icon");
                            if (label.preferredHeight > lb.height + 6f) problems.Add(tag + names[i] + " name is taller than its line");
                            if (lb.yMin < bb.yMin - 0.5f) problems.Add(tag + names[i] + " name leaves the row");
                            float half = label.preferredWidth * 0.5f;   // the glyphs are centred on the slot and may be a little wider than it (no plate to stay inside)
                            nameBoxes.Add(new Rect(lb.center.x - half, lb.yMin, 2f * half, lb.height));

                            // accessibility text: name, speed rule, reward bonus, "selected"
                            A11yLabel al = b.GetComponent<A11yLabel>();
                            string said = al != null ? al.Text : "";
                            if (!said.StartsWith(names[i])) problems.Add(tag + names[i] + " accessibility text must start with the name: \"" + said + "\"");
                            if (!said.Contains("speed plus " + SimConfig.DifficultyStepPercent[i] + " percent every 30 seconds, up to plus " + SimConfig.TopSpeedUpPercent(i) + " percent")) problems.Add(tag + names[i] + " accessibility text lacks the speed rule: \"" + said + "\"");
                            if (!said.Contains("crowns and coins plus " + SimConfig.RewardBonusPercent(i) + " percent")) problems.Add(tag + names[i] + " accessibility text lacks the reward bonus: \"" + said + "\"");
                            if (said.Contains("selected") != on) problems.Add(tag + names[i] + " accessibility text must say \"selected\" exactly when it is: \"" + said + "\"");
                            if (said != MetaController.GameplayA11yText(i, on)) problems.Add(tag + names[i] + " accessibility text differs from GameplayA11yText");
                        }
                        if (boxes.Count == names.Length)
                        {
                            for (int i = 1; i < boxes.Count; i++)
                            {
                                if (boxes[i].xMin < boxes[i - 1].xMax + UiKit.MinSpacingPx - 1f) problems.Add(tag + names[i - 1] + " and " + names[i] + " are closer than 8 dp");
                                if (boxes[i].center.x <= boxes[i - 1].center.x) problems.Add(tag + "buttons are not in the order Relaxed to Insane");
                            }
                            float rowCentre = rb.center.x, used = (left + right) * 0.5f;
                            if (Mathf.Abs(rowCentre - used) > 4f) problems.Add(tag + "the buttons are not centred in the row");
                        }
                        if (nameBoxes.Count == names.Length)
                        {
                            for (int i = 1; i < nameBoxes.Count; i++)
                                if (nameBoxes[i].xMin < nameBoxes[i - 1].xMax + 6f) problems.Add(tag + "the names " + names[i - 1] + " and " + names[i] + " touch or overlap");
                            if (nameBoxes[0].xMin < safeLeft - 2f || nameBoxes[nameBoxes.Count - 1].xMax > safeRight + 2f) problems.Add(tag + "a name leaves the safe area");
                        }
                        if (selectedIcon < biggestOther + 12f) problems.Add(tag + "the selected icon (" + Mathf.RoundToInt(selectedIcon) + ") must be clearly larger than the others (" + Mathf.RoundToInt(biggestOther) + ")");

                        // picking a setting stores it and moves ring, size, fade and bold name
                        RectTransform hard = FindRt("GameplayHard", row), relaxed = FindRt("GameplayRelaxed", row);
                        if (hard == null || relaxed == null) continue;
                        hard.GetComponent<Button>().onClick.Invoke();
                        if (GameSettings.Difficulty != 3) problems.Add(tag + "tapping Hard did not store the setting");
                        RectTransform hardIcon = hard.Find(MetaController.GameplayIconName) as RectTransform, relaxedIcon = relaxed.Find(MetaController.GameplayIconName) as RectTransform;
                        if (hardIcon != null && relaxedIcon != null && hardIcon.rect.width < relaxedIcon.rect.width + 12f) problems.Add(tag + "the larger icon did not move to Hard");
                        if (hard.Find(MetaController.GameplayLabelName).GetComponent<Text>().fontStyle != FontStyle.Bold || relaxed.Find(MetaController.GameplayLabelName).GetComponent<Text>().fontStyle == FontStyle.Bold) problems.Add(tag + "the bold name did not move to Hard");
                        if (!hard.GetComponent<A11yLabel>().Text.Contains("selected") || relaxed.GetComponent<A11yLabel>().Text.Contains("selected")) problems.Add(tag + "the accessibility text did not move \"selected\" to Hard");
                        if (GameSession.Cfg.ScrollStepPercent != SimConfig.DifficultyStepPercent[3]) problems.Add(tag + "Hard must set a speed-up step of " + SimConfig.DifficultyStepPercent[3] + " percent, got " + GameSession.Cfg.ScrollStepPercent);
                        float hardSlotW = CanvasBox(hard).width;
                        if (boxes.Count == names.Length && Mathf.Abs(hardSlotW - boxes[3].width) > 0.5f) problems.Add(tag + "choosing a setting must not change the slot widths");

                        // the one Endless button keeps its action: the Endless popup with START and Time Attack
                        if (!popupChecked)
                        {
                            popupChecked = true;
                            endless.GetComponent<Button>().onClick.Invoke();
                            yield return null;
                            if (FindRt("START") == null || FindRt(MetaController.TimeAttackButtonName) == null) problems.Add(tag + "the Endless button must open the Endless popup with START and Time Attack");
                        }
                    }
                }
                GameSettings.Difficulty = 0;
                GameSession.ApplyDifficulty();
                Restore(holder);
                Report(problems);
            }
        }

        /// <summary>The number of filled stars under a level node (S0..S2 at full strength), or -1 when the node shows no stars (locked).</summary>
        static int NodeStars(Transform node)
        {
            if (node.Find("S0") == null) return -1;
            int n = 0;
            for (int s = 0; s < 3; s++)
            {
                Transform t = node.Find("S" + s);
                if (t != null && t.GetComponent<Image>().color.a > 0.9f) n++;
            }
            return n;
        }

        static string PillValue(string pillName)
        {
            RectTransform pill = FindRt(pillName);
            Transform value = pill != null ? pill.Find("Value") : null;
            return value != null ? value.GetComponent<Text>().text : null;
        }

        /// <summary>
        /// Final Change 1 (owner 2026-11-22): stars, locks and the current level are kept PER Gameplay setting, so every setting has its own path through a region. Tapping a
        /// setting on the level screen redraws the WHOLE path in place: the stars under every tile, locked / open / current, both progress pills (levels of 25, stars of 75) and
        /// the scroll position; the wallet star pill keeps the sum over all settings; the gem badge reads "collected" once the level is cleared in ANY setting. The level popup
        /// shows the stars of the selected setting, "25 percent" only when THIS setting has 3 stars, and a locked level names the setting. The region lock popup names the rule.
        /// </summary>
        [UnityTest]
        public IEnumerator SwitchingTheGameplaySettingRedrawsStarsLocksAndPills()
        {
            RegionDef r1 = GameSession.Repo.GetRegionByIndex(1), r2 = GameSession.Repo.GetRegionByIndex(2);
            var levels = GameSession.Repo.LevelsOf(r1.Id);
            // Relaxed: levels 1..6 cleared (2, 3, 2, 3, 2, 3 stars = 15), level 7 is the current one. Hard: levels 1..4 cleared with 1 star each (4), level 5 is the current one.
            for (int i = 1; i <= 6; i++)
                GameSession.Progress.ApplyRun("lvl_001_" + i.ToString("D2"), new RunOutcome { Completed = true, StarMask = i % 2 == 0 ? 7 : 3, Score = 100 * i, CoinsCollected = 30, Mode = 0 });
            for (int i = 1; i <= 4; i++)
                GameSession.Progress.ApplyRun("lvl_001_" + i.ToString("D2"), new RunOutcome { Completed = true, StarMask = 1, Score = 100 * i, CoinsCollected = 30, Mode = 3 });
            int total = r1.Levels.Count;
            bool starArt = GameSession.Art != null && GameSession.Art.StarFilled != null && GameSession.Art.StarEmpty != null;
            bool gemArt = GameSession.Art != null && GameSession.Art.GemIcon != null;

            GameSettings.Difficulty = 0;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var holder = new RenderTexture[1];
            try
            {
                UiKit.SafeAreaNormalized = () => FullSafe;
                meta.ShowLevels(r1);
                yield return ApplyAspect(Aspects[0], holder);
                meta.ShowLevels(r1);   // again on the 9:16 canvas, so the path is laid out and scrolled for the size that is measured
                yield return null;
                yield return null;
                Canvas.ForceUpdateCanvases();

                // ---- Relaxed ----
                Assert.AreEqual("6/" + total, PillValue("LevelsPill"), "flag pill: levels cleared on Relaxed");
                Assert.AreEqual("15/" + total * 3, PillValue("RegionStarsPill"), "star pill: stars on Relaxed");
                Assert.AreEqual("19", PillValue("StarsPill"), "wallet star pill: all settings added up (15 Relaxed + 4 Hard)");
                RectTransform n2 = FindRt("Level2"), n5 = FindRt("Level5"), n7 = FindRt("Level7"), n8 = FindRt("Level8");
                Assert.IsNotNull(n2); Assert.IsNotNull(n5); Assert.IsNotNull(n7); Assert.IsNotNull(n8);
                if (starArt) Assert.AreEqual(3, NodeStars(n2), "Relaxed: level 2 shows its 3 Relaxed stars");
                StringAssert.Contains("3 of 3 stars on Relaxed", n2.GetComponent<A11yLabel>().Text);
                Assert.IsNotNull(n7.Find("Num"), "Relaxed: level 7 is open");
                Assert.IsNull(n7.Find(MetaController.LockedShadeName), "Relaxed: an open tile has no black layer");
                Assert.AreEqual(1.15f, n7.localScale.x, 0.01f, "Relaxed: level 7 is the current level (bigger node)");
                StringAssert.Contains("current level", n7.GetComponent<A11yLabel>().Text);
                Assert.IsNotNull(n8.Find("Num"), "Relaxed: a locked tile keeps its number (Final Bugs 1)");
                Assert.IsNotNull(n8.Find(MetaController.LockedShadeName), "Relaxed: level 8 is locked: black layer over the tile");
                Assert.IsNotNull(n8.Find(MetaController.LockedIconName), "Relaxed: level 8 is locked: small padlock bottom right");
                Assert.AreEqual(-1, NodeStars(n8), "a locked level shows no stars");
                StringAssert.Contains("locked on Relaxed", n8.GetComponent<A11yLabel>().Text);
                Rect vpBox = CanvasBox(FindRt("PathViewport"));
                Assert.IsTrue(vpBox.Contains(CanvasBox(n7).center), "Relaxed: the path is scrolled to its current level 7");

                // ---- tap Hard: the whole path follows, in place ----
                FindRt("GameplayHard").GetComponent<Button>().onClick.Invoke();
                yield return null;
                yield return null;
                Assert.AreEqual(3, GameSettings.Difficulty);
                Assert.AreEqual("Levels", meta.CurrentScreen, "the level screen stays open");
                Assert.AreEqual("4/" + total, PillValue("LevelsPill"), "flag pill: levels cleared on Hard");
                Assert.AreEqual("4/" + total * 3, PillValue("RegionStarsPill"), "star pill: stars on Hard");
                Assert.AreEqual("19", PillValue("StarsPill"), "the wallet star pill does not depend on the selected setting");
                int nodes = 0;
                foreach (Button b in FindRt("PathContent").GetComponentsInChildren<Button>(false)) if (b.name.StartsWith("Level")) nodes++;
                Assert.AreEqual(total, nodes, "one visible node per level after the redraw (the old nodes are gone)");
                n2 = FindRt("Level2"); n5 = FindRt("Level5"); n7 = FindRt("Level7");
                RectTransform n6 = FindRt("Level6");
                if (starArt) Assert.AreEqual(1, NodeStars(n2), "Hard: level 2 shows its 1 Hard star, not the 3 of Relaxed");
                StringAssert.Contains("1 of 3 stars on Hard", n2.GetComponent<A11yLabel>().Text);
                Assert.IsNotNull(n5.Find("Num"), "Hard: level 5 is open (level 4 is cleared on Hard)");
                Assert.AreEqual(1.15f, n5.localScale.x, 0.01f, "Hard: level 5 is the current level");
                if (starArt) Assert.AreEqual(0, NodeStars(n5), "Hard: level 5 has no Hard star yet");
                Assert.IsNotNull(n6.Find(MetaController.LockedShadeName), "Hard: level 6 is locked although it is cleared on Relaxed");
                Assert.IsNotNull(n6.Find("Num"), "Hard: a locked tile keeps its number");
                Assert.IsNotNull(n7.Find(MetaController.LockedShadeName), "Hard: level 7 is locked");
                Assert.AreEqual(1f, n7.localScale.x, 0.01f, "Hard: level 7 is no longer the current level");
                if (gemArt)
                {
                    Transform gem = n5.Find(MetaController.GemBadgeName);
                    Assert.IsNotNull(gem, "level 5 is a gem level: the badge shows on the open tile");
                    StringAssert.Contains("collected", gem.GetComponent<A11yLabel>().Text, "gems are paid once per level: collected because level 5 is cleared on Relaxed");
                }
                vpBox = CanvasBox(FindRt("PathViewport"));
                Assert.IsTrue(vpBox.Contains(CanvasBox(n5).center), "Hard: the path is scrolled to its current level 5");
                Assert.AreEqual(1f, FindRt("PathContent").GetComponent<CanvasGroup>().alpha, 0.001f, "the path stays visible while it is redrawn");

                // ---- level popup follows the setting ----
                meta.OnLevelTapped(levels[1]);   // level 2: 1 star on Hard, 3 on Relaxed
                yield return null;
                RectTransform panel = FindRt("Panel");
                Assert.IsNotNull(panel, "level popup on Hard");
                if (starArt)
                {
                    int filled = 0;
                    for (int s = 0; s < 3; s++) if (panel.Find("Star" + s).GetComponent<Image>().color.a > 0.9f) filled++;
                    Assert.AreEqual(1, filled, "the popup shows the stars of the selected setting (Hard: 1)");
                }
                Assert.AreEqual("100%", FindRt(CrownInfoUi.SecondValueName, panel).GetComponent<Text>().text, "Hard has 1 star: a clear still pays in full");
                meta.OnLevelTapped(levels[6]);   // level 7 is locked on Hard
                yield return null;
                Assert.AreEqual("Clear level 5 first", FindRt(MetaController.LockedLineName).GetComponent<Text>().text, "the line names the player's last OPEN level on Hard (1..4 cleared, 5 open)");
                Assert.IsFalse(FindRt("PLAY").GetComponent<Button>().interactable, "PLAY is disabled on a locked level");

                // ---- back to Relaxed ----
                meta.ShowLevels(r1);
                yield return null;
                yield return null;
                FindRt("GameplayRelaxed").GetComponent<Button>().onClick.Invoke();
                yield return null;
                Assert.AreEqual("6/" + total, PillValue("LevelsPill"), "back on Relaxed");
                Assert.AreEqual("15/" + total * 3, PillValue("RegionStarsPill"), "back on Relaxed");
                Assert.IsNotNull(FindRt("Level7").Find("Num"), "Relaxed again: level 7 is open");
                meta.OnLevelTapped(levels[1]);   // level 2 has 3 stars on Relaxed: a replay pays 25 percent
                yield return null;
                Assert.AreEqual(CoinPayoutRules.ReplayPercent + "%", FindRt(CrownInfoUi.SecondValueName, FindRt("Panel")).GetComponent<Text>().text, "3 stars in THIS setting: the replay percent");

                // ---- region lock popup: all levels on ONE setting ----
                meta.ShowMap();
                yield return null;
                yield return null;
                meta.OnRegionTapped(r2);
                yield return null;
                StringAssert.StartsWith("Clear all " + total + " levels of " + r1.Name + " on one gameplay setting to open " + r2.Name + ".", FindRt("Body").GetComponent<Text>().text);
            }
            finally
            {
                GameSettings.Difficulty = 0;
                GameSession.ApplyDifficulty();
                Restore(holder);
            }
        }
    }
}
