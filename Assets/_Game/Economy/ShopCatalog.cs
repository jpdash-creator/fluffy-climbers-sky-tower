using System.Collections.Generic;
using System.Globalization;
using FluffyClimbers.Content;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// The shop's gem and coin packs (docs/14-shop-requirements.md). Loaded from the content manifest (Content/economy/gem_packs.json and
    /// coin_packs.json); a manifest built before the shop existed falls back to the Resources copy of the same files (ECO-2c).
    /// </summary>
    public sealed class ShopCatalog
    {
        public IReadOnlyList<GemPackDef> GemPacks { get; private set; }
        public IReadOnlyList<CoinPackDef> CoinPacks { get; private set; }

        public ShopCatalog(IReadOnlyList<GemPackDef> gemPacks, IReadOnlyList<CoinPackDef> coinPacks)
        {
            GemPacks = gemPacks;
            CoinPacks = coinPacks;
        }

        /// <summary>Uses the repository's packs when they are in the docs/14 format, the built-in tables otherwise.</summary>
        public static ShopCatalog FromRepository(ContentRepository repo)
        {
            IReadOnlyList<GemPackDef> gems = repo != null ? repo.GemPacks : null;
            IReadOnlyList<CoinPackDef> coins = repo != null ? repo.CoinPacks : null;
            bool gemsOk = gems != null && gems.Count > 0;
            if (gemsOk) foreach (GemPackDef g in gems) if (g.UsdList <= 0.0 || g.UsdPromo <= 0.0 || g.InrList <= 0) { gemsOk = false; break; }
            bool coinsOk = coins != null && coins.Count > 0;
            return new ShopCatalog(gemsOk ? gems : BuiltInGemPacks(), coinsOk ? coins : BuiltInCoinPacks());
        }

        public static ShopCatalog BuiltIn()
        {
            return new ShopCatalog(BuiltInGemPacks(), BuiltInCoinPacks());
        }

        /// <summary>The once-only first-purchase double applies to packs of up to this many gems (docs/22 4.1: packs 50 to 1,000).</summary>
        public const int FirstPurchaseMaxGems = 1000;

        public const string GemPacksContent = "economy/gem_packs", CoinPacksContent = "economy/coin_packs";

        // The owner tables (docs/22 4.1 gem packs, 4.2 coin packs) are Content/economy/gem_packs.json and coin_packs.json (ECO-2c: the C# copies are gone). The repository's manifest holds the same files;
        // the Resources copy is the fallback of a manifest built before the shop existed. ProductCatalog.GemPacks (the store's own table) must carry the same gems and USD prices (ShopEconomyTests).

        static string GemPackError(GemPackDef g) { return g.Gems <= 0 || g.UsdList <= 0.0 || g.UsdPromo <= 0.0 || g.InrList <= 0 ? "pack numbers must be positive" : null; }
        static string CoinPackError(CoinPackDef c) { return c.Coins <= 0 || c.GemsList <= 0 || c.GemsPromo <= 0 ? "pack numbers must be positive" : null; }

        /// <summary>The gem packs of the content file, fresh objects on every call.</summary>
        public static List<GemPackDef> BuiltInGemPacks()
        {
            Catalog<GemPackDef> c = Catalog<GemPackDef>.FromJson(GemPacksContent, ContentTexts.Get(GemPacksContent), t => t.ToObject<GemPackDef>(), g => g.Id, g => g.Gems, GemPackError);
            return new List<GemPackDef>(c.All);
        }

        /// <summary>The coin packs of the content file, fresh objects on every call.</summary>
        public static List<CoinPackDef> BuiltInCoinPacks()
        {
            Catalog<CoinPackDef> c = Catalog<CoinPackDef>.FromJson(CoinPacksContent, ContentTexts.Get(CoinPacksContent), t => t.ToObject<CoinPackDef>(), p => p.Id, p => p.Coins, CoinPackError);
            return new List<CoinPackDef>(c.All);
        }

        /// <summary>
        /// Index of the smallest gem pack that covers <paramref name="shortfall"/> gems (first-purchase bonus not counted), or the largest
        /// pack when none does; -1 when there are no packs. Used by the "Get gems" link on coin packs the player cannot afford yet.
        /// </summary>
        public int SmallestGemPackCovering(int shortfall)
        {
            int best = -1;
            for (int i = 0; i < GemPacks.Count; i++)
            {
                if (GemPacks[i].Gems >= shortfall && (best < 0 || GemPacks[i].Gems < GemPacks[best].Gems)) best = i;
            }
            if (best >= 0) return best;
            for (int i = 0; i < GemPacks.Count; i++) if (best < 0 || GemPacks[i].Gems > GemPacks[best].Gems) best = i;
            return best;
        }

        /// <summary>Price shown as "$0.99" (invariant culture; the store's localised price replaces it once real billing exists).</summary>
        public static string FormatUsd(double usd)
        {
            return "$" + usd.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>Real-money price of a gem pack: the promo price while the launch promotion is on, the list price otherwise.</summary>
        public static double GemPackUsd(GemPackDef pack, bool promo)
        {
            return promo ? pack.UsdPromo : pack.UsdList;
        }

        /// <summary>Gem price of a coin pack: the promo price while the launch promotion is on, the list price otherwise.</summary>
        public static int CoinPackGems(CoinPackDef pack, bool promo)
        {
            return promo ? pack.GemsPromo : pack.GemsList;
        }
    }
}
