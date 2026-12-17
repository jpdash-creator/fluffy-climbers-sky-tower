namespace FluffyClimbers.Monetization
{
    /// <summary>Where <see cref="InterstitialPolicy"/> keeps its exit count between app starts. The game supplies a device-local implementation; tests supply a fake.</summary>
    public interface IInterstitialCountStore
    {
        int Load();
        /// <summary>Must be durable when it returns: the app may be killed right after.</summary>
        void Save(int count);
    }

    /// <summary>
    /// When an interstitial may be shown (owner 2026-11-17, Final Bugs 1 item 7; changed 2026-12-17: every 5th exit, no time gap, the count survives app restarts).
    /// Every way out of a run is one EXIT EVENT and all of them share ONE counter: a PAUSED run (Retry, Shop or Home from the pause popup or the "Get ready" popup) as well as
    /// a game over (Retry, Shop, Home or Back) and the Results popup (Play again, Next, Home). On the 5th exit event an ad is DUE (<see cref="EveryNthExit"/>, <see cref="OnExit"/>).
    /// A due ad needs ad consent and an ad already loaded (otherwise navigation goes on at once, the one-tap retry is never delayed, CUX-7); there is no minimum time between ads.
    /// A blocked ad is NOT thrown away: it stays pending and shows at the next exit where the guards allow it; only a shown ad (<see cref="MarkShown"/>) starts the count over.
    /// Remove Ads is handled by AdGate (it reports no ad ready). Pure C# with no Unity types: persistence goes through <see cref="IInterstitialCountStore"/>.
    /// </summary>
    public sealed class InterstitialPolicy
    {
        /// <summary>An ad is due on the 5th exit event since the last shown ad.</summary>
        public const int EveryNthExit = 5;
        /// <summary>Reasons of <see cref="LastSkipReason"/>.</summary>
        public const string SkipNoConsent = "no ad consent", SkipNotLoaded = "no ad loaded (or ads removed)";

        readonly IInterstitialCountStore store;

        /// <param name="store">Persists the count; null keeps it in memory only.</param>
        public InterstitialPolicy(IInterstitialCountStore store = null)
        {
            this.store = store;
            if (store == null) return;
            int saved = store.Load();
            Exits = saved < 0 ? 0 : saved > EveryNthExit ? EveryNthExit : saved;
        }

        /// <summary>Exit events counted since the last SHOWN interstitial (stays at <see cref="EveryNthExit"/> while an ad is pending).</summary>
        public int Exits { get; private set; }
        /// <summary>An ad is due and has not been shown yet.</summary>
        public bool Pending { get { return Exits >= EveryNthExit; } }
        /// <summary>Why the last <see cref="OnExit"/> did not show a DUE ad; null when it allows one or none was due (for the debug log).</summary>
        public string LastSkipReason { get; private set; }

        /// <summary>An exit event. Counts it and returns true when the interstitial should be shown now (the caller reports a shown ad with <see cref="MarkShown"/>).</summary>
        public bool OnExit(bool consent, bool adReady)
        {
            LastSkipReason = null;
            if (Exits < EveryNthExit) Set(Exits + 1);
            if (!Pending) return false;
            if (!consent) LastSkipReason = SkipNoConsent;
            else if (!adReady) LastSkipReason = SkipNotLoaded;
            return LastSkipReason == null;
        }

        /// <summary>The interstitial was shown and closed: the count starts over.</summary>
        public void MarkShown() { Set(0); }

        public void Reset() { Set(0); LastSkipReason = null; }

        void Set(int count)
        {
            Exits = count;
            if (store != null) store.Save(count);
        }
    }
}
