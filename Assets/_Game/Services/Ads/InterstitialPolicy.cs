namespace FluffyClimbers.Monetization
{
    /// <summary>
    /// When an interstitial may be shown (owner 2026-11-17, Final Bugs 1 item 7, changed 2026-11-28). Every way out of a run is one EXIT EVENT and all of them share ONE counter:
    /// a PAUSED run (Restart, Shop or Home from the pause popup or the "Get ready" pause popup) as well as a FAILED or finished one (Retry, Shop, Home or X on a failed popup,
    /// Endless or Time Attack game over; Play again, Next or Home on the Results popup). Every 2nd exit event is a candidate (<see cref="EveryNthExit"/>, <see cref="OnExit"/>).
    /// Guards on a candidate: ad consent given, an ad already loaded (otherwise navigation goes on at once, the one-tap retry is never delayed, CUX-7), and at least
    /// <see cref="MinSecondsBetween"/> (120 s) since the previous interstitial CLOSED. A blocked candidate still starts the count over. Remove Ads is handled by AdGate
    /// (it reports no ad ready). Pure C# with no Unity types: the caller passes the clock, so EditMode tests drive it directly. State lives in memory only (resets on every app start).
    /// </summary>
    public sealed class InterstitialPolicy
    {
        /// <summary>Every 2nd exit event is a candidate.</summary>
        public const int EveryNthExit = 2;
        /// <summary>Kept for old callers: a restart counts like any exit event.</summary>
        public const int EveryNthRestart = EveryNthExit;
        public const float MinSecondsBetween = 120f;

        /// <summary>One policy for the whole app session (RunController uses it).</summary>
        public static readonly InterstitialPolicy Shared = new InterstitialPolicy();

        bool shownBefore;
        float lastShownAt;

        /// <summary>Exit events (paused, failed or finished) counted since the last candidate (0 or 1).</summary>
        public int Restarts { get; private set; }

        /// <summary>Pure rule: true when at least <see cref="MinSecondsBetween"/> passed since the last interstitial closed (or none was shown yet).</summary>
        public static bool IntervalPassed(bool shownBefore, float lastShownAt, float now)
        {
            return !shownBefore || now - lastShownAt >= MinSecondsBetween;
        }

        /// <summary>
        /// An exit event (leaving a paused run, or Retry, Shop, Home or X on a failed popup, game over, Results actions). Counts it; on every 2nd one this is a candidate and the counter
        /// starts over (shown or not, so the rhythm stays 2, 4, 6 and a blocked candidate is not made up later). Returns true when the interstitial should be shown now.
        /// </summary>
        public bool OnExit(float now, bool consent, bool adReady)
        {
            Restarts++;
            if (Restarts < EveryNthExit) return false;
            Restarts = 0;
            return consent && adReady && IntervalPassed(shownBefore, lastShownAt, now);
        }

        /// <summary>Same as <see cref="OnExit"/> (a restart or a "play again" is an exit event).</summary>
        public bool OnRestart(float now, bool consent, bool adReady) { return OnExit(now, consent, adReady); }

        /// <summary>The interstitial was shown and closed at this time (starts the 120 s pause).</summary>
        public void MarkShown(float now) { shownBefore = true; lastShownAt = now; }

        public void Reset() { Restarts = 0; shownBefore = false; lastShownAt = 0f; }
    }
}
