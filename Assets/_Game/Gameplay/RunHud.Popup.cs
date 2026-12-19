using System;
using FluffyClimbers.Economy;
using FluffyClimbers.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// THE run pop-up (owner 2026-11-30): one component for every in-run pause and game over, in every level, setting and region: Paused, Get ready, You fell, Wall touched,
    /// Rings missed, Rival won, Too slow, One Life fall, Endless and Time Attack game over, Time up. Under the header: the reason line, the floors covered (of the target, or
    /// with the best floors in Endless and Time Attack) with a progress bar, stars, coins, time (and the score in Endless). Paused buttons: Resume, Retry, Shop, Home.
    /// Game over: Retry, Shop, Home, plus the ad and gem revive wherever the run may be revived (not on a One Life level). No close X: the Android back key is Resume on a
    /// pause and Home on a game over. The level-complete results are a separate pop-up (<see cref="ShowResults"/>).
    /// </summary>
    public sealed partial class RunHud
    {
        /// <summary>Names of the pop-up parts (tests).</summary>
        public const string ReasonName = "Reason", FloorsRowName = "Result", StatsRowName = "Result2", CoinNoteName = "CoinNote", ReviveNoteName = "ReviveNote";
        public const string StarsValueName = "StarsValue", CoinsValueName = "CoinsValue", TimeValueName = "TimeValue";
        /// <summary>Names of the best-floors and crown (score) values of the Endless / Time Attack pop-up (tests).</summary>
        public const string GameOverBestName = "BestFloorsValue", GameOverCrownName = "CrownScoreValue";
        /// <summary>Name of the "Your climb" label inside the progress bar after "Rival won!" (tests).</summary>
        public const string ProgressLabelName = "ProgressLabel";

        public const string PauseTitle = "Paused", GetReadyTitle = "Get ready";
        public const string GetReadyReason = "You are back. Resume when you are ready.";
        public const string CoinNoteLevel = "Coins are paid on a clear.", CoinNoteRun = "Coins from this run.", CoinNoteRunPaused = "Coins are paid at game over.";
        public const string ReviveNoteRewind = "A revive goes back 10+ floors.", ReviveNoteTime = "A revive adds 30 seconds.";

        /// <summary>Set by RunController: what an Endless or Time Attack run would pay now (asked when a pause pop-up opens, never per frame).</summary>
        public Func<int> EndlessCoinsSoFar;

        /// <summary>What differs between the openings of the one pop-up; everything else is read from the session.</summary>
        struct RunPopup
        {
            public string Title, Reason;
            public bool GameOver;
            /// <summary>The finished Endless or Time Attack run (null on a pause and in a level).</summary>
            public EndlessReward? Endless;
            public bool AdReady;
            /// <summary>"Not ranked: no connection" (null: none); drawn as a line inside the panel.</summary>
            public string Note;
            /// <summary>The failed LEVEL run's settlement (owner 2026-12-19): coins, stars and clear line; Valid false on a pause and in Endless / Time Attack.</summary>
            public FailedRunInfo Level;
        }

        public const string UnrankedLineName = "UnrankedNote";
        RunPopup shownPopup;
        RunSession shownSession;

        /// <summary>
        /// Rebuilds the open run pop-up when the canvas or the safe area changes (rotation lock off, split screen, a foldable, tests): it is laid out for the room it has,
        /// so a changed screen shape must lay it out again. Compares a few floats per frame while a pop-up is open; never runs in play.
        /// </summary>
        sealed class PopupRefit : MonoBehaviour
        {
            RunHud hud;
            RectTransform canvasRt;
            Vector2 size;
            Rect safe;

            public void Init(RunHud owner, RectTransform canvas)
            {
                hud = owner;
                canvasRt = canvas;
                size = canvas.rect.size;
                safe = UiKit.SafeAreaNormalized();
            }

            void LateUpdate()
            {
                if (hud == null || hud.overlay != transform) return;
                Vector2 now = canvasRt.rect.size;
                Rect area = UiKit.SafeAreaNormalized();
                if ((now - size).sqrMagnitude < 0.25f && area == safe) return;
                size = now;
                safe = area;
                hud.RebuildRunPopup();
            }
        }

        /// <summary>The label inside the pop-up's progress bar: a special level's own words after a lost run (null: no label).</summary>
        string FailProgressLabel(RunSession s, bool gameOver, int floors, int target)
        {
            if (!gameOver) return null;
            for (int i = 0; i < levelHuds.Length; i++)
            {
                string l = levelHuds[i].FailProgressLabel(s, floors, target);
                if (l != null) return l;
            }
            return null;
        }

        void RebuildRunPopup()
        {
            bool hintShown = adHint != null && adHint.gameObject.activeSelf;
            ShowRunPopup(shownSession, shownPopup, true);
            if (hintShown) ShowAdNotReady();
        }

        /// <summary>The pause pop-up ("Paused", or "Get ready" after a revive).</summary>
        public void ShowPause(string title = PauseTitle)
        {
            RunSession s = run;
            string reason;
            if (title == GetReadyTitle) reason = GetReadyReason;
            else
            {
                reason = s.IsTimeAttack ? "3:00 on the clock." : null;
                if (reason == null) reason = (s.IsEndless ? null : RunSession.GoalRule(s.Spec)) ?? RunSession.DescribeGoal(s.Spec) + ".";
            }
            ShowRunPopup(s, new RunPopup { Title = title, Reason = reason });
        }

        /// <summary>
        /// A level game over (fall, wall touch, rings missed, rival won, too slow). Retry, Shop and Home stay one tap away (the revive never blocks the retry); every revive
        /// button carries an icon and a text (ad or gem price). The Watch Ad button is ALWAYS shown while the schedule has an ad revive; without a loaded ad it is dimmed.
        /// </summary>
        public void ShowFailed(RunSession s, int gems, bool adReady, FailedRunInfo paid = default(FailedRunInfo))
        {
            ShowRunPopup(s, new RunPopup { Title = s.FailTitle, Reason = s.FailReason, GameOver = true, AdReady = adReady, Level = paid });
        }

        /// <summary>Endless game over and the end of a Time Attack ("Time up!" or a fall): the same pop-up, with the score, the best floors, the coins paid and the NEW BEST rows.</summary>
        public void ShowEndlessFailed(RunSession s, EndlessReward r, bool adReady = true)
        {
            string note = UnrankedNote;
            UnrankedNote = null;
            ShowRunPopup(s, new RunPopup { Title = s.TimeUp ? "Time up!" : "You fell!", Reason = s.TimeUp ? RunSession.TimeUpReason : RunSession.FellReason, GameOver = true, Endless = r, AdReady = adReady, Note = note });
        }

        static float NoteH { get { return Mathf.Ceil(UiKit.MinBodyTextPx * UiKit.TextScale * 1.3f) + 8f; } }
        static float ReasonH { get { return 2f * Mathf.Ceil(UiKit.MinBodyTextPx * UiKit.TextScale * 1.25f) + 8f; } }

        /// <summary>
        /// A popup line that fits its box: the font is made smaller (never below the 16 sp body text) until the wrapped text fits. The size is set on the text itself,
        /// not by best fit, so what is measured is what is drawn.
        /// </summary>
        static Text PopupLine(Transform panel, string name, string text, float y, float width, float height, float x = 0f)
        {
            Text t = UiKit.AddText(panel, name, text, 42, Theme.Ink, TextAnchor.MiddleCenter, true);
            var o = t.GetComponent<Outline>();
            if (o != null) o.enabled = false;
            UiKit.Place((RectTransform)t.transform, new Vector2(0.5f, 1f), new Vector2(x, -y), new Vector2(width, height));
            t.rectTransform.pivot = new Vector2(0.5f, 1f);
            int min = Mathf.CeilToInt(UiKit.MinBodyTextPx);
            while (t.fontSize > min && t.preferredHeight > height) t.fontSize--;
            return t;
        }

        const float StatIcon = 56f, StatLeft = 8f, StatTextLeft = 68f, StatRight = 14f;

        /// <summary>Look of a stat pill of the pop-up: one centred line that shrinks to stay inside the pill at 130 percent text.</summary>
        static HudPillStyle StatStyle(float width)
        {
            return new HudPillStyle
            {
                Radius = 24f, IconSize = StatIcon, IconInset = StatLeft, IconKeepAspect = true, TextStart = StatTextLeft, TextEnd = StatRight,
                Align = HudPillAlign.Center, FontSize = 46, Shrink = true, Layout = HudPillLayout.Fixed, Width = width, Height = 96f,
            };
        }

        /// <summary>A stat pill (icon and number) of the pop-up; the pill carries a spoken label.</summary>
        static Text StatPill(RectTransform row, string name, string a11y, Sprite icon, string value, Color color, float width)
        {
            HudPillStyle st = StatStyle(width);
            HudPillParts p = HudPill.Build(row, "Pill", name, icon, Color.white, color, st, false, a11y);
            HudPill.SetValue(p, st, value);
            return p.Value;
        }

        /// <summary>The coins a level run would pay if it were cleared now (a failed run pays nothing).</summary>
        static int LevelCoinsOnClear(RunSession s, int stars)
        {
            bool cleared = GameSession.Progress != null && GameSession.Progress.IsLevelCleared(s.Level.Id, s.Mode);
            int full = CoinPayoutRules.Payout(stars, s.State.Coins, s.Region.CoinFactor, false, s.Mode);
            return RunPayRates.Apply(full, RunPayRates.Percent(true, stars, cleared));
        }

        void ShowRunPopup(RunSession s, RunPopup p, bool rebuild = false)
        {
            shownSession = s;
            shownPopup = p;
            adHint = null;
            bool endlessRun = s.IsEndless;
            // ---- revive offer: every game over, except where the run may not be revived (One Life) ----
            bool offerGems = p.GameOver && s.CanRevive;
            bool offerAd = offerGems && s.AdReviveOffered;
            bool adDim = offerAd && !p.AdReady && !s.AdRewardPending;
            string reviveNote = null;
            if (offerGems)
            {
                if (s.TimeUp) reviveNote = ReviveNoteTime;
                else if (Revival.Rewinds(s.Sim, s.Spec, in s.State)) reviveNote = ReviveNoteRewind;
            }

            // ---- numbers ----
            int floors = s.State.Row;
            int target = endlessRun ? 0 : Mathf.Max(1, s.Spec.TargetRow());
            int best = 0;
            if (endlessRun) best = p.Endless.HasValue ? (p.Endless.Value.NewBest ? p.Endless.Value.Floors : p.Endless.Value.BestBefore) : Mathf.Max(bestBefore, floors);
            int stars = 0;
            for (int m = s.State.StarMask & 7; m != 0; m >>= 1) stars += m & 1;
            string coins;
            string coinNote;
            bool failedLevel = !endlessRun && p.GameOver && p.Level.Valid;
            if (failedLevel) { coins = "+" + p.Level.Coins; coinNote = FailedLevelSettlement.NoteText(p.Level); }   // built once per opening, never per frame
            else if (!endlessRun) { coins = LevelCoinsOnClear(s, stars).ToString(); coinNote = CoinNoteLevel; }
            else if (p.Endless.HasValue) { coins = "+" + p.Endless.Value.Coins; coinNote = CoinNoteRun; }
            else { coins = (EndlessCoinsSoFar != null ? EndlessCoinsSoFar() : 0).ToString(); coinNote = CoinNoteRunPaused; }

            // ---- the timed rows (Time and Pace against the best, NEW BEST) of a finished Endless / Time Attack run ----
            bool timed = p.Endless.HasValue;
            ResultTiming timing = default(ResultTiming);
            if (timed) timing = ResultTiming.For(s, LastRecord(true), true, p.Endless.Value.NewBest);

            // ---- height: nothing is scaled, every part is budgeted; on a short screen the extras give way first ----
            const float Top = 190f, Gap = 8f, RowH = 96f, BarBlock = 62f;
            float actionTop = ButtonY + ButtonSizeFor(150f);
            float reviveH = ReviveButtonH;
            float hintH = adDim ? AdHintH + 8f : 0f;
            float reviveBlock = offerGems ? (reviveNote != null ? NoteH + 2f * Gap : 0f) + reviveH + 24f + hintH : 0f;
            float unrankedH = string.IsNullOrEmpty(p.Note) ? 0f : NoteH + Gap;
            float noteH = failedLevel ? ((p.Level.DailyLimitReached || p.Level.TooShortForCoins) ? ReasonH + NoteH : ReasonH) : NoteH;   // the failed-level note has two lines: what is paid, the stars and clear line
            float baseH = Top + ReasonH + Gap + RowH + Gap + BarBlock + RowH + Gap + noteH + Gap + unrankedH + reviveBlock + 24f + actionTop;
            float canvasH = ((RectTransform)canvas.transform).rect.height;
            if (canvasH <= 1f) canvasH = UiKit.CanvasSizeRef().y;
            float availH = canvasH * UiKit.SafeAreaNormalized().height;
            float timingH = timed ? 2f * 102f + timing.TailHeight : 0f;
            if (timed && baseH + timingH > availH) { timing.Merged = true; timingH = 2f * 102f + timing.TailHeight; }
            if (timed && baseH + timingH > availH) { timing.Hidden = true; timingH = 2f * 102f; }
            if (timed && baseH + timingH > availH) { timed = false; timingH = 0f; }
            bool showCoinNote = baseH + timingH <= availH;   // the last thing to give way on a very low screen
            float panelH = baseH + timingH - (showCoinNote ? 0f : noteH + Gap);

            OpenOverlay(p.Title, panelH, false);
            if (p.GameOver && !rebuild) AudioManager.Play(Sfx.Fail);
            overlay.gameObject.AddComponent<PopupRefit>().Init(this, (RectTransform)canvas.transform);
            if (p.GameOver) OnClose = () => { if (OnMenu != null) OnMenu(); };
            else OnClose = () => { if (OnResume != null) OnResume(); };
            Transform panel = PanelOf();
            float y = Top;

            // reason (a special level may put a badge beside it, for example the grey race flag after a lost race)
            bool badge = false;
            if (p.GameOver) for (int i = 0; i < levelHuds.Length; i++) badge |= levelHuds[i].FailBadge(panel, s, y, ReasonH);
            PopupLine(panel, ReasonName, p.Reason, y, badge ? 640f : 780f, ReasonH, badge ? 60f : 0f).fontStyle = FontStyle.Italic;
            y += ReasonH + Gap;

            // floors covered, with the bar
            RectTransform row1 = ToyKit.PillRow(panel, FloorsRowName, y, RowH);
            StatPill(row1, "FloorsValue", "Floors covered", ToyKit.Get("icon_tower"), floors.ToString(), Color.white, 300f);
            if (!endlessRun) StatPill(row1, "TargetValue", "Floors to reach", ToyKit.Get("icon_flag"), target.ToString(), new Color(1f, 0.95f, 0.6f), 300f);
            else StatPill(row1, GameOverBestName, "Best floors", ToyKit.Get("icon_tower"), "Best " + best, new Color(1f, 0.9f, 0.4f), 420f);
            y += RowH + Gap;
            ProgressBar(panel, y, floors / (float)Mathf.Max(1, endlessRun ? Mathf.Max(best, floors) : target), FailProgressLabel(s, p.GameOver, floors, target));
            y += BarBlock;

            // stars (levels) or score (Endless), coins, time (the timed rows below show it when they are there)
            RectTransform row2 = ToyKit.PillRow(panel, StatsRowName, y, RowH);
            if (!endlessRun) StatPill(row2, StarsValueName, "Stars collected", art != null ? art.StarFilled : null, stars + "/3", Color.white, 260f);
            else StatPill(row2, GameOverCrownName, "Score", ToyKit.Get("icon_crown"), CrownScore.FromScore(s.State.Score, s.Mode).ToString(), Color.white, 260f);
            StatPill(row2, CoinsValueName, failedLevel ? "Coins paid when you leave" : "Coins so far", art != null ? art.CoinIcon : null, coins, new Color(1f, 0.92f, 0.5f), 260f);
            if (!timed) StatPill(row2, TimeValueName, "Time", ToyKit.Get("icon_dial"), TimeRecords.FormatTime(s.RunTicks), Color.white, 260f);
            y += RowH + Gap;
            if (showCoinNote)
            {
                PopupLine(panel, CoinNoteName, coinNote, y, 780f, noteH);
                y += noteH + Gap;
            }
            if (!string.IsNullOrEmpty(p.Note))
            {
                PopupLine(panel, UnrankedLineName, p.Note, y, 780f, NoteH);
                y += NoteH + Gap;
            }
            if (timed) timing.Build(panel, y, y + 102f, y + 204f);

            // revive line
            if (offerGems) BuildReviveLine(panel, s, offerAd, adDim, actionTop + 24f);
            if (reviveNote != null) PopupLine(panel, ReviveNoteName, reviveNote, panelH - (actionTop + 24f + reviveH + hintH) - NoteH - Gap, 780f, NoteH);

            Act retry = MakeAct("Retry", p.GameOver ? "Try again" : "Restart", p.GameOver ? 1 : 0, Glyphs.Restart, 150f, () => { if (OnRetry != null) OnRetry(); });
            Act shopAct = MakeAct("Shop", "Shop", 0, ToyKit.Get("icon_shop"), 150f, OpenShop);
            Act home = MakeAct("Home", "Level select", 2, ToyKit.Get("icon_home"), 150f, () => { if (OnMenu != null) OnMenu(); });
            if (p.GameOver) OverlayRow(retry, shopAct, home);
            else OverlayRow(MakeAct("Resume", "Resume", 1, ToyKit.Get("icon_play"), 150f, () => { if (OnResume != null) OnResume(); }), retry, shopAct, home);
            FitPanelToSafeArea();
        }

        /// <summary>ONE line: the ad revive (left) and the gem revive (right); a lone gem button is centred and wider. Schedule: <see cref="RevivePolicy"/>.</summary>
        void BuildReviveLine(Transform panel, RunSession s, bool offerAd, bool adDim, float reviveY)
        {
            float w = offerAd ? ReviveBtnW : ReviveBtnWSolo;
            float step = ReviveBtnW + ReviveGap;
            int cost = s.NextReviveCost;
            if (offerAd)
            {
                // Ads review 2026-12-19: the ad revive was an icon alone and only 9 of about 290 offers were taken, so it now reads "FREE REVIVE" next to the Ads icon (the gem revive shows its price):
                // the player sees at a glance that this one costs nothing (owner 2026-12-19: "FREE" alone was not enough). The text may wrap to two lines inside the button.
                // The accessibility label still says "Watch an ad" until the ad was watched.
                bool adIconOnly = false;
                string adLabel = "FREE REVIVE";
                string adA11y = s.AdRewardPending ? "Revive for free, ad watched" : (adDim ? "Watch an ad to revive, not ready yet" : "Watch an ad to revive");
                Button adBtn = ReviveButton(panel, adLabel, adA11y, ToyKit.AdsIcon, 1, -step * 0.5f, reviveY, w, () => { if (OnReviveAd != null) OnReviveAd(); }, adIconOnly);
                if (adDim)
                {
                    // Dimmed, never hidden or disabled: the tap still reaches RunController, which starts an ad load and calls ShowAdNotReady.
                    Image bi = adBtn.GetComponent<Image>();
                    if (bi != null) bi.color = new Color(0.55f, 0.55f, 0.55f, 0.85f);
                    Text bt = adBtn.GetComponentInChildren<Text>();
                    Image adIc = adBtn.transform.Find("Icon") != null ? adBtn.transform.Find("Icon").GetComponent<Image>() : null;
                    if (adIc != null) adIc.color = new Color(1f, 1f, 1f, 0.6f);
                    if (bt != null) bt.color = new Color(0.10f, 0.06f, 0.14f, 0.8f);
                    Text hint = UiKit.AddText(panel, "AdHint", AdNotReadyText, 38, Theme.Ink, TextAnchor.MiddleCenter, true);
                    hint.fontStyle = FontStyle.Bold;
                    Outline rim = hint.GetComponent<Outline>();
                    if (rim != null) rim.enabled = false;   // ink on the light card needs no dark rim (CUX-5)
                    UiKit.Place((RectTransform)hint.transform, new Vector2(0.5f, 0f), new Vector2(0f, reviveY + ReviveButtonH + 8f), new Vector2(780f, AdHintH));
                    hint.gameObject.SetActive(false);
                    adHint = hint;
                }
            }
            // Too few gems: the button stays enabled and opens the Gems tab of the shop; the revive is taken by tapping again.
            ReviveButton(panel, cost.ToString(), "Revive for " + cost + " gems", ToyKit.Get("icon_gem"), 0, offerAd ? step * 0.5f : 0f, reviveY, w, () =>
            {
                if (GameSession.Progress != null && GameSession.Progress.Gems < cost) OpenShopTab(ShopScreen.TabGems);
                else if (OnRevive != null) OnRevive();
            });
        }
    }
}
