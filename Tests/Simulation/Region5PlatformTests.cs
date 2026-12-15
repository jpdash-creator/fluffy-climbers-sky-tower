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
    /// Doc 30 section 15 (Bug List 3 item D5, region 5 half): the seven region 5 (Bamboo Temple) special platforms: Bamboo Flick, Lantern Lift, Koi Stone,
    /// Swing Plank, Pagoda Ridge, Mallet Smash, Rolling Log, next to the generics Moving and Vanishing (the swinging gongs are hazard objects, not a platform kind).
    /// Behaviour tests use small hand-built worlds; generator tests use the shipped region 5 levels with random attempt seeds. The region 4 counterpart is Region4PlatformTests.
    /// </summary>
    [Trait("Category", "Region5Platforms")]
    public class Region5PlatformTests
    {
        private readonly ITestOutputHelper output;
        public Region5PlatformTests(ITestOutputHelper output) { this.output = output; }

        // ------------------------------------------------------------------ helpers

        private static double Peak(Sim sim, ref SimState s, double baseY)
        {
            double peak = D(s.Y);
            for (int t = 0; t < 300 && !(s.Grounded && t > 3); t++) { sim.Step(ref s, 0); peak = Math.Max(peak, D(s.Y)); }
            return peak - baseY;
        }

        // ------------------------------------------------------------------ 5.3 Bamboo Flick

        [Fact]
        public void BambooFlick_FlicksPoint8OfTheStandingJumpAndEightUnitsPerSecondTowardDirWhateverTheLandingSpeed()
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromRatio(8, 60).Raw, cfg.FlickVx.Raw);
            Sim sim = World(Start(), P(1, 1, PlatformKind.BambooFlick, 200, 300, 1000, dir: 1));   // a wide stalk seat here only so the sideways drift of the test landings still hits it
            foreach (int vx in new[] { 0, 3, -4 })
            {
                SimState s = Drop(sim, 1, 200);
                s.Vx = F(vx, 60);
                for (int t = 0; t < 100 && s.GroundId != 1; t++) sim.Step(ref s, 0);
                Assert.Equal(1, s.GroundId);
                Assert.False(s.Grounded, "a flick launches in the landing step");
                Assert.Equal((cfg.JumpBase * cfg.FlickLaunch).Raw, s.Vy.Raw);
                Assert.Equal(cfg.FlickVx.Raw, s.Vx.Raw);
            }
            // peak: 0.8 of the standing speed = 0.64 of the jump height (about 2.9 u)
            SimState a = Drop(sim, 1, 200);
            for (int t = 0; t < 100 && a.GroundId != 1; t++) sim.Step(ref a, 0);
            double peak = Peak(sim, ref a, 3.0);
            output.WriteLine("flick peak " + peak.ToString("F2") + " u");
            Assert.InRange(peak, 2.7, 2.9);
            // a mirrored flick goes left
            Sim left = World(Start(), P(1, 1, PlatformKind.BambooFlick, 800, 300, 300, dir: -1));
            SimState b = Drop(left, 1, 800);
            for (int t = 0; t < 100 && b.GroundId != 1; t++) left.Step(ref b, 0);
            Assert.Equal(-cfg.FlickVx.Raw, b.Vx.Raw);
            Assert.True(PlatformKinds.IsLaunch(PlatformKind.BambooFlick) && PlatformKinds.IsRegion5New(PlatformKind.BambooFlick));
        }

        [Fact]
        public void BambooFlick_TheUnsteeredFlightReachesThePlatformPlacedForIt()
        {
            // the next row is FlickNextDx 3.6 to 4.6 u away and FlickGap 2.0 to 2.2 u higher: with no steering at all the flight lands on it (platform width 2)
            SimConfig cfg = new SimConfig();
            int landed = 0, tried = 0;
            for (int dx = 360; dx <= 460; dx += 20)
                for (int gap = 200; gap <= 220; gap += 10)
                {
                    tried++;
                    Sim sim = World(Start(), P(1, 1, PlatformKind.BambooFlick, 200, 300, 300, dir: 1), P(2, 2, PlatformKind.Normal, 200 + dx, 300 + gap, 200));
                    SimState s = Drop(sim, 1, 200);
                    for (int t = 0; t < 200 && !(s.Grounded && s.GroundId == 2); t++) sim.Step(ref s, 0);
                    if (s.Grounded && s.GroundId == 2) landed++;
                }
            Assert.Equal(tried, landed);
            Assert.True(cfg.FlickGapMin >= Fx.FromInt(2) && cfg.FlickGapMax <= Fx.FromRatio(22, 10));
        }

        // ------------------------------------------------------------------ 5.x Lantern Lift

        [Fact]
        public void LanternLift_FloatsAllTheTimeAndCarriesTheRiderOnEveryPath()
        {
            // owner 2026-11-30: always floating, up and down, diagonal or in a circle
            foreach (int mode in new[] { Movers.Vertical, Movers.Diagonal, Movers.Circle })
            {
                Platform lantern = P(1, 1, PlatformKind.LanternLift, 500, 300, 300, dir: 1, phase: 0, period: 216, ampHundredths: mode == Movers.Vertical ? 0 : 120);
                lantern.Mode = mode;
                Sim sim = World(Start(), lantern);
                SimState s = Stand(sim, 1);
                double yLo = 99, yHi = -99, xLo = 99, xHi = -99;
                for (int t = 0; t < 432; t++)
                {
                    sim.Step(ref s, 0);
                    Assert.True(s.Grounded && s.GroundId == 1, "mode " + mode + " tick " + t);
                    Assert.Equal(sim.PlatformY(1, s.Tick).Raw, s.Y.Raw);
                    Assert.InRange(D(s.X) - D(sim.PlatformX(1, s.Tick)), -0.05, 0.05);
                    yLo = Math.Min(yLo, D(s.Y) - 3.0); yHi = Math.Max(yHi, D(s.Y) - 3.0);
                    xLo = Math.Min(xLo, D(s.X)); xHi = Math.Max(xHi, D(s.X));
                }
                Assert.InRange(yLo, -0.001, 0.05);
                Assert.InRange(yHi, 1.95, 2.001);
                if (mode == Movers.Vertical) Assert.InRange(xHi - xLo, 0, 0.001); else Assert.InRange(xHi - xLo, 2.3, 2.41);
            }
            Assert.True(PlatformKinds.IsTimeDependent(PlatformKind.LanternLift) && !PlatformKinds.IsHazardType(PlatformKind.LanternLift) && !PlatformKinds.IsDemanding(PlatformKind.LanternLift));
        }

        [Fact]
        public void LanternLift_AJumpFromTheTopOfItsRiseGainsThatHeight()
        {
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.LanternLift, 500, 300, 300, phase: 0, period: 216, ampHundredths: 0));
            SimState s = Stand(sim, 1, tick: 108);
            Assert.InRange(D(s.Y) - 3.0, 1.97, 2.001);
            sim.Step(ref s, SimInput.Jump);
            Assert.InRange(Peak(sim, ref s, 3.0), 6.3, 6.6);   // 2.0 u of lift + the 4.5 u standing jump
            Assert.NotEqual(cfg.SproutRise.Raw, cfg.LanternRise.Raw);
            // a landing from above on the moving lantern works
            SimState d = Drop(sim, 1, 500, 400, tick: 40);
            for (int t = 0; t < 160 && !d.Grounded; t++) sim.Step(ref d, 0);
            Assert.True(d.Grounded && d.GroundId == 1);
        }

        // ------------------------------------------------------------------ 5.x Koi Stone

        [Fact]
        public void KoiStone_StandingStillForOneSecondChargesTheNextJumpPlus10PercentHeightAndFullAirSteering()
        {
            SimConfig cfg = new SimConfig();
            Sim koi = World(Start(), P(1, 1, PlatformKind.KoiStone, 500, 300, 700));
            Sim plain = World(Start(), P(1, 1, PlatformKind.Normal, 500, 300, 700));
            SimState n = Stand(plain, 1, 500);
            plain.Step(ref n, SimInput.Jump);
            double plainPeak = Peak(plain, ref n, 3.0);

            SimState early = Stand(koi, 1, 500);
            Steps(koi, ref early, cfg.KoiStillTicks - 1);
            koi.Step(ref early, SimInput.Jump);
            Assert.Equal(0, early.KoiAir);
            Assert.InRange(Peak(koi, ref early, 3.0) / plainPeak, 0.999, 1.001);

            SimState rested = Stand(koi, 1, 500);
            Steps(koi, ref rested, cfg.KoiStillTicks);
            Assert.Equal(cfg.KoiStillTicks, rested.KoiStill);
            koi.Step(ref rested, SimInput.Jump);
            Assert.Equal(cfg.KoiAirTicks - 1, rested.KoiAir);
            double peak = Peak(koi, ref rested, 3.0);
            output.WriteLine("koi peak " + peak.ToString("F2") + " u, plain " + plainPeak.ToString("F2") + " u");
            Assert.InRange(peak / plainPeak, 1.45, 1.52);   // owner 2026-11-30: clearly higher (launch speed x 1.22)
            Assert.Equal(0, rested.KoiAir);                 // the charge ends at the landing

            // moving resets the rest
            SimState walker = Stand(koi, 1, 500);
            Steps(koi, ref walker, 50);
            Steps(koi, ref walker, 3, SimInput.Right);
            Assert.Equal(0, walker.KoiStill);
            Steps(koi, ref walker, 25);   // braking to a stop and standing again, not yet rested
            koi.Step(ref walker, SimInput.Jump);
            Assert.Equal(0, walker.KoiAir);

            // the charged flight keeps the full ground steering (AirControl is 0.6), ending after KoiAirTicks
            SimState c = Stand(koi, 1, 500);
            SimState p = Stand(plain, 1, 500);
            Steps(koi, ref c, cfg.KoiStillTicks);
            koi.Step(ref c, SimInput.Jump);
            plain.Step(ref p, SimInput.Jump);
            double c0 = D(c.Vx), p0 = D(p.Vx);
            for (int t = 0; t < 10; t++) { koi.Step(ref c, SimInput.Right); plain.Step(ref p, SimInput.Right); }
            double ratio = (D(c.Vx) - c0) / (D(p.Vx) - p0);
            Assert.InRange(ratio, 1.6, 1.72);   // 1 / 0.6
            // only a Koi Stone does it: the stone never moves; it is painted from 2 u up (owner 2026-11-30)
            Assert.Equal(Fx.FromInt(2).Raw, SpecialPlatforms.ConstrainWidth(cfg, PlatformKind.KoiStone, Fx.FromInt(1)).Raw);
            Assert.Equal(koi.PlatformX(1, 0).Raw, koi.PlatformX(1, 5000).Raw);
            Assert.Equal(koi.PlatformY(1, 0).Raw, koi.PlatformY(1, 5000).Raw);
        }

        // ------------------------------------------------------------------ 5.4 Swing Plank

        [Fact]
        public void SwingPlank_SwingsPlusMinus1Point5UnitsOnA264TickPendulumRisingPoint6AtTheEndsAndCarriesThePlayer()
        {
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.SwingPlank, 500, 300, 450, phase: 0, period: 264, ampHundredths: 150));
            Assert.Equal(5.0, D(sim.PlatformX(1, 0)), 3);
            Assert.InRange(D(sim.PlatformX(1, 66)), 6.49, 6.51);    // quarter period: full swing right
            Assert.InRange(D(sim.PlatformX(1, 198)), 3.49, 3.51);   // three quarters: full swing left
            Assert.Equal(5.0, D(sim.PlatformX(1, 132)), 2);
            Assert.Equal(3.0, D(sim.PlatformY(1, 0)), 3);           // lowest in the middle
            Assert.Equal(3.0, D(sim.PlatformY(1, 132)), 2);
            Assert.InRange(D(sim.PlatformY(1, 66)), 3.59, 3.61);    // 0.6 higher at the ends
            Assert.InRange(D(sim.PlatformY(1, 198)), 3.59, 3.61);
            // slow at the ends, fast in the middle
            double mid = Math.Abs(D(sim.PlatformX(1, 133)) - D(sim.PlatformX(1, 131)));
            double end = Math.Abs(D(sim.PlatformX(1, 67)) - D(sim.PlatformX(1, 65)));
            Assert.True(mid > end * 5, "speed in the middle " + mid + " vs at the ends " + end);
            // the player standing on it rides along (x and y)
            SimState s = Stand(sim, 1, 500);
            Steps(sim, ref s, 66);
            Assert.True(s.Grounded);
            Assert.InRange(D(s.X), 6.45, 6.55);
            Assert.InRange(D(s.Y), 3.55, 3.65);
            // a landing on the swinging plank works (also when it comes up from below the player)
            int landed = 0;
            for (int phase = 0; phase < 264; phase += 24)
            {
                Sim w = World(Start(), P(1, 1, PlatformKind.SwingPlank, 500, 300, 450, phase: phase, period: 264, ampHundredths: 150));
                SimState d = Drop(w, 1, (int)Math.Round(D(w.PlatformX(1, 0)) * 100), 300);
                for (int t = 0; t < 120 && !d.Grounded; t++) w.Step(ref d, 0);
                if (d.Grounded && d.GroundId == 1) landed++;
            }
            Assert.Equal(11, landed);
            Assert.True(PlatformKinds.IsDemanding(PlatformKind.SwingPlank) && PlatformKinds.IsTimeDependent(PlatformKind.SwingPlank));
            Assert.Equal(cfg.PlankPeriodTicks, 264);
        }

        // ------------------------------------------------------------------ 5.5 Pagoda Ridge

        [Fact]
        public void PagodaRidge_OnlyTheMiddleMetreIsFlatAndTheSlopesSlideOutwardAt2Point4UnitsPerSecond()
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromRatio(36, 600).Raw, cfg.RidgeSlide.Raw);   // owner 2026-11-30: 3.6 u/s
            Sim sim = World(Start(), P(1, 1, PlatformKind.PagodaRidge, 500, 300, 450));
            // in the flat middle (0.5 u either side) nothing moves
            SimState mid = Stand(sim, 1, 540);
            Steps(sim, ref mid, 120);
            Assert.True(mid.Grounded);
            Assert.Equal(F(540).Raw, mid.X.Raw);
            // on the slope: 0.06 u per tick outward, on both sides
            SimState right = Stand(sim, 1, 600);
            Steps(sim, ref right, 20);
            Assert.InRange(D(right.X), 7.19, 7.21);
            SimState left = Stand(sim, 1, 400);
            Steps(sim, ref left, 20);
            Assert.InRange(D(left.X), 2.79, 2.81);
            // it carries a player who just stands there off the end (2.25 + 0.25 u from the centre)
            SimState off = Stand(sim, 1, 600);
            Steps(sim, ref off, 120);
            Assert.False(off.Grounded && off.GroundId == 1, "the slope slides a still player off");
            // jumping at once leaves normally (the jump comes before the slide)
            SimState jump = Stand(sim, 1, 700);
            sim.Step(ref jump, SimInput.Jump);
            Assert.False(jump.Grounded);
            Assert.InRange(D(jump.X), 6.99, 7.01);
            // a runner can hold against the slide and walk back to the middle
            SimState run = Stand(sim, 1, 650);
            Steps(sim, ref run, 30, SimInput.Left);
            Assert.True(run.Grounded);
            Assert.True(D(run.X) < 6.0, "a player who runs inward is not held by the slope: " + D(run.X));
            Assert.True(PlatformKinds.IsDemanding(PlatformKind.PagodaRidge) && !PlatformKinds.IsHazardType(PlatformKind.PagodaRidge));
        }

        // ------------------------------------------------------------------ 5.6 Mallet Smash

        [Fact]
        public void MalletSmash_SmashesOnItsCycleOnTheTwoUnitZoneAndHopsAStandingPlayerInward()
        {
            // cycle 129 ticks, smash at 51, down until 94, 1.8 u zone (SimConfig)
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.MalletSmash, 500, 300, 450, dir: 1, phase: 0));
            Assert.Equal(129, cfg.MalletCycleTicks);
            Assert.False(sim.MalletSmashing(1, 50));
            Assert.True(sim.MalletSmashing(1, 51));
            Assert.True(sim.MalletSmashing(1, 60));
            Assert.False(sim.MalletSmashing(1, 61));
            Assert.True(sim.MalletSmashing(1, 129 + 55));      // global cycle
            Assert.True(sim.MalletDown(1, 70) && !sim.MalletDown(1, 20) && !sim.MalletDown(1, 100));
            Assert.True(!sim.MalletActive(1, 50) && sim.MalletActive(1, 51) && sim.MalletActive(1, 93) && !sim.MalletActive(1, 94));
            Assert.True(sim.InMalletZone(sim.Platforms[1], F(640)));
            Assert.False(sim.InMalletZone(sim.Platforms[1], F(510)));
            Assert.False(sim.InMalletZone(sim.Platforms[1], F(300)));
            Assert.True(sim.InMalletZone(sim.Platforms[1], F(740)), "the zone reaches past the end: the rim is part of it");
            SimState s = Stand(sim, 1, 640, tick: 50);
            sim.Step(ref s, 0);
            Assert.False(s.Grounded);
            Assert.Equal(1, s.Bumps);
            Assert.Equal(-cfg.MalletKnockVx.Raw, s.Vx.Raw);
            Assert.True(s.Invuln > 55);
            double peak = D(s.Y);
            double x0 = D(s.X);
            for (int t = 0; t < 60 && !s.Grounded; t++) { sim.Step(ref s, 0); peak = Math.Max(peak, D(s.Y)); }
            Assert.True(s.Grounded && s.GroundId == 1);
            Assert.InRange(peak - 3.0, 0.70, 0.82);
            Assert.InRange(x0 - D(s.X), 2.8, 3.4);
            Assert.False(s.Dead);
            Assert.Equal(1, s.Bumps);
            SimState safe = Stand(sim, 1, 400, tick: 50);
            Steps(sim, ref safe, 20);
            Assert.True(safe.Grounded && safe.Bumps == 0);
            SimState early = Stand(sim, 1, 640, tick: 2);
            Steps(sim, ref early, 47);
            Assert.True(early.Grounded && early.Bumps == 0, "the mallet is still rising: it is not a hit");
            SimState late = Stand(sim, 1, 640, tick: 94);
            Steps(sim, ref late, 38);
            Assert.True(late.Grounded && late.Bumps == 0, "the mallet has lifted again");
            SimState drop = Drop(sim, 1, 640, 40, tick: 49);
            drop.Vy = -F(5, 100);
            for (int t = 0; t < 30 && drop.Bumps == 0 && !drop.Grounded; t++) sim.Step(ref drop, 0);
            Assert.Equal(1, drop.Bumps);
            Assert.Equal(0, drop.Row);
            Sim mirror = World(Start(), P(1, 1, PlatformKind.MalletSmash, 500, 300, 450, dir: -1, phase: 0));
            SimState m = Stand(mirror, 1, 360, tick: 50);
            mirror.Step(ref m, 0);
            Assert.Equal(cfg.MalletKnockVx.Raw, m.Vx.Raw);
            Assert.True(PlatformKinds.IsHazardType(PlatformKind.MalletSmash));
            Assert.True(SpecialPlatforms.ConstrainWidth(cfg, PlatformKind.MalletSmash, Fx.FromInt(1)) - cfg.MalletZoneHalf * 2 >= Fx.One);   // the narrow 3 u slab keeps 1 u outside the zone (owner 2026-11-30)
        }

        // ------------------------------------------------------------------ 5.7 Rolling Log

        [Fact]
        public void RollingLog_RollsAlongTheTrackAndBumpsOnTouchButNotWhenJumpedOver()
        {
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.RollingLog, 500, 300, 500, phase: 0, period: 164));
            // triangle wave over the 3.65 u the log travels (its 1.35 u width stays on the 5 u track), 82 ticks one way
            Assert.InRange(D(sim.LogX(1, 0)), 3.16, 3.19);
            Assert.InRange(D(sim.LogX(1, 82)), 6.81, 6.84);
            Assert.InRange(D(sim.LogX(1, 164)), 3.16, 3.19);
            Assert.InRange(D(sim.LogX(1, 10)) - D(sim.LogX(1, 9)), 0.043, 0.046);
            // the log runs into a standing player: up 1.0 u, 2 u toward the middle of the platform, invulnerable
            SimState s = Stand(sim, 1, 480, tick: 0);   // the log (3.25 + 0.05 t) reaches x = 4.8 - 1.15 at t = 8
            int hit = -1;
            for (int t = 0; t < 40 && hit < 0; t++) { sim.Step(ref s, 0); if (s.Bumps > 0) hit = t; }
            Assert.InRange(hit, 5, 12);
            Assert.Equal(1, s.Bumps);
            Assert.Equal(cfg.LogBumpVx.Raw, s.Vx.Raw);   // the player is left of the middle: pushed right (toward it)
            double peak = D(s.Y), x0 = D(s.X);
            for (int t = 0; t < 60 && !s.Grounded; t++) { sim.Step(ref s, 0); peak = Math.Max(peak, D(s.Y)); }
            Assert.InRange(peak - 3.0, 0.95, 1.05);
            Assert.InRange(D(s.X) - x0, 1.8, 2.2);
            Assert.False(s.Dead);
            // jumping over it is safe: jump while the log is still 1.2 u away
            SimState j = Stand(sim, 1, 480, tick: 0);
            sim.Step(ref j, SimInput.Jump);   // log at 3.3, 1.5 u from the player's x: still outside the 1.15 u contact
            Steps(sim, ref j, 40);
            Assert.Equal(0, j.Bumps);
            // landing on top of the log bumps as well
            SimState d = Drop(sim, 1, (int)Math.Round(D(sim.LogX(1, 30)) * 100), 100, tick: 20);
            for (int t = 0; t < 60 && d.Bumps == 0 && !d.Grounded; t++) sim.Step(ref d, 0);
            Assert.Equal(1, d.Bumps);
            // a revive (invulnerable 2 s) never starts with a bump, and the log never ends the run
            Assert.True(PlatformKinds.IsHazardType(PlatformKind.RollingLog) && PlatformKinds.IsTimeDependent(PlatformKind.RollingLog));
            Assert.Equal(cfg.LogMinWidth.Raw, SpecialPlatforms.ConstrainWidth(cfg, PlatformKind.RollingLog, Fx.FromInt(2)).Raw);
            Assert.Equal(cfg.LogPlatformWidth.Raw, SpecialPlatforms.ConstrainWidth(cfg, PlatformKind.RollingLog, Fx.FromInt(6)).Raw);
        }

        [Fact]
        public void MalletSmash_ActsForTheWholePaintedDownPoseNotJustTheFirst10Ticks()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.MalletSmash, 500, 300, 450, dir: 1, phase: 0));
            // standing in the zone while the mallet lies on the slab (ticks 51 to 93 of the cycle): hopped
            foreach (int tick in new[] { 50, 65, 80, 92 })
            {
                SimState s = Stand(sim, 1, 640, tick: tick);
                Steps(sim, ref s, 2);
                Assert.Equal(1, s.Bumps);
            }
            // landing on it while it lies there is no landing either
            SimState drop = Drop(sim, 1, 640, 40, tick: 70);
            drop.Vy = -F(5, 100);
            for (int t = 0; t < 30 && drop.Bumps == 0 && !drop.Grounded; t++) sim.Step(ref drop, 0);
            Assert.Equal(1, drop.Bumps);
            Assert.Equal(0, drop.Row);
        }

        [Fact]
        public void MalletSmash_TheRimBeyondTheEndIsPartOfTheZone()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.MalletSmash, 500, 300, 450, dir: 1, phase: 0));
            // the end is at x = 7.25; the player can stand up to 0.25 u past it (landing margin): he used to be outside the 1.6 u zone and never hit
            foreach (int x in new[] { 725, 735, 748 })
            {
                SimState s = Stand(sim, 1, x, tick: 59);
                sim.Step(ref s, 0);
                Assert.Equal(1, s.Bumps);
                Assert.False(s.Grounded);
            }
            Sim mirror = World(Start(), P(1, 1, PlatformKind.MalletSmash, 500, 300, 450, dir: -1, phase: 0));
            SimState m = Stand(mirror, 1, 262, tick: 59);
            mirror.Step(ref m, 0);
            Assert.Equal(1, m.Bumps);
        }

        [Fact]
        public void MalletSmash_IsNotSilencedByAGongGraceButByItsOwnAntiChainGuardAndTheReviveGrace()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.MalletSmash, 500, 300, 450, dir: 1, phase: 0));
            SimState gong = Stand(sim, 1, 640, tick: 59);
            gong.Invuln = 80;   // e.g. a gong hit
            sim.Step(ref gong, 0);
            Assert.Equal(1, gong.Bumps);
            SimState chained = Stand(sim, 1, 640, tick: 59);
            chained.BumpGuard = 30;   // a bump just happened: no chain
            sim.Step(ref chained, 0);
            Assert.Equal(0, chained.Bumps);
            SimState revived = Stand(sim, 1, 640, tick: 59);
            revived.BumpGuard = 100;   // revive grace
            Steps(sim, ref revived, 10);
            Assert.Equal(0, revived.Bumps);
        }

        [Fact]
        public void MalletSmash_AnUnparameterisedMalletStillHasItsZoneAtTheNearestWall()
        {
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.MalletSmash, 300, 300, 450, dir: 0, phase: 0));   // Dir 0, left half of the screen
            Assert.Equal(-1, sim.MalletDirOf(in sim.Platforms[1]));
            SimState s = Stand(sim, 1, 90, tick: 59);
            sim.Step(ref s, 0);
            Assert.Equal(1, s.Bumps);
            Assert.Equal(cfg.MalletKnockVx.Raw, s.Vx.Raw);   // hopped toward the middle
        }

        [Fact]
        public void MalletSmash_EveryGeneratedMalletPointsToTheWallItIsNearest()
        {
            SimConfig cfg = new SimConfig();
            List<string> bad = new List<string>();
            int seen = 0;
            foreach (LoadedLevel ll in Region(5))
                for (int a = 1; a <= 4; a++)
                {
                    LevelSpec spec = ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(a));
                    LevelData data = LevelBuilder.Build(cfg, spec);
                    foreach (Platform p in data.Platforms)
                    {
                        if (p.Kind != PlatformKind.MalletSmash) continue;
                        seen++;
                        int near = p.X < cfg.ScreenWidth / 2 ? -1 : 1;
                        if (p.Dir != near) bad.Add(ll.Spec.LevelIndex + "/" + a + " row " + p.Row + ": Dir " + p.Dir + " at x " + D(p.X));
                    }
                }
            output.WriteLine("mallets checked: " + seen);
            Assert.True(seen > 0);
            Assert.True(bad.Count == 0, string.Join("; ", bad));
        }

        [Fact]
        public void RollingLog_ContactIsWhenTheBodiesTouchAndGongGraceDoesNotSilenceIt()
        {
            SimConfig cfg = new SimConfig();
            // the log is 1.5 u wide, the hero 1.0 u: they overlap from 1.25 u apart; the contact must not wait until the log is deep inside the hero
            Assert.True((cfg.LogContactHalf.Raw * 10) >= (cfg.LogWidth / 2 + cfg.PlayerHalfWidth).Raw * 9, "contact radius " + D(cfg.LogContactHalf));
            Sim sim = World(Start(), P(1, 1, PlatformKind.RollingLog, 500, 300, 500, phase: 0, period: 140));
            SimState close = Stand(sim, 1, 405, tick: 0);   // log at 3.3 after one tick: 0.75 u away
            sim.Step(ref close, 0);
            Assert.Equal(1, close.Bumps);
            SimState apart = Stand(sim, 1, 455, tick: 0);   // 1.25 u away
            sim.Step(ref apart, 0);
            Assert.Equal(0, apart.Bumps);
            SimState gong = Stand(sim, 1, 405, tick: 0);
            gong.Invuln = 80;   // a gong grace used to make the log do nothing
            sim.Step(ref gong, 0);
            Assert.Equal(1, gong.Bumps);
            SimState chained = Stand(sim, 1, 405, tick: 0);
            chained.BumpGuard = 30;
            sim.Step(ref chained, 0);
            Assert.Equal(0, chained.Bumps);
        }

        [Fact]
        public void RollingLog_NeverMissesAPlayerWhoStandsStillAnywhereOnTheTrack()
        {
            foreach (int phase in new[] { 0, 31, 95, 140, 189 })
            {
                Sim sim = World(Start(), P(1, 1, PlatformKind.RollingLog, 500, 300, 500, phase: phase, period: 190));
                for (int x = 252; x <= 748; x += 12)
                {
                    SimState s = Stand(sim, 1, x, tick: 0);
                    int hit = -1;
                    for (int t = 0; t < 200 && hit < 0; t++) { sim.Step(ref s, 0); if (s.Bumps > 0) hit = t; }
                    Assert.True(hit >= 0, "phase " + phase + " x " + x + ": the log rolled through him without a bump");
                }
            }
        }

        [Fact]
        public void RollingLog_LandingWhileTheLogIsNearBumps()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.RollingLog, 500, 300, 500, phase: 0, period: 190));
            for (int t0 = 0; t0 < 190; t0 += 19)
            {
                int lx = (int)Math.Round(D(sim.LogX(1, t0 + 12)) * 100);
                foreach (int dx in new[] { -40, 0, 40 })
                {
                    SimState d = Drop(sim, 1, lx + dx, 100, tick: t0);
                    for (int t = 0; t < 40 && d.Bumps == 0 && !d.Grounded; t++) sim.Step(ref d, 0);
                    Assert.True(d.Bumps == 1, "tick " + t0 + " dx " + dx + ": landing within 0.5 u of the log must bump (grounded " + d.Grounded + ")");
                }
            }
        }

        [Fact]
        public void MalletAndLog_ManyRandomStandingAndLandingStatesNeverEndTheRunOrCountAsDamage()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.MalletSmash, 300, 300, 450, dir: -1, phase: 7), P(2, 2, PlatformKind.RollingLog, 500, 600, 500, phase: 31, period: 190));
            Rng rng = new Rng(77);
            for (int n = 0; n < 200; n++)
            {
                SimState s = Stand(sim, 1 + rng.Next(2), 100 + rng.Next(700), rng.Next(500));
                for (int t = 0; t < 400; t++)
                {
                    int input = rng.Next(3) == 0 ? SimInput.Left : (rng.Next(2) == 0 ? SimInput.Right : 0);
                    if (rng.Next(30) == 0) input |= SimInput.Jump;
                    sim.Step(ref s, input);
                    if (s.Dead) break;
                }
                Assert.Equal(0, s.Hits);
            }
        }

        // ------------------------------------------------------------------ determinism and the whole kit on a generated level

        // ------------------------------------------------------------------ generator: counts, ramp, rules

        // ------------------------------------------------------------------ bot proofs

        // ------------------------------------------------------------------ endless

    }
}
