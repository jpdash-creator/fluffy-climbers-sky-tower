using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using FluffyClimbers.Economy;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

namespace FluffyClimbers.Gameplay
{
    /// <summary>How Android's permission request ended. NotShown = no box appeared (Android will not ask again, or the request was dropped).</summary>
    public enum PermissionAnswer { Allowed, Refused, NotShown }

    /// <summary>The device side of local notifications. There is none in the editor and in batch mode, so everything there is a no-op; tests give a fake.</summary>
    public interface INotificationDevice
    {
        /// <summary>True on Android 13 and newer, where notifications are off until the player allows them.</summary>
        bool NeedsPermission { get; }
        bool Allowed { get; }
        /// <summary>The player turned this app's notifications off in the phone settings; no box can undo that.</summary>
        bool BlockedInSettings { get; }
        /// <summary>Stamp of this installation; a new one after a reinstall or on another phone.</summary>
        string InstallStamp { get; }
        void RequestPermission(Action<PermissionAnswer> answered);
        void OpenSettings();
        /// <summary>Removes every scheduled and every shown notification.</summary>
        void CancelAll();
        void Schedule(PlannedNotification notification, int id);
    }

    /// <summary>
    /// Glue between the save and <see cref="NotificationPlanner"/> (owner 2026-12-12): the next 30 days are planned when the game goes to the background or quits, and
    /// everything is cancelled when it comes back. On-device only, nothing is sent anywhere. The switch and the ask counter are per device (PlayerPrefs, not in the save).
    /// No per-frame work: the runner has no Update.
    /// </summary>
    public static class NotificationService
    {
        public const string EnabledKey = "notif.on", FirstAskKey = "notif.ask.first", LastAskKey = "notif.ask.last", PlanKey = "notif.plan", DeliveredDayKey = "notif.delivered.day", DeliveredKey = "notif.delivered";

        public const string InstallKey = "notif.install";

        public static INotificationDevice Device;
        /// <summary>The permission may have changed (an answer, or the player came back from the phone settings).</summary>
        public static Action Changed;
        static Runner runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Application.isEditor || Application.isBatchMode) return;
#if UNITY_ANDROID
            Device = new AndroidNotificationDevice();
#endif
            if (Device == null) return;
            if (runner == null)
            {
                var go = new GameObject("Notifications");
                UnityEngine.Object.DontDestroyOnLoad(go);
                runner = go.AddComponent<Runner>();
            }
            Guard(() => AdoptInstall(Device.InstallStamp));
            OnForeground(DateTime.Now);
        }

        /// <summary>
        /// Android's backup restores the preferences after a reinstall or on a new phone, but not the permission. What was asked or shown before belongs to that other
        /// installation, so it is forgotten; the player's on/off choice stays.
        /// </summary>
        public static void AdoptInstall(string stamp)
        {
            if (string.IsNullOrEmpty(stamp) || PlayerPrefs.GetString(InstallKey, "") == stamp) return;
            PlayerPrefs.DeleteKey(FirstAskKey);
            PlayerPrefs.DeleteKey(LastAskKey);
            PlayerPrefs.DeleteKey(PlanKey);
            PlayerPrefs.DeleteKey(DeliveredDayKey);
            PlayerPrefs.DeleteKey(DeliveredKey);
#if UNITY_ANDROID
            PlayerPrefs.DeleteKey(AndroidNotificationCenter.SETTING_POST_NOTIFICATIONS_PERMISSION);
#endif
            PlayerPrefs.SetString(InstallKey, stamp);
            PlayerPrefs.Save();
        }

        /// <summary>What the Settings switch shows: on only when the player wants notifications and the phone lets them through.</summary>
        public static bool SwitchOn
        {
            get
            {
                if (!Enabled) return false;
                if (Device == null) return true;
                bool allowed = false;
                Guard(() => allowed = Device.Allowed);
                return allowed;
            }
        }

        /// <summary>The Settings switch, default on.</summary>
        public static bool Enabled
        {
            get { return PlayerPrefs.GetInt(EnabledKey, 1) == 1; }
        }

        /// <summary>The Settings switch was tapped. Turning it on without the permission asks for it, or opens the phone settings when Android shows no box.</summary>
        public static void SetEnabled(bool on)
        {
            PlayerPrefs.SetInt(EnabledKey, on ? 1 : 0);
            PlayerPrefs.Save();
            if (Device == null) return;
            Guard(() =>
            {
                if (!on) Device.CancelAll();
                else if (!Device.Allowed) AskSystem();
            });
        }

        /// <summary>
        /// Android's permission box. <paramref name="answered"/> runs only when the player really answered one. When no box can appear the phone settings open instead,
        /// if <paramref name="orOpenSettings"/> (the player tapped something that promises notifications).
        /// </summary>
        public static void AskSystem(bool orOpenSettings, Action<PermissionAnswer> answered)
        {
            if (Device == null) return;
            Guard(() =>
            {
                if (!Device.NeedsPermission || Device.BlockedInSettings)
                {
                    if (orOpenSettings) Device.OpenSettings();
                    if (answered != null) answered(PermissionAnswer.NotShown);
                    return;
                }
                Device.RequestPermission(answer => Guard(() =>
                {
                    if (answer == PermissionAnswer.NotShown && orOpenSettings) Device.OpenSettings();
                    if (Changed != null) Changed();
                    if (answered != null) answered(answer);
                }));
            });
        }

        public static void AskSystem() { AskSystem(true, null); }

        public static void OpenSettings()
        {
            if (Device != null) Guard(Device.OpenSettings);
        }

        /// <summary>Which permission ask is due at <paramref name="now"/> (local time).</summary>
        public static NotificationAskKind DueAsk(DateTime now)
        {
            if (Device == null) return NotificationAskKind.None;
            NotificationAskKind kind = NotificationAskKind.None;
            Guard(() => kind = NotificationAsk.Next(Device.Allowed, Device.NeedsPermission, Device.BlockedInSettings, Enabled,
                PlayerPrefs.GetInt(FirstAskKey, NotificationAsk.Never), PlayerPrefs.GetInt(LastAskKey, NotificationAsk.Never), BundleSchedule.DayNumber(now)));
            return kind;
        }

        /// <summary>Today's ask is being made. The first one starts the 7 days.</summary>
        public static void MarkAsked(DateTime now)
        {
            int today = BundleSchedule.DayNumber(now);
            if (!PlayerPrefs.HasKey(FirstAskKey)) PlayerPrefs.SetInt(FirstAskKey, today);
            PlayerPrefs.SetInt(LastAskKey, today);
            PlayerPrefs.Save();
        }

        public static void OnForeground(DateTime now)
        {
            if (Device == null) return;
            Guard(() =>
            {
                Settle(now);
                Device.CancelAll();
                if (Changed != null) Changed();
            });
        }

        public static void OnBackground(ProgressService progress, DateTime now)
        {
            if (Device == null) return;
            Guard(() =>
            {
                Settle(now);
                Device.CancelAll();
                if (progress == null || !Enabled || !Device.Allowed) return;
                List<PlannedNotification> plan = NotificationPlanner.Plan(Snapshot(progress, now));
                var counted = new StringBuilder();
                for (int i = 0; i < plan.Count; i++)
                {
                    PlannedNotification n = plan[i];
                    Device.Schedule(n, i + 1);
                    if (n.Kind != NotificationKind.Vip) counted.Append(n.FireLocal.Ticks.ToString(CultureInfo.InvariantCulture)).Append(';');
                }
                PlayerPrefs.SetString(PlanKey, counted.ToString());
                PlayerPrefs.Save();
            });
        }

        /// <summary>What the planner needs, read from the save.</summary>
        public static NotificationSnapshot Snapshot(ProgressService p, DateTime now)
        {
            DateTime utc = now.ToUniversalTime();
            bool vip = p.IsActive(utc);
            return new NotificationSnapshot
            {
                Now = now,
                BundleSeed = p.BundleScheduleSeed,
                BundleDoneDay = p.BundleOfferDoneDay,
                BundleOffers = p.BundleOfferEnabled && p.Bundles.Count > 0,
                PlayedToday = p.RewardStatValue(RewardTab.Daily, RewardStat.PlaySeconds) > 0,
                DailyPoints = p.DailyPoints(),
                PowerUpClaimedToday = p.DailyAdPowerUpClaimed,
                AdsRemoved = p.AdsRemoved,
                VipExpiresLocal = vip ? p.SubscriptionExpiryUtc().ToLocalTime() : DateTime.MinValue,
                VipClaimsLeft = vip ? p.Data.Subscription.ClaimsLeft : 0,
                VipClaimedToday = vip && p.Data.Subscription.LastClaimDay == p.LocalDayKey(utc),
                DeliveredToday = DeliveredToday(now),
            };
        }

        static int DeliveredToday(DateTime now)
        {
            return PlayerPrefs.GetInt(DeliveredDayKey, -1) == BundleSchedule.DayNumber(now) ? PlayerPrefs.GetInt(DeliveredKey, 0) : 0;
        }

        /// <summary>Counts today's planned notifications whose time has passed (they were shown) and forgets the plan, which is about to be cancelled.</summary>
        static void Settle(DateTime now)
        {
            string plan = PlayerPrefs.GetString(PlanKey, "");
            if (plan.Length == 0) return;
            int today = BundleSchedule.DayNumber(now), count = DeliveredToday(now);
            foreach (string part in plan.Split(';'))
            {
                long ticks;
                if (!long.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks) || ticks < 0 || ticks > now.Ticks) continue;
                if (BundleSchedule.DayNumber(new DateTime(ticks)) == today) count++;
            }
            PlayerPrefs.SetInt(DeliveredDayKey, today);
            PlayerPrefs.SetInt(DeliveredKey, count);
            PlayerPrefs.DeleteKey(PlanKey);
            PlayerPrefs.Save();
        }

        /// <summary>A notification problem must never break the game.</summary>
        static void Guard(Action action)
        {
            try { action(); }
            catch (Exception e) { Debug.LogWarning("[Notifications] " + e.Message); }
        }

        /// <summary>Same lifecycle as AccountSync.Runner.</summary>
        sealed class Runner : MonoBehaviour
        {
            void OnApplicationPause(bool paused)
            {
                if (paused) OnBackground(GameSession.Progress, DateTime.Now);
                else OnForeground(DateTime.Now);
            }

            void OnApplicationQuit() { OnBackground(GameSession.Progress, DateTime.Now); }
        }

#if UNITY_ANDROID
        /// <summary>com.unity.mobile.notifications. Inexact alarms only; the package restores them after a reboot (NotificationBuildSettings).</summary>
        sealed class AndroidNotificationDevice : INotificationDevice
        {
            const string Channel = "fluffy_reminders", SmallIcon = "ic_fluffy_small";
            bool channelReady;
            int sdk = -1;

            int Sdk
            {
                get
                {
                    if (sdk < 0)
                        using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                    return sdk;
                }
            }

            void Ready()
            {
                if (channelReady || !AndroidNotificationCenter.Initialize()) return;
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel, "Reminders and offers", "Daily gifts, tasks and deals", Importance.Default));
                channelReady = true;
            }

            public bool NeedsPermission { get { return Sdk >= 33; } }

            public bool Allowed
            {
                get { Ready(); return AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed; }
            }

            public bool BlockedInSettings
            {
                get { Ready(); return AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.NotificationsBlockedForApp; }
            }

            public string InstallStamp
            {
                get
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var packages = activity.Call<AndroidJavaObject>("getPackageManager"))
                    using (var info = packages.Call<AndroidJavaObject>("getPackageInfo", activity.Call<string>("getPackageName"), 0))
                        return info.Get<long>("firstInstallTime").ToString(CultureInfo.InvariantCulture);
                }
            }

            /// <summary>Android answers "refused" at once when it shows no box; a player needs longer than that.</summary>
            const float InstantAnswerSeconds = 0.6f;

            public void RequestPermission(Action<PermissionAnswer> answered)
            {
                Ready();
                float asked = Time.realtimeSinceStartup;
                var callbacks = new UnityEngine.Android.PermissionCallbacks();
                callbacks.PermissionGranted += _ => answered(PermissionAnswer.Allowed);
                callbacks.PermissionDenied += _ => answered(Time.realtimeSinceStartup - asked < InstantAnswerSeconds ? PermissionAnswer.NotShown : PermissionAnswer.Refused);
                UnityEngine.Android.Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS", callbacks);
            }

            public void OpenSettings() { Ready(); AndroidNotificationCenter.OpenNotificationSettings(); }

            public void CancelAll()
            {
                Ready();
                AndroidNotificationCenter.CancelAllScheduledNotifications();
                AndroidNotificationCenter.CancelAllDisplayedNotifications();
            }

            public void Schedule(PlannedNotification n, int id)
            {
                Ready();
                var notification = new AndroidNotification
                {
                    Title = n.Title,
                    Text = n.Body,
                    FireTime = n.FireLocal,
                    SmallIcon = SmallIcon,
                    LargeIcon = LargeIcon(n.Kind),
                    ShouldAutoCancel = true,
                };
                AndroidNotificationCenter.SendNotificationWithExplicitID(notification, Channel, id);
            }

            static string LargeIcon(NotificationKind kind)
            {
                switch (kind)
                {
                    case NotificationKind.Vip: return "ic_fluffy_vip";
                    case NotificationKind.Tasks: return "ic_fluffy_tasks";
                    case NotificationKind.PowerUp:
                    case NotificationKind.LastCall: return "ic_fluffy_power";
                    case NotificationKind.Bundle: return "ic_fluffy_bundle";
                    default: return "ic_fluffy_momo";
                }
            }
        }
#endif
    }
}
