using System.Collections.Generic;

namespace FluffyClimbers.Economy
{
    /// <summary>Buying one hero card for coins or gems in the Shop (Bug List 4 E2; rules in <see cref="HeroPurchase"/>).</summary>
    public sealed partial class ProgressService
    {
        /// <summary>The heroes of exactly this rarity that a buy can give right now (open regions only). Count 0 means "No heroes yet".</summary>
        public List<CharacterSpec> HeroBuyPool(CharacterRarity rarity)
        {
            return ChestRolls.Pool(rarity, CharacterDefs.All, IsBundleRegionOpen);   // Common = region base heroes
        }

        /// <summary>
        /// Buys one random hero of <paramref name="rarity"/> from the open regions, paid in <paramref name="currency"/>. Order of checks, none of which touches the save: rarity sold,
        /// a hero exists, enough of that currency. Then it is paid and exactly one copy is added (AddCopies); that one save holds both. <paramref name="hero"/> is the hero received (null unless Ok).
        /// </summary>
        public HeroBuyResult TryBuyHero(CharacterRarity rarity, PowerUpCurrency currency, out CharacterSpec hero)
        {
            hero = null;
            bool coins = currency == PowerUpCurrency.Coins;
            int price = coins ? HeroPurchase.CoinPrice(rarity) : HeroPurchase.GemPrice(rarity);
            if (price <= 0 || (!coins && currency != PowerUpCurrency.Gems)) return HeroBuyResult.Invalid;
            if (HeroBuyPool(rarity).Count == 0) return HeroBuyResult.NoHeroes;   // nothing charged, nothing counted
            if (coins && Data.Coins < price) return HeroBuyResult.NotEnoughCoins;
            if (!coins && Data.Gems < price) return HeroBuyResult.NotEnoughGems;
            BundleSaveData b = BundleState;
            EnsureBundleSeed(b);
            CharacterSpec pick = HeroPurchase.Pick(rarity, CharacterDefs.All, IsBundleRegionOpen, HeroPurchase.Roll(b.Seed, b.HeroBuys, rarity));
            if (pick == null || !CharacterInventory.Exists(pick.Id)) return HeroBuyResult.Invalid;
            if (coins) Data.Coins -= price;
            else Data.Gems -= price;
            b.HeroBuys++;
            AddBoughtCopy(pick.Id);   // saves once: the payment, the counter, the copy and its purchase ledger entry (Reset progress keeps it)
            hero = pick;
            return HeroBuyResult.Ok;
        }
    }
}
