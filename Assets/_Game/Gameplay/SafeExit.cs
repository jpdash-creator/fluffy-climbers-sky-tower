using System;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The player's own exit (Exit pop-up on Home, "Close game" of the forced update, Back on that card). Crash fix 2026-12-19 (Play Console, v1.2.167 and v1.3.180, Android 16): a Google Play
    /// task callback can arrive on Android's UI thread AFTER Unity's scripting runtime was shut down by Application.Quit, and Unity then crashes in MonoManager::GetScriptingClass.
    /// So on a real Android device the game finishes its own work first (notifications planned, settings saved, no new cloud call) and then ends its process BEFORE Unity starts to
    /// shut down. Every game change is already on disk when it happens (FileSaveStore), so nothing is lost; a cloud upload that had not started goes up at the next launch
    /// (the durable CloudDirty marker). Only this exit path is affected: play, pause and background do not use it.
    /// </summary>
    public static class SafeExit
    {
        /// <summary>True from the moment the player chose to exit. AccountSync starts no cloud call after it.</summary>
        public static bool Quitting { get; private set; }

        /// <summary>Tests replace the final step. Null = the real one (end the process on an Android device, Application.Quit elsewhere).</summary>
        public static Action Terminate;

        public static void Reset() { Quitting = false; Terminate = null; }

        public static void Quit()
        {
            Quitting = true;
            try { NotificationService.OnBackground(GameSession.Progress, DateTime.Now); }   // the plan is normally made on pause or quit, which an instant close may skip
            catch (Exception e) { Debug.LogWarning("[Exit] notifications: " + e.Message); }
            try { PlayerPrefs.Save(); }
            catch (Exception e) { Debug.LogWarning("[Exit] prefs: " + e.Message); }
            if (Terminate != null) { Terminate(); return; }
            EndProcess();
        }

        static void EndProcess()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    activity.Call("finishAndRemoveTask");
                using (var process = new AndroidJavaClass("android.os.Process"))
                    process.CallStatic("killProcess", process.CallStatic<int>("myPid"));
            }
            catch (Exception e) { Debug.LogWarning("[Exit] could not end the process, quitting normally: " + e.Message); }
#endif
            Application.Quit();   // the editor, other platforms, or a failed call above
        }
    }
}
