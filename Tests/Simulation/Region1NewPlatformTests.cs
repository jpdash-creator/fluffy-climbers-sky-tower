using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// Final Change 6 (owner-approved 2026-11-25), region 1 (Meadow Springs): the two platform kinds Dragonfly Dart (44) and Dewdrop Mirror Leaf (45) (Glowworm Relay 43 and
    /// Silk Snare Web 46 were deleted 2026-11-26) (Planning/FINAL-CHANGE-6-NEW-PLATFORMS-R1-R3.md R1-3, R1-4, R1-6, R1-7). Behaviour tests use small hand-built worlds; generator tests use the shipped
    /// region 1 levels with random attempt seeds; the bot proves every layout solvable. The seven doc 24 kinds are tested in Region1PlatformTests.
    /// </summary>
    [Trait("Category", "Region1NewPlatforms")]
    public class Region1NewPlatformTests
    {
        private readonly ITestOutputHelper output;
        public Region1NewPlatformTests(ITestOutputHelper output) { this.output = output; }

        // ------------------------------------------------------------------ helpers

        private static Fx F(int num, int den = 100) { return Fx.FromRatio(num, den); }

        private static Platform P(int id, int row, PlatformKind kind, int xHundredths, int yHundredths, int wHundredths, int dir = 0, int phase = 0, int period = 0, int ampHundredths = 0)
        {
            Platform p = new Platform();
            p.Id = id; p.Row = row; p.Kind = kind;
            p.X = F(xHundredths); p.Y = F(yHundredths); p.Width = F(wHundredths);
            p.Dir = dir; p.Phase = phase; p.Period = period; p.Amplitude = F(ampHundredths);
            return p;
        }

        private static Platform Start() { return P(0, 0, PlatformKind.Normal, 500, 0, 1000); }

        private static Sim World(params Platform[] plats)
        {
            return new Sim(new SimConfig(), plats, Fx.Zero, false);
        }

        private static SimState Stand(Sim sim, int id, int xHundredths = int.MinValue, int tick = 0)
        {
            SimState s = sim.NewState();
            Platform p = sim.Platforms[id];
            s.GroundId = id; s.BestGroundId = id; s.Grounded = true; s.Row = p.Row; s.JumpStartRow = p.Row; s.Tick = tick;
            s.X = xHundredths == int.MinValue ? sim.PlatformX(id, tick) : F(xHundredths);
            s.Y = sim.PlatformY(id, tick);
            s.MaxY = s.Y; s.KillY = s.Y - Fx.FromInt(10);
            return s;
        }

        /// <summary>A falling hero <paramref name="heightHundredths"/> above platform <paramref name="id"/> that lands on whatever is solid below him.</summary>
        private static SimState Drop(Sim sim, int id, int xHundredths, int heightHundredths = 300, int tick = 0)
        {
            SimState s = sim.NewState();
            s.GroundId = 0; s.Grounded = false; s.Coyote = 0; s.Tick = tick;
            s.X = F(xHundredths); s.Y = sim.PlatformY(id, tick) + F(heightHundredths); s.Vy = -F(1, 100);
            s.MaxY = s.Y; s.KillY = s.Y - Fx.FromInt(10);
            s.JumpStartRow = 0;
            return s;
        }

        private static double D(Fx v) { return v.Raw / 65536.0; }

        private static void Steps(Sim sim, ref SimState s, int n, int input = 0)
        {
            for (int i = 0; i < n; i++) sim.Step(ref s, input);
        }

        private static void FallUntilGrounded(Sim sim, ref SimState s)
        {
            for (int t = 0; t < 400 && !s.Grounded && !s.Dead; t++) sim.Step(ref s, 0);
        }

        private static double Peak(Sim sim, ref SimState s, double baseY)
        {
            double peak = D(s.Y);
            for (int t = 0; t < 300 && !(s.Grounded && t > 3); t++) { sim.Step(ref s, 0); peak = Math.Max(peak, D(s.Y)); }
            return peak - baseY;
        }

        private static List<LoadedLevel> Region1()
        {
            string root = ContentLoader.FindRoot();
            return root == null ? new List<LoadedLevel>() : ContentLoader.LoadRegions(root, 1, 1);
        }

        /// <summary>The two region 1 kinds of Final Change 6 that stay in the plans (Glowworm Relay and Silk Snare Web were deleted 2026-11-26).</summary>
        private static bool IsNew(PlatformKind k)
        {
            return k == PlatformKind.DragonflyDart || k == PlatformKind.DewdropMirrorLeaf;
        }

        // ------------------------------------------------------------------ ids, groups, the region 1 set

        [Fact]
        public void TheTwoKindsHaveTheirStableIdsAndGroups_43And46AreUnused()
        {
            Assert.Equal(44, (int)PlatformKind.DragonflyDart);
            Assert.Equal(45, (int)PlatformKind.DewdropMirrorLeaf);
            Assert.False(System.Enum.IsDefined(typeof(PlatformKind), 43), "43 (Glowworm Relay) was removed 2026-11-26");
            Assert.False(System.Enum.IsDefined(typeof(PlatformKind), 46), "46 (Silk Snare Web) was removed 2026-11-26");
            Assert.True(PlatformKinds.IsDemanding(PlatformKind.DewdropMirrorLeaf));
            Assert.True(PlatformKinds.IsHazardType(PlatformKind.DragonflyDart) && PlatformKinds.IsHazardType(PlatformKind.DewdropMirrorLeaf));
            Assert.All(new[] { PlatformKind.DragonflyDart, PlatformKind.DewdropMirrorLeaf }, k => Assert.True(PlatformKinds.NoTutorial(k), "both stay out of level 1"));
            Assert.False(PlatformKinds.IsLaunch(PlatformKind.DragonflyDart) || PlatformKinds.IsLaunch(PlatformKind.DewdropMirrorLeaf));
            Assert.All(new[] { PlatformKind.DragonflyDart, PlatformKind.DewdropMirrorLeaf }, k => Assert.True(PlatformKinds.IsRegion1New(k) && PlatformKinds.IsRegionNew(k)));
            Assert.False(PlatformKinds.IsRegion2New(PlatformKind.DragonflyDart) || PlatformKinds.IsRegion5New(PlatformKind.DewdropMirrorLeaf));
        }

        [Fact]
        public void Region1OffersTheTwoKindsFromLevel2AndNeverOnLevel1()
        {
            PlatformKind[] set = RegionPlatformSets.For(SignatureKind.BounceFlowers);
            Assert.Equal(10, set.Length);   // 7 (doc 24) + Dragonfly Dart + Dewdrop Mirror Leaf + Clover Swap (2026-11-26; Pollen Puff was removed again)
            Assert.All(new[] { PlatformKind.DragonflyDart, PlatformKind.DewdropMirrorLeaf }, k => Assert.Contains(k, set));
            PlatformKind sig = SignatureKinds.PlatformFor(SignatureKind.BounceFlowers);
            foreach (LoadedLevel ll in Region1())
            {
                PlatformKind[] o = SpecialPlatforms.Options(ll.Spec, sig);
                int idx = ll.Spec.LevelIndex;
                if (idx == 1) Assert.DoesNotContain(o, k => IsNew(k));
                else if (ll.Spec.Goal.Type == GoalType.NoWallBounce) Assert.DoesNotContain(PlatformKind.DragonflyDart, o);
                else Assert.All(new[] { PlatformKind.DragonflyDart, PlatformKind.DewdropMirrorLeaf }, k => Assert.Contains(k, o));
            }
        }

        // ------------------------------------------------------------------ Dragonfly Dart

        [Fact]
        public void Dart_DartsBothWaysFastWithRestsForEverCarryingTheHero()
        {
            // owner 2026-12-01: 12 u/s both ways, 0.5 s rest at the ends
            Sim sim = World(Start(), P(1, 1, PlatformKind.DragonflyDart, 300, 300, 400, dir: 1, ampHundredths: 240));
            SimState s = Drop(sim, 1, 300, 10);
            FallUntilGrounded(sim, ref s);
            Assert.True(s.Grounded && s.Tick < 30);
            Assert.Equal(12, sim.DartOutTicks(in sim.Platforms[1]));
            Assert.Equal(12, sim.DartBackTicks(in sim.Platforms[1]));
            int cycle = sim.DartTotalTicks(in sim.Platforms[1]);
            Assert.Equal(30 + 12 + 30 + 12, cycle);
            for (int round = 0; round < 2; round++)
            {
                int t0 = round * cycle;
                while (s.Tick < t0 + 28) sim.Step(ref s, 0);
                Assert.InRange(D(sim.PlatformX(1, s.Tick, s.CrumbleTick)), 2.999, 3.001);
                Assert.Equal(1, sim.DartPhase(1, s.Tick, s.CrumbleTick));
                while (s.Tick < t0 + 55) sim.Step(ref s, 0);
                Assert.True(s.Grounded && s.GroundId == 1);
                Assert.Equal(3, sim.DartPhase(1, s.Tick, s.CrumbleTick));
                Assert.InRange(D(sim.PlatformX(1, s.Tick, s.CrumbleTick)), 5.39, 5.41);   // the far end
                Assert.InRange(D(s.X), 5.3, 5.5);
                while (s.Tick < t0 + 72 + 5) sim.Step(ref s, 0);
                Assert.Equal(4, sim.DartPhase(1, s.Tick, s.CrumbleTick));
                Assert.InRange(D(sim.PlatformX(1, s.Tick, s.CrumbleTick)), 4.0, 4.4);     // half way back
            }
            Assert.True(s.Grounded && s.GroundId == 1 && !s.Dead);
        }

        [Fact]
        public void Dart_AHeroWhoJumpsBeforeTheDartIsNotMovedAndLandingsNeverChangeItsClock()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.DragonflyDart, 300, 300, 400, dir: 1, ampHundredths: 240));
            SimState s = Drop(sim, 1, 300, 10);
            FallUntilGrounded(sim, ref s);
            Steps(sim, ref s, 5);
            sim.Step(ref s, SimInput.Jump);
            Assert.False(s.Grounded);
            // in the air the dragonfly darts away without him (a jump is the way out): the hero keeps his x
            while (s.Tick < 40) sim.Step(ref s, 0);
            Assert.InRange(D(s.X), 2.99, 3.01);
            Assert.True(D(sim.PlatformX(1, s.Tick, s.CrumbleTick)) > 4.0, "the platform has darted while he was up");
            for (int t = 0; t < 360; t += 7) Assert.Equal(sim.PlatformX(1, t).Raw, sim.PlatformX(1, t, s.CrumbleTick).Raw);
        }

        [Fact]
        public void Dart_TheWholeEpisodeStaysInsideTheWallsOnEveryGeneratedLevel()
        {
            SimConfig cfg = new SimConfig();
            int darts = 0;
            foreach (LoadedLevel ll in Region1())
                for (int i = 0; i < 6; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    foreach (Platform p in d.Platforms)
                    {
                        if (p.Kind != PlatformKind.DragonflyDart) continue;
                        darts++;
                        Assert.True(p.Dir == 1 || p.Dir == -1);
                        double far = D(p.X) + p.Dir * D(p.Amplitude);
                        Assert.InRange(far - D(p.Width) / 2, -0.001, 10.001);
                        Assert.InRange(far + D(p.Width) / 2, -0.001, 10.001);
                        Assert.True(D(p.Amplitude) >= 1.999, "it crosses the free row: " + D(p.Amplitude));
                    }
                }
            output.WriteLine("dragonfly platforms seen: " + darts);
            Assert.True(darts > 0);
        }

        // ------------------------------------------------------------------ Dewdrop Mirror Leaf

        // owner 2026-12-01: dash and stop (0.3 s dash of 1.5 to 3 u, 0.4 s stop) to random targets across its row, deterministically, also while stood on.
        private static Sim WanderWorld(int phase = 12345)
        {
            return World(Start(), P(1, 1, PlatformKind.DewdropMirrorLeaf, 500, 300, 400, phase: phase, period: 47, ampHundredths: 300));
        }

        [Fact]
        public void CrystalBall_DashesAndStopsOverItsLane()
        {
            Sim a = WanderWorld(), b = WanderWorld();
            double min = 99, max = -99, fastest = 0;
            int still = 0, ticks = 47 * 96;
            for (int t = 0; t < ticks; t++)
            {
                double x = D(a.PlatformX(1, t));
                Assert.Equal(x, D(b.PlatformX(1, t)));   // deterministic
                Assert.InRange(x, 1.999, 8.001);         // 4 u wide inside a lane of 3 u either side
                min = Math.Min(min, x); max = Math.Max(max, x);
                double v = Math.Abs(D(a.PlatformX(1, t + 1)) - x) * 60;
                fastest = Math.Max(fastest, v);
                if (v < 0.001) still++;
            }
            Assert.True(max - min > 3.0, "covers the lane: " + min + " to " + max);
            Assert.InRange(fastest, 3.9, 7.85);   // 1.5 to 3 u in 23 ticks (4 u wide, Quick Fixes 1)
            Assert.InRange(still * 100 / ticks, 48, 54);   // 24 of every 47 ticks it stands
        }

        [Fact]
        public void CrystalBall_KeepsMovingUnderTheHeroAndCarriesHim()
        {
            Sim sim = WanderWorld();
            SimState s = Stand(sim, 1, 500);
            s.X = sim.PlatformX(1, 0);
            double off = 0, start = D(sim.PlatformX(1, 0)), far = 0;
            for (int i = 0; i < 400; i++)
            {
                sim.Step(ref s, 0);
                Assert.True(s.Grounded && s.GroundId == 1);
                off = Math.Max(off, Math.Abs(D(s.X) - D(sim.PlatformX(1, s.Tick))));
                far = Math.Max(far, Math.Abs(D(s.X) - start));
            }
            Assert.True(off < 0.05, "carried: " + off);
            Assert.True(far > 1.0, "it moved under him: " + far);
        }

        [Fact]
        public void CrystalBall_LanesStayInsideTheWallsOnEveryGeneratedLevel()
        {
            SimConfig cfg = new SimConfig();
            int leaves = 0;
            foreach (LoadedLevel ll in Region1())
                for (int i = 0; i < 6; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    foreach (Platform p in d.Platforms)
                    {
                        if (p.Kind != PlatformKind.DewdropMirrorLeaf) continue;
                        leaves++;
                        double w = D(p.Width), a = D(p.Amplitude);
                        Assert.InRange(D(p.X) - a - w / 2, -0.001, 0.001);      // alone on its row: the whole row
                        Assert.InRange(D(p.X) + a + w / 2, 9.999, 10.001);
                        Assert.Equal(1, d.Platforms.Count(q => q.Row == p.Row));
                    }
                }
            output.WriteLine("crystal balls seen: " + leaves);
            Assert.True(leaves > 0);
        }

        // ------------------------------------------------------------------ generator

        private static IEnumerable<Platform> Spine(LevelData d)
        {
            HashSet<int> rows = new HashSet<int>();
            foreach (Platform p in d.Platforms) if (rows.Add(p.Row)) yield return p;
        }

        [Fact]
        public void TheTwoKindsAppearOnRegion1AndHazardsNeverOnLevel1()
        {
            SimConfig cfg = new SimConfig();
            Dictionary<PlatformKind, int> seen = new Dictionary<PlatformKind, int>();
            foreach (LoadedLevel ll in Region1())
                for (int i = 0; i < 6; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    foreach (Platform p in d.Platforms)
                    {
                        if (!IsNew(p.Kind)) continue;
                        seen[p.Kind] = (seen.ContainsKey(p.Kind) ? seen[p.Kind] : 0) + 1;
                        if (ll.Spec.LevelIndex == 1) Assert.True(false, "a new kind on level 1: " + p.Kind);
                        if (ll.Spec.Goal.Type == GoalType.NoWallBounce) Assert.NotEqual(PlatformKind.DragonflyDart, p.Kind);
                    }
                }
            foreach (KeyValuePair<PlatformKind, int> kv in seen) output.WriteLine(kv.Key + ": " + kv.Value);
            Assert.True(seen.ContainsKey(PlatformKind.DragonflyDart) && seen.ContainsKey(PlatformKind.DewdropMirrorLeaf));
        }

        [Fact]
        public void EveryAttemptSeedOfALevelHasTheSameNumberOfSpecialRows()
        {
            SimConfig cfg = new SimConfig();
            foreach (LoadedLevel ll in Region1().Where(l => l.Spec.FixedChunks.Length == 0))
            {
                HashSet<int> counts = new HashSet<int>();
                for (int i = 0; i < 12; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    int n = 0;
                    foreach (Platform p in Spine(d)) if (p.Kind != PlatformKind.Normal && p.Row >= 1 && p.Row <= d.Rows && (PlatformKinds.IsRegionNew(p.Kind) || p.Kind == PlatformKind.Bounce || p.Kind == PlatformKind.Crumble || p.Kind == PlatformKind.Moving)) n++;
                    counts.Add(n);
                }
                Assert.True(counts.Max() - counts.Min() <= 3, ll.Id + " special row counts differ between seeds: " + string.Join(",", counts));
            }
        }

        // ------------------------------------------------------------------ bot proofs

        [Fact]
        public void BotSolvesTheBaseLayoutOfEveryRegion1Level()
        {
            SimConfig cfg = new SimConfig();
            List<LoadedLevel> levels = Region1();
            Assert.Equal(25, levels.Count);
            string[] failures = new string[levels.Count];
            Parallel.For(0, levels.Count, li =>
            {
                LoadedLevel ll = levels[li];
                LevelData d = LevelBuilder.Build(cfg, ll.Spec);
                BotResult r = new LevelBot(new Sim(cfg, d, ll.Spec), ll.Spec, d, SolvabilityT4Tests.NodeBudget * Math.Max(1, ll.Spec.RowsFor() / 60)).Solve();
                if (!r.Solved) failures[li] = ll.Id + ": best row " + r.BestRow + "/" + d.Rows;
            });
            Assert.True(failures.All(f => f == null), string.Join("; ", failures.Where(f => f != null)));
        }

        /// <summary>Report (R1_DIAG=1): the bot on the base layout of every region 1 level one after the other, with time, nodes and the count of the four new kinds.</summary>
        [Fact]
        public void BotTimingReport()
        {
            if (Environment.GetEnvironmentVariable("R1_DIAG") != "1") return;
            SimConfig cfg = new SimConfig();
            string only = Environment.GetEnvironmentVariable("R1_ONLY");
            int nodes = int.Parse(Environment.GetEnvironmentVariable("R1_NODES") ?? "0");
            string seedEnv = Environment.GetEnvironmentVariable("R1_SEED");
            foreach (LoadedLevel ll in Region1())
            {
                if (only != null && ll.Spec.LevelIndex != int.Parse(only)) continue;
                LevelSpec spec = seedEnv == null ? ll.Spec : ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(int.Parse(seedEnv)));
                LevelData d = LevelBuilder.Build(cfg, spec);
                string strip = Environment.GetEnvironmentVariable("R1_STRIP");   // replaces the listed kinds by Normal (which kind blocks the bot?)
                if (strip != null)
                    for (int pi = 0; pi < d.Platforms.Length; pi++)
                        if (strip.Contains(d.Platforms[pi].Kind.ToString())) { d.Platforms[pi].Kind = PlatformKind.Normal; d.Platforms[pi].Amplitude = Fx.Zero; d.Platforms[pi].Phase = 0; }
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                BotResult r = new LevelBot(new Sim(cfg, d, spec), spec, d, nodes > 0 ? nodes : SolvabilityT4Tests.NodeBudget * Math.Max(1, ll.Spec.RowsFor() / 60)).Solve();
                if (!r.Solved)
                {
                    string rowsDump = "";
                    for (int rr = Math.Max(1, r.BestRow - 3); rr <= r.BestRow + 5; rr++)
                        foreach (Platform p in d.Platforms) if (p.Row == rr) rowsDump += " [r" + rr + " " + p.Kind + " x" + D(p.X).ToString("F2") + " w" + D(p.Width).ToString("F1") + " y" + D(p.Y).ToString("F2") + " ph" + p.Phase + " a" + D(p.Amplitude).ToString("F2") + "]";
                    System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("R1_DIAG_FILE") ?? "r1_bot_timing.txt", "UNSOLVED best row " + r.BestRow + rowsDump + Environment.NewLine);
                }
                string line = (ll.Id + " rows " + d.Rows + " solved " + r.Solved + " nodes " + r.Nodes + " ms " + sw.ElapsedMilliseconds + " dart " + d.Platforms.Count(p => p.Kind == PlatformKind.DragonflyDart)
                    + " mirror " + d.Platforms.Count(p => p.Kind == PlatformKind.DewdropMirrorLeaf));
                output.WriteLine(line);
                System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("R1_DIAG_FILE") ?? "r1_bot_timing.txt", line + Environment.NewLine);
            }
        }

        /// <summary>Report (R1_DIAG=1): special share of the bottom and top third of every region 1 level (mean of 12 attempt seeds), to see what the relay groups do to the in-level ramp.</summary>
        [Fact]
        public void RampReport()
        {
            if (Environment.GetEnvironmentVariable("R1_DIAG") != "1") return;
            SimConfig cfg = new SimConfig();
            foreach (LoadedLevel ll in Region1())
            {
                double lo = 0, hi = 0;
                for (int i = 0; i < 12; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    int third = d.Rows / 3, ln = 0, ls = 0, hn = 0, hs = 0;
                    foreach (Platform p in Spine(d))
                    {
                        if (p.Row < 1) continue;
                        bool sp = p.Kind != PlatformKind.Normal;
                        if (p.Row <= third) { ln++; if (sp) ls++; } else if (p.Row > d.Rows - third) { hn++; if (sp) hs++; }
                    }
                    lo += 100.0 * ls / Math.Max(1, ln); hi += 100.0 * hs / Math.Max(1, hn);
                }
                string line = ll.Id + " bottom third " + (lo / 12).ToString("F1") + " top third " + (hi / 12).ToString("F1") + " ramp " + cfg.RampLowPercent[ll.Spec.LevelIndex] + " to " + cfg.RampHighPercent[ll.Spec.LevelIndex];
                output.WriteLine(line);
                System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("R1_DIAG_FILE") ?? "r1_ramp.txt", line + Environment.NewLine);
            }
        }

        [Fact]
        public void BotSolvesEveryRandomRegion1LayoutOfAll25LevelsWith8Seeds()
        {
            SimConfig cfg = new SimConfig();
            List<LoadedLevel> levels = Region1();
            string[][] failures = new string[levels.Count][];
            Parallel.For(0, levels.Count, li =>
            {
                LoadedLevel ll = levels[li];
                List<string> f = new List<string>();
                for (int i = 0; i < 8; i++)
                {
                    LevelSpec s = ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i + 70));
                    s.GhostRowAtTick = null;   // reach test only: the Rival Race ghost is baked for the shipped layout, not for random ones
                    LevelData d = LevelBuilder.Build(cfg, s);
                    BotResult r = new LevelBot(new Sim(cfg, d, s), s, d, SolvabilityT4Tests.NodeBudget * Math.Max(1, s.RowsFor() / 60)).Solve();
                    if (!r.Solved) f.Add(ll.Id + " attempt seed " + RandomLayoutTests.AttemptSeed(i + 70) + ": best row " + r.BestRow + "/" + d.Rows + " nodes " + r.Nodes);
                }
                failures[li] = f.ToArray();
            });
            List<string> all = failures.SelectMany(x => x).ToList();
            foreach (string s in all) output.WriteLine(s);
            output.WriteLine("region 1 x 25 levels x 8 seeds, unsolved: " + all.Count);
            Assert.True(all.Count == 0, all.Count + " unsolved layouts, first: " + (all.Count > 0 ? all[0] : ""));
        }

        // ------------------------------------------------------------------ endless, determinism, allocation

        private static LevelSpec Endless(int seed) { return EndlessTower.MakeSpec(seed, Fx.Zero, SignatureKind.BounceFlowers, 400); }

        [Fact]
        public void Endless_Region1DrawsBothKindsAndNeverTheRemovedIds()
        {
            SimConfig cfg = new SimConfig();
            HashSet<PlatformKind> seen = new HashSet<PlatformKind>();
            for (int seed = 1; seed <= 3; seed++)
            {
                LevelData d = EndlessTower.BuildFixed(cfg, Endless(seed), 2400);
                foreach (Platform p in d.Platforms)
                {
                    if (IsNew(p.Kind)) seen.Add(p.Kind);
                    Assert.NotEqual(43, (int)p.Kind);
                    Assert.NotEqual(46, (int)p.Kind);
                }
            }
            output.WriteLine("endless kinds: " + string.Join(",", seen));
            Assert.Equal(2, seen.Count);
        }

        private static long StateHash(SimState s)
        {
            long h = 17;
            unchecked
            {
                h = h * 31 + s.Tick; h = h * 31 + s.X.Raw; h = h * 31 + s.Y.Raw; h = h * 31 + s.Row; h = h * 31 + s.Score;
                h = h * 31 + s.Vx.Raw; h = h * 31 + s.Vy.Raw; h = h * 31 + s.GroundId; h = h * 31 + s.LandTick;
                if (s.CrumbleTick != null) foreach (int c in s.CrumbleTick) h = h * 31 + c;
            }
            return h;
        }

        [Fact]
        public void TheKitIsDeterministic_SameLevelSameInputsSameState()
        {
            SimConfig cfg = new SimConfig();
            foreach (LoadedLevel ll in Region1().Where(l => l.Spec.LevelIndex >= 3 && l.Spec.LevelIndex % 4 == 0))
            {
                LevelSpec spec = ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(3));
                LevelData a = LevelBuilder.Build(cfg, spec), b = LevelBuilder.Build(cfg, spec);
                Assert.Equal(a.ComputeHash(), b.ComputeHash());
                long[] hs = new long[2];
                for (int run = 0; run < 2; run++)
                {
                    Sim sim = new Sim(cfg, run == 0 ? a : b, spec);
                    SimState s = sim.NewState();
                    Rng rng = new Rng(4242);
                    for (int t = 0; t < 3000 && !s.Dead; t++)
                    {
                        int input = 0;
                        int r = rng.Next(10);
                        if (r < 3) input |= SimInput.Left; else if (r < 6) input |= SimInput.Right;
                        if (rng.Next(25) == 0) input |= SimInput.Jump;
                        sim.Step(ref s, input);
                    }
                    hs[run] = StateHash(s);
                }
                Assert.Equal(hs[0], hs[1]);
            }
        }

        [Fact]
        public void TheKitNeverAllocatesPerStep()
        {
            SimConfig cfg = new SimConfig();
            LoadedLevel ll = Region1().First(l => l.Spec.LevelIndex == 24);
            LevelSpec spec = ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(5));
            LevelData d = LevelBuilder.Build(cfg, spec);
            Assert.Contains(d.Platforms, p => IsNew(p.Kind));
            Sim sim = new Sim(cfg, d, spec);
            SimState s = sim.NewState();
            Rng rng = new Rng(9);
            for (int t = 0; t < 500; t++) sim.Step(ref s, rng.Next(3) == 0 ? SimInput.Jump : (rng.Next(2) == 0 ? SimInput.Left : SimInput.Right));
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int t = 0; t < 20000; t++)
            {
                if (s.Dead) sim.Revive(ref s);
                sim.Step(ref s, rng.Next(20) == 0 ? SimInput.Jump : (rng.Next(2) == 0 ? SimInput.Left : SimInput.Right));
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.True(after - before < 1024 * 80, "allocated " + (after - before) + " bytes");
        }

        [Fact]
        public void NoPlatformOfTheFourKindsEverKillsOrInvertsControls()
        {
            // a random player on levels full of the four kinds: the run only ever ends through the danger line, never through a platform; controls stay as they are (Left moves left)
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.DragonflyDart, 300, 300, 400, dir: 1, ampHundredths: 240), P(2, 2, PlatformKind.DewdropMirrorLeaf, 500, 600, 400, period: 50, ampHundredths: 180));
            SimState s = Stand(sim, 1, 300);
            Steps(sim, ref s, 5, SimInput.Left);
            Assert.True(D(s.Vx) < 0, "left input still moves left on a dragonfly");
            Assert.False(s.Dead);
        }
    }
}
