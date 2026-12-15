using static FluffyClimbers.Simulation.Tests.SimTestKit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// Doc 24 (owner issue list 26): the seven region 1 special platforms, their placement rules, the level 3 to 15 difficulty ramp and endless mode.
    /// Behaviour tests use small hand-built worlds (no goal, no pickups); generator tests use the shipped region 1 levels with random attempt seeds.
    /// </summary>
    [Trait("Category", "Region1Platforms")]
    public class Region1PlatformTests
    {
        private readonly ITestOutputHelper output;
        public Region1PlatformTests(ITestOutputHelper output) { this.output = output; }

        // ------------------------------------------------------------------ helpers

        // ------------------------------------------------------------------ 1 Wind Petal

        [Fact]
        public void WindPetal_PushesAbout2Point5UnitsPerSecondAndFlipsEvery2Point5Seconds()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.WindPetal, 500, 200, 800, dir: 1, phase: 100));
            SimState s = Stand(sim, 1);
            double x0 = D(s.X);
            Steps(sim, ref s, 50);
            Assert.True(s.Grounded);
            // 50 ticks of +1 gust: 50 x 2.5 / 60 = 2.08 u
            Assert.InRange(D(s.X) - x0, 1.9, 2.15);
            Steps(sim, ref s, 50);   // the phase offset 100 makes the gust flip at tick 50: back to the start
            Assert.InRange(D(s.X) - x0, -0.1, 0.1);
            Assert.Equal(-1, sim.WindDirection(1, 60));
            Assert.Equal(1, sim.WindDirection(1, 10));
            Assert.Equal(1, sim.WindDirection(1, 210));   // flips again 150 ticks later
            Assert.Equal(0, sim.WindDirection(0, 10));
        }

        [Fact]
        public void WindPetal_CueShowsHalfASecondBeforeEachFlip()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.WindPetal, 500, 200, 800, dir: 1, phase: 0));
            for (int t = 0; t < 600; t++)
            {
                bool cue = sim.WindFlipCue(1, t);
                int untilFlip = 150 - (t % 150);
                Assert.Equal(untilFlip <= 30, cue);
                // the direction only changes right after a cue
                if (t > 0 && sim.WindDirection(1, t) != sim.WindDirection(1, t - 1)) Assert.True(sim.WindFlipCue(1, t - 1), "flip at " + t + " without cue");
            }
        }

        [Fact]
        public void WindPetal_DriftsAnUnattendedPlayerOffTheEdgeButNeverKills()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.WindPetal, 500, 200, 300, dir: 1, phase: 0));
            SimState s = Stand(sim, 1);
            bool leftIt = false;
            for (int i = 0; i < 200; i++) { sim.Step(ref s, 0); if (s.GroundId == 0 && s.Grounded) { leftIt = true; break; } }
            Assert.True(leftIt, "the gust must blow an idle player off a 3 u petal within 2.5 s");   // blown off the right edge, lands on the platform below
            Steps(sim, ref s, 120);
            Assert.False(s.Dead);
            Assert.Equal(0, s.GroundId);
        }

        // ------------------------------------------------------------------ 2 Bee Hive Lift

        [Fact]
        public void HiveLift_BobsAboutPoint8RowWithAThreeSecondPeriodAndCarriesThePlayer()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.HiveLift, 500, 300, 400, period: 180, phase: 0));
            double lo = 99, hi = -99;
            for (int t = 0; t < 360; t++)
            {
                double y = D(sim.PlatformY(1, t));
                lo = Math.Min(lo, y); hi = Math.Max(hi, y);
                Assert.Equal(sim.PlatformY(1, t).Raw, sim.PlatformY(1, t + 180).Raw);   // period 3 s
            }
            Assert.InRange(hi - lo, 2.3, 2.45);   // 2 x 1.2 u peak to peak = 0.8 of a 3 u row
            SimState s = Stand(sim, 1);
            for (int t = 0; t < 400; t++)
            {
                sim.Step(ref s, 0);
                Assert.True(s.Grounded);
                Assert.Equal(sim.PlatformY(1, s.Tick).Raw, s.Y.Raw);   // rides the platform
            }
        }

        [Fact]
        public void HiveLift_AFallingPlayerLandsOnTheMovingSurface()
        {
            for (int phase = 0; phase < 180; phase += 15)
            {
                Sim sim = World(Start(), P(1, 1, PlatformKind.HiveLift, 500, 300, 400, period: 180, phase: phase));
                SimState s = Drop(sim, 1, 500, 500);
                Steps(sim, ref s, 120);
                Assert.True(s.Grounded && s.GroundId == 1, "phase " + phase + " did not land");
                Assert.Equal(1, s.Row);
            }
        }

        // ------------------------------------------------------------------ 3 Snap Daisy

        [Fact]
        public void SnapDaisy_ClosesAfter1Point5SecondsAndReopensTwoSecondsLater()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.SnapDaisy, 500, 200, 400));
            SimState s = Drop(sim, 1, 500, 100);
            int landTick = -1;
            for (int i = 0; i < 40 && landTick < 0; i++) { sim.Step(ref s, 0); if (s.GroundId == 1 && s.Grounded) landTick = s.Tick; }
            Assert.True(landTick > 0);
            int[] c = s.CrumbleTick;
            Assert.Equal(landTick, c[1]);
            Assert.Equal(3, sim.SnapCountdown(1, landTick, c));
            Assert.Equal(3, sim.SnapCountdown(1, landTick + 29, c));
            Assert.Equal(2, sim.SnapCountdown(1, landTick + 30, c));
            Assert.Equal(1, sim.SnapCountdown(1, landTick + 60, c));
            Assert.Equal(1, sim.SnapPhase(1, landTick + 89, c));
            Assert.True(sim.IsSolid(1, landTick + 89, c));
            Assert.Equal(2, sim.SnapPhase(1, landTick + 90, c));
            Assert.False(sim.IsSolid(1, landTick + 90, c));
            Assert.False(sim.IsSolid(1, landTick + 209, c));
            Assert.Equal(0, sim.SnapPhase(1, landTick + 210, c));
            Assert.True(sim.IsSolid(1, landTick + 210, c));
            // a player who stays is dropped through to the platform below at tick 90, nothing else happens to them
            while (s.Tick < landTick + 89) sim.Step(ref s, 0);
            Assert.True(s.Grounded);
            sim.Step(ref s, 0);
            Assert.False(s.Grounded);
            Steps(sim, ref s, 100);
            Assert.False(s.Dead);
            Assert.Equal(0, s.GroundId);
        }

        [Fact]
        public void SnapDaisy_LandingAfterTheReopenStartsANewCountdown()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.SnapDaisy, 500, 200, 400));
            SimState s = Drop(sim, 1, 500, 100);
            s.CrumbleTick[1] = 100;   // an earlier landing, long ago: the daisy has reopened by tick 350
            s.Tick = 350;
            Steps(sim, ref s, 40);
            Assert.True(s.Grounded && s.GroundId == 1, "landed? grounded " + s.Grounded + " ground " + s.GroundId + " y " + D(s.Y) + " tick " + s.Tick);
            Assert.True(s.CrumbleTick[1] > 350, "a new countdown starts with the new landing");
            // landing while it is still counting down keeps the running countdown
            SimState t = Drop(sim, 1, 500, 100);
            t.CrumbleTick[1] = 335;
            t.Tick = 350;
            Steps(sim, ref t, 40);
            Assert.True(t.Grounded && t.GroundId == 1);
            Assert.Equal(335, t.CrumbleTick[1]);
        }

        // ------------------------------------------------------------------ 4 Dandelion Puff

        [Fact]
        public void Dandelion_LaunchesAbout1Point3TimesAJumpHeightAndAboutFourUnitsSideways()
        {
            foreach (int dir in new[] { 1, -1 })
            {
                int px = dir > 0 ? 300 : 700;
                Sim sim = World(Start(), P(1, 1, PlatformKind.Dandelion, px, 200, 400, dir: dir));
                SimState s = Drop(sim, 1, px, 100);
                double standing = D(new SimConfig().JumpBase * new SimConfig().JumpBase / (new SimConfig().Gravity * 2));
                double peak = 0; bool launched = false; double x0 = 0, xEnd = 0;
                for (int i = 0; i < 300; i++)
                {
                    sim.Step(ref s, 0);
                    if (!launched && s.GroundId == 1 && !s.Grounded && s.Vy > Fx.Zero) { launched = true; x0 = D(s.X); }
                    if (launched)
                    {
                        peak = Math.Max(peak, D(s.Y) - 2.0);
                        if (s.Y <= F(200) && s.Vy < Fx.Zero) { xEnd = D(s.X); break; }
                    }
                }
                Assert.True(launched);
                Assert.InRange(peak / standing, 1.25, 1.36);                 // about 1.3 x a standing jump
                Assert.InRange((xEnd - x0) * dir, 3.5, 5.5);                 // about 4 u in the arrow direction (flight back to the launch height)
                Assert.False(s.Dead);
            }
        }

        // ------------------------------------------------------------------ 5 Thorn Bush

        [Fact]
        public void ThornBush_LandingOnTheThornyHalfKnocksTheSamePlayerAwayAndNeverHurts()
        {
            foreach (int dir in new[] { 1, -1 })
            {
                Sim sim = World(Start(), P(1, 1, PlatformKind.ThornBush, 500, 200, 400, dir: dir));
                SimState s = Drop(sim, 1, 500 + dir * 120, 100);
                int hits = 0;
                for (int i = 0; i < 200; i++)
                {
                    sim.Step(ref s, 0);
                    Assert.False(s.Dead);
                    if (s.ThornKnocks > 0 && hits == 0) { hits = 1; Assert.True(s.Vx.Sign() == -dir); Assert.False(s.Grounded); Assert.Equal(0, s.Row); Assert.Equal(0, s.Hits); }
                }
                Assert.True(hits == 1, "no knock for dir " + dir);
                Assert.False(s.Dead);
            }
        }

        [Fact]
        public void ThornBush_TheSafeHalfAndTheCentreStrip_AreOrdinaryPlatform()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.ThornBush, 500, 200, 400, dir: 1));
            foreach (int x in new[] { 380, 460, 500, 510, 300 })   // left half, left of centre, centre, inside the dead zone (0.1 u)
            {
                SimState s = Drop(sim, 1, x, 100);
                Steps(sim, ref s, 30);
                Assert.True(s.Grounded && s.GroundId == 1, "x " + x + " grounded " + s.Grounded + " ground " + s.GroundId + " y " + D(s.Y) + " knocks " + s.ThornKnocks);
                Assert.Equal(0, s.ThornKnocks);
                Assert.Equal(1, s.Row);
            }
            SimState t = Drop(sim, 1, 530, 100);   // 0.3 u onto the thorny half
            Steps(sim, ref t, 40);
            Assert.True(t.ThornKnocks >= 1);
        }

        [Fact]
        public void ThornBush_WalkingOntoTheThornsAlsoHopsThePlayerBack()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.ThornBush, 500, 200, 400, dir: 1));
            SimState s = Stand(sim, 1, 420);
            Steps(sim, ref s, 40, SimInput.Right);
            Assert.True(s.ThornKnocks >= 1);
            Assert.False(s.Dead);
        }

        [Fact]
        public void ThornBush_ManyRandomLandingsNeverEndTheRunOrCountAsDamage()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.ThornBush, 500, 200, 600, dir: -1));
            Rng rng = new Rng(99);
            for (int i = 0; i < 100; i++)
            {
                SimState s = Drop(sim, 1, 250 + rng.Next(500), 100 + rng.Next(200));
                for (int t = 0; t < 150; t++) sim.Step(ref s, (t % 37 == 0 ? SimInput.Jump : 0) | (rng.Next(3) == 0 ? SimInput.Left : 0));
                Assert.False(s.Dead);
                Assert.Equal(0, s.Hits);
            }
        }

        // ------------------------------------------------------------------ 6 Ladybug Rider

        [Fact]
        public void Ladybug_KeepsTheSameSpeedWithARiderAndCarriesThem()
        {
            // owner 2026-11-30: the beetle crosses the free row at one speed, ridden or not
            Platform lady = P(1, 1, PlatformKind.Ladybug, 500, 200, 400, period: 240, phase: 0, ampHundredths: 100);
            Sim sim = World(Start(), lady);
            SimState s = Stand(sim, 1);
            double x0 = D(sim.PlatformX(1, 0, s.CrumbleTick));
            Steps(sim, ref s, 60);
            Assert.InRange(D(sim.PlatformX(1, s.Tick, s.CrumbleTick)) - x0, 0.95, 1.05);   // 60 ticks of a triangle wave with half period 120
            Assert.Equal(sim.PlatformX(1, 60).Raw, sim.PlatformX(1, 60, s.CrumbleTick).Raw);
            Assert.InRange(D(s.X) - D(sim.PlatformX(1, s.Tick, s.CrumbleTick)), -0.02, 0.02);   // the rider stays on the same spot of the platform
            Assert.True(s.Grounded && s.GroundId == 1);
        }

        // ------------------------------------------------------------------ 7 Seesaw Leaf

        [Fact]
        public void Seesaw_TiltsTowardTheLandingSideAndSlidesThePlayerToThatEdge()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.Seesaw, 500, 200, 600));
            foreach (int side in new[] { 1, -1 })
            {
                SimState s = Drop(sim, 1, 500 + side * 100, 100);
                for (int i = 0; i < 100 && !(s.Grounded && s.GroundId == 1); i++) sim.Step(ref s, 0);
                Assert.True(s.Grounded && s.GroundId == 1);
                Assert.Equal(side, s.TiltDir);
                Assert.Equal(side, sim.SeesawTilt(s, 1));
                double x0 = D(s.X);
                Steps(sim, ref s, 20);   // a third of a second: the leaf is 6 u wide, a full second would slide off its edge
                Assert.InRange((D(s.X) - x0) * side, 1.45, 1.55);   // 4.5 u/s (owner 2026-12-01, was 3.0)
            }
            Assert.Equal(0, sim.SeesawTilt(Stand(sim, 0), 1));   // nobody on it: level
        }

        [Fact]
        public void Seesaw_DeadCentreLandingTiltsTowardTheSeededSideAndStillSlides()
        {
            foreach (int dir in new[] { 1, -1 })
            {
                Sim sim = World(Start(), P(1, 1, PlatformKind.Seesaw, 500, 200, 600, dir: dir));
                SimState s = Drop(sim, 1, 500, 100);   // exactly the middle, no sideways speed
                for (int i = 0; i < 100 && !(s.Grounded && s.GroundId == 1); i++) sim.Step(ref s, 0);
                Assert.True(s.Grounded && s.GroundId == 1);
                Assert.Equal(dir, s.TiltDir);
                double x0 = D(s.X);
                Steps(sim, ref s, 30);
                Assert.True((D(s.X) - x0) * dir > 1.0);   // moved toward its side
            }
        }

        [Fact]
        public void Ladybug_AndTurtleAlwaysKeepTheirWholePathEvenNextToAWall()
        {
            SimConfig cfg = new SimConfig();
            Fx screen = cfg.ScreenWidth;
            foreach (PlatformKind kind in new[] { PlatformKind.Ladybug, PlatformKind.TurtleShuttle })
                foreach (int xh in new[] { 100, 200, 500, 800, 900 })
                {
                    Rng rng = new Rng(7);
                    Fx w = Fx.FromInt(2), x = F(xh);
                    Fx room = Fx.Min(x - w / 2, screen - w / 2 - x);
                    if (room < Fx.Zero) room = Fx.Zero;
                    SpecialPlatforms.Params(cfg, ref rng, kind, x, room, screen, out Fx amp, out int period, out int phase, out int pdir);
                    x = SpecialPlatforms.FitSwing(kind, x, w, amp, screen);
                    Assert.True(amp >= F(70), kind + " at " + xh + " amplitude " + D(amp));
                    Assert.True(x - w / 2 - amp >= Fx.Zero && x + w / 2 + amp <= screen);
                }
        }

        [Fact]
        public void GeneratedLadybugsAndTurtlesAllMove()
        {
            int seen = 0;
            string root = ContentLoader.FindRoot();
            if (root == null) return;
            SimConfig cfg = new SimConfig();
            foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, 1, 5))
                for (int i = 0; i < 3; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    foreach (Platform p in d.Platforms)
                        if (p.Kind == PlatformKind.Ladybug || p.Kind == PlatformKind.TurtleShuttle)
                        {
                            seen++;
                            Assert.True(p.Amplitude >= Fx.FromRatio(7, 10) && p.Period > 0, p.Kind + " row " + p.Row + " is (nearly) static");
                        }
                }
            output.WriteLine("ladybugs and turtles checked: " + seen);
            Assert.True(seen > 0);
        }

        // ------------------------------------------------------------------ determinism and the whole kit on a generated level

        // ------------------------------------------------------------------ generator: counts, ramp, rules

        // ------------------------------------------------------------------ difficulty ramp (all regions)

        [Fact]
        public void LayoutDifficultyRisesLevel3To15InEveryRegionAndLevels1And2AreUntouched()
        {
            string root = ContentLoader.FindRoot();
            if (root == null) return;
            SimConfig cfg = new SimConfig();
            foreach (var group in ContentLoader.LoadRegions(root, 1, 5).GroupBy(l => l.Region))
            {
                LoadedLevel[] ls = group.OrderBy(l => l.Spec.LevelIndex).ToArray();
                for (int i = 0; i < ls.Length; i++)
                {
                    LevelSpec s = ls[i].Spec;
                    if (s.LevelIndex <= 2) Assert.Equal(s.Difficulty, s.EffectiveDifficulty(cfg));
                    else
                    {
                        Assert.True(s.EffectiveDifficulty(cfg) >= s.Difficulty);
                        if (i > 0 && s.LevelIndex > 3 && ls[i - 1].Spec.LevelIndex != 5)   // level 5 was the combo level (its content d is calibrated on the old goal): level 6 is exempt, as before Bug List 4 item 10
                        {
                            // Bug List 8 item 3: the special-goal levels (5, 10, 15, 20) are calibrated on their SCORE (their goal changes what the probe measures), so next to one of them
                            // the content difficulty may dip by up to 0.03 (the score curve of doc 45 stays the rule); all other neighbours must rise strictly.
                            bool nearSpecial = s.LevelIndex % 5 == 0 || ls[i - 1].Spec.LevelIndex % 5 == 0;
                            Fx tol = nearSpecial ? Fx.FromRatio(30, 1000) : Fx.Zero;
                            Assert.True(s.EffectiveDifficulty(cfg) + tol > ls[i - 1].Spec.EffectiveDifficulty(cfg) || ls[i - 1].Spec.EffectiveDifficulty(cfg) >= Fx.FromRatio(999, 1000), "level " + s.LevelIndex + " not harder than " + ls[i - 1].Spec.LevelIndex);
                        }
                    }
                }
                Assert.True(ls[2].Spec.EffectiveDifficulty(cfg) > ls[1].Spec.EffectiveDifficulty(cfg) + Fx.FromRatio(2, 1000), "level 3 must be harder than level 2");
                Assert.Equal(ls[24].Spec.Difficulty, ls[24].Spec.EffectiveDifficulty(cfg));   // level 25 is already at the top (the 25-level rule)
            }
        }

        // ------------------------------------------------------------------ bot proofs

        // ------------------------------------------------------------------ endless

    }
}
