using System;
using System.Text;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Monetization;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>Login, account and cloud save rules (docs/35): summaries, bytes, the decision table, the stub account and the sync glue.</summary>
    public class AccountTests
    {
        ContentRepository repo;
        MemorySaveStore store;
        StubAccountService stub;

        [SetUp]
        public void SetUp()
        {
            repo = ContentRepository.LoadFromResources();
            store = new MemorySaveStore();
            stub = new StubAccountService { UseMemoryOnly = true };
            Services.Account = stub;
            AccountSync.ResetForTests();
            AccountSync.OnlineCheck = () => true;
        }

        [TearDown]
        public void TearDown()
        {
            AccountSync.ResetForTests();
            SafeExit.Reset();
            Services.Reset();
        }

        static SaveData Played(int levels, int gems, int coins, string lastPlayed = "2026-11-01T10:00:00.0000000Z")
        {
            var d = new SaveData { Gems = gems, Coins = coins, LastPlayedUtc = lastPlayed };
            for (int i = 1; i <= levels; i++) d.Levels["lvl_001_" + i.ToString("D2")] = TestSave.Cleared(1, 0, 10);
            return d;
        }

        static SaveEnvelope Env(SaveData d, string saved = "2026-11-02T10:00:00.0000000Z")
        {
            SaveEnvelope e = SaveSync.TryDeserialize(SaveSync.Serialize(d));
            e.SavedUtc = saved;
            return e;
        }

        // ---- summary and bytes ----

        [Test]
        public void SummaryCountsLevelsWalletAndHeroCopies()
        {
            SaveData d = Played(3, 120, 4500);
            d.Copies["momo"] = 2;
            d.Characters.Add("candygirl");           // owned without an explicit count weighs 1
            SaveSummary s = SaveSync.Summarize(d);
            Assert.AreEqual(3, s.LevelsCleared);
            Assert.AreEqual(120, s.Gems);
            Assert.AreEqual(4500, s.Coins);
            Assert.AreEqual(3, s.HeroCopies);
            Assert.IsFalse(s.IsEmpty);
            Assert.IsTrue(SaveSync.Summarize(new SaveData()).IsEmpty);
        }

        [Test]
        public void SummaryCountsALevelOnceHoweverManySettingsItWasClearedIn()
        {
            // Final Change 1 (owner 2026-11-22): clears are stored per Gameplay setting; the summary still counts LEVELS, so an old and a new save of the same progress compare equal
            SaveData d = Played(2, 0, 0);
            var p = new LevelProgress();
            p.AddClear(0, 1);
            p.AddClear(3, 7);
            p.AddClear(4, 1);
            d.Levels["lvl_001_03"] = p;
            d.Levels["lvl_001_04"] = new LevelProgress { BestScore = 5 };   // an entry without a clear
            Assert.AreEqual(3, SaveSync.Summarize(d).LevelsCleared);
            SaveEnvelope e = SaveSync.TryDeserialize(SaveSync.Serialize(d));
            Assert.AreEqual(3, e.Summary.LevelsCleared);
            Assert.AreEqual(7, e.Data.Levels["lvl_001_03"].MaskIn(3), "the per-setting stars travel in the cloud save");
            Assert.AreEqual(1, e.Data.Levels["lvl_001_03"].StarsIn(0));
            Assert.AreEqual(0, e.Data.Levels["lvl_001_03"].StarsIn(1));
            Assert.AreEqual(3, e.Data.Levels["lvl_001_03"].Clears, "the legacy field holds the total for older builds");
        }

        [Test]
        public void BytesRoundTripWithHeader()
        {
            SaveData d = Played(4, 10, 20);
            d.AccountMode = SaveSync.ModeGoogle;
            d.AccountId = "p1";
            SaveEnvelope e = SaveSync.TryDeserialize(SaveSync.Serialize(d));
            Assert.IsNotNull(e);
            Assert.AreEqual(4, e.Summary.LevelsCleared);
            Assert.AreEqual(4, e.Data.Levels.Count);
            Assert.AreEqual("p1", e.Data.AccountId);
            Assert.IsTrue(SaveSync.IsReadable(e));
        }

        [Test]
        public void CorruptOrEmptyBytesAreNoSave()
        {
            Assert.IsNull(SaveSync.TryDeserialize(null));
            Assert.IsNull(SaveSync.TryDeserialize(new byte[0]));
            Assert.IsNull(SaveSync.TryDeserialize(Encoding.UTF8.GetBytes("not json {")));
            Assert.IsNull(SaveSync.TryDeserialize(Encoding.UTF8.GetBytes("{\"format\":1}")));
        }

        [Test]
        public void SaveFromANewerAppIsUnreadable()
        {
            SaveData d = Played(2, 0, 0);
            SaveEnvelope e = Env(d);
            e.Data.Version = SaveData.CurrentVersion + 1;
            Assert.IsFalse(SaveSync.IsReadable(e));
            Assert.AreEqual(SyncDecision.Nothing, SaveSync.Decide(Played(5, 1, 1), e, "p1"));
        }

        // ---- decision table ----

        [Test]
        public void FirstLinkWithoutCloudSaveUploadsTheGuestProgress()
        {
            Assert.AreEqual(SyncDecision.UploadLocal, SaveSync.Decide(Played(3, 5, 5), null, "p1"));
            Assert.AreEqual(SyncDecision.Nothing, SaveSync.Decide(new SaveData(), null, "p1"), "nothing to upload from a fresh device");
        }

        [Test]
        public void FreshDeviceTakesTheCloudSaveAndAnEmptyCloudTakesTheDevice()
        {
            Assert.AreEqual(SyncDecision.UseCloud, SaveSync.Decide(new SaveData(), Env(Played(6, 9, 9)), "p1"));
            Assert.AreEqual(SyncDecision.UploadLocal, SaveSync.Decide(Played(2, 1, 1), Env(new SaveData()), "p1"));
        }

        [Test]
        public void SameProgressNeedsNoChoice()
        {
            Assert.AreEqual(SyncDecision.Nothing, SaveSync.Decide(Played(3, 5, 5), Env(Played(3, 5, 5, "2026-10-01T00:00:00Z")), "p1"));
        }

        [Test]
        public void GuestWithProgressMeetingACloudSaveAsksThePlayer()
        {
            SaveData guest = Played(3, 5, 5);
            guest.AccountMode = SaveSync.ModeGuest;
            Assert.AreEqual(SyncDecision.AskPlayer, SaveSync.Decide(guest, Env(Played(8, 50, 500)), "p1"));
        }

        [Test]
        public void AnotherGoogleAccountThanBeforeAsks()
        {
            SaveData d = Played(3, 5, 5);
            d.AccountMode = SaveSync.ModeGoogle;
            d.AccountId = "old";
            d.LastCloudSyncUtc = "2026-11-01T00:00:00Z";
            Assert.AreEqual(SyncDecision.AskPlayer, SaveSync.Decide(d, Env(Played(8, 50, 500)), "new"));
        }

        [Test]
        public void LinkedAccountFollowsTheSideThatChangedSinceTheLastSync()
        {
            SaveData d = Played(3, 5, 5, "2026-11-01T10:00:00Z");
            d.AccountMode = SaveSync.ModeGoogle;
            d.AccountId = "p1";
            d.LastCloudSyncUtc = "2026-11-01T12:00:00Z";
            // only the cloud changed (played on another phone)
            Assert.AreEqual(SyncDecision.UseCloud, SaveSync.Decide(d, Env(Played(9, 5, 5), "2026-11-02T08:00:00Z"), "p1"));
            // only the device changed
            d.LastPlayedUtc = "2026-11-03T08:00:00Z";
            Assert.AreEqual(SyncDecision.UploadLocal, SaveSync.Decide(d, Env(Played(9, 5, 5), "2026-11-01T11:00:00Z"), "p1"));
            // both changed and differ
            Assert.AreEqual(SyncDecision.AskPlayer, SaveSync.Decide(d, Env(Played(9, 5, 5), "2026-11-02T08:00:00Z"), "p1"));
        }

        [Test]
        public void SaveTimeAndTextHelpers()
        {
            DateTime t;
            Assert.IsTrue(SaveSync.TryParseTime(SaveSync.NowText(), out t));
            Assert.IsFalse(SaveSync.TryParseTime("garbage", out t));
            StringAssert.Contains("2026", SaveSync.LastPlayedText(new SaveSummary { LastPlayedUtc = "2026-11-01T10:00:00Z" }));
            Assert.AreEqual("Played: unknown", SaveSync.LastPlayedText(new SaveSummary()));
            StringAssert.Contains("3 levels cleared", LoginScreen.SummaryText(new SaveSummary { LevelsCleared = 3 }));
        }

        // ---- save fields ----

        [Test]
        public void TheLinkedAccountSurvivesAProgressReset()
        {
            var p = TestSave.Service(repo, store);
            p.SetAccount(SaveSync.ModeGoogle, "p1");
            p.ResetAll();
            var again = TestSave.Service(repo, store);
            Assert.AreEqual(SaveSync.ModeGoogle, again.Data.AccountMode, "stored in the save file");
            Assert.AreEqual("p1", again.Data.AccountId);
        }

        [Test]
        public void EveryChangeStampsThePlayTime()
        {
            var p = TestSave.Service(repo, store);
            p.AddCoins(1);
            DateTime t;
            Assert.IsTrue(SaveSync.TryParseTime(p.Data.LastPlayedUtc, out t));
        }

        // ---- stub account ----

        [Test]
        public void StubSignsInAndKeepsACloudBlob()
        {
            SignInResult r = null;
            stub.SignIn(x => r = x);
            Assert.IsTrue(r.Success);
            Assert.AreEqual("Test Player", r.DisplayName);
            byte[] got = new byte[] { 1 };
            stub.LoadCloudSave(b => got = b);
            Assert.IsNull(got);
            Assert.IsFalse(stub.LastLoadFailed);
            bool ok = false;
            stub.SaveCloud(new byte[] { 7, 8 }, x => ok = x);
            Assert.IsTrue(ok);
            stub.LoadCloudSave(b => got = b);
            Assert.AreEqual(new byte[] { 7, 8 }, got);
            stub.SignOut();
            stub.LoadCloudSave(b => got = b);
            Assert.IsTrue(stub.LastLoadFailed, "signed out: not 'no save'");
        }

        [Test]
        public void UnavailableServiceCannotSignIn()
        {
            var u = new UnavailableAccountService();
            Assert.IsFalse(u.IsAvailable);
            SignInResult r = null;
            u.SignIn(x => r = x);
            Assert.AreEqual(SignInOutcome.Unavailable, r.Status);
        }

        // ---- sync glue ----

        ProgressService NewHooked()
        {
            var p = TestSave.Service(repo, store);
            AccountSync.Hook(p);
            return p;
        }

        [Test]
        public void GuestSigningInWithEmptyCloudUploadsTheProgress()
        {
            ProgressService p = NewHooked();
            p.AddCoins(250);
            bool ok = false;
            AccountSync.SignInAndLink((o, m) => ok = o);
            Assert.IsTrue(ok);
            Assert.AreEqual(SaveSync.ModeGoogle, p.Data.AccountMode);
            Assert.AreEqual("stub-player-1", p.Data.AccountId);
            Assert.IsTrue(AccountSync.UploadPending);
            AccountSync.TickForTests();
            SaveEnvelope cloud = null;
            stub.LoadCloudSave(b => cloud = SaveSync.TryDeserialize(b));
            Assert.IsNotNull(cloud);
            Assert.AreEqual(250, cloud.Data.Coins);
            Assert.IsFalse(AccountSync.UploadPending);
            Assert.AreNotEqual("", p.Data.LastCloudSyncUtc);
        }

        [Test]
        public void FreshDeviceSigningInReceivesTheCloudProgress()
        {
            stub.SignIn(null);
            SaveData remote = Played(7, 40, 900);
            stub.SaveCloud(SaveSync.Serialize(remote), null);
            stub.SignOut();
            ProgressService p = NewHooked();
            bool ok = false;
            AccountSync.SignInAndLink((o, m) => ok = o);
            Assert.IsTrue(ok);
            Assert.AreEqual(900, p.Coins);
            Assert.AreEqual(40, p.Gems);
            Assert.AreEqual(7, SaveSync.Summarize(p.Data).LevelsCleared);
            Assert.AreEqual(SaveSync.ModeGoogle, p.Data.AccountMode);
            Assert.IsTrue(p.Data.LoginChosen);
        }

        [Test]
        public void ChangesAfterSyncAreUploadedOnceAfterTheDebounce()
        {
            ProgressService p = NewHooked();
            AccountSync.SignInAndLink((o, m) => { });
            p.AddGems(5);
            Assert.IsTrue(AccountSync.UploadPending);
            p.AddGems(5);
            AccountSync.TickForTests();                       // inside the debounce window: nothing is sent yet
            Assert.IsTrue(AccountSync.UploadPending);
            AccountSync.FlushNow();
            Assert.IsFalse(AccountSync.UploadPending);
            SaveEnvelope cloud = null;
            stub.LoadCloudSave(b => cloud = SaveSync.TryDeserialize(b));
            Assert.AreEqual(10, cloud.Data.Gems);
        }

        [Test]
        public void NoCloudCallStartsWhileTheGameIsClosing()
        {
            // crash fix 2026-12-19: a Google answer after Unity's shutdown crashed the app; the change waits (CloudDirty) for the next launch
            ProgressService p = NewHooked();
            AccountSync.SignInAndLink((o, m) => { });
            p.AddGems(5);
            Assert.IsTrue(AccountSync.UploadPending);
            SafeExit.Terminate = () => { };
            SafeExit.Quit();
            AccountSync.FlushNow();
            Assert.IsTrue(AccountSync.UploadPending, "kept, not sent");
            SaveEnvelope cloud = null;
            stub.LoadCloudSave(b => cloud = SaveSync.TryDeserialize(b));
            Assert.IsTrue(cloud == null || cloud.Data.Gems != 5, "nothing was uploaded");
            Assert.IsTrue(p.Data.CloudDirty || p.Data.AccountMode != SaveSync.ModeGoogle, "the durable marker is set");
        }

        [Test]
        public void FailedUploadIsRetriedLaterNotLost()
        {
            ProgressService p = NewHooked();
            AccountSync.SignInAndLink((o, m) => { });
            AccountSync.TickForTests();
            stub.FailCloud = true;
            p.AddCoins(3);
            AccountSync.FlushNow();
            Assert.IsTrue(AccountSync.UploadPending, "kept for the retry");
        }

        [Test]
        public void CancelledSignInChangesNothing()
        {
            ProgressService p = NewHooked();
            stub.CancelSignIn = true;
            bool ok = true;
            string msg = null;
            AccountSync.SignInAndLink((o, m) => { ok = o; msg = m; });
            Assert.IsFalse(ok);
            Assert.AreEqual(AccountSync.SignInNotCompletedText, msg);
            StringAssert.DoesNotContain("cancelled", msg);
            Assert.AreNotEqual(SaveSync.ModeGoogle, p.Data.AccountMode);
        }

        // ---- mandatory sign-in at launch (owner 2026-12-17) ----

        [TestCase(true, false, false, true, false)]   // batch mode: automated tests
        [TestCase(true, false, false, false, false)]
        [TestCase(false, true, false, true, true)]    // editor with the stub: the Play screen works
        [TestCase(false, true, false, false, false)]  // editor without any service
        [TestCase(false, false, true, false, false)]  // development build that cannot sign in
        [TestCase(false, false, true, true, true)]    // development build with Play Games
        [TestCase(false, false, false, true, true)]   // release
        [TestCase(false, false, false, false, true)]  // release without a usable service: blocked
        public void WhenTheLaunchNeedsTheSignIn(bool batch, bool editor, bool dev, bool available, bool expected)
        {
            Assert.AreEqual(expected, LaunchGate.Required(batch, editor, dev, available));
        }

        [Test]
        public void OnlyAPlayerWhoSignedInBeforeIsSignedInSilently()
        {
            Assert.IsFalse(LaunchGate.TrySilentFirst(null));
            Assert.IsFalse(LaunchGate.TrySilentFirst(new SaveData()), "new install: taps Play");
            Assert.IsFalse(LaunchGate.TrySilentFirst(new SaveData { AccountMode = SaveSync.ModeGuest, LoginChosen = true }), "former guest: taps Play");
            Assert.IsTrue(LaunchGate.TrySilentFirst(new SaveData { AccountMode = SaveSync.ModeGoogle, AccountId = "p1" }));
        }

        [Test]
        public void WithoutTheCloudOnlyALinkedOrEmptySaveMayEnter()
        {
            SaveData guest = Played(3, 5, 5);
            guest.AccountMode = SaveSync.ModeGuest;
            Assert.IsFalse(LaunchGate.MayEnterWithoutCloud(guest, "p1"), "guest progress waits for the comparison");
            SaveData other = Played(3, 5, 5);
            other.AccountMode = SaveSync.ModeGoogle;
            other.AccountId = "old";
            Assert.IsFalse(LaunchGate.MayEnterWithoutCloud(other, "new"), "another account's save waits too");
            Assert.IsTrue(LaunchGate.MayEnterWithoutCloud(other, "old"));
            Assert.IsTrue(LaunchGate.MayEnterWithoutCloud(new SaveData(), "p1"));
            Assert.IsFalse(LaunchGate.MayEnterWithoutCloud(new SaveData(), ""));
            Assert.IsFalse(LaunchGate.MayEnterWithoutCloud(null, "p1"));
        }

        [Test]
        public void GuestProgressIsNotLinkedWhileTheCloudCannotBeRead()
        {
            ProgressService p = NewHooked();
            p.AddCoins(250);
            p.SetAccount(SaveSync.ModeGuest, "");
            stub.FailCloud = true;
            bool ok = true; string msg = null;
            AccountSync.SignIn(false, (o, m) => { ok = o; msg = m; });
            Assert.IsFalse(ok);
            Assert.AreEqual(AccountSync.CloudCheckText, msg);
            Assert.AreEqual(SaveSync.ModeGuest, p.Data.AccountMode);
            Assert.AreEqual(250, p.Coins);
            stub.FailCloud = false;
            AccountSync.SignIn(false, (o, m) => ok = o);
            Assert.IsTrue(ok, "the retry links and uploads");
            Assert.AreEqual(SaveSync.ModeGoogle, p.Data.AccountMode);
            Assert.IsTrue(AccountSync.UploadPending);
        }

        [Test]
        public void ALinkedSaveEntersWhileTheCloudCannotBeRead()
        {
            ProgressService p = NewHooked();
            p.AddCoins(10);
            p.SetAccount(SaveSync.ModeGoogle, "stub-player-1");
            stub.FailCloud = true;
            bool ok = false;
            AccountSync.SignIn(false, (o, m) => ok = o);
            Assert.IsTrue(ok);
            Assert.IsFalse(AccountSync.CloudReady, "uploads wait until the comparison happened");
        }

        [Test]
        public void OfflineIsBlockedBeforeGoogleIsAsked()
        {
            ProgressService p = NewHooked();
            p.SetAccount(SaveSync.ModeGoogle, "stub-player-1");
            AccountSync.OnlineCheck = () => false;
            bool ok = true; string msg = null;
            AccountSync.SignIn(false, (o, m) => { ok = o; msg = m; });
            Assert.IsFalse(ok);
            Assert.AreEqual(AccountSync.OfflineText, msg);
            Assert.IsFalse(stub.IsSignedIn);
        }

        [Test]
        public void ABuildWithoutPlayGamesIsBlocked()
        {
            Services.Account = new UnavailableAccountService();
            NewHooked();
            bool ok = true; string msg = null;
            AccountSync.SignIn(false, (o, m) => { ok = o; msg = m; });
            Assert.IsFalse(ok);
            Assert.AreEqual(AccountSync.UnavailableSignInText, msg);
        }

        [Test]
        public void TheSaveChoiceHoldsTheSignInUntilItIsMade()
        {
            stub.SignIn(null);
            stub.SaveCloud(SaveSync.Serialize(Played(8, 50, 500)), null);
            stub.SignOut();
            ProgressService p = NewHooked();
            p.AddCoins(5);
            p.SetAccount(SaveSync.ModeGuest, "");
            var canvas = new UnityEngine.GameObject("TestCanvas", typeof(UnityEngine.RectTransform), typeof(UnityEngine.Canvas));
            try
            {
                AccountSync.Parent = canvas.transform;
                int answers = 0; bool ok = false;
                AccountSync.SignIn(false, (o, m) => { answers++; ok = o; });
                Assert.AreEqual(0, answers, "no entry before the choice");
                AccountSync.TickAttemptForTests(999f);
                Assert.AreEqual(0, answers, "and no time limit on the choice");
                UnityEngine.UI.Button keep = null;
                foreach (var b in canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true)) if (b.name == "Keep this device") keep = b;
                Assert.IsNotNull(keep);
                LogAssertIgnore(() => keep.onClick.Invoke());
                Assert.AreEqual(1, answers);
                Assert.IsTrue(ok);
                Assert.AreEqual(5, p.Coins);
            }
            finally { UnityEngine.Object.DestroyImmediate(canvas); }
        }

        /// <summary>Destroy (not DestroyImmediate) logs an error in edit mode; that log is not what is under test.</summary>
        static void LogAssertIgnore(Action run)
        {
            bool before = UnityEngine.TestTools.LogAssert.ignoreFailingMessages;
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            try { run(); }
            finally { UnityEngine.TestTools.LogAssert.ignoreFailingMessages = before; }
        }

        [Test]
        public void APendingResetNeverReplacesAnotherAccountsSave()
        {
            stub.SignIn(null);
            stub.SaveCloud(SaveSync.Serialize(Played(8, 50, 500)), null);
            stub.SignOut();
            ProgressService p = NewHooked();
            p.SetAccount(SaveSync.ModeGoogle, "someone-else");
            p.Data.CloudResetPending = true;
            bool ok = false;
            AccountSync.SignIn(false, (o, m) => ok = o);
            Assert.IsTrue(ok);
            Assert.AreEqual(500, p.Coins, "the other account's save is taken, not overwritten by the reset save");
        }

        /// <summary>An account whose callbacks arrive only when the test says so.</summary>
        sealed class HangingAccount : IAccountService
        {
            public Action<SignInResult> SignInDone;
            public Action<byte[]> LoadDone;
            public bool SignedIn;
            public bool IsAvailable { get { return true; } }
            public bool IsSignedIn { get { return SignedIn; } }
            public string DisplayName { get { return "Slow"; } }
            public string PlayerId { get { return "slow-1"; } }
            public bool LastLoadFailed { get { return false; } }
            public void SignIn(Action<SignInResult> done) { SignInDone = done; }
            public void SilentSignIn(Action<SignInResult> done) { SignInDone = done; }
            public void SignOut() { }
            public void LoadCloudSave(Action<byte[]> done) { LoadDone = done; }
            public void SaveCloud(byte[] data, Action<bool> done) { if (done != null) done(true); }
        }

        [Test]
        public void ASilentSignInThatNeverAnswersTimesOutAndItsLateAnswerIsIgnored()
        {
            var hang = new HangingAccount();
            Services.Account = hang;
            ProgressService p = NewHooked();
            int answers = 0; bool ok = true; string msg = null;
            AccountSync.SignIn(true, (o, m) => { answers++; ok = o; msg = m; });
            AccountSync.TickAttemptForTests(AccountSync.SilentTimeoutSeconds - 1f);
            Assert.AreEqual(0, answers);
            AccountSync.TickAttemptForTests(2f);
            Assert.AreEqual(1, answers);
            Assert.IsFalse(ok);
            Assert.AreEqual(AccountSync.SignInTimeoutText, msg);
            hang.SignedIn = true;
            hang.SignInDone(new SignInResult { Status = SignInOutcome.Success });
            Assert.AreEqual(1, answers);
            Assert.IsNull(hang.LoadDone, "a late answer does nothing");
            Assert.AreNotEqual(SaveSync.ModeGoogle, p.Data.AccountMode);
        }

        [Test]
        public void ACloudReadThatNeverAnswersLetsALinkedPlayerIn()
        {
            var hang = new HangingAccount();
            Services.Account = hang;
            ProgressService p = NewHooked();
            p.AddCoins(10);
            p.SetAccount(SaveSync.ModeGoogle, "slow-1");
            int answers = 0; bool ok = false;
            AccountSync.SignIn(true, (o, m) => { answers++; ok = o; });
            hang.SignedIn = true;
            hang.SignInDone(new SignInResult { Status = SignInOutcome.Success });
            Assert.IsNotNull(hang.LoadDone);
            AccountSync.TickAttemptForTests(AccountSync.CloudTimeoutSeconds + 1f);
            Assert.AreEqual(1, answers);
            Assert.IsTrue(ok);
        }
    }
}
