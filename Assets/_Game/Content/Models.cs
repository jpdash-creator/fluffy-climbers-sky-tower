using System.Collections.Generic;
using Newtonsoft.Json;

namespace FluffyClimbers.Content
{
    // Property names match Content/*.json exactly. Unknown JSON members are an error (see ContentRepository).

    public sealed class UnlockDef
    {
        [JsonProperty("requires")] public string Requires { get; set; }   // null for region 1
        [JsonProperty("gemSkip")] public int? GemSkip { get; set; }       // null for region 1
    }

    public sealed class ThemeDef
    {
        [JsonProperty("bundle", Required = Required.Always)] public string Bundle { get; set; }
        [JsonProperty("palette", Required = Required.Always)] public List<string> Palette { get; set; }
        [JsonProperty("music")] public string Music { get; set; }
    }

    public sealed class RegionRulesDef
    {
        [JsonProperty("signatureModule", Required = Required.Always)] public string SignatureModule { get; set; }
        [JsonProperty("difficultyOffset", Required = Required.Always)] public double DifficultyOffset { get; set; }
        [JsonProperty("hazards", Required = Required.Always)] public List<string> Hazards { get; set; }
    }

    public sealed class RegionDef
    {
        /// <summary>Layout targets per level (index = level number, 0 unused) of the region's levels, filled by ContentRepository for Endless and Time Attack; null when no level has one.</summary>
        [JsonIgnore] public FluffyClimbers.Simulation.LayoutSpec[] CycleLayouts { get; set; }

        [JsonProperty("id", Required = Required.Always)] public string Id { get; set; }
        [JsonProperty("index", Required = Required.Always)] public int Index { get; set; }
        [JsonProperty("nameKey", Required = Required.Always)] public string NameKey { get; set; }
        [JsonProperty("name", Required = Required.Always)] public string Name { get; set; }
        [JsonProperty("status", Required = Required.Always)] public string Status { get; set; }   // live | teaser
        [JsonProperty("unlock", Required = Required.Always)] public UnlockDef Unlock { get; set; }
        [JsonProperty("theme", Required = Required.Always)] public ThemeDef Theme { get; set; }
        [JsonProperty("rules", Required = Required.Always)] public RegionRulesDef Rules { get; set; }
        [JsonProperty("coinFactor", Required = Required.Always)] public double CoinFactor { get; set; }
        [JsonProperty("levels", Required = Required.Always)] public List<string> Levels { get; set; }
        [JsonProperty("availableFrom")] public string AvailableFrom { get; set; }

        public bool IsLive { get { return Status == "live"; } }
    }

    public sealed class GoalDef
    {
        [JsonProperty("type", Required = Required.Always)] public string Type { get; set; }
        [JsonProperty("value")] public int? Value { get; set; }
        [JsonProperty("count")] public int? Count { get; set; }
        [JsonProperty("timeSec")] public int? TimeSec { get; set; }
    }

    public sealed class LevelOverridesDef
    {
        [JsonProperty("fixedChunks")] public List<string> FixedChunks { get; set; }
        [JsonProperty("ramp")] public bool? Ramp { get; set; }
        /// <summary>Explicit platform rows of the level (LevelSpec.Rows). Needed by a Combo Climb level: its goal value is the floors per combo jump, not the height of the level.</summary>
        [JsonProperty("rows")] public int? Rows { get; set; }
    }

    /// <summary>Layout targets of a level (level JSON "layout", regions 1 to 5; FluffyClimbers.Simulation.LayoutSpec).</summary>
    public sealed class LayoutDef
    {
        /// <summary>Row gap range in units (two decimals).</summary>
        [JsonProperty("gapMin", Required = Required.Always)] public double GapMin { get; set; }
        [JsonProperty("gapMax", Required = Required.Always)] public double GapMax { get; set; }
        /// <summary>Row gap half way up the level (the typical gap), units; absent = a straight line.</summary>
        [JsonProperty("gapMid")] public double? GapMid { get; set; }
        /// <summary>Share of special platforms, percent of all platforms of the level; absent = the difficulty-driven special ramp.</summary>
        [JsonProperty("specialPercent")] public int? SpecialPercent { get; set; }
        /// <summary>Share of their equal part the lift kinds get, percent; absent = 100.</summary>
        [JsonProperty("liftPercent")] public int? LiftPercent { get; set; }
        [JsonProperty("maxGongs")] public int? MaxGongs { get; set; }
        /// <summary>Weights in percent of the 2, 3, 4 and 6 unit platform widths (four numbers, sum 100).</summary>
        [JsonProperty("widthPercent", Required = Required.Always)] public List<int> WidthPercent { get; set; }
        /// <summary>Sideways offset between rows, percent of the difficulty-driven offset.</summary>
        [JsonProperty("offsetPercent", Required = Required.Always)] public int OffsetPercent { get; set; }
    }

    public sealed class GemRewardDef
    {
        [JsonProperty("chance", Required = Required.Always)] public double Chance { get; set; }
        [JsonProperty("min", Required = Required.Always)] public int Min { get; set; }
        [JsonProperty("max", Required = Required.Always)] public int Max { get; set; }
        [JsonProperty("firstClearGuaranteed")] public int? FirstClearGuaranteed { get; set; }
        [JsonProperty("starBonusMax")] public int? StarBonusMax { get; set; }
        [JsonProperty("replayChance")] public double? ReplayChance { get; set; }
        [JsonProperty("replayAmount")] public int? ReplayAmount { get; set; }
    }

    public sealed class RewardsDef
    {
        [JsonProperty("gems")] public GemRewardDef Gems { get; set; }
    }

    public sealed class LevelDef
    {
        public const string ClassSimple = "simple";
        public const string ClassComplex = "complex";
        public const string ClassHighlyComplex = "highly_complex";

        [JsonProperty("id", Required = Required.Always)] public string Id { get; set; }
        [JsonProperty("region", Required = Required.Always)] public string Region { get; set; }
        [JsonProperty("index", Required = Required.Always)] public int Index { get; set; }
        [JsonProperty("seed", Required = Required.Always)] public int Seed { get; set; }
        [JsonProperty("class", Required = Required.Always)] public string LevelClass { get; set; }
        [JsonProperty("difficulty", Required = Required.Always)] public double Difficulty { get; set; }
        [JsonProperty("goal", Required = Required.Always)] public GoalDef Goal { get; set; }
        [JsonProperty("overrides")] public LevelOverridesDef Overrides { get; set; }
        /// <summary>Layout targets (owner 2026-11-28); null = the builder's difficulty-driven draws (regions 6 to 30).</summary>
        [JsonProperty("layout")] public LayoutDef Layout { get; set; }
        [JsonProperty("rewards", Required = Required.Always)] public RewardsDef Rewards { get; set; }
        /// <summary>
        /// Rule of a special level that is not a goal (owner Final Change 1, 2026-11-22): "noPowerUps", "oneLife" or "keepMoving" (FluffyClimbers.Simulation.SpecialLevels);
        /// absent on every other level. The goal-based special types (noWallBounce, comboChain, bossChase) are told by the goal. Use <see cref="SpecialType"/>.
        /// </summary>
        [JsonProperty("special")] public string Special { get; set; }
        /// <summary>Rival Race levels (goal rivalRace; Final Change 6): the baked ghost path, the ghost's row every 30 ticks from the first jump (Simulation.RivalRace). Written by Tools/content_cli/bake_rival.py; absent on every other level.</summary>
        [JsonProperty("ghostRowAtTick")] public List<int> GhostRowAtTick { get; set; }

        /// <summary>The special level type of this level (None = Regular Run): the ONE lookup for UI, rewards and the server (SpecialLevels.Name / RuleText / Glyph take it).</summary>
        [JsonIgnore]
        public FluffyClimbers.Simulation.SpecialLevelType SpecialType
        {
            get { return FluffyClimbers.Simulation.SpecialLevels.TypeOf(Goal == null ? null : Goal.Type, Special); }
        }
    }

    public sealed class ModuleDef
    {
        [JsonProperty("id", Required = Required.Always)] public string Id { get; set; }
        [JsonProperty("name", Required = Required.Always)] public string Name { get; set; }
        [JsonProperty("description", Required = Required.Always)] public string Description { get; set; }
        [JsonProperty("regions", Required = Required.Always)] public List<int> Regions { get; set; }
        [JsonProperty("buildStatus", Required = Required.Always)] public string BuildStatus { get; set; }
    }

    /// <summary>
    /// Gem pack sold for real money (docs/14). The player pays UsdPromo while the launch promotion is on (UsdList is shown crossed out),
    /// UsdList otherwise. Badge is "", "popular" or "best_value".
    /// </summary>
    public sealed class GemPackDef
    {
        [JsonProperty("id", Required = Required.Always)] public string Id { get; set; }
        [JsonProperty("gems", Required = Required.Always)] public int Gems { get; set; }
        [JsonProperty("usdList")] public double UsdList { get; set; }
        [JsonProperty("usdPromo")] public double UsdPromo { get; set; }
        /// <summary>Indian rupee list price (docs/22 4.1); informational until real billing shows the store's localised price.</summary>
        [JsonProperty("inrList")] public int InrList { get; set; }
        /// <summary>True for the packs where the once-only first-purchase double applies (50 to 1,000 gems, docs/22 4.1).</summary>
        [JsonProperty("firstPurchaseDouble")] public bool FirstPurchaseDouble { get; set; }
        [JsonProperty("sku", Required = Required.Always)] public string Sku { get; set; }
        [JsonProperty("badge")] public string Badge { get; set; }
        /// <summary>Legacy fields of the pre-docs/14 manifest (kept so a stale manifest still loads until it is regenerated).</summary>
        [JsonProperty("usd")] public double LegacyUsd { get; set; }
        [JsonProperty("nameKey")] public string LegacyNameKey { get; set; }
    }

    /// <summary>Coin pack bought with gems (docs/14). The price is GemsPromo while the launch promotion is on, GemsList otherwise.</summary>
    public sealed class CoinPackDef
    {
        [JsonProperty("id", Required = Required.Always)] public string Id { get; set; }
        [JsonProperty("coins", Required = Required.Always)] public int Coins { get; set; }
        [JsonProperty("gemsList", Required = Required.Always)] public int GemsList { get; set; }
        [JsonProperty("gemsPromo", Required = Required.Always)] public int GemsPromo { get; set; }
    }

    public sealed class ItemSpritesDef
    {
        [JsonProperty("left", Required = Required.Always)] public string Left { get; set; }
        [JsonProperty("right", Required = Required.Always)] public string Right { get; set; }
    }

    public sealed class ItemPriceDef
    {
        [JsonProperty("gems")] public int? Gems { get; set; }
        [JsonProperty("coins")] public int? Coins { get; set; }
    }

    public sealed class ItemDef
    {
        [JsonProperty("id", Required = Required.Always)] public string Id { get; set; }
        [JsonProperty("slot", Required = Required.Always)] public string Slot { get; set; }
        [JsonProperty("rarity", Required = Required.Always)] public string Rarity { get; set; }
        [JsonProperty("bundle", Required = Required.Always)] public string Bundle { get; set; }
        [JsonProperty("sprites", Required = Required.Always)] public ItemSpritesDef Sprites { get; set; }
        [JsonProperty("price", Required = Required.Always)] public ItemPriceDef Price { get; set; }
        [JsonProperty("tags")] public List<string> Tags { get; set; }
        [JsonProperty("availableFrom")] public string AvailableFrom { get; set; }
        [JsonProperty("availableTo")] public string AvailableTo { get; set; }
    }

    public sealed class RampConfigDef
    {
        [JsonProperty("rampFloors", Required = Required.Always)] public int RampFloors { get; set; }
        [JsonProperty("rampPercent", Required = Required.Always)] public int RampPercent { get; set; }
        [JsonProperty("rampCap", Required = Required.Always)] public int RampCap { get; set; }
        [JsonProperty("playerSpeedShare", Required = Required.Always)] public double PlayerSpeedShare { get; set; }
    }

    public sealed class GeneratorConfigDef
    {
        [JsonProperty("endlessDifficultyFloors", Required = Required.Always)] public int EndlessDifficultyFloors { get; set; }
        [JsonProperty("screenWidthUnits", Required = Required.Always)] public int ScreenWidthUnits { get; set; }
    }

    public sealed class ScoreConfigDef
    {
        [JsonProperty("floorPoints", Required = Required.Always)] public int FloorPoints { get; set; }
        [JsonProperty("comboPointsMultiplier", Required = Required.Always)] public int ComboPointsMultiplier { get; set; }
        [JsonProperty("coinPoints", Required = Required.Always)] public int CoinPoints { get; set; }
    }

    public sealed class EconomyConfigDef
    {
        [JsonProperty("coinsPerGem", Required = Required.Always)] public int CoinsPerGem { get; set; }
        [JsonProperty("replayCoinPercent", Required = Required.Always)] public int ReplayCoinPercent { get; set; }
        [JsonProperty("endlessCoinDailyFullRateRuns", Required = Required.Always)] public int EndlessCoinDailyFullRateRuns { get; set; }
        [JsonProperty("endlessCoinOverCapMultiplier", Required = Required.Always)] public double EndlessCoinOverCapMultiplier { get; set; }
    }

    public sealed class RemoteConfigDef
    {
        [JsonProperty("ramp", Required = Required.Always)] public RampConfigDef Ramp { get; set; }
        [JsonProperty("generator", Required = Required.Always)] public GeneratorConfigDef Generator { get; set; }
        [JsonProperty("score", Required = Required.Always)] public ScoreConfigDef Score { get; set; }
        [JsonProperty("economy", Required = Required.Always)] public EconomyConfigDef Economy { get; set; }
        /// <summary>Optional (weekly leaderboard, Planning/LEADERBOARD-DESIGN.md). Missing = the feature is OFF.</summary>
        [JsonProperty("leaderboard", NullValueHandling = NullValueHandling.Ignore)] public LeaderboardConfigDef Leaderboard { get; set; }
    }

    /// <summary>
    /// Remote config of the weekly leaderboard client. <c>enabled</c> defaults to false: nothing is called, shown or queued until the owner switches it on after the service is deployed.
    /// <c>baseUrl</c> is the Cloud Run URL of the leaderboard service (no trailing slash).
    /// </summary>
    public sealed class LeaderboardConfigDef
    {
        [JsonProperty("enabled")] public bool Enabled { get; set; }
        [JsonProperty("baseUrl")] public string BaseUrl { get; set; }
    }
}
