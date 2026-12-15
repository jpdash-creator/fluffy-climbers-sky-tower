using System.Collections.Generic;
using System.Globalization;

namespace FluffyClimbers.Monetization
{
    public enum ProductKind
    {
        Consumable,
        NonConsumable,
        Subscription
    }

    /// <summary>
    /// One real-money product. Id is the store product id (Google Play Console "Product ID", later App Store Connect "Product ID");
    /// it is permanent: never rename or reuse one. Prices are the USD list prices the UI shows today.
    /// </summary>
    public sealed class ProductDef
    {
        public readonly string Id;
        public readonly ProductKind Kind;
        public readonly string DisplayName;
        public readonly double PriceUsd;
        /// <summary>Launch-promo USD price (0 = none). Sold as a SEPARATE store product (PromoId), because a store product has one price.</summary>
        public readonly double PromoPriceUsd;
        /// <summary>Gems paid on purchase (the first-purchase double is added by the game, not the store).</summary>
        public readonly int Gems;
        public readonly int Coins;
        /// <summary>Subscriptions: days per period (7 or 30). 0 otherwise.</summary>
        public readonly int PeriodDays;
        /// <summary>False for planned products that must NOT be created in the store yet.</summary>
        public readonly bool Live;
        public readonly string Contents;

        public ProductDef(string id, ProductKind kind, string name, double usd, double promoUsd, int gems, int coins, int periodDays, bool live, string contents)
        {
            Id = id; Kind = kind; DisplayName = name; PriceUsd = usd; PromoPriceUsd = promoUsd; Gems = gems; Coins = coins;
            PeriodDays = periodDays; Live = live; Contents = contents;
        }

        /// <summary>Store id of the launch-promo variant (Id + "_launch"), or null when there is no promo price.</summary>
        public string PromoId { get { return PromoPriceUsd > 0.0 ? Id + "_launch" : null; } }
    }

    /// <summary>One gem pack of the store: permanent store id, gems, list and launch-promo USD price.</summary>
    public sealed class GemPackPrice
    {
        public readonly string Id;
        public readonly int Gems;
        public readonly double Usd;
        public readonly double PromoUsd;
        public GemPackPrice(string id, int gems, double usd, double promoUsd) { Id = id; Gems = gems; Usd = usd; PromoUsd = promoUsd; }
    }

    /// <summary>
    /// THE central list of every real-money product (docs/33-ids-ads-payments.md). Id format:
    /// com.jdlabs.fluffyclimbers.CATEGORY.NAME in lowercase letters, digits and underscores (valid for Google Play and App Store).
    /// Only gem packs and the two subscriptions are sold for money today (chests, bundles, coin packs and power-ups cost gems).
    /// Keep the prices identical to ShopCatalog.BuiltInGemPacks and SubscriptionCatalog.BuiltIn (a unit test checks it).
    /// </summary>
    public static class ProductCatalog
    {
        public const string Prefix = "com.jdlabs.fluffyclimbers.";

        public const string Gems50 = Prefix + "gems.pack_50";
        public const string Gems100 = Prefix + "gems.pack_100";
        public const string Gems200 = Prefix + "gems.pack_200";
        public const string Gems500 = Prefix + "gems.pack_500";
        public const string Gems1000 = Prefix + "gems.pack_1000";
        public const string Gems2000 = Prefix + "gems.pack_2000";
        public const string Gems5000 = Prefix + "gems.pack_5000";
        public const string Gems10000 = Prefix + "gems.pack_10000";
        public const string Gems15000 = Prefix + "gems.pack_15000";
        public const string SubWeekly = Prefix + "sub.weekly";
        public const string SubMonthly = Prefix + "sub.monthly";
        // Play limits a subscription id to 40 characters, so these two are shortened ("sub.weekly_plus" was 41). The plan ids in the save are unchanged.
        public const string SubWeeklyPlus = Prefix + "sub.weekly_p";
        public const string SubMonthlyPremium = Prefix + "sub.monthly_p";
        /// <summary>One-time NON-CONSUMABLE "Remove Ads" (owner 2026-11-17, $2.99): no interstitials, and every rewarded ad placement pays its reward at once. Kept in the save as SaveData.AdsRemoved.</summary>
        public const string AdsRemove = Prefix + "ads.remove";
        /// <summary>Planned (doc 22 point 7: $0.99 = 100 gems + 2,000 coins). Not live: do not create it in the store yet.</summary>
        public const string StarterPack = Prefix + "bundle.starter";

        /// <summary>
        /// THE ONE TABLE of the gem packs sold for money (store id, gems, list price and launch-promo price in USD, owner docs/22 4.1). The shop catalog (<c>ShopCatalog.BuiltInGemPacks</c>) and the
        /// gem product rows below are both built from it, so a price is written once. The ids are permanent: the constants above are the ids, never computed.
        /// </summary>
        public static readonly IReadOnlyList<GemPackPrice> GemPacks = new GemPackPrice[]
        {
            new GemPackPrice(Gems50, 50, 0.79, 0.49),
            new GemPackPrice(Gems100, 100, 1.49, 0.79),
            new GemPackPrice(Gems200, 200, 2.49, 1.29),
            new GemPackPrice(Gems500, 500, 5.99, 2.99),
            new GemPackPrice(Gems1000, 1000, 10.99, 5.49),
            new GemPackPrice(Gems2000, 2000, 20.99, 10.49),
            new GemPackPrice(Gems5000, 5000, 49.99, 24.99),
            new GemPackPrice(Gems10000, 10000, 89.99, 44.99),
            new GemPackPrice(Gems15000, 15000, 119.99, 59.99),
        };

        static ProductDef Gem(GemPackPrice p)
        {
            return new ProductDef(p.Id, ProductKind.Consumable, p.Gems.ToString("N0", CultureInfo.InvariantCulture) + " Gems", p.Usd, p.PromoUsd, p.Gems, 0, 0, true,
                p.Gems.ToString(CultureInfo.InvariantCulture) + " gems");
        }

        static IReadOnlyList<ProductDef> BuildAll()
        {
            var list = new List<ProductDef>();
            foreach (GemPackPrice p in GemPacks) list.Add(Gem(p));
            list.AddRange(new ProductDef[]
            {
            // subscription list prices of Final Change 1 (owner 2026-11-22; before 1.49 / 2.99 / 4.99 / 9.99). The ids are unchanged; the real prices are set in the Play Console.
            new ProductDef(SubWeekly, ProductKind.Subscription, "Weekly Starter", 1.99, 0.0, 100, 0, 7, true,
                "100 gems now, then each day 15 gems + 600 coins for 7 days, a power-up on claim 4"),
            new ProductDef(SubWeeklyPlus, ProductKind.Subscription, "Weekly Plus", 4.99, 0.0, 250, 0, 7, true,
                "250 gems now, then each day 20 gems + 1,000 coins for 7 days, a power-up every 2nd claim, an Iron chest on claim 1"),
            new ProductDef(SubMonthly, ProductKind.Subscription, "Monthly Standard", 6.99, 0.0, 200, 0, 30, true,
                "200 gems now, then each day 15 gems + 600 coins for 30 days, a power-up every 5th claim"),
            new ProductDef(SubMonthlyPremium, ProductKind.Subscription, "Monthly Premium", 14.99, 0.0, 300, 0, 30, true,
                "300 gems now, then each day 20 gems + 1,000 coins for 30 days, a power-up every 5th claim, a Gold chest on claims 1 and 16"),
            new ProductDef(AdsRemove, ProductKind.NonConsumable, "Remove Ads", 2.99, 0.0, 0, 0, 0, true,
                "No more ads: no interstitials, and every ad reward is given at once (one-time purchase)"),
            new ProductDef(StarterPack, ProductKind.Consumable, "Starter Pack", 0.99, 0.0, 100, 2000, 0, false,
                "100 gems + 2,000 coins (planned, once per account)"),
            });
            return list;
        }

        public static readonly IReadOnlyList<ProductDef> All = BuildAll();

        public static ProductDef Get(string id)
        {
            if (id == null) return null;
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>The gem-pack product with exactly this many gems, or null.</summary>
        public static ProductDef ForGemPack(int gems)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].Kind == ProductKind.Consumable && All[i].Coins == 0 && All[i].Gems == gems) return All[i];
            return null;
        }

        /// <summary>Product id of a subscription plan id ("weekly", "weekly_plus", "monthly", "monthly_premium"), or null.</summary>
        public static string ForSubscription(string planId)
        {
            switch (planId)
            {
                case "weekly": return SubWeekly;
                case "weekly_plus": return SubWeeklyPlus;
                case "monthly": return SubMonthly;
                case "monthly_premium": return SubMonthlyPremium;
                default: return null;
            }
        }
    }
}
