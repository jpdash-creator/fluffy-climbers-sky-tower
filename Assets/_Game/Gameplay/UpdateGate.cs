using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Google.Play.AppUpdate;
#endif

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Forced update (owner 2026-12-12): when Google Play says a newer version exists, the Home screen asks the player to install it (Google's immediate in-app update); not installing
    /// closes the game. When the check cannot be made (offline, not installed from Play, any error) the player plays on: only a confirmed newer version blocks.
    /// </summary>
    public static class UpdateGate
    {
        /// <summary>Null = not answered yet this app session. True = Play confirmed a newer version.</summary>
        public static bool? Required { get; private set; }
        public static bool Checking { get; private set; }

        /// <summary>Tests replace the calls to Google. Null = the real ones (Android device only).</summary>
        public static Func<Action<bool>, IEnumerator> CheckOverride;
        public static Func<Action<bool>, IEnumerator> InstallOverride;

        public static void Reset() { Required = null; Checking = false; CheckOverride = null; InstallOverride = null; }

        /// <summary>Asks Play once per app session.</summary>
        public static IEnumerator Check()
        {
            if (Required.HasValue || Checking) yield break;
            Checking = true;
            bool newer = false;
            IEnumerator run = CheckOverride != null ? CheckOverride(v => newer = v) : AskPlay(v => newer = v);
            while (run.MoveNext()) yield return run.Current;
            Required = newer;
            Checking = false;
        }

        /// <summary>Opens Google Play's install screen. <paramref name="done"/> gets false when the player cancelled or it failed (on success Play restarts the game).</summary>
        public static IEnumerator Install(Action<bool> done)
        {
            return InstallOverride != null ? InstallOverride(done) : StartPlayUpdate(done);
        }

        static IEnumerator AskPlay(Action<bool> newer)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var request = new AppUpdateManager().GetAppUpdateInfo();
            yield return request;
            if (request.Error != AppUpdateErrorCode.NoError) { Debug.Log("[Update] check failed: " + request.Error); yield break; }
            var info = request.GetResult();
            newer(info.UpdateAvailability == UpdateAvailability.DeveloperTriggeredUpdateInProgress
                || (info.UpdateAvailability == UpdateAvailability.UpdateAvailable && info.IsUpdateTypeAllowed(AppUpdateOptions.ImmediateAppUpdateOptions())));
#else
            yield break;
#endif
        }

        static IEnumerator StartPlayUpdate(Action<bool> done)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var manager = new AppUpdateManager();
            var request = manager.GetAppUpdateInfo();   // an AppUpdateInfo can start only one update, so ask again
            yield return request;
            if (request.Error != AppUpdateErrorCode.NoError) { done(false); yield break; }
            var update = manager.StartUpdate(request.GetResult(), AppUpdateOptions.ImmediateAppUpdateOptions());
            yield return update;
            done(update.Status == AppUpdateStatus.Downloading || update.Status == AppUpdateStatus.Downloaded || update.Status == AppUpdateStatus.Installing || update.Status == AppUpdateStatus.Installed);
#else
            done(false);
            yield break;
#endif
        }
    }
}
