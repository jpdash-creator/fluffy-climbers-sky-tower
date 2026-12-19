using System;
using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>The player's own exit (crash fix 2026-12-19): finish our own work first, then end the process; nothing else changes.</summary>
    public class SafeExitTests
    {
        sealed class FakeDevice : INotificationDevice
        {
            public bool NeedsPermission { get; set; }
            public bool Allowed { get; set; }
            public bool BlockedInSettings { get; set; }
            public string InstallStamp { get; set; }
            public readonly List<string> Calls = new List<string>();
            public void RequestPermission(Action<PermissionAnswer> answered) { }
            public void OpenSettings() { }
            public void CancelAll() { Calls.Add("cancel"); }
            public void Schedule(PlannedNotification n, int id) { Calls.Add("schedule"); }
        }

        FakeDevice device;

        [SetUp]
        public void SetUp()
        {
            SafeExit.Reset();
            GameSession.Reset();
            GameSession.InitForTests(new MemorySaveStore());
            PlayerPrefs.DeleteKey(NotificationService.EnabledKey);
            device = new FakeDevice { Allowed = true };
            NotificationService.Device = device;
        }

        [TearDown]
        public void TearDown()
        {
            NotificationService.Device = null;
            PlayerPrefs.DeleteKey(NotificationService.PlanKey);
            SafeExit.Reset();
            GameSession.Reset();
        }

        [Test]
        public void QuitPlansTheNotificationsBeforeTheProcessEnds()
        {
            var order = new List<string>();
            SafeExit.Terminate = () => order.Add("end:" + device.Calls.FindAll(c => c == "schedule").Count);
            SafeExit.Quit();
            Assert.AreEqual(1, order.Count, "the final step runs exactly once");
            Assert.AreNotEqual("end:0", order[0], "notifications were planned first");
            Assert.IsTrue(SafeExit.Quitting);
        }

        [Test]
        public void ANotificationProblemNeverStopsTheExit()
        {
            NotificationService.Device = new ThrowingDevice();
            bool ended = false;
            SafeExit.Terminate = () => ended = true;
            SafeExit.Quit();
            Assert.IsTrue(ended);
        }

        [Test]
        public void ResetClearsTheFlagSoTheNextTestOrSessionStartsClean()
        {
            SafeExit.Terminate = () => { };
            SafeExit.Quit();
            SafeExit.Reset();
            Assert.IsFalse(SafeExit.Quitting);
            Assert.IsNull(SafeExit.Terminate);
        }

        sealed class ThrowingDevice : INotificationDevice
        {
            public bool NeedsPermission { get { return false; } }
            public bool Allowed { get { throw new InvalidOperationException("boom"); } }
            public bool BlockedInSettings { get { return false; } }
            public string InstallStamp { get { return ""; } }
            public void RequestPermission(Action<PermissionAnswer> answered) { }
            public void OpenSettings() { }
            public void CancelAll() { throw new InvalidOperationException("boom"); }
            public void Schedule(PlannedNotification n, int id) { }
        }
    }
}
