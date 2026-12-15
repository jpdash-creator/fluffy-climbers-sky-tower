using System;

namespace FluffyClimbers.Simulation
{
    public enum GoalType
    {
        ReachFloor = 0,
        CollectCoins = 1,
        // 2 (ComboChain), 7 (BossChase) and 9 (ComboGates) are reserved: retired goals, the values stay unused.
        NoWallBounce = 3,
        FindHiddenGem = 4,
        Speedrun = 5,
        SurviveWave = 6,
        /// <summary>Rival Race (Final Change 6): reach the top row before the baked ghost rival does (LevelSpec.GhostRowAtTick). A plain reach-the-top level otherwise.</summary>
        RivalRace = 8,
        /// <summary>Sky Hoops (Final Change 6): Value = rings needed, Count = rings in the level; the level height is the explicit Rows (overrides.rows). Cleared at the top with enough rings.</summary>
        SkyHoops = 10
    }

    public enum SignatureKind
    {
        None = 0,
        BounceFlowers = 1,
        BounceCaps = 2,
        DriftingPlatforms = 3,
        StickyGum = 4,
        SwingingGongs = 5
    }

    /// <summary>One region row: signature, content module id, the signature platform kind, hazard-art flag, the set of new special kinds, its generics and whether the signature kind is listed twice. The ORDER inside Set and Generics feeds the RNG: never reorder.</summary>
    public sealed class RegionSetDef
    {
        public readonly SignatureKind Signature;
        public readonly string ModuleId;
        public readonly PlatformKind SignaturePlatform;
        public readonly bool HazardsUseSignatureArt, SignatureListedTwice;
        public readonly PlatformKind[] Set, Generics;
        public RegionSetDef(SignatureKind signature, string moduleId, PlatformKind signaturePlatform, bool hazardArt, bool listedTwice, PlatformKind[] set, PlatformKind[] generics)
        { Signature = signature; ModuleId = moduleId; SignaturePlatform = signaturePlatform; HazardsUseSignatureArt = hazardArt; SignatureListedTwice = listedTwice; Set = set; Generics = generics; }
    }

    /// <summary>Id mapping helpers for content JSON (the Simulation assembly has no JSON dependency); every lookup reads the one region table (<see cref="RegionPlatformSets.Rows"/>).</summary>
    public static class SignatureKinds
    {
        /// <summary>Maps a module id from Content/config/modules.json to a signature. Unknown or null ids give None.</summary>
        public static SignatureKind FromModuleId(string id)
        {
            if (id == null) return SignatureKind.None;
            RegionSetDef[] rows = RegionPlatformSets.Rows;
            for (int i = 0; i < rows.Length; i++) if (rows[i].ModuleId == id) return rows[i].Signature;
            return SignatureKind.None;
        }

        /// <summary>
        /// True when the region's signature art (RegionArt.Signature) shows the hazards. Only the gong region has hazard art; in every other region
        /// the signature art is a friendly platform (mushroom cap, flower, gum) and a wave hazard drawn with it looks like something to land on.
        /// </summary>
        public static bool HazardsUseSignatureArt(SignatureKind kind)
        {
            RegionSetDef d = RegionPlatformSets.DefOf(kind);
            return d != null && d.HazardsUseSignatureArt;
        }

        /// <summary>The platform kind a signature adds to the spine (None for gongs, which are hazards).</summary>
        public static PlatformKind PlatformFor(SignatureKind kind)
        {
            RegionSetDef d = RegionPlatformSets.DefOf(kind);
            return d != null ? d.SignaturePlatform : PlatformKind.Normal;
        }
    }

    /// <summary>
    /// The new special platforms of each region (doc 24: region 1 first, regions 2 to 5 add theirs later by adding a case here, nothing else
    /// in the builder or the endless tower changes). A level or endless tower uses the set of its signature unless LevelSpec.NewPlatforms is set.
    /// </summary>
    public static class RegionPlatformSets
    {
        private static readonly PlatformKind[] NoneSet = new PlatformKind[0];
        private static readonly PlatformKind[] Region1Set =
        {
            PlatformKind.WindPetal, PlatformKind.HiveLift, PlatformKind.SnapDaisy, PlatformKind.Dandelion,
            PlatformKind.ThornBush, PlatformKind.Ladybug, PlatformKind.Seesaw,
            // Final Change 6 (owner-approved 2026-11-25): four new region 1 kinds
            // Glowworm Relay (43) and Silk Snare Web (46) were removed 2026-11-26 (owner: not good; never shipped): ids 43 and 46 are unused.
            PlatformKind.DragonflyDart, PlatformKind.DewdropMirrorLeaf,
            // owner-approved 2026-11-26 (id 62): Clover Swap (a timed pair of slabs, demanding) takes the place of a removed kind (Pollen Puff, id 63, was removed again 2026-11-26)
            PlatformKind.CloverSwap
        };

        /// <summary>
        /// Generic kinds region 1 keeps next to its new set (owner 2026-11-10): the meadow log Crumble (forgiving: it holds for a moment, a
        /// player who keeps moving never falls) and the breeze-drifting Moving platform (a slow, readable timing kind, never a hazard or a
        /// launcher). The harsher generics (Vanishing, Slippery, Sticky) stay out of the first region. Neither is a hazard, so the level 1
        /// tutorial gate (no hazard kinds) leaves them in; level 1 simply gets them from row 3 like every special kind.
        /// </summary>
        private static readonly PlatformKind[] Region1Generics = { PlatformKind.Crumble, PlatformKind.Moving };

        private static readonly PlatformKind[] Region2Set =
        {
            // Fairy Ring (PlatformKind 18) was removed from the plans 2026-11-25 (owner: useless); the enum value and its rules stay so old data and replays still load.
            PlatformKind.SquishCap, PlatformKind.SproutLift, PlatformKind.PuffFloat,
            PlatformKind.OrbitCap, PlatformKind.DizzySpores, PlatformKind.SporePop,
            // Final Change 6 (owner-approved 2026-11-25, ids 47 and 48): Teeter Cap (demanding), Fog Puff Drift (air-field hazard); Spore Funnel (49) was removed 2026-11-26
            PlatformKind.TeeterCap, PlatformKind.FogPuffDrift
        };
        /// <summary>Generic kinds a region keeps next to its new set (doc 30 section 7; region 2: rotting log Crumble and dew moss Slippery).</summary>
        private static readonly PlatformKind[] Region2Generics = { PlatformKind.Crumble, PlatformKind.Slippery };

        private static readonly PlatformKind[] Region3Set =
        {
            PlatformKind.SurfBoostWave, PlatformKind.SandcastleStep, PlatformKind.ClamShellPad, PlatformKind.SinkingRaft,
            PlatformKind.TurtleShuttle, PlatformKind.KelpTangle, PlatformKind.PufferfishPad,
            PlatformKind.MoonJellyChain, PlatformKind.SplittingPier, PlatformKind.UndertowPad, PlatformKind.SeaFoamPad   // Final Change 6 (owner-approved 2026-11-25)
        };
        /// <summary>Region 3 keeps the sand slab Crumble and the sea foam Vanishing, each once; the drifting platform (signature) is listed twice so it stays the most common kind.</summary>
        private static readonly PlatformKind[] Region3Generics = { PlatformKind.Crumble, PlatformKind.Vanishing };

        private static readonly PlatformKind[] Region4Set =
        {
            PlatformKind.CandyBowl, PlatformKind.FlossGlide, PlatformKind.FizzVent, PlatformKind.LicoriceBelt,
            PlatformKind.TaffyStretch, PlatformKind.JellyWobble, PlatformKind.PinwheelGust,
            // Final Change 6 (owner 2026-11-25): four new kinds (ids 54 to 57)
            PlatformKind.MeltingScoop, PlatformKind.CaramelMagnet, PlatformKind.SourSprinklerCannon, PlatformKind.SugarGlassLedge
        };
        /// <summary>Region 4 keeps the sugar crumble Crumble and the icing Slippery next to the sticky gum signature (doc 30 section 11 question 8).</summary>
        private static readonly PlatformKind[] Region4Generics = { PlatformKind.Crumble, PlatformKind.Slippery };

        private static readonly PlatformKind[] Region5Set =
        {
            PlatformKind.BambooFlick, PlatformKind.LanternLift, PlatformKind.KoiStone, PlatformKind.SwingPlank,
            PlatformKind.PagodaRidge, PlatformKind.MalletSmash, PlatformKind.RollingLog,
            PlatformKind.PrayerScrollRunner, PlatformKind.ToriiLintel, PlatformKind.IncenseMistBank, PlatformKind.WaterBambooTipper   // Final Change 6
        };
        /// <summary>Region 5 keeps the paper-screen Vanishing and the rope-bridge Moving (doc 30 section 11 question 8); the swinging gongs are hazard OBJECTS, not a platform kind (the signature adds no platform option).</summary>
        private static readonly PlatformKind[] Region5Generics = { PlatformKind.Moving, PlatformKind.Vanishing };

        /// <summary>The region table: one row per signature, in the order of the regions. Generic rows of the game; a game with other regions supplies its own.</summary>
        public static readonly RegionSetDef[] Rows =
        {
            new RegionSetDef(SignatureKind.BounceFlowers, "mod_bounce_flowers", PlatformKind.Bounce, false, false, Region1Set, Region1Generics),
            new RegionSetDef(SignatureKind.BounceCaps, "mod_bounce_caps", PlatformKind.BounceCap, false, false, Region2Set, Region2Generics),
            new RegionSetDef(SignatureKind.DriftingPlatforms, "mod_drifting_platforms", PlatformKind.Moving, false, true, Region3Set, Region3Generics),   // the drifting signature is listed twice: it stays the most common kind
            new RegionSetDef(SignatureKind.StickyGum, "mod_sticky_gum", PlatformKind.Sticky, false, false, Region4Set, Region4Generics),
            new RegionSetDef(SignatureKind.SwingingGongs, "mod_swinging_gongs", PlatformKind.Normal, true, false, Region5Set, Region5Generics),
        };

        /// <summary>The row of a signature (null for None).</summary>
        public static RegionSetDef DefOf(SignatureKind signature)
        {
            for (int i = 0; i < Rows.Length; i++) if (Rows[i].Signature == signature) return Rows[i];
            return null;
        }

        /// <summary>True when the signature platform of the region is listed twice among the special options (it stays the most common kind).</summary>
        public static bool SignatureListedTwice(SignatureKind signature)
        {
            RegionSetDef d = DefOf(signature);
            return d != null && d.SignatureListedTwice;
        }

        public static PlatformKind[] For(SignatureKind signature)
        {
            RegionSetDef d = DefOf(signature);
            return d != null ? d.Set : NoneSet;
        }

        /// <summary>The generic kinds that join the new set of a region (empty for regions without a new set).</summary>
        public static PlatformKind[] GenericsFor(SignatureKind signature)
        {
            RegionSetDef d = DefOf(signature);
            return d != null ? d.Generics : NoneSet;
        }
    }

    /// <summary>
    /// The one table of the goal types: the lowercase content id, whether Value is the target row (TargetRow) or the level height (RowsFor), and the special level type a goal alone stands for.
    /// Generic piece: a game supplies its own goal rows; the lookups below never test a goal in a switch.
    /// </summary>
    public static class GoalTypes
    {
        /// <summary>One goal row: Id is the lowercase content id; ValueIsTargetRow = Value is the target row; ValueIsRows = Value is also the level height (rows); Special = the special type the goal stands for.</summary>
        public sealed class GoalDef
        {
            public readonly GoalType Type;
            public readonly string Id;
            public readonly bool ValueIsTargetRow, ValueIsRows;
            public readonly SpecialLevelType Special;
            public GoalDef(GoalType type, string id, bool valueIsTargetRow, bool valueIsRows, SpecialLevelType special)
            { Type = type; Id = id; ValueIsTargetRow = valueIsTargetRow; ValueIsRows = valueIsRows; Special = special; }
        }

        // FindHiddenGem (Bug List 6 item 4): Value is the level height, the gem sits half way and the level ends on its row, but the goal is not a row target.
        private static readonly GoalDef[] Defs =
        {
            new GoalDef(GoalType.ReachFloor, "reachfloor", true, true, SpecialLevelType.None),
            new GoalDef(GoalType.CollectCoins, "collectcoins", false, false, SpecialLevelType.None),
            new GoalDef(GoalType.NoWallBounce, "nowallbounce", true, true, SpecialLevelType.NoWallTouch),
            new GoalDef(GoalType.FindHiddenGem, "findhiddengem", false, true, SpecialLevelType.None),
            new GoalDef(GoalType.Speedrun, "speedrun", true, true, SpecialLevelType.None),
            new GoalDef(GoalType.SurviveWave, "survivewave", false, false, SpecialLevelType.None),
            new GoalDef(GoalType.SkyHoops, "skyhoops", false, false, SpecialLevelType.SkyHoops),
            new GoalDef(GoalType.RivalRace, "rivalrace", true, true, SpecialLevelType.RivalRace),
        };

        private static readonly GoalDef Unknown = new GoalDef(GoalType.ReachFloor, "", false, false, SpecialLevelType.None);

        /// <summary>The row of a goal type (a neutral row for the retired values that only decode).</summary>
        public static GoalDef DefOf(GoalType type)
        {
            for (int i = 0; i < Defs.Length; i++) if (Defs[i].Type == type) return Defs[i];
            return Unknown;
        }

        /// <summary>Maps the content JSON goal type string (reachFloor, collectCoins, ...) to GoalType; unknown gives ReachFloor.</summary>
        public static GoalType FromId(string id)
        {
            if (id == null) return GoalType.ReachFloor;
            string lower = id.ToLowerInvariant();
            for (int i = 0; i < Defs.Length; i++) if (Defs[i].Id == lower) return Defs[i].Type;
            return GoalType.ReachFloor;
        }
    }

    public sealed class GoalSpec
    {
        public GoalType Type;
        /// <summary>Target floor for ReachFloor, NoWallBounce, Speedrun, RivalRace.</summary>
        public int Value;
        /// <summary>CollectCoins: coins to collect. SkyHoops: rings in the level.</summary>
        public int Count;
        /// <summary>Speedrun: time limit in seconds.</summary>
        public int TimeSec;
    }

    public sealed class StarSpec
    {
        public const int KindClear = 0;
        public const int KindCoins = 1;
        public const int KindNoRevive = 2;
        public const int KindTime = 3;

        /// <summary>0 clear, 1 coins (Value = coin target), 2 noRevive, 3 time (Value = seconds).</summary>
        public int Kind;
        public int Value;

        public static int KindFromId(string id)
        {
            if (id == null) return KindClear;
            switch (id.ToLowerInvariant())
            {
                case "coins": return KindCoins;
                case "norevive": return KindNoRevive;
                case "time": return KindTime;
                default: return KindClear;
            }
        }
    }

    /// <summary>
    /// Layout targets of one campaign level (owner 2026-11-30 and 2026-12-01, table Planning/FINAL-BUGS-5-TABLE.md), level JSON field "layout" (source table Content/config/level_layouts.json). Inside the level the row gap
    /// grows a little every row, along a curve of two straight pieces (GapMin at row 1, GapMid half way, GapMax at the top row), and the platform width stays for a block of rows and then steps down once
    /// (6, 4, 3, 2), never back up. No random draw: only horizontal positions, platform kinds and the like are random. It replaces the main path's row gap and width, scales the sideways offset and
    /// sets the share of special platforms (all platforms, side platforms included; split equally between the platform categories). Hazards, pickups and scroll speed follow the level's difficulty.
    /// Special rows pick a kind that exists at the row's width (see NOTES.md). Integers only. Null = the old difficulty-driven draws (regions 6 to 30).
    /// </summary>
    public sealed class LayoutSpec
    {
        /// <summary>Lowest allowed row gap, hundredths of a unit (StackRuleTests keeps rows at 1.79 u or more apart).</summary>
        public const int MinGapCenti = 180;

        /// <summary>Row gap next to a platform of 2 u or wider may go this high on a laid-out level and in Endless (owner 2026-12-01), hundredths of a unit.</summary>
        public const int SmallGapCapCenti = 370;

        /// <summary>Row gap of the first and of the top row, hundredths of a unit.</summary>
        public int GapMinCenti, GapMaxCenti;
        /// <summary>Row gap half way up the level, hundredths of a unit (the typical gap); 0 = one straight line from GapMin to GapMax.</summary>
        public int GapMidCenti;
        /// <summary>Share of the level's rows, percent (sum 100), of the 2, 3, 4 and 6 unit blocks; from the bottom: 6, then 4, 3, 2.</summary>
        public int Weight2, Weight3, Weight4, Weight6;
        /// <summary>Sideways offset between rows, percent of the difficulty-driven offset.</summary>
        public int OffsetPercent = 100;
        /// <summary>Share of special platforms (every platform above the start, side platforms included), percent; -1 = not set (the difficulty-driven special ramp, SpecialPlatforms.RowPercent).</summary>
        public int SpecialPercent = -1;

        /// <summary>
        /// The share of its equal part a kind that always reaches two rows up gets (Bamboo Flick, Lantern Lift, Bee Hive Lift; SpecialPlatforms.IsLift), percent. Below 100 only where the level's
        /// "two rows up" target (more important than the equal category split) cannot be met otherwise.
        /// </summary>
        public int LiftPercent = 100;

        /// <summary>Most swinging gongs one attempt of the level holds (level JSON "layout.maxGongs"; owner 2026-12-01, region 5 levels 7, 11 and 13: 5); 0 = no limit.</summary>
        public int MaxGongs;

        /// <summary>Planned gap below row <paramref name="row"/> (1..rows): GapMin to GapMid over the lower half, GapMid to GapMax over the upper half.</summary>
        public Fx GapAt(int row, int rows)
        {
            Fx lo = Fx.FromRatio(GapMinCenti, 100), hi = Fx.FromRatio(GapMaxCenti, 100);
            if (GapMidCenti <= 0) return Ramp(lo, hi, row - 1, rows - 1);
            Fx mid = Fx.FromRatio(GapMidCenti, 100);
            int step = row - 1, steps = rows - 1;
            if (step * 2 <= steps) return Ramp(lo, mid, step * 2, steps);
            return Ramp(mid, hi, step * 2 - steps, steps);
        }

        /// <summary>a + (b - a) * step / steps, clamped to the two ends (raw integer maths).</summary>
        public static Fx Ramp(Fx a, Fx b, int step, int steps)
        {
            if (step <= 0 || steps <= 0) return step <= 0 ? a : b;
            if (step >= steps) return b;
            return Fx.FromRaw(a.Raw + (int)((long)(b.Raw - a.Raw) * step / steps));
        }

        /// <summary>Planned platform width of row <paramref name="row"/> (1..rows): the block of the row.</summary>
        public Fx WidthAt(int row, int rows)
        {
            long pos = (long)(row - 1) * 100;
            long n = rows < 1 ? 1 : rows;
            int acc = Weight6;
            if (Weight6 > 0 && pos < n * acc) return Fx.FromInt(6);
            acc += Weight4;
            if (Weight4 > 0 && pos < n * acc) return Fx.FromInt(4);
            acc += Weight3;
            if (Weight3 > 0 && pos < n * acc) return Fx.FromInt(3);
            return Fx.FromInt(Weight2 > 0 ? 2 : (Weight3 > 0 ? 3 : (Weight4 > 0 ? 4 : 6)));
        }
    }

    /// <summary>Everything the builder needs for one campaign level. Pure data, no JSON.</summary>
    public sealed class LevelSpec
    {
        public const int MinRows = 30;
        public const int DefaultRows = 60;

        public int Seed;
        /// <summary>
        /// Per-attempt seed (0 = none: the base layout of the level, used by tests and the golden hashes). Informational: <see cref="Seed"/> already holds
        /// MixAttemptSeed(base seed, AttemptSeed) when this is set, so the run can be reproduced from (level, AttemptSeed).
        /// </summary>
        public int AttemptSeed;
        /// <summary>The level's own seed when <see cref="AttemptSeed"/> is set (Seed is the mixed layout seed then); unused otherwise.</summary>
        public int BaseSeed;
        /// <summary>The level's own seed whatever the attempt: the collectible gem roll (GemLevels.GemsInLevel) uses it, so every attempt layout holds the same gems.</summary>
        public int LevelSeed { get { return AttemptSeed != 0 ? BaseSeed : Seed; } }

        /// <summary>
        /// Layout seed of one attempt: attempt 0 keeps the level's own seed (the base layout), any other value gives a different, fully
        /// deterministic layout. The builder keeps every difficulty setting of the level (it only draws from the level's ranges), so a new seed
        /// means a different but equally hard layout.
        /// </summary>
        public static int MixAttemptSeed(int baseSeed, int attemptSeed)
        {
            if (attemptSeed == 0) return baseSeed;
            unchecked
            {
                uint z = (uint)baseSeed * 0x9E3779B1u ^ (uint)attemptSeed * 0x85EBCA6Bu;
                z = (z ^ (z >> 16)) * 0x7FEB352Du;
                z = (z ^ (z >> 15)) * 0x846CA68Bu;
                z ^= z >> 16;
                return (int)z;
            }
        }

        /// <summary>A copy of this (base) spec whose layout seed is mixed with <paramref name="attemptSeed"/> (0 returns an identical copy). Call it on the base spec only.</summary>
        public LevelSpec WithAttemptSeed(int attemptSeed)
        {
            LevelSpec c = (LevelSpec)MemberwiseClone();
            c.BaseSeed = LevelSeed;
            c.Seed = MixAttemptSeed(LevelSeed, attemptSeed);
            c.AttemptSeed = attemptSeed;
            return c;
        }

        /// <summary>Effective difficulty d in 0..1 (region offset already applied, see LevelGenerator.EffectiveDifficulty).</summary>
        public Fx Difficulty;
        /// <summary>Layout targets of this campaign level (null = difficulty-driven draws). See <see cref="LayoutSpec"/>.</summary>
        public LayoutSpec Layout;
        /// <summary>Endless and Time Attack: the layout targets per campaign level of the region (index = level, 0 unused); a floor at level N uses entry N. Null or a null entry = difficulty-driven draws.</summary>
        public LayoutSpec[] CycleLayouts;
        /// <summary>
        /// New special platform kinds this level may use (RegionPlatformSets). Null = the set of <see cref="Signature"/>, empty = none.
        /// </summary>
        public PlatformKind[] NewPlatforms;

        public PlatformKind[] ActiveNewPlatforms()
        {
            return NewPlatforms != null ? NewPlatforms : RegionPlatformSets.For(Signature);
        }

        /// <summary>
        /// Difficulty the builder and the scroll use (doc 24, all regions): levels 1 and 2 and endless keep <see cref="Difficulty"/>; from level 3 it never
        /// falls below a floor that rises linearly from SimConfig.RampFloorLevel3Permille (level 3) to RampFloorLevel25Permille (level 25), so every
        /// level from 3 on is clearly harder than the one before, whatever its content value is.
        /// </summary>
        public Fx EffectiveDifficulty(SimConfig cfg)
        {
            if (Endless || LevelIndex < 3) return Difficulty;
            int idx = LevelIndex > LevelsInRegion ? LevelsInRegion : LevelIndex;
            Fx floor = Fx.FromRatio(cfg.RampFloorPermille(idx, LevelsInRegion), 1000);
            return Difficulty > floor ? Difficulty : floor;
        }

        /// <summary>
        /// The effective difficulty of campaign level <paramref name="levelIndex"/> (1..25) in a region with difficulty offset <paramref name="regionOffset"/>,
        /// computed the way the shipped levels get it (content difficulty with the offset applied, then the level 3..25 ramp floor). The endless cycle
        /// uses it for every floor, so a floor at level N has the layout difficulty of the region level N.
        /// </summary>
        public static Fx DifficultyForLevel(SimConfig cfg, int levelIndex, Fx regionOffset, int levelsInRegion = SimConfig.LevelsPerRegion)
        {
            int idx = levelIndex < 1 ? 1 : (levelIndex > levelsInRegion ? levelsInRegion : levelIndex);
            Fx eff = LevelGenerator.EffectiveDifficulty(Fx.FromRatio(cfg.ContentDifficultyPermille(idx, levelsInRegion), 1000), regionOffset);
            if (idx < 3) return eff;
            Fx floor = Fx.FromRatio(cfg.RampFloorPermille(idx, levelsInRegion), 1000);
            return eff > floor ? eff : floor;
        }

        /// <summary>Level number inside the region, 1..25 (regions 6 to 30 still have 15 until they are migrated). Drives the signature template (1-2 none, 3 gentle, 4+ normal).</summary>
        public int LevelIndex = 1;
        /// <summary>0 simple, 1 medium, 2 hard, 3 complex, 4 highly complex.</summary>
        public int Class;
        public GoalSpec Goal = new GoalSpec();
        public StarSpec[] Stars = new StarSpec[0];
        public SignatureKind Signature;
        /// <summary>Campaign scroll ramp: scroll speed grows with the row, clamped to SimConfig.CampaignRampCapPercent.</summary>
        public bool Ramp;
        /// <summary>
        /// Rule of a special level that is not a goal (owner Final Change 1, 2026-11-22; level JSON field "special"): NoPowerUps, OneLife or KeepMoving, None otherwise.
        /// The goal-based special types (No Wall Touch, Sky Hoops, Rival Race) are NOT stored here; ask <see cref="SpecialLevels.TypeOf(LevelSpec)"/> for the type of a level.
        /// The rule never changes the layout (the builder does not read it); the simulation enforces it (Sim.NoPowerUps / OneLife / KeepMoving).
        /// </summary>
        public SpecialLevelType Special;
        /// <summary>No Power-ups level: the simulation ignores every power-up and hero-power input bit.</summary>
        public bool NoPowerUps { get { return !Endless && Special == SpecialLevelType.NoPowerUps; } }
        /// <summary>One Life level: Sim.Revive refuses and the Safety Net is off, one fall ends the run.</summary>
        public bool OneLife { get { return !Endless && Special == SpecialLevelType.OneLife; } }
        /// <summary>Keep Moving level: more than SimConfig.KeepMovingLimitTicks on one platform ends the run.</summary>
        public bool KeepMoving { get { return !Endless && Special == SpecialLevelType.KeepMoving; } }
        /// <summary>
        /// Rival Race (Final Change 6): the baked ghost path, the ghost's row every <see cref="RivalRace.SampleTicks"/> (30) ticks from the player's first jump at the Normal ghost pace (RivalRace.BakedPacePercent),
        /// first value 0, last value = the target row. Level JSON field ghostRowAtTick, written by Tools/content_cli/bake_rival.py (from a LevelBot run, see RivalRace). Null on every other level;
        /// LevelBuilder copies it into LevelData (part of the level hash) and the Sim runs the race only when it is set.
        /// </summary>
        public int[] GhostRowAtTick;
        /// <summary>
        /// Sprint and Rest rule (owner Final Change 6, 2026-11-25), carried by the level JSON field "special" (<see cref="Special"/> = SprintRest, set by the content factory).
        /// <see cref="SprintRestRule"/> is a plain override flag for tests and tools that build a spec by hand. It changes no level that does not carry the rule (golden hashes).
        /// SprintRest: an 8 u shelter every 25 floors holds the danger line up to 3 s once, then it is 15 percent faster (builder + Sim). (Boss Rise was removed 2026-11-26.)
        /// </summary>
        public bool SprintRestRule;
        public bool SprintRest { get { return !Endless && (SprintRestRule || Special == SpecialLevelType.SprintRest); } }
        /// <summary>Explicit platform rows above the start; 0 = derive with RowsFor().</summary>
        public int Rows;
        /// <summary>Endless mode (EndlessTower): no goal, the Goal field is a never-reached placeholder. Campaign specs leave this false.</summary>
        public bool Endless;
        /// <summary>Endless only: a Time Attack tower. Its floor f has the difficulty of campaign level 9 + ceil(f / 100), at most the top level (floor 1 = level 10); see EndlessTower.LevelForFloorTimeAttack. Prefix stable and replayable from the seed like every endless tower.</summary>
        public bool TimeAttack;
        /// <summary>Endless only: the region's difficulty offset (0..0.25) and the floor where difficulty reaches 1 (remote config, 400).</summary>
        public Fx RegionOffset;
        public int EndlessDifficultyFloors = 400;
        /// <summary>Levels of the region this spec belongs to: 25 by the Bug List 6 rule (regions 1 to 5), 15 for the regions 6 to 30 until they are migrated (LevelSpecFactory sets it from the region's level count). It decides the top level (gem level, ramp anchors) and the endless cycle.</summary>
        public int LevelsInRegion = SimConfig.LevelsPerRegion;
        public bool IsTopLevel { get { return LevelIndex == LevelsInRegion; } }

        /// <summary>
        /// Number of platform rows (top row index). Rule: an explicit Rows wins; ReachFloor and Speedrun
        /// use Goal.Value; every other goal uses 60 (DefaultRows). The result is never below 30 (MinRows).
        /// </summary>
        public int RowsFor()
        {
            int rows = Rows;
            if (rows <= 0)
            {
                rows = GoalTypes.DefOf(Goal.Type).ValueIsRows && Goal.Value > 0 ? Goal.Value : DefaultRows;   // a hidden gem level has Goal.Value rows too (the gem sits half way, the level ends on its row)
            }
            return rows < MinRows ? MinRows : rows;
        }

        /// <summary>Target row of the goal for the row-based goals (the top row for the others).</summary>
        public int TargetRow()
        {
            return GoalTypes.DefOf(Goal.Type).ValueIsTargetRow && Goal.Value > 0 ? Goal.Value : RowsFor();
        }
    }
}
