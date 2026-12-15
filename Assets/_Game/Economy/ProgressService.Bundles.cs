using System;
using System.Collections.Generic;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// Gem bundles (docs/26 section 3): the saved set of 6 offers, buying, the paid refresh, and the one daily offer (<see cref="BundleSchedule"/>:
    /// 60 minutes, 30 / 40 / 50 percent off, owner 2026-12-12; shown in the menus only). Every public change saves once. All draws are repeatable:
    /// they come from the stored seed and counters (the daily offer also from the local date), never from UnityEngine.Random.
    /// </summary>
    public sealed partial class ProgressService
    {
        public const int BundleOfferCount = 6;
        public const int BundleRefreshGems = 25;   // owner 2026-11-26 (Final Bugs 1): gems only, no coin option
        /// <summary>Gems cost above which the page asks the player to confirm (docs/26: confirm above 50 gems).</summary>
        public const int BundleConfirmAboveGems = 50;

        BundleCatalog bundleCatalog;
        Func<DateTime> bundleClock;

        static readonly Func<DateTime> SystemUtcNow = () => DateTime.UtcNow;

        /// <summary>The bundle table (Resources/Content/bundles.json). Tests and remote overrides may replace it.</summary>
        public BundleCatalog Bundles
        {
            get { return bundleCatalog ?? (bundleCatalog = BundleCatalog.LoadFromResources()); }
            set { bundleCatalog = value; }
        }

        /// <summary>Clock used when a call has no explicit time (the daily offer, the draw seed). UTC. Tests inject a fixed one.</summary>
        public Func<DateTime> BundleClock
        {
            get { return bundleClock ?? SystemUtcNow; }
            set { bundleClock = value; }
        }

        /// <summary>The saved bundle state, created or repaired on first use (old saves and null lists are fine).</summary>
        BundleSaveData BundleState
        {
            get
            {
                if (Data.Bundles == null) Data.Bundles = new BundleSaveData();
                BundleSaveData b = Data.Bundles;
                if (b.Offers == null) b.Offers = new List<string>();
                if (b.PoolVersion != BundleCatalog.PoolVersion)
                {
                    // an older pool (before the 200 to 600 gem bundles): its offers are dropped once, so they are drawn again from the new pool
                    b.PoolVersion = BundleCatalog.PoolVersion;
                    b.Offers.Clear();
                }
                return b;
            }
        }

        // ---- repeatable randomness (splitmix64) ----

        static ulong BundleMix(ulong z)
        {
            unchecked
            {
                z += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        void EnsureBundleSeed(BundleSaveData b)
        {
            if (b.Seed != 0) return;
            int s = (int)(BundleMix((ulong)BundleClock().Ticks) & 0x7FFFFFFFUL);
            b.Seed = s == 0 ? 1 : s;
        }

        // ---- the 6 offers ----

        /// <summary>
        /// The 6 bundles of the Bundles page. The first call on a new account draws and saves them; afterwards they stay the same until
        /// <see cref="RefreshBundleOffers"/>. Fewer than 6 only when the catalog itself has fewer.
        /// </summary>
        public List<BundleDef> CurrentBundleOffers()
        {
            BundleSaveData b = BundleState;
            var result = new List<BundleDef>(BundleOfferCount);
            int target = Math.Min(BundleOfferCount, Bundles.Count);
            foreach (string id in b.Offers)
            {
                BundleDef d = Bundles.Get(id);
                if (d != null && !result.Contains(d)) result.Add(d);
            }
            if (result.Count != target || b.Offers.Count != result.Count)
            {
                EnsureBundleSeed(b);
                result = DrawBundleOffers(b, null);
                b.Offers.Clear();
                foreach (BundleDef d in result) b.Offers.Add(d.Id);
                CommitQuiet();   // quiet save: reading must not raise Changed (rate-limited cloud upload, Final Change 3)
            }
            return result;
        }

        List<BundleDef> DrawBundleOffers(BundleSaveData b, List<string> avoid)
        {
            IReadOnlyList<BundleDef> all = Bundles.All;
            int n = all.Count;
            int want = Math.Min(BundleOfferCount, n);
            var result = new List<BundleDef>(want);
            int avoidCount = avoid != null ? avoid.Count : 0;
            bool canAvoid = avoid != null && n - avoidCount >= want;
            ulong state = BundleMix(((ulong)(uint)b.Seed << 32) ^ (ulong)(uint)b.Draws ^ 0xB0B0B0B0UL);
            for (int guard = 0; result.Count < want && guard < 20000; guard++)
            {
                state = BundleMix(state);
                BundleDef d = all[(int)(state % (ulong)n)];
                if (result.Contains(d)) continue;
                if (canAvoid && avoid.Contains(d.Id)) continue;
                result.Add(d);
            }
            for (int i = 0; result.Count < want && i < n; i++) if (!result.Contains(all[i])) result.Add(all[i]);   // cannot happen in practice; keeps the set complete
            b.Draws++;
            return result;
        }

        /// <summary>
        /// Draws 6 new distinct bundles (none of the current ones while the catalog is big enough) and saves them. Costs 25 gems (gems only);
        /// nothing changes when the wallet is short.
        /// </summary>
        public BundleResult RefreshBundleOffers()
        {
            if (Bundles.Count == 0) return BundleResult.Invalid;
            BundleSaveData b = BundleState;
            if (!CanAfford(PowerUpCurrency.Gems, BundleRefreshGems)) return BundleResult.NotEnoughGems;
            List<BundleDef> old = CurrentBundleOffers();   // also makes sure the first set exists
            var avoid = new List<string>(old.Count);
            foreach (BundleDef d in old) avoid.Add(d.Id);
            EnsureBundleSeed(b);
            List<BundleDef> fresh = DrawBundleOffers(b, avoid);
            Debit(PowerUpCurrency.Gems, BundleRefreshGems);
            b.Offers.Clear();
            foreach (BundleDef d in fresh) b.Offers.Add(d.Id);
            Commit();
            return BundleResult.Ok;
        }

        // ---- buying ----

        /// <summary>Gem price of the bundle on the page.</summary>
        public int BundlePrice(BundleDef def)
        {
            return def != null ? def.PriceGems : 0;
        }

        /// <summary>Buys a bundle at its list price. Atomic: either the gems are paid and everything is granted, or nothing changes. One save.</summary>
        public BundleResult TryBuyBundle(BundleDef def)
        {
            CharacterSpec card;
            return BuyBundleCore(def, BundlePrice(def), 0, out card);
        }

        /// <summary>Same, and tells which hidden hero card was drawn and added (1 copy through <c>AddCopies</c>). Null when the bundle has no card or no card hero exists.</summary>
        public BundleResult TryBuyBundle(BundleDef def, out CharacterSpec card)
        {
            return BuyBundleCore(def, BundlePrice(def), 0, out card);
        }

        public BundleResult TryBuyBundle(string bundleId)
        {
            CharacterSpec card;
            BundleDef def = Bundles.Get(bundleId);
            return BuyBundleCore(def, def != null ? def.PriceGems : 0, 0, out card);
        }

        /// <summary>
        /// Draws the hidden card of the next purchase: repeatable from the per-account seed and the draw counter (like every bundle draw), never from UnityEngine.Random.
        /// Only the counter moves. Tier odds and the empty-tier fallback live in <see cref="BundleCards"/>.
        /// </summary>
        CharacterSpec DrawBundleCard(BundleSaveData b)
        {
            EnsureBundleSeed(b);
            ulong state = BundleMix(((ulong)(uint)b.Seed << 32) ^ (ulong)(uint)b.CardDraws ^ 0xCA4D0CA4DUL);
            ulong tierRoll = BundleMix(state);
            ulong charRoll = BundleMix(tierRoll);
            b.CardDraws++;
            return BundleCards.Draw(tierRoll, charRoll, CharacterDefs.All, IsBundleRegionOpen);
        }

        /// <summary>True when heroes of this region index can be a bundle card now: region 1 (Momo and the Common line) is always open, others when unlocked (<see cref="IsRegionUnlocked"/>).</summary>
        bool IsBundleRegionOpen(int regionIndex)
        {
            if (regionIndex <= 1) return true;
            FluffyClimbers.Content.RegionDef r = repo.TryGetRegionByIndex(regionIndex);
            return r != null && IsRegionUnlocked(r);
        }

        /// <summary>Number of regions the player has open (unlocked), at least 1. The bundle info popup says "heroes from your N open regions".</summary>
        public int BundleOpenRegionCount()
        {
            int n = 0;
            foreach (FluffyClimbers.Content.RegionDef r in repo.Regions) if (IsRegionUnlocked(r)) n++;
            return Math.Max(1, n);
        }

        /// <summary>The characters that can be the hidden card right now at this rarity (open regions only). Used by tests and the info popup.</summary>
        public List<CharacterSpec> BundleCardPool(CharacterRarity rarity)
        {
            return BundleCards.Pool(rarity, CharacterDefs.All, IsBundleRegionOpen);
        }

        BundleResult BuyBundleCore(BundleDef def, int price, int offerDay, out CharacterSpec card)
        {
            card = null;
            if (def == null) return BundleResult.Invalid;
            if (price <= 0 || def.Coins < 0) return BundleResult.Invalid;
            foreach (BundlePowerUp p in def.PowerUps)
                if (p == null || p.Count <= 0 || PowerUpDefs.Get(p.Id) == null) return BundleResult.Invalid;   // checked first: nothing is touched on failure
            if (!CanAfford(PowerUpCurrency.Gems, price)) return BundleResult.NotEnoughGems;

            Debit(PowerUpCurrency.Gems, price);   // bundles give no gems back
            Data.Coins = SaturatingAdd(Data.Coins, def.Coins);
            LedgerAddCoins(def.Coins);   // a shop purchase: Reset progress keeps the whole bundle
            foreach (BundlePowerUp p in def.PowerUps)
            {
                int have = PowerUpCount(p.Id);
                Data.Inventory.Powerups[p.Id] = (int)Math.Min((long)have + p.Count, int.MaxValue);   // saturating: no stock cap
                LedgerAddPowerUp(p.Id, p.Count);
            }
            if (def.HiddenCard) card = DrawBundleCard(BundleState);
            if (offerDay > 0) MarkOfferDone(BundleState, offerDay);
            if (card != null) AddBoughtCopy(card.Id);   // like AddCopies (it saves); it saves, and that one save also holds everything above
            else Commit();
            return BundleResult.Ok;
        }

        // ---- the daily offer (owner 2026-12-12) ----

        /// <summary>
        /// Test switch: when true, services that were not told otherwise (<see cref="BundleOfferEnabled"/>) never run the daily offer, so a menu or layout test
        /// does not depend on the time of day. The game leaves it false.
        /// </summary>
        public static bool BundleOffersOffByDefault;

        bool? bundleOfferEnabled;

        /// <summary>False = no daily offer on this service. Defaults to the opposite of <see cref="BundleOffersOffByDefault"/>.</summary>
        public bool BundleOfferEnabled
        {
            get { return bundleOfferEnabled ?? !BundleOffersOffByDefault; }
            set { bundleOfferEnabled = value; }
        }

        /// <summary>Local time zone offset of the daily offer. Null = the device's zone; tests set it to make days deterministic.</summary>
        public TimeSpan? BundleLocalOffset;

        DateTime BundleLocal(DateTime nowUtc)
        {
            DateTime utc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
            return utc + (BundleLocalOffset ?? TimeZoneInfo.Local.GetUtcOffset(utc));
        }

        /// <summary>The per-account seed of <see cref="BundleSchedule"/>: created on first use and saved before anything is derived from it.</summary>
        public int BundleScheduleSeed
        {
            get
            {
                BundleSaveData b = BundleState;
                if (b.Seed == 0)
                {
                    EnsureBundleSeed(b);
                    CommitQuiet();
                }
                return b.Seed;
            }
        }

        /// <summary>Day number (<see cref="BundleSchedule.DayNumber"/>) of the last daily offer that was bought or closed, 0 = none. Never goes back.</summary>
        public int BundleOfferDoneDay { get { return BundleState.OfferDoneDay; } }

        /// <summary>Today's discount in percent (30, 40 or 50), whether or not the offer is running now.</summary>
        public int TimerOfferPercent(DateTime nowUtc)
        {
            return BundleSchedule.PercentOff(BundleScheduleSeed, BundleSchedule.DayNumber(BundleLocal(nowUtc)));
        }

        /// <summary>Price of a bundle as today's offer: today's percent off (by <see cref="BundleClock"/>), rounded up to whole gems.</summary>
        public int TimerOfferPrice(BundleDef def)
        {
            return TimerOfferPrice(def, BundleClock());
        }

        /// <summary>Same with an explicit time.</summary>
        public int TimerOfferPrice(BundleDef def, DateTime nowUtc)
        {
            if (def == null) return 0;
            long p = ((long)def.PriceGems * (100 - TimerOfferPercent(nowUtc)) + 99) / 100;
            return (int)Math.Max(1, p);
        }

        /// <summary>The running daily offer, or null outside its window or when it was bought or closed (<paramref name="nowUtc"/> is the injectable clock).</summary>
        public BundleDef CurrentTimerOffer(DateTime nowUtc)
        {
            if (!BundleOfferEnabled) return null;
            int count = Bundles.Count;
            if (count == 0) return null;
            DateTime local = BundleLocal(nowUtc);
            int day = BundleSchedule.DayNumber(local);
            if (day <= BundleState.OfferDoneDay) return null;   // done today; a clock set backwards never reopens an earlier day
            int seed = BundleScheduleSeed;
            if (BundleSchedule.SecondsLeft(seed, local) <= 0) return null;
            return Bundles.All[BundleSchedule.BundleIndex(seed, day, count)];
        }

        /// <summary>Day number of the running offer, 0 when none runs. A popup keeps it so that it never acts on another day's offer.</summary>
        public int TimerOfferDay(DateTime nowUtc)
        {
            return CurrentTimerOffer(nowUtc) != null ? BundleSchedule.DayNumber(BundleLocal(nowUtc)) : 0;
        }

        /// <summary>Whole seconds left of the running offer (rounded up), 0 when there is none.</summary>
        public int TimerOfferSecondsLeft(DateTime nowUtc)
        {
            return CurrentTimerOffer(nowUtc) != null ? BundleSchedule.SecondsLeft(BundleScheduleSeed, BundleLocal(nowUtc)) : 0;
        }

        /// <summary>Buys the running offer at the discounted price. Atomic like <see cref="TryBuyBundle(BundleDef)"/>; today's offer ends with the purchase.</summary>
        public BundleResult TryBuyTimerOffer(DateTime nowUtc)
        {
            CharacterSpec card;
            return TryBuyTimerOffer(nowUtc, out card);
        }

        /// <summary>Same, and tells which hidden hero card was drawn and added.</summary>
        public BundleResult TryBuyTimerOffer(DateTime nowUtc, out CharacterSpec card)
        {
            card = null;
            BundleDef def = CurrentTimerOffer(nowUtc);
            if (def == null) return BundleResult.Invalid;
            return BuyBundleCore(def, TimerOfferPrice(def, nowUtc), TimerOfferDay(nowUtc), out card);
        }

        /// <summary>The player closed the running offer: it is over for today.</summary>
        public void DismissTimerOffer()
        {
            int day = TimerOfferDay(BundleClock());
            if (day == 0) return;
            MarkOfferDone(BundleState, day);
            Commit();
        }

        static void MarkOfferDone(BundleSaveData b, int day)
        {
            if (day > b.OfferDoneDay) b.OfferDoneDay = day;
        }
    }
}
