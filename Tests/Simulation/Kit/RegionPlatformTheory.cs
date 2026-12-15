using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using static FluffyClimbers.Simulation.Tests.SimTestKit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// RegionPlatformTheory (TST-2): the checks every region must pass, written once and run for every <see cref="RegionQuirks"/> row (one test case per region):
    /// determinism and zero allocation of the step on a generated level, the kind set, the no-wall rule, other regions untouched, the special share against the level table,
    /// the same special-row count for every attempt seed, the placement rules (adjacency, tutorial, zone rows, per-kind hooks), the kind mix, the bot on the base layouts and on
    /// random layouts, and the endless tower (ramp, rules, prefix stability, seeds, bot). Hooks: the data row (RegionQuirks) and nothing else. A new region = a new row.
    /// </summary>
    [Trait("Category", "RegionTheory")]
    public class RegionPlatformTheory
    {
        private readonly ITestOutputHelper output;
        public RegionPlatformTheory(ITestOutputHelper output) { this.output = output; }

        public static IEnumerable<object[]> Rows() { return RegionQuirkRows.Rows(); }

        // ------------------------------------------------------------------ determinism and the whole kit on a generated level

        [Theory]
        [MemberData(nameof(Rows))]
        public void TheKitIsDeterministic_SameLevelSameInputsSameState(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            foreach (LoadedLevel ll in q.Levels().Where(l => l.Spec.LevelIndex >= 3))
            {
                LevelSpec spec = ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(3));
                LevelData a = LevelBuilder.Build(cfg, spec), b = LevelBuilder.Build(cfg, spec);
                Assert.Equal(a.ComputeHash(), b.ComputeHash());
                long[] hs = new long[2];
                for (int run = 0; run < 2; run++)
                {
                    Sim sim = new Sim(cfg, run == 0 ? a : b, spec);
                    SimState s = sim.NewState();
                    Rng rng = new Rng(4242);
                    for (int t = 0; t < 3000 && !s.Dead; t++)
                    {
                        int input = 0;
                        int r = rng.Next(10);
                        if (r < 3) input |= SimInput.Left; else if (r < 6) input |= SimInput.Right;
                        if (rng.Next(25) == 0) input |= SimInput.Jump;
                        sim.Step(ref s, input);
                    }
                    hs[run] = StateHash(s);
                }
                Assert.Equal(hs[0], hs[1]);
            }
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void TheKitNeverAllocatesPerStep(RegionQuirks q)
        {
            // Step must stay allocation free with every kind of the region in play (CUX-1): measure managed allocations over 20000 steps on a level full of them.
            SimConfig cfg = new SimConfig();
            LoadedLevel ll = q.Levels().First(l => l.Spec.LevelIndex == q.AllocationLevel);
            LevelSpec spec = ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(5));
            LevelData d = LevelBuilder.Build(cfg, spec);
            if (q.AllocationMustContain != null) Assert.Contains(d.Platforms, p => q.AllocationMustContain(p.Kind));
            Sim sim = new Sim(cfg, d, spec);
            SimState s = sim.NewState();
            Rng rng = new Rng(9);
            for (int t = 0; t < 500; t++) sim.Step(ref s, rng.Next(3) == 0 ? SimInput.Jump : (rng.Next(2) == 0 ? SimInput.Left : SimInput.Right));   // warm up
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int t = 0; t < 20000; t++)
            {
                if (s.Dead) sim.Revive(ref s);
                sim.Step(ref s, rng.Next(20) == 0 ? SimInput.Jump : (rng.Next(2) == 0 ? SimInput.Left : SimInput.Right));
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.True(after - before < 1024 * 80, "allocated " + (after - before) + " bytes ");
        }

        // ------------------------------------------------------------------ the set, the no-wall rule, the other regions

        [Theory]
        [MemberData(nameof(Rows))]
        public void TheRegionKindSetOptionsAndEnumValuesAreAsPlanned(RegionQuirks q)
        {
            if (q.SetChecks == null) return;   // region 1: its set is pinned by Region1NewPlatformTests and Region1bPlatformTests
            q.SetChecks(q);
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void TheNoWallLevelNeverOffersTheKindThatBreaksIt(RegionQuirks q)
        {
            if (q.NoWallChecks == null) return;   // only regions with a wall-pushing kind have one (region 3 surf wave, region 4 pinwheel)
            q.NoWallChecks(q);
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void OtherRegionsGetNoPlatformsOfThisRegionAndThisRegionGetsNoPlatformsOfTheEarlierOnes(RegionQuirks q)
        {
            q.OtherRegionChecks(q);
        }

        // ------------------------------------------------------------------ generator: counts, ramp, rules

        /// <summary>Main-path special share of a level: the table's share (all platforms), plus the eight extra rows percent the planner takes from 60 percent up (one special per row, 2026-12-02).</summary>
        private static double LayoutMean(LoadedLevel ll) { int s = ll.Spec.Layout.SpecialPercent; return s >= 60 ? s + 8 : s; }

        [Theory]
        [MemberData(nameof(Rows))]
        public void SpecialShareFollowsTheLevelTableAndLevel1HasNoHazardTypes(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            List<LoadedLevel> levels = q.Levels();
            Assert.Equal(25, levels.Count);
            foreach (LoadedLevel ll in levels)
            {
                int idx = ll.Spec.LevelIndex;
                double sum = 0;
                for (int i = 0; i < 10; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    PlatformKind[] kinds = q.SpineOf(d);
                    int special = 0;
                    for (int r = 1; r <= d.Rows; r++)
                    {
                        if (kinds[r] == PlatformKind.Normal) continue;
                        special++;
                        if (idx == 1) Assert.False(PlatformKinds.IsHazardType(kinds[r]), "the tutorial has no hazard-type platforms");
                    }
                    sum += special * 100.0 / d.Rows;
                }
                double mean = LayoutMean(ll);   // owner 2026-12-01: the share of the level table
                double got = sum / 10;
                output.WriteLine("level " + idx + ": " + got.ToString("F1") + " percent of the rows (table " + mean + ")");
                Assert.InRange(got, mean - 5, mean + 5);
            }
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void EveryAttemptSeedOfALevelHasTheSameNumberOfSpecialRows(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            foreach (LoadedLevel ll in q.Levels())
            {
                HashSet<int> counts = new HashSet<int>();
                for (int i = 0; i < 20; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    counts.Add(q.SpineOf(d).Count(k => k != PlatformKind.Normal));
                }
                Assert.True(counts.Count == 1, ll.Id + " special row counts differ between seeds: " + string.Join(",", counts));
            }
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void PlacementRulesHoldOnEveryRandomLayout(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            List<string> bad = new List<string>();
            Dictionary<PlatformKind, int> seen = new Dictionary<PlatformKind, int>();
            foreach (LoadedLevel ll in q.Levels().Where(l => l.Spec.LevelIndex >= q.PlacementMinLevel))
            {
                int idx = ll.Spec.LevelIndex;
                for (int i = 0; i < 20; i++)
                {
                    LevelSpec spec = ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i));
                    LevelData d = LevelBuilder.Build(cfg, spec);
                    PlatformKind[] kinds = q.SpineOf(d);
                    PlacementCtx ctx = new PlacementCtx { Level = ll, Seed = i, Spec = spec, Data = d, Cfg = cfg, Spine = kinds };
                    int lastHazard = -100;
                    for (int r = 1; r <= d.Rows; r++)
                    {
                        PlatformKind k = kinds[r];
                        if (k == PlatformKind.Normal) continue;
                        seen[k] = (seen.ContainsKey(k) ? seen[k] : 0) + 1;
                        string tag = ll.Id + " seed " + i + " row " + r + " " + k;
                        PlatformKind below = r > 1 ? kinds[r - 1] : PlatformKind.Normal;
                        bool zone = r > d.Rows - 3 || (d.HiddenGemRow > 0 && Math.Abs(r - d.HiddenGemRow) <= 2);
                        if (idx == 1 && PlatformKinds.IsHazardType(k)) bad.Add(tag + ": hazard type in level 1");
                        if (PlatformKinds.IsHazardType(k))
                        {
                            if (PlatformKinds.IsHazardType(below)) bad.Add(tag + ": two hazard types in adjacent rows");
                            if (PlatformKinds.IsLaunch(below)) bad.Add(tag + ": hazard right after a launcher");
                            if (q.DemandingRules && PlatformKinds.IsDemanding(below)) bad.Add(tag + ": hazard right after a demanding kind");
                            if (idx <= 6 && r - lastHazard < 6) bad.Add(tag + ": hazards " + (r - lastHazard) + " rows apart before level 7");
                            lastHazard = r;
                        }
                        if (q.DemandingRules && PlatformKinds.IsDemanding(k))
                        {
                            if (PlatformKinds.IsDemanding(below) || PlatformKinds.IsHazardType(below) || PlatformKinds.IsLaunch(below)) bad.Add(tag + ": demanding kind next to a demanding kind, hazard or launcher");
                        }
                        if (PlatformKinds.IsLaunch(k) && PlatformKinds.IsLaunch(below)) bad.Add(tag + ": launcher after a launcher");
                        bool inZone = PlatformKinds.IsLaunch(k) || PlatformKinds.IsHazardType(k) || (q.DemandingRules && PlatformKinds.IsDemanding(k)) || (q.ZoneBansVanishing && k == PlatformKind.Vanishing);
                        if (zone && inZone) bad.Add(tag + ": launcher, hazard, demanding or vanishing kind in the last 3 rows / around the hidden gem");
                        if (q.RowRule != null) { ctx.Row = r; ctx.Kind = k; ctx.Below = below; ctx.Tag = tag; q.RowRule(ctx, bad); }
                    }
                    if (q.PlatformRule != null)
                        foreach (Platform p in d.Platforms)
                        {
                            if (p.Row < 1 || p.Row > d.Rows) continue;
                            ctx.Platform = p;
                            q.PlatformRule(ctx, bad);
                        }
                    if (q.LayoutRule != null) q.LayoutRule(ctx, bad);
                }
            }
            foreach (string s in bad.Take(30)) output.WriteLine(s);
            foreach (KeyValuePair<PlatformKind, int> kv in seen.OrderBy(k => (int)k.Key)) output.WriteLine(kv.Key + ": " + kv.Value);
            Assert.True(bad.Count == 0, bad.Count + " rule violations, first: " + (bad.Count > 0 ? bad[0] : ""));
            foreach (PlatformKind k in RegionPlatformSets.For(q.Signature)) Assert.True(seen.ContainsKey(k), k + " never placed");
            foreach (PlatformKind k in q.MustBePlaced) Assert.True(seen.ContainsKey(k), k + " is an option and must be placed");
            foreach (PlatformKind k in q.MustNotBePlaced) Assert.False(seen.ContainsKey(k), k + " must not be placed in region " + q.Region);
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void KindMixIsEvenAndHazardTypesStayWithinTheirShareOfTheSpecialRows(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            foreach (LoadedLevel ll in q.Levels().Where(l => l.Spec.LevelIndex >= 3))
            {
                int special = 0, hazard = 0, launch = 0, demanding = 0;
                const int Seeds = 10;
                for (int i = 0; i < Seeds; i++)
                {
                    LevelData d = LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i)));
                    PlatformKind[] kinds = q.SpineOf(d);
                    for (int r = 1; r <= d.Rows; r++)
                    {
                        if (kinds[r] == PlatformKind.Normal) continue;
                        special++;
                        if (PlatformKinds.IsHazardType(kinds[r])) hazard++;
                        if (PlatformKinds.IsLaunch(kinds[r])) launch++;
                        if (PlatformKinds.IsDemanding(kinds[r])) demanding++;
                    }
                }
                output.WriteLine(ll.Id + ": " + (special / (double)Seeds).ToString("F1") + " special rows per layout, " + (hazard / (double)Seeds).ToString("F1") + " hazard-type, " + (launch / (double)Seeds).ToString("F1") + " launchers, " + (demanding / (double)Seeds).ToString("F1") + " demanding");
                Assert.True(hazard <= special * q.HazardCapPercent / 100.0 + 1, ll.Id + ": hazards " + hazard + " of " + special);
                if (q.LaunchCapPercent >= 0) Assert.True(launch <= special * q.LaunchCapPercent / 100.0 + 1, ll.Id + ": launchers " + launch + " of " + special);   // owner 2026-12-01: equal split between the categories
                if (q.DemandingCapPercent >= 0) Assert.True(demanding <= special * q.DemandingCapPercent / 100.0 + 1, ll.Id + ": demanding " + demanding + " of " + special);
            }
        }

        // ------------------------------------------------------------------ bot proofs

        [Theory]
        [MemberData(nameof(Rows))]
        public void BotSolvesEveryRandomLayoutOfAllLevels(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            List<LoadedLevel> levels = q.Levels().ToList();
            string[][] failures = new string[levels.Count][];
            Parallel.For(0, levels.Count, li =>
            {
                LoadedLevel ll = levels[li];
                List<string> f = new List<string>();
                for (int i = 0; i < q.BotSeeds; i++)
                {
                    LevelSpec s = ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i + 40));
                    if (q.ClearGhostForAttempts) s.GhostRowAtTick = null;   // a Rival Race level never gets an attempt seed in the game, so the ghost baked on the base layout must not race another layout (see RandomLayoutTests.Attempt)
                    LevelData d = LevelBuilder.Build(cfg, s);
                    BotResult r = new LevelBot(new Sim(cfg, d, s), s, d, SolvabilityT4Tests.NodeBudget * Math.Max(1, s.RowsFor() / 60)).Solve();
                    if (!r.Solved) f.Add(ll.Id + " attempt seed " + RandomLayoutTests.AttemptSeed(i + 40) + ": best row " + r.BestRow + "/" + d.Rows + " nodes " + r.Nodes);
                }
                failures[li] = f.ToArray();
            });
            List<string> all = failures.SelectMany(x => x).ToList();
            foreach (string s in all) output.WriteLine(s);
            output.WriteLine("region " + q.Region + " x " + q.BotSeeds + " seeds, unsolved: " + all.Count);
            Assert.True(all.Count == 0, all.Count + " unsolved layouts, first: " + (all.Count > 0 ? all[0] : ""));
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void BotSolvesTheBaseLayoutOfEveryLevel(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            List<LoadedLevel> levels = q.Levels().ToList();
            Assert.Equal(25, levels.Count);
            string[] failures = new string[levels.Count];
            Parallel.For(0, levels.Count, li =>
            {
                LoadedLevel ll = levels[li];
                LevelData d = LevelBuilder.Build(cfg, ll.Spec);
                BotResult r = new LevelBot(new Sim(cfg, d, ll.Spec), ll.Spec, d, SolvabilityT4Tests.NodeBudget * Math.Max(1, ll.Spec.RowsFor() / 60)).Solve();
                if (!r.Solved) failures[li] = ll.Id + ": best row " + r.BestRow + "/" + d.Rows;
            });
            Assert.True(failures.All(f => f == null), string.Join("; ", failures.Where(f => f != null)));
        }

        // ------------------------------------------------------------------ endless

        [Theory]
        [MemberData(nameof(Rows))]
        public void Endless_UsesTheRegionKindsWithAFloorBasedRampAndTheSameRules(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            double early = 0, late = 0; int e = 0, l = 0;
            HashSet<PlatformKind> seen = new HashSet<PlatformKind>();
            for (int seed = 1; seed <= 12; seed++)
            {
                LevelData d = EndlessTower.BuildFixed(cfg, q.EndlessSpec(seed * 977), 320);
                PlatformKind[] kinds = new PlatformKind[322];
                bool[] done = new bool[322];
                foreach (Platform p in d.Platforms)
                {
                    if (p.Row < 1 || p.Row > 320 || done[p.Row]) continue;   // spine platform = first of its row
                    done[p.Row] = true;
                    if (q.IsSpecial(p.Kind)) { kinds[p.Row] = p.Kind; seen.Add(p.Kind); }
                }
                for (int r = 5; r <= 40; r++) { early += kinds[r] != PlatformKind.Normal ? 1 : 0; e++; }
                for (int r = 200; r <= 320; r++) { late += kinds[r] != PlatformKind.Normal ? 1 : 0; l++; }
                // rules hold in endless too
                int lastHazard = -100;
                for (int r = 5; r <= 320; r++)
                {
                    PlatformKind k = kinds[r];
                    if (PlatformKinds.IsHazardType(k))
                    {
                        Assert.False(PlatformKinds.IsHazardType(kinds[r - 1]) || PlatformKinds.IsLaunch(kinds[r - 1]) || (q.EndlessDemandingRules && PlatformKinds.IsDemanding(kinds[r - 1])));
                        if (r < 40) Assert.True(r - lastHazard >= 6, "hazards too close early in endless");
                        lastHazard = r;
                    }
                    if (q.EndlessDemandingRules && PlatformKinds.IsDemanding(k)) Assert.False(PlatformKinds.IsDemanding(kinds[r - 1]) || PlatformKinds.IsHazardType(kinds[r - 1]) || PlatformKinds.IsLaunch(kinds[r - 1]));
                    if (PlatformKinds.IsLaunch(k)) Assert.False(PlatformKinds.IsLaunch(kinds[r - 1]));
                    if (q.EndlessRowRule != null) q.EndlessRowRule(kinds, r);
                }
                if (q.EndlessLevelRule != null) q.EndlessLevelRule(d, cfg);
            }
            double ep = early * 100 / e, lp = late * 100 / l;
            output.WriteLine("endless special share: floors 5-40 " + ep.ToString("F1") + " percent, floors 200-320 " + lp.ToString("F1") + " percent");
            Assert.InRange(ep, 8, 16);   // endless cycle: floors 5-40 are the start of level 1 (10 to 30 percent ramp over its 100 floors)
            Assert.InRange(lp, 18, 30);   // floors 200-320 are levels 2 to 4 (Bug List 6 curve: 10 to 35 percent ramps)
            Assert.Equal(q.EndlessSeenCount, seen.Count);
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void Endless_SeedsGiveDifferentTowersAndGrowthIsPrefixStable(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            Assert.NotEqual(EndlessTower.BuildFixed(cfg, q.EndlessSpec(1), 150).ComputeHash(), EndlessTower.BuildFixed(cfg, q.EndlessSpec(2), 150).ComputeHash());
            LevelData small = EndlessTower.BuildFixed(cfg, q.EndlessSpec(5150), 120);
            EndlessTower grown = new EndlessTower(cfg, q.EndlessSpec(5150), 120);
            grown.GenerateTo(400);
            for (int i = 0; i < small.Platforms.Length; i++)
            {
                Platform p = small.Platforms[i], g = grown.Data.Platforms[i];
                Assert.True(p.Kind == g.Kind && p.X.Raw == g.X.Raw && p.Y.Raw == g.Y.Raw && p.Dir == g.Dir && p.Phase == g.Phase && p.Period == g.Period && p.Amplitude.Raw == g.Amplitude.Raw, "platform " + i + " changed");
            }
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void Endless_TheTowerIsAPureFunctionOfTheSeed(RegionQuirks q)
        {
            // Documents the contract: GameSession.NewEndlessSeed mixes the clock, StartEndlessRun draws it for every run (Unity side), and the tower is a pure function of the seed.
            SimConfig cfg = new SimConfig();
            long a = EndlessTower.BuildFixed(cfg, q.EndlessSpec(123456), 200).ComputeHash();
            long b = EndlessTower.BuildFixed(cfg, q.EndlessSpec(123456), 200).ComputeHash();
            long c = EndlessTower.BuildFixed(cfg, q.EndlessSpec(123457), 200).ComputeHash();
            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void Endless_TheBotClimbs60FloorsWithAllTheRegionKinds(RegionQuirks q)
        {
            SimConfig cfg = new SimConfig();
            string[] failures = new string[q.EndlessBotSeeds];
            Parallel.For(0, q.EndlessBotSeeds, k =>
            {
                LevelSpec spec = q.EndlessSpec(31000 + k * 7919);
                LevelData d = EndlessTower.BuildFixed(cfg, spec, 330);
                Sim sim = new Sim(cfg, d, spec.Difficulty, true, false);
                BotResult r = new LevelBot(sim, 60, 60000).Solve();
                if (!r.Solved) failures[k] = "seed " + k + " best row " + r.BestRow;
            });
            Assert.True(failures.All(f => f == null), string.Join("; ", failures.Where(f => f != null)));
        }
    }
}
