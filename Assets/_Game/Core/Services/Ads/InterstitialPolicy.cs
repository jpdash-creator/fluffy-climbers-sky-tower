namespace FluffyClimbers.Monetization
{
    /// <summary>
    /// When an interstitial may be shown (owner 2026-11-17, Final Bugs 1 item 7, changed 2026-11-30). Every way out of a run is one EXIT EVENT and all of them share ONE counter:
    /// a PAUSED run (Retry, Shop or Home from the pause popup or the "Get ready" popup) as well as a game over (Retry, Shop, Home or Back) and the Results popup (Play again,
    /// Next, Home). From every 2nd exit event an ad is DUE (<see cref="EveryNthExit"/>, <see cref="OnExit"/>). A due ad needs ad consent, an ad already loaded (otherwise
    /// navigation goes on at once, the one-tap retry is never delayed, CUX-7) and at least <see cref="MinSecondsBetween"/> (60 s) since the previous interstitial CLOSED.
    /// A blocked ad is NOT thrown away: it stays pending and shows at the next exit where all guards allow it; only a shown ad (<see cref="MarkShown"/>) starts the count over.
    /// Remove Ads is handled by AdGate (it reports no ad ready). Pure C# with no Unity types: the caller passes the clock, so EditMode tests drive it directly.
    /// State lives in memory only (resets on every app start).
    /// </summary>
    public sealed class InterstitialPolicy
    {
        /// <summary>An ad is due from every 2nd exit event.</summary>
        public const int EveryNthExit = 2;
        /// <summary>Kept for old callers: a restart counts like any exit event.</summary>
        public const int EveryNthRestart = EveryNthExit;
        public const float MinSecondsBetween = 60f;
        /// <summary>Reasons of <see cref="LastSkipReason"/>.</summary>
        public const string SkipNoConsent = "no ad consent", SkipNotLoaded = "no ad loaded (or ads removed)", SkipTooSoon = "less than 60 s since the last ad";

        /// <summary>One policy for the whole app session (RunController uses it).</summary>
        public static readonly InterstitialPolicy Shared = new InterstitialPolicy();

        bool shownBefore;
        float lastShownAt;

        /// <summary>Exit events counted since the last SHOWN interstitial (at the due number or above while an ad is pending).</summary>
        public int Restarts { get; private set; }
        /// <summary>An ad is due and has not been shown yet.</summary>
        public bool Pending { get { return Restarts >= EveryNthExit; } }
        /// <summary>Why the last <see cref="OnExit"/> did not show a DUE ad; null when it allows one or none was due (for the debug log).</summary>
        public string LastSkipReason { get; private set; }

        /// <summary>Pure rule: true when at least <see cref="MinSecondsBetween"/> passed since the last interstitial closed (or none was shown yet).</summary>
        public static bool IntervalPassed(bool shownBefore, float lastShownAt, float now)
        {
            return !shownBefore || now - lastShownAt >= MinSecondsBetween;
        }

        /// <summary>An exit event. Counts it and returns true when the interstitial should be shown now (the caller reports a shown ad with <see cref="MarkShown"/>).</summary>
        public bool OnExit(float now, bool consent, bool adReady)
        {
            LastSkipReason = null;
            if (Restarts < int.MaxValue) Restarts++;
            if (!Pending) return false;
            if (!consent) LastSkipReason = SkipNoConsent;
            else if (!adReady) LastSkipReason = SkipNotLoaded;
            else if (!IntervalPassed(shownBefore, lastShownAt, now)) LastSkipReason = SkipTooSoon;
            return LastSkipReason == null;
        }

        /// <summary>Same as <see cref="OnExit"/> (a restart or a "play again" is an exit event).</summary>
        public bool OnRestart(float now, bool consent, bool adReady) { return OnExit(now, consent, adReady); }

        /// <summary>The interstitial was shown and closed at this time: the count starts over and the 60 s pause begins.</summary>
        public void MarkShown(float now) { shownBefore = true; lastShownAt = now; Restarts = 0; }

        public void Reset() { Restarts = 0; shownBefore = false; lastShownAt = 0f; LastSkipReason = null; }
    }
}
