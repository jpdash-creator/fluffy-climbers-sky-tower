using System.Collections.Generic;

namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// Platform motion and mover rows (owner 2026-11-30). Every motion is a pure function of the platform data and the world tick, so it runs all the time
    /// (also long before the hero arrives and while he stands on it) and is identical on every device. <see cref="FinishRow"/> turns the provisional mover of a
    /// generated row into its final path (whole free row, vertical / diagonal / circle) and decides whether the row keeps one static neighbour; it changes no
    /// width and no row height, and depends only on the row itself and the row below, so the endless tower stays prefix stable.
    /// </summary>
    public static class Movers
    {
        /// <summary><see cref="Platform.Mode"/> of a path mover: 0 the kind's default path, 1 up and down, 2 diagonal, 3 circle.</summary>
        public const int Default = 0, Vertical = 1, Diagonal = 2, Circle = 3;

        /// <summary>Two platforms never come closer than this in height while they overlap sideways (the metric of PlatformSeparationTests).</summary>
        public static readonly Fx MinHeightSeparation = Fx.FromRatio(9, 10);

        /// <summary>Kinds whose position changes by itself and that follow the mover row rules.</summary>
        public static bool IsMover(PlatformKind k)
        {
            return k == PlatformKind.Moving || k == PlatformKind.Ladybug || k == PlatformKind.TurtleShuttle || k == PlatformKind.SurfBoostWave
                || k == PlatformKind.SinkingRaft || k == PlatformKind.DragonflyDart || k == PlatformKind.DewdropMirrorLeaf || k == PlatformKind.HiveLift
                || k == PlatformKind.SproutLift || k == PlatformKind.LanternLift || k == PlatformKind.SwingPlank || k == PlatformKind.BambooFlick
                || k == PlatformKind.OrbitCap || k == PlatformKind.CloverSwap || k == PlatformKind.KelpTangle;
        }

        /// <summary>Movers that are ALWAYS alone on their row, whatever their path (circular and diagonal paths of the other kinds are alone too).</summary>
        public static bool AlwaysAlone(PlatformKind k)
        {
            return k == PlatformKind.CloverSwap || k == PlatformKind.DewdropMirrorLeaf || k == PlatformKind.Ladybug || k == PlatformKind.OrbitCap || k == PlatformKind.SwingPlank;
        }

        /// <summary>Movers whose centre sweeps the whole free row: where the platform is at a given moment is not where the layout drew it.</summary>
        public static bool SweepsRow(PlatformKind k)
        {
            return k == PlatformKind.Moving || k == PlatformKind.Ladybug || k == PlatformKind.TurtleShuttle || k == PlatformKind.SurfBoostWave || k == PlatformKind.SinkingRaft
                || k == PlatformKind.DragonflyDart || k == PlatformKind.DewdropMirrorLeaf || k == PlatformKind.SwingPlank || k == PlatformKind.CloverSwap;
        }

        /// <summary>
        /// Kinds that fix where the next platform has to be (the flight or the steering is not free): Dandelion, Bamboo Flick, Licorice Belt, Dizzy Spores, Moon Jelly Chain.
        /// The row after one never sweeps the row (<see cref="SpecialPlatforms.Allowed"/>) and a path mover there only goes up and down.
        /// </summary>
        public static bool AimsNextRow(PlatformKind k)
        {
            return k == PlatformKind.Dandelion || k == PlatformKind.BambooFlick || k == PlatformKind.LicoriceBelt || k == PlatformKind.DizzySpores || k == PlatformKind.MoonJellyChain;
        }

        /// <summary>
        /// May the row above a <paramref name="below"/> platform sweep the whole row? Not when the hero cannot stay on it and wait for the mover to come by (Crumble, Vanishing,
        /// Snap Daisy, Melting Scoop, Sugar Glass Ledge) and not when it fixes where the next platform has to be (<see cref="AimsNextRow"/>).
        /// </summary>
        public static bool NoSweeperAbove(PlatformKind below)
        {
            return AimsNextRow(below) || below == PlatformKind.Crumble || below == PlatformKind.Vanishing || below == PlatformKind.SnapDaisy
                || below == PlatformKind.MeltingScoop || below == PlatformKind.SugarGlassLedge;
        }

        /// <summary>A grounded hero is moved sideways by the platform's own motion.</summary>
        public static bool Carries(PlatformKind k)
        {
            return (IsMover(k) && k != PlatformKind.SinkingRaft) || k == PlatformKind.SinkingRaft || k == PlatformKind.JellyWobble;
        }

        /// <summary>The surface height changes with the clock (the landing test follows it).</summary>
        public static bool MovesVertically(PlatformKind k)
        {
            return k == PlatformKind.HiveLift || k == PlatformKind.OrbitCap || k == PlatformKind.SproutLift || k == PlatformKind.SinkingRaft
                || k == PlatformKind.LanternLift || k == PlatformKind.SwingPlank || k == PlatformKind.KelpTangle || k == PlatformKind.SquishCap;
        }

        /// <summary>-1 to 1 triangle wave of <paramref name="period"/> ticks, -1 at phase 0.</summary>
        public static Fx Tri(int t, int period)
        {
            if (period < 2) return -Fx.One;
            int half = period / 2;
            int ph = t % period;
            int tri = ph < half ? ph : period - ph;
            return Fx.FromRatio(tri, half) * 2 - Fx.One;
        }

        private static Fx SinOf(int t, int period) { return period > 0 ? SpecialPlatforms.Sin(t % period, period) : Fx.Zero; }
        private static Fx CosOf(int t, int period) { return period > 0 ? SpecialPlatforms.Cos(t % period, period) : Fx.One; }

        /// <summary>Small integer hash (deterministic per platform, no random stream).</summary>
        public static int Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 2654435761u ^ (uint)b * 40503u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                h ^= h >> 16;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        /// <summary>Clock offset of a platform that has no drawn Phase of its own (absolute row and x, so an endless re-base never changes it).</summary>
        public static int Phase(in Platform p, int period)
        {
            return period > 0 ? Hash(p.X.Raw, p.Row) % period : 0;
        }

        // ------------------------------------------------------------------------------------------ vertical envelope

        /// <summary>How far above its base a platform of <paramref name="k"/> can rise at most (u).</summary>
        public static Fx MaxUp(SimConfig cfg, PlatformKind k)
        {
            switch (k)
            {
                case PlatformKind.HiveLift: return cfg.HiveBobAmplitude;
                case PlatformKind.SproutLift: return cfg.SproutRise;
                case PlatformKind.LanternLift: return cfg.LanternRise;
                case PlatformKind.SinkingRaft: return cfg.RaftBob;
                case PlatformKind.OrbitCap: return cfg.OrbitAmplitudeY;
                case PlatformKind.SwingPlank: return cfg.PlankRise;
                case PlatformKind.KelpTangle: return cfg.KelpBob;
                case PlatformKind.SandcastleStep: return cfg.SandcastleRise;
                default: return Fx.Zero;
            }
        }

        /// <summary>The part of the downward travel of a kind that cannot be shrunk to fit a short gap (u); the row gap must leave room for it.</summary>
        public static Fx FixedDown(SimConfig cfg, PlatformKind k)
        {
            switch (k)
            {
                case PlatformKind.SinkingRaft: return cfg.RaftSinkDepth;
                case PlatformKind.OrbitCap: return cfg.OrbitAmplitudeY;
                case PlatformKind.KelpTangle: return cfg.KelpBob;
                case PlatformKind.SquishCap: return cfg.SquishDepth;
                case PlatformKind.HiveLift: return cfg.HiveMinBob;
                default: return Fx.Zero;
            }
        }

        // ------------------------------------------------------------------------------------------ motion

        /// <summary>Sideways offset from Platform.X at a world tick (the Prayer Scroll's shrinking side is in Sim.PlatformX).</summary>
        public static Fx OffsetX(SimConfig cfg, in Platform p, int tick)
        {
            switch (p.Kind)
            {
                case PlatformKind.Moving:
                case PlatformKind.Ladybug:
                case PlatformKind.SurfBoostWave:
                    return p.Period < 2 ? Fx.Zero : Tri(tick + p.Phase, p.Period) * p.Amplitude;
                case PlatformKind.OrbitCap:
                    return p.Period <= 0 ? Fx.Zero : CosOf(tick + p.Phase, p.Period) * p.Amplitude;
                case PlatformKind.TurtleShuttle:
                    return TurtleOffset(cfg, in p, tick);
                case PlatformKind.HiveLift:
                case PlatformKind.SproutLift:
                case PlatformKind.LanternLift:
                    if (p.Period < 2) return Fx.Zero;
                    if (p.Mode == Diagonal) return Tri(tick + p.Phase, p.Period) * p.Amplitude * (p.Dir == 0 ? 1 : p.Dir);
                    if (p.Mode == Circle) return CosOf(tick + p.Phase, p.Period) * p.Amplitude;
                    return Fx.Zero;
                case PlatformKind.SinkingRaft:
                    if (p.Period < 2) return Fx.Zero;
                    return Tri(tick + p.Phase, p.Period) * p.Amplitude * (p.Mode == Diagonal && p.Dir < 0 ? -1 : 1);
                case PlatformKind.SwingPlank:
                case PlatformKind.BambooFlick:
                case PlatformKind.KelpTangle:
                    return p.Period <= 0 ? Fx.Zero : SinOf(tick + p.Phase, p.Period) * p.Amplitude;
                case PlatformKind.JellyWobble:
                    return p.Amplitude * SinOf(tick + Phase(in p, cfg.JellyWaveTicks), cfg.JellyWaveTicks);
                case PlatformKind.DragonflyDart:
                    return DartOffset(cfg, in p, tick);
                case PlatformKind.DewdropMirrorLeaf:
                    return WanderOffset(cfg, in p, tick);
                case PlatformKind.CloverSwap:
                    {
                        int period = cfg.CloverSwapPeriodTicks;
                        if (p.Mode == Circle) return CosOf(tick + p.Phase, p.Period > 0 ? p.Period : period) * p.Amplitude;   // a lone clover (Mode marker): slides left and right on its row, its own travel and period
                        Fx f = p.Amplitude * (Fx.One - CosOf(tick, period)) / 2;                    // a pair: the members change places on the row, passing through each other
                        return p.Phase == 0 ? f : -f;
                    }
                default:
                    return Fx.Zero;
            }
        }

        /// <summary>Surface height offset from Platform.Y at a world tick (without the Sinking Raft's sink under the hero).</summary>
        public static Fx OffsetY(SimConfig cfg, in Platform p, int tick)
        {
            switch (p.Kind)
            {
                case PlatformKind.HiveLift:
                    {
                        if (p.Period < 2) return Fx.Zero;
                        Fx a = p.AmpY > Fx.Zero ? p.AmpY : cfg.HiveBobAmplitude;
                        return p.Mode == Circle ? SinOf(tick + p.Phase, p.Period) * a : Tri(tick + p.Phase, p.Period) * a;
                    }
                case PlatformKind.SproutLift:
                case PlatformKind.LanternLift:
                    {
                        // between the base and the base + rise, for ever
                        int period = p.Period >= 2 ? p.Period : (p.Kind == PlatformKind.SproutLift ? cfg.SproutPeriodTicks : cfg.LanternPeriodTicks);
                        Fx a = p.AmpY > Fx.Zero ? p.AmpY : (p.Kind == PlatformKind.SproutLift ? cfg.SproutRise : cfg.LanternRise);
                        Fx w = p.Mode == Circle ? SinOf(tick + p.Phase, period) : Tri(tick + p.Phase, period);
                        return a * (Fx.One + w) / 2;
                    }
                case PlatformKind.SinkingRaft:
                    {
                        if (p.Mode == Diagonal) return p.Period < 2 ? Fx.Zero : Tri(tick + p.Phase, p.Period) * p.AmpY;
                        return p.AmpY * SinOf(tick + Phase(in p, cfg.RaftBobTicks), cfg.RaftBobTicks);
                    }
                case PlatformKind.OrbitCap:
                    return p.Period <= 0 ? Fx.Zero : SinOf(tick + p.Phase, p.Period) * cfg.OrbitAmplitudeY;
                case PlatformKind.SwingPlank:
                    {
                        if (p.Period <= 0) return Fx.Zero;
                        Fx sn = SinOf(tick + p.Phase, p.Period);
                        return cfg.PlankRise * sn * sn;
                    }
                case PlatformKind.KelpTangle:
                    return p.Period < 4 ? Fx.Zero : SinOf(tick + p.Phase, p.Period / 2) * p.AmpY;   // two bobs per drift
                case PlatformKind.SquishCap:
                    return -(cfg.SquishDepth * (Fx.One - CosOf(tick + Phase(in p, cfg.SquishPulseTicks), cfg.SquishPulseTicks)) / 2);
                default:
                    return Fx.Zero;
            }
        }

        private static Fx Ease(int t, int total)
        {
            Fx e = Fx.FromRatio(t, total);
            return e * e * (Fx.FromInt(3) - e * 2);
        }

        /// <summary>Turtle Shuttle: tiny pause, glide to the other end of the free row, tiny pause, glide back.</summary>
        public static Fx TurtleOffset(SimConfig cfg, in Platform p, int tick)
        {
            if (p.Period < 4) return Fx.Zero;
            int pause = cfg.TurtlePauseTicks;
            int glide = (p.Period - 2 * pause) / 2;
            if (glide < 1) return Fx.Zero;
            int t = (tick + p.Phase) % p.Period;
            Fx u;
            if (t < pause) u = Fx.Zero;
            else if (t < pause + glide) u = Ease(t - pause, glide);
            else if (t < 2 * pause + glide) u = Fx.One;
            else u = Fx.One - Ease(Min(t - 2 * pause - glide, glide), glide);
            return (u * 2 - Fx.One) * p.Amplitude;
        }

        private static int Min(int a, int b) { return a < b ? a : b; }

        private static int Ticks(Fx distance, Fx speed)
        {
            int sp = speed.Raw > 0 ? speed.Raw : 1;
            int t = (int)(((long)distance.Raw + sp / 2) / sp);
            return t < 1 ? 1 : t;
        }

        public static int DartOutTicks(SimConfig cfg, in Platform p) { return Ticks(p.Amplitude, cfg.DartSpeed); }
        public static int DartBackTicks(SimConfig cfg, in Platform p) { return Ticks(p.Amplitude, cfg.DartBackSpeed); }
        /// <summary>Dragonfly Dart: one whole cycle (rest at home, dart out, rest at the far end, dart back).</summary>
        public static int DartTotalTicks(SimConfig cfg, in Platform p) { return cfg.DartDelayTicks + DartOutTicks(cfg, in p) + cfg.DartPauseTicks + DartBackTicks(cfg, in p); }

        private static Fx DartOffset(SimConfig cfg, in Platform p, int tick)
        {
            if (p.Amplitude <= Fx.Zero) return Fx.Zero;
            int e = (tick + p.Phase) % DartTotalTicks(cfg, in p) - cfg.DartDelayTicks;
            if (e < 0) return Fx.Zero;
            int dir = p.Dir == 0 ? 1 : p.Dir;
            int outT = DartOutTicks(cfg, in p);
            if (e < outT) return p.Amplitude * (e + 1) / outT * dir;
            e -= outT;
            if (e < cfg.DartPauseTicks) return p.Amplitude * dir;
            e -= cfg.DartPauseTicks;
            int backT = DartBackTicks(cfg, in p);
            return e < backT ? p.Amplitude * (backT - e - 1) / backT * dir : Fx.Zero;
        }

        /// <summary>Crystal ball (DewdropMirrorLeaf): dash and stop. Every leg lasts Platform.Period ticks: a straight dash of WanderDashTicks to the next target, then it stands. Platform.Phase seeds the targets.</summary>
        private static Fx WanderOffset(SimConfig cfg, in Platform p, int tick)
        {
            if (p.Period < 2 || p.Amplitude <= Fx.Zero) return Fx.Zero;
            int t = tick + p.Phase % p.Period;
            int leg = t / p.Period;
            int into = t - leg * p.Period;
            int dash = cfg.WanderDashTicks < p.Period ? cfg.WanderDashTicks : p.Period;
            Fx b = WanderTarget(cfg, in p, leg + 1);
            if (into >= dash - 1) return b;
            Fx a = WanderTarget(cfg, in p, leg);
            return a + (b - a) * (into + 1) / dash;
        }

        /// <summary>
        /// Target of leg <paramref name="leg"/>: a random walk over the lane (-Amplitude to Amplitude) with steps of WanderDashMin to WanderDashMax, read WanderLegs steps forward and then back, so it is a pure
        /// function of the leg and every step (in a lane of at least 2 x WanderDashMin) has a length in that range.
        /// </summary>
        public static Fx WanderTarget(SimConfig cfg, in Platform p, int leg)
        {
            int cycle = 2 * SimConfig.WanderLegs;
            int i = leg % cycle;
            if (i > SimConfig.WanderLegs) i = cycle - i;
            Fx amp = p.Amplitude;
            Fx x = amp * Fx.FromRatio(Hash(p.Phase, 0) % 2001 - 1000, 1000);
            for (int j = 1; j <= i; j++)
            {
                Fx d = cfg.WanderDashMin + (cfg.WanderDashMax - cfg.WanderDashMin) * Fx.FromRatio(Hash(p.Phase, j) % 1001, 1000);
                int sign = (Hash(p.Phase + 7, j) & 1) == 0 ? 1 : -1;
                Fx room = sign > 0 ? amp - x : amp + x;
                if (room < d)
                {
                    Fx other = sign > 0 ? amp + x : amp - x;
                    if (other >= d || other > room) { sign = -sign; room = other; }
                    if (room < d) d = room;
                }
                x = x + d * sign;
            }
            return x;
        }

        // ------------------------------------------------------------------------------------------ extents

        /// <summary>
        /// Everything a platform can ever occupy: the centre travel left and right of Platform.X plus half the width (and the pier's opening halves, the taffy's
        /// breathing), and the surface travel above and below Platform.Y (including the sink under the hero). Used by the pickup placement and the overlap rules.
        /// </summary>
        public static void Extent(SimConfig cfg, in Platform p, out Fx left, out Fx right, out Fx up, out Fx down)
        {
            Fx half = p.Width / 2;
            Fx l = Fx.Zero, r = Fx.Zero;
            up = Fx.Zero; down = Fx.Zero;
            switch (p.Kind)
            {
                case PlatformKind.Moving:
                case PlatformKind.Ladybug:
                case PlatformKind.TurtleShuttle:
                case PlatformKind.SurfBoostWave:
                case PlatformKind.BambooFlick:
                case PlatformKind.JellyWobble:
                case PlatformKind.DewdropMirrorLeaf:
                    l = r = p.Amplitude; break;
                case PlatformKind.OrbitCap:
                    l = r = p.Amplitude; up = down = cfg.OrbitAmplitudeY; break;
                case PlatformKind.SwingPlank:
                    l = r = p.Amplitude; up = cfg.PlankRise; break;
                case PlatformKind.HiveLift:
                    if (p.Mode == Diagonal || p.Mode == Circle) l = r = p.Amplitude;
                    up = down = p.AmpY > Fx.Zero ? p.AmpY : cfg.HiveBobAmplitude; break;
                case PlatformKind.SproutLift:
                case PlatformKind.LanternLift:
                    if (p.Mode == Diagonal || p.Mode == Circle) l = r = p.Amplitude;
                    up = p.AmpY > Fx.Zero ? p.AmpY : MaxUp(cfg, p.Kind); break;
                case PlatformKind.SinkingRaft:
                    l = r = p.Amplitude; up = p.AmpY; down = p.AmpY + cfg.RaftSinkDepth; break;
                case PlatformKind.DragonflyDart:
                    if (p.Dir < 0) l = p.Amplitude; else r = p.Amplitude; break;
                case PlatformKind.CloverSwap:
                    if (p.Mode == Circle) l = r = p.Amplitude;
                    else if (p.Amplitude > Fx.Zero) { if (p.Phase == 0) r = p.Amplitude; else l = p.Amplitude; }
                    break;
                case PlatformKind.KelpTangle:
                    l = r = p.Amplitude; up = down = p.AmpY; break;
                case PlatformKind.TaffyStretch:
                    l = r = p.Amplitude; break;
                case PlatformKind.SplittingPier:
                    l = r = PierGap(cfg, p.Width) / 2; break;
                case PlatformKind.SquishCap:
                    down = cfg.SquishDepth; break;
                case PlatformKind.SandcastleStep:
                    up = p.Amplitude; break;
            }
            left = p.X - half - l;
            right = p.X + half + r;
        }

        /// <summary>Splitting Pier: the full gap width of a pier of width <paramref name="w"/>.</summary>
        public static Fx PierGap(SimConfig cfg, Fx w)
        {
            if (w < Fx.FromRatio(35, 10)) return cfg.PierGap3;
            return w < Fx.FromInt(5) ? cfg.PierGap4 : (w < Fx.FromInt(7) ? cfg.PierGap6 : cfg.PierGap8);
        }

        // ------------------------------------------------------------------------------------------ row finishing

        /// <summary>
        /// Finishes the platforms of one generated row, <c>plats[from .. Count - 1]</c> (the spine platform first; a Clover pair is the first two).
        /// <paramref name="gap"/> = height above the row below, <paramref name="belowUp"/> = the highest rise of anything on that row, <paramref name="mayAddMate"/> false for authored rows.
        /// A mover row keeps at most ONE static neighbour (about half of the movers that may have one get it); the other rows only lose a neighbour that the
        /// spine platform's motion would touch. <paramref name="pinned"/>: the row below aims at this platform (<see cref="AimsNextRow"/>), so its home x stays where the layout put it.
        /// </summary>
        public static void FinishRow(SimConfig cfg, List<Platform> plats, int from, int seed, Fx gap, Fx belowUp, bool mayAddMate, bool pinned, Fx mateWidth = default)
        {
            if (from >= plats.Count) return;
            Platform p = plats[from];
            Fx screen = cfg.ScreenWidth;
            if (!IsMover(p.Kind))
            {
                if (p.Kind == PlatformKind.JellyWobble)
                {
                    p.Amplitude = cfg.JellyAmplitude;   // shakes all the time, also at a wall (moved inward)
                    Fx edge = p.Width / 2 + p.Amplitude;
                    p.X = Fx.Clamp(p.X, edge, screen - edge);
                    plats[from] = p;
                }
                else if (p.Kind == PlatformKind.UndertowPad && p.Dir == 0)
                {
                    p.Dir = p.X < screen / 2 ? 1 : -1;
                    plats[from] = p;
                }
                Fx l0, r0, u0, d0;
                Extent(cfg, in p, out l0, out r0, out u0, out d0);
                if (l0 == p.X - p.Width / 2 && r0 == p.X + p.Width / 2) return;   // a platform that never leaves its own footprint keeps its neighbours
                for (int i = plats.Count - 1; i > from; i--)
                {
                    Platform m = plats[i];
                    Fx l, r, u, d;
                    Extent(cfg, in m, out l, out r, out u, out d);
                    if (r + cfg.MoverMateAir <= l0 || l >= r0 + cfg.MoverMateAir) continue;
                    if (p.Width >= Fx.FromInt(9)) continue;
                    plats.RemoveAt(i);
                }
                return;
            }

            int h = Hash(seed ^ 0x4D6F7665, p.Row);
            bool pair = p.Kind == PlatformKind.CloverSwap && p.Mode != Circle && p.Amplitude > Fx.Zero && plats.Count > from + 1 && plats[from + 1].Kind == PlatformKind.CloverSwap;
            // only the mover (and its twin) stays; the neighbour below is the only one the row may have
            int keep = pair ? 2 : 1;
            if (plats.Count > from + keep) plats.RemoveRange(from + keep, plats.Count - from - keep);
            if (pair) return;

            int mode = Default;
            if (p.Kind == PlatformKind.HiveLift || p.Kind == PlatformKind.LanternLift) mode = Vertical + h % 3;
            else if (p.Kind == PlatformKind.SproutLift) mode = Vertical;   // owner 2026-12-01: the sprout only ever goes up and down
            else if (p.Kind == PlatformKind.SinkingRaft) mode = Vertical + h % 2;
            else if (p.Kind == PlatformKind.CloverSwap) mode = Circle;   // no pair fitted: the lone clover (marker) slides on its own row
            if (pinned && (p.Kind == PlatformKind.HiveLift || p.Kind == PlatformKind.LanternLift)) mode = Vertical;
            bool alone = AlwaysAlone(p.Kind) || mode == Diagonal || mode == Circle;

            bool wholeRow = p.Kind == PlatformKind.Moving || p.Kind == PlatformKind.Ladybug || p.Kind == PlatformKind.TurtleShuttle || p.Kind == PlatformKind.SurfBoostWave
                || p.Kind == PlatformKind.DragonflyDart || p.Kind == PlatformKind.DewdropMirrorLeaf || p.Kind == PlatformKind.SwingPlank || (p.Kind == PlatformKind.SinkingRaft && mode == Vertical);

            Fx w = p.Width, halfW = w / 2;
            Fx lo = halfW, hi = screen - halfW;
            bool mate = false;
            Platform m2 = new Platform();
            if (!alone && mayAddMate && ((h >> 8) & 1) == 0)
            {
                bool right = p.X < screen / 2;
                int first = (h >> 12) % 3;
                for (int t = 0; t < 3 && !mate; t++)
                {
                    int pick = (first + t) % 3;
                    Fx mw = pick == 0 ? Fx.FromInt(2) : (pick == 1 ? Fx.FromInt(3) : Fx.FromRatio(15, 10));
                    PlatformKind mk = pick != 2 && (h >> 16) % 5 == 0 ? PlatformKind.Crumble : PlatformKind.Normal;
                    if (mk == PlatformKind.Crumble) mw = Fx.FromInt(2);
                    if (mateWidth > Fx.Zero && mw > mateWidth) mw = mateWidth;   // ramped rows: a neighbour is never wider than the row's block
                    Fx nlo = right ? halfW : mw + cfg.MoverMateAir + halfW;
                    Fx nhi = right ? screen - mw - cfg.MoverMateAir - halfW : screen - halfW;
                    Fx need = wholeRow ? cfg.MoverMinLane : (p.Kind == PlatformKind.KelpTangle ? cfg.KelpDrift * 2 : Fx.Zero);
                    if (nhi - nlo < need) continue;
                    if (!wholeRow && p.Kind != PlatformKind.BambooFlick && (p.X < nlo || p.X > nhi)) continue;   // an up-and-down mover stays where the layout put it
                    if (p.Kind == PlatformKind.BambooFlick && Fx.Abs(Fx.Clamp(p.X, nlo, nhi) - p.X) > cfg.FlickSlide) continue;
                    lo = nlo; hi = nhi;
                    m2.Row = p.Row;
                    m2.Kind = mk;
                    m2.Y = p.Y;
                    m2.Width = mw;
                    m2.X = right ? screen - mw / 2 : mw / 2;
                    mate = true;
                }
            }

            Fx room = gap - MinHeightSeparation - belowUp;   // how far down this platform may travel
            Fx laneHalf = (hi - lo) / 2;
            if (laneHalf < Fx.Zero) laneHalf = Fx.Zero;
            Fx laneMid = lo + (hi - lo) / 2;
            p.Mode = mode;
            switch (p.Kind)
            {
                case PlatformKind.Moving:
                case PlatformKind.Ladybug:
                case PlatformKind.SurfBoostWave:
                    {
                        Fx speed = p.Kind == PlatformKind.Ladybug ? cfg.LadybugSpeed : (p.Kind == PlatformKind.SurfBoostWave ? cfg.SurfTravelSpeed : cfg.MovingSpeed);
                        p.X = laneMid; p.Amplitude = laneHalf;
                        p.Period = Even(Ticks(laneHalf * 4, speed));
                        p.Phase = (h >> 4) % p.Period;
                        break;
                    }
                case PlatformKind.TurtleShuttle:
                    p.X = laneMid; p.Amplitude = laneHalf;
                    p.Period = 2 * (cfg.TurtlePauseTicks + Ticks(laneHalf * 2, cfg.TurtleSpeed));
                    p.Phase = (h >> 4) % p.Period;
                    break;
                case PlatformKind.SwingPlank:
                    {
                        p.X = laneMid; p.Amplitude = laneHalf;
                        int per = Even((laneHalf * cfg.PlankTicksPerUnit).FloorToInt());
                        p.Period = per < cfg.PlankMinPeriodTicks ? cfg.PlankMinPeriodTicks : per;
                        p.Phase = (h >> 4) % p.Period;
                        break;
                    }
                case PlatformKind.DragonflyDart:
                    {
                        p.Dir = p.X < screen / 2 ? 1 : -1;   // darts to the far side of the free row
                        p.X = p.Dir > 0 ? lo : hi;
                        p.Amplitude = hi - lo;
                        p.Period = 0;
                        p.Phase = (h >> 4) % DartTotalTicks(cfg, in p);
                        break;
                    }
                case PlatformKind.DewdropMirrorLeaf:
                    p.X = laneMid; p.Amplitude = laneHalf;
                    p.Period = cfg.WanderDashTicks + cfg.WanderStopTicks;
                    p.Phase = h % 100000;
                    break;
                case PlatformKind.SinkingRaft:
                    {
                        Fx bob = Fx.Clamp(room - cfg.RaftSinkDepth, Fx.Zero, cfg.RaftBob);
                        if (mode == Diagonal)
                        {
                            p.Amplitude = Fx.Min(cfg.RaftDiagonalRun, laneHalf);
                            p.X = Fx.Clamp(p.X, lo + p.Amplitude, hi - p.Amplitude);
                            p.AmpY = Fx.Min(cfg.RaftDiagonalRise, bob);
                            p.Dir = (h & 4) == 0 ? 1 : -1;
                        }
                        else
                        {
                            p.X = laneMid; p.Amplitude = laneHalf;
                            p.AmpY = bob;
                        }
                        p.Period = Even(Ticks(p.Amplitude * 4, cfg.RaftDriftSpeed));
                        p.Phase = (h >> 4) % p.Period;
                        break;
                    }
                case PlatformKind.HiveLift:
                case PlatformKind.SproutLift:
                case PlatformKind.LanternLift:
                    {
                        Fx run = mode == Vertical ? Fx.Zero : Fx.Min(cfg.PathRun, laneHalf);
                        p.Amplitude = run;
                        p.X = Fx.Clamp(p.X, lo + run, hi - run);
                        p.AmpY = p.Kind == PlatformKind.HiveLift ? Fx.Clamp(room, cfg.HiveMinBob, cfg.HiveBobAmplitude) : MaxUp(cfg, p.Kind);
                        p.Period = p.Kind == PlatformKind.HiveLift ? cfg.HivePeriodTicks : (p.Kind == PlatformKind.SproutLift ? cfg.SproutPeriodTicks : cfg.LanternPeriodTicks);
                        p.Phase = (h >> 4) % p.Period;
                        p.Dir = (h & 4) == 0 ? 1 : -1;
                        break;
                    }
                case PlatformKind.KelpTangle:
                    p.Amplitude = Fx.Min(cfg.KelpDrift, laneHalf);
                    if (pinned) p.Amplitude = Fx.Max(Fx.Zero, Fx.Min(p.Amplitude, Fx.Min(p.X - lo, hi - p.X)));
                    p.X = Fx.Clamp(p.X, lo + p.Amplitude, hi - p.Amplitude);
                    p.AmpY = Fx.Clamp(room, Fx.Zero, cfg.KelpBob);
                    p.Period = cfg.KelpDriftTicks;
                    p.Phase = (h >> 4) % p.Period;
                    break;
                case PlatformKind.BambooFlick:
                    p.Mode = Default;
                    p.Amplitude = Fx.Min(cfg.FlickSlide, laneHalf);
                    if (pinned) p.Amplitude = Fx.Max(Fx.Zero, Fx.Min(p.Amplitude, Fx.Min(p.X - lo, hi - p.X)));
                    p.X = Fx.Clamp(p.X, lo + p.Amplitude, hi - p.Amplitude);
                    p.Period = cfg.FlickSlideTicks;
                    p.Phase = (h >> 4) % p.Period;
                    break;
                case PlatformKind.CloverSwap:
                    {
                        // a lone clover (owner 2026-12-01): its travel is drawn between PathRun (1.2 u) each way and the whole free row; the period grows with it, so every one slides at the same speed
                        Fx least = Fx.Min(cfg.PathRun, laneHalf);
                        p.Amplitude = least + (laneHalf - least) * Fx.FromRatio(Hash(h, 0x436C6F76) % 1001, 1000);
                        p.X = Fx.Clamp(p.X, lo + p.Amplitude, hi - p.Amplitude);
                        int per = Even((int)((long)cfg.CloverSwapPeriodTicks * p.Amplitude.Raw / cfg.PathRun.Raw));
                        p.Period = per < cfg.CloverSwapPeriodTicks / 2 ? cfg.CloverSwapPeriodTicks / 2 : per;
                        p.Phase = (h >> 4) % p.Period;
                        break;
                    }
                // OrbitCap keeps its drawn lap (unchanged); it only loses its neighbours
            }
            // The Surf Boost Wave and the Bamboo Flick push toward the middle from where they finally sit; at the exact middle the drawn direction stays.
            if ((p.Kind == PlatformKind.SurfBoostWave || p.Kind == PlatformKind.BambooFlick) && p.X != screen / 2) p.Dir = p.X < screen / 2 ? 1 : -1;
            plats[from] = p;
            if (mate) plats.Insert(from + 1, m2);
        }

        private static int Even(int t)
        {
            t &= ~1;
            return t < 2 ? 2 : t;
        }
    }
}
