using FluffyClimbers.Economy;
using FluffyClimbers.Monetization;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The "Free gems" rewarded ad (placement shop_free_gems, kept as the config key). Owner 2026-12-20: it lives on the Daily tab of Rewards next to the Free power-up card, and Home has a
    /// "Free gems" shortcut to it; the Shop no longer has it. One place for "is it offered" and "is anything left today" so Home and Rewards always agree.
    /// Amounts and the daily cap are in <see cref="ShopAdRewards"/>; the claim is <see cref="ProgressService.ClaimShopAdGems"/>.
    /// </summary>
    public static class FreeGemsAd
    {
        /// <summary>True when the ad can be offered: an ad unit is set for the placement (a release build with the placeholder id shows nothing), or Remove Ads is owned (the reward is then given without an ad).</summary>
        public static bool Offered { get { return AdGate.Removed || AdsConfig.RewardedUnitId(AdPlacements.ShopFreeGems) != null; } }

        /// <summary>True when the card or the Home button should show: offered and at least one ad is left today.</summary>
        public static bool Available(ProgressService progress) { return progress != null && Offered && progress.ShopAdGemsLeftToday > 0; }
    }
}
