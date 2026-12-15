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
}
