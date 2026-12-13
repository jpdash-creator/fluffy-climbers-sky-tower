using Unity.Notifications;
using UnityEditor;

namespace FluffyClimbers.Editor.Build
{
    /// <summary>
    /// The one package setting the game needs (owner 2026-12-12): scheduled notifications survive a phone restart. Set from code so it cannot be lost with
    /// ProjectSettings/NotificationsSettings.asset (the package writes that file). Exact alarms stay off (the default); the icons live in FluffyNotifications.androidlib.
    /// </summary>
    static class NotificationBuildSettings
    {
        [InitializeOnLoadMethod]
        static void Apply()
        {
            if (!NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart) NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true;
        }
    }
}
