using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Leaderboard;
using FluffyClimbers.Monetization;
using FluffyClimbers.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The Run scene driver: a fixed 60 Hz simulation clock (accumulator), input, view, HUD and the end-of-run flow.
    /// Owner decision: a run ends at goal completion or when the player falls; failed runs pay nothing.
    /// </summary>
    public sealed class RunController : MonoBehaviour
    {
        const float StepSeconds = 1f / SimConfig.TicksPerSecond;
        const int MaxStepsPerFrame = 6;

        public RunSession Session { get; private set; }
        public RunInputReader Input { get; private set; }
        public RunHud Hud { get; private set; }
        public RunView View { get; private set; }
        public bool Paused { get; private set; }
        public RewardResult LastReward { get; private set; }
        /// <summary>Test hook: when set, this hero's powers are used in the next run instead of the chosen character's (null = the chosen character).</summary>
        public static CharacterSpec HeroOverride;

        float acc;
        bool endHandled;
        int lastPicked;
        float shotTimer;

        /// <summary>The leaderboard seed ticket of the run that is playing (null = a local seed: the run is never uploaded). Set when the run begins, read when it ends.</summary>
        public StartTicket CurrentTicket { get; private set; }
        /// <summary>True when the player takes part but the current run began without a server ticket: the results card says so (owner item 11).</summary>
        public bool UnrankedNoConnection { get; private set; }

        void Start()
        {
            GameSession.EnsureInit();
            Input = new RunInputReader();
            RunTarget target = GameSession.SelectedTarget;
            // Signed in with consent: the first run of the scene needs a server seed. Wait briefly (the run has not started, nothing is on screen yet); a slow or failed call starts the run unranked.
            if (LeaderboardHub.WantsTicket && !LeaderboardHub.HasTicket(target.TicketKind, target.Id, GameSettings.Difficulty))
            {
                StartCoroutine(StartAfterTicket(target));
                return;
            }
            Start(target);
        }

        System.Collections.IEnumerator StartAfterTicket(RunTarget target)
        {
            bool answered = false;
            int mode = GameSettings.Difficulty;
            string kind = target.TicketKind, id = target.Id;
            LeaderboardHub.RequestTicket(kind, id, mode, t => answered = true);
            float start = Time.unscaledTime;
            // up to TicketWaitPolicy.MaxWaitSeconds: a ticket that is still on its way (also an earlier prefetch) is awaited; a failed request ends the wait at once and the run starts unranked
            while (TicketWaitPolicy.KeepWaiting(LeaderboardHub.HasTicket(kind, id, mode), !answered || LeaderboardHub.TicketInFlight(kind, id, mode), Time.unscaledTime - start)) yield return null;
            Start(target);   // a ticket that arrives after this point is only cached for the NEXT run: the run never reseeds mid-run
        }

        /// <summary>Takes the cached server ticket of this exact run (null when there is none), and asks for the next one in the background (a retry or the next level uses it).</summary>
        StartTicket TakeTicket(string kind, string target)
        {
            if (!LeaderboardHub.WantsTicket) return null;
            int mode = GameSettings.Difficulty;
            StartTicket t = LeaderboardHub.TryTakeTicket(kind, target, mode);
            LeaderboardHub.Prefetch(kind, target, mode);
            return t;
        }

        public void StartRun(string levelId) { Start(RunTarget.Level(levelId)); }

        /// <summary>Endless mode (owner decision 2026-10-20): a new tower of the region with a fresh seed, stored in GameSession.EndlessSeed.</summary>
        public void StartEndlessRun(string regionId) { Start(RunTarget.Endless(regionId)); }

        /// <summary>The 3:00 Time Attack (doc 46 section 7): a new tower of the region, a countdown from the first jump ("Time up!" can be revived for 30 s more); the score is the floors reached.</summary>
        public void StartTimeAttackRun(string regionId) { Start(RunTarget.TimeAttack(regionId)); }

        /// <summary>
        /// THE run start path: a campaign level, an Endless tower or a Time Attack tower, all through one sequence (select the target, apply the Gameplay setting, take the server ticket, draw the seed,
        /// build the session, begin). Every attempt (first start, retry, next level, re-entering the Run scene) gets a new seed (the ticket's, else a local one); a revive keeps the same session and layout.
        /// </summary>
        public void Start(RunTarget target)
        {
            GameSession.ApplyTarget(target);
            GameSession.ApplyDifficulty();
            if (target.IsLevel && GameSession.Progress != null) GameSession.Progress.RecordLevelStarted(GameSettings.Difficulty);   // reward statistics: a hard level was played
            // a QA seed override on a level is never ranked
            StartTicket ticket = target.IsLevel && GameSession.FixedAttemptSeed != 0 ? null : TakeTicket(target.TicketKind, target.Id);
            if (target.IsLevel) GameSession.AttemptSeed = ticket != null ? ticket.Seed : GameSession.NewAttemptSeed();
            else GameSession.EndlessSeed = ticket != null ? ticket.Seed : GameSession.NewEndlessSeed();
            CurrentTicket = ticket;
            UnrankedNoConnection = TicketWaitPolicy.ShowUnrankedNote(LeaderboardHub.WantsTicket && GameSession.FixedAttemptSeed == 0, ticket != null);
            BeginRun(GameSession.CreateSession(target));
            if (target.IsLevel) Debug.Log("Run layout: " + Session.LayoutInfo);
        }

        void BeginRun(RunSession session)
        {
            SettleEndlessRun();   // a finished Endless / Time Attack run that was not revived and finished again is paid and recorded now
            SettleFailedLevel();  // a failed level attempt the player left through Retry / Next is paid now (exactly once)
            ReportRunStats();   // combos and power-ups of the previous attempt (retry, next level)
            if (Session != null && GameSession.Progress != null) Session.SettlePowerUps(GameSession.Progress);   // units used in the previous attempt (retry, next level)
            if (View != null) Destroy(View.gameObject);
            if (Hud != null) Destroy(Hud.gameObject);

            Session = session;
            Session.Mode = GameSettings.Difficulty;   // timed records are per Gameplay mode
            CharacterSpec runHero = HeroOverride ?? CharacterCatalog.Selected.Info;
            Session.HeroId = runHero != null && runHero.Id != null ? runHero.Id : "";
            // one roll per copy (owner 2026-11-17): the run plays, and the leaderboard replays, the roll of the CHOSEN copy (GameSession.BuildRunCfg uses the same copy)
            Session.HeroVariant = runHero != null && GameSession.Progress != null && runHero.Id == CharacterCatalog.Selected.Id ? GameSession.Progress.HeroVariant(runHero.Id, CharacterCatalog.SelectedCopy) : 0;
            if (GameSession.Progress != null) Session.ApplyStock(GameSession.Progress.BuildRunStock());   // before the HUD is built: it makes one button per owned type
            Session.ApplyHeroPowers(HeroRolls.Rolled(HeroOverride ?? CharacterCatalog.Selected.Info, Session.HeroVariant));   // the chosen COPY's free powers (rolled with its stats, owner Final Change 2; none for Common and Uncommon heroes); before the HUD is built too
            acc = 0f;
            endHandled = false;
            Paused = false;
            lastPicked = 0;
            Input.Clear();

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            var viewGo = new GameObject("RunView");
            View = viewGo.AddComponent<RunView>();
            View.Build(Session, GameSession.Art, cam);

            var hudGo = new GameObject("RunHudRoot");
            Hud = hudGo.AddComponent<RunHud>();
            Hud.Build(Session, GameSession.Art);
            Input.Pad = Hud.Pad;
            Hud.EndlessCoinsSoFar = EndlessCoinsNow;
            Hud.OnPause = Pause;
            Hud.OnResume = Resume;
            Hud.OnRetry = Restart;
            Hud.OnDoubleCoins = DoubleCoins;
            Hud.OnMenu = () => ExitWithAd(ExitToMeta);
            Hud.OnShopGate = go => ExitWithAd(go);
            Hud.OnNext = PlayNext;
            Hud.OnRevive = Revive;
            Hud.OnReviveAd = ReviveByAd;
            Haptics.Warmup();      // the vibrator and its two effects are fetched before the run, never on the first press
            // Loads only what this run can use (ads review 2026-12-19): revive, x2 on level runs, and the interstitial only when the NEXT exit makes one due. The daily and shop ads load when their card is drawn.
            AdGate.PreloadForRun(!Session.IsEndless && !Session.IsTimeAttack, ExitPolicy().NearDue);
            Hud.OnPower = type => Input.LatchPower((PowerUp)type);
        }

        /// <summary>Script time per frame (milliseconds), for the CUX-1 budget tests and on-device profiling.</summary>
        public sealed class FrameStats
        {
            public int Frames;
            public double TotalMs;
            public double MaxMs;
            public double AverageMs { get { return Frames == 0 ? 0.0 : TotalMs / Frames; } }
            public void Reset() { Frames = 0; TotalMs = 0.0; MaxMs = 0.0; }
        }

        public readonly FrameStats Stats = new FrameStats();

        void Update()
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Tick();
            double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            Stats.Frames++;
            Stats.TotalMs += ms;
            if (ms > Stats.MaxMs) Stats.MaxMs = ms;
        }

        // A phone call, the home button or a notification shade must never cost the player a run (CUX-6).
        void OnApplicationPause(bool paused) { if (paused) Pause(); }
        void OnApplicationFocus(bool focus) { if (!focus) Pause(); }

        // A purchase during the run (the saved inventory changed) must reach the run at once: the stock and the buttons follow (RunSession.SyncStock, PowerUpBar.SyncOwned).
        bool stockDirty;
        ProgressService hookedProgress;
        void MarkStockDirty() { stockDirty = true; }
        void OnDestroy()
        {
            SettleEndlessRun();
            SettleFailedLevel();
            if (hookedProgress != null) hookedProgress.Changed -= MarkStockDirty;
        }

        void Tick()
        {
            if (Session == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);   // the game never changes timeScale; deltaTime also honours Time.captureFramerate in tests
            if (PhoneBackKey.WasPressedThisFrame()) Back();
            Input.Update();
            if (GameSession.Progress != null && hookedProgress != GameSession.Progress)
            {
                if (hookedProgress != null) hookedProgress.Changed -= MarkStockDirty;
                hookedProgress = GameSession.Progress;
                hookedProgress.Changed += MarkStockDirty;
                stockDirty = true;
            }
            if (stockDirty) { stockDirty = false; Session.SyncStock(GameSession.Progress.BuildRunStock()); }
            if (!Paused && !Session.Over && Hud.IntroRemaining <= 0f && GameSession.Progress != null) GameSession.Progress.FeedPlayTime(dt, false, Session.Region.Index);   // reward statistics: play time (no file write in a run)

            bool introDone = Hud.IntroRemaining <= 0f;
            if (!Paused && !Session.Over && introDone)
            {
                acc += dt;
                int steps = 0;
                while (acc >= StepSeconds && steps < MaxStepsPerFrame && !Session.Over)
                {
                    int bits = Input.ReadTick();
                    Session.Step(bits);
                    int picked = PickedCount(in Session.State);
                    bool got = picked > lastPicked;
                    lastPicked = picked;
                    View.OnTick(got, Session.State.X.F(), Session.State.Y.F() + 0.5f);
                    acc -= StepSeconds;
                    steps++;
                }
                if (steps == MaxStepsPerFrame) acc = 0f;   // never spiral after a long frame
            }
            View.Render(Mathf.Clamp01(acc / StepSeconds), dt);
            Hud.Refresh(Session, Paused ? 0f : dt);   // the intro countdown and the cue timers stand still while paused (Final Bugs 2 #29)
            Hud.FadePadsBehindHero(View.HeroScreenRect(), dt);

            if (Session.Over && !endHandled)
            {
                if (Session.GoalReached && !GameSettings.ReducedMotion)
                {
                    if (!View.WarpActive) Haptics.Strong();   // the clear is felt when the top is reached
                    View.PlayWarp();                       // Momo flies into the galaxy portal first
                    if (View.WarpDone) HandleEnd();
                }
                else HandleEnd();
            }
        }

        /// <summary>Everything the hero has taken so far (stars, gems, hidden gems, coins and Sky Hoops rings): a rise between two ticks plays the pickup effect and sound.</summary>
        public static int PickedCount(in SimState s) => s.Stars + s.Gems + s.HiddenGems + s.Coins + s.Rings;

        void HandleEnd()
        {
            endHandled = true;
            if (GameSession.Progress != null) Session.SettlePowerUps(GameSession.Progress);
            if (Session.IsEndless)
            {
                // The run may still be revived (owner 2026-11-30), so it is paid, recorded and uploaded once, when the player leaves it (SettleEndlessRun). Until then it is
                // kept on the device (EndlessSettlement.Stash), so closing the app on the game over loses nothing (CUX-8). The pop-up shows exactly what the settlement will do.
                Haptics.Strong();
                RunRecord record = Session.BuildRunRecord(Application.version);   // Kind (Endless or TimeAttack) comes from the session; Coins = the combo coins of the run
                string day = EndlessRewards.DayKey(System.DateTime.UtcNow);
                RecordResult recorded;
                endlessReward = EndlessSettlement.Preview(GameSession.Progress, GameSession.Repo, Session.BuildRunRecord(Application.version), day, out recorded);
                pending = new PendingEndlessRun { Record = record, DayKey = day };
                pendingScore = Session.State.Score;
                pendingTicket = CurrentTicket;
                pendingSession = Session;
                EndlessSettlement.Stash(pending);
                ReportRunStats();
                GameSession.LastResult = new RunResult { Endless = true, TimeAttack = Session.IsTimeAttack, RegionId = Session.Region.Id, Floors = Session.State.Row, Score = Session.State.Score, EndlessReward = endlessReward, Ticks = record.Ticks, PaceNumerator = record.Floors, PaceDenominator = record.Ticks, Revived = record.Revived, Record = recorded };
                ShowFailedOffer();
                return;
            }
            if (Session.GoalReached)
            {
                DropPendingFailedLevel();   // revived after a failure and then cleared: only the completed reward is paid, never both
                if (GameSettings.ReducedMotion) Haptics.Strong();   // no warp with reduced motion: the buzz comes with the results
                RewardResult reward = GameSession.Progress.ApplyRun(Session.Level.Id, Session.BuildOutcome());
                ReviewService.NoteLevelWon();   // asked later, back in the menus (Quick Fixes 3)
                Hud.RunPaid = true;   // the wallet now holds the picked gems (Final Bugs 2 #1)
                Session.MarkStatsReported();   // the outcome carried the combo and power-up statistics
                GameSession.Progress.FlushPlayTime();
                LastReward = reward;
                RunRecord levelRecord = Session.BuildRunRecord(Application.version);
                RecordResult levelRecorded = GameSession.Progress.RecordRun(levelRecord);   // doc 46: best Pace and Time per level and mode, medal (revived runs count)
                LeaderboardRunGlue.Upload(levelRecord, Session.State.Score, CurrentTicket, GameSession.Progress);   // a completed level only; the fresh record, not the stored best
                LevelDef nextForTicket = GameSession.NextLevel(Session.Level, Session.Mode);   // the next level on the path of the setting this run was played in (null when it is not open there)
                if (nextForTicket != null && LeaderboardHub.WantsTicket) LeaderboardHub.Prefetch("level", nextForTicket.Id, GameSettings.Difficulty);   // "Next level" finds its ticket ready
                GameSession.LastResult = new RunResult { LevelId = Session.Level.Id, Completed = true, Reward = reward, Stars = reward.Stars, Score = Session.State.Score, Floors = levelRecord.Floors, Ticks = levelRecord.Ticks, PaceNumerator = levelRecord.Floors, PaceDenominator = levelRecord.Ticks, Revived = levelRecord.Revived, Record = levelRecorded };
                doubleCoinsUsed = false;
                bool offerDouble = ProgressService.DoubleCoinsAmount(reward) > 0 && AdGate.IsRewardedReady(AdPlacements.DoubleReward);   // hidden when no ad is ready
                Hud.UnrankedNote = UnrankedNoConnection ? TicketWaitPolicy.UnrankedNoteText : null;
                Hud.ShowResults(Session, reward, nextForTicket != null, offerDouble);   // "Next level" only when the next level is open in the setting of this run
            }
            else
            {
                Haptics.Strong();
                ReportRunStats();
                // Owner 2026-12-19: a failed level run pays 75 percent coins, saves its stars and may count as a clear, any level type. A revive may still carry it on, so it is paid and
                // uploaded once, when the player leaves the pop-up (SettleFailedLevel); until then it is kept on the device (FailedLevelSettlement.Stash).
                StashFailedLevel();
                ShowFailedOffer();
            }
        }

        // ---- level failure: the attempt waits here until the player leaves the pop-up (a revive may carry it on) ----
        PendingFailedLevel pendingFail;
        RunRecord pendingFailRecord;
        int pendingFailScore;
        StartTicket pendingFailTicket;
        RunSession pendingFailSession;
        FailedRunInfo failedInfo;

        void StashFailedLevel()
        {
            if (Session == null || Session.IsEndless || Session.Level == null || GameSession.Progress == null) return;
            pendingFail = new PendingFailedLevel { LevelId = Session.Level.Id, Outcome = Session.BuildOutcome() };   // after ReportRunStats: the statistics deltas are already booked
            pendingFailRecord = Session.BuildRunRecord(Application.version);
            pendingFailScore = Session.State.Score;
            pendingFailTicket = CurrentTicket;   // a failed level run needs the same start ticket as a normal level run
            pendingFailSession = Session;
            FailedLevelSettlement.Stash(pendingFail);
            failedInfo = FailedLevelSettlement.Preview(GameSession.Progress, pendingFail.LevelId, pendingFail.Outcome);
        }

        /// <summary>The attempt was completed after a revive (or is gone): nothing is settled as a failure.</summary>
        void DropPendingFailedLevel()
        {
            if (pendingFail == null) return;
            pendingFail = null;
            pendingFailRecord = null;
            pendingFailTicket = null;
            pendingFailSession = null;
            failedInfo = default(FailedRunInfo);
            FailedLevelSettlement.Discard();
        }

        /// <summary>Pays, records and uploads the last failed level attempt, once. Safe to call at any time (Retry, Next, Home, Shop, back key, scene exit, app quit).</summary>
        public void SettleFailedLevel()
        {
            if (pendingFail == null || GameSession.Progress == null) return;
            RefreshPendingFail();
            PendingFailedLevel p = pendingFail;
            RunRecord rec = pendingFailRecord;
            int score = pendingFailScore;
            StartTicket ticket = pendingFailTicket;
            pendingFail = null;   // first: a second call (OnDestroy after ExitToMeta) finds nothing
            pendingFailRecord = null;
            pendingFailTicket = null;
            pendingFailSession = null;
            failedInfo = default(FailedRunInfo);
            LastReward = FailedLevelSettlement.Settle(GameSession.Progress, p);
            if (rec != null && FailedRunRules.CountsAsClear(p.Outcome.StarMask))
            {
                rec.Failed = true;   // pace and medal by floors, never a best time (owner 2026-12-19); only a failed run with 2+ stars records
                GameSession.Progress.RecordRun(rec);
            }
            GameSession.Progress.FlushPlayTime();
            LeaderboardRunGlue.Upload(rec, score, ticket, GameSession.Progress);   // the fresh record of the run; revived runs count too
        }

        /// <summary>The run was revived and is going on: the waiting attempt becomes the whole run so far (stars taken after the revive count), so leaving from the pause pop-up, or closing the app there, settles all of it.</summary>
        void RefreshPendingFail()
        {
            if (pendingFail == null || Session == null || Session != pendingFailSession || Session.Over || !Session.RunRevived) return;
            ReportRunStats();
            pendingFail.Outcome = Session.BuildOutcome();
            pendingFailRecord = Session.BuildRunRecord(Application.version);
            pendingFailScore = Session.State.Score;
            FailedLevelSettlement.Stash(pendingFail);
        }

        // ---- Endless / Time Attack: the finished run waits here until the player leaves it (a revive may carry it on) ----
        PendingEndlessRun pending;
        int pendingScore;
        StartTicket pendingTicket;
        EndlessReward endlessReward;
        RunSession pendingSession;

        /// <summary>Pays, records and uploads the last Endless / Time Attack game over, once. Safe to call at any time.</summary>
        public void SettleEndlessRun()
        {
            if (pending == null || GameSession.Progress == null) return;
            RefreshPendingRun();
            PendingEndlessRun p = pending;
            pending = null;
            RecordResult recorded;
            EndlessSettlement.Settle(GameSession.Progress, p, out recorded);
            LeaderboardRunGlue.Upload(p.Record, pendingScore, pendingTicket, GameSession.Progress);   // the fresh record of the run; revived runs count too
        }

        /// <summary>
        /// The run was revived and is going on again: what is waiting to be settled becomes the WHOLE run so far (before and after the revive, owner 2026-11-30), so leaving it
        /// from the pause pop-up, or the app being closed there, records everything once. At a game over the waiting record is already the whole run.
        /// </summary>
        void RefreshPendingRun()
        {
            if (pending == null || Session == null || Session != pendingSession || Session.Over || !Session.RunRevived) return;
            pending.Record = Session.BuildRunRecord(Application.version);
            pendingScore = Session.State.Score;
            EndlessSettlement.Stash(pending);
        }

        int EndlessCoinsNow()
        {
            if (Session == null || !Session.IsEndless || GameSession.Progress == null) return 0;
            RecordResult recorded;
            return EndlessSettlement.Preview(GameSession.Progress, GameSession.Repo, Session.BuildRunRecord(Application.version), EndlessRewards.DayKey(System.DateTime.UtcNow), out recorded).Coins;
        }

        void OnApplicationQuit() { SettleEndlessRun(); SettleFailedLevel(); }

        /// <summary>Reward statistics of a run that did not complete a level (or ended endless): new combo chains, best combo, power-ups used, pending play time. Safe to call repeatedly.</summary>
        void ReportRunStats()
        {
            if (Session == null || GameSession.Progress == null) return;
            GameSession.Progress.RecordRunStats(Session.BuildOutcome());
            Session.MarkStatsReported();
            GameSession.Progress.FlushPlayTime();
        }

        /// <summary>
        /// Android back (Final Bugs 2 #26): on a run pop-up it acts as that pop-up's close (pause and "Get ready" resume, end pop-ups leave for the level select, the shop goes
        /// back one step); in play it pauses. Ignored while an ad is up. True when it did something.
        /// </summary>
        public bool Back()
        {
            if (adBusy || Session == null || Hud == null) return false;
            if (Hud.HandleBack()) return true;
            if (Session.Over || Paused) return false;
            Pause();
            return true;
        }

        public void Pause()
        {
            if (Session == null || Session.Over || Paused) return;
            Paused = true;
            if (GameSession.Progress != null) Session.SettlePowerUps(GameSession.Progress);
            ReportRunStats();
            RefreshPendingRun();
            RefreshPendingFail();
            Hud.ShowPause();
        }

        public void Resume()
        {
            Paused = false;
            Hud.CloseOverlay();
            Input.Clear();
        }

        /// <summary>The game-over pop-up of the finished run (again after a declined ad).</summary>
        void ShowFailedOffer()
        {
            bool adReady = AdGate.IsRewardedReady(AdPlacements.Revive);
            if (Session.IsEndless)
            {
                Hud.UnrankedNote = UnrankedNoConnection ? TicketWaitPolicy.UnrankedNoteText : null;
                Hud.ShowEndlessFailed(Session, endlessReward, adReady);
            }
            else Hud.ShowFailed(Session, GameSession.Progress != null ? GameSession.Progress.Gems : 0, adReady, pendingFail != null && Session == pendingFailSession ? failedInfo : default(FailedRunInfo));
        }

        bool adBusy;

        /// <summary>The restart itself (no ad): a fresh attempt of the same level, Endless or Time Attack tower.</summary>
        void RestartNow()
        {
            if (Session == null) return;
            Start(Session.IsTimeAttack ? RunTarget.TimeAttack(Session.Region.Id) : Session.IsEndless ? RunTarget.Endless(Session.Region.Id) : RunTarget.Level(GameSession.CurrentLevelId));
        }

        /// <summary>
        /// Restart (Retry on a game over or a pause popup, "Play again" on the results), for every level type and mode. Owner 2026-11-30: paused, game-over and finished exits share
        /// one every-5th-exit counter that survives app restarts (<see cref="InterstitialPolicy"/>, owner 2026-12-17); consent and a loaded ad apply (no time gap), a blocked ad stays pending. The new run starts when the ad closes or fails,
        /// never later (CUX-7: the one-tap retry is never blocked).
        /// </summary>
        void Restart()
        {
            ExitWithAd(RestartNow);
        }

        /// <summary>
        /// Every way out of a run (Restart, Retry, Play again, Next, Home, X, Shop gate) goes through here. The ad (when due) shows BEFORE the player goes on; then
        /// <paramref name="go"/> runs whether the ad showed, failed or was not due, so leaving is never blocked. Paused or not, each call is one exit event (<c>OnExit</c>, every 5th).
        /// </summary>
        void ExitWithAd(System.Action go)
        {
            if (adBusy || Session == null) return;
            InterstitialPolicy policy = ExitPolicy();
            bool consent = Services.ConsentGiven;
            bool ready = AdGate.IsInterstitialReady(AdPlacements.RestartInterstitial);
            bool show = policy.OnExit(consent, ready);
            if (!show)
            {
                if (policy.LastSkipReason != null) Debug.Log("[Ads] interstitial skipped (stays pending): " + policy.LastSkipReason);
                if (policy.Pending && consent) AdGate.PreloadInterstitial(AdPlacements.RestartInterstitial);   // due but none loaded: load one for the next exit (a plain ready check no longer loads)
                go();
                return;
            }
            adBusy = true;
            ReviewService.NoteAdShown();
            AdGate.ShowInterstitial(AdPlacements.RestartInterstitial, shown =>
            {
                adBusy = false;
                if (shown) policy.MarkShown();
                else Debug.Log("[Ads] interstitial skipped (stays pending): the ad could not be shown");
                if (this == null) return;                                  // left the scene while the ad was up
                go();
            });
        }

        /// <summary>One exit policy for the whole app, created on first use with N from ads_config.json (default 3).</summary>
        static InterstitialPolicy exitPolicy;

        static InterstitialPolicy ExitPolicy()
        {
            if (exitPolicy == null) exitPolicy = new InterstitialPolicy(new ExitCountPrefs(), AdsConfig.InterstitialEveryNthExit);   // lazily: PlayerPrefs may not be read in a static initialiser
            return exitPolicy;
        }

        /// <summary>Device-local exit count (not part of the cloud save), flushed at once so an app kill does not lose it. Written only on exit events.</summary>
        sealed class ExitCountPrefs : IInterstitialCountStore
        {
            const string Key = "ads.exitsSinceInterstitial";
            public int Load() { return PlayerPrefs.GetInt(Key, 0); }
            public void Save(int count) { PlayerPrefs.SetInt(Key, count); PlayerPrefs.Save(); }
        }

        bool doubleCoinsUsed;

        /// <summary>"Double the coins" on the results screen: a rewarded ad, then the level's payout coins are added once more (saved by ProgressService). One use per result.</summary>
        void DoubleCoins()
        {
            if (adBusy || Session == null || doubleCoinsUsed || GameSession.Progress == null) return;
            if (!AdGate.IsRewardedReady(AdPlacements.DoubleReward)) { Hud.HideDoubleCoins(); return; }
            adBusy = true;
            RunSession sess = Session;
            RewardResult reward = LastReward;
            AdGate.ShowRewarded(AdPlacements.DoubleReward, granted =>
            {
                adBusy = false;
                if (this == null || sess != Session || doubleCoinsUsed) return;
                if (!granted) return;                                       // early close or error: nothing is paid, the button stays for another try
                doubleCoinsUsed = true;
                int extra = GameSession.Progress.GrantDoubleCoins(reward);
                Hud.MarkDoubleCoinsDone(extra);
            });
        }

        /// <summary>
        /// The revive is applied (state, wallet, ad reward) but play does NOT continue at once (owner 2026-11-25): the simulation stays paused behind the "Get ready" popup
        /// and goes on only with Resume. View-level only: the same ticks are simulated afterwards, so the replay and the server are unaffected.
        /// </summary>
        void AfterRevive()
        {
            endHandled = false;
            acc = 0f;
            View.SnapToState();
            Hud.CloseOverlay();
            Input.Clear();
            Paused = true;
            Hud.ShowPause(RunHud.GetReadyTitle);
        }

        /// <summary>Revive for gems (5, then 10). The wallet is charged inside TryRevive only after the revive happened.</summary>
        void Revive()
        {
            if (adBusy || Session == null) return;
            if (Session.TryRevive(GameSession.Progress)) AfterRevive();
        }

        /// <summary>
        /// Free revive through a rewarded ad (3 per run: 30 s, 30 s, 60 s). Nothing is spent. If the ad was watched but the revive did not go through,
        /// the next tap revives for free without another ad. An early close or an error grants nothing.
        /// </summary>
        void ReviveByAd()
        {
            if (adBusy || Session == null) return;
            if (Session.AdRewardPending) { if (Session.TryReviveFree()) AfterRevive(); return; }
            // No ad loaded: IsReady also asks the ad service to start loading one. Tell the player; the button stays (dimmed), Retry/Home/Shop stay usable.
            if (!AdGate.IsRewardedReady(AdPlacements.Revive)) { if (!Hud.ShowAdNotReady()) { ShowFailedOffer(); Hud.ShowAdNotReady(); } return; }
            adBusy = true;
            RunSession sess = Session;
            AdGate.ShowRewarded(AdPlacements.Revive, granted =>
            {
                adBusy = false;
                if (this == null || sess != Session) return;               // left the run while the ad was up
                // A TECHNICAL failure (ad could not be shown, SDK error, timeout) must not leave the player on a dead screen: the revive is
                // given as a courtesy and the game continues. An early close by the player grants nothing (as before).
                IAdFailureInfo info = Services.Ads as IAdFailureInfo;
                bool technicalFailure = !granted && info != null && info.LastShowFailed;
                if (granted || technicalFailure)
                {
                    sess.MarkAdWatched();
                    if (sess.TryReviveFree()) AfterRevive();
                    else ShowFailedOffer();                                // reward kept: the offer now reads "Revive: Free"
                }
                else ShowFailedOffer();
            });
        }

        void PlayNext()
        {
            LevelDef next = GameSession.NextLevel(Session.Level, Session.Mode);   // per-setting path (Final Change 1): the next level must be open in the setting of this run
            if (next == null) { ExitWithAd(ExitToMeta); return; }
            ExitWithAd(() => StartRun(next.Id));   // Results "Next level" counts as a failed-type exit event (Final Bugs 1 item 7)
        }

        public void ExitToMeta()
        {
            SettleEndlessRun();
            SettleFailedLevel();
            ReportRunStats();
            if (Session != null && GameSession.Progress != null) Session.SettlePowerUps(GameSession.Progress);
            GameSession.PendingRegionId = Session != null ? Session.Region.Id : null;
            GameSession.EndlessMode = false;
            GameSession.TimeAttackMode = false;
            SceneManager.LoadScene("Meta");
        }
    }
}
