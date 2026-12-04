using System;
using System.Collections.Generic;
using System.Linq;
using FluffyClimbers.Simulation;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>Owner 2026-12-01 (Final Bugs 5, platform behaviour; Planning/FINAL-BUGS-5-BEHAVIOUR.md).</summary>
    public class FinalBugs5BehaviourTests
    {
        private static Fx F(int num, int den = 100) { return Fx.FromRatio(num, den); }
        private static double D(Fx v) { return v.Raw / 65536.0; }

        private static Platform P(int id, int row, PlatformKind kind, int xHundredths, int yHundredths, int wHundredths, int dir = 0)
        {
            Platform p = new Platform();
            p.Id = id; p.Row = row; p.Kind = kind;
            p.X = F(xHundredths); p.Y = F(yHundredths); p.Width = F(wHundredths); p.Dir = dir;
            return p;
        }

        private static Platform Start() { return P(0, 0, PlatformKind.Normal, 500, 0, 1000); }
        private static Sim World(params Platform[] plats) { return new Sim(new SimConfig(), plats, Fx.Zero, false); }

        private static SimState Stand(Sim sim, int id, int tick = 0)
        {
            SimState s = sim.NewState();
            Platform p = sim.Platforms[id];
            s.GroundId = id; s.BestGroundId = id; s.Grounded = true; s.Row = p.Row; s.JumpStartRow = p.Row; s.Tick = tick;
            s.X = sim.PlatformX(id, tick); s.Y = sim.PlatformY(id, tick);
            s.MaxY = s.Y; s.KillY = s.Y - Fx.FromInt(30);
            return s;
        }

        /// <summary>The row finished by the mover rules, as the generator does it.</summary>
        private static Platform Finished(Platform p, int seed)
        {
            List<Platform> row = new List<Platform> { p };
            Movers.FinishRow(new SimConfig(), row, 0, seed, F(300), Fx.Zero, false, false);
            return row[0];
        }

        [Fact]
        public void SproutLift_NeverLeavesTheVertical()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                Platform p = Finished(P(1, 1 + seed % 7, PlatformKind.SproutLift, 150 + seed % 700, 300, 300), seed);
                Assert.Equal(Movers.Vertical, p.Mode);
                Sim sim = World(Start(), p);
                for (int t = 0; t < 400; t += 7) Assert.Equal(p.X, sim.PlatformX(1, t));
            }
        }

        [Fact]
        public void LoneClover_SlidesOnItsRowWithADrawnTravelAtOneSpeed()
        {
            double least = 99, most = 0;
            for (int seed = 1; seed <= 300; seed++)
            {
                Platform p = Finished(P(1, 3, PlatformKind.CloverSwap, 500, 300, 300), seed);
                Assert.Equal(p.Period, Finished(P(1, 3, PlatformKind.CloverSwap, 500, 300, 300), seed).Period);   // deterministic
                double a = D(p.Amplitude);
                least = Math.Min(least, a); most = Math.Max(most, a);
                Assert.InRange(a, 1.199, 3.501);                       // 3 u wide on a 10 u screen: the whole free row is 3.5 u each way
                Assert.InRange(a / p.Period / (1.2 / 240), 0.98, 1.02);   // the same speed for every travel
                Sim sim = World(Start(), p);
                for (int t = 0; t < p.Period; t += 11)
                {
                    Assert.Equal(p.Y, sim.PlatformY(1, t));
                    double x = D(sim.PlatformX(1, t));
                    Assert.InRange(x, 1.499, 8.501);
                }
            }
            Assert.True(least < 1.35 && most > 3.35, "short and whole-row travels both occur: " + least + " .. " + most);
        }

        [Fact]
        public void Kelp_StandsStillAndTheHeroStaysOnIt()   // owner 2026-12-02: no drift, no bob
        {
            Platform p = Finished(P(1, 1, PlatformKind.KelpTangle, 500, 300, 300), 11);
            Sim sim = World(Start(), p);
            double xl = 99, xh = -99, yl = 99, yh = -99;
            for (int t = 0; t < 480; t++)
            {
                double x = D(sim.PlatformX(1, t)), y = D(sim.PlatformY(1, t));
                xl = Math.Min(xl, x); xh = Math.Max(xh, x); yl = Math.Min(yl, y); yh = Math.Max(yh, y);
            }
            Assert.Equal(0.0, xh - xl);
            Assert.Equal(0.0, yh - yl);
            SimState s = Stand(sim, 1);
            for (int t = 0; t < 300; t++)
            {
                sim.Step(ref s, 0);
                Assert.True(s.Grounded && s.GroundId == 1, "left the kelp at tick " + s.Tick);
                Assert.InRange(D(s.X) - D(sim.PlatformX(1, s.Tick)), -0.05, 0.05);
                Assert.InRange(D(s.Y) - D(sim.PlatformY(1, s.Tick)), -0.05, 0.05);
            }
        }

        [Fact]
        public void Dewdrop_DashesPointThreeSecondsThenStandsPointFour()
        {
            Platform p = Finished(P(1, 1, PlatformKind.DewdropMirrorLeaf, 500, 300, 200), 3);
            SimConfig cfg = new SimConfig();
            Assert.Equal(18, cfg.WanderDashTicks);
            Assert.Equal(24, cfg.WanderStopTicks);
            Assert.Equal(54, p.Period);   // Quick Fixes 1: a 2 u leaf dashes 0.5 s
            Sim sim = World(Start(), p);
            int offset = p.Phase % p.Period;
            for (int leg = 1; leg < 60; leg++)
            {
                int start = leg * 54 - offset;
                double from = D(sim.PlatformX(1, start - 1)), to = D(sim.PlatformX(1, start + 29));
                Assert.InRange(Math.Abs(to - from), 1.49, 3.01);
                for (int t = start + 30; t < start + 54; t++) Assert.Equal(sim.PlatformX(1, start + 29), sim.PlatformX(1, t));
                Assert.InRange(to - p.Width.Raw / 131072.0, -0.001, 10);
                Assert.InRange(to + p.Width.Raw / 131072.0, 0, 10.001);
            }
        }

        [Fact]
        public void Dart_TwelveUnitsPerSecondBothWaysWithHalfSecondRests()
        {
            Platform p = Finished(P(1, 1, PlatformKind.DragonflyDart, 200, 300, 300), 3);
            Sim sim = World(Start(), p);
            int total = sim.DartTotalTicks(in p), outT = sim.DartOutTicks(in p);
            Assert.Equal(outT, sim.DartBackTicks(in p));
            Assert.Equal(60 + 2 * outT, total);
            Assert.InRange(D(p.Amplitude) / outT * 60, 7.5, 8.5);   // Quick Fixes 1: a 3 u dart flies 8 u/s
            var phases = new Dictionary<int, int>();
            for (int t = 0; t < total; t++)
            {
                int ph = sim.DartPhase(1, t, null);
                phases[ph] = phases.TryGetValue(ph, out int n) ? n + 1 : 1;
            }
            Assert.Equal(30, phases[1]);
            Assert.Equal(outT, phases[2]);
            Assert.Equal(30, phases[3]);
            Assert.Equal(outT, phases[4]);
        }

        [Fact]
        public void SporePop_CyclesEveryOneAndAHalfSeconds()
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(90, cfg.SporePopCycleTicks);
            Assert.Equal(18, cfg.SporePopFlatTicks);
            Assert.Equal(24, cfg.SporePopTicks);
        }

        [Fact]
        public void WaterTipper_CyclesByItselfAndPushesOnlyWhileTipped()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.WaterBambooTipper, 300, 300, 450, 1));
            Platform p = sim.Platforms[1];
            int[] count = new int[3];
            for (int t = 0; t < 90; t++) count[sim.TipperPhase(1, t, null)]++;   // nobody ever stood on it
            Assert.Equal(new[] { 54, 18, 18 }, count);
            for (int t = 0; t < 300; t++) Assert.Equal(sim.TipperPhase(1, t, null), sim.TipperPhase(1, t + 90, null));
            SimState s = Stand(sim, 1);
            for (int i = 0; i < 180; i++)
            {
                Fx before = s.X;
                sim.Step(ref s, 0);
                bool tipped = sim.TipperPhase(1, s.Tick, null) == 1;
                if (D(s.X) < D(p.X) + D(p.Width) / 2 - 0.2) Assert.Equal(tipped ? 0.1 : 0.0, D(s.X) - D(before), 3);
            }
        }

        [Fact]
        public void FogAndMist_SlowTheRiseWithoutChangingItsHeightAndCapTheFall()
        {
            foreach (PlatformKind k in new[] { PlatformKind.FogPuffDrift, PlatformKind.IncenseMistBank })
            {
                SimConfig cfg = new SimConfig();
                Assert.Equal(60, cfg.VeilRisePercent);
                Sim sim = World(Start(), P(1, 1, k, 500, 300, 450));
                SimState s = sim.NewState();
                Fx cx = k == PlatformKind.FogPuffDrift ? sim.FogX(1, 1) : sim.MistX(1, 1);
                s.Grounded = false; s.Coyote = 0; s.X = cx; s.Y = F(350); s.Vy = F(15, 100); s.MaxY = s.Y; s.KillY = s.Y - Fx.FromInt(30);
                Assert.Equal(k == PlatformKind.FogPuffDrift ? 1 : 2, sim.VeilAt(in s));
                Fx y0 = s.Y;
                sim.Step(ref s, 0);
                Assert.InRange(D(s.Y - y0), 0.082, 0.09);   // 60 percent of the 0.14 u it would rise
                // falling: never faster than 4 u/s while inside
                s.Y = F(450); s.Vy = -F(20, 100); s.X = k == PlatformKind.FogPuffDrift ? sim.FogX(1, s.WorldTick + 1) : sim.MistX(1, s.WorldTick + 1);
                Fx y1 = s.Y;
                sim.Step(ref s, 0);
                Assert.InRange(D(y1 - s.Y), 0.066, 0.067);
                Assert.InRange(D(s.Vy), -0.0668, -0.0666);
            }
        }

        [Fact]
        public void Taffy_NearAWallIsMovedInSoItStretchesFully()
        {
            SimConfig cfg = new SimConfig();
            Fx w = cfg.TaffyMinWidth;
            foreach (int x in new[] { 120, 200, 500, 880 })
            {
                Rng rng = new Rng(7);
                SpecialPlatforms.Params(cfg, ref rng, PlatformKind.TaffyStretch, F(x), F(x) - w / 2, cfg.ScreenWidth, out Fx amp, out int period, out int _, out int _);
                Assert.Equal(cfg.TaffyAmplitude, amp);
                Assert.Equal(150, period);
                Fx moved = SpecialPlatforms.FitSwing(PlatformKind.TaffyStretch, F(x), w, amp, cfg.ScreenWidth);
                Assert.True(moved - w / 2 - amp >= Fx.Zero && moved + w / 2 + amp <= cfg.ScreenWidth, "x " + D(moved));
            }
        }

        [Fact]
        public void Numbers_SeesawPinwheelMagnetGlass()
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(F(45, 600), cfg.SeesawSlide);
            Assert.Equal(F(65, 600), cfg.PinwheelPush);
            Assert.Equal(F(14, 10), cfg.PinwheelHalfWidth);
            Assert.Equal(F(5, 60), cfg.MagnetPull);
            Assert.Equal(9, cfg.GlassCrackTicks);
            Assert.Equal(72, cfg.GlassReformTicks);
        }

        [Fact]
        public void EndlessScrollSpeed_DropsBackToLevel16AboveFloor2500AndRisesAgain()
        {
            SimConfig cfg = new SimConfig();
            LevelSpec spec = EndlessTower.MakeSpec(99, F(5, 100), SignatureKind.BounceFlowers, 400);
            Sim sim = new Sim(cfg, EndlessTower.BuildFixed(cfg, spec, 80), spec.Difficulty, true, false);
            SimState s = sim.NewState();
            s.StartTick = 0;
            Func<int, long> at = f => { s.Row = f; return sim.ScrollPerTickAt(s, 0).Raw; };
            Assert.Equal(at(1501), at(2501));            // floor 2501 plays level 16 again
            Assert.True(at(2501) < at(2500), "the speed drops at the start of the loop");
            for (int f = 2601; f <= 3401; f += 100) Assert.True(at(f) >= at(f - 100), "and rises again, floor " + f);
            Assert.Equal(at(2500), at(3500));
            Assert.Equal(at(2501), at(3501));
            for (int f = 1; f < 5000; f += 37) Assert.Equal(EndlessTower.LevelForFloorTimeAttack(f, 25), EndlessTower.ScrollLevelForFloor(f, 25, true));
        }

        [Fact]
        public void Region5Levels7And11And13HoldAtMostFiveGongs()
        {
            string root = ContentLoader.FindRoot();
            if (root == null) return;
            SimConfig cfg = new SimConfig();
            var capped = ContentLoader.LoadRegions(root, 5, 5).Where(l => l.Id == "lvl_005_07" || l.Id == "lvl_005_11" || l.Id == "lvl_005_13").ToList();
            Assert.Equal(3, capped.Count);
            foreach (LoadedLevel ll in capped)
            {
                Assert.Equal(5, ll.Spec.Layout.MaxGongs);
                for (int i = 0; i < 30; i++)
                    Assert.True(LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i))).Hazards.Length <= 5, ll.Id + " seed " + i);
            }
        }
    }
}
