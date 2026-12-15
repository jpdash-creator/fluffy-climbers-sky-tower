using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using static FluffyClimbers.Simulation.Tests.SimTestKit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// EveryPlatformKindTheory (TST-8): the checks that used to cover only some kinds, run for EVERY <see cref="PlatformKind"/> in the enum (one test case per kind, so a new
    /// kind is covered the day it is added): the step allocates nothing, the same inputs give the same states, only the danger line ever ends a run (no kind kills, hazard kinds
    /// leave a standing player alive), and a revive puts the player back safe on the kind. Each kind is built into a small world (ground, the kind, a normal platform above) with the
    /// parameters (width, amplitude, period, phase, direction, path) of a real platform of that kind from the shipped levels, or sensible defaults when no shipped level has one.
    /// Hooks: <see cref="SampleFor"/> (where the sample comes from) and <see cref="WorldFor"/> (the world shape).
    /// </summary>
    [Trait("Category", "EveryPlatformKind")]
    public class EveryPlatformKindTheory
    {
        private static readonly object Gate = new object();
        private static Dictionary<PlatformKind, Platform> samples;

        public static IEnumerable<object[]> AllKinds()
        {
            foreach (PlatformKind k in Enum.GetValues(typeof(PlatformKind))) yield return new object[] { k };
        }

        /// <summary>A real platform of the kind from the shipped levels of regions 1 to 5 (null when no level uses it).</summary>
        public static Platform? SampleFor(PlatformKind k)
        {
            lock (Gate)
            {
                if (samples == null)
                {
                    samples = new Dictionary<PlatformKind, Platform>();
                    SimConfig cfg = new SimConfig();
                    for (int region = 1; region <= 5; region++)
                        foreach (LoadedLevel ll in Region(region))
                        {
                            LevelData d = LevelBuilder.Build(cfg, ll.Spec);
                            foreach (Platform p in d.Platforms)
                                if (p.Row >= 1 && p.Row <= d.Rows && !samples.ContainsKey(p.Kind)) samples[p.Kind] = p;
                        }
                }
                Platform found;
                return samples.TryGetValue(k, out found) ? found : (Platform?)null;
            }
        }

        /// <summary>Ground (id 0), the kind (id 1, row 1, centred, 3 u up) and a normal platform above it (id 2).</summary>
        public static Sim WorldFor(PlatformKind k)
        {
            Platform s = SampleFor(k) ?? new Platform { Width = Fx.FromInt(4), Amplitude = Fx.FromRatio(8, 10), Period = 120, Dir = 1 };
            Platform p = P(1, 1, k, 500, 300, 400);
            p.Width = s.Width; p.Amplitude = s.Amplitude; p.Period = s.Period; p.Phase = s.Phase; p.Dir = s.Dir == 0 ? 1 : s.Dir; p.Mode = s.Mode; p.AmpY = s.AmpY;
            return World(Start(), p, P(2, 2, PlatformKind.Normal, 500, 600, 400));
        }

        private static int RandomInput(Rng rng)
        {
            return rng.Next(20) == 0 ? SimInput.Jump : (rng.Next(2) == 0 ? SimInput.Left : SimInput.Right);
        }

        [Theory]
        [MemberData(nameof(AllKinds))]
        public void TheStepNeverAllocates(PlatformKind k)
        {
            Sim sim = WorldFor(k);
            SimState s = Stand(sim, 1);
            Rng rng = new Rng(9);
            for (int t = 0; t < 500; t++) sim.Step(ref s, RandomInput(rng));   // warm up
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int t = 0; t < 20000; t++)
            {
                if (s.Dead) { sim.Revive(ref s); if (s.Dead) s = Stand(sim, 1); }
                sim.Step(ref s, RandomInput(rng));
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.True(after - before < 1024 * 80, k + " allocated " + (after - before) + " bytes");
        }

        [Theory]
        [MemberData(nameof(AllKinds))]
        public void TheSameInputsGiveTheSameStates(PlatformKind k)
        {
            long[][] hashes = new long[2][];
            for (int run = 0; run < 2; run++)
            {
                Sim sim = WorldFor(k);
                SimState s = Stand(sim, 1);
                Rng rng = new Rng(4242);
                List<long> h = new List<long>();
                for (int t = 0; t < 3000; t++)
                {
                    if (s.Dead) { sim.Revive(ref s); if (s.Dead) s = Stand(sim, 1); }
                    sim.Step(ref s, RandomInput(rng));
                    if (t % 100 == 0) h.Add(StateHash(s));
                }
                hashes[run] = h.ToArray();
            }
            Assert.Equal(hashes[0], hashes[1]);
        }

        [Theory]
        [MemberData(nameof(AllKinds))]
        public void OnlyTheDangerLineEndsARunAndHazardsLeaveAStandingPlayerAlive(PlatformKind k)
        {
            // random play on the kind: whenever the run ends, the player is below the danger line (never a hit), and no hit is ever counted
            for (int seed = 1; seed <= 3; seed++)
            {
                Sim sim = WorldFor(k);
                SimState s = Stand(sim, 1);
                Rng rng = new Rng(100 + seed);
                for (int t = 0; t < 3000; t++)
                {
                    sim.Step(ref s, RandomInput(rng));
                    Assert.Equal(0, s.Hits);
                    if (s.Dead)
                    {
                        Assert.True(s.Y < s.KillY, k + " ended the run above the danger line at tick " + t + " (y " + D(s.Y).ToString("F2") + ", kill " + D(s.KillY).ToString("F2") + ")");
                        sim.Revive(ref s);
                    }
                }
            }
            if (PlatformKinds.IsHazardType(k))
            {
                // standing still for 20 seconds beside the middle never kills (CUX-7: hazards never kill)
                Sim sim = WorldFor(k);
                SimState s = Stand(sim, 1, 500 + 110);
                for (int t = 0; t < 1200 && !s.Dead; t++) sim.Step(ref s, 0);
                Assert.False(s.Dead, k + " ended the run of a player standing still");
            }
        }

        [Theory]
        [MemberData(nameof(AllKinds))]
        public void ARevivedPlayerStandsSafeOnTheKind(PlatformKind k)
        {
            Sim sim = WorldFor(k);
            SimState s = Stand(sim, 1);
            // the player fell off after landing here: dead below the danger line, the kind is the best ground
            s.Dead = true; s.Grounded = false; s.Y = s.KillY - Fx.One; s.BestGroundId = 1;
            sim.Revive(ref s);
            Assert.False(s.Dead);
            Assert.True(s.Grounded, k + ": the revived player is not standing");
            Assert.True(s.Invuln > 0, k + ": no revive grace");
            Assert.True(s.Y > s.KillY, k + ": revived below the danger line");
            Platform ground = sim.Platforms[s.GroundId];
            Assert.True(s.X >= ground.X - ground.Width / 2 - ground.Amplitude && s.X <= ground.X + ground.Width / 2 + ground.Amplitude, k + ": revived beside its platform");
            for (int t = 0; t < 30; t++)
            {
                sim.Step(ref s, 0);
                Assert.False(s.Dead, k + ": dead " + t + " ticks after the revive");
            }
        }
    }
}
