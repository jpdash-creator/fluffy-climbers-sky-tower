using System;
using System.Collections.Generic;

namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// Endless mode world (owner decision 2026-10-20): a tower of one region's look and platform rules that never ends.
    /// Rows are generated one after the other from the seed, so the tower is PREFIX STABLE: generating more rows never changes
    /// the rows that exist already (the Sim keeps platform ids, and a run can be replayed from the seed alone).
    /// The tower grows in chunks of ChunkRows rows; after each growth <see cref="Data"/> is a fresh snapshot (new arrays), and the
    /// caller builds a new Sim from it and calls <see cref="Sim.GrowState"/>. Growth happens once per chunk, never per frame.
    /// Same row geometry and reach rules as LevelBuilder (generated rows only): no goal, no stars, no chunks, no pickups.
    ///
    /// LEVELS BY FLOOR (owner 2026-12-01): <see cref="LevelForFloor(int, int)"/>, ONE pure function floor -> level. Floors 1-2500 are levels 1..25 of 100 floors each; above that levels 16..25 loop for ever.
    /// A 100-floor block at level N plays like campaign level N: difficulty d (LevelSpec.DifficultyForLevel), width blocks and gap curve over its 100 floors (LayoutSpec), special share and category split
    /// (SpecialPlatforms.Plan over the block), hazard spacing, kind list, gong density and scroll speed (<see cref="ScrollLevelForFloor"/>, looping too). Floor n is row n.
    /// Towers without layouts (regions 6 to 30) keep the older per-row draws and hold their top level.
    /// </summary>
    public sealed class EndlessTower
    {
        /// <summary>Special share from which a shared floor limits its extra platforms (one special per row, 2026-12-02).</summary>
        private const int HighShareFloors = 50;
        /// <summary>How far (hundredths of a platform) a block must be behind its share before a plain extra is left out.</summary>
        private const int DilutionSlack = 250;
        /// <summary>A mover on a high-share floor gets no plain neighbour while its block is this far (hundredths of a platform) behind its share.</summary>
        private const int MoverMateSlack = 100;
        /// <summary>Most plain extras one 100-floor block leaves out.</summary>
        private const int DilutionMax = 3;
        /// <summary>Rows added per growth step.</summary>
        public const int ChunkRows = 40;
        /// <summary>The tower is kept this many rows above the player.</summary>
        public const int LookaheadRows = 60;
        /// <summary>
        /// Cap of a FLAT (non-<see cref="Stream"/>) tower: Q16.16 holds about 32000 u and a row is at most 4.2 u, so a tower that never re-bases must stop at row 7000
        /// (tests and golden hashes build flat towers). The PLAYED tower is a Stream tower owned by <see cref="EndlessWorld"/>: it re-bases its heights (and the
        /// running state with them), so it has no cap and reaches floor 100000 and far beyond (owner 2026-11-05, "Fix the limit now").
        /// </summary>
        public const int MaxRows = 7000;

        // ---- the endless cycle (owner 2026-11-05) ----
        /// <summary>Floors per difficulty step.</summary>
        public const int FloorsPerLevel = 100;
        /// <summary>The highest level (campaign level 25).</summary>
        public const int MaxLevel = 25;
        /// <summary>Levels of the regions 6 to 30 until they are migrated.</summary>
        public const int LegacyLevels = 15;

        /// <summary>First level of the loop above the first climb (levels LoopStartLevel..25 repeat for ever).</summary>
        public const int LoopStartLevel = 16;

        /// <summary>First climb length in floors for a region of <paramref name="levels"/> levels.</summary>
        public static int FirstClimbFloors(int levels) { return levels * FloorsPerLevel; }

        /// <summary>The owner's planned end of the tower; the rules simply go on beyond it.</summary>
        public const int PlannedLastFloor = 100000;

        /// <summary>
        /// The campaign level (1..15) whose difficulty the endless floor <paramref name="floor"/> (= row, 1-based; the start platform is floor 0) uses.
        /// Pure, allocation free, defined for every int.
        /// </summary>
        public static int LevelForFloor(int floor)
        {
            return LevelForFloor(floor, MaxLevel);
        }

        /// <summary>LevelForFloor for a region of <paramref name="levels"/> levels (25, or the legacy 15, which holds its top level).</summary>
        public static int LevelForFloor(int floor, int levels)
        {
            if (floor <= 1) return 1;
            if (floor <= FirstClimbFloors(levels)) return (floor - 1) / FloorsPerLevel + 1;
            if (levels < MaxLevel) return levels;
            return LoopStartLevel + (floor - FirstClimbFloors(levels) - 1) / FloorsPerLevel % (levels - LoopStartLevel + 1);
        }

        /// <summary>
        /// The level whose scroll speed a floor uses: the same as <see cref="LevelForFloor(int, int, bool)"/> (owner 2026-12-01: above floor 2500 the speed loops with levels 16 to 25, back to level 16's
        /// speed and up again; Time Attack the same). Regions without 25 levels hold their top level.
        /// </summary>
        public static int ScrollLevelForFloor(int floor, int levels, bool timeAttack)
        {
            return LevelForFloor(floor, levels, timeAttack);
        }

        /// <summary>Time Attack (owner Bug List 8 item 3): floor 1 of the run has the difficulty of campaign level 10, one level more per 100 floors, level 25 held for ever after.</summary>
        public const int TimeAttackStartLevel = 10;
        /// <summary>The floor offset of a Time Attack tower: floor f plays like endless floor f + 900 (level 10 = floors 901 to 1000), clamped to the top level.</summary>
        public const int TimeAttackFloorOffset = (TimeAttackStartLevel - 1) * FloorsPerLevel;

        /// <summary>
        /// LevelForFloor of a Time Attack tower: LevelForFloor read at floor + TimeAttackFloorOffset (levels 10 to <paramref name="levels"/>, 100 floors each, then the same loop as Endless).
        /// Pure, allocation free, prefix stable, defined for every int.
        /// </summary>
        public static int LevelForFloorTimeAttack(int floor, int levels)
        {
            long f = (floor < 1 ? 1L : (long)floor) + TimeAttackFloorOffset;
            return LevelForFloor(f > int.MaxValue ? int.MaxValue : (int)f, levels);
        }

        /// <summary>LevelForFloor of a normal endless tower, or of a Time Attack tower when <paramref name="timeAttack"/> is set.</summary>
        public static int LevelForFloor(int floor, int levels, bool timeAttack)
        {
            return timeAttack ? LevelForFloorTimeAttack(floor, levels) : LevelForFloor(floor, levels);
        }

        /// <summary>Position of a floor inside its 100-floor level step, 1..100 (floor 0 counts as 1).</summary>
        public static int PositionInLevel(int floor)
        {
            return floor <= 1 ? 1 : (floor - 1) % FloorsPerLevel + 1;
        }

        /// <summary>Recovers the region offset from the base difficulty of an endless run (spec.Difficulty = EffectiveDifficulty(StartBase, offset)).</summary>
        public static Fx OffsetFromStartDifficulty(Fx difficulty)
        {
            Fx start = StartBase;
            if (difficulty <= start) return Fx.Zero;
            Fx off = (difficulty - start) / (Fx.One - start);
            return off > Fx.One ? Fx.One : off;
        }

        /// <summary>Content difficulty of campaign level 1 (0.05): the base the endless run starts from.</summary>
        public static readonly Fx StartBase = Fx.FromRatio(5, 100);

        private readonly SimConfig cfg;
        private readonly LevelSpec spec;
        private Rng rng;
        private Rng hazRng;
        private readonly List<Platform> plats;
        private readonly List<Hazard> hazards = new List<Hazard>();

        private int row;                 // last generated row
        private Fx prevX, prevW, prevY;  // spine platform of the last row
        private PlatformKind prevKind;
        private int pattern, patternLeft;
        private readonly SignatureKind signature;
        private readonly int levels;
        private readonly bool timeAttack;
        private readonly PlatformKind sigKind;
        // Region special platforms (doc 24): own Rng stream, so the base geometry of the tower is independent of them; prefix stable like the rest.
        private Rng specRng;
        /// <summary>Per campaign level 1..15: the layout difficulty (index 0 unused).</summary>
        private readonly Fx[] levelD = new Fx[MaxLevel + 1];
        /// <summary>Per campaign level: the kinds a special row may draw (the region's level-N list).</summary>
        private readonly PlatformKind[][] levelOptions = new PlatformKind[MaxLevel + 1][];
        private int lastHazardRow = -1000;
        private int prevDir;
        /// <summary>Final Change 6, region 1: swing / dart length of the previous platform.</summary>
        private Fx prevAmp;
        // laid-out towers (owner 2026-12-01): the special plan of the current 100-floor block and the running counts the side platforms balance against
        private int planBlock = -1, blockPlatforms, blockSpecials, blockLeftOut;
        private PlatformKind[] blockPlan;
        private readonly int[] blockCategory = new int[PlatformKinds.CategoryCount];
        private readonly int[] blockUsed = new int[64];
        private readonly List<int> sidePool = new List<int>(32);
        private Rng sideRng;
        private static readonly bool[] NoLocks = new bool[FloorsPerLevel + 3];
        // scratch buffers (no allocation per row)
        private readonly int[] pool = new int[32];
        private readonly Fx[] usedX = new Fx[4];
        private readonly Fx[] usedW = new Fx[4];

        // ---- stream mode (generation beyond the Q16.16 range) ----
        /// <summary>
        /// Mode for towers beyond <see cref="MaxRows"/>: when the stored heights pass <see cref="RebaseAtYRaw"/> the oldest rows are dropped
        /// and every height is shifted down (the dropped amount is kept in <see cref="OriginYRaw"/>), so memory stays small and no coordinate overflows.
        /// <see cref="Data"/> is then only the recent window (platform and gong ids restart at 0 after a re-base; Platform.Row stays the ABSOLUTE floor).
        /// A running Sim state follows a re-base through <see cref="Sim.ShiftState"/> with the deltas of <see cref="DroppedPlatforms"/>, <see cref="DroppedHazards"/>
        /// and <see cref="OriginYRaw"/>; <see cref="EndlessWorld"/> does exactly that for the game.
        /// </summary>
        public bool Stream;
        /// <summary>Stream mode: re-base when the top height passes this (default 12000 u).</summary>
        public int RebaseAtYRaw = Fx.FromInt(12000).Raw;
        /// <summary>Stream mode: rows kept below the top after a re-base.</summary>
        public const int KeepRows = 200;
        /// <summary>Total height (raw Q16.16) removed by re-bases; absolute height = OriginYRaw + stored height.</summary>
        public long OriginYRaw { get; private set; }
        /// <summary>Total platforms and gongs dropped from the bottom of the window by re-bases (window id = absolute generation index - this).</summary>
        public int DroppedPlatforms { get; private set; }
        public int DroppedHazards { get; private set; }
        /// <summary>Number of re-bases so far.</summary>
        public int Rebases { get; private set; }
        /// <summary>A re-base never drops a row at or above this one (default: no limit). EndlessWorld sets it from the player's platform, so the player's ground always survives.</summary>
        public int ProtectRow = int.MaxValue;
        /// <summary>Test hook: when above 0, a re-base is also forced whenever this many rows were generated since the last one.</summary>
        public int RebaseEveryRows;
        private int lastRebaseRow;
        private ulong fp = 14695981039346656037UL;
        private readonly List<long> milestones = new List<long>();

        /// <summary>Rolling hash of everything generated so far (absolute heights), independent of re-bases and snapshots: equal for equal prefixes.</summary>
        public long Fingerprint { get { return (long)fp; } }
        /// <summary>Fingerprint after every 1000th row (index 0 = row 1000), for prefix-stability checks of very long towers.</summary>
        public IList<long> Milestones { get { return milestones; } }

        /// <summary>Latest snapshot. Replaced (new arrays) after every growth; compare <see cref="Version"/> to detect it.</summary>
        public LevelData Data { get; private set; }
        public int Version { get; private set; }
        public int TopRow { get { return row; } }
        public LevelSpec Spec { get { return spec; } }

        public EndlessTower(SimConfig cfg, LevelSpec spec) : this(cfg, spec, ChunkRows + LookaheadRows)
        {
        }

        public EndlessTower(SimConfig cfg, LevelSpec spec, int initialRows)
        {
            this.cfg = cfg;
            this.spec = spec;
            signature = spec.Signature;
            levels = spec.LevelsInRegion;
            timeAttack = spec.TimeAttack;
            sigKind = SignatureKinds.PlatformFor(spec.Signature);
            rng = new Rng(spec.Seed);
            hazRng = new Rng(spec.Seed ^ 0x5A3C9E17);
            specRng = new Rng(spec.Seed ^ 0x6A09E667);
            sideRng = new Rng(spec.Seed ^ 0x51DE5EED);
            for (int n = 1; n <= levels; n++)
            {
                levelD[n] = LevelSpec.DifficultyForLevel(cfg, n, spec.RegionOffset, levels);
                levelOptions[n] = OptionsForLevel(spec, n);
            }
            plats = new List<Platform>(512);

            Platform start = new Platform();
            start.Id = 0;
            start.Row = 0;
            start.Kind = PlatformKind.Normal;
            start.X = cfg.ScreenWidth / 2;
            start.Y = Fx.Zero;
            start.Width = cfg.ScreenWidth;
            plats.Add(start);
            prevX = start.X;
            prevW = start.Width;
            prevY = Fx.Zero;
            prevKind = PlatformKind.Normal;
            row = 0;
            GenerateTo(initialRows);
        }

        /// <summary>
        /// The spec of an endless run. Difficulty is the scroll-pressure difficulty of the run start (the region offset applied to the base of campaign
        /// level 1, 0.05); the layout difficulty per row comes from the offset and the level of the floor (LevelForFloor, DifficultyAt).
        /// <paramref name="difficultyFloors"/> is kept for the remote config but no longer used: the old 400-floor ramp is replaced by the endless cycle.
        /// </summary>
        public static LevelSpec MakeSpec(int seed, Fx regionOffset, SignatureKind signature, int difficultyFloors, int levelsInRegion = SimConfig.LevelsPerRegion, bool timeAttack = false, LayoutSpec[] cycleLayouts = null)
        {
            LevelSpec spec = new LevelSpec();
            spec.CycleLayouts = cycleLayouts;
            spec.Seed = seed;
            spec.Endless = true;
            spec.TimeAttack = timeAttack;
            spec.LevelsInRegion = levelsInRegion;
            spec.RegionOffset = regionOffset;
            spec.EndlessDifficultyFloors = difficultyFloors < 1 ? 400 : difficultyFloors;
            spec.Difficulty = LevelGenerator.EffectiveDifficulty(StartBase, regionOffset);
            spec.LevelIndex = 4;
            spec.Signature = signature;
            spec.Goal = new GoalSpec { Type = GoalType.ReachFloor, Value = int.MaxValue };
            return spec;
        }

        /// <summary>The layout targets of campaign level <paramref name="level"/> in this run, null when the region has none (difficulty-driven draws).</summary>
        public LayoutSpec LayoutFor(int level)
        {
            return spec.CycleLayouts != null && level >= 0 && level < spec.CycleLayouts.Length ? spec.CycleLayouts[level] : null;
        }

        /// <summary>The kinds a special row of campaign level <paramref name="level"/> may carry in this region: exactly SpecialPlatforms.Options of that level (level 1 has no hazard types).</summary>
        public static PlatformKind[] OptionsForLevel(LevelSpec spec, int level)
        {
            if (spec.Signature == SignatureKind.None && spec.ActiveNewPlatforms().Length == 0) return new PlatformKind[0];
            LevelSpec ls = new LevelSpec();
            ls.Signature = spec.Signature;
            ls.NewPlatforms = spec.NewPlatforms;
            ls.Goal = spec.Goal;
            ls.LevelIndex = level;
            return SpecialPlatforms.Options(ls, SignatureKinds.PlatformFor(spec.Signature));
        }

        /// <summary>All kinds an endless row may carry in the region (the level 15 list, which is the union of the lists of all levels).</summary>
        public static PlatformKind[] EndlessOptions(LevelSpec spec, PlatformKind sig)
        {
            return OptionsForLevel(spec, spec.LevelsInRegion);
        }

        /// <summary>Floor from which <paramref name="kind"/> may appear in the endless tower of <paramref name="spec"/> (the start of the first level whose list has it), or -1 when the region does not use it.</summary>
        public static int KindUnlockFloor(SimConfig cfg, LevelSpec spec, PlatformKind kind)
        {
            for (int n = 1; n <= spec.LevelsInRegion; n++)
            {
                PlatformKind[] o = OptionsForLevel(spec, n);
                for (int i = 0; i < o.Length; i++) if (o[i] == kind) return (n - 1) * FloorsPerLevel;
            }
            return -1;
        }

        /// <summary>Builds a tower with exactly <paramref name="rows"/> rows (tests and golden hashes).</summary>
        public static LevelData BuildFixed(SimConfig cfg, LevelSpec spec, int rows)
        {
            EndlessTower t = new EndlessTower(cfg, spec, rows);
            return t.Data;
        }

        public Sim CreateSim()
        {
            return new Sim(cfg, Data, spec.Difficulty, true, false);
        }

        /// <summary>Layout difficulty of a row, 0..1: the difficulty of the campaign level LevelForFloor(r) in this region (offset applied).</summary>
        public Fx DifficultyAt(int r)
        {
            return levelD[LevelForFloor(r, levels, timeAttack)];
        }

        /// <summary>Grows the tower (in whole chunks) until it reaches <paramref name="playerRow"/> + LookaheadRows. True when it grew.</summary>
        public bool EnsureAhead(int playerRow)
        {
            int need = playerRow + LookaheadRows;
            if (row >= need || (!Stream && row >= MaxRows)) return false;
            int target = row;
            while (target < need) target += ChunkRows;
            GenerateTo(target);
            return true;
        }

        /// <summary>Stack rule (LevelBuilder.MaxPerWindow): optional platforms only while the 3 u window ending at y holds at most MaxPerWindow - 2.</summary>
        private bool OptionalFits(Fx y)
        {
            return OptionalFits(y, 2);
        }

        /// <summary>Stack rule with <paramref name="slots"/> new platforms: the window ending at y holds at most MaxPerWindow - slots others (a Clover Swap pair takes 3: the pair plus the next spine platform).</summary>
        private bool OptionalFits(Fx y, int slots)
        {
            int n = 0;
            for (int i = plats.Count - 1; i >= 0; i--)
            {
                Fx py = plats[i].Y;
                if (py < y - LevelBuilder.WindowHeight) break;
                if (py <= y) n++;
            }
            return n <= LevelBuilder.MaxPerWindow - slots;
        }

        private static int PercentLerp(int easy, int hard, Fx d)
        {
            return Fx.Lerp(Fx.FromInt(easy), Fx.FromInt(hard), d).FloorToInt();
        }

        /// <summary>Generates rows up to and including <paramref name="target"/> (capped at MaxRows unless Stream) and publishes a new snapshot.</summary>
        public void GenerateTo(int target)
        {
            if (!Stream && target > MaxRows) target = MaxRows;
            if (target <= row) return;
            while (row < target)
            {
                AddRow(row + 1);
                if (Stream && (prevY.Raw > RebaseAtYRaw || (RebaseEveryRows > 0 && row - lastRebaseRow >= RebaseEveryRows))) Rebase();
            }
            LevelData d = new LevelData();
            d.Platforms = plats.ToArray();
            d.Hazards = hazards.ToArray();
            d.Rows = row;
            d.EndlessLevels = levels;
            d.EndlessTimeAttack = timeAttack;
            d.EndlessOffset = spec.RegionOffset;
            d.HasEndlessOffset = true;
            Data = d;
            Version++;
        }

        /// <summary>Test hook: re-bases right now (Stream mode only; drops everything below TopRow - KeepRows, never a protected row). Call <see cref="GenerateTo"/> or EndlessWorld.Grow afterwards to publish it.</summary>
        public void RebaseNow()
        {
            if (Stream) Rebase();
        }

        /// <summary>Stream mode: drops the rows below TopRow - KeepRows (never a protected row) and shifts every stored height down, so Q16.16 never overflows.</summary>
        private void Rebase()
        {
            int keepFromRow = row - KeepRows;
            if (ProtectRow < keepFromRow) keepFromRow = ProtectRow;
            int k = 0;
            while (k < plats.Count && plats[k].Row < keepFromRow) k++;
            if (k == 0 || k >= plats.Count) return;
            int shift = plats[k].Y.Raw;
            plats.RemoveRange(0, k);
            DroppedPlatforms += k;
            for (int i = 0; i < plats.Count; i++)
            {
                Platform p = plats[i];
                p.Id = i;
                p.Y = Fx.FromRaw(p.Y.Raw - shift);
                plats[i] = p;
            }
            int h = 0;
            while (h < hazards.Count && hazards[h].Y.Raw < shift) h++;
            hazards.RemoveRange(0, h);
            DroppedHazards += h;
            for (int i = 0; i < hazards.Count; i++)
            {
                Hazard z = hazards[i];
                z.Id = i;
                z.Y = Fx.FromRaw(z.Y.Raw - shift);
                hazards[i] = z;
            }
            prevY = Fx.FromRaw(prevY.Raw - shift);
            OriginYRaw += shift;
            Rebases++;
            lastRebaseRow = row;
        }

        private void MixFp(long v)
        {
            unchecked { fp = (fp ^ (ulong)v) * 1099511628211UL; }
        }

        private void AddRow(int r)
        {
            Fx screen = cfg.ScreenWidth;
            Fx half = cfg.PlayerHalfWidth;
            Fx maxGap = cfg.LayoutMaxJumpHeight() * 9 / 10;
            int level = LevelForFloor(r, levels, timeAttack);
            Fx d = levelD[level];

            Fx widthEasyLo = Fx.FromInt(6), widthEasyHi = Fx.FromInt(8);
            Fx widthHardLo = Fx.FromRatio(16, 10), widthHardHi = Fx.FromRatio(24, 10);
            Fx gapEasyLo = Fx.FromInt(2), gapEasyHi = Fx.FromInt(3);
            Fx gapHardLo = Fx.FromRatio(38, 10), gapHardHi = Fx.FromRatio(52, 10);
            Fx offEasyLo = Fx.Zero, offEasyHi = Fx.FromRatio(2, 5);
            Fx offHardLo = Fx.FromRatio(1, 5), offHardHi = Fx.FromRatio(9, 10);
            Fx jitterLo = Fx.FromRatio(85, 100), jitterHi = Fx.FromRatio(115, 100);
            Fx minWidth = Fx.FromRatio(14, 10);
            Fx maxWidth = Fx.FromRatio(95, 10);

            if (r > LevelGenerator.FixedRows && patternLeft <= 0)
            {
                pattern = rng.Next(3);
                patternLeft = rng.Range(6, 11);
            }
            patternLeft--;
            int rowPattern = r > LevelGenerator.FixedRows ? pattern : 0;

            LayoutSpec layout = LayoutFor(level);
            int rampFloor = r > int.MaxValue - TimeAttackFloorOffset ? r : r + (timeAttack ? TimeAttackFloorOffset : 0);
            bool ramped = layout != null;
            int pos = PositionInLevel(rampFloor);   // a block of 100 floors plays like its level: width blocks and gap curve over the block
            bool shared = ramped && layout.SpecialPercent >= 0 && levelOptions[level].Length > 0;
            if (shared && (rampFloor - 1) / FloorsPerLevel != planBlock) PlanBlock((rampFloor - 1) / FloorsPerLevel, level, layout);
            Fx gap = rng.Range(Fx.Lerp(gapEasyLo, gapHardLo, d), Fx.Lerp(gapEasyHi, gapHardHi, d));
            if (ramped) gap = layout.GapAt(pos, FloorsPerLevel);
            gap = Fx.Min(gap, cfg.NormalGapMax);
            if (prevKind == PlatformKind.Sticky) gap = Fx.Min(gap, cfg.StickyNextGapMax);
            bool afterBounce = PlatformKinds.IsBouncePad(prevKind) || prevKind == PlatformKind.MoonJellyChain;   // Final Change 6: a lone jelly pad launches; the next row stays close
            if (afterBounce) gap = Fx.Min(gap, cfg.BounceNextGapMax);

            // Special platforms of the row: the region's level-N list at the level-N share (the first fixed rows stay plain).
            PlatformKind kind = PlatformKind.Normal;
            if (shared)
            {
                if (r > LevelGenerator.FixedRows) kind = blockPlan[pos];
                if (PlatformKinds.IsHazardType(kind)) lastHazardRow = r;
            }
            else if (levelOptions[level].Length > 0)
            {
                if (r > LevelGenerator.FixedRows) kind = PickSpecial(r, level);
            }
            else if (sigKind != PlatformKind.Normal && r > LevelGenerator.FixedRows && level >= 3)
            {
                int sigShare = level == 3 ? cfg.SignatureIntroPercent : PercentLerp(cfg.SignatureBasePercent, cfg.SignatureMaxPercent, d);
                if (sigShare > cfg.SignatureMaxPercent) sigShare = cfg.SignatureMaxPercent;
                if (sigShare > 0 && rng.Next(100) < sigShare) kind = sigKind;
            }
            if (afterBounce && PlatformKinds.IsBouncePad(kind)) kind = PlatformKind.Normal;

            Fx w = rng.Range(Fx.Lerp(widthEasyLo, widthHardLo, d), Fx.Lerp(widthEasyHi, widthHardHi, d));
            w = w * rng.Range(jitterLo, jitterHi);
            if (rowPattern == 1) w = rng.Range(Fx.Lerp(Fx.FromRatio(26, 10), Fx.FromRatio(15, 10), d), Fx.Lerp(Fx.FromRatio(32, 10), Fx.FromRatio(24, 10), d));
            else if (rowPattern == 2) w = rng.Range(Fx.FromRatio(28, 10), Fx.FromRatio(40, 10));
            w = Fx.Clamp(w, minWidth, maxWidth);
            if (ramped) w = layout.WidthAt(pos, FloorsPerLevel);
            Fx plannedW = w;
            if (kind == PlatformKind.Moving && w > cfg.DriftMaxWidth) w = cfg.DriftMaxWidth;
            if (PlatformKinds.IsRegionNew(kind)) w = SpecialPlatforms.ConstrainWidth(cfg, kind, w, level);
            w = LevelBuilder.SnapWidth(w, kind);   // only painted widths exist (owner 2026-10-24: endless follows the campaign rules, no stretching)
            if (kind == PlatformKind.Moving && w > cfg.DriftMaxWidth) w = Fx.FromInt(2);
            gap = Fx.Min(gap, ramped ? LevelBuilder.LayoutGapCap(maxGap, Fx.Min(w, prevW)) : LevelBuilder.SmallPlatformGapCap(maxGap, Fx.Min(w, prevW)));
            gap = SpecialPlatforms.ConstrainGap(cfg, kind, prevKind, gap);
            Fx y = prevY + gap;

            Fx jm = prevKind == PlatformKind.Sticky ? cfg.StickyJumpMultiplier : Fx.One;
            if (prevKind == PlatformKind.UndertowPad) jm = cfg.UndertowReachFactor;   // layout rule only (Undertow Pad has no physics of its own since 2026-11-27; kept so layouts do not change)
            Fx offFrac = rng.Range(Fx.Lerp(offEasyLo, offHardLo, d), Fx.Lerp(offEasyHi, offHardHi, d));
            if (layout != null) offFrac = offFrac * layout.OffsetPercent / 100;
            Fx dx = offFrac * screen;
            Fx dxLimit = cfg.LayoutMaxReachDx(gap, jm) * 6 / 10 + (prevW + w) / 2 + half;
            if (afterBounce) dxLimit = Fx.Min(dxLimit, cfg.BounceNextDxMax + (prevW + w) / 2);
            if (prevKind == PlatformKind.IncenseMistBank) dxLimit = Fx.Min(dxLimit, cfg.MistNextDxMax + (prevW + w) / 2);   // Final Change 6: a damped jump reaches less
            dx = Fx.Min(dx, dxLimit);

            int dir = rng.Next(2) == 0 ? -1 : 1;
            Fx lo = w / 2, hi = screen - w / 2;
            if (rowPattern == 2)
            {
                dir = prevX < screen / 2 ? 1 : -1;
                dx = Fx.Max(dx, layout != null ? screen / 3 * layout.OffsetPercent / 100 : screen / 3);
                dx = Fx.Min(dx, dxLimit);
            }
            if (prevKind == PlatformKind.CloverSwap) dx = Fx.Min(dx, Fx.Max(Fx.Zero, dxLimit - prevAmp));   // a Clover Swap pair: prevX is its centre, prevAmp the half distance between the homes
            Fx x = prevX + dx * dir;
            if (x < lo || x > hi) x = prevX - dx * dir;
            x = Fx.Clamp(x, lo, hi);
            if (prevKind == PlatformKind.Dandelion && prevDir != 0) x = SpecialPlatforms.DandelionNextX(cfg, ref specRng, prevX, prevDir, w, screen);
            if (prevKind == PlatformKind.LicoriceBelt && prevDir != 0) x = SpecialPlatforms.BeltNextX(prevX, prevDir, dx, w, screen);
            if (prevKind == PlatformKind.BambooFlick && prevDir != 0) x = SpecialPlatforms.FlickNextX(cfg, ref specRng, prevX, prevDir, w, screen);
            if (prevKind == PlatformKind.DizzySpores) x = SpecialPlatforms.DizzyNextX(cfg, prevX, prevW, w, x, screen);
            if (prevKind == PlatformKind.DragonflyDart && prevDir != 0) x = SpecialPlatforms.DartNextX(prevX, prevDir, prevAmp, x, dxLimit, w, screen);

            // Clover Swap (2026-11-26): a PAIR of slabs on this row, same rules as LevelBuilder (both homes inside the walls and within reach of the row below, room in the stack window); no pair fits = a Normal row
            bool clover = false;
            Fx cloverH = Fx.Zero;
            if (kind == PlatformKind.CloverSwap)
            {
                Fx cc = x, cw = w;
                if (OptionalFits(y, 3) && SpecialPlatforms.CloverPair(cfg, prevX, dxLimit - w / 2, screen, ref cc, ref cw, out cloverH)) { clover = true; x = cc; w = cw; }
                // no pair fits: a lone clover slab (Amplitude 0, never moves) keeps the row special, same rule as LevelBuilder
            }

            Fx amp = Fx.Zero;
            int period = 0, phase = 0, pdir = 0;
            if (clover)
            {
                amp = cloverH * 2;
            }
            else if (PlatformKinds.IsRegionNew(kind))
            {
                SpecialPlatforms.Params(cfg, ref specRng, kind, x, Fx.Min(x - lo, hi - x), screen, out amp, out period, out phase, out pdir);
                SpecialPlatforms.FinishParams(cfg, kind, x, w, screen, prevKind, ref amp, ref period, ref phase, ref pdir);
                x = SpecialPlatforms.FitSwing(kind, x, w, amp, screen, prevX, dxLimit);   // Ladybug / Turtle keep their whole path (never amplitude 0 at a wall)
                if (PlatformKinds.IsHazardType(kind)) lastHazardRow = r;
            }
            else if (kind == PlatformKind.Moving)
            {
                Fx room = Fx.Min(x - lo, hi - x);
                Fx want = signature == SignatureKind.DriftingPlatforms
                    ? rng.Range(cfg.DriftAmplitudeMin, cfg.DriftAmplitudeMax)
                    : rng.Range(Fx.Half, Fx.One);
                amp = want;   // the full drawn amplitude (owner 2026-11-25: a Moving platform at a wall got amplitude 0 and never moved); FitSwing moves it inward so the path fits
                x = SpecialPlatforms.FitSwing(kind, x, w, amp, screen, prevX, dxLimit);
                period = 2 * rng.Range(90, 150);
                phase = rng.Next(period);
            }
            int rowStart = plats.Count;
            Fx belowUp = Fx.Zero;
            for (int i = rowStart - 1; i >= 0 && plats[i].Row == r - 1; i--)
            {
                Platform b = plats[i];
                Fx bl, br, bu, bd;
                Movers.Extent(cfg, in b, out bl, out br, out bu, out bd);
                if (bu > belowUp) belowUp = bu;
            }
            bool mayMate = OptionalFits(y, 3);
            if (clover)
            {
                Add(r, kind, x - cloverH, y, w, amp, 0, 0, 0);   // member 0: the left home
                Add(r, kind, x + cloverH, y, w, amp, 0, 1, 0);   // member 1: the right home
            }
            else Add(r, kind, x, y, w, amp, period, phase, pdir);

            // One special per row (2026-12-02): on high-share floors a special row takes no extra and a plain row exactly one, so the side platforms can carry the all-platform share.
            bool narrowExtras = shared && layout.SpecialPercent >= HighShareFloors && r > LevelGenerator.FixedRows;

            // a mover's neighbour dilutes the share too: on those floors it only comes while the block is not behind
            if (narrowExtras && (long)blockPlatforms * layout.SpecialPercent - 100L * blockSpecials >= MoverMateSlack) mayMate = false;

            if (clover) { }
            else if (narrowExtras)
            {
                if (kind == PlatformKind.Normal)
                {
                    Fx w2 = LevelBuilder.SnapWidth(Fx.Min(plannedW, Fx.FromInt(3)), PlatformKind.Normal);
                    for (int t = 0; t < 8; t++)
                    {
                        Fx x2 = rng.Range(w2 / 2, screen - w2 / 2);
                        if (Fx.Abs(x2 - x) < (w2 + w + amp * 2) / 2 + Fx.FromRatio(6, 10) || !OptionalFits(y)) continue;
                        Add(r, PlatformKind.Normal, x2, y, w2, Fx.Zero, 0, 0);
                        break;
                    }
                }
            }
            else if (rowPattern == 1)
            {
                // Dense patch: 1 to 3 extra small platforms on the same row (about one in four crumbles); the spine platform stays reachable.
                int extras = 1 + rng.Next(3);
                usedX[0] = x; usedW[0] = w + amp * 2;   // a swinging platform keeps its whole path clear
                int nUsed = 1;
                for (int e = 0; e < extras; e++)
                {
                    Fx w2 = rng.Range(Fx.FromRatio(15, 10), Fx.FromRatio(26, 10));
                    if (ramped) w2 = Fx.Min(plannedW, Fx.FromInt(3));   // ramped floors: the extras take the block width (at most 3 u); only their place is random
                    PlatformKind k2 = rng.Next(100) < 25 ? PlatformKind.Crumble : PlatformKind.Normal;
                    w2 = LevelBuilder.SnapWidth(w2, k2);
                    Fx x2 = rng.Range(w2 / 2, screen - w2 / 2);
                    bool free = true;
                    for (int u = 0; u < nUsed; u++) if (Fx.Abs(x2 - usedX[u]) < (w2 + usedW[u]) / 2 + Fx.FromRatio(6, 10)) free = false;
                    if (!free || !OptionalFits(y)) continue;
                    Add(r, k2, x2, y, w2, Fx.Zero, 0, 0);
                    usedX[nUsed] = x2; usedW[nUsed] = w2; nUsed++;
                }
            }
            else
            {
                int secondChance = (Fx.FromInt(50) * (Fx.One - d)).FloorToInt();
                if (kind == PlatformKind.Normal && rng.Next(100) < secondChance)
                {
                    Fx x2 = screen - x;
                    if (Fx.Abs(x2 - x) >= (w + w) / 2 + Fx.One && OptionalFits(y))
                        Add(r, PlatformKind.Normal, Fx.Clamp(x2, lo, hi), y, w, Fx.Zero, 0, 0);
                }
            }

            SpecialPlatforms.OneSpecialPerRow(plats, rowStart);
            Movers.FinishRow(cfg, plats, rowStart, spec.Seed, y - prevY, belowUp, mayMate, Movers.AimsNextRow(prevKind), ramped ? plannedW : Fx.Zero);   // final motion of the row, as in the campaign
            // the next row and the gong are placed from where the spine platform really is
            if (clover) amp = cloverH;                         // a pair: its centre, with the half distance as its swing
            else { x = plats[rowStart].X; amp = plats[rowStart].Amplitude; pdir = plats[rowStart].Dir; }
            if (shared) ShareRow(r, level, pos, layout, rowStart);
            for (int i = rowStart; i < plats.Count; i++)
            {
                Platform p = plats[i];
                p.Id = i;
                plats[i] = p;
                MixFp(p.Row); MixFp((int)p.Kind); MixFp(p.X.Raw); MixFp(OriginYRaw + p.Y.Raw); MixFp(p.Width.Raw); MixFp(p.Amplitude.Raw); MixFp(p.Period); MixFp(p.Phase); MixFp(p.Dir); MixFp(p.Mode); MixFp(p.AmpY.Raw);
            }

            if (signature == SignatureKind.SwingingGongs && level >= 3 && r > LevelGenerator.FixedRows + 1) AddGong(r, d, x, y, level);

            prevX = x; prevW = w; prevY = y; prevKind = kind; prevDir = pdir; prevAmp = amp;
            row = r;
            if (r % 1000 == 0) milestones.Add((long)fp);
        }

        /// <summary>Plans the special rows of one 100-floor block like a campaign level of 100 rows (same planner, own seed per block, so the tower stays prefix stable).</summary>
        private void PlanBlock(int block, int level, LayoutSpec layout)
        {
            planBlock = block;
            LevelSpec ls = new LevelSpec();
            ls.Seed = Movers.Hash(spec.Seed, block + 1);
            ls.Signature = spec.Signature;
            ls.NewPlatforms = spec.NewPlatforms;
            ls.Goal = new GoalSpec();
            ls.LevelIndex = level;
            ls.LevelsInRegion = levels;
            ls.Layout = layout;
            blockPlan = SpecialPlatforms.Plan(cfg, ls, sigKind, FloorsPerLevel, NoLocks, -1, SpecialPlatforms.TowerHighShareExtraRows);
            blockPlatforms = 0;
            blockSpecials = 0;
            blockLeftOut = 0;
            Array.Clear(blockCategory, 0, blockCategory.Length);
            Array.Clear(blockUsed, 0, blockUsed.Length);
        }

        /// <summary>Counts the row just built and gives its side platforms special kinds while the block is below its special share (all platforms).</summary>
        private void ShareRow(int r, int level, int pos, LayoutSpec layout, int rowStart)
        {
            bool taken = plats[rowStart].Kind != PlatformKind.Normal;   // one special per row (owner 2026-12-02)
            for (int i = rowStart; i < plats.Count; i++)
            {
                Platform p = plats[i];
                bool side = i != rowStart && p.Kind != PlatformKind.CloverSwap;
                if (side) { p.Kind = PlatformKind.Normal; p.Amplitude = Fx.Zero; p.Period = 0; p.Phase = 0; p.Dir = 0; }
                blockPlatforms++;
                if (side)
                {
                    if (!taken && r > LevelGenerator.FixedRows && (long)blockPlatforms * layout.SpecialPercent - 100L * blockSpecials >= 50
                        && SpecialPlatforms.TrySpecialSide(cfg, levelOptions[level], ref p, layout.GapAt(pos < FloorsPerLevel ? pos + 1 : pos, FloorsPerLevel),
                            SpecialPlatforms.Restricted(pos, FloorsPerLevel, -1), Movers.IsMover(plats[rowStart].Kind), plats, i, blockPlan, pos, SpecialPlatforms.HazardSpacing(cfg, level),
                            blockCategory, blockUsed, sidePool, ref sideRng, level))
                    {
                        blockSpecials++;
                        taken = true;
                    }
                    else if (layout.SpecialPercent >= HighShareFloors && r > LevelGenerator.FixedRows
                        && (long)blockPlatforms * layout.SpecialPercent - 100L * blockSpecials >= DilutionSlack && blockLeftOut < DilutionMax)
                    {
                        plats.RemoveAt(i--);   // the extra found no kind while the block is behind its share: it would only dilute it
                        blockPlatforms--;
                        blockLeftOut++;
                        continue;
                    }
                    plats[i] = p;
                }
                else if (p.Kind != PlatformKind.Normal)
                {
                    blockSpecials++;
                    blockCategory[(int)PlatformKinds.CategoryOf(p.Kind)]++;
                }
            }
        }

        /// <summary>
        /// Draws the special platform of endless row <paramref name="r"/> (campaign level <paramref name="level"/>): the share is the level's own row ramp
        /// (SpecialPlatforms.RowPercent over the 100 floors of the step), the hazard spacing the level's (SpecialPlatforms.HazardSpacing), the kinds the
        /// region's level-N list, with the same placement rules as the campaign (SpecialPlatforms.Allowed). Normal when the row stays plain.
        /// </summary>
        private PlatformKind PickSpecial(int r, int level)
        {
            // towers without layouts only: above the first climb the top share is held
            int pos = (long)r + (timeAttack ? TimeAttackFloorOffset : 0) > FirstClimbFloors(levels) ? FloorsPerLevel : PositionInLevel(r);
            int share = SpecialPlatforms.RowPercent(cfg, level, pos, FloorsPerLevel, levels);
            if (specRng.Next(100) >= share) return PlatformKind.Normal;
            int spacing = SpecialPlatforms.HazardSpacing(cfg, level);
            PlatformKind[] opts = levelOptions[level];
            int n = 0;
            for (int i = 0; i < opts.Length; i++)
            {
                if (!SpecialPlatforms.Allowed(opts[i], prevKind, r - lastHazardRow, spacing, false)) continue;
                pool[n++] = i;
            }
            if (n == 0) return PlatformKind.Normal;
            return opts[pool[specRng.Next(n)]];
        }

        private void Add(int r, PlatformKind kind, Fx x, Fx y, Fx w, Fx amp, int period, int phase, int dir = 0)
        {
            Platform p = new Platform();
            p.Dir = dir;
            p.Id = plats.Count;
            p.Row = r;
            p.Kind = kind;
            p.X = x;
            p.Y = y;
            p.Width = w;
            p.Amplitude = amp;
            p.Period = period;
            p.Phase = phase;
            plats.Add(p);
        }

        /// <summary>Gong in the jump corridor between the previous and this spine platform (same rules as LevelBuilder.BuildHazards; level 3 halves the density).</summary>
        private void AddGong(int r, Fx d, Fx x, Fx y, int level)
        {
            int chance = PercentLerp(cfg.GongDensityEasyPercent, cfg.GongDensityHardPercent, d);
            if (level == 3) chance /= 2;
            if (chance <= 0 || hazRng.Next(100) >= chance) return;
            int side = hazRng.Next(2) == 0 ? -1 : 1;
            Fx screen = cfg.ScreenWidth;
            Fx mx = (prevX + x) / 2;
            Fx my = prevY + (y - prevY) / 2;   // not (prevY + y) / 2: that sum wraps past 16384 u (about floor 4500) and misplaced the gongs high in a very tall tower
            Hazard h = new Hazard();
            h.Id = hazards.Count;
            h.Kind = HazardKind.Gong;
            h.Radius = Fx.Lerp(cfg.GongRadiusEasy, cfg.GongRadiusHard, d);
            h.Amplitude = hazRng.Range(cfg.GongAmplitudeMin, cfg.GongAmplitudeMax);
            Fx offset = hazRng.Range(Fx.One, Fx.FromRatio(25, 10));
            Fx ax = mx + offset * side;
            Fx edge = h.Amplitude + h.Radius;
            if (edge * 2 < screen) ax = Fx.Clamp(ax, edge, screen - edge);
            h.X = ax;
            h.Y = my + Fx.Half;
            h.Period = 2 * hazRng.Range(70, 120);
            h.Phase = hazRng.Next(h.Period);
            hazards.Add(h);
            MixFp(-r); MixFp(h.X.Raw); MixFp(OriginYRaw + h.Y.Raw); MixFp(h.Radius.Raw); MixFp(h.Amplitude.Raw); MixFp(h.Period); MixFp(h.Phase);
        }
    }
}
