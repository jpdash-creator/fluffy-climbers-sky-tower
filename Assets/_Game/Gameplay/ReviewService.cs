using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Google.Play.Review;
#endif

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Google's in-app review card (owner 2026-12-10). A won level only marks the ask as pending; the card is requested later, when the player is back in the menus and no
    /// pop-up is open, never during a run and never on an exit that showed an ad. Google's rules: no question of our own before the card and no reward for rating.
    /// Rules for how often: <see cref="Economy.ReviewRules"/>.
    /// </summary>
    public static class ReviewService
    {
        public const float DelaySeconds = 1f;
        public static bool Pending { get; private set; }

        /// <summary>Tests replace the call to Google. Null = the real card (Android device only).</summary>
        public static Func<IEnumerator> LaunchOverride;

        public static void NoteLevelWon()
        {
            if (GameSession.Progress != null && GameSession.Progress.ReviewDue(DateTime.UtcNow)) Pending = true;
        }

        /// <summary>An interstitial was shown on this exit: do not stack the review card on top of it.</summary>
        public static void NoteAdShown() { Pending = false; }

        public static void Reset() { Pending = false; LaunchOverride = null; }

        /// <summary>Waits a moment on the menu, then asks if still due and <paramref name="idle"/> says no pop-up is open (otherwise it waits).</summary>
        public static IEnumerator ShowWhenIdle(Func<bool> idle)
        {
            if (!Pending) yield break;
            yield return new WaitForSecondsRealtime(DelaySeconds);
            while (Pending && !idle()) yield return null;
            if (!Pending || GameSession.Progress == null || !GameSession.Progress.ReviewDue(DateTime.UtcNow)) { Pending = false; yield break; }
            Pending = false;
            GameSession.Progress.MarkReviewAsked(DateTime.UtcNow);
            IEnumerator launch = LaunchOverride != null ? LaunchOverride() : Launch();
            while (launch.MoveNext()) yield return launch.Current;
        }

        static IEnumerator Launch()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var manager = new ReviewManager();
            var request = manager.RequestReviewFlow();
            yield return request;
            if (request.Error != ReviewErrorCode.NoError) { Debug.Log("[Review] request failed: " + request.Error); yield break; }
            var flow = manager.LaunchReviewFlow(request.GetResult());
            yield return flow;
            if (flow.Error != ReviewErrorCode.NoError) Debug.Log("[Review] launch failed: " + flow.Error);
#else
            Debug.Log("[Review] the Google review card only exists on an Android device");
            yield break;
#endif
        }
    }
}
