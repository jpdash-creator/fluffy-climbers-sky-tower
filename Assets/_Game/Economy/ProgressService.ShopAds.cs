namespace FluffyClimbers.Economy
{
    /// <summary>Free gems for a rewarded ad on the Daily tab of Rewards (card next to Free power-up) and the Home shortcut (ShopAdRewards). Granted here after the ad service reported the reward, saved at once (same trust model as the daily ad power-up).</summary>
    public sealed partial class ProgressService
    {
        /// <summary>How many shop gem ads were claimed today (same local reward day as the Daily rewards).</summary>
        public int ShopAdGemsClaimedToday
        {
            get
            {
                RolloverRewards();
                int n = 0;
                for (int i = 1; i <= ShopAdRewards.DailyCap; i++)
                    if (Rw.Day.Claimed.Contains(ShopAdRewards.ClaimId(i))) n++;
                return n;
            }
        }

        /// <summary>Shop gem ads still open today (0 when the daily cap is reached).</summary>
        public int ShopAdGemsLeftToday { get { return ShopAdRewards.DailyCap - ShopAdGemsClaimedToday; } }

        /// <summary>The ad was watched: adds <see cref="ShopAdRewards.GemsPerAd"/> gems and records the claim. Returns the gems added, 0 when today's cap was already reached. Saved at once.</summary>
        public int ClaimShopAdGems()
        {
            int claimed = ShopAdGemsClaimedToday;   // also rolls the reward day over
            if (claimed >= ShopAdRewards.DailyCap) return 0;
            Rw.Day.Claimed.Add(ShopAdRewards.ClaimId(claimed + 1));
            Data.Gems = SaturatingAdd(Data.Gems, ShopAdRewards.GemsPerAd);
            Commit();
            return ShopAdRewards.GemsPerAd;
        }
    }
}
