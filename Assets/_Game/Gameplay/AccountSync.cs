using System;
using FluffyClimbers.Economy;
using FluffyClimbers.Leaderboard;
using FluffyClimbers.Monetization;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Glue between the progress (ProgressService) and the Google account (Services.Account): signs in, links a guest save to the account, decides
    /// with <see cref="SaveSync"/> what to upload or download, shows the "choose your save" popup when both sides differ, and uploads after changes
    /// (debounced; a failure is ignored and retried). No per-frame work apart from one float compare in the runner (CUX-1). See docs/35.
    /// </summary>
    public static class AccountSync
    {
        /// <summary>Seconds after the last change before the save is uploaded (a level result then a purchase become one upload).</summary>
        public const float DebounceSeconds = 6f;
        /// <summary>Seconds before a failed upload is tried again.</summary>
        public const float RetrySeconds = 45f;
        const int MaxStartAttempts = 6;

        static ProgressService progress;
        static Runner runner;
        static bool dirty, uploading, syncReady, blockUpload, startInFlight, pendingCheck;
        /// <summary>The app is in the background (crash fix 2026-12-19): no cloud call is started until it is back.</summary>
        static bool paused;
        /// <summary>Unity is shutting down (OnApplicationQuit): every cloud callback returns at once and nothing new starts.</summary>
        static bool shuttingDown;
        static bool Down { get { return shuttingDown || SafeExit.Quitting; } }
        static float uploadAt;
        static int startAttempts;
        /// <summary>Quiet saves (play time, bundle timer, settings, housekeeping) upload at most once per 60 s (Final Change 3).</summary>
        static QuietUploadGate quiet = new QuietUploadGate();

        /// <summary>Canvas that hosts the popups; set by <see cref="LoginFlow.Begin"/>. A destroyed canvas (scene change) defers the popup.</summary>
        public static Transform Parent;
        /// <summary>Called after the cloud save replaced the device save, so the open screen can redraw.</summary>
        public static Action RefreshUi;
        static GameObject conflictRoot;
        /// <summary>"Sync now" requests that arrived while an upload or the start-up compare was still running: each one is answered by a fresh sync afterwards, never with an early "synced" (Final Bugs 2 #16).</summary>
        static Action<bool, string> waiting;

        public static IAccountService Account { get { return Services.Account; } }

        public static bool IsGoogleMode { get { return progress != null && progress.Data.AccountMode == SaveSync.ModeGoogle; } }
        public static bool IsSignedIn { get { return IsGoogleMode && Account.IsSignedIn; } }
        public static bool CloudReady { get { return syncReady && !blockUpload; } }

        /// <summary>For Settings: "Signed in as Name" (without the name while the Google session is not up).</summary>
        public static string AccountLine
        {
            get
            {
                if (!IsGoogleMode) return Account.IsAvailable ? "Not signed in" : AccountPopup.UnavailableText;
                if (Account.IsSignedIn && !string.IsNullOrEmpty(Account.DisplayName)) return "Signed in as " + Account.DisplayName;
                return "Signed in with Google Play Games";
            }
        }

        /// <summary>Starts watching a ProgressService (once per instance): every change schedules an upload while a Google account is linked and in step.</summary>
        public static void Hook(ProgressService p)
        {
            if (p == null || ReferenceEquals(p, progress)) return;
            if (progress != null) { progress.Changed -= OnChanged; progress.QuietChanged -= OnQuiet; }
            progress = p;
            progress.Changed += OnChanged;
            progress.QuietChanged += OnQuiet;
            quiet.Clear();
            dirty = uploading = syncReady = blockUpload = startInFlight = pendingCheck = paused = shuttingDown = false;
            waiting = null;
            startAttempts = 0;
            CancelAttempt();
            if (runner == null)
            {
                var go = new GameObject("AccountSync");
                if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(go);
                runner = go.AddComponent<Runner>();
            }
        }

        static bool Active { get { return progress != null && syncReady && !blockUpload && IsGoogleMode && Account.IsSignedIn; } }

        static void OnChanged()
        {
            if (!Active) return;
            if (!dirty) uploadAt = Time.unscaledTime + DebounceSeconds;   // keeps the first deadline: a busy stretch still uploads every few seconds
            dirty = true;
        }

        static void OnQuiet()
        {
            if (!Active) return;   // the durable CloudDirty marker in the save covers this until the next sync
            quiet.Request();
        }

        static void QueueUpload(bool immediate)
        {
            dirty = true;
            uploadAt = immediate ? 0f : Time.unscaledTime + DebounceSeconds;
        }

        static void Tick()
        {
            if (attemptDone != null && attemptLeft >= 0f) TickAttempt(Mathf.Min(Time.unscaledDeltaTime, 0.5f));   // clamped: time spent behind Google's sheet does not count
            float now = Time.unscaledTime;
            if (waiting != null && !uploading && !startInFlight && conflictRoot == null) { AnswerWaiting(); return; }
            if (!dirty && !uploading && quiet.Due(now)) { dirty = true; uploadAt = now; }   // a quiet change waited long enough
            if (!CloudPausePolicy.MayStartUpload(dirty, uploading, paused, Down)) return;
            if (now < uploadAt) return;
            Flush();
        }

        /// <summary>The running work ended: one fresh sync, whose real result goes to everyone who was waiting.</summary>
        static void AnswerWaiting()
        {
            Action<bool, string> done = waiting;
            waiting = null;
            SyncNow(done);
        }

        /// <summary>
        /// Uploads now if something is waiting, in the foreground only. Crash fix 2026-12-19 (Play Console clusters on v1.2.167 and v1.3.180): this is NO LONGER called on app pause,
        /// because a Play Games task started while the app goes to the background can answer after the activity or process is gone (native crash in MonoManager::GetScriptingClass, ANR in
        /// nativeProxyInvoke). No new Google call starts while paused or closing; the change stays dirty (and the durable CloudDirty marker is in the save), so the upload happens at
        /// the next resume or launch. An upload that already runs keeps running.
        /// </summary>
        public static void FlushNow()
        {
            if (!CloudPausePolicy.MayStartUpload(dirty, uploading, paused, Down)) return;
            Flush();
        }

        /// <summary>
        /// The app went to the background (true) or came back (false). Pause starts nothing (see <see cref="FlushNow"/>); the local save is already on disk and the dirty marker stays.
        /// Resume uploads a waiting change at once (the next tick, once, because <c>uploading</c> blocks a second start) and re-checks a pending sign-in compare.
        /// </summary>
        public static void OnPause(bool isPaused)
        {
            if (isPaused) { paused = true; return; }
            paused = false;
            if (Down) return;
            if (dirty && !uploading) uploadAt = 0f;
            Resume();
        }

        /// <summary>Unity is quitting: from now on every cloud callback returns at once.</summary>
        public static void OnQuit() { shuttingDown = true; }

        static void Flush()
        {
            dirty = false;
            if (!Active) return;
            uploading = true;
            quiet.Uploaded(Time.unscaledTime);
            GameSettings.EnsureInSave(progress);   // the first upload of a save without settings carries the device's current ones
            byte[] bytes = SaveSync.Serialize(progress.Data);
            ProgressService p = progress;
            bool resetPending = progress.Data.CloudResetPending;   // a reset save must replace the Firebase copy at once too
            int version = progress.Data.Version;
            Account.SaveCloud(bytes, ok =>
            {
                uploading = false;
                if (Down) return;   // late answer while the game closes: no further call, the CloudDirty marker keeps the change
                if (!ReferenceEquals(p, progress)) return;
                if (ok) { progress.MarkCloudSynced(); SaveBackup.UploadIfDue(bytes, version, Time.unscaledTime, resetPending); }   // Firebase copy with the normal upload (at most every 5 min)
                else { dirty = true; uploadAt = Time.unscaledTime + RetrySeconds; }   // ignored now, retried later
            });
        }

        // ---------------- app start ----------------

        /// <summary>A returning Google player: sign in quietly, read the cloud save and apply the rules. Offline or failed: play on, try again when the app regains focus.</summary>
        public static void OnAppStart()
        {
            if (progress == null || !IsGoogleMode || startInFlight || syncReady) return;
            if (++startAttempts > MaxStartAttempts) return;
            startInFlight = true;
            Account.SilentSignIn(r =>
            {
                if (Down) return;   // crash fix 2026-12-19: nothing runs from a Google callback while the game closes
                if (!r.Success) { startInFlight = false; pendingCheck = true; return; }
                LoadAndResolve(null);
            });
        }

        static void LoadAndResolve(Action after)
        {
            LoadCloudWithFallback((bytes, failed) =>
            {
                if (Down) return;
                startInFlight = false;
                if (failed) { pendingCheck = true; if (after != null) after(); return; }
                pendingCheck = false;
                Resolve(bytes, Account.PlayerId, after);
            });
        }

        /// <summary>
        /// Reads the cloud save: Play Games Saved Games first; when it has no usable save, or cannot be read, the Firebase backup copy is tried (owner decision, Final Bugs 1 item 12; the rules are
        /// <see cref="SaveBackupRules.PickRestoreBytes"/>). The bytes then go through the normal <see cref="SaveSync.Decide"/>, so the choose-your-save popup, the reset guard and the newer-app guard all still apply.
        /// done(bytes, failed): failed = neither source could be asked (check again later, upload nothing meanwhile).
        /// </summary>
        static void LoadCloudWithFallback(Action<byte[], bool> done)
        {
            Account.LoadCloudSave(googleBytes =>
            {
                if (Down) return;   // no Firebase fallback call from a late Google answer (crash fix 2026-12-19)
                bool googleFailed = Account.LastLoadFailed;
                bool resetPending = progress != null && progress.Data.CloudResetPending;
                if ((!googleFailed && SaveSync.TryDeserialize(googleBytes) != null) || !SaveBackup.IsAvailable) { done(googleBytes, googleFailed); return; }   // Play Games has a save, or there is no Firebase here
                SaveBackup.Fetch(fb =>
                {
                    RestoreSource source;
                    byte[] pick = SaveBackupRules.PickRestoreBytes(googleFailed, googleBytes, fb, resetPending, out source);
                    if (source == RestoreSource.Firebase) Debug.Log("[Account] Play Games has no usable save: restoring from the Firebase backup copy");
                    done(pick, SaveBackupRules.LoadFailed(googleFailed, googleBytes, fb, source));
                });
            });
        }

        static void Resume()
        {
            if (LoginFlow.Blocking) return;   // the Play screen does its own sign-in and compare
            if (pendingCheck && IsGoogleMode && !startInFlight && !syncReady)
            {
                if (Account.IsSignedIn) { startInFlight = true; LoadAndResolve(null); }
                else OnAppStart();
            }
        }

        // ---------------- sign in (Play screen at launch, leaderboard) ----------------

        // Short on purpose: the Play screen shows them on two lines at 130 percent text.
        public const string OfflineText = "No internet. Connect and tap Play.";
        public const string UnavailableSignInText = "Google Play Games is needed to play.";
        /// <summary>
        /// The Play Games v2 plugin reports SignInStatus.Canceled whenever Google answers "not authenticated", which includes a rejected sign-in (for example an app signing
        /// key whose SHA-1 is not registered as a Play Games credential), not only a dismissed sheet. So the text must not claim the player cancelled.
        /// </summary>
        public const string SignInNotCompletedText = "Sign-in did not finish. Tap Play to try again.";
        public const string SignInFailedText = "Could not sign in. Tap Play to try again.";
        public const string SignInTimeoutText = "Sign-in is taking too long. Tap Play to retry.";
        public const string CloudCheckText = "Could not check your saved game. Tap Play to retry.";

        /// <summary>Seconds (of running app time) before a sign-in or cloud read whose callback never came is given up.</summary>
        public const float SilentTimeoutSeconds = 10f, InteractiveTimeoutSeconds = 30f, CloudTimeoutSeconds = 20f;

        /// <summary>Whether the phone has a network connection at all. Play Games can answer "signed in" from its cache while offline, so this is asked first. Tests replace it.</summary>
        public static Func<bool> OnlineCheck = DefaultOnline;
        static bool DefaultOnline() { return Application.internetReachability != NetworkReachability.NotReachable; }

        static Action<bool, string> attemptDone;
        static int attemptToken;
        static float attemptLeft = -1f;
        /// <summary>The account id of the running attempt once Google answered; null while still signing in.</summary>
        static string attemptId;

        /// <summary>Interactive sign-in. done(ok, message): message is a short player-facing reason when ok is false. See <see cref="SignIn"/>.</summary>
        public static void SignInAndLink(Action<bool, string> done) { SignIn(false, done); }

        /// <summary>
        /// Signs in (silent = without any Google UI), reads the cloud save and applies the rules of <see cref="SaveSync.Decide"/>. done runs once: true only when the device
        /// save is safe to play on (compared with the account save, the choose-your-save popup answered, or <see cref="LaunchGate.MayEnterWithoutCloud"/>). A callback that
        /// never comes ends in a timeout; a late answer of an ended attempt is ignored.
        /// </summary>
        public static void SignIn(bool silent, Action<bool, string> done)
        {
            if (progress == null) { if (done != null) done(false, SignInFailedText); return; }
            if (attemptDone != null || startInFlight) { if (done != null) done(false, SignInTimeoutText); return; }
            if (!Account.IsAvailable) { if (done != null) done(false, UnavailableSignInText); return; }
            if (!OnlineCheck()) { if (done != null) done(false, OfflineText); return; }
            int token = ++attemptToken;
            attemptDone = done ?? ((o, m) => { });
            attemptId = null;
            attemptLeft = silent ? SilentTimeoutSeconds : InteractiveTimeoutSeconds;
            startInFlight = true;
            Action<SignInResult> answer = r =>
            {
                if (Down) return;
                if (token != attemptToken || attemptDone == null) return;
                if (!r.Success)
                {
                    EndAttempt(false, r.Status == SignInOutcome.Cancelled ? SignInNotCompletedText : r.Status == SignInOutcome.Unavailable ? UnavailableSignInText : SignInFailedText);
                    return;
                }
                string id = Account.PlayerId;
                if (string.IsNullOrEmpty(id)) { EndAttempt(false, SignInFailedText); return; }
                attemptId = id;
                attemptLeft = CloudTimeoutSeconds;
                LoadCloudWithFallback((bytes, failed) =>
                {
                    if (token != attemptToken || attemptDone == null) return;
                    if (failed) { CloudUnreachable(id); return; }
                    attemptLeft = -1f;   // no time limit while the player chooses a save
                    Resolve(bytes, id, () => EndAttempt(syncReady, syncReady ? null : CloudCheckText));
                });
            };
            if (silent) Account.SilentSignIn(answer);
            else Account.SignIn(answer);
        }

        /// <summary>Signed in, but the account save could not be read. A save already linked to this account (or an empty device) plays on and is compared later; anything else waits, unlinked, for a retry.</summary>
        static void CloudUnreachable(string id)
        {
            if (!LaunchGate.MayEnterWithoutCloud(progress.Data, id)) { EndAttempt(false, CloudCheckText); return; }
            Link(id);
            syncReady = false;
            pendingCheck = true;
            EndAttempt(true, null);
        }

        static void TickAttempt(float dt)
        {
            attemptLeft -= dt;
            if (attemptLeft > 0f) return;
            attemptToken++;   // whatever answers now is too late
            if (attemptId != null) CloudUnreachable(attemptId);
            else EndAttempt(false, SignInTimeoutText);
        }

        static void EndAttempt(bool ok, string message)
        {
            Action<bool, string> done = attemptDone;
            attemptDone = null;
            attemptId = null;
            attemptLeft = -1f;
            startInFlight = false;
            if (done != null) done(ok, message);
        }

        static void CancelAttempt()
        {
            attemptToken++;
            attemptDone = null;
            attemptId = null;
            attemptLeft = -1f;
        }

        /// <summary>
        /// "Sync now" (Account popup): uploads the save at once when the account is in step, otherwise signs in quietly and compares the saves again
        /// (the choose-your-save popup appears if they differ). done(ok, message) always runs once, with a short player-facing message, and only when the result is known:
        /// a request made while an upload is still running waits for it and then uploads the save as it is by then.
        /// </summary>
        public static void SyncNow(Action<bool, string> done)
        {
            if (progress == null || !IsGoogleMode) { if (done != null) done(false, "Sign in first."); return; }
            if (blockUpload) { if (done != null) done(false, "Your account has a newer save. Update the app to sync."); return; }
            if (uploading || startInFlight) { waiting += done; return; }
            if (Active)
            {
                dirty = false;
                uploading = true;
                quiet.Uploaded(Time.unscaledTime);
                GameSettings.EnsureInSave(progress);
                byte[] bytes = SaveSync.Serialize(progress.Data);
                ProgressService p = progress;
                bool resetPending = progress.Data.CloudResetPending;
                int version = progress.Data.Version;
                Account.SaveCloud(bytes, ok =>
                {
                    uploading = false;
                    if (Down) return;   // late answer while the game closes (crash fix 2026-12-19)
                    if (ReferenceEquals(p, progress))
                    {
                        if (ok) { progress.MarkCloudSynced(); SaveBackup.UploadIfDue(bytes, version, Time.unscaledTime, resetPending); }
                        else { dirty = true; uploadAt = Time.unscaledTime + RetrySeconds; }
                    }
                    if (done != null) done(ok, ok ? "Synced." : "Could not sync. It will be tried again later.");
                });
                return;
            }
            startInFlight = true;
            Action<string> finish = fail =>
            {
                // the compare decided that the device save goes up: that upload has not happened yet, so do it now and report its result
                if (fail == null && dirty && Active) { SyncNow(done); return; }
                if (done != null) done(syncReady && fail == null, fail ?? (syncReady ? "Synced." : "Could not sync yet."));
            };
            if (Account.IsSignedIn) { LoadAndResolve(() => finish(null)); return; }
            Account.SilentSignIn(r =>
            {
                if (Down) return;
                if (!r.Success) { startInFlight = false; pendingCheck = true; finish("Could not reach your account. Check your connection."); return; }
                LoadAndResolve(() => finish(null));
            });
        }

        /// <summary>
        /// The device is in step with the account (no pending choose-your-save, no newer cloud save), so writing the Firebase backup copy cannot overwrite a save the player has not chosen against.
        /// Independent of whether the Google upload itself just worked: the two targets are reported separately.
        /// </summary>
        public static bool CanBackup { get { return progress != null && syncReady && !blockUpload && IsGoogleMode && Account.IsSignedIn; } }

        /// <summary>
        /// Settings > Save Progress, second target: writes the full Firebase backup copy now (also signs in to Firebase quietly through Play Games when needed). done(result) runs once:
        /// Skipped when this build or state has no Firebase backup (guest, not in step, no Firebase), Ok, or Failed (offline, refused ...; <see cref="SaveBackup.LastFailure"/> says why).
        /// </summary>
        public static void BackupNow(Action<SaveTargetResult> done)
        {
            if (!CanBackup || !SaveBackup.IsAvailable) { if (done != null) done(SaveTargetResult.Skipped); return; }
            GameSettings.EnsureInSave(progress);
            byte[] bytes = SaveSync.Serialize(progress.Data);
            SaveBackup.Upload(bytes, progress.Data.Version, Time.unscaledTime, o =>
            {
                if (o != BackupOutcome.Ok) Debug.LogWarning("[Account] Firebase backup: " + o);
                if (done != null) done(o == BackupOutcome.Ok ? SaveTargetResult.Ok : SaveTargetResult.Failed);
            });
        }

        // ---------------- decide and apply ----------------

        static void Resolve(byte[] bytes, string accountId, Action after)
        {
            SaveEnvelope env = SaveSync.TryDeserialize(bytes);   // empty or corrupt = no usable cloud save
            SyncDecision decision = SaveSync.Decide(progress.Data, env, accountId);
            // Reset progress whose upload never arrived: the device save (the reset one) wins over the old cloud save OF THAT ACCOUNT, so a reset can never be undone by a later sign-in or reinstall of the old cloud copy (and never replaces another account's save)
            if (progress.Data.CloudResetPending && progress.Data.AccountId == accountId && env != null && SaveSync.IsReadable(env) && (decision == SyncDecision.UseCloud || decision == SyncDecision.AskPlayer)) decision = SyncDecision.UploadLocal;
            bool newerCloud = env != null && !SaveSync.IsReadable(env);
            switch (decision)
            {
                case SyncDecision.UseCloud:
                    ApplyCloud(env, accountId);
                    break;
                case SyncDecision.UploadLocal:
                    Link(accountId);
                    syncReady = true;
                    QueueUpload(true);
                    break;
                case SyncDecision.AskPlayer:
                    if (Parent == null) { pendingCheck = true; if (after != null) after(); return; }   // no screen to show it on: ask next time
                    ShowConflict(env, accountId, after);
                    return;
                default:
                    Link(accountId);
                    blockUpload = newerCloud;          // a save from a newer app version is never overwritten
                    syncReady = true;
                    if (!newerCloud && env != null) progress.MarkCloudSynced();
                    break;
            }
            if (after != null) after();
        }

        static void Link(string accountId)
        {
            if (!(IsGoogleMode && progress.Data.AccountId == accountId)) progress.SetAccount(SaveSync.ModeGoogle, accountId);
        }

        static void ApplyCloud(SaveEnvelope env, string accountId)
        {
            progress.ReplaceData(SaveSync.PrepareCloudForDevice(env, accountId));
            progress.MarkCloudSynced();
            GameSettings.ApplyFromSave(progress.Data.Settings);   // settings travel with the save and apply only when the cloud save is adopted (never on upload; Final Change 3)
            syncReady = true;
            blockUpload = false;
            if (RefreshUi != null && Parent != null) RefreshUi();
        }

        static void ShowConflict(SaveEnvelope env, string accountId, Action after)
        {
            CloseConflict();
            SaveSummary device = SaveSync.Summarize(progress.Data);
            SaveSummary google = env.Summary ?? SaveSync.Summarize(env.Data);
            RectTransform root = LoginScreen.BuildConflict(Parent, device, google, Account.DisplayName,
                () =>
                {
                    CloseConflict();
                    Link(accountId);
                    syncReady = true;
                    QueueUpload(true);     // the device save replaces the account save
                    if (after != null) after();
                },
                () =>
                {
                    CloseConflict();
                    ApplyCloud(env, accountId);
                    if (after != null) after();
                });
            conflictRoot = root.gameObject;
        }

        static void CloseConflict()
        {
            if (conflictRoot != null) UnityEngine.Object.Destroy(conflictRoot);
            conflictRoot = null;
        }

        /// <summary>Tests: forget everything.</summary>
        public static void ResetForTests()
        {
            if (progress != null) { progress.Changed -= OnChanged; progress.QuietChanged -= OnQuiet; }
            progress = null;
            quiet = new QuietUploadGate();
            dirty = uploading = syncReady = blockUpload = startInFlight = pendingCheck = paused = shuttingDown = false;
            waiting = null;
            startAttempts = 0;
            CancelAttempt();
            OnlineCheck = DefaultOnline;
            Parent = null;
            RefreshUi = null;
            CloseConflict();
            if (runner != null) UnityEngine.Object.DestroyImmediate(runner.gameObject);
            runner = null;
        }

        /// <summary>Tests: run one debounce check.</summary>
        public static void TickForTests() { Tick(); }
        /// <summary>Tests: let this many seconds pass for the running sign-in attempt.</summary>
        public static void TickAttemptForTests(float seconds) { if (attemptDone != null && attemptLeft >= 0f) TickAttempt(seconds); }
        public static bool UploadPending { get { return dirty; } }
        /// <summary>Tests: a quiet change is waiting for its rate-limited upload.</summary>
        public static bool QuietPending { get { return quiet.Pending; } }

        sealed class Runner : MonoBehaviour
        {
            void Update() { Tick(); }
            // Crash fix 2026-12-19: pause starts NO cloud call (a Play Games task outstanding while the activity or process dies crashes libunity or stalls input). The change stays
            // dirty and is marked by the durable CloudDirty flag in the save; it uploads at the next resume or launch. No OnApplicationQuit flush either.
            void OnApplicationPause(bool isPaused) { OnPause(isPaused); }
            void OnApplicationQuit() { OnQuit(); }
        }
    }

    /// <summary>Pure rule of the crash fix 2026-12-19: when may a new Google cloud upload START. Unit-tested (CloudPauseGuardTests).</summary>
    public static class CloudPausePolicy
    {
        /// <summary>A waiting change starts its upload only in the foreground, with no upload running and no shutdown under way.</summary>
        public static bool MayStartUpload(bool dirty, bool uploading, bool paused, bool closing)
        {
            return dirty && !uploading && !paused && !closing;
        }
    }

    /// <summary>The rules of the mandatory Google Play Games sign-in (owner 2026-12-17). Pure, unit-tested.</summary>
    public static class LaunchGate
    {
        /// <summary>
        /// Must this app launch pass the Play screen? Never in batch mode (automated tests) and never in the editor or a development build that cannot sign in at all.
        /// Everything else must, a release build without a usable account service included.
        /// </summary>
        public static bool Required(bool batchMode, bool editor, bool developmentBuild, bool serviceAvailable)
        {
            if (batchMode) return false;
            if (!serviceAvailable && (editor || developmentBuild)) return false;
            return true;
        }

        /// <summary>Only a player who signed in before is signed in silently; a new player or a former guest taps Play first.</summary>
        public static bool TrySilentFirst(SaveData d)
        {
            return d != null && d.AccountMode == SaveSync.ModeGoogle;
        }

        /// <summary>
        /// The sign-in worked but the account save could not be read: may the game open anyway? Yes for a save already linked to this account (compared later, as before) and for an
        /// empty device (nothing to lose). A guest save or a save of another account waits until the two saves could be compared.
        /// </summary>
        public static bool MayEnterWithoutCloud(SaveData local, string accountId)
        {
            if (local == null || string.IsNullOrEmpty(accountId)) return false;
            if (local.AccountMode == SaveSync.ModeGoogle && local.AccountId == accountId) return true;
            return SaveSync.IsFresh(local);
        }
    }

    /// <summary>
    /// The entry points the Meta scene uses (docs/35): <see cref="Gate"/> before anything else is built, then <see cref="Begin"/> once the player is in.
    /// Sign-in is required on every app launch and only there: after it passed once, nothing is gated again until the app restarts.
    /// </summary>
    public static class LoginFlow
    {
        /// <summary>CurrentScreen of the Meta scene while the Play screen is up.</summary>
        public const string ScreenName = "Login";
        public const string SigningInText = "Signing in...";

        static GameObject loginRoot;
        static bool unlocked;

        /// <summary>Tests force the gate on or off; null = <see cref="LaunchGate.Required"/>.</summary>
        public static bool? GateOverrideForTests;

        /// <summary>This app session already passed the sign-in.</summary>
        public static bool Unlocked { get { return unlocked; } }
        /// <summary>The Play screen is up and the game is closed behind it.</summary>
        public static bool Blocking { get { return loginRoot != null && !unlocked; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loginRoot = null;
            unlocked = false;
            GateOverrideForTests = null;
        }

        public static void ResetForTests()
        {
            if (loginRoot != null) UnityEngine.Object.DestroyImmediate(loginRoot);
            ResetStatics();
        }

        /// <summary>
        /// Call first in MetaController.Start. True: this launch needs the sign-in, the Play screen is now up and <paramref name="onEnter"/> runs once it passed (the caller builds
        /// no screen until then). False: nothing to wait for, <paramref name="onEnter"/> is not called.
        /// </summary>
        public static bool Gate(Transform canvas, Action onEnter)
        {
            if (unlocked || canvas == null || GameSession.Progress == null) return false;
            bool required = GateOverrideForTests ?? LaunchGate.Required(Application.isBatchMode, Application.isEditor, Debug.isDebugBuild, AccountSync.Account.IsAvailable);
            if (!required) return false;
            Show(canvas, onEnter);
            return true;
        }

        /// <summary>
        /// Call once the player is in (every load of the Meta scene). A linked player whose saves were not compared yet is synced in the background (a popup appears only
        /// when the two saves differ). refreshUi redraws the open screen after a cloud save was applied.
        /// </summary>
        public static void Begin(Transform canvas, Action refreshUi)
        {
            ProgressService p = GameSession.Progress;
            if (p == null || canvas == null) return;
            AccountSync.Hook(p);
            if (Application.isBatchMode) return;   // automated test runs never start a background sign-in
            AccountSync.Parent = canvas;
            AccountSync.RefreshUi = refreshUi;
            AccountSync.OnAppStart();
        }

        /// <summary>The Play screen on the given canvas; a player who signed in before is signed in silently first. onDone runs once the sign-in passed.</summary>
        public static LoginScreen.LoginView Show(Transform canvas, Action onDone)
        {
            ProgressService p = GameSession.Progress;
            AccountSync.Hook(p);
            AccountSync.Parent = canvas;   // the choose-your-save popup needs a screen: the choice can never be skipped
            AccountSync.RefreshUi = null;  // nothing may draw Home behind the gate
            if (loginRoot != null) UnityEngine.Object.Destroy(loginRoot);
            unlocked = false;
            LoginScreen.LoginView view = null;
            bool busy = false;
            Action finish = () =>
            {
                unlocked = true;
                if (view != null && view.Root != null)
                {
                    view.Root.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(view.Root.gameObject);
                }
                loginRoot = null;
                if (onDone != null) onDone();
            };
            Action<bool> run = silent =>
            {
                if (busy) return;
                busy = true;
                LoginScreen.SetWaiting(view, true, silent, SigningInText);
                AccountSync.SignIn(silent, (ok, message) =>
                {
                    busy = false;
                    if (view == null || view.Root == null) return;
                    if (ok) finish();
                    else LoginScreen.SetWaiting(view, false, false, message ?? AccountSync.SignInFailedText);
                });
            };
            view = LoginScreen.BuildLogin(canvas, GameSession.Art, () => run(false));
            loginRoot = view.Root.gameObject;
            if (p != null && LaunchGate.TrySilentFirst(p.Data)) run(true);
            return view;
        }
    }
}
