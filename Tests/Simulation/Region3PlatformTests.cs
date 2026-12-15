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
    /// Doc 30 section 4 (owner list 31): the seven region 3 (Sunny Beach) special platforms: Surf Boost Wave, Sandcastle Step, Clam Shell Pad,
    /// Sinking Raft, Turtle Shuttle, Kelp Tangle, Pufferfish Pad. Behaviour tests use small hand-built worlds; generator tests use the shipped
    /// region 3 levels with random attempt seeds. The region 2 counterpart is Region2PlatformTests.
    /// </summary>
    [Trait("Category", "Region3Platforms")]
    public class Region3PlatformTests
    {
        private readonly ITestOutputHelper output;
        public Region3PlatformTests(ITestOutputHelper output) { this.output = output; }

        // ------------------------------------------------------------------ helpers

        /// <summary>Region 3 quirk (data of this file): a sandcastle is stood on at its sand surface under the player, not at its base height.</summary>
        private static SimState Stand(Sim sim, int id, int xHundredths = int.MinValue)
        {
            Platform p = sim.Platforms[id];
            Fx x = xHundredths == int.MinValue ? sim.PlatformX(id, 0) : F(xHundredths);
            return StandAt(sim, id, x, p.Kind == PlatformKind.SandcastleStep ? Sim.SandSurfaceY(p, x) : sim.PlatformY(id, 0));
        }

        // ------------------------------------------------------------------ 3.1 Surf Boost Wave

        [Fact]
        public void SurfBoostWave_Pushes35UnitsPerSecondSquaredAlongDirAndRunningAgainstItOnlySlowsTheDrift()
        {
            // owner 2026-12-02: the wave stands still and pushes half as hard
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromRatio(35, 3600).Raw, cfg.SurfAccel.Raw);
            Sim sim = World(Start(), P(1, 1, PlatformKind.SurfBoostWave, 500, 300, 600, dir: 1));
            SimState s = Stand(sim, 1, 250);
            sim.Step(ref s, 0);
            Assert.InRange(D(s.Vx), 0.001, 0.02);
            SimState run = Stand(sim, 1, 250);
            int ticks = 0;
            while (run.Vx < cfg.MaxSpeed && ticks < 30) { sim.Step(ref run, SimInput.Right); ticks++; }
            Assert.InRange(ticks, 3, 10);
            Assert.Equal(cfg.MaxSpeed.Raw, run.Vx.Raw);
            // against it: still carried along Dir, but clearly slower than doing nothing; a jump is always the way out
            SimState idle = Stand(sim, 1, 250), against = Stand(sim, 1, 250);
            Steps(sim, ref idle, 20);
            Steps(sim, ref against, 20, SimInput.Left);
            Assert.True(against.Grounded);
            Assert.True(against.X < idle.X, D(against.X) + " vs " + D(idle.X));
            sim.Step(ref against, SimInput.Jump);
            Assert.False(against.Grounded);
        }

        [Fact]
        public void SurfBoostWave_AFullSpeedJumpIs6Point44HighAndDirMirrorsTheBoost()
        {
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.SurfBoostWave, 800, 300, 400, dir: -1));
            SimState s = Stand(sim, 1, 900);
            Steps(sim, ref s, 20, SimInput.Left);
            Assert.Equal((-cfg.MaxSpeed).Raw, s.Vx.Raw);
            sim.Step(ref s, SimInput.Jump | SimInput.Left);
            double v0 = D(s.Vy + cfg.Gravity);
            double peak = v0 * v0 / (2 * D(cfg.Gravity));
            Assert.InRange(peak, 6.3, 6.5);
        }

        // ------------------------------------------------------------------ 3.2 Sandcastle Step

        [Fact]
        public void SandcastleStep_WalkingIntoTheRaisedHalfStepsUpAndWalkingBackSlidesDownWhileStayingGrounded()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.SandcastleStep, 500, 300, 600, dir: 1, ampHundredths: 16));
            SimState s = Stand(sim, 1, 350);
            Assert.Equal(F(300).Raw, s.Y.Raw);
            for (int i = 0; i < 120 && D(s.X) <= 5.05; i++) sim.Step(ref s, SimInput.Right);
            Assert.True(s.Grounded && s.GroundId == 1);
            Assert.Equal(F(316).Raw, s.Y.Raw);   // stepped up the 0.16 riser
            Steps(sim, ref s, 36, SimInput.Left);
            Assert.True(s.Grounded && s.GroundId == 1);
            Assert.Equal(F(300).Raw, s.Y.Raw);   // back on the low half, never airborne
            Assert.Equal(0, s.Combo);
            // the mirror (Dir = -1) has the LEFT half raised
            Sim mirror = World(Start(), P(1, 1, PlatformKind.SandcastleStep, 500, 300, 600, dir: -1, ampHundredths: 16));
            SimState m = Drop(mirror, 1, 350, 200);
            StepUntilGrounded(mirror, ref m, 1);
            Assert.Equal(F(316).Raw, m.Y.Raw);
            SimState n = Drop(mirror, 1, 650, 200);
            StepUntilGrounded(mirror, ref n, 1);
            Assert.Equal(F(300).Raw, n.Y.Raw);
        }

        [Fact]
        public void SandcastleStep_AFallingPlayerLandsOnTheSurfaceUnderItsXAndNeverFallsThroughTheBlock()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.SandcastleStep, 500, 300, 400, dir: 1, ampHundredths: 16));
            SimState hi = Drop(sim, 1, 650, 300);
            StepUntilGrounded(sim, ref hi, 1);
            Assert.True(hi.Grounded);
            Assert.Equal(F(316).Raw, hi.Y.Raw);
            SimState lo = Drop(sim, 1, 350, 300);
            StepUntilGrounded(sim, ref lo, 1);
            Assert.Equal(F(300).Raw, lo.Y.Raw);
            // drifting from the low half into the raised half below its top: lands on the low surface instead of falling through
            for (int vx = 5; vx <= 12; vx++)
            {
                SimState d = Drop(sim, 1, 460, 50);
                d.Vx = F(vx, 100);
                StepUntilGrounded(sim, ref d, 1);
                Assert.True(d.Grounded && d.GroundId == 1, "vx " + vx);
                Assert.InRange(D(d.Y), 2.99, 3.17);
            }
            // jumping off the raised half works as from any platform
            sim.Step(ref hi, SimInput.Jump);
            Assert.False(hi.Grounded);
        }

        // ------------------------------------------------------------------ 3.3 Clam Shell Pad

        [Fact]
        public void ClamShellPad_Opens72TicksEvery144AndAnOpenLandingLaunches1Point4Times()
        {
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.ClamShellPad, 500, 300, 400, phase: 10));
            for (int t = 0; t < 288; t++) Assert.Equal((t + 10) % 144 < 72, sim.ClamOpen(1, t));
            Assert.True(PlatformKinds.IsLaunch(PlatformKind.ClamShellPad) && PlatformKinds.IsBouncePad(PlatformKind.ClamShellPad));
            // landing while open (ticks 0..61 are open for phase 10)
            SimState open = Drop(sim, 1, 500, 100, tick: 5);
            for (int i = 0; i < 60 && open.Row == 0; i++) sim.Step(ref open, 0);
            Assert.False(open.Grounded, "launched");
            Assert.Equal(1, open.Row);
            Assert.InRange(D(open.Vy), D(cfg.JumpBase * cfg.ClamLaunch) - 0.002, D(cfg.JumpBase * cfg.ClamLaunch) + 0.002);
            // landing while shut (ticks 62..133 are shut)
            SimState shut = Drop(sim, 1, 500, 100, tick: 70);
            StepUntilGrounded(sim, ref shut, 1, 60);
            Assert.True(shut.Grounded && shut.GroundId == 1, "a shut shell is a plain platform");
            Assert.Equal(0, shut.Vy.Raw);
        }

        // ------------------------------------------------------------------ 3.4 Sinking Raft

        [Fact]
        public void SinkingRaft_Sinks1UnitIn90TicksAndSpringsBackAt2UnitsPerSecondOnceEmpty()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.SinkingRaft, 500, 300, 400));
            SimState s = Drop(sim, 1, 500, 100);
            StepUntilGrounded(sim, ref s, 1);
            Steps(sim, ref s, 45);
            Assert.InRange(3.0 - D(s.Y), 0.49, 0.51);   // half way after 45 ticks
            Steps(sim, ref s, 60);
            Assert.True(s.Grounded);
            Assert.InRange(3.0 - D(s.Y), 0.999, 1.001); // fully sunk, stays there
            Assert.Equal(sim.RaftSink(1, s.Tick, s.CrumbleTick).Raw, (F(300) - s.Y).Raw);
            // jump off at the bottom: the raft comes back at 2 u/s (1 u in 30 ticks)
            sim.Step(ref s, SimInput.Jump);
            Assert.False(s.Grounded);
            Steps(sim, ref s, 15);
            Assert.InRange(3.0 - D(sim.PlatformY(1, s.Tick, s.CrumbleTick)), 0.45, 0.55);
            Steps(sim, ref s, 20);
            Assert.Equal(F(300).Raw, sim.PlatformY(1, s.Tick, s.CrumbleTick).Raw);
        }

        [Fact]
        public void SinkingRaft_AFallingPlayerLandsOnTheSunkSurfaceTheSinkContinuesAndARevivePutsThePlayerOnIt()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.SinkingRaft, 500, 300, 400));
            SimState s = Drop(sim, 1, 500, 100);
            StepUntilGrounded(sim, ref s, 1);
            Steps(sim, ref s, 60);
            sim.Step(ref s, SimInput.Jump);
            Steps(sim, ref s, 8);   // mid-air, the raft springs back (about 0.27 u)
            double lowBefore = D(sim.PlatformY(1, s.Tick, s.CrumbleTick));
            s.Vy = -F(1, 100); s.Y = sim.PlatformY(1, s.Tick, s.CrumbleTick) + F(30); s.X = F(500);
            StepUntilGrounded(sim, ref s, 1);
            Assert.True(s.Grounded);
            Assert.True(D(s.Y) < 3.0 && D(s.Y) > 3.0 - 1.01);
            double y0 = D(s.Y);
            Steps(sim, ref s, 30);
            Assert.True(D(s.Y) < y0, "the sink continues from the level it has now (was " + lowBefore.ToString("F2") + ")");
            // revive
            SimState dead = s;
            dead.Dead = true; dead.BestGroundId = 1;
            sim.Revive(ref dead);
            Assert.True(dead.Grounded && dead.GroundId == 1);
            Assert.InRange(D(dead.Y) - D(sim.PlatformY(1, dead.Tick, dead.CrumbleTick)), -0.001, 0.001);
        }

        // ------------------------------------------------------------------ 3.5 Turtle Shuttle

        [Fact]
        public void TurtleShuttle_PausesBrieflyAndGlidesFromEndToEnd()
        {
            // owner 2026-11-30: the whole free row with short pauses
            Sim sim = World(Start(), P(1, 1, PlatformKind.TurtleShuttle, 500, 300, 400, period: 264, ampHundredths: 120));
            int pause = sim.Cfg.TurtlePauseTicks, glide = (264 - 2 * pause) / 2;
            Assert.Equal(18, pause);
            double L = 5.0 - 1.2, R = 5.0 + 1.2;
            for (int t = 0; t < pause; t++) Assert.InRange(D(sim.PlatformX(1, t)), L - 0.003, L + 0.003);
            Assert.True(D(sim.PlatformX(1, pause + glide / 2)) > L + 0.5 && D(sim.PlatformX(1, pause + glide / 2)) < R - 0.5);
            for (int t = pause + glide; t < 2 * pause + glide; t++) Assert.InRange(D(sim.PlatformX(1, t)), R - 0.003, R + 0.003);
            Assert.InRange(D(sim.PlatformX(1, 263)), L - 0.003, L + 0.02);
            Assert.Equal(sim.PlatformX(1, 7).Raw, sim.PlatformX(1, 7 + 264).Raw);
            double maxStep = 0;
            for (int t = pause; t < pause + glide; t++) maxStep = Math.Max(maxStep, D(sim.PlatformX(1, t + 1)) - D(sim.PlatformX(1, t)));
            Assert.InRange(maxStep, 0.02, 0.035);   // a smoothstep: peak 1.5 x the mean speed
            SimState s = Stand(sim, 1, 440);
            s.Tick = pause;
            double x0 = D(s.X);
            Steps(sim, ref s, glide);
            Assert.True(s.Grounded);
            Assert.InRange(D(s.X) - x0, 2.37, 2.43);
        }

        // ------------------------------------------------------------------ 3.6 Kelp Tangle

        [Fact]
        public void KelpTangle_NoJumpFor36TicksAfterLandingThePressIsKeptAndFiresWhenTheLockEnds()
        {
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.KelpTangle, 500, 300, 600));
            SimState s = Drop(sim, 1, 500, 100);
            StepUntilGrounded(sim, ref s, 1);
            Assert.True(s.Grounded && s.JumpLock > 0);
            int landedAt = s.Tick;
            sim.Step(ref s, SimInput.Jump);   // a single tap right after the landing
            int n = 1;
            while (s.Grounded && n < 80) { sim.Step(ref s, 0); n++; }
            Assert.False(s.Grounded, "the kept press fired");
            int sinceLanding = s.Tick - landedAt;
            Assert.InRange(sinceLanding, cfg.KelpLockTicks - 2, cfg.KelpLockTicks + 1);
            Assert.Equal(0, s.JumpLock);
            // after the lock a tap jumps at once; the lock is cleared by the next landing and re-armed by landing on kelp again
            SimState later = Drop(sim, 1, 500, 100);
            StepUntilGrounded(sim, ref later, 1);
            Steps(sim, ref later, 40);
            sim.Step(ref later, SimInput.Jump);
            Assert.False(later.Grounded);
            // pressing during the lock never loses the input: tap on the last lock tick
            SimState late = Drop(sim, 1, 500, 100);
            StepUntilGrounded(sim, ref late, 1);
            Steps(sim, ref late, cfg.KelpLockTicks - 3);
            sim.Step(ref late, SimInput.Jump);
            Steps(sim, ref late, 4);
            Assert.False(late.Grounded);
            Assert.False(late.Dead);
        }

        // ------------------------------------------------------------------ 3.7 Pufferfish Pad

        [Fact]
        public void PufferfishPad_CalmSwellingPuffedOnATwoSecondCycle()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.PufferfishPad, 500, 300, 400, phase: 20));
            for (int t = 0; t < 360; t++)
            {
                int c = (t + 20) % 120;
                Assert.Equal(c >= 78 ? 2 : (c >= 48 ? 1 : 0), sim.PufferPhase(1, t));
            }
        }

        [Fact]
        public void PufferfishPad_LandingWhilePuffedHopsThePlayerAwayWithoutCountingALandingOrAHit()
        {
            SimConfig cfg = new SimConfig();
            Sim sim = World(Start(), P(1, 1, PlatformKind.PufferfishPad, 500, 300, 400, phase: 0));
            // land right of the centre while puffed (ticks 78..119)
            SimState s = Drop(sim, 1, 560, 60, tick: 85);
            for (int i = 0; i < 40 && s.Y > F(300) + F(5, 100); i++) sim.Step(ref s, 0);
            Steps(sim, ref s, 3);
            Assert.False(s.Grounded);
            Assert.Equal(1, s.PufferHops);
            Assert.Equal(0, s.Row);                 // no landing counted
            Assert.Equal(0, s.Score);
            Assert.Equal(0, s.Hits);
            Assert.False(s.Dead);
            Assert.Equal(cfg.PufferHopVx.Raw, s.Vx.Raw);   // away from the centre = to the right
            // a landing in the calm phase is a plain landing
            SimState calm = Drop(sim, 1, 440, 60, tick: 10);
            StepUntilGrounded(sim, ref calm, 1, 60);
            Assert.True(calm.Grounded && calm.GroundId == 1);
            Assert.Equal(1, calm.Row);
            // standing while it puffs hops (and away to the left from the left half)
            for (int i = 0; i < 100 && calm.PufferHops == 0; i++) sim.Step(ref calm, 0);
            Assert.Equal(1, calm.PufferHops);
            Assert.True(calm.Vx < Fx.Zero);
        }

        [Fact]
        public void PufferfishPad_ManyRandomLandingsNeverEndTheRunOrCountAsDamage()
        {
            Sim sim = World(Start(), P(1, 1, PlatformKind.PufferfishPad, 500, 300, 500, phase: 33));
            Rng rng = new Rng(77);
            for (int i = 0; i < 500; i++)
            {
                SimState s = Drop(sim, 1, 250 + rng.Next(500), 100 + rng.Next(200), tick: rng.Next(400));
                for (int t = 0; t < 250; t++) sim.Step(ref s, (t % 41 == 0 ? SimInput.Jump : 0) | (rng.Next(4) == 0 ? SimInput.Left : 0) | (rng.Next(4) == 0 ? SimInput.Right : 0));
                Assert.False(s.Dead);
                Assert.Equal(0, s.Hits);
            }
        }

        // ------------------------------------------------------------------ determinism and the whole kit on a generated level

        // ------------------------------------------------------------------ generator: counts, ramp, rules

        // ------------------------------------------------------------------ bot proofs

        // ------------------------------------------------------------------ endless

    }
}
