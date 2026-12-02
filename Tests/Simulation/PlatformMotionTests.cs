using System;
using System.Collections.Generic;
using System.Linq;
using FluffyClimbers.Simulation;
using Xunit;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// Owner 2026-11-30: every action platform moves all the time; no platform ever overlaps another at any moment of its motion; about half of the movers that may have a neighbour
    /// have exactly one; clover, crystal ball, beetle and every circular or diagonal mover are alone; the weak jump of the sticky gum always reaches something.
    /// </summary>
    public class PlatformMotionTests
    {
        private readonly ITestOutputHelper output;
        public PlatformMotionTests(ITestOutputHelper output) { this.output = output; }

        private static double D(Fx v) { return v.Raw / 65536.0; }

        private struct World
        {
            public string Name;
            public Sim Sim;
        }

        private static IEnumerable<World> Campaign(int attempts)
        {
            SimConfig cfg = new SimConfig();
            foreach (LoadedLevel ll in ContentLoader.LoadRegions(ContentLoader.FindRoot(), 1, 5))
                for (int i = 0; i <= attempts; i++)
                {
                    LevelSpec s = i == 0 ? ll.Spec : ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i));
                    yield return new World { Name = ll.Id + " attempt " + i, Sim = new Sim(cfg, LevelBuilder.Build(cfg, s), s) };
                }
        }

        private static IEnumerable<World> Endless(int rows, int seeds)
        {
            SimConfig cfg = new SimConfig();
            List<LoadedLevel> all = ContentLoader.LoadRegions(ContentLoader.FindRoot(), 1, 5).ToList();
            foreach (var region in all.GroupBy(l => l.Id.Substring(0, 7)))
            {
                LevelSpec any = region.Last().Spec;
                for (int seed = 1; seed <= seeds; seed++)
                {
                    LevelSpec spec = EndlessTower.MakeSpec(seed * 7919, any.RegionOffset, any.Signature, 400);
                    spec.NewPlatforms = any.NewPlatforms;
                    yield return new World { Name = "endless " + region.Key + " seed " + seed, Sim = new Sim(cfg, EndlessTower.BuildFixed(cfg, spec, rows), spec.Difficulty, true, false) };
                }
            }
        }

        private static void Box(Sim sim, int i, int tick, out double left, out double right, out double y)
        {
            Platform p = sim.Platforms[i];
            double x = D(sim.PlatformX(i, tick)), w = D(sim.WidthAt(i, tick)), open = D(sim.PierHalfGap(in p, tick));
            left = x - w / 2 - open;
            right = x + w / 2 + open;
            y = D(sim.PlatformY(i, tick));
        }

        private static string Overlap(World world)
        {
            Sim sim = world.Sim;
            Platform[] p = sim.Platforms;
            SimConfig cfg = sim.Cfg;
            for (int i = 1; i < p.Length; i++)
            {
                Fx l1, r1, u1, d1;
                Movers.Extent(cfg, in p[i], out l1, out r1, out u1, out d1);
                for (int j = i + 1; j < p.Length && D(p[j].Y) - D(p[i].Y) < 5.0; j++)
                {
                    Fx l2, r2, u2, d2;
                    Movers.Extent(cfg, in p[j], out l2, out r2, out u2, out d2);
                    if (r1 <= l2 || r2 <= l1) continue;
                    if (p[i].Kind == PlatformKind.CloverSwap && p[j].Kind == PlatformKind.CloverSwap && p[i].Row == p[j].Row) continue;   // 2026-12-01: the pair passes through itself, by design
                    if (D(p[j].Y) - D(d2) - D(p[i].Y) - D(u1) >= 0.899) continue;
                    bool moves = l1 != p[i].X - p[i].Width / 2 || l2 != p[j].X - p[j].Width / 2 || u1 > Fx.Zero || d1 > Fx.Zero || u2 > Fx.Zero || d2 > Fx.Zero;
                    int ticks = moves ? 3600 : 1;
                    for (int t = 0; t < ticks; t += 2)
                    {
                        double a, b, ya, c, d, yb;
                        Box(sim, i, t, out a, out b, out ya);
                        Box(sim, j, t, out c, out d, out yb);
                        if (Math.Min(b, d) - Math.Max(a, c) <= 0.001) continue;
                        // a Sinking Raft may also hang up to its sink depth lower while the hero stands on it
                        double sink = D(cfg.RaftSinkDepth);
                        double lowA = p[i].Kind == PlatformKind.SinkingRaft ? ya - sink : ya, lowB = p[j].Kind == PlatformKind.SinkingRaft ? yb - sink : yb;
                        if (Math.Abs(ya - yb) < 0.898 || Math.Abs(lowA - yb) < 0.898 || Math.Abs(ya - lowB) < 0.898)
                            return world.Name + ": #" + i + " " + p[i].Kind + " row " + p[i].Row + " (mode " + p[i].Mode + ") overlaps #" + j + " " + p[j].Kind + " row " + p[j].Row + " (mode " + p[j].Mode + ") at tick " + t
                                + " x " + a.ToString("F2") + ".." + b.ToString("F2") + " / " + c.ToString("F2") + ".." + d.ToString("F2") + " y " + ya.ToString("F2") + " / " + yb.ToString("F2");
                    }
                }
            }
            return null;
        }

        [Fact]
        public void NoPlatformEverOverlapsAnotherAtAnyMomentOfItsMotion()
        {
            List<string> bad = new List<string>();
            int worlds = 0;
            foreach (World w in Campaign(3).Concat(Endless(600, 3)))
            {
                worlds++;
                string s = Overlap(w);
                if (s != null) bad.Add(s);
            }
            output.WriteLine("worlds checked: " + worlds);
            foreach (string s in bad.Take(40)) output.WriteLine(s);
            Assert.True(worlds >= 500);
            Assert.True(bad.Count == 0, bad.Count + " worlds with overlaps, first: " + bad.FirstOrDefault());
        }

        [Fact]
        public void MoverRowsKeepAtMostOneStaticNeighbourAboutHalfOfTheTimeAndSomeMoversAreAlwaysAlone()
        {
            int may = 0, with = 0;
            Dictionary<string, int> modes = new Dictionary<string, int>();
            foreach (World w in Campaign(3).Concat(Endless(600, 2)))
            {
                PlatformKind below = PlatformKind.Normal;
                foreach (var row in w.Sim.Platforms.GroupBy(q => q.Row))
                {
                    Platform spine = row.First();
                    // a lift above a platform that aims the next jump is always vertical, so the vertical / diagonal split is counted on the others
                    if ((spine.Kind == PlatformKind.HiveLift || spine.Kind == PlatformKind.LanternLift) && !Movers.AimsNextRow(below))
                    {
                        string free = "free " + spine.Kind + " mode " + spine.Mode;
                        modes[free] = (modes.ContainsKey(free) ? modes[free] : 0) + 1;
                    }
                    below = spine.Kind;
                    if (!Movers.IsMover(spine.Kind)) { Assert.False(row.Any(q => Movers.IsMover(q.Kind)), w.Name + " row " + row.Key); continue; }
                    string key = spine.Kind + " mode " + spine.Mode;
                    modes[key] = (modes.ContainsKey(key) ? modes[key] : 0) + 1;
                    bool alone = Movers.AlwaysAlone(spine.Kind) || spine.Mode == Movers.Diagonal || spine.Mode == Movers.Circle;
                    if (spine.Kind == PlatformKind.CloverSwap) { Assert.True(row.All(q => q.Kind == PlatformKind.CloverSwap) && row.Count() <= 2, w.Name + " clover row " + row.Key); continue; }
                    Assert.True(row.Count() <= (alone ? 1 : 2), w.Name + " row " + row.Key + " " + key + " has " + row.Count() + " platforms");
                    if (row.Count() == 2) Assert.True(row.Last().Kind == PlatformKind.Normal);   // one special per row (2026-12-02)
                    if (alone) continue;
                    may++;
                    if (row.Count() == 2) with++;
                }
            }
            foreach (var kv in modes.OrderBy(k => k.Key)) output.WriteLine(kv.Key + ": " + kv.Value);
            output.WriteLine(with + " of " + may + " eligible movers have a neighbour");
            Assert.InRange(with * 100 / Math.Max(1, may), 35, 60);
            Assert.True(modes.ContainsKey(PlatformKind.SproutLift + " mode " + Movers.Vertical) && !modes.ContainsKey(PlatformKind.SproutLift + " mode " + Movers.Diagonal) && !modes.ContainsKey(PlatformKind.SproutLift + " mode " + Movers.Circle),
                "the sprout is only ever vertical (owner 2026-12-01)");
            foreach (PlatformKind k in new[] { PlatformKind.HiveLift, PlatformKind.LanternLift })
            {
                // owner 2026-12-02: vertical or diagonal, about half each, never a circle
                int v, dg;
                modes.TryGetValue("free " + k + " mode " + Movers.Vertical, out v);
                modes.TryGetValue("free " + k + " mode " + Movers.Diagonal, out dg);
                Assert.False(modes.ContainsKey(k + " mode " + Movers.Circle), k + " must not circle");
                Assert.InRange(dg * 100 / Math.Max(1, v + dg), 40, 60);
            }
        }

        [Fact]
        public void NothingSweepsTheRowAboveAPlatformThatAimsTheJumpOrCannotBeWaitedOn()
        {
            List<string> bad = new List<string>();
            foreach (World w in Campaign(3).Concat(Endless(600, 2)))
            {
                Platform prev = default(Platform);
                bool has = false;
                foreach (var row in w.Sim.Platforms.GroupBy(q => q.Row))
                {
                    Platform spine = row.First();
                    if (has && spine.Row == prev.Row + 1 && Movers.NoSweeperAbove(prev.Kind) && Movers.SweepsRow(spine.Kind)) bad.Add(w.Name + " row " + spine.Row + ": " + spine.Kind + " above " + prev.Kind);
                    prev = spine;
                    has = true;
                }
            }
            foreach (string s in bad.Take(30)) output.WriteLine(s);
            Assert.True(bad.Count == 0, bad.Count + " sweepers in a wrong place, first: " + bad.FirstOrDefault());
        }

        [Fact]
        public void EveryMoverReallyMovesAndNeverLeavesTheWalls()
        {
            int seen = 0;
            foreach (World w in Campaign(1))
                for (int i = 0; i < w.Sim.Platforms.Length; i++)
                {
                    Platform p = w.Sim.Platforms[i];
                    if (!Movers.IsMover(p.Kind) && p.Kind != PlatformKind.JellyWobble && p.Kind != PlatformKind.SquishCap) continue;
                    // owner 2026-12-02: these four stand still (the raft only sinks under the hero)
                    bool still = p.Kind == PlatformKind.SurfBoostWave || p.Kind == PlatformKind.SinkingRaft || p.Kind == PlatformKind.KelpTangle || p.Kind == PlatformKind.BambooFlick;
                    seen++;
                    double xLo = 99, xHi = -99, yLo = 99999, yHi = -99999;
                    for (int t = 0; t < 1800; t += 3)
                    {
                        double a, b, y;
                        Box(w.Sim, i, t, out a, out b, out y);
                        Assert.True(a > -0.01 && b < 10.01, w.Name + " " + p.Kind + " row " + p.Row + " leaves the walls: " + a + " .. " + b);
                        double cx = D(w.Sim.PlatformX(i, t));
                        xLo = Math.Min(xLo, cx); xHi = Math.Max(xHi, cx); yLo = Math.Min(yLo, y); yHi = Math.Max(yHi, y);
                    }
                    double moved = (xHi - xLo) + (yHi - yLo);
                    Assert.True(still ? moved == 0 : moved > 0.29, w.Name + " " + p.Kind + " row " + p.Row + " mode " + p.Mode + " hardly moves: " + moved);
                }
            Assert.True(seen > 500);
        }

        [Fact]
        public void TheWeakStickyJumpAlwaysReachesAPlatformOnTheNextRowOrBesideIt()
        {
            List<string> bad = new List<string>();
            int gums = 0;
            foreach (World w in Campaign(3).Concat(Endless(600, 2)))
            {
                Sim sim = w.Sim;
                for (int i = 0; i < sim.Platforms.Length; i++)
                {
                    if (sim.Platforms[i].Kind != PlatformKind.Sticky || sim.Platforms[i].Row == sim.Platforms[sim.Platforms.Length - 1].Row) continue;   // a gum on the top row IS the finish
                    gums++;
                    if (!Escapes(sim, i)) bad.Add(w.Name + " gum #" + i + " row " + sim.Platforms[i].Row + " x " + D(sim.Platforms[i].X).ToString("F1") + " next: "
                        + string.Join(", ", sim.Platforms.Where(q => q.Row == sim.Platforms[i].Row + 1).Select(q => q.Kind + " x " + D(q.X).ToString("F1") + " dy " + D(q.Y - sim.Platforms[i].Y).ToString("F2"))));
                }
            }
            output.WriteLine("sticky platforms checked: " + gums);
            foreach (string s in bad.Take(30)) output.WriteLine(s);
            Assert.True(gums > 100);
            Assert.True(bad.Count == 0, bad.Count + " gums without a way on, first: " + bad.FirstOrDefault());
        }

        private static bool Escapes(Sim sim, int gum)
        {
            Platform g = sim.Platforms[gum];
            List<int> targets = new List<int>();
            for (int i = 0; i < sim.Platforms.Length; i++)
                if (i != gum && (sim.Platforms[i].Row == g.Row + 1 || sim.Platforms[i].Row == g.Row)) targets.Add(i);
            int[] runs = { 0, 8, 16, 30 };
            for (int wait = 0; wait <= 480; wait += 40)
                foreach (int t in targets)
                    foreach (int run in runs)
                        for (int side = -1; side <= 1; side++)
                        {
                            SimState s = sim.NewState();
                            s.Tick = wait;
                            s.GroundId = gum;
                            s.Y = g.Y;
                            s.X = Fx.Clamp(g.X + (g.Width / 2 - Fx.FromRatio(2, 10)) * side, sim.Cfg.PlayerHalfWidth, sim.Cfg.ScreenWidth - sim.Cfg.PlayerHalfWidth);
                            s.MaxY = g.Y;
                            s.KillY = g.Y - Fx.FromInt(30);
                            s.JumpStartRow = g.Row;
                            s.Row = g.Row;
                            int dir = sim.PlatformX(t, wait + 20) >= s.X ? 1 : -1;
                            for (int k = 0; k < run && s.Grounded; k++) sim.Step(ref s, dir > 0 ? SimInput.Right : SimInput.Left);
                            if (!s.Grounded || s.GroundId != gum) continue;
                            sim.Step(ref s, SimInput.Jump | (run > 0 ? (dir > 0 ? SimInput.Right : SimInput.Left) : 0));
                            for (int k = 0; k < 200 && !s.Grounded && !s.Dead; k++)
                            {
                                Fx desired = Fx.Clamp((sim.PlatformX(t, s.Tick + 10) - s.X) / 14, -sim.Cfg.MaxSpeed, sim.Cfg.MaxSpeed);
                                sim.Step(ref s, desired > s.Vx ? SimInput.Right : SimInput.Left);
                            }
                            if (s.GroundId != gum && sim.Platforms[s.GroundId].Row >= g.Row) return true;
                        }
            return EscapesByHand(sim, gum);
        }

        /// <summary>Second player for a gum under an air push (the pinwheel pushes harder since 2026-12-01): jump from along the gum and hold one direction for a while, then another.</summary>
        private static bool EscapesByHand(Sim sim, int gum)
        {
            Platform g = sim.Platforms[gum];
            int[] input = { SimInput.Left, 0, SimInput.Right };
            for (int at = -10; at <= 10; at += 5)
                foreach (int first in input)
                    for (int ticks = 2; ticks <= 40; ticks += 3)
                        foreach (int then in input)
                        {
                            SimState s = sim.NewState();
                            s.GroundId = gum;
                            s.Y = g.Y;
                            s.X = Fx.Clamp(g.X + g.Width / 2 * at / 10, sim.Cfg.PlayerHalfWidth, sim.Cfg.ScreenWidth - sim.Cfg.PlayerHalfWidth);
                            s.MaxY = g.Y;
                            s.KillY = g.Y - Fx.FromInt(30);
                            s.JumpStartRow = g.Row;
                            s.Row = g.Row;
                            sim.Step(ref s, SimInput.Jump);
                            for (int k = 0; k < 200 && !s.Grounded && !s.Dead; k++) sim.Step(ref s, k < ticks ? first : then);
                            if (s.Grounded && s.GroundId != gum && sim.Platforms[s.GroundId].Row >= g.Row) return true;
                        }
            return false;
        }
    }
}
