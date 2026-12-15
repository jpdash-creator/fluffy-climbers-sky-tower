using System.Collections.Generic;
using FluffyClimbers.Simulation;
using Newtonsoft.Json.Linq;

namespace FluffyClimbers.Economy
{
    /// <summary>One sellable power-up (docs/15 section 3.2, Content/economy/powerups.json). Effect numbers live in SimConfig.</summary>
    public sealed class PowerUpDef
    {
        public string Id;
        public PowerUp Type;
        public int Order;
        public string Name;
        public string Description;
        /// <summary>"button" or "auto".</summary>
        public string Trigger;
        public int DurationSec;
        public int Uses;
        public int CoinPrice;
        public int GemPrice;
        public int UnlockRegion;
        /// <summary>False for ids that are reserved by the data format but have no simulation feature yet; they are hidden everywhere.</summary>
        public bool Implemented;
        public string Icon;
    }

    public enum PowerUpCurrency
    {
        Coins,
        Gems
    }

    public enum PowerUpBuyResult
    {
        Ok,
        NotEnoughCoins,
        NotEnoughGems,
        /// <summary>The region that unlocks this power-up has not been reached.</summary>
        Locked,
        Invalid
    }

    /// <summary>
    /// The power-up table. Source: Content/economy/powerups.json (owner prices of Final Change 1, 2026-11-22; ECO-2b: the C# copy of the rows is gone). The game reads the Resources copy
    /// (Assets/Resources/Content/economy/powerups.json, written by Tools/content_cli/sync_economy.py) through <see cref="ContentTexts"/> into a <see cref="Catalog{T}"/>, once.
    /// Rework 2026-10-31: a tap while active adds the full duration onto the remaining time; no stock cap, no loadout, no carry cap. The three unimplemented rows keep their old numbers.
    /// </summary>
    public sealed class PowerUpCatalog
    {
        public const string ContentName = "economy/powerups";

        readonly Catalog<PowerUpDef> catalog;
        readonly List<PowerUpDef> implemented = new List<PowerUpDef>();

        public IReadOnlyList<PowerUpDef> All { get { return catalog.All; } }
        /// <summary>Only the power-ups that exist in the simulation, in shop order.</summary>
        public IReadOnlyList<PowerUpDef> Implemented { get { return implemented; } }

        public PowerUpCatalog(IEnumerable<PowerUpDef> defs)
        {
            catalog = Catalog<PowerUpDef>.Build(ContentName, defs, IdOf, OrderOf);
            foreach (PowerUpDef d in catalog.All) if (d.Implemented) implemented.Add(d);
        }

        static string IdOf(PowerUpDef d) { return d.Id; }
        static int OrderOf(PowerUpDef d) { return d.Order; }
        static string Validate(PowerUpDef d) { return d.CoinPrice < 0 || d.GemPrice < 0 ? "negative price" : null; }

        public PowerUpDef Get(string id) { return catalog.Get(id); }

        public PowerUpDef Get(PowerUp type)
        {
            return Get(PowerUps.IdOf(type));
        }

        static readonly CatalogSource<PowerUpCatalog> builtIn = new CatalogSource<PowerUpCatalog>(() => FromJson(ContentTexts.Get(ContentName)));

        /// <summary>The shipped table (one shared instance, read from the content file on first use).</summary>
        public static PowerUpCatalog BuiltIn() { return builtIn.Value; }

        static PowerUpDef Parse(JToken t)
        {
            string id = (string)t["id"];
            PowerUp type = PowerUps.FromId(id);
            if (type == PowerUp.None) return null;   // an id the simulation does not know is skipped
            JToken price = t["price"];
            return new PowerUpDef
            {
                Id = id, Type = type, Order = (int?)t["order"] ?? 0, Name = (string)t["name"], Description = (string)t["description"],
                Trigger = (string)t["trigger"] ?? "button", DurationSec = (int?)t["durationSec"] ?? 0, Uses = (int?)t["uses"] ?? 1,
                CoinPrice = price != null ? ((int?)price["coins"] ?? 0) : 0, GemPrice = price != null ? ((int?)price["gems"] ?? 0) : 0,
                UnlockRegion = (int?)t["unlockRegion"] ?? 1, Implemented = (bool?)t["implemented"] ?? false, Icon = (string)t["icon"]
            };
        }

        /// <summary>Parses Content/economy/powerups.json (an array). Entries with an unknown id are skipped.</summary>
        public static PowerUpCatalog FromJson(string json)
        {
            Catalog<PowerUpDef> parsed = Catalog<PowerUpDef>.FromJson(ContentName, json, Parse, IdOf, OrderOf, Validate);
            return new PowerUpCatalog(parsed.All);
        }

        /// <summary>
        /// Price of <paramref name="quantity"/> units: unit price x quantity, with the bundle discounts of docs/15 (5 units -10 percent,
        /// 10 or more units -20 percent), rounded half up. 0 when the currency is not offered for this power-up.
        /// </summary>
        public static int PriceFor(PowerUpDef def, PowerUpCurrency currency, int quantity)
        {
            if (def == null || quantity <= 0) return 0;
            long unit = currency == PowerUpCurrency.Coins ? def.CoinPrice : def.GemPrice;
            if (unit <= 0) return 0;
            int percent = quantity >= 10 ? 80 : (quantity >= 5 ? 90 : 100);
            long total = unit * quantity * percent;
            long price = (total + 50) / 100;
            return price > int.MaxValue ? int.MaxValue : (int)price;
        }
    }
}
