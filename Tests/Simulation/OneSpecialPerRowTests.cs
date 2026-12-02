using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>Owner 2026-12-02 (Final Bug 6): a row holds at most ONE special platform (a Clover Swap pair counts as one, and no other platform shares its row).</summary>
    public class OneSpecialPerRowTests
    {
        private static void Check(LevelData d, string where, List<string> bad)
        {
            int i = 0;
            while (i < d.Platforms.Length)
            {
                int row = d.Platforms[i].Row, special = 0, clovers = 0, n = 0;
                for (; i < d.Platforms.Length && d.Platforms[i].Row == row; i++, n++)
                {
                    PlatformKind k = d.Platforms[i].Kind;
                    if (k == PlatformKind.CloverSwap) clovers++;
                    else if (k != PlatformKind.Normal) special++;
                }
                if (clovers > 0 && (clovers > 2 || n != clovers)) lock (bad) bad.Add(where + " row " + row + ": clover row with " + n + " platforms");
                if (special + (clovers > 0 ? 1 : 0) > 1) lock (bad) bad.Add(where + " row " + row + ": two specials");
            }
        }

        [Fact]
        public void NoRowOfAnyLevelHoldsTwoSpecials()
        {
            SimConfig cfg = new SimConfig();
            var bad = new List<string>();
            Parallel.ForEach(ContentLoader.LoadRegions(ContentLoader.FindRoot(), 1, 5), ll =>
            {
                for (int i = 0; i <= 60; i++)
                {
                    LevelSpec s = i == 0 || ll.Spec.GhostRowAtTick != null ? ll.Spec : ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i));
                    Check(LevelBuilder.Build(cfg, s), ll.Id + " seed " + i, bad);
                }
            });
            Assert.True(bad.Count == 0, bad.Count + " rows, first: " + (bad.Count > 0 ? bad[0] : ""));
        }

        [Fact]
        public void NoRowOfEndlessOrTimeAttackHoldsTwoSpecials()
        {
            SimConfig cfg = new SimConfig();
            string root = ContentLoader.FindRoot();
            var bad = new List<string>();
            Parallel.For(1, 6, region =>
            {
                Fx offset;
                SignatureKind sig;
                ContentLoader.LoadRegionRules(root, region, out offset, out sig);
                foreach (bool timeAttack in new[] { false, true })
                    for (int seed = 0; seed < 6; seed++)
                    {
                        LevelSpec spec = EndlessTower.MakeSpec(911 * (seed + 1) + region, offset, sig, 400, SimConfig.LevelsPerRegion, timeAttack, ContentLoader.CycleLayouts(region));
                        Check(EndlessTower.BuildFixed(cfg, spec, 3600), "region " + region + (timeAttack ? " time attack" : "") + " seed " + seed, bad);
                    }
            });
            Assert.True(bad.Count == 0, bad.Count + " rows, first: " + (bad.Count > 0 ? bad[0] : ""));
        }

        [Fact]
        public void TowersWithoutLayoutsAndTheRandomGeneratorFollowTheRuleToo()
        {
            SimConfig cfg = new SimConfig();
            var bad = new List<string>();
            foreach (SignatureKind sig in new[] { SignatureKind.None, SignatureKind.DriftingPlatforms, SignatureKind.SwingingGongs })
                for (int seed = 1; seed <= 4; seed++)
                {
                    Check(EndlessTower.BuildFixed(cfg, EndlessTower.MakeSpec(seed, Fx.Zero, sig, 400), 2000), "tower " + sig + " " + seed, bad);
                    var gp = new GeneratorParams { Seed = seed, Endless = true, Rows = 600, Specials = new[] { PlatformKind.Moving, PlatformKind.Vanishing } };
                    var d = new LevelData { Platforms = LevelGenerator.Generate(cfg, gp) };
                    Check(d, "generator " + seed, bad);
                }
            Assert.True(bad.Count == 0, bad.Count + " rows, first: " + (bad.Count > 0 ? bad[0] : ""));
        }
    }
}
