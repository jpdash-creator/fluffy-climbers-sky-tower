using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace FluffyClimbers.Economy
{
    /// <summary>Outcome of buying a hero card in the Shop (Heroes section of the Character / Power-ups page).</summary>
    public enum HeroBuyResult
    {
        Ok,
        NotEnoughCoins,
        NotEnoughGems,
        /// <summary>No hero of that rarity exists in an open region (today Rare, Elite and Legendary). Nothing is charged.</summary>
        NoHeroes,
        /// <summary>The rarity is not sold, or the picked hero has no inventory row. Nothing is charged.</summary>
        Invalid
    }

    /// <summary>
    /// The Shop "Heroes" section (Bug List 4 E2, docs/26 section 8b). Pure rules, no Unity types. Five cards: Common, Uncommon, Rare, Elite (code tier Epic), Legendary (Common added 2026-11-13). Each card is sold for COINS or for GEMS, the player's choice (owner Final Bugs 3, 2026-11-28), and
    /// adds exactly ONE copy of a RANDOM hero of that rarity chosen among the heroes whose region is open (same open-region rule as the bundle card, <see cref="BundleCards"/>).
    /// A Common card is a region base hero (Momo for region 1, ...), drawn among the open regions like a Common chest card (<see cref="ChestRolls.Pool"/>). The pick is repeatable from the per-account seed and a counter, never from UnityEngine.Random.
    /// </summary>
    public static class HeroPurchase
    {
        public const string ContentName = "economy/hero_prices";

        sealed class PriceTable
        {
            public CharacterRarity[] Tiers;
            public int[] Coins, Gems;
        }

        static PriceTable LoadPrices()
        {
            JArray rows = ContentTable.Array(ContentName, ContentTable.Load(ContentName), "tiers", 1);
            var t = new PriceTable { Tiers = new CharacterRarity[rows.Count], Coins = new int[rows.Count], Gems = new int[rows.Count] };
            for (int i = 0; i < rows.Count; i++)
            {
                t.Tiers[i] = ContentTable.Enum<CharacterRarity>(ContentName, rows[i], "rarity");
                t.Coins[i] = ContentTable.Int(ContentName, rows[i], "coins");
                t.Gems[i] = ContentTable.Int(ContentName, rows[i], "gems");
                if (t.Coins[i] <= 0 || t.Gems[i] <= 0) throw new CatalogException(ContentName, "prices must be positive");
            }
            return t;
        }

        static readonly PriceTable prices = LoadPrices();

        /// <summary>The sold tiers, in card order: Common, Uncommon, Rare, Elite, Legendary (the shop grid shows them 2 per row, Common first). Read from Content/economy/hero_prices.json.</summary>
        public static readonly CharacterRarity[] Tiers = prices.Tiers;

        /// <summary>
        /// THE TWO PRICE TABLES, same order as <see cref="Tiers"/> (owner Final Bugs 3, 2026-11-28), from Content/economy/hero_prices.json. Coins (owner 2026-12-19, 1 gem = 50 coins): Common 20,000, Uncommon 60,000, Rare 180,000, Epic (Elite) 400,000 (x2, owner 2026-12-19),
        /// Legendary 1,000,000 (x2). Gems: 400 / 1,200 / 3,600 / 10,000 / 25,000 = coins / 50 for Common to Rare only; the gem prices are also the gem value of a card in the chest and
        /// bundle worth. The owner changes the numbers in the file only.
        /// </summary>
        public static readonly int[] CoinPrices = prices.Coins;
        public static readonly int[] GemPrices = prices.Gems;

        /// <summary>Coin price of a hero card of this rarity, 0 when the rarity is not sold.</summary>
        public static int CoinPrice(CharacterRarity rarity)
        {
            int i = System.Array.IndexOf(Tiers, rarity);
            return i >= 0 ? CoinPrices[i] : 0;
        }

        /// <summary>Gem price of a hero card of this rarity, 0 when the rarity is not sold.</summary>
        public static int GemPrice(CharacterRarity rarity)
        {
            int i = System.Array.IndexOf(Tiers, rarity);
            return i >= 0 ? GemPrices[i] : 0;
        }

        /// <summary>The rarity word the player sees ("Elite" for Epic).</summary>
        public static string RarityName(CharacterRarity rarity)
        {
            return BundleCards.RarityName(rarity);
        }

        /// <summary>
        /// The hero picked by a roll: uniform among the heroes of exactly this rarity in an open region (id order, so the list order of CharacterDefs never changes a pick).
        /// Null when none exists. Common = the region base hero of each open region.
        /// </summary>
        public static CharacterSpec Pick(CharacterRarity rarity, IList<CharacterSpec> all, System.Func<int, bool> regionOpen, ulong roll)
        {
            List<CharacterSpec> pool = ChestRolls.Pool(rarity, all, regionOpen);   // Common: base heroes of open regions; Uncommon and up: the bundle pool
            return pool.Count == 0 ? null : pool[(int)(roll % (ulong)pool.Count)];
        }

        /// <summary>The roll of buy number <paramref name="counter"/> of this rarity for an account seed. Pure and repeatable.</summary>
        public static ulong Roll(int seed, int counter, CharacterRarity rarity)
        {
            return SplitMix64.Mix(((ulong)(uint)seed << 32) ^ (ulong)(uint)counter ^ 0x4E40B0CA4DUL ^ ((ulong)(int)rarity * 0x9E37UL));
        }

        /// <summary>
        /// Short property lines of a tier for the "i" popup, read from <see cref="TierRules"/> (docs/34 section 2b): powers and cooldown, the stat bands of the rarity (HeroIndex),
        /// the run bonus ranges. Three lines (two for Common), empty list for an unknown tier.
        /// </summary>
        public static List<string> InfoLines(CharacterRarity rarity)
        {
            var lines = new List<string>(3);
            TierRule r = TierRules.RuleFor(rarity);
            if (r == null)
            {
                if (rarity == CharacterRarity.Common)   // sold since 2026-11-13: the base hero of a region, no tier rule
                {
                    lines.Add("The base hero of a region, no hero powers");
                    lines.Add("Standard Jump, Speed, Control and Wall Bounce");
                }
                return lines;
            }
            lines.Add(r.PowerCount == 0 ? "No hero power" : (r.PowerCount == 1 ? "1 hero power, rolled per card, free once per run" : r.PowerCount + " hero powers, rolled per card, free once per run (shared)"));
            lines.Add(TierRules.StatBandText(rarity) + "; each card rolls its own numbers");
            int slot = (int)rarity;   // owner 2026-11-13: milestone bonus on the first clear of levels 5/10/15/20/25 (CoinPayoutRules tables)
            lines.Add("Milestone bonus +" + FluffyClimbers.Simulation.CoinPayoutRules.HeroBonusCoins(slot) + " coins +" + FluffyClimbers.Simulation.CoinPayoutRules.HeroBonusGemsByRarity[System.Math.Min(slot, FluffyClimbers.Simulation.CoinPayoutRules.HeroBonusGemsByRarity.Length - 1)] + " gems");
            return lines;
        }
    }
}
