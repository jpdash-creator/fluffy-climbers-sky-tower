using System;

namespace FluffyClimbers.Simulation
{
    /// <summary>What the previous spine platform was (the row below). The engine reads it to size and place the next row; the caller writes it back after the row is settled.</summary>
    public struct RowState
    {
        public Fx PrevX, PrevW, PrevY, PrevAmp;
        public PlatformKind PrevKind;
        public int PrevDir;
        /// <summary>Position inside a Moon Jelly Chain (0 first pad, 1, 2), -1 when the previous row is no jelly pad. Only kept when <see cref="RowRules.JellyChains"/> is on.</summary>
        public int JellyRun;
    }

    /// <summary>
    /// Which optional rule sets a row source follows. Levels follow all of them; the Endless and Time Attack tower follows none of the three (audit bug B9, kept on purpose until the
    /// simulation version changes: flip the flags then, SIM-15). <see cref="PostSnapMovingFix"/> is a quirk only the tower has.
    /// </summary>
    public struct RowRules
    {
        /// <summary>Moon Jelly Chain rows: stepped gaps, chain dx limits, exit limits.</summary>
        public bool JellyChains;
        /// <summary>The reach limit after a Kelp Tangle.</summary>
        public bool KelpReach;
        /// <summary>The x0.94 fair jump after a Teeter Cap.</summary>
        public bool TeeterReach;
        /// <summary>A Moving platform that is still wider than the drift limit after the painted-width snap becomes 2 u (the tower only).</summary>
        public bool PostSnapMovingFix;
        /// <summary>A Vanishing platform draws its blink phase from the geometry stream (the campaign does, the tower never did).</summary>
        public bool VanishPhase;

        public static RowRules Campaign { get { RowRules r = new RowRules(); r.JellyChains = true; r.KelpReach = true; r.TeeterReach = true; r.VanishPhase = true; return r; } }
        public static RowRules Tower { get { RowRules r = new RowRules(); r.PostSnapMovingFix = true; return r; } }
    }

    /// <summary>The row source of one row: where it sits in its layout ramp and how hard it is. A level reads (row, rows), a tower block (position in the 100 floors, 100).</summary>
    public struct RowDraw
    {
        public Fx D;                 // difficulty 0..1 of the row
        public LayoutSpec Layout;    // the ramp targets, null for the old difficulty draws
        public int Pos, PosRows;     // position inside the layout ramp and its length
        public int RowPattern;       // 0 ladder, 1 dense, 2 zigzag
        public int LevelIndex;       // level whose width and kind rules apply
        public SignatureKind Signature;
    }

    /// <summary>The spine platform the engine placed.</summary>
    public struct RowOut
    {
        public Fx X, W, Amp, Jm, Lo, Hi;
        public int Period, Phase, PDir;
        public bool Clover;          // a Clover Swap PAIR (homes X -/+ CloverH)
        public Fx CloverH;
    }

    /// <summary>
    /// ROW ENGINE (SIM-1): the placement of ONE spine platform by row rules, shared by the campaign level builder and the Endless / Time Attack tower. It is a set of pure static steps the
    /// row source calls in this order, with its own code between them: <see cref="DrawGap"/>, [row source picks the kind], <see cref="DrawWidth"/>, <see cref="ClampWidth"/>, [row source adjusts the
    /// width], <see cref="SnapRow"/>, <see cref="FitGap"/>, [row source adds the height], <see cref="Place"/>. The draw order of the Rng streams is part of the contract (levels and towers
    /// are golden). Hooks: <see cref="RowRules"/> flags (rule sets a source skips), <see cref="RowDraw"/> (the source's ramp), the kind table (<see cref="KindTable"/> traits, bounce-pad and region kinds),
    /// the caller's own steps between the calls (kind choice, gem and shelter rows, row mates and extras, settling). No platform list is touched here: the caller adds the platforms.
    /// </summary>
    public static class RowEngine
    {
        private static readonly Fx WidthEasyLo = Fx.FromInt(6), WidthEasyHi = Fx.FromInt(8);
        private static readonly Fx WidthHardLo = Fx.FromRatio(16, 10), WidthHardHi = Fx.FromRatio(24, 10);
        private static readonly Fx GapEasyLo = Fx.FromInt(2), GapEasyHi = Fx.FromInt(3);
        private static readonly Fx GapHardLo = Fx.FromRatio(38, 10), GapHardHi = Fx.FromRatio(52, 10);
        private static readonly Fx OffEasyLo = Fx.Zero, OffEasyHi = Fx.FromRatio(2, 5);
        private static readonly Fx OffHardLo = Fx.FromRatio(1, 5), OffHardHi = Fx.FromRatio(9, 10);
        private static readonly Fx JitterLo = Fx.FromRatio(85, 100), JitterHi = Fx.FromRatio(115, 100);
        private static readonly Fx MinWidth = Fx.FromRatio(14, 10);
        private static readonly Fx MaxWidth = Fx.FromRatio(95, 10);

        /// <summary>The initial state before row 1: the start platform (full screen wide at the middle, height 0).</summary>
        public static RowState Start(Fx screen)
        {
            RowState st = new RowState();
            st.PrevX = screen / 2; st.PrevW = screen; st.PrevY = Fx.Zero; st.PrevKind = PlatformKind.Normal; st.JellyRun = -1;
            return st;
        }

        /// <summary>The row's gap: the difficulty draw (always drawn, so the stream never moves), the layout curve over it, then the caps of the platform below (sticky, bounce pad, jelly pad).</summary>
        public static Fx DrawGap(SimConfig cfg, ref Rng rng, in RowDraw rd, in RowState st, out bool afterBounce)
        {
            Fx gap = rng.Range(Fx.Lerp(GapEasyLo, GapHardLo, rd.D), Fx.Lerp(GapEasyHi, GapHardHi, rd.D));
            if (rd.Layout != null) gap = rd.Layout.GapAt(rd.Pos, rd.PosRows);
            gap = Fx.Min(gap, cfg.NormalGapMax);
            if (st.PrevKind == PlatformKind.Sticky) gap = Fx.Min(gap, cfg.StickyNextGapMax);
            afterBounce = PlatformKinds.IsBouncePad(st.PrevKind) || st.PrevKind == PlatformKind.MoonJellyChain;   // a jelly pad launches too: the row after it (and after the chain) stays close
            if (afterBounce) gap = Fx.Min(gap, cfg.BounceNextGapMax);
            return gap;
        }

        /// <summary>The row's planned width: the difficulty draw with jitter and the row pattern (always drawn), then the layout's width block over it.</summary>
        public static Fx DrawWidth(ref Rng rng, in RowDraw rd)
        {
            Fx w = rng.Range(Fx.Lerp(WidthEasyLo, WidthHardLo, rd.D), Fx.Lerp(WidthEasyHi, WidthHardHi, rd.D));
            w = w * rng.Range(JitterLo, JitterHi);
            if (rd.RowPattern == 1) w = rng.Range(Fx.Lerp(Fx.FromRatio(26, 10), Fx.FromRatio(15, 10), rd.D), Fx.Lerp(Fx.FromRatio(32, 10), Fx.FromRatio(24, 10), rd.D));
            else if (rd.RowPattern == 2) w = rng.Range(Fx.FromRatio(28, 10), Fx.FromRatio(40, 10));
            w = Fx.Clamp(w, MinWidth, MaxWidth);
            if (rd.Layout != null) w = rd.Layout.WidthAt(rd.Pos, rd.PosRows);
            return w;
        }

        /// <summary>The width limits of the kind itself: a drifter is at most DriftMaxWidth wide, a region kind keeps the widths it exists at.</summary>
        public static Fx ClampWidth(SimConfig cfg, PlatformKind kind, Fx w, int level)
        {
            if (kind == PlatformKind.Moving && w > cfg.DriftMaxWidth) w = cfg.DriftMaxWidth;
            if (PlatformKinds.IsRegionNew(kind)) w = SpecialPlatforms.ConstrainWidth(cfg, kind, w, level);
            return w;
        }

        /// <summary>Snaps to the painted widths of the kind (the final snap pass finds nothing left to change).</summary>
        public static Fx SnapRow(SimConfig cfg, in RowRules rules, PlatformKind kind, Fx w)
        {
            w = LevelBuilder.SnapWidth(w, kind);
            if (rules.PostSnapMovingFix && kind == PlatformKind.Moving && w > cfg.DriftMaxWidth) w = Fx.FromInt(2);
            return w;
        }

        /// <summary>The final gap: capped by the narrower of the two platforms (laid-out ramps keep at least 3.7 u beside a 2 u platform or wider), by the kinds' own neighbour rules, and inside a jelly chain the stepped gaps. Updates <c>st.JellyRun</c>.</summary>
        public static Fx FitGap(SimConfig cfg, in RowRules rules, ref RowState st, bool laidOut, Fx maxGap, PlatformKind kind, Fx w, Fx gap)
        {
            gap = Fx.Min(gap, laidOut ? LevelBuilder.LayoutGapCap(maxGap, Fx.Min(w, st.PrevW)) : LevelBuilder.SmallPlatformGapCap(maxGap, Fx.Min(w, st.PrevW)));
            gap = SpecialPlatforms.ConstrainGap(cfg, kind, st.PrevKind, gap);   // hive neighbours: room for the bob
            if (rules.JellyChains)
            {
                // Moon Jelly Chain (Final Change 6): the rows of pad 1 and pad 2 sit JellyGap1 (4.6 u) and JellyGap2 (5.8 u) above the pad below: only the stepped launches (x1.15, x1.30) reach them
                st.JellyRun = kind == PlatformKind.MoonJellyChain ? (st.PrevKind == PlatformKind.MoonJellyChain ? st.JellyRun + 1 : 0) : -1;
                if (st.JellyRun >= 1) gap = st.JellyRun == 1 ? cfg.JellyGap1 : cfg.JellyGap2;
                else if (st.JellyRun == 0) gap = Fx.Min(gap, cfg.JellyEntryGapMax);
            }
            return gap;
        }

        /// <summary>
        /// Places the spine platform of the row <paramref name="gap"/> above the previous one: the reach limit and sideways step (offset draw, zigzag, jelly and clover limits), the next-x rules of the
        /// kind below, a Clover Swap pair (when <paramref name="cloverRoom"/>, the stack window has room for it), and the kind's own motion numbers. <paramref name="rng"/> is the geometry stream,
        /// <paramref name="specRng"/> the stream of the region kinds (the same variable in levels).
        /// </summary>
        public static RowOut Place(SimConfig cfg, in RowRules rules, ref Rng rng, ref Rng specRng, in RowState st, in RowDraw rd, PlatformKind kind, Fx w, Fx gap, bool afterBounce, bool cloverRoom)
        {
            Fx screen = cfg.ScreenWidth;
            Fx half = cfg.PlayerHalfWidth;
            Fx prevX = st.PrevX, prevW = st.PrevW;
            PlatformKind prevKind = st.PrevKind;
            int prevDir = st.PrevDir, jellyRun = st.JellyRun;
            Fx prevAmp = st.PrevAmp;
            LayoutSpec layout = rd.Layout;

            Fx jm = prevKind == PlatformKind.Sticky ? cfg.StickyJumpMultiplier : Fx.One;
            if (jellyRun >= 1) jm = cfg.JellyLaunchOf(jellyRun - 1);                  // the flight between two jelly pads is a launch
            if (prevKind == PlatformKind.UndertowPad) jm = cfg.UndertowReachFactor;   // layout rule only (Undertow Pad has no physics of its own since 2026-11-27; kept so layouts do not change)
            if (rules.TeeterReach && prevKind == PlatformKind.TeeterCap) jm = Fx.FromRatio(94, 100);   // Final Change 6: the fair jump from a Teeter Cap is x0.94 or better
            Fx offFrac = rng.Range(Fx.Lerp(OffEasyLo, OffHardLo, rd.D), Fx.Lerp(OffEasyHi, OffHardHi, rd.D));
            if (layout != null) offFrac = offFrac * layout.OffsetPercent / 100;
            Fx dx = offFrac * screen;
            Fx dxLimit = cfg.LayoutMaxReachDx(gap, jm) * 6 / 10 + (prevW + w) / 2 + half;
            if (afterBounce) dxLimit = Fx.Min(dxLimit, cfg.BounceNextDxMax + (prevW + w) / 2);
            if (rules.JellyChains && prevKind == PlatformKind.MoonJellyChain) dxLimit = Fx.Min(dxLimit, cfg.JellyExitDxMax + (prevW + w) / 2);   // integration 2026-11-26: the flight after the last pad lands at most JellyExitDxMax beyond its edges
            if (rules.KelpReach && prevKind == PlatformKind.KelpTangle) dxLimit = Fx.Min(dxLimit, cfg.KelpNextDxMax + (prevW + w) / 2);   // integration 2026-11-25
            if (prevKind == PlatformKind.IncenseMistBank) dxLimit = Fx.Min(dxLimit, cfg.MistNextDxMax + (prevW + w) / 2);   // Final Change 6: a damped jump reaches less
            dx = Fx.Min(dx, dxLimit);
            if (jellyRun == 0) dx = Fx.Min(dx, cfg.JellyEntryDxMax);
            if (jellyRun >= 1) dx = Fx.Min(dx, cfg.JellyNextDxMax);   // chained pads sit close together: the stepped flight must land inside the chain window

            int dir = rng.Next(2) == 0 ? -1 : 1;
            Fx lo = w / 2, hi = screen - w / 2;
            if (rd.RowPattern == 2)
            {
                // Zigzag: sweep to the far side each row; the reach limit still bounds the distance.
                dir = prevX < screen / 2 ? 1 : -1;
                dx = Fx.Max(dx, layout != null ? screen / 3 * layout.OffsetPercent / 100 : screen / 3);
                dx = Fx.Min(dx, dxLimit);
            }
            if (jellyRun >= 1) dx = Fx.Min(dx, cfg.JellyNextDxMax);   // (again after the zigzag sweep)
            if (jellyRun == 0) dx = Fx.Min(dx, cfg.JellyEntryDxMax);
            // the row after a clover pair is reachable from either home
            if (prevKind == PlatformKind.CloverSwap) dx = Fx.Min(dx, Fx.Max(Fx.Zero, dxLimit - prevAmp));   // a Clover Swap pair: prevX is its centre, prevAmp the half distance between the homes (2026-11-26)
            Fx x = prevX + dx * dir;
            if (x < lo || x > hi) x = prevX - dx * dir;
            x = Fx.Clamp(x, lo, hi);
            // After a dandelion the next platform sits where the arrow points (the launch carries the player sideways).
            if (prevKind == PlatformKind.Dandelion && prevDir != 0) x = SpecialPlatforms.DandelionNextX(cfg, ref specRng, prevX, prevDir, w, screen);
            // After a licorice belt the next platform sits where the belt does not carry (toward the middle): the belt runs away from it.
            if (prevKind == PlatformKind.LicoriceBelt && prevDir != 0) x = SpecialPlatforms.BeltNextX(prevX, prevDir, dx, w, screen);
            // After a bamboo flick the next platform sits where the stalk flings you (toward the middle), FlickNextDxMin..Max away.
            if (prevKind == PlatformKind.BambooFlick && prevDir != 0) x = SpecialPlatforms.FlickNextX(cfg, ref specRng, prevX, prevDir, w, screen);
            // After Dizzy Spores steering is locked: the next platform overlaps the spores, so a straight jump reaches it.
            if (prevKind == PlatformKind.DizzySpores) x = SpecialPlatforms.DizzyNextX(cfg, prevX, prevW, w, x, screen);
            // After a dragonfly dart the next platform sits over the dart path, reachable from the resting and from the darted position.
            if (prevKind == PlatformKind.DragonflyDart && prevDir != 0) x = SpecialPlatforms.DartNextX(prevX, prevDir, prevAmp, x, dxLimit, w, screen);

            // Clover Swap (2026-11-26): a PAIR of slabs on this row (homes x -/+ h), both inside the walls and within reach of the row below; the stack rule leaves room for the pair.
            // No pair fits = one lone clover slab (Amplitude 0, never moves, lands like a Normal slab).
            bool clover = false;
            Fx cloverH = Fx.Zero;
            if (kind == PlatformKind.CloverSwap)
            {
                Fx cc = x, cw = w;
                if (cloverRoom && SpecialPlatforms.CloverPair(cfg, prevX, dxLimit - w / 2, screen, ref cc, ref cw, out cloverH)) { clover = true; x = cc; w = cw; }
            }

            Fx amp = Fx.Zero;
            int period = 0, phase = 0, pdir = 0;
            if (clover)
            {
                amp = cloverH * 2;   // Platform.Amplitude = the distance between the two homes
            }
            else if (PlatformKinds.IsRegionNew(kind))
            {
                SpecialPlatforms.Params(cfg, ref specRng, kind, x, Fx.Min(x - lo, hi - x), screen, out amp, out period, out phase, out pdir);
                SpecialPlatforms.FinishParams(cfg, kind, x, w, screen, prevKind, ref amp, ref period, ref phase, ref pdir);   // dart length, mirror limit (Final Change 6)
                x = SpecialPlatforms.FitSwing(kind, x, w, amp, screen, prevX, dxLimit);   // Ladybug / Turtle keep their whole path (never amplitude 0 at a wall)
            }
            else if (kind == PlatformKind.Moving)
            {
                Fx want = rd.Signature == SignatureKind.DriftingPlatforms
                    ? rng.Range(cfg.DriftAmplitudeMin, cfg.DriftAmplitudeMax)
                    : rng.Range(Fx.Half, Fx.One);
                amp = want;   // the full drawn amplitude (owner 2026-11-25: a Moving platform at a wall got amplitude 0 and never moved); FitSwing moves it inward so the path fits
                x = SpecialPlatforms.FitSwing(kind, x, w, amp, screen, prevX, dxLimit);
                period = 2 * rng.Range(90, 150);
                phase = rng.Next(period);
            }
            else if (kind == PlatformKind.Vanishing && rules.VanishPhase) phase = rng.Next(cfg.VanishVisibleTicks + cfg.VanishHiddenTicks);

            RowOut o = new RowOut();
            o.X = x; o.W = w; o.Amp = amp; o.Jm = jm; o.Lo = lo; o.Hi = hi;
            o.Period = period; o.Phase = phase; o.PDir = pdir; o.Clover = clover; o.CloverH = cloverH;
            return o;
        }
    }
}
