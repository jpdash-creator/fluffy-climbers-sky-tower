using System;
using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>The device glue of the local notifications (owner 2026-12-12) with a fake device; the schedule rules are also tested in Tests/Simulation.</summary>
    public class NotificationTests
    {
        sealed class FakeDevice : INotificationDevice
        {
            public bool NeedsPermission { get; set; }
            public bool Allowed { get; set; }
            public bool CanPrompt { get; set; }
            public int Requests, Settings, Cancels;
            public readonly List<PlannedNotification> Scheduled = new List<PlannedNotification>();
            public void RequestPermission() { Requests++; }
            public void OpenSettings() { Settings++; }
            public void CancelAll() { Cancels++; Scheduled.Clear(); }
            public void Schedule(PlannedNotification n, int id) { Scheduled.Add(n); }
        }

        static readonly string[] Keys = { NotificationService.EnabledKey, NotificationService.AsksKey, NotificationService.PlanKey, NotificationService.DeliveredDayKey, NotificationService.DeliveredKey };
        static readonly DateTime Now = new DateTime(2026, 12, 12, 7, 0, 0, DateTimeKind.Local);

        FakeDevice device;
        ProgressService progress;

        [SetUp]
        public void SetUp()
        {
            foreach (string k in Keys) PlayerPrefs.DeleteKey(k);
            device = new FakeDevice { NeedsPermission = true, Allowed = true, CanPrompt = true };
            NotificationService.Device = device;
            progress = new ProgressService(ContentRepository.LoadFromResources(), new MemorySaveStore()) { Clock = () => Now, BundleOfferEnabled = true };
        }

        [TearDown]
        public void TearDown()
        {
            NotificationService.Device = null;
            foreach (string k in Keys) PlayerPrefs.DeleteKey(k);
        }

        [Test]
        public void BackgroundPlansAndForegroundCancels()
        {
            NotificationService.OnBackground(progress, Now);
            Assert.Greater(device.Scheduled.Count, 40);
            NotificationService.OnForeground(Now.AddMinutes(1));
            Assert.AreEqual(0, device.Scheduled.Count);
        }

        [Test]
        public void NothingIsPlannedWhenOffOrNotAllowed()
        {
            device.Allowed = false;
            NotificationService.OnBackground(progress, Now);
            Assert.AreEqual(0, device.Scheduled.Count);
            device.Allowed = true;
            NotificationService.SetEnabled(false);
            NotificationService.OnBackground(progress, Now);
            Assert.AreEqual(0, device.Scheduled.Count);
        }

        [Test]
        public void ShownNotificationsCountTowardsTodaysLimit()
        {
            NotificationService.OnBackground(progress, Now);
            int planned = 0;
            foreach (PlannedNotification n in device.Scheduled) if (n.FireLocal.Date == Now.Date) planned++;
            DateTime night = Now.Date.AddHours(23);
            NotificationService.OnForeground(night);
            Assert.AreEqual(planned, NotificationService.Snapshot(progress, night).DeliveredToday);
            Assert.AreEqual(0, NotificationService.Snapshot(progress, night.AddDays(1)).DeliveredToday);
        }

        [Test]
        public void TheSwitchAsksOrOpensSettings()
        {
            device.Allowed = false;
            NotificationService.SetEnabled(true);
            Assert.AreEqual(1, device.Requests);
            device.CanPrompt = false;
            NotificationService.SetEnabled(true);
            Assert.AreEqual(1, device.Settings);
        }

        [Test]
        public void NoDeviceMeansNoOp()
        {
            NotificationService.Device = null;
            Assert.DoesNotThrow(() => { NotificationService.OnBackground(progress, Now); NotificationService.OnForeground(Now); NotificationService.SetEnabled(true); NotificationService.AskSystem(); });
            Assert.AreEqual(NotificationAskKind.None, NotificationService.DueAsk(9));
        }

        [Test]
        public void TheIconsExist()
        {
            string res = Application.dataPath + "/Plugins/Android/FluffyNotifications.androidlib/res/";
            foreach (string n in new[] { "small", "momo", "bundle", "vip", "power", "tasks" })
                Assert.IsTrue(System.IO.File.Exists(res + "drawable-xxhdpi/ic_fluffy_" + n + ".png"), n);
        }
    }
}
