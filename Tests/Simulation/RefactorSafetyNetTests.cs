using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// TEMPORARY safety net for the refactor of Planning/REFACTOR-AUDIT.md (SIM-0): pins more than the 125 base layouts, so a refactor that must be
    /// byte-identical can be proven so: attempt-seed layouts, Endless and Time Attack towers, scripted per-tick replays and bot solutions.
    /// File: Content/golden/refactor_safety_net.txt. Regenerate with UPDATE_SAFETY_NET=1 only for an intended change. Delete together with the file
    /// when the refactor is finished.
    /// </summary>
    public class RefactorSafetyNetTests
    {
        private const int AttemptSeeds = 4;
        private const int TowerFloors = 2600;
        private const int ReplayTicks = 1500;

        private static readonly int[] TowerSeeds = { 11, 2026, 90210 };

        [Fact]
        public void EngineOutputMatchesSafetyNet()
        {
            string root = ContentLoader.FindRoot();
            if (root == null) return;
            string golden = Path.Combine(root, "Content", "golden", "refactor_safety_net.txt");

            SimConfig cfg = new SimConfig();
            StringBuilder sb = new StringBuilder();
            List<LoadedLevel> levels = ContentLoader.LoadRegions(root, 1, 5);
            foreach (LoadedLevel ll in levels)
            {
                sb.Append("level ").Append(ll.Id);
                for (int a = 0; a < AttemptSeeds; a++)
                    sb.Append(' ').Append(LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(a))).ComputeHash());
                LevelData data = LevelBuilder.Build(cfg, ll.Spec);
                sb.Append(" replay ").Append(Replay(new Sim(cfg, data, ll.Spec), ll.Spec.Seed));
                BotResult r = new LevelBot(new Sim(cfg, data, ll.Spec), ll.Spec, data, RandomLayoutTests.Budget(ll.Spec)).Solve();
                sb.Append(" bot ").Append(r.Solved ? 1 : 0).Append('/').Append(r.Nodes).Append('/').Append(r.Ticks).Append('/').Append(r.BestRow)
                  .Append('/').Append(r.Score).Append('/').Append(r.Final.X.Raw).Append('/').Append(r.Final.Y.Raw).Append('\n');
            }
            for (int region = 1; region <= 5; region++)
            {
                Fx offset;
                SignatureKind signature;
                ContentLoader.LoadRegionRules(root, region, out offset, out signature);
                foreach (int seed in TowerSeeds)
                    for (int ta = 0; ta < 2; ta++)
                    {
                        LevelSpec spec = EndlessTower.MakeSpec(seed, offset, signature, 400, SimConfig.LevelsPerRegion, ta == 1, ContentLoader.CycleLayouts(region));
                        EndlessTower tower = new EndlessTower(cfg, spec);
                        tower.GenerateTo(TowerFloors);
                        sb.Append("tower r").Append(region).Append(" seed ").Append(seed).Append(ta == 1 ? " timeattack " : " endless ")
                          .Append(tower.Fingerprint).Append(" data ").Append(tower.Data.ComputeHash());
                        LevelData fixedData = EndlessTower.BuildFixed(cfg, spec, 200);
                        sb.Append(" replay ").Append(Replay(new Sim(cfg, fixedData, spec.Difficulty, true, false), seed));
                        BotResult r = new LevelBot(new Sim(cfg, fixedData, spec.Difficulty, true, false), 60, 60000).Solve();
                        sb.Append(" bot ").Append(r.Solved ? 1 : 0).Append('/').Append(r.Nodes).Append('/').Append(r.Ticks).Append('/').Append(r.BestRow).Append('\n');
                    }
            }

            string actual = sb.ToString();
            if (Environment.GetEnvironmentVariable("UPDATE_SAFETY_NET") == "1" || !File.Exists(golden))
            {
                File.WriteAllText(golden, actual);
                return;
            }
            string[] want = File.ReadAllText(golden).Replace("\r\n", "\n").Split('\n');
            string[] got = actual.Split('\n');
            Assert.Equal(want.Length, got.Length);
            List<string> diff = new List<string>();
            for (int i = 0; i < want.Length; i++)
                if (want[i] != got[i]) diff.Add("expected: " + want[i] + "\n  actual: " + got[i]);
            Assert.True(diff.Count == 0, diff.Count + " lines differ; first:\n" + string.Join("\n", diff.GetRange(0, Math.Min(3, diff.Count))));
        }

        /// <summary>Plays a fixed pseudo-random input script, reviving on death, and hashes the whole state every tick.</summary>
        private static long Replay(Sim sim, int seed)
        {
            SimState s = sim.NewState();
            long h = 1469598103934665603L;
            uint x = unchecked((uint)seed * 2654435761u + 12345u);
            int input = 0;
            for (int t = 0; t < ReplayTicks; t++)
            {
                if (t % 12 == 0)
                {
                    x = unchecked(x * 1664525u + 1013904223u);
                    uint pick = (x >> 16) % 8;
                    input = (pick % 3 == 1 ? SimInput.Left : pick % 3 == 2 ? SimInput.Right : 0) | (pick < 6 ? SimInput.Jump : 0);
                }
                sim.Step(ref s, input);
                if (s.Dead) sim.Revive(ref s);
                h = Mix(h, s.X.Raw); h = Mix(h, s.Y.Raw); h = Mix(h, s.GroundId); h = Mix(h, s.Dead ? 1 : 0);
                if (t % 50 == 49) h = MixState(h, s);
            }
            return MixState(h, s);
        }

        private static long MixState(long h, SimState s)
        {
            FieldInfo[] fields = typeof(SimState).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Array.Sort(fields, (a, b) => string.CompareOrdinal(a.Name, b.Name));
            foreach (FieldInfo f in fields) h = MixValue(h, f.GetValue(s));
            return h;
        }

        private static long MixValue(long h, object v)
        {
            if (v == null) return Mix(h, 0);
            if (v is Fx fx) return Mix(h, fx.Raw);
            if (v is bool b) return Mix(h, b ? 1 : 0);
            if (v is Enum) return Mix(h, Convert.ToInt32(v));
            if (v is IConvertible c) return Mix(Mix(h, unchecked((int)c.ToInt64(null))), unchecked((int)(c.ToInt64(null) >> 32)));
            if (v is IEnumerable list)
            {
                foreach (object o in list) h = MixValue(h, o);
                return h;
            }
            foreach (FieldInfo f in v.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)) h = MixValue(h, f.GetValue(v));
            return h;
        }

        private static long Mix(long h, int v)
        {
            unchecked { return (h ^ (uint)v) * 1099511628211L; }
        }
    }
}
