using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Monetization;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// Crash fix 2026-12-19 (Play Console clusters on v1.2.167 and v1.3.180): going to the background starts no Google Play Games cloud call, because a task that is still
    /// outstanding when the activity or process dies crashes libunity or stalls input. The change stays dirty (CloudDirty marker) and uploads at the next resume or launch.
    /// </summary>
    public class CloudPauseGuardTests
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
            SafeExit.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            AccountSync.ResetForTests();
            SafeExit.Reset();
            Services.Reset();
        }

        ProgressService Linked()
        {
            var p = TestSave.Service(repo, store);
            AccountSync.Hook(p);
            AccountSync.SignInAndLink((o, m) => { });
            return p;
        }

        int CloudGems()
        {
            SaveEnvelope cloud = null;
            stub.LoadCloudSave(b => cloud = SaveSync.TryDeserialize(b));
            return cloud == null ? -1 : cloud.Data.Gems;
        }

        [Test]
        public void PolicyStartsOnlyInTheForegroundWithNothingRunningAndNoShutdown()
        {
            Assert.IsTrue(CloudPausePolicy.MayStartUpload(true, false, false, false));
            Assert.IsFalse(CloudPausePolicy.MayStartUpload(false, false, false, false), "nothing waiting");
            Assert.IsFalse(CloudPausePolicy.MayStartUpload(true, true, false, false), "one already runs");
            Assert.IsFalse(CloudPausePolicy.MayStartUpload(true, false, true, false), "in the background");
            Assert.IsFalse(CloudPausePolicy.MayStartUpload(true, false, false, true), "closing");
        }

        [Test]
        public void PauseStartsNoUploadAndKeepsTheDirtyMarker()
        {
            ProgressService p = Linked();
            p.AddGems(5);
            Assert.IsTrue(AccountSync.UploadPending);
            AccountSync.OnPause(true);
            AccountSync.FlushNow();
            AccountSync.TickForTests();
            Assert.IsTrue(AccountSync.UploadPending, "kept for the resume");
            Assert.AreNotEqual(5, CloudGems(), "nothing was sent");
            Assert.IsTrue(p.Data.CloudDirty || p.Data.AccountMode != SaveSync.ModeGoogle, "the durable marker is set");
        }

        [Test]
        public void ResumeWithAWaitingChangeUploadsOnce()
        {
            ProgressService p = Linked();
            p.AddGems(5);
            AccountSync.OnPause(true);
            AccountSync.TickForTests();
            Assert.AreNotEqual(5, CloudGems());
            AccountSync.OnPause(false);
            AccountSync.TickForTests();
            Assert.IsFalse(AccountSync.UploadPending, "uploaded");
            Assert.AreEqual(5, CloudGems());
            AccountSync.TickForTests();
            Assert.IsFalse(AccountSync.UploadPending, "no second upload");
        }

        [Test]
        public void NoUploadStartsWhileTheGameIsQuitting()
        {
            ProgressService p = Linked();
            p.AddGems(5);
            SafeExit.Terminate = () => { };
            SafeExit.Quit();
            AccountSync.OnPause(false);
            AccountSync.TickForTests();
            AccountSync.FlushNow();
            Assert.IsTrue(AccountSync.UploadPending);
            Assert.AreNotEqual(5, CloudGems());
        }

        [Test]
        public void NoUploadStartsAfterApplicationQuit()
        {
            ProgressService p = Linked();
            p.AddGems(5);
            AccountSync.OnQuit();
            AccountSync.TickForTests();
            AccountSync.FlushNow();
            Assert.IsTrue(AccountSync.UploadPending);
            Assert.AreNotEqual(5, CloudGems());
        }

        [Test]
        public void ForegroundCommitStillUploads()
        {
            ProgressService p = Linked();
            p.AddGems(5);
            Assert.IsTrue(AccountSync.UploadPending);
            AccountSync.FlushNow();
            Assert.IsFalse(AccountSync.UploadPending);
            Assert.AreEqual(5, CloudGems());
        }
    }
}
