using System.Collections.Generic;
using System.Globalization;
using FluffyClimbers.Content;
using FluffyClimbers.Monetization;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// The shop's gem and coin packs (docs/14-shop-requirements.md). Loaded from the content manifest (Content/economy/gem_packs.json and
    /// coin_packs.json); a manifest built before the shop existed falls back to the built-in copy of the owner's tables below,
    /// which a unit test keeps identical to the JSON files.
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

        // Owner table, docs/22 4.1: the gems and the USD list and launch-promo prices are the store's own table (ProductCatalog.GemPacks, written once); only the INR list price and the badge live here, in the same order.
        static readonly int[] GemInr = { 75, 142, 237, 569, 1044, 1994, 4749, 8549, 11399 };
        static readonly string[] GemBadges = { "", "popular", "", "", "best_value", "", "", "", "" };

        // Owner table, docs/22 4.2: coins, price in gems at list, price in gems with the promo (placeholder while the promo is off).
        static readonly int[][] CoinRows =
        {
            new[] { 1000, 50, 25 }, new[] { 2000, 100, 50 }, new[] { 5000, 250, 125 }, new[] { 10000, 500, 250 },
            new[] { 20000, 900, 450 }, new[] { 50000, 2200, 1100 }, new[] { 100000, 4000, 2000 },
        };

        public static List<GemPackDef> BuiltInGemPacks()
        {
            var list = new List<GemPackDef>(ProductCatalog.GemPacks.Count);
            for (int i = 0; i < ProductCatalog.GemPacks.Count; i++)
            {
                GemPackPrice p = ProductCatalog.GemPacks[i];
                list.Add(new GemPackDef
                {
                    Id = "gempack_" + p.Gems, Gems = p.Gems, UsdList = p.Usd, UsdPromo = p.PromoUsd, InrList = GemInr[i],
                    FirstPurchaseDouble = p.Gems <= FirstPurchaseMaxGems, Sku = p.Id, Badge = GemBadges[i]
                });
            }
            return list;
        }

        public static List<CoinPackDef> BuiltInCoinPacks()
        {
            var list = new List<CoinPackDef>(CoinRows.Length);
            foreach (int[] r in CoinRows)
                list.Add(new CoinPackDef { Id = "coinpack_" + r[0], Coins = r[0], GemsList = r[1], GemsPromo = r[2] });
            return list;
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
