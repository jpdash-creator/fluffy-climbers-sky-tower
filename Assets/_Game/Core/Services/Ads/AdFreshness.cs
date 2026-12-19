namespace FluffyClimbers.Monetization
{
    /// <summary>
    /// When a loaded ad must be thrown away and loaded again. Google expires a loaded rewarded or interstitial ad after one hour; before the ads review of 2026-12-19 an expired ad
    /// stayed in its slot, answered "not ready" for ever and was never replaced until the app restarted. Pure rule, no Unity types.
    /// </summary>
    public static class AdFreshness
    {
        /// <summary>An ad older than this many seconds is treated as expired (Google's limit is 3600; five minutes of margin so an ad never expires while the player is tapping it).</summary>
        public const double MaxAgeSeconds = 3300.0;

        /// <summary>True while a loaded ad may still be shown: the SDK says it can show and it is younger than <see cref="MaxAgeSeconds"/>.</summary>
        public static bool IsFresh(bool sdkCanShow, double ageSeconds)
        {
            return sdkCanShow && ageSeconds >= 0.0 && ageSeconds < MaxAgeSeconds;
        }
    }
}
