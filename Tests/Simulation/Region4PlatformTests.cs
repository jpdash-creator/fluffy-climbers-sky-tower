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
    /// Doc 30 section 5 (owner list 34): the seven region 4 (Candy Canyon) special platforms: Candy Bowl, Floss Glide, Fizz Vent, Licorice Belt,
    /// Taffy Stretch, Jelly Wobble, Pinwheel Gust, next to the Sticky signature and the generics Crumble and Slippery. Behaviour tests use small
    /// hand-built worlds; generator tests use the shipped region 4 levels with random attempt seeds. The region 3 counterpart is Region3PlatformTests.
    /// </summary>
    [Trait("Category", "Region4Platforms")]
    public class Region4PlatformTests
    {
        private readonly ITestOutputHelper output;
        public Region4PlatformTests(ITestOutputHelper output) { this.output = output; }

        // ------------------------------------------------------------------ helpers

        // ------------------------------------------------------------------ 4.1 Candy Bowl

        [Fact]
        public void CandyBowl_PullsStronglyBackToTheMiddleAndCanStillBeLeft()
        {
            // owner 2026-11-30: a strong pull (3.5 u/s outside the middle 20 percent)
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromRatio(35, 600).Raw, cfg.BowlPull.Raw);
            Sim sim = World(Start(), P(1, 1, PlatformKind.CandyBowl, 500, 300, 600));
            SimState lip = Stand(sim, 1, 750);
            Steps(sim, ref lip, 30);
            Assert.True(lip.Grounded);
            Assert.InRange(D(lip.X), 5.70, 5.80);
            SimState left = Stand(sim, 1, 250);
            Steps(sim, ref left, 30);
            Assert.InRange(D(left.X), 4.20, 4.30);
            SimState mid = Stand(sim, 1, 550);
            Steps(sim, ref mid, 60);
            Assert.Equal(F(550).Raw, mid.X.Raw);
            SimState settle = Stand(sim, 1, 750);
            Steps(sim, ref settle, 200);
            Assert.InRange(D(settle.X) - 5.0, 0.50, 0.61);
            SimState run = Stand(sim, 1, 750);
            bool left2 = false;
            for (int t = 0; t < 120 && !left2; t++) { sim.Step(ref run, SimInput.Right); left2 = !run.Grounded; }
            Assert.True(left2, "running off the lip still works");
        }

        // ------------------------------------------------------------------ 4.2 Floss Glide

        [Fact]
        public void FlossGlide_SlowSteerableFallWithDoubledSteeringAfterAJumpEndingAtTheLanding()
        {
            // owner 2026-11-30: a slow glide fall with steering
            SimConfig cfg = new SimConfig();
            Sim glide = World(Start(), P(1, 1, PlatformKind.FlossGlide, 500, 300, 400));
            Sim plain = World(Start(), P(1, 1, PlatformKind.Normal, 500, 300, 400));
            SimState a = Stand(glide, 1, 500), b = Stand(plain, 1, 500);
            glide.Step(ref a, SimInput.Jump);
            plain.Step(ref b, SimInput.Jump);
            Assert.Equal(cfg.GlideAirTicks, a.GlideTicks);   // the window runs while falling
            Assert.Equal(0, b.GlideTicks);
            double a0 = D(a.Vx), b0 = D(b.Vx);
            for (int t = 0; t < 10; t++) { glide.Step(ref a, SimInput.Right); plain.Step(ref b, SimInput.Right); }
            Assert.InRange((D(a.Vx) - a0) / (D(b.Vx) - b0), 1.95, 2.05);
            SimState c = Stand(glide, 1, 500);
            glide.Step(ref c, SimInput.Jump);
            while (c.Vy > Fx.Zero) glide.Step(ref c, 0);
            int left = c.GlideTicks;
            Steps(glide, ref c, 20);
            Assert.InRange(left - c.GlideTicks, 19, 21);
            Assert.True(c.Vy >= -cfg.FurMaxFall, "slow fall: " + D(c.Vy));
            SimState d = Stand(glide, 1, 500);
            glide.Step(ref d, SimInput.Jump);
            StepUntilGrounded(glide, ref d, 1, 300);
            Assert.True(d.Grounded);
            Assert.Equal(0, d.GlideTicks);
            SimState e = Stand(plain, 1, 500);
            plain.Step(ref e, SimInput.Jump);
            Assert.Equal(0, e.GlideTicks);
        }

        // ------------------------------------------------------------------ 4.3 Fizz Vent

        private static double Peak(Sim sim, ref SimState s, double baseY)
        {
            double peak = D(s.Y);
            for (int t = 0; t < 300 && !(s.Grounded && t > 3); t++) { sim.Step(ref s, 0); peak = Math.Max(peak, D(s.Y)); }
            return peak - baseY;
        }

        [Fact]
        public void FizzVent_ACutGravityColumnLiftsAJumpFrom4Point5To7UnitsAndOnlyInsideTheColumn()
        {
            // owner 2026-11-30: a wider column (2 u either side)
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromInt(2).Raw, cfg.VentHalfWidth.Raw);
            Sim vent = World(Start(), P(1, 1, PlatformKind.FizzVent, 500, 300, 600));
            Sim plain = World(Start(), P(1, 1, PlatformKind.Normal, 500, 300, 600));
            SimState s = Stand(vent, 1, 500);
            vent.Step(ref s, SimInput.Jump);
            double ventPeak = Peak(vent, ref s, 3.0);
            SimState n = Stand(plain, 1, 500);
            plain.Step(ref n, SimInput.Jump);
            double plainPeak = Peak(plain, ref n, 3.0);
            output.WriteLine("peak with vent " + ventPeak.ToString("F2") + " u, plain " + plainPeak.ToString("F2") + " u");
            Assert.InRange(plainPeak, 4.2, 4.5);
            Assert.InRange(ventPeak, 6.5, 7.1);
            Assert.True(ventPeak - plainPeak > 2.0, "the vent adds about 2.3 u");
            SimState o = Stand(vent, 1, 500 + 215);
            vent.Step(ref o, SimInput.Jump);
            Assert.InRange(Peak(vent, ref o, 3.0), 4.2, 4.5);
            SimState low = Drop(vent, 1, 500, 100);
            double v0 = D(low.Vy);
            vent.Step(ref low, 0);
            Assert.InRange(v0 - D(low.Vy), D(cfg.Gravity) * 0.2 - 0.0002, D(cfg.Gravity) * 0.2 + 0.0002);
            SimState high = Drop(vent, 1, 500, 340);
            double h0 = D(high.Vy);
            vent.Step(ref high, 0);
            Assert.InRange(h0 - D(high.Vy), D(cfg.Gravity) - 0.0002, D(cfg.Gravity) + 0.0002);
            SimState beside = Drop(vent, 1, 500 + 210, 100);
            double b0 = D(beside.Vy);
            vent.Step(ref beside, 0);
            Assert.InRange(b0 - D(beside.Vy), D(cfg.Gravity) - 0.0002, D(cfg.Gravity) + 0.0002);
            Sim two = World(Start(), P(1, 1, PlatformKind.Normal, 500, 200, 600), P(2, 2, PlatformKind.FizzVent, 500, 500, 400));
            SimState from = Stand(two, 1, 500);
            two.Step(ref from, SimInput.Jump);
            double rise = Peak(two, ref from, 2.0);
            Assert.True(rise > 4.6, "lifted inside the column above the vent: " + rise.ToString("F2"));
        }

        // ------------------------------------------------------------------ 4.4 Licorice Belt

        [Fact]
        public void LicoriceBelt_CarriesAStandingPlayerTwoUnitsPerSecondAlongDirAndARunnerCanHoldAgainstIt()
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromRatio(2, 60).Raw, cfg.BeltSpeed.Raw);
            Sim right = World(Start(), P(1, 1, PlatformKind.LicoriceBelt, 500, 300, 600, dir: 1));
            SimState s = Stand(right, 1, 350);
            Steps(right, ref s, 60);
            Assert.True(s.Grounded);
            Assert.InRange(D(s.X) - 3.5, 1.95, 2.05);
            Sim leftward = World(Start(), P(1, 1, PlatformKind.LicoriceBelt, 500, 300, 600, dir: -1));
            SimState l = Stand(leftward, 1, 650);
            Steps(leftward, ref l, 60);
            Assert.InRange(6.5 - D(l.X), 1.95, 2.05);
            // run against the belt: net movement against the belt direction, stays on the belt
            SimState run = Stand(right, 1, 500);
            Steps(right, ref run, 30, SimInput.Left);
            Assert.True(run.Grounded && D(run.X) < 5.0);
            // a jump from the belt is a plain jump
            SimState j = Stand(right, 1, 500);
            right.Step(ref j, SimInput.Jump);
            Assert.InRange(D(j.Vy + cfg.Gravity), D(cfg.JumpBase) - 0.001, D(cfg.JumpBase) + 0.001);
        }

        // ------------------------------------------------------------------ 4.5 Taffy Stretch

        private static Sim TaffySim(int phase, int period = 150)
        {
            return World(Start(), P(1, 1, PlatformKind.TaffyStretch, 500, 300, 240, period: period, phase: phase, ampHundredths: 140));
        }

        private static int TaffyPhase(bool snaps)
        {
            for (int phase = 0; phase < 270; phase++)
            {
                Sim s = TaffySim(phase);
                if (s.TaffySnaps(in s.Platforms[1]) == snaps) return phase;
            }
            return -1;
        }

        [Fact]
        public void TaffyStretch_BreathesBetweenTheNarrowWidthAndItsOwnStretchOnAnEasedWaveWithItsOwnPeriodAndStretchPerPlatform()
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(150, cfg.TaffyPeriodTicks);
            Assert.Equal(F(240).Raw, TaffySim(0).WidthAt(1, 0).Raw);   // phase 0 starts narrow
            HashSet<int> periods = new HashSet<int>(), stretches = new HashSet<int>();
            for (int phase = 0; phase < 270; phase += 7)
            {
                Sim s = TaffySim(phase);
                int period = s.TaffyPeriodOf(in s.Platforms[1]);
                int pct = s.TaffyStretchPercentOf(in s.Platforms[1]);
                periods.Add(period); stretches.Add(pct);
                Assert.InRange(period, 150 * 70 / 100 - 2, 150 * 130 / 100 + 1);   // 1.75 to 3.25 s
                Assert.Equal(0, period % 2);
                Assert.InRange(pct, 70, 100);
                double minW = 99, maxW = 0, maxStep = 0;
                for (int t = 0; t < period; t++)
                {
                    double w = D(s.WidthAt(1, t));
                    minW = Math.Min(minW, w); maxW = Math.Max(maxW, w);
                    maxStep = Math.Max(maxStep, Math.Abs(D(s.WidthAt(1, t + 1)) - w));
                    Assert.Equal(s.WidthAt(1, t).Raw, s.WidthAt(1, t + period).Raw);   // periodic
                }
                Assert.InRange(minW, 2.39, 2.41);
                Assert.InRange(maxW, 2.4 + 2.8 * pct / 100.0 - 0.01, 2.4 + 2.8 * pct / 100.0 + 0.01);   // reaches its own stretch, never beyond 5.2
                Assert.True(maxStep < 0.09, "eased: the width never jumps (" + maxStep + ")");
            }
            Assert.True(periods.Count >= 8, "every taffy has its own rhythm: " + periods.Count + " distinct periods");
            Assert.True(stretches.Count >= 8, "every taffy has its own stretch: " + stretches.Count);
            // other kinds are never touched by WidthAt
            Sim plain = World(Start(), P(1, 1, PlatformKind.Normal, 500, 300, 300));
            Assert.Equal(F(300).Raw, plain.WidthAt(1, 99).Raw);
        }

        [Fact]
        public void TaffyStretch_ALandingNearTheEdgeWorksWhenWideAndMissesWhenNarrowAndAShrinkingEdgeDropsAStandingPlayer()
        {
            Sim sim = TaffySim(0);
            int period = sim.TaffyPeriodOf(in sim.Platforms[1]);
            int wideTick = period / 2, narrowTick = 0;   // phase 0: narrowest at 0, widest at half a period
            SimState wide = Drop(sim, 1, 700, 100, tick: wideTick);
            StepUntilGrounded(sim, ref wide, 1, 40);
            Assert.True(wide.Grounded && wide.GroundId == 1, "2.0 u from the centre is on the platform when it is wide");
            SimState narrow = Drop(sim, 1, 700, 100, tick: narrowTick);
            StepUntilGrounded(sim, ref narrow, 1, 40);
            Assert.False(narrow.Grounded && narrow.GroundId == 1, "the same spot is off the platform when it is narrow");
            // a player standing 2.0 u from the centre when it is widest is dropped as the edge comes in; the coyote jump still works
            SimState stand = Stand(sim, 1, 700);
            stand.Tick = wideTick;
            bool fell = false;
            for (int t = 0; t < period && !fell; t++) { sim.Step(ref stand, 0); fell = !stand.Grounded; }
            Assert.True(fell);
            Assert.True(stand.Coyote > 0, "coyote time after the edge slid away");
            // standing in the middle is always safe
            SimState mid = Stand(sim, 1, 500);
            Steps(sim, ref mid, 600);
            Assert.True(mid.Grounded && mid.GroundId == 1);
        }

        [Fact]
        public void TaffyStretch_SomeTaffiesSnapShutAMomentAfterALandingToTheNarrowWidthAndEaseBackOut()
        {
            SimConfig cfg = new SimConfig();
            int snappers = 0;
            for (int phase = 0; phase < 270; phase++)
            {
                Sim s = TaffySim(phase);
                if (s.TaffySnaps(in s.Platforms[1])) snappers++;
            }
            Assert.InRange(snappers * 100 / 270, 30, 60);   // occasional, not every taffy
            Sim sn = TaffySim(TaffyPhase(true));
            Sim calm = TaffySim(TaffyPhase(false));
            int[] aux = new int[sn.Platforms.Length];
            for (int i = 0; i < aux.Length; i++) aux[i] = -1;
            // nothing before a landing is recorded
            Assert.Equal(sn.WidthAt(1, 77).Raw, sn.WidthAt(1, 77, aux).Raw);
            int land = 100;
            aux[1] = land;
            for (int t = land; t < land + cfg.TaffySnapDelayMin; t++) Assert.Equal(0, sn.TaffySnapAmount(in sn.Platforms[1], 1, t, aux).Raw);   // never at once
            int closed = -1;
            for (int t = land; t < land + cfg.TaffySnapTotalTicks && closed < 0; t++) if (sn.TaffySnapAmount(in sn.Platforms[1], 1, t, aux) == Fx.One) closed = t;
            Assert.InRange(closed, land + cfg.TaffySnapDelayMin + cfg.TaffySnapInTicks - 1, land + cfg.TaffySnapDelayMin + cfg.TaffySnapDelaySpan + cfg.TaffySnapInTicks);
            for (int t = closed; t < closed + cfg.TaffySnapHoldTicks; t++) Assert.Equal(F(240).Raw, sn.WidthAt(1, t, aux).Raw);   // the narrow width the generator relies on
            double maxStep = 0;
            for (int t = land; t < land + cfg.TaffySnapTotalTicks + 10; t++) maxStep = Math.Max(maxStep, Math.Abs(D(sn.WidthAt(1, t + 1, aux)) - D(sn.WidthAt(1, t, aux))));
            Assert.True(maxStep < 0.36, "the snap closes over " + cfg.TaffySnapInTicks + " ticks, never in one step (" + maxStep + ")");
            int end = land + cfg.TaffySnapTotalTicks;
            Assert.Equal(sn.WidthAt(1, end + 5).Raw, sn.WidthAt(1, end + 5, aux).Raw);   // back to the plain breathing
            // a taffy that does not snap ignores the record
            int[] aux2 = new int[calm.Platforms.Length];
            for (int i = 0; i < aux2.Length; i++) aux2[i] = -1;
            aux2[1] = land;
            for (int t = 0; t < 400; t++) Assert.Equal(calm.WidthAt(1, t).Raw, calm.WidthAt(1, t, aux2).Raw);
        }

        [Fact]
        public void TaffyStretch_ALandingOnASnappingTaffyRecordsItAndDropsAnEdgeStandingPlayerWhileACentredOneStaysAndACalmTaffyNeverSnaps()
        {
            foreach (bool snaps in new[] { true, false })
            {
                int phase = TaffyPhase(snaps);
                Sim sim = TaffySim(phase);
                int period = sim.TaffyPeriodOf(in sim.Platforms[1]);
                int tw = (((period / 2 - 10 - phase) % period) + period) % period;   // a few ticks before the widest pose, so the landing is on a wide taffy
                SimState edge = Drop(sim, 1, 500 + 155, 100, tick: tw);
                StepUntilGrounded(sim, ref edge, 1, 60);
                Assert.True(edge.Grounded && edge.GroundId == 1, "the wide taffy takes the landing 1.55 u from the centre");
                int land = edge.LandTick;
                Assert.Equal(snaps ? land : -1, edge.CrumbleTick[1]);
                int fellAfter = -1;
                for (int t = 1; t <= 70 && fellAfter < 0; t++) { sim.Step(ref edge, 0); if (!edge.Grounded) fellAfter = t; }
                if (snaps) Assert.InRange(fellAfter, 20, 70);   // the snap closed the edge under him (1.45 u narrow limit)
                else Assert.True(fellAfter < 0 || fellAfter >= 35, "a calm taffy only narrows with its breathing: " + fellAfter);   // 2026-12-01: it breathes twice as fast
                // standing in the middle survives every snap
                SimState mid = Drop(sim, 1, 500, 100, tick: tw);
                StepUntilGrounded(sim, ref mid, 1, 60);
                Steps(sim, ref mid, 300);
                Assert.True(mid.Grounded && mid.GroundId == 1 && !mid.Dead);
            }
        }

        [Fact]
        public void TaffyStretch_ManyRandomLandingsAndSnapsNeverEndTheRunOrCountAsDamage()
        {
            Rng rng = new Rng(55);
            for (int i = 0; i < 300; i++)
            {
                Sim sim = TaffySim(rng.Next(270));
                SimState s = Drop(sim, 1, 300 + rng.Next(400), 100 + rng.Next(200), tick: rng.Next(500));
                for (int t = 0; t < 250; t++) sim.Step(ref s, (t % 41 == 0 ? SimInput.Jump : 0) | (rng.Next(4) == 0 ? SimInput.Left : 0) | (rng.Next(4) == 0 ? SimInput.Right : 0));
                Assert.False(s.Dead);
                Assert.Equal(0, s.Hits);
            }
        }

        // ------------------------------------------------------------------ 4.6 Jelly Wobble

        [Fact]
        public void JellyWobble_ShakesAllTheTimeOnASmoothWaveAndCarriesThePlayer()
        {
            // owner 2026-11-30: always shaking, landing or not
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.JellyWobble, 500, 300, 400, ampHundredths: 60));
            Assert.True(PlatformKinds.IsHazardType(PlatformKind.JellyWobble));
            SimState s = Drop(sim, 1, 500, 100);
            StepUntilGrounded(sim, ref s, 1);
            double start = D(s.X) - D(sim.PlatformX(1, s.Tick));
            double max = 0, lastOff = D(sim.PlatformX(1, s.Tick)) - 5.0, vel = 0, maxVel = 0, maxAcc = 0, maxSlide = 0;
            int crossings = 0, side = 0;
            for (int e = 0; e < 340; e++)
            {
                sim.Step(ref s, 0);
                Assert.True(s.Grounded && s.GroundId == 1, "carried, never shaken off at e=" + e);
                double off = D(sim.PlatformX(1, s.Tick, s.CrumbleTick)) - 5.0;
                Assert.Equal(sim.PlatformX(1, s.Tick).Raw, sim.PlatformX(1, s.Tick, s.CrumbleTick).Raw);
                max = Math.Max(max, Math.Abs(off));
                int now = off > 0.001 ? 1 : (off < -0.001 ? -1 : 0);
                if (now != 0 && side != 0 && now != side) crossings++;
                if (now != 0) side = now;
                double v = off - lastOff;
                if (e >= 1) maxAcc = Math.Max(maxAcc, Math.Abs(v - vel));
                maxVel = Math.Max(maxVel, Math.Abs(v));
                vel = v; lastOff = off;
                maxSlide = Math.Max(maxSlide, Math.Abs(D(s.X) - D(sim.PlatformX(1, s.Tick)) - start));
            }
            Assert.InRange(max, 0.44, 0.481);   // Quick Fixes 1: a 4 u cube shakes 80 percent
            Assert.True(maxVel < 0.13, "smooth: " + maxVel);
            Assert.True(maxAcc < 0.05, "smooth: " + maxAcc);
            Assert.InRange(crossings, 18, 22);   // a 34-tick wave for 340 ticks
            Assert.True(maxSlide < 0.12, "he is carried convincingly: " + maxSlide);
            Assert.True(cfg.JellyCarryPercent >= 85);
        }

        [Fact]
        public void JellyWobble_CarriesAnEdgeStandingPlayerAlongSoHeStaysOnAndTheMiddleToo()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.JellyWobble, 500, 300, 400, ampHundredths: 90));
            SimState edge = Drop(sim, 1, 500 + 210, 100);   // inside the landing margin of the 4 u wide cube
            StepUntilGrounded(sim, ref edge, 1);
            Assert.True(edge.Grounded && edge.GroundId == 1);
            for (int t = 0; t < 200; t++) { sim.Step(ref edge, 0); Assert.True(edge.Grounded, "carried with the cube at tick " + t); }
            SimState mid = Drop(sim, 1, 500 + 100, 100);
            StepUntilGrounded(sim, ref mid, 1);
            for (int t = 0; t < 200; t++) { sim.Step(ref mid, 0); Assert.True(mid.Grounded); }
            // the player may jump at once: no cost
            SimState quick = Drop(sim, 1, 500, 100);
            StepUntilGrounded(sim, ref quick, 1);
            sim.Step(ref quick, SimInput.Jump);
            Assert.False(quick.Grounded);
        }

        [Fact]
        public void JellyWobble_ManyRandomLandingsNeverEndTheRunOrCountAsDamage()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.JellyWobble, 500, 300, 400, ampHundredths: 90));
            Rng rng = new Rng(91);
            for (int i = 0; i < 500; i++)
            {
                SimState s = Drop(sim, 1, 250 + rng.Next(500), 100 + rng.Next(200), tick: rng.Next(400));
                for (int t = 0; t < 250; t++) sim.Step(ref s, (t % 37 == 0 ? SimInput.Jump : 0) | (rng.Next(4) == 0 ? SimInput.Left : 0) | (rng.Next(4) == 0 ? SimInput.Right : 0));
                Assert.False(s.Dead);
                Assert.Equal(0, s.Hits);
            }
        }

        // ------------------------------------------------------------------ 4.7 Pinwheel Gust

        [Fact]
        public void PinwheelGust_PushesAirbornePlayersInTheColumnAlongDirAndNoOneElse()
        {
            SimConfig cfg = new SimConfig();
            Assert.True(PlatformKinds.IsHazardType(PlatformKind.PinwheelGust));
            Sim gust = World(Start(), P(1, 1, PlatformKind.PinwheelGust, 500, 300, 300, dir: 1));
            Sim plain = World(Start(), P(1, 1, PlatformKind.Normal, 500, 300, 300));
            // inside the 2.8 u wide, 3.5 u high column
            SimState a = Drop(gust, 1, 500, 340), b = Drop(plain, 1, 500, 340);
            Steps(gust, ref a, 10); Steps(plain, ref b, 10);
            Assert.InRange(D(a.X) - D(b.X), 1.03, 1.13);   // 6.5 u/s for 10 ticks (owner 2026-12-01)
            // mirrored Dir
            Sim gustL = World(Start(), P(1, 1, PlatformKind.PinwheelGust, 500, 300, 300, dir: -1));
            SimState c = Drop(gustL, 1, 500, 340);
            Steps(gustL, ref c, 10);
            Assert.InRange(D(b.X) - D(c.X), 1.03, 1.13);
            // outside the column sideways (more than 1.4 u from the centre) and above 3.5 u: no push
            SimState outSide = Drop(gust, 1, 500 + 150, 340), outPlain = Drop(plain, 1, 500 + 150, 340);
            Steps(gust, ref outSide, 5); Steps(plain, ref outPlain, 5);
            Assert.Equal(outPlain.X.Raw, outSide.X.Raw);
            SimState above = Drop(gust, 1, 550, 380), abovePlain = Drop(plain, 1, 550, 380);
            Steps(gust, ref above, 3); Steps(plain, ref abovePlain, 3);
            Assert.Equal(abovePlain.X.Raw, above.X.Raw);
            // standing on the pinwheel itself is not airborne: no push
            SimState stand = Stand(gust, 1, 500);
            Steps(gust, ref stand, 60);
            Assert.Equal(F(500).Raw, stand.X.Raw);
            // the player can steer against it (air accel 18 u/s2): holding Left for 20 ticks beats the push of 1 u
            SimState steer = Drop(gust, 1, 500, 340), noSteer = Drop(gust, 1, 500, 340);
            Steps(gust, ref steer, 15, SimInput.Left); Steps(gust, ref noSteer, 15);
            Assert.True(D(noSteer.X) - D(steer.X) > 0.3, "steering against the gust works: " + (D(noSteer.X) - D(steer.X)));
        }

        [Fact]
        public void PinwheelGust_ManyRandomLandingsNeverEndTheRunOrCountAsDamage()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.PinwheelGust, 500, 300, 300, dir: 1));
            Rng rng = new Rng(55);
            for (int i = 0; i < 500; i++)
            {
                SimState s = Drop(sim, 1, 250 + rng.Next(500), 100 + rng.Next(300), tick: rng.Next(400));
                for (int t = 0; t < 250; t++) sim.Step(ref s, (t % 41 == 0 ? SimInput.Jump : 0) | (rng.Next(4) == 0 ? SimInput.Left : 0) | (rng.Next(4) == 0 ? SimInput.Right : 0));
                Assert.False(s.Dead);
                Assert.Equal(0, s.Hits);
            }
        }

        // ------------------------------------------------------------------ determinism and the whole kit on a generated level

        // ------------------------------------------------------------------ generator: counts, ramp, rules

        [Fact]
        public void Region4LayoutsAroundAnAirZoneKeepTheNextRowWithinTheNormalReach()
        {
            // doc 30 section 8 item 5: the next platform stays reachable with and without the zone, so the builder never uses a special reach for a vent / pinwheel row
            SimConfig cfg = new SimConfig();
            foreach (LoadedLevel ll in Region(4))
                for (int i = 0; i < 10; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    foreach (Platform p in d.Platforms)
                    {
                        if (p.Kind != PlatformKind.FizzVent && p.Kind != PlatformKind.PinwheelGust) continue;
                        Platform next = FirstOfRow(d, p.Row + 1);
                        if (next.Row != p.Row + 1) continue;
                        Fx gap = next.Y - p.Y;
                        Assert.True(gap <= cfg.NormalGapMax + Fx.FromRatio(1, 100), ll.Id + " row " + p.Row + ": gap above the air zone " + D(gap));
                        Fx edge = Fx.Abs(next.X - p.X) - (next.Width + p.Width) / 2;
                        Assert.True(edge <= cfg.LayoutMaxReachDx(gap, Fx.One) + cfg.PlayerHalfWidth + Fx.One, ll.Id + " row " + p.Row + ": next platform too far from the air zone");
                    }
                }
        }

        // ------------------------------------------------------------------ bot proofs

        // ------------------------------------------------------------------ endless

    }
}
