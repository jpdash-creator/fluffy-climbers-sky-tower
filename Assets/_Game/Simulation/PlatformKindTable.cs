using System;

namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// Yes/no properties of a platform kind. Generic piece of the kind-definition engine: the placement rules, the movers, the bot and the builder ask the
    /// table (<see cref="KindTable"/>) for these flags instead of listing kinds in code. A game supplies its own rows (<see cref="FluffyKindRows"/> is this game's).
    /// </summary>
    [Flags]
    public enum KindTraits : uint
    {
        None = 0,
        /// <summary>Costs the player something when misused (never a death); kept off tutorial levels and off each other.</summary>
        Hazard = 1u << 0,
        /// <summary>Launches the player (the landing speed on the next platform is not chosen).</summary>
        Launch = 1u << 1,
        /// <summary>A pad whose launch speed follows the previous flight; the next row stays close.</summary>
        BouncePad = 1u << 2,
        /// <summary>Hard kind that depends on position or timing; never adjacent to another, to a hazard or a launcher.</summary>
        Demanding = 1u << 3,
        /// <summary>Surface or position depends on the clock or on the player (the bot keys its states by time).</summary>
        TimeDependent = 1u << 4,
        /// <summary>Follows the mover row rules (also kinds that stand still but keep them).</summary>
        Mover = 1u << 5,
        /// <summary>A mover that is always alone on its row.</summary>
        AlwaysAlone = 1u << 6,
        /// <summary>The centre sweeps the whole free row.</summary>
        SweepsRow = 1u << 7,
        /// <summary>Fixes where the next platform has to be; the row above never sweeps.</summary>
        AimsNextRow = 1u << 8,
        /// <summary>The row above may not sweep (the hero cannot wait here, or the next row is aimed).</summary>
        NoSweeperAbove = 1u << 9,
        /// <summary>The surface height changes with the clock.</summary>
        MovesVertically = 1u << 10,
        /// <summary>A jump two rows up is always possible from here (lifts and flings).</summary>
        Lift = 1u << 11,
        /// <summary>Its air zone bends the flight path above it.</summary>
        BendsFlight = 1u << 12,
        /// <summary>May be carried by a side platform.</summary>
        SideSafe = 1u << 13,
        /// <summary>Also kept off tutorial levels (beside the hazard, launch and demanding kinds).</summary>
        NoTutorialExtra = 1u << 14,
        /// <summary>Also kept off a row above an aimed platform (beside the sweepers).</summary>
        KeptOffExtra = 1u << 15,
        /// <summary>A grounded hero is carried although the kind is not a mover.</summary>
        CarriesExtra = 1u << 16,
        /// <summary>The bot also tries long waits around this kind (beside the movers).</summary>
        BotSlowExtra = 1u << 17,
        /// <summary>The platform is moved inward by its swing amplitude so the whole path fits between the walls.</summary>
        EdgeSwing = 1u << 18,
        /// <summary>Always travels its whole path: the centre is fitted inside the walls (FitSwing).</summary>
        FitsSwing = 1u << 19,
        /// <summary>Snaps to the narrower painted set of the special kinds (crumble, moving, bounce) instead of the normal set.</summary>
        SpecialWidthSet = 1u << 20,
    }

    /// <summary>
    /// One platform kind as data: category, region, <see cref="KindTraits"/>, bot waits, width rule, painted widths and the vertical envelope. Generic piece of the
    /// kind-definition engine; rows are built with the fluent setters and never changed afterwards.
    /// </summary>
    public sealed class KindDef
    {
        public readonly PlatformKind Kind;
        public readonly PlatformCategory Category;
        /// <summary>0 = no region owns it; 1 to 5 = one of the region special sets.</summary>
        public readonly int Region;
        public readonly KindTraits Traits;
        /// <summary>Waits the bot tries when standing on this kind (null = the normal waits).</summary>
        public int[] BotWaits { get; private set; }
        /// <summary>Painted widths in tenths of a unit (null = the shared sets).</summary>
        public int[] SnapTenths { get; private set; }
        public Func<SimConfig, Fx> MaxUp { get; private set; }
        public Func<SimConfig, Fx> FixedDown { get; private set; }

        private Func<SimConfig, int, Fx> widthMin, widthMax;
        private Func<SimConfig, Fx> widthFixed;

        public KindDef(PlatformKind kind, PlatformCategory category, int region, KindTraits traits)
        {
            Kind = kind; Category = category; Region = region; Traits = traits;
        }

        public bool Has(KindTraits t) { return (Traits & t) != 0; }

        public KindDef Waits(int[] waits) { BotWaits = waits; return this; }
        public KindDef Snap(params int[] tenths) { SnapTenths = tenths; return this; }
        public KindDef Rise(Func<SimConfig, Fx> f) { MaxUp = f; return this; }
        public KindDef Sink(Func<SimConfig, Fx> f) { FixedDown = f; return this; }

        public KindDef Width(int lo, int hi) { return Width(Const(lo), Const(hi)); }
        public KindDef Width(int lo, Func<SimConfig, int, Fx> hi) { return Width(Const(lo), hi); }
        public KindDef Width(Func<SimConfig, int, Fx> lo, int hi) { return Width(lo, Const(hi)); }
        public KindDef Width(Func<SimConfig, int, Fx> lo, Func<SimConfig, int, Fx> hi) { widthMin = lo; widthMax = hi; return this; }
        public KindDef WidthMin(int lo) { widthMin = Const(lo); return this; }
        public KindDef WidthMin(Func<SimConfig, int, Fx> lo) { widthMin = lo; return this; }
        public KindDef WidthFixed(Func<SimConfig, Fx> f) { widthFixed = f; return this; }

        private static Func<SimConfig, int, Fx> Const(int units) { Fx v = Fx.FromInt(units); return (c, l) => v; }

        /// <summary>The width a kind is built with: a fixed width, a clamp to its limits, a lower limit only, or the planned width unchanged.</summary>
        public Fx ConstrainWidth(SimConfig cfg, Fx w, int level)
        {
            if (widthFixed != null) return widthFixed(cfg);
            if (widthMin == null) return w;
            if (widthMax == null) return Fx.Max(w, widthMin(cfg, level));
            return Fx.Clamp(w, widthMin(cfg, level), widthMax(cfg, level));
        }
    }

    /// <summary>
    /// The lookup over a set of <see cref="KindDef"/> rows (direct array index by kind id, no allocation). <see cref="Active"/> is the table every rule asks;
    /// a game replaces it at start-up with its own rows. Unknown ids get a neutral row (category Helper, no traits).
    /// </summary>
    public sealed class KindTable
    {
        private readonly KindDef[] byId;
        private readonly KindDef neutral = new KindDef(PlatformKind.Normal, PlatformCategory.Helper, 0, KindTraits.None);

        public KindTable(KindDef[] rows)
        {
            int max = 0;
            for (int i = 0; i < rows.Length; i++) if ((int)rows[i].Kind > max) max = (int)rows[i].Kind;
            byId = new KindDef[max + 1];
            for (int i = 0; i < rows.Length; i++) byId[(int)rows[i].Kind] = rows[i];
        }

        public KindDef Of(PlatformKind kind)
        {
            int i = (int)kind;
            KindDef d = i >= 0 && i < byId.Length ? byId[i] : null;
            return d != null ? d : neutral;
        }

        public bool Has(PlatformKind kind, KindTraits t) { return (Of(kind).Traits & t) != 0; }

        /// <summary>The table all rules ask (this game's rows by default).</summary>
        public static KindTable Active = new KindTable(FluffyKindRows.All);
    }

    /// <summary>The waits (ticks) the bot tries on kinds that constrain the stand time; shared by the rows of <see cref="FluffyKindRows"/>.</summary>
    public static class KindWaits
    {
        public static readonly int[] Crumble = { 0 };
        public static readonly int[] Snap = { 0, 12, 30 };       // snap daisy closes 90 ticks after the landing, spore pop flings after 72, scoop melts and glass end cracks (20 ticks)
        public static readonly int[] Dizzy = { 0, 20, 62, 80 };  // steering is locked for the first 60 ticks
        public static readonly int[] Kelp = { 0, 38, 50, 80 };   // no jump for the first 36 ticks
        public static readonly int[] Raft = { 0, 20, 45, 70 };   // the raft sinks 1 u in 90 ticks: leave within about 1.3 s
        public static readonly int[] Lantern = { 0, 30, 95, 130 }; // rises 2 u in 90 ticks: waiting for the full rise is the point
        public static readonly int[] Koi = { 0, 20, 55, 80 };    // 30 still ticks (plus the braking after the landing) charge the next jump
        public static readonly int[] Squish = { 0, 32, 50, 80 };  // the high jump is charged after 0.5 s
    }

    /// <summary>
    /// This game's platform kinds as data rows (category, region, traits, bot waits, width limits, painted widths, vertical envelope). The ORDER of the table is not used by
    /// any rule: the category order that feeds the RNG lives in <see cref="PlatformCategory"/> and the option lists of <see cref="RegionPlatformSets"/>. Ids are permanent.
    /// </summary>
    public static class FluffyKindRows
    {
        private static KindDef D(PlatformKind kind, PlatformCategory category, int region, KindTraits traits) { return new KindDef(kind, category, region, traits); }

        public static readonly KindDef[] All =
        {
            D(PlatformKind.Normal, PlatformCategory.Regular, 0, KindTraits.None),   // 0
            D(PlatformKind.Moving, PlatformCategory.Others, 0, KindTraits.TimeDependent | KindTraits.Mover | KindTraits.SweepsRow | KindTraits.EdgeSwing | KindTraits.FitsSwing | KindTraits.SpecialWidthSet),   // 1
            D(PlatformKind.Crumble, PlatformCategory.Others, 0, KindTraits.NoSweeperAbove | KindTraits.SideSafe | KindTraits.SpecialWidthSet).Waits(KindWaits.Crumble),   // 2
            D(PlatformKind.Bounce, PlatformCategory.Launch, 0, KindTraits.Launch | KindTraits.BouncePad | KindTraits.SideSafe | KindTraits.SpecialWidthSet),   // 3
            D(PlatformKind.Vanishing, PlatformCategory.Others, 0, KindTraits.TimeDependent | KindTraits.NoSweeperAbove | KindTraits.SideSafe),   // 4
            D(PlatformKind.Sticky, PlatformCategory.Others, 0, KindTraits.None),   // 5
            D(PlatformKind.Slippery, PlatformCategory.Others, 0, KindTraits.SideSafe),   // 6
            D(PlatformKind.BounceCap, PlatformCategory.Launch, 0, KindTraits.Launch | KindTraits.BouncePad | KindTraits.SideSafe | KindTraits.SpecialWidthSet),   // 7
            D(PlatformKind.WindPetal, PlatformCategory.Helper, 1, KindTraits.TimeDependent | KindTraits.SideSafe).WidthMin((c, l) => l <= c.NarrowKindsMaxLevel ? c.WindMinWidth : Fx.FromInt(3)),   // 8
            D(PlatformKind.HiveLift, PlatformCategory.Helper, 1, KindTraits.TimeDependent | KindTraits.Mover | KindTraits.MovesVertically | KindTraits.Lift).Width(2, 4).Rise(c => c.HiveBobAmplitude).Sink(c => c.HiveMinBob),   // 9
            D(PlatformKind.SnapDaisy, PlatformCategory.Hazard, 1, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.NoSweeperAbove | KindTraits.SideSafe).Waits(KindWaits.Snap).WidthMin(2),   // 10
            D(PlatformKind.Dandelion, PlatformCategory.Launch, 1, KindTraits.Launch | KindTraits.AimsNextRow | KindTraits.NoSweeperAbove).Width(2, 4),   // 11
            D(PlatformKind.ThornBush, PlatformCategory.Hazard, 1, KindTraits.Hazard | KindTraits.SideSafe).WidthMin((c, l) => l <= c.NarrowKindsMaxLevel ? c.ThornMinWidth : Fx.FromInt(3)),   // 12
            D(PlatformKind.Ladybug, PlatformCategory.Helper, 1, KindTraits.TimeDependent | KindTraits.Mover | KindTraits.AlwaysAlone | KindTraits.SweepsRow | KindTraits.EdgeSwing | KindTraits.FitsSwing).Width(2, (c, l) => c.LadybugMaxWidth),   // 13
            D(PlatformKind.Seesaw, PlatformCategory.Helper, 1, KindTraits.SideSafe).Width((c, l) => c.SeesawMinWidth, 6),   // 14
            D(PlatformKind.SquishCap, PlatformCategory.Helper, 2, KindTraits.TimeDependent | KindTraits.MovesVertically).Waits(KindWaits.Squish).Sink(c => c.SquishDepth),   // 15
            D(PlatformKind.SproutLift, PlatformCategory.Helper, 2, KindTraits.TimeDependent | KindTraits.Mover | KindTraits.MovesVertically).Width(2, 4).Rise(c => c.SproutRise),   // 16
            D(PlatformKind.PuffFloat, PlatformCategory.Helper, 2, KindTraits.SideSafe),   // 17
            D(PlatformKind.FairyRing, PlatformCategory.Demanding, 2, KindTraits.Demanding).WidthFixed(c => c.FairyRingWidth),   // 18
            D(PlatformKind.OrbitCap, PlatformCategory.Demanding, 2, KindTraits.Demanding | KindTraits.TimeDependent | KindTraits.Mover | KindTraits.AlwaysAlone | KindTraits.MovesVertically | KindTraits.EdgeSwing).Width(2, 4).Rise(c => c.OrbitAmplitudeY).Sink(c => c.OrbitAmplitudeY),   // 19
            D(PlatformKind.DizzySpores, PlatformCategory.Hazard, 2, KindTraits.Hazard | KindTraits.AimsNextRow | KindTraits.NoSweeperAbove).Waits(KindWaits.Dizzy).WidthMin(3),   // 20
            D(PlatformKind.SporePop, PlatformCategory.Hazard, 2, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.SideSafe | KindTraits.BotSlowExtra).Waits(KindWaits.Snap).Width(3, 6),   // 21
            D(PlatformKind.SurfBoostWave, PlatformCategory.Helper, 3, KindTraits.TimeDependent | KindTraits.Mover | KindTraits.KeptOffExtra).Width((c, l) => c.SurfMinWidth, 6),   // 22
            D(PlatformKind.SandcastleStep, PlatformCategory.Helper, 3, KindTraits.None).Width((c, l) => l <= c.SandcastleNarrowMaxLevel ? c.SandcastleMinWidth : Fx.FromInt(3), 6).Rise(c => c.SandcastleRise),   // 23
            D(PlatformKind.ClamShellPad, PlatformCategory.Launch, 3, KindTraits.Launch | KindTraits.BouncePad | KindTraits.TimeDependent | KindTraits.SideSafe).Width(2, 4),   // 24
            D(PlatformKind.SinkingRaft, PlatformCategory.Demanding, 3, KindTraits.Demanding | KindTraits.TimeDependent | KindTraits.Mover | KindTraits.MovesVertically | KindTraits.KeptOffExtra).Waits(KindWaits.Raft).Width(2, 4).Sink(c => c.RaftSinkDepth),   // 25
            D(PlatformKind.TurtleShuttle, PlatformCategory.Demanding, 3, KindTraits.Demanding | KindTraits.TimeDependent | KindTraits.Mover | KindTraits.SweepsRow | KindTraits.EdgeSwing | KindTraits.FitsSwing | KindTraits.SpecialWidthSet).Width(2, 4),   // 26
            D(PlatformKind.KelpTangle, PlatformCategory.Hazard, 3, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.Mover).Waits(KindWaits.Kelp).WidthMin(2),   // 27
            D(PlatformKind.PufferfishPad, PlatformCategory.Hazard, 3, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.SideSafe).Width((c, l) => c.PufferMinWidth, 6),   // 28
            D(PlatformKind.CandyBowl, PlatformCategory.Helper, 4, KindTraits.SideSafe).Width((c, l) => c.BowlMinWidth, (c, l) => c.BowlMaxWidth),   // 29
            D(PlatformKind.FlossGlide, PlatformCategory.Helper, 4, KindTraits.SideSafe).Width(2, 6),   // 30
            D(PlatformKind.FizzVent, PlatformCategory.Others, 4, KindTraits.NoTutorialExtra).Width(2, 4),   // 31
            D(PlatformKind.LicoriceBelt, PlatformCategory.Demanding, 4, KindTraits.Demanding | KindTraits.AimsNextRow | KindTraits.NoSweeperAbove).Width((c, l) => c.BeltMinWidth, 6),   // 32
            D(PlatformKind.TaffyStretch, PlatformCategory.Demanding, 4, KindTraits.Demanding | KindTraits.TimeDependent | KindTraits.EdgeSwing | KindTraits.FitsSwing).WidthFixed(c => c.TaffyMinWidth).Snap(24),   // 33
            D(PlatformKind.JellyWobble, PlatformCategory.Hazard, 4, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.CarriesExtra | KindTraits.EdgeSwing).Width((c, l) => c.JellyMinWidth, 6),   // 34
            D(PlatformKind.PinwheelGust, PlatformCategory.Others, 4, KindTraits.Hazard).Width(3, 4),   // 35
            D(PlatformKind.BambooFlick, PlatformCategory.Launch, 5, KindTraits.Launch | KindTraits.TimeDependent | KindTraits.Mover | KindTraits.AimsNextRow | KindTraits.NoSweeperAbove | KindTraits.Lift).Width(2, (c, l) => c.FlickWidth).Snap(20, 30),   // 36
            D(PlatformKind.LanternLift, PlatformCategory.Helper, 5, KindTraits.TimeDependent | KindTraits.Mover | KindTraits.MovesVertically | KindTraits.Lift | KindTraits.EdgeSwing).Waits(KindWaits.Lantern).Width(2, 5).Snap(20, 30, 50).Rise(c => c.LanternRise),   // 37
            D(PlatformKind.KoiStone, PlatformCategory.Helper, 5, KindTraits.SideSafe).Waits(KindWaits.Koi).Width((c, l) => c.KoiMinWidth, (c, l) => c.KoiMaxWidth).Snap(20, 30, 50, 70),   // 38
            D(PlatformKind.SwingPlank, PlatformCategory.Demanding, 5, KindTraits.Demanding | KindTraits.TimeDependent | KindTraits.Mover | KindTraits.AlwaysAlone | KindTraits.SweepsRow | KindTraits.MovesVertically | KindTraits.EdgeSwing).Width(2, 6).Snap(20, 30, 45, 60).Rise(c => c.PlankRise),   // 39
            D(PlatformKind.PagodaRidge, PlatformCategory.Demanding, 5, KindTraits.Demanding | KindTraits.SideSafe).Width((c, l) => c.RidgeMinWidth, (c, l) => c.RidgeMaxWidth).Snap(20, 25, 30, 35, 45),   // 40
            D(PlatformKind.MalletSmash, PlatformCategory.Hazard, 5, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.SideSafe).Width((c, l) => c.MalletMinWidth, (c, l) => c.MalletMaxWidth).Snap(30, 45, 60),   // 41
            D(PlatformKind.RollingLog, PlatformCategory.Hazard, 5, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.SideSafe).Width((c, l) => c.LogMinWidth, (c, l) => c.LogPlatformWidth).Snap(30, 50),   // 42
            D(PlatformKind.DragonflyDart, PlatformCategory.Hazard, 1, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.Mover | KindTraits.SweepsRow).WidthMin(3),   // 44
            D(PlatformKind.DewdropMirrorLeaf, PlatformCategory.Demanding, 1, KindTraits.Hazard | KindTraits.Demanding | KindTraits.TimeDependent | KindTraits.Mover | KindTraits.AlwaysAlone | KindTraits.SweepsRow | KindTraits.EdgeSwing).WidthMin(3),   // 45
            D(PlatformKind.TeeterCap, PlatformCategory.Demanding, 2, KindTraits.Demanding | KindTraits.TimeDependent | KindTraits.SideSafe | KindTraits.BotSlowExtra),   // 47
            D(PlatformKind.FogPuffDrift, PlatformCategory.Others, 2, KindTraits.Hazard | KindTraits.TimeDependent),   // 48
            D(PlatformKind.MoonJellyChain, PlatformCategory.Launch, 3, KindTraits.AimsNextRow | KindTraits.NoSweeperAbove | KindTraits.NoTutorialExtra).Width(3, 4).Snap(20, 30, 40),   // 50
            D(PlatformKind.SplittingPier, PlatformCategory.Demanding, 3, KindTraits.Demanding | KindTraits.TimeDependent).Width((c, l) => c.PierMinWidth, 8).Snap(30, 40, 60, 80),   // 51
            D(PlatformKind.UndertowPad, PlatformCategory.Hazard, 3, KindTraits.Hazard | KindTraits.SideSafe),   // 52
            D(PlatformKind.SeaFoamPad, PlatformCategory.Hazard, 3, KindTraits.Hazard | KindTraits.SideSafe).WidthMin((c, l) => c.FoamMinWidth).Snap(20, 30, 40, 60, 80),   // 53
            D(PlatformKind.MeltingScoop, PlatformCategory.Demanding, 4, KindTraits.Demanding | KindTraits.NoSweeperAbove | KindTraits.SideSafe).Waits(KindWaits.Snap).Width(2, 6).Snap(20, 30, 40, 60),   // 54
            D(PlatformKind.CaramelMagnet, PlatformCategory.Others, 4, KindTraits.Hazard | KindTraits.BendsFlight).Width(2, 4).Snap(20, 30, 40),   // 55
            D(PlatformKind.SourSprinklerCannon, PlatformCategory.Others, 4, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.BendsFlight).Width(2, 3).Snap(20, 30),   // 56
            D(PlatformKind.SugarGlassLedge, PlatformCategory.Hazard, 4, KindTraits.Hazard | KindTraits.NoSweeperAbove | KindTraits.SideSafe).Waits(KindWaits.Snap).WidthMin((c, l) => c.GlassMinWidth).Snap(30, 40, 60, 80),   // 57
            D(PlatformKind.PrayerScrollRunner, PlatformCategory.Demanding, 5, KindTraits.Demanding | KindTraits.TimeDependent | KindTraits.SideSafe | KindTraits.BotSlowExtra).Width((c, l) => c.ScrollMinWidth, (c, l) => c.ScrollMaxWidth).Snap(20, 30, 45, 60),   // 58
            D(PlatformKind.ToriiLintel, PlatformCategory.Hazard, 5, KindTraits.Hazard).Width((c, l) => c.LintelMinWidth, (c, l) => c.LintelMaxWidth).Snap(30, 45, 60),   // 59
            D(PlatformKind.IncenseMistBank, PlatformCategory.Others, 5, KindTraits.Hazard).Width((c, l) => c.MistMinWidth, (c, l) => c.MistMaxWidth).Snap(20, 30, 45),   // 60
            D(PlatformKind.WaterBambooTipper, PlatformCategory.Hazard, 5, KindTraits.Hazard | KindTraits.TimeDependent | KindTraits.BotSlowExtra).Width((c, l) => c.TipperMinWidth, (c, l) => c.TipperMaxWidth).Snap(20, 30, 45),   // 61
            D(PlatformKind.CloverSwap, PlatformCategory.Demanding, 1, KindTraits.Demanding | KindTraits.TimeDependent | KindTraits.Mover | KindTraits.AlwaysAlone | KindTraits.SweepsRow).Width(2, 4),   // 62
        };
    }
}
