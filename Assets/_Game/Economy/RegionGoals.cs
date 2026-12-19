using System.Collections.Generic;
using FluffyClimbers.Simulation;
using Newtonsoft.Json.Linq;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// The families of per-region Main goals (owner Final Change 1, 2026-11-22: the table was redrawn from scratch, 75 goals per region). Every goal counts ONLY
    /// play inside its region and reads saved progress where it exists.
    /// </summary>
    public enum RegionGoalType
    {
        /// <summary>Levels of the region cleared, counted in the BEST single Gameplay setting (max 25).</summary>
        ClearLevels = 0,
        /// <summary>Stars of the region over ALL Gameplay settings (max 375).</summary>
        Stars,
        /// <summary>Levels of the region with 3 stars in at least one setting (max 25).</summary>
        ThreeStarLevels,
        /// <summary>Levels of the region with a Gold medal in at least one setting (max 25).</summary>
        GoldMedalLevels,
        /// <summary>Levels of the region cleared in ONE given setting (<see cref="RegionGoal.Mode"/>).</summary>
        SettingClears,
        /// <summary>Stars of the region in ONE given setting (max 75).</summary>
        SettingStars,
        /// <summary>Levels of the region with a medal of any colour in ONE given setting.</summary>
        SettingMedals,
        /// <summary>Best floor reached in the region's Endless tower (any setting).</summary>
        EndlessFloor,
        /// <summary>Best floor reached in the region's Endless tower in ONE given setting.</summary>
        EndlessFloorSetting,
        /// <summary>Best floors of one Time Attack run in the region, in the settings from <see cref="RegionGoal.MinMode"/> up.</summary>
        TimeAttackFloors,
        /// <summary>Time Attack runs finished in the region.</summary>
        TimeAttackRuns,
        /// <summary>The region's level of ONE special type (<see cref="RegionGoal.Special"/>) cleared (0 or 1).</summary>
        SpecialClear,
        /// <summary>How many of the region's six special levels are cleared in a setting from <see cref="RegionGoal.MinMode"/> up (each in some setting of that range).</summary>
        SpecialAll,
        /// <summary>The most Gameplay settings ONE special level of the region is cleared in (0..5).</summary>
        SpecialAllSettings,
        /// <summary>How many of the region's six special levels have 3 stars in at least one setting.</summary>
        SpecialThreeStars
    }

    /// <summary>One goal of one region: an id that never changes, a target, a reward. <see cref="RewardEntry.Stat"/> is the family token.</summary>
    public sealed class RegionGoal : RewardEntry
    {
        public int Region;
        public RegionGoalType Type;
        /// <summary>1-based position inside its family (1 = the first row of the owner table).</summary>
        public int Tier;
        /// <summary>The ONE Gameplay setting a per-setting goal is about (0 Relaxed .. 4 Insane); -1 for every other goal.</summary>
        public int Mode = -1;
        /// <summary>The lowest Gameplay setting that counts ("on Normal or harder" = 2, "on Hard or Insane" = 3, "on Insane" = 4); 0 = every setting counts.</summary>
        public int MinMode;
        /// <summary>The special level type of a <see cref="RegionGoalType.SpecialClear"/> goal; None otherwise.</summary>
        public SpecialLevelType Special;
        /// <summary>The hero cards of a region goal are that region's Common hero only (Momo, Capi, Otto, Bonbon, Bao).</summary>
        public override string HeroCardId { get { return HeroCards > 0 ? RegionGoalTable.RegionHeroId(Region) : null; } }
        /// <summary>True for the goals of the Endless group.</summary>
        public bool IsEndless { get { return Group == RewardGroup.Endless; } }
        /// <summary>True for the goals that count medals (the gold medal levels and the per-setting medal goals).</summary>
        public bool IsMedal { get { return Type == RegionGoalType.GoldMedalLevels || Type == RegionGoalType.SettingMedals; } }
    }

    /// <summary>
    /// THE reward table of the Main tab (owner Final Change 1, 2026-11-22; .claude/pendingdecisions/decisions-2026-11-22-final-change-1.md section 7): 75 goals per region in five
    /// groups (Levels 15, Gameplay setting 25, Endless 15, Time Attack 8, Special levels 12). Owner Final Bugs 3 (2026-11-28): region 1 pays 75,000 coins (owner 2026-12-19: coins x1.5, the per-goal amounts rounded over the table so the total is exact), 500 gems, 15 power-ups and 10 Common hero cards; the coins of the
    /// other regions use the region coin factor (<see cref="CoinPayoutRules.RegionFactorPercentOf"/>); every region-1 coin amount is a multiple of 200 (kept: 105 percent of a multiple of 200 is a multiple of 10; regions 2 to 5 total 78,750), so every scaled amount is
    /// already a multiple of 10 and each region total is exact. Targets, gems, power-ups and cards never scale. The cards of a region are its own Common hero.
    /// Retune here only. Regions 1..<see cref="PlayableRegions"/> have goals, the others are Coming Soon and have none.
    /// Ids: second generation, "g2_&lt;region&gt;_&lt;token&gt;" (for example g2_1_clear_25, g2_3_hard_stars_75, g2_5_special_sprintrest). The ids of the old table ("g_...") are never
    /// reused: an old claimed id left in a save matches nothing and is ignored.
    /// </summary>
    public static class RegionGoalTable
    {
        /// <summary>The map has 30 regions; the Main tab shows all of them.</summary>
        public const int TotalRegions = 30;
        /// <summary>Regions 1 to 5 are playable and have goals; 6 to 30 are Coming Soon.</summary>
        public const int PlayableRegions = 5;
        /// <summary>Levels per region (regions 1 to 5).</summary>
        public const int LevelsPerRegion = 25;
        /// <summary>Stars of a region in ONE Gameplay setting.</summary>
        public const int StarsPerSetting = LevelsPerRegion * 3;
        /// <summary>Stars of a region over all five settings (375).</summary>
        public const int StarsPerRegion = StarsPerSetting * TimeRecords.ModeCount;
        /// <summary>Goals of a playable region and its totals for region 1 (the tests pin them).</summary>
        public const int GoalsPerRegion = 75, Region1Coins = 75000, GemsPerRegion = 500, PowerUpsPerRegion = 15, HeroCardsPerRegion = 10;
        /// <summary>Prefix of every goal id of this table.</summary>
        public const string IdPrefix = "g2_";

        /// <summary>Names of the Gameplay settings 0..4 as the goal titles write them, and their id tokens.</summary>
        public static readonly string[] SettingNames = { "Relaxed", "Easy", "Normal", "Hard", "Insane" };
        public static readonly string[] SettingTokens = { "relaxed", "easy", "normal", "hard", "insane" };

        /// <summary>The groups in listing order.</summary>
        public static readonly RewardGroup[] Groups =
        {
            RewardGroup.Levels, RewardGroup.GameplaySetting, RewardGroup.Endless, RewardGroup.TimeAttack, RewardGroup.SpecialLevels
        };

        /// <summary>The region coin factor in percent (the SAME table as the level clear coins): index = region - 1, 30 entries.</summary>
        public static int[] CoinPercent { get { return CoinPayoutRules.RegionFactorPercent; } }

        /// <summary>Family token of a goal type (the middle of the id, also <see cref="RewardEntry.Stat"/>).</summary>
        public static string Token(RegionGoalType t)
        {
            switch (t)
            {
                case RegionGoalType.ClearLevels: return "clear";
                case RegionGoalType.Stars: return "stars";
                case RegionGoalType.ThreeStarLevels: return "stars3";
                case RegionGoalType.GoldMedalLevels: return "gold";
                case RegionGoalType.SettingClears: return "setclear";
                case RegionGoalType.SettingStars: return "setstars";
                case RegionGoalType.SettingMedals: return "setmedals";
                case RegionGoalType.EndlessFloor: return "endless";
                case RegionGoalType.EndlessFloorSetting: return "setendless";
                case RegionGoalType.TimeAttackFloors: return "ta";
                case RegionGoalType.TimeAttackRuns: return "taruns";
                case RegionGoalType.SpecialClear: return "special";
                case RegionGoalType.SpecialAll: return "specialall";
                case RegionGoalType.SpecialAllSettings: return "specialsettings";
                default: return "specialstars3";
            }
        }

        public static bool IsPlayable(int region) { return region >= 1 && region <= PlayableRegions; }

        /// <summary>The id of the region's Common hero (the one its unlock gives: <see cref="CharacterSpec.RegionStarter"/>), or null for a region without one.</summary>
        public static string RegionHeroId(int region)
        {
            foreach (CharacterSpec c in CharacterDefs.All) if (c.RegionStarter && c.Region == region) return c.Id;
            return null;
        }

        /// <summary>Coins of a region: the region 1 reward times the region coin factor, rounded to the nearest 10 coins (half up). Any of the 30 regions; 0 for an invalid region.</summary>
        public static int ScaledCoins(int coins, int region)
        {
            if (coins <= 0 || region < 1 || region > TotalRegions) return 0;
            return (int)(((long)coins * CoinPayoutRules.RegionFactorPercentOf(region) + 500) / 1000 * 10);
        }

        // ---- the owner table (region 1 amounts) lives in Content/economy/region_goals.json (ECO-2c); the order of the rows is the listing order ----

        public const string ContentName = "economy/region_goals";

        sealed class GoalRow
        {
            public string Token, Title;
            public RewardGroup Group;
            public RegionGoalType Type;
            public int Tier, Target, Coins, Gems, PowerUps, HeroCards, Mode, MinMode;
            public SpecialLevelType Special;
        }

        static GoalRow ParseRow(JToken t)
        {
            return new GoalRow
            {
                Token = (string)t["token"], Title = (string)t["title"], Group = RewardGroups.FromId((string)t["group"]),
                Type = (RegionGoalType)System.Enum.Parse(typeof(RegionGoalType), (string)t["type"]),
                Tier = (int)t["tier"], Target = (int)t["target"], Coins = (int)t["coins"], Gems = (int?)t["gems"] ?? 0, PowerUps = (int?)t["powerups"] ?? 0,
                HeroCards = (int?)t["herocards"] ?? 0, Mode = (int?)t["mode"] ?? -1, MinMode = (int?)t["minMode"] ?? 0,
                Special = (SpecialLevelType)System.Enum.Parse(typeof(SpecialLevelType), (string)t["special"] ?? "None")
            };
        }

        static string RowError(GoalRow r)
        {
            if (r.Target <= 0 || r.Coins < 0 || r.Gems < 0 || r.PowerUps < 0 || r.HeroCards < 0) return "bad target or reward";
            if (r.Mode < -1 || r.Mode >= TimeRecords.ModeCount || r.MinMode < 0 || r.MinMode >= TimeRecords.ModeCount) return "bad Gameplay setting";
            return null;
        }

        static readonly CatalogSource<Catalog<GoalRow>> rows = new CatalogSource<Catalog<GoalRow>>(() =>
            Catalog<GoalRow>.FromJson(ContentName, ContentTexts.Get(ContentName), ParseRow, r => r.Token, null, RowError, false, "goals"));

        /// <summary>The goals of a region in listing order (empty for a Coming Soon region or an invalid index).</summary>
        public static List<RegionGoal> Build(int region)
        {
            var list = new List<RegionGoal>(GoalsPerRegion);
            if (!IsPlayable(region)) return list;
            foreach (GoalRow r in rows.Value.All) Add(list, region, r);
            return list;
        }

        /// <summary>Id of a goal: "g2_" + region + "_" + token.</summary>
        public static string GoalId(int region, string token) { return IdPrefix + region + "_" + token; }

        static void Add(List<RegionGoal> list, int region, GoalRow r)
        {
            list.Add(new RegionGoal
            {
                Id = GoalId(region, r.Token), Title = r.Title, Stat = Token(r.Type), Target = r.Target, Gems = r.Gems, Coins = ScaledCoins(r.Coins, region), PowerUps = r.PowerUps,
                Group = r.Group, Region = region, Type = r.Type, Tier = r.Tier, Mode = r.Mode, MinMode = r.MinMode, Special = r.Special, HeroCards = r.HeroCards
            });
        }
    }
}
