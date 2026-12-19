namespace FluffyClimbers.Economy
{
    /// <summary>
    /// The free gems of the Shop's "Watch an ad" card (ads review 2026-12-19, placement shop_free_gems). Pure numbers in one place so the owner can retune them without touching the screen:
    /// <see cref="GemsPerAd"/> gems per ad, at most <see cref="DailyCap"/> ads per local reward day (the same day as the Daily rewards). The claims are stored in today's claimed list under
    /// <see cref="ClaimId"/>, so a new day opens them again and no save field is added. Free gems are NOT bought, so they never enter the purchase ledger.
    /// Value check: one gem costs about $0.016 in the smallest gem pack and one rewarded ad earns about $0.005, so every gem given here is paid for by less than the pack price;
    /// keep the amount small (see Planning/ADS-REVIEW-2026-12-19.md).
    /// </summary>
    public static class ShopAdRewards
    {
        public const int GemsPerAd = 2;
        public const int DailyCap = 3;
        public const string ClaimIdPrefix = "ad_shop_gems_";

        /// <summary>The claimed-list id of the n-th ad of the day (1 to <see cref="DailyCap"/>).</summary>
        public static string ClaimId(int n) { return ClaimIdPrefix + n; }
    }
}
