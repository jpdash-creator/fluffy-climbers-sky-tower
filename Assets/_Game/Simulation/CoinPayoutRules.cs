namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// Pure integer rules of the campaign coin payout, the hero milestone bonus (owner, issue list 24 points 5 and 6, 2026-10-25; economy review 2026-11-13; the level milestone gems became collectible gems on 2026-11-16, see GemLevels).
    /// Kept in the Simulation folder (no engine types) so the dotnet tests run the same arithmetic as Economy/Rewards.cs.
    /// </summary>
    public static class CoinPayoutRules
    {
        // Economy review 2026-11-13: the level payout is 20 percent lower than economy v3 (was 70 + 60 per star + 5 per combo step).
        // Final Bugs 3 (owner 2026-11-28): level and Endless / Time Attack run coins are 50 percent higher, applied to the FINAL total (see Boost). The parts below are unchanged.
        /// <summary>Raise of every level payout and every Endless / Time Attack run payout, in percent of the table amount (225 = 2.25 times: the 50 percent raise of 2026-11-28 times the owner x1.5 of 2026-12-19). ONE constant: Boost, Rewards.cs and ProgressService read it.</summary>
        public const int PayoutBoostPercent = 225;
        /// <summary>Clear payout before stars and combo.</summary>
        public const int ClearCoins = 56;
        /// <summary>Coins per star earned.</summary>
        public const int StarCoins = 48;
        /// <summary>Coins a level pays per combo step.</summary>
        public const int ComboStepCoins = 4;
        /// <summary>Coins the simulation counts per combo step (<c>SimConfig.ComboLandingCoins</c>; Endless pays these unchanged). A level pays <see cref="ComboStepCoins"/> per step instead.</summary>
        public const int SimComboStepCoins = 5;
        /// <summary>Once the level has 3 stars a replay pays this percent of the coins and drops no gems (was 50 before 2026-11-13).</summary>
        public const int ReplayPercent = 25;

        /// <summary>True when a run pays the reduced replay rate: the level already had all 3 stars before this run.</summary>
        public static bool IsReducedReplay(int starsBefore)
        {
            return starsBefore >= 3;
        }

        /// <summary>Regions of the map (the region coin factor table has one entry for each).</summary>
        public const int RegionCount = 30;

        /// <summary>
        /// The region coin factor in percent (owner Final Change 1, 2026-11-22): region 1 = 100, regions 2 to 5 = 105, 6 to 15 = 110, 16 to 25 = 115, 26 to 30 = 120.
        /// ONE table for the level clear coins (the region JSON coinFactor 1.00 to 1.20) and for the Main reward coins (RegionGoalTable.ScaledCoins). Any other region index gives 100.
        /// </summary>
        public static int RegionFactorPercentOf(int region)
        {
            if (region <= 1 || region > RegionCount) return 100;
            if (region <= 5) return 105;
            if (region <= 15) return 110;
            if (region <= 25) return 115;
            return 120;
        }

        /// <summary>The same table as an array for all 30 regions, index = region - 1. A test keeps it equal to the shipped region files (Content/regions, coinFactor).</summary>
        public static readonly int[] RegionFactorPercent = BuildRegionFactorPercent();

        static int[] BuildRegionFactorPercent()
        {
            var t = new int[RegionCount];
            for (int r = 1; r <= RegionCount; r++) t[r - 1] = RegionFactorPercentOf(r);
            return t;
        }

        /// <summary>The region coin factor as the number the region JSON holds (1.0, 1.05, 1.1, 1.15, 1.2).</summary>
        public static double RegionFactor(int region)
        {
            return RegionFactorPercentOf(region) / 100.0;
        }

        /// <summary>Clear payout before the region factor: 56 + 48 per star.</summary>
        public static int BaseCoins(int stars)
        {
            int s = stars < 0 ? 0 : (stars > 3 ? 3 : stars);
            return ClearCoins + StarCoins * s;
        }

        /// <summary>The level's combo coins from the coins the simulation counted (5 per combo step): 4 per step, the same 20 percent cut as the rest of the payout.</summary>
        public static int ComboCoins(int simCoins)
        {
            if (simCoins <= 0) return 0;
            return (int)((long)simCoins * ComboStepCoins / SimComboStepCoins);
        }

        /// <summary>x factor (4 decimals, rounded half up).</summary>
        public static long Scale(long coins, double regionCoinFactor)
        {
            long factor = (long)System.Math.Round(regionCoinFactor * 10000);
            return (coins * factor + 5000) / 10000;
        }

        /// <summary>The level payout before the 50 percent raise: (base + combo) x region factor. <paramref name="simComboCoins"/> is the simulation's coin count (5 per combo step).</summary>
        public static long Gross(int stars, int simComboCoins, double regionCoinFactor)
        {
            return Scale(BaseCoins(stars), regionCoinFactor) + Scale(ComboCoins(simComboCoins), regionCoinFactor);
        }

        /// <summary>Rounds to the nearest 10 coins, half up (75 -> 80). 0 for a negative amount.</summary>
        public static int RoundToTen(long coins)
        {
            if (coins <= 0) return 0;
            if (coins > int.MaxValue) coins = int.MaxValue;
            long v = (coins + 5) / 10 * 10;
            return v > int.MaxValue ? int.MaxValue : (int)v;
        }

        /// <summary>The raise on a final total: coins x 2.25 rounded to the nearest 10, half up, on the exact product (56 -> 126 -> 130, 200 -> 450).</summary>
        public static int Boost(long coins)
        {
            if (coins <= 0) return 0;
            if (coins > int.MaxValue) coins = int.MaxValue;
            long v = (coins * PayoutBoostPercent + 500) / 1000 * 10;
            return v > int.MaxValue ? int.MaxValue : (int)v;
        }

        /// <summary>The reduced replay of a 3-star level: 25 percent of the (already raised) payout, rounded to the nearest 10, half up.</summary>
        public static int ReplayCut(int payout)
        {
            return RoundToTen((long)payout * ReplayPercent / 100);
        }

        /// <summary>
        /// THE level payout (the one source of truth, used by Economy/Rewards.cs): (base + combo) x region factor, the Gameplay setting bonus, the 50 percent raise rounded to
        /// the nearest 10, then 25 percent of that (rounded to 10) on a reduced replay. Failed runs are not passed here (they pay 0).
        /// </summary>
        public static int Payout(int stars, int simComboCoins, double regionCoinFactor, bool reducedReplay, int mode)
        {
            int full = Boost(ApplySettingBonus(Gross(stars, simComboCoins, regionCoinFactor), mode));
            return reducedReplay ? ReplayCut(full) : full;
        }

        /// <summary>The payout without a Gameplay setting bonus (Relaxed).</summary>
        public static int Payout(int stars, int simComboCoins, double regionCoinFactor, bool reducedReplay)
        {
            return Payout(stars, simComboCoins, regionCoinFactor, reducedReplay, 0);
        }

        // ---- Gameplay setting coin bonus (owner Final Change 1, 2026-11-22) ----

        /// <summary>Coin bonus percent of a Gameplay setting (Relaxed 0, Easy 5, Normal 10, Hard 15, Insane 25): the same table as the crown bonus.</summary>
        public static int SettingBonusPercent(int mode)
        {
            return SimConfig.RewardBonusPercent(mode);
        }

        /// <summary>
        /// Run coins with the Gameplay setting bonus: coins x (100 + percent) / 100, rounded half up. Applied to ALL run coins (level clear payout after the region factor,
        /// Endless coins, Time Attack coins) before the 50 percent raise, the replay cut or daily cap and the x2 ad; never to the fixed hero milestone bonus.
        /// </summary>
        public static int ApplySettingBonus(long coins, int mode)
        {
            if (coins <= 0) return 0;
            long v = (coins * (100 + SettingBonusPercent(mode)) + 50) / 100;
            return v > int.MaxValue ? int.MaxValue : (int)v;
        }

        // ---- level gems (owner 2026-11-16, Bug List 4 item 9) ----
        // Main Bug List 7 item 2 (2026-11-17): FIXED first-clear gems 1/2/2/3/4 on levels 5/10/15/20/25 (GemLevels.FixedFirstClearGems, paid without pickups). On top, levels 5/10/15/20/25 hold
        // 2 or 3 collectible gems (seeded 50 percent, GemLevels.GemsInLevel, placed by LevelBuilder); only gems the run collects pay (RunOutcome.GemsCollected), nothing at the end for uncollected ones.
        // A replay of a 3-star level drops none (the gem pickups are stripped from the run). The hero milestone bonus below is unchanged.

        // ---- hero milestone bonus (owner 2026-11-13): paid by the hero selected for the run, first clear of levels 5/10/15/20/25 only ----

        /// <summary>Fixed bonus coins by rarity index 0..4 (Common, Uncommon, Rare, Elite, Legendary): no region factor, no replay cut.</summary>
        public static readonly int[] HeroBonusCoinsByRarity = { 75, 150, 300, 450, 750 };
        /// <summary>Sure bonus gems by rarity index 0..4.</summary>
        public static readonly int[] HeroBonusGemsByRarity = { 0, 1, 2, 3, 5 };
        /// <summary>The one extra gem on top of the sure gems (50 percent chance) by rarity index 0..4: 0 = none, else the amount added when the roll hits (the 2nd/3rd/4th/6th gem).</summary>
        public static readonly int[] HeroBonusChanceGemByRarity = { 0, 1, 1, 1, 1 };
        /// <summary>Chance of the extra gem, percent.</summary>
        public const int HeroBonusChancePercent = 50;

        static int Slot(int rarity)
        {
            return rarity < 0 ? 0 : (rarity > 4 ? 4 : rarity);
        }

        /// <summary>Bonus coins of the hero's rarity on a milestone first clear.</summary>
        public static int HeroBonusCoins(int rarity)
        {
            return HeroBonusCoinsByRarity[Slot(rarity)];
        }

        /// <summary>
        /// Bonus gems of the hero's rarity on a milestone first clear: the sure gems plus, with <see cref="HeroBonusChancePercent"/> percent, one more (the Common hero has none).
        /// The roll is seeded from the level seed and the hero id (FNV-1a), so it is the same on every device and on a server.
        /// </summary>
        public static int HeroBonusGems(int rarity, int levelSeed, string heroId)
        {
            int slot = Slot(rarity);
            int gems = HeroBonusGemsByRarity[slot];
            if (HeroBonusChanceGemByRarity[slot] > 0)
            {
                Rng rng = new Rng(unchecked(levelSeed ^ (int)0x4E5B1C37 ^ StableHash(heroId)));
                if (rng.Next(100) < HeroBonusChancePercent) gems += HeroBonusChanceGemByRarity[slot];
            }
            return gems;
        }

        /// <summary>FNV-1a over the characters of the id (0 for null): a fixed hash, independent of the runtime's string hashing.</summary>
        public static int StableHash(string s)
        {
            uint h = 2166136261u;
            if (s != null) for (int i = 0; i < s.Length; i++) h = unchecked((h ^ s[i]) * 16777619u);
            return unchecked((int)h);
        }
    }
}
