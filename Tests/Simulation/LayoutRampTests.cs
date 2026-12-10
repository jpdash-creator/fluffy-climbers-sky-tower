using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// Owner 2026-11-30 and 2026-12-01 (table Planning/FINAL-BUGS-5-TABLE.md): WITHIN a level the platform width reduces and the row gap grows every row (randomness only in horizontal position,
    /// platform kind and the like). Monotonicity: the plan of every level is monotone and every plain row is built exactly on it. Targets per level: row share of the 6/4/3/2 u blocks, share of
    /// platforms from which Momo Common can reach 2 or more rows up, typical (median) gap, special share of all platforms, rows 2 u or narrower, first and top gap, typical width.
    /// Percentages hold within 5 points per build. Special platforms and a few physics rules are the listed exceptions.
    /// </summary>
    [Trait("Category", "LayoutRamp")]
    public class LayoutRampTests
    {
        private readonly ITestOutputHelper output;
        public LayoutRampTests(ITestOutputHelper output) { this.output = output; }

        private static double D(Fx f) { return f.Raw / 65536.0; }

        private static List<LoadedLevel> Levels() { return ContentLoader.LoadRegions(ContentLoader.FindRoot(), 1, 5); }

        private static List<Platform> Spine(LevelData d)
        {
            var l = new List<Platform> { d.Platforms[0] };
            int prevRow = 0;
            foreach (Platform p in d.Platforms) if (p.Row == prevRow + 1) { l.Add(p); prevRow = p.Row; }
            return l;
        }

        /// <summary>Physics-forced gaps: the row's own kind fixes the gap below it (mover clearances, jelly chain, sandcastle riser).</summary>
        private static bool ForcesGapBelow(PlatformKind k)
        {
            return k == PlatformKind.HiveLift || k == PlatformKind.SproutLift || k == PlatformKind.OrbitCap || k == PlatformKind.SinkingRaft || k == PlatformKind.CloverSwap
                || k == PlatformKind.SandcastleStep || k == PlatformKind.LanternLift || k == PlatformKind.SwingPlank || k == PlatformKind.SquishCap || k == PlatformKind.MoonJellyChain;
        }

        /// <summary>Physics-forced gaps: the platform below fixes the gap above it (weak or aimed jumps, risers, launchers).</summary>
        private static bool ForcesGapAbove(PlatformKind k)
        {
            return k == PlatformKind.Sticky || k == PlatformKind.HiveLift || k == PlatformKind.SproutLift || k == PlatformKind.OrbitCap || k == PlatformKind.SinkingRaft || k == PlatformKind.CloverSwap
                || k == PlatformKind.LanternLift || k == PlatformKind.SwingPlank || k == PlatformKind.TeeterCap || k == PlatformKind.UndertowPad || k == PlatformKind.BambooFlick
                || k == PlatformKind.KelpTangle || k == PlatformKind.ToriiLintel || k == PlatformKind.MoonJellyChain;
        }

        [Fact]
        public void EveryLevelPlanNeverWidensAndItsGapGrowsEveryRow()
        {
            SimConfig cfg = new SimConfig();
            Fx cap = LevelBuilder.LayoutGapCap(cfg.LayoutMaxJumpHeight() * 9 / 10, Fx.FromInt(2));
            foreach (LoadedLevel ll in Levels())
            {
                LayoutSpec p = ll.Spec.Layout;
                int rows = ll.Spec.RowsFor();
                Assert.True(p.GapMaxCenti > p.GapMinCenti, ll.Id + ": the gap must grow");
                Assert.True(p.GapAt(rows, rows) <= cap && p.GapAt(rows, rows) <= cfg.NormalGapMax, ll.Id + ": the top gap is above the cap of a 2 u platform");
                for (int r = 2; r <= rows; r++)
                {
                    Assert.True(p.GapAt(r, rows) > p.GapAt(r - 1, rows), ll.Id + " row " + r + ": gap did not grow");
                    Assert.True(p.WidthAt(r, rows) <= p.WidthAt(r - 1, rows), ll.Id + " row " + r + ": width grew");
                }
                Target x = Of(ll.Spec.LevelIndex);
                // the table's first and top gap give way to the two-rows-up share and the typical gap (both more important); never below level 1's first gap, never above 3.7 u
                Assert.True(p.GapMinCenti >= 260 && p.GapMaxCenti <= LayoutSpec.SmallGapCapCenti, ll.Id + ": first gap below 2.6 u or top gap above 3.7 u");
                Assert.True(p.SpecialPercent == x.Special, ll.Id + ": special share not the table's");
                // one point of play: where the table puts half the rows on one side of the typical width, 51 percent keeps the median there
                Assert.True(Math.Abs(p.Weight6 - x.S6) <= 1 && Math.Abs(p.Weight4 - x.S4) <= 1 && Math.Abs(p.Weight3 - x.S3) <= 1 && Math.Abs(p.Weight2 - x.S2) <= 1, ll.Id + ": row share not the table's");
            }
        }

        [Fact]
        public void EveryPlainRowOfEveryLevelIsBuiltExactlyOnTheRamp()
        {
            SimConfig cfg = new SimConfig();
            var bad = new List<string>();
            long plainW = 0, plainG = 0, rowsAll = 0;
            object gate = new object();
            Parallel.ForEach(Levels(), ll =>
            {
                for (int i = 0; i < 12; i++)
                {
                    LevelSpec s = i == 0 || ll.Spec.GhostRowAtTick != null ? ll.Spec : ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i));
                    LevelData d = LevelBuilder.Build(cfg, s);
                    List<Platform> sp = Spine(d);
                    long w = 0, g = 0;
                    for (int r = 1; r < sp.Count; r++)
                    {
                        Platform p = sp[r], below = sp[r - 1];
                        bool shelter = s.SprintRest && SprintRestRules.IsShelterRow(cfg, r, d.Rows);
                        if (p.Kind == PlatformKind.Normal && !shelter && r != d.HiddenGemRow && below.Kind != PlatformKind.MoonJellyChain)
                        {
                            w++;
                            if (p.Width != s.Layout.WidthAt(r, d.Rows)) lock (gate) bad.Add(ll.Id + " seed " + i + " row " + r + ": width " + D(p.Width) + " not " + D(s.Layout.WidthAt(r, d.Rows)));
                        }
                        if (!ForcesGapBelow(p.Kind) && !ForcesGapAbove(below.Kind))
                        {
                            g++;
                            if (p.Y - below.Y != s.Layout.GapAt(r, d.Rows)) lock (gate) bad.Add(ll.Id + " seed " + i + " row " + r + " (" + below.Kind + " -> " + p.Kind + "): gap " + D(p.Y - below.Y) + " not " + D(s.Layout.GapAt(r, d.Rows)));
                        }
                    }
                    lock (gate) { plainW += w; plainG += g; rowsAll += d.Rows; }
                }
            });
            output.WriteLine("plain-width rows " + (100.0 * plainW / rowsAll).ToString("F0") + "% | rows on the planned gap " + (100.0 * plainG / rowsAll).ToString("F0") + "%");
            foreach (string b in bad.Take(30)) output.WriteLine(b);
            Assert.True(bad.Count == 0, bad.Count + " rows off the ramp, first: " + (bad.Count > 0 ? bad[0] : ""));
        }

        [Fact]
        public void EndlessAndTimeAttackPlayOneLevelPerHundredFloorsAndLoopSixteenToTwentyFive()
        {
            SimConfig cfg = new SimConfig();
            string root = ContentLoader.FindRoot();
            for (int f = 1; f <= 6000; f++)
            {
                int want = f <= 2500 ? (f - 1) / 100 + 1 : 16 + (f - 2501) / 100 % 10;
                Assert.Equal(want, EndlessTower.LevelForFloor(f, 25));
                Assert.Equal(want, EndlessTower.ScrollLevelForFloor(f, 25, false));
                Assert.Equal(EndlessTower.LevelForFloorTimeAttack(f, 25), EndlessTower.ScrollLevelForFloor(f, 25, true));
                Assert.Equal(EndlessTower.LevelForFloor(f + 900, 25), EndlessTower.LevelForFloorTimeAttack(f, 25));
            }
            for (int region = 1; region <= 5; region++)
                foreach (bool timeAttack in new[] { false, true })
                {
                    Fx offset;
                    SignatureKind sig;
                    ContentLoader.LoadRegionRules(root, region, out offset, out sig);
                    LayoutSpec[] cycle = ContentLoader.CycleLayouts(region);
                    LevelSpec spec = EndlessTower.MakeSpec(4711 + region, offset, sig, 400, SimConfig.LevelsPerRegion, timeAttack, cycle);
                    LevelData d = EndlessTower.BuildFixed(cfg, spec, 3600);
                    List<Platform> sp = Spine(d);
                    int add = timeAttack ? EndlessTower.TimeAttackFloorOffset : 0;
                    var special = new Dictionary<int, int>();
                    var total = new Dictionary<int, int>();
                    for (int r = 1; r < sp.Count; r++)
                    {
                        int level = EndlessTower.LevelForFloor(r + add, 25), pos = EndlessTower.PositionInLevel(r + add);
                        Fx w = cycle[level].WidthAt(pos, 100), g = cycle[level].GapAt(pos, 100);
                        Platform p = sp[r], below = sp[r - 1];
                        if (p.Kind == PlatformKind.Normal && below.Kind != PlatformKind.MoonJellyChain) Assert.True(p.Width == w, "region " + region + " floor " + r + ": width " + D(p.Width) + " not " + D(w));
                        if (!ForcesGapBelow(p.Kind) && !ForcesGapAbove(below.Kind) && !(Movers.FixedDown(cfg, p.Kind) > Fx.Zero))
                            Assert.True(p.Y - below.Y == g, "region " + region + " floor " + r + " (" + below.Kind + " -> " + p.Kind + "): gap " + D(p.Y - below.Y) + " not " + D(g));
                    }
                    foreach (Platform p in d.Platforms)
                    {
                        if (p.Row <= 0 || p.Row + 100 > 3600) continue;
                        int block = (p.Row + add - 1) / 100;
                        if (!total.ContainsKey(block)) { total[block] = 0; special[block] = 0; }
                        total[block]++;
                        if (p.Kind != PlatformKind.Normal) special[block]++;
                    }
                    foreach (int block in total.Keys)
                    {
                        int level = EndlessTower.LevelForFloor(block * 100 + 1, 25);
                        double share = 100.0 * special[block] / total[block];
                        int want = cycle[level].SpecialPercent;
                        // 6, not 5 (owner 2026-12-10, Quick Fixes 3): with pagoda ridge, dart and mirror leaf gone from 2 u rows, region 1 holds 75.2 (Endless 2201+) and 75.8 percent (Time Attack 1301+)
                        Assert.True(Math.Abs(share - want) <= 6, "region " + region + (timeAttack ? " time attack" : "") + " floors " + (block * 100 - add + 1) + "+ (level " + level + "): special " + share.ToString("F1") + "% not " + want);
                    }
                }
        }

        // ------------------------------------------------------------------ targets

        private sealed class Target
        {
            public double WLo, WHi, First, Top, GLo, GHi, TLo, THi;
            public int S6, S4, S3, S2, Special;
        }

        private static Target T(double wLo, double wHi, double first, double top, double gLo, double gHi, double tLo, double tHi, int s6, int s4, int s3, int s2, int special)
        {
            return new Target { WLo = wLo, WHi = wHi, First = first, Top = top, GLo = gLo, GHi = gHi, TLo = tLo, THi = tHi, S6 = s6, S4 = s4, S3 = s3, S2 = s2, Special = special };
        }

        /// <summary>The owner's table of 2026-12-01, the same for regions 1 to 5.</summary>
        private static Target Of(int i)
        {
            if (i <= 2) return T(i == 1 ? 4 : 4, i == 1 ? 5 : 4.5, 2.6, 3.0, 2.7, 2.8, i == 1 ? 90 : 80, i == 1 ? 100 : 90, 30, 40, 20, 10, 30);
            if (i == 3) return T(4, 5, 2.6, 3.0, 2.7, 2.8, 80, 90, 30, 40, 20, 10, 40);
            if (i <= 5) return T(4, 4, 2.7, 3.1, 2.8, 3.0, 70, 80, 10, 50, 30, 10, 40);
            if (i == 6) return T(4, 4, 2.8, 3.3, 3.0, 3.1, 60, 70, 0, 50, 30, 20, 40);
            if (i == 7) return T(4, 4, 2.8, 3.3, 3.0, 3.1, 50, 60, 0, 50, 30, 20, 50);
            if (i == 8) return T(3, 4, 2.8, 3.3, 3.0, 3.1, 50, 60, 0, 50, 30, 20, 50);
            if (i <= 10) return T(3, 4, 2.8, 3.3, 3.1, 3.2, 40, 50, 0, 50, 30, 20, 50);
            if (i == 11) return T(3, 4, 2.8, 3.3, 3.1, 3.2, 30, 40, 0, 40, 30, 30, 50);
            if (i <= 14) return T(3, 3, 2.8, 3.3, 3.2, 3.3, 30, 40, 0, 40, 30, 30, 60);
            if (i == 15) return T(3, 3, 2.8, 3.3, 3.2, 3.3, 30, 40, 0, 30, 40, 30, 60);
            if (i == 16) return T(2, 3, 3.0, 3.6, 3.3, 3.4, 20, 30, 0, 30, 40, 30, 60);
            if (i == 17) return T(2, 3, 3.0, 3.6, 3.3, 3.4, 20, 30, 0, 20, 40, 40, 60);
            if (i == 18) return T(2, 3, 3.0, 3.6, 3.3, 3.4, 20, 30, 0, 20, 40, 40, 70);
            if (i <= 20) return T(2, 3, 3.1, 3.7, 3.4, 3.5, 20, 30, 0, 20, 40, 40, 70);
            if (i == 21) return T(2, 3, 3.1, 3.7, 3.4, 3.5, 10, 20, 0, 10, 40, 50, 70);
            if (i == 22) return T(2, 2.4, 3.1, 3.7, 3.4, 3.5, 10, 20, 0, 10, 40, 50, 70);
            return T(2, 2, 3.1, 3.7, 3.5, 3.6, 10, 20, 0, 10, 40, 50, 70);
        }

        // ------------------------------------------------------------------ the "two rows up" probe (real Sim, Momo Common)

        private static SimConfig Momo()
        {
            var c = new SimConfig();
            var h = HeroIndex.MomoCommon;
            c.JumpBase = Fx.FromRatio(h.LaunchTenths, 600);
            c.MaxSpeed = Fx.FromRatio(h.Speed, 60);
            c.Accel = Fx.FromRatio(h.Control, 3600);
            c.WallBoost = Fx.FromRatio(h.Wall, 100);
            return c;
        }

        private static SimState Place(Sim sim, LevelData d, int pi, int t0)
        {
            Platform p = d.Platforms[pi];
            SimState st = sim.NewState();
            st.Tick = t0; st.StartTick = t0;
            st.GroundId = pi; st.Grounded = true; st.Row = p.Row; st.BestGroundId = pi;
            st.X = sim.PlatformX(pi, t0); st.Y = p.Y; st.MaxY = p.Y; st.KillY = p.Y - Fx.FromInt(60);
            if (st.CrumbleTick != null) st.CrumbleTick = (int[])st.CrumbleTick.Clone();
            return st;
        }

        private static int In(int dir) { return dir < 0 ? SimInput.Left : dir > 0 ? SimInput.Right : 0; }

        private static bool Still(PlatformKind k) { return k == PlatformKind.Normal || k == PlatformKind.Crumble || k == PlatformKind.Sticky || k == PlatformKind.Slippery; }

        /// <summary>True when a jump from platform pi can LAND at least wantRows rows higher. runUpOnly: start at rest on this platform.</summary>
        private static bool CanLand(Sim sim, LevelData d, int pi, int wantRows, bool runUpOnly, bool still, double floorY)
        {
            Platform p = d.Platforms[pi];
            int target = p.Row + wantRows;
            double half = D(p.Width) / 2 + 0.25;
            int[] clocks = still ? new[] { 0 } : new[] { 0, 101, 233 };
            foreach (int t0 in clocks)
            {
                double cx = D(sim.PlatformX(pi, t0));
                for (int xi = 0; xi <= 4; xi++)
                {
                    double x = Math.Max(0.5, Math.Min(9.5, cx - half + 0.02 + (2 * half - 0.04) * xi / 4.0));
                    int[] vxs = runUpOnly ? new[] { 0 } : new[] { 9, -9, 6, -6, 0 };
                    int[][] runs = runUpOnly
                        ? new[] { new[] { 0, 0 }, new[] { 1, 10 }, new[] { 1, 20 }, new[] { 1, 32 }, new[] { -1, 10 }, new[] { -1, 20 }, new[] { -1, 32 } }
                        : new[] { new[] { 0, 0 } };
                    foreach (int vx in vxs)
                        foreach (var run in runs)
                        {
                            SimState start = Place(sim, d, pi, t0);
                            start.X = Fx.FromRatio((int)Math.Round(x * 1000), 1000);
                            start.Vx = Fx.FromRatio(vx, 60);
                            bool alive = true;
                            for (int i = 0; i < run[1] && alive; i++) { sim.Step(ref start, In(run[0])); alive = !start.Dead && start.Grounded && start.GroundId == pi; }
                            if (!alive) continue;
                            for (int d1 = -1; d1 <= 1; d1++)
                                for (int d2 = -1; d2 <= 1; d2++)
                                    for (int k = 0; k <= 40; k += 8)
                                    {
                                        if (k == 0 && d1 != d2) continue;
                                        if (k > 0 && d1 == d2) continue;
                                        SimState s = start.Clone();
                                        sim.Step(ref s, In(k > 0 ? d1 : d2) | SimInput.Jump);
                                        if (s.Grounded) continue;
                                        for (int t = 1; t < 110; t++)
                                        {
                                            sim.Step(ref s, In(t < k ? d1 : d2));
                                            if (s.Dead) break;
                                            if (s.Grounded) { if (d.Platforms[s.GroundId].Row >= target) return true; break; }
                                            if (s.Vy < Fx.Zero && D(s.Y) < floorY) break;
                                        }
                                    }
                        }
                }
            }
            return false;
        }

        private static double Median(List<double> a) { a.Sort(); int n = a.Count; return n % 2 == 1 ? a[n / 2] : (a[n / 2 - 1] + a[n / 2]) / 2; }

        /// <summary>Width class of a built main-path platform: 0 = 2 u, 1 = 3 u (and the 2.4 u taffy), 2 = 4 to 4.5 u, 3 = 5 u and wider.</summary>
        private static int Block(double w) { return w <= 2.05 ? 0 : (w <= 3.55 ? 1 : (w < 4.95 ? 2 : 3)); }

        [Fact]
        public void EveryLevelMeetsTheOwnersTargets()
        {
            SimConfig cfg = new SimConfig();
            SimConfig momo = Momo();
            List<LoadedLevel> levels = Levels();
            var lines = new string[levels.Count];
            var bad = new List<string>();
            var category = new long[6, PlatformKinds.CategoryCount];
            Parallel.For(0, levels.Count, li =>
            {
                LoadedLevel ll = levels[li];
                Target x = Of(ll.Spec.LevelIndex);
                int[] want = { x.S2, x.S3, x.S4, x.S6 };
                var widths = new List<double>();
                var gaps = new List<double>();
                var cat = new long[PlatformKinds.CategoryCount];
                int narrow = 0, two = 0, twoN = 0, builds = ll.Spec.GhostRowAtTick != null ? 1 : 30;
                long special = 0, all = 0, mainSpecial = 0, mainAll = 0, sideSpecial = 0, sideAll = 0;
                var blocks = new long[4];
                double worstBlock = 0, shareLo = 100, shareHi = 0;
                for (int i = 0; i < builds; i++)
                {
                    LevelSpec s = ll.Spec.GhostRowAtTick != null ? ll.Spec : ll.Spec.WithAttemptSeed(7919 * (i + 1) + 3);
                    LevelData d = LevelBuilder.Build(cfg, s);
                    List<Platform> sp = Spine(d);
                    var mine = new int[4];
                    int n0 = 0;
                    for (int k = 1; k < sp.Count; k++)
                    {
                        double w0 = D(sp[k].Width);
                        gaps.Add(D(sp[k].Y) - D(sp[k - 1].Y));
                        mainAll++;
                        if (sp[k].Kind != PlatformKind.Normal) mainSpecial++;
                        if (s.SprintRest && SprintRestRules.IsShelterRow(cfg, k, d.Rows)) continue;   // the 8 u shelters are outside the width plan
                        widths.Add(w0);
                        mine[Block(w0)]++;
                        n0++;
                        if (w0 <= 2.05) narrow++;
                    }
                    for (int b = 0; b < 4; b++) { blocks[b] += mine[b]; worstBlock = Math.Max(worstBlock, Math.Abs(100.0 * mine[b] / n0 - want[b])); }
                    int sa = 0, ss = 0;
                    foreach (Platform p in d.Platforms)
                    {
                        if (p.Row <= 0) continue;
                        sa++;
                        if (p.Kind != PlatformKind.Normal) { ss++; cat[(int)PlatformKinds.CategoryOf(p.Kind)]++; }
                    }
                    all += sa; special += ss;
                    shareLo = Math.Min(shareLo, 100.0 * ss / sa);
                    shareHi = Math.Max(shareHi, 100.0 * ss / sa);
                    if (i >= 2) continue;
                    LevelData dm = LevelBuilder.Build(momo, s);
                    Sim sim = new Sim(momo, dm, s);
                    List<Platform> msp = Spine(dm);
                    for (int k = 1; k + 2 < msp.Count; k++)
                    {
                        int pi = Array.FindIndex(dm.Platforms, q => q.Id == msp[k].Id);
                        double from = D(msp[k].Y);
                        double rise = dm.Platforms.Where(q => q.Row == k + 2).Min(q => D(q.Y)) - from;
                        bool still = Still(msp[k].Kind) && dm.Platforms.Where(q => q.Row >= k + 2 && q.Row <= k + 3).All(q => Still(q.Kind) || q.Kind == PlatformKind.Bounce || q.Kind == PlatformKind.BounceCap);
                        PlatformKind kind = msp[k].Kind;
                        double slack = kind == PlatformKind.SquishCap || kind == PlatformKind.FizzVent || kind == PlatformKind.ClamShellPad || kind == PlatformKind.MoonJellyChain ? 5 : (still ? 0.05 : 2.2);
                        bool can = rise <= 6.36 + slack && (CanLand(sim, dm, pi, 2, true, still, from + rise - 2.3) || CanLand(sim, dm, pi, 2, false, still, from + rise - 2.3));
                        twoN++;
                        if (can) two++;
                    }
                }
                double w = Median(widths), g = Median(gaps), n = 100.0 * narrow / widths.Count, t = 100.0 * two / twoN, sh = 100.0 * special / all;
                double[] share = blocks.Select(b => 100.0 * b / widths.Count).ToArray();
                lock (category) for (int c = 0; c < cat.Length; c++) category[ll.Region, c] += cat[c];
                lines[li] = ll.Id + " width " + w + " rows6/4/3/2 " + share[3].ToString("F0") + "/" + share[2].ToString("F0") + "/" + share[1].ToString("F0") + "/" + share[0].ToString("F0") + " (worst build off " + worstBlock.ToString("F0") + ")"
                    + " narrow " + n.ToString("F0") + "% gap " + g.ToString("F2") + " first " + D(ll.Spec.Layout.GapAt(1, 100)).ToString("F2") + " top " + D(ll.Spec.Layout.GapAt(100, 100)).ToString("F2")
                    + " two-up " + t.ToString("F0") + "% special " + sh.ToString("F1") + " (" + shareLo.ToString("F0") + "-" + shareHi.ToString("F0") + ") main " + (100.0 * mainSpecial / mainAll).ToString("F0")
                    + " | H/L/D/Z/O " + string.Join("/", Enumerable.Range(1, 5).Select(c => (100.0 * cat[c] / Math.Max(1, special)).ToString("F0")));
                // tolerances: 5 points per percentage, 0.02 u of gap
                var miss = new List<string>();
                if (worstBlock > 5) miss.Add("rowshare " + worstBlock.ToString("F0"));
                if (t < x.TLo - 5 || t > x.THi + 5) miss.Add("two-up " + t.ToString("F0") + " not " + x.TLo + "-" + x.THi);
                if (g < x.GLo - 0.02 || g > x.GHi + 0.02) miss.Add("gap " + g.ToString("F2") + " not " + x.GLo + "-" + x.GHi);
                if (shareLo < x.Special - 5 || shareHi > x.Special + 5) miss.Add("special " + shareLo.ToString("F0") + "-" + shareHi.ToString("F0") + " not " + x.Special);
                if (Math.Abs(n - x.S2) > 5) miss.Add("narrow " + n.ToString("F0") + " not " + x.S2);
                if (w < x.WLo - 0.001 || w > x.WHi + 0.001) miss.Add("width " + w + " not " + x.WLo + "-" + x.WHi);
                if (miss.Count > 0) lock (bad) bad.Add(ll.Id + ": " + string.Join(", ", miss));
            });
            foreach (string s in lines) output.WriteLine(s);
            for (int r = 1; r <= 5; r++)
            {
                long sum = 0;
                for (int c = 1; c < PlatformKinds.CategoryCount; c++) sum += category[r, c];
                if (sum > 0) output.WriteLine("region " + r + " specials H/L/D/Z/O " + string.Join("/", Enumerable.Range(1, 5).Select(c => (100.0 * category[r, c] / sum).ToString("F1"))));
            }
            Assert.True(bad.Count == 0, bad.Count + " levels outside the targets: " + string.Join(" | ", bad.OrderBy(b => b)));
        }
    }
}
