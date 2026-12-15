using System;
using System.Collections.Generic;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// SimTestKit (TST-3): the small hand-built-world toolbox every simulation test needs, written once. Generic core: fixed-point shorthand (F, D),
    /// a platform builder in hundredths (P, Start), a world (World), a character placed standing on or dropped onto a platform (Stand, Drop, StandAt),
    /// stepping helpers (Steps, StepUntilGrounded), level queries (Region, FirstYOfRow, FirstOfRow, SpineKinds) and one full-state hash (StateHash).
    /// Hooks, so another game can copy the file and change only these: the platform and state types, the loader call in Region, and the predicate that
    /// SpineKinds takes (which kinds count as "special"). Use it with <c>using static FluffyClimbers.Simulation.Tests.SimTestKit;</c>.
    /// </summary>
    public static class SimTestKit
    {
        // ------------------------------------------------------------------ numbers

        /// <summary>A fixed-point value from a ratio; hundredths by default (F(250) = 2.50).</summary>
        public static Fx F(int num, int den = 100) { return Fx.FromRatio(num, den); }

        /// <summary>A fixed-point value as a double, for messages and range asserts only.</summary>
        public static double D(Fx v) { return v.Raw / 65536.0; }

        // ------------------------------------------------------------------ world builder

        /// <summary>One platform; every coordinate in hundredths of a unit (x 500 = 5.00).</summary>
        public static Platform P(int id, int row, PlatformKind kind, int xHundredths, int yHundredths, int wHundredths, int dir = 0, int phase = 0, int period = 0, int ampHundredths = 0)
        {
            Platform p = new Platform();
            p.Id = id; p.Row = row; p.Kind = kind;
            p.X = F(xHundredths); p.Y = F(yHundredths); p.Width = F(wHundredths);
            p.Dir = dir; p.Phase = phase; p.Period = period; p.Amplitude = F(ampHundredths);
            return p;
        }

        /// <summary>The wide ground platform every hand-built world starts with (id 0, row 0, 10 u wide).</summary>
        public static Platform Start() { return P(0, 0, PlatformKind.Normal, 500, 0, 1000); }

        /// <summary>A simulation over exactly these platforms (default config, no level data, not an endless world).</summary>
        public static Sim World(params Platform[] plats) { return new Sim(new SimConfig(), plats, Fx.Zero, false); }

        /// <summary>
        /// A state standing on platform id at the given x and surface height (y). The kill line is killDepth units below the feet.
        /// </summary>
        public static SimState StandAt(Sim sim, int id, Fx x, Fx y, int tick = 0, int killDepth = 10)
        {
            SimState s = sim.NewState();
            Platform p = sim.Platforms[id];
            s.GroundId = id; s.BestGroundId = id; s.Grounded = true; s.Row = p.Row; s.JumpStartRow = p.Row; s.Tick = tick;
            s.X = x; s.Y = y;
            s.MaxY = s.Y; s.KillY = s.Y - Fx.FromInt(killDepth);
            return s;
        }

        /// <summary>A state standing on platform id (at its own x at that tick unless xHundredths is given).</summary>
        public static SimState Stand(Sim sim, int id, int xHundredths = int.MinValue, int tick = 0, int killDepth = 10)
        {
            Fx x = xHundredths == int.MinValue ? sim.PlatformX(id, tick) : F(xHundredths);
            return StandAt(sim, id, x, sim.PlatformY(id, tick), tick, killDepth);
        }

        /// <summary>A falling state heightHundredths above platform id at x (rising Vy = -0.01, so it lands on the next steps).</summary>
        public static SimState Drop(Sim sim, int id, int xHundredths, int heightHundredths = 300, int tick = 0)
        {
            SimState s = sim.NewState();
            s.GroundId = 0; s.Grounded = false; s.Coyote = 0; s.Tick = tick;
            s.X = F(xHundredths); s.Y = sim.PlatformY(id, tick) + F(heightHundredths); s.Vy = -F(1, 100);
            s.MaxY = s.Y; s.KillY = s.Y - Fx.FromInt(10);
            s.JumpStartRow = 0;
            return s;
        }

        public static void Steps(Sim sim, ref SimState s, int n, int input = 0)
        {
            for (int i = 0; i < n; i++) sim.Step(ref s, input);
        }

        public static void StepUntilGrounded(Sim sim, ref SimState s, int id, int maxTicks = 200)
        {
            for (int i = 0; i < maxTicks && !(s.Grounded && s.GroundId == id); i++) sim.Step(ref s, 0);
        }

        // ------------------------------------------------------------------ level queries

        /// <summary>The shipped levels of one region (empty when the content folder is not found).</summary>
        public static List<LoadedLevel> Region(int region)
        {
            string root = ContentLoader.FindRoot();
            return root == null ? new List<LoadedLevel>() : ContentLoader.LoadRegions(root, region, region);
        }

        /// <summary>First platform of a row in a built level (default Platform when the row is empty).</summary>
        public static Platform FirstOfRow(LevelData d, int row)
        {
            foreach (Platform p in d.Platforms) if (p.Row == row) return p;
            return default(Platform);
        }

        /// <summary>Height of the first platform of a row (zero when the row is empty).</summary>
        public static Fx FirstYOfRow(LevelData d, int row)
        {
            foreach (Platform p in d.Platforms) if (p.Row == row) return p.Y;
            return Fx.Zero;
        }

        /// <summary>
        /// Spine kind per row (index = row): the first platform of each row, the kind if isSpecial says so, otherwise Normal. Row mates and gem side platforms come after the spine platform.
        /// </summary>
        public static PlatformKind[] SpineKinds(LevelData d, Func<PlatformKind, bool> isSpecial)
        {
            PlatformKind[] kinds = new PlatformKind[d.Rows + 2];
            bool[] seen = new bool[d.Rows + 2];
            foreach (Platform p in d.Platforms)
            {
                if (p.Row < 1 || p.Row > d.Rows || seen[p.Row]) continue;
                seen[p.Row] = true;
                kinds[p.Row] = isSpecial(p.Kind) ? p.Kind : PlatformKind.Normal;
            }
            return kinds;
        }

        // ------------------------------------------------------------------ determinism

        /// <summary>One hash over every per-region counter of the state plus the common fields; two runs with the same inputs must give the same value.</summary>
        public static long StateHash(SimState s)
        {
            long h = 17;
            unchecked
            {
                h = h * 31 + s.Tick; h = h * 31 + s.X.Raw; h = h * 31 + s.Y.Raw; h = h * 31 + s.Vx.Raw; h = h * 31 + s.Vy.Raw;
                h = h * 31 + s.Row; h = h * 31 + s.Score; h = h * 31 + s.GroundId; h = h * 31 + s.LandTick;
                h = h * 31 + s.ThornKnocks; h = h * 31 + s.TiltDir;
                h = h * 31 + s.SporePops; h = h * 31 + s.SteerLock; h = h * 31 + s.FloatTicks;
                h = h * 31 + s.PufferHops; h = h * 31 + s.JumpLock;
                h = h * 31 + s.GlideTicks;
                h = h * 31 + s.KoiStill; h = h * 31 + s.KoiAir; h = h * 31 + s.Bumps; h = h * 31 + s.Invuln;
                if (s.CrumbleTick != null) foreach (int c in s.CrumbleTick) h = h * 31 + c;
            }
            return h;
        }
    }
}
