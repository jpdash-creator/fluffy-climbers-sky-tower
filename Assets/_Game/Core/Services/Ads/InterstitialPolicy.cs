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
    /// When an interstitial may be shown (owner 2026-11-17, Final Bugs 1 item 7; changed 2026-12-17: every Nth exit, no time gap, the count survives app restarts; N is
    /// <see cref="DefaultEveryNthExit"/> 3 since the ads review of 2026-12-19 (5 before) and comes from ads_config.json "interstitialEveryNthExit", clamped to 2..10).
    /// Every way out of a run is one EXIT EVENT and all of them share ONE counter: a PAUSED run (Retry, Shop or Home from the pause popup or the "Get ready" popup) as well as
    /// a game over (Retry, Shop, Home or Back) and the Results popup (Play again, Next, Home). On the Nth exit event an ad is DUE (<see cref="EveryN"/>, <see cref="OnExit"/>).
    /// A due ad needs ad consent and an ad already loaded (otherwise navigation goes on at once, the one-tap retry is never delayed, CUX-7); there is no minimum time between ads.
    /// A blocked ad is NOT thrown away: it stays pending and shows at the next exit where the guards allow it; only a shown ad (<see cref="MarkShown"/>) starts the count over.
    /// Remove Ads is handled by AdGate (it reports no ad ready). Pure C# with no Unity types: persistence goes through <see cref="IInterstitialCountStore"/>.
    /// </summary>
    public sealed class InterstitialPolicy
    {
        /// <summary>An ad is due on the Nth exit event since the last shown ad; this is the default N (ads_config.json may change it).</summary>
        public const int DefaultEveryNthExit = 3;
        /// <summary>Smallest and largest N the config may set (a value outside is clamped, 0 or missing = the default).</summary>
        public const int MinEveryNthExit = 2, MaxEveryNthExit = 10;

        /// <summary>The N to use for a configured value: 0 or less = the default, else clamped to 2..10.</summary>
        public static int ClampEveryN(int configured)
        {
            if (configured <= 0) return DefaultEveryNthExit;
            return configured < MinEveryNthExit ? MinEveryNthExit : configured > MaxEveryNthExit ? MaxEveryNthExit : configured;
        }
        /// <summary>Reasons of <see cref="LastSkipReason"/>.</summary>
        public const string SkipNoConsent = "no ad consent", SkipNotLoaded = "no ad loaded (or ads removed)";

        readonly IInterstitialCountStore store;

        /// <param name="store">Persists the count; null keeps it in memory only.</param>
        /// <param name="everyNth">An ad is due on every Nth exit (clamped by <see cref="ClampEveryN"/>).</param>
        public InterstitialPolicy(IInterstitialCountStore store = null, int everyNth = DefaultEveryNthExit)
        {
            this.store = store;
            EveryN = ClampEveryN(everyNth);
            if (store == null) return;
            int saved = store.Load();
            Exits = saved < 0 ? 0 : saved > EveryN ? EveryN : saved;
        }

        /// <summary>The N of this policy: an ad is due on the Nth exit event since the last shown ad.</summary>
        public int EveryN { get; private set; }
        /// <summary>Exit events counted since the last SHOWN interstitial (stays at <see cref="EveryN"/> while an ad is pending).</summary>
        public int Exits { get; private set; }
        /// <summary>An ad is due and has not been shown yet.</summary>
        public bool Pending { get { return Exits >= EveryN; } }
        /// <summary>
        /// The NEXT exit event makes an ad due (or one is already pending): the moment to start loading the interstitial. The game never loads it earlier, so an ad that would not be shown
        /// is not requested (ads review 2026-12-19: show rate was 13 percent because every app start requested one).
        /// </summary>
        public bool NearDue { get { return Exits >= EveryN - 1; } }
        /// <summary>Why the last <see cref="OnExit"/> did not show a DUE ad; null when it allows one or none was due (for the debug log).</summary>
        public string LastSkipReason { get; private set; }

        /// <summary>An exit event. Counts it and returns true when the interstitial should be shown now (the caller reports a shown ad with <see cref="MarkShown"/>).</summary>
        public bool OnExit(bool consent, bool adReady)
        {
            LastSkipReason = null;
            if (Exits < EveryN) Set(Exits + 1);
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
