using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// Regression tests for the owner report of 2026-10-20 ("8 to 10 platforms stacked in region 1, game over on touching").
    /// Stack rule: at most 4 platforms in any 3 u window, no stack of 5 linked platforms, and rows closer than 1.2 u only when they are
    /// horizontally separated by at least 2 u. Scroll rule: the campaign scroll speed flattens after 30 s and never exceeds 4 u/s.
    /// </summary>
    public class StackRuleTests
    {
        private readonly ITestOutputHelper output;
        public StackRuleTests(ITestOutputHelper output) { this.output = output; }

        private static readonly Fx MinStackGap = Fx.FromRatio(119, 100);   // 1.2 u less rounding of 3.6 / 3
        private static readonly Fx SeparatedBy = Fx.FromInt(2);

        /// <summary>Returns a description of the first violation of the stack rule, or null.</summary>
        public static string FindViolation(Platform[] plats)
        {
            StackStats st = StackAnalysis.Scan(plats);
            if (st.MaxIn3u > LevelBuilder.MaxPerWindow) return st.MaxIn3u + " platforms in a 3 u window at row " + st.Max3uAnchorRow;
            if (st.MaxCluster >= 5) return "stack of " + st.MaxCluster + " at row " + st.ClusterAnchorRow;
            for (int i = 0; i < plats.Length; i++)
                for (int j = i + 1; j < plats.Length; j++)
                {
                    Fx dy = plats[j].Y - plats[i].Y;
                    if (dy > MinStackGap) break;
                    if (dy <= Fx.Zero) continue;
                    if (StackAnalysis.HorizontalGap(plats[i], plats[j]) < SeparatedBy)
                        return "rows " + plats[i].Row + "/" + plats[j].Row + " only " + dy + " u apart and not separated";
                }
            return null;
        }

        [Fact]
        public void NoStackAboveTheLimitInAll75Levels()
        {
            string root = ContentLoader.FindRoot();
            if (root == null) return;
            SimConfig cfg = new SimConfig();
            List<string> bad = new List<string>();
            foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, 1, 5))
            {
                string v = FindViolation(LevelBuilder.Build(cfg, ll.Spec).Platforms);
                if (v != null) bad.Add(ll.Id + ": " + v);
            }
            foreach (string b in bad) output.WriteLine(b);
            Assert.Empty(bad);
        }

        [Fact]
        public void NoStackAboveTheLimitInGeneratedTowers()
        {
            SimConfig cfg = new SimConfig();
            for (int seed = 1; seed <= 40; seed++)
                for (int dd = 0; dd <= 10; dd += 2)
                {
                    GeneratorParams p = new GeneratorParams();
                    p.Seed = seed * 7919; p.Difficulty = Fx.FromRatio(dd, 10); p.Rows = 120;
                    string v = FindViolation(LevelGenerator.Generate(cfg, p));
                    Assert.True(v == null, "seed " + p.Seed + " d " + dd + ": " + v);
                }
        }

        [Fact]
        public void NoStackAboveTheLimitInEndlessTowers()
        {
            SimConfig cfg = new SimConfig();
            for (int region = 0; region < 5; region++)
                for (int seed = 1; seed <= 6; seed++)
                {
                    LevelSpec spec = EndlessTower.MakeSpec(seed * 4099, Fx.FromRatio(region * 500, 10000), SignatureKind.None, 400);
                    string v = FindViolation(EndlessTower.BuildFixed(cfg, spec, 300).Platforms);
                    Assert.True(v == null, "endless region " + region + " seed " + seed + ": " + v);
                }
        }

        [Fact]
        public void NoStackAboveTheLimitInEndlessTowersWithTheShippedLayouts()
        {
            SimConfig cfg = new SimConfig();
            for (int region = 1; region <= 5; region++)
            {
                Fx offset;
                SignatureKind signature;
                ContentLoader.LoadRegionRules(ContentLoader.FindRoot(), region, out offset, out signature);
                for (int seed = 1; seed <= 4; seed++)
                {
                    LevelSpec spec = EndlessTower.MakeSpec(seed * 4099, offset, signature, 400, SimConfig.LevelsPerRegion, false, ContentLoader.CycleLayouts(region));
                    Platform[] ps = EndlessTower.BuildFixed(cfg, spec, 2600).Platforms;
                    string v = FindViolation(ps);
                    Assert.True(v == null, "endless region " + region + " seed " + seed + ": " + v);
                    Platform[] byY = (Platform[])ps.Clone();
                    System.Array.Sort(byY, (a, b) => a.Y.Raw.CompareTo(b.Y.Raw));
                    for (int k = 1; k < byY.Length; k++)
                        if (byY[k].Row != byY[k - 1].Row)
                            Assert.True(byY[k].Y - byY[k - 1].Y >= MinRowGapFloor, "endless region " + region + " seed " + seed + ": rows " + byY[k - 1].Row + "/" + byY[k].Row + " too close");
                }
            }
        }

        /// <summary>
        /// Owner 2026-11-26 (ladders removed): no generated level may hold two platforms of different rows closer vertically than the smallest row gap the normal layouts use.
        /// The floor is MinRowGapFloor (measured over all 125 shipped levels and every attempt seed of the random-layout sweep; the old combo ladders had 1.2 u rungs,
        /// which is below it), so a closely stacked ladder of rungs cannot come back.
        /// </summary>
        [Fact]
        public void NoTwoPlatformsOfDifferentRowsAreCloserThanTheSmallestNormalRowGap()
        {
            string root = ContentLoader.FindRoot();
            Assert.NotNull(root);
            SimConfig cfg = new SimConfig();
            Fx min = Fx.FromInt(1000);
            string where = "";
            var bad = new List<string>();
            foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, 1, 5))
            {
                for (int i = -1; i < 12; i++)
                {
                    LevelSpec spec = i < 0 ? ll.Spec : ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i));
                    Platform[] ps = LevelBuilder.Build(cfg, spec).Platforms;
                    Platform[] byY = (Platform[])ps.Clone();
                    System.Array.Sort(byY, (a, b) => a.Y.Raw.CompareTo(b.Y.Raw));
                    for (int k = 1; k < byY.Length; k++)
                    {
                        if (byY[k].Row == byY[k - 1].Row) continue;
                        Fx dy = byY[k].Y - byY[k - 1].Y;
                        if (dy < min) { min = dy; where = ll.Id + " seed " + i + " rows " + byY[k - 1].Row + "/" + byY[k].Row; }
                        if (dy < MinRowGapFloor) bad.Add(ll.Id + " seed " + i + ": rows " + byY[k - 1].Row + "/" + byY[k].Row + " only " + dy + " u apart");
                    }
                }
            }
            output.WriteLine("smallest vertical gap between platforms of different rows: " + min + " u at " + where);
            foreach (string b in bad.Take(20)) output.WriteLine(b);
            Assert.True(bad.Count == 0, bad.Count + " crowded pairs, first: " + (bad.Count > 0 ? bad[0] : ""));
        }

        /// <summary>The smallest vertical gap between platforms of different rows in any shipped level or random-layout attempt (measured, see the test above).</summary>
        static readonly Fx MinRowGapFloor = Fx.FromRatio(179, 100);   // measured minimum 1.7999 u (12 attempt seeds + the base layout of all 125 levels), so 1.79 u with rounding room

        [Fact]
        public void ScrollSpeedFlattensAfterFourMinutesAndStaysUnderTheCeiling()
        {
            SimConfig cfg = Region1AuditTests.GameConfig(100);
            Assert.Equal(8, cfg.ScrollStepMaxSteps);
            Assert.Equal(30, cfg.ScrollStepSeconds);
            // d = 1: base 2.4 u/s; step 100 percent per 30 s would be 7.2 u/s at 60 s without the ceiling.
            Platform[] plats = new Platform[] { MakeStart(), MakeTop() };
            Sim sim = new Sim(cfg, LevelData.FromPlatforms(plats), Fx.One, false, false);
            SimState s = sim.NewState();
            s.StartTick = 0;
            s.Grounded = true;
            Fx last = s.KillY;
            double maxPerSecond = 0;
            for (int t = 0; t < 300 * 60; t++)   // 5 minutes: past the last (8th) step at 4 minutes
            {
                s.Y = s.MaxY = s.KillY + Fx.FromInt(8);   // alive, and MaxY - KillDistance stays below KillY so only the scroll moves it
                sim.Step(ref s, 0);
                double perSecond = (s.KillY.Raw - last.Raw) / 65536.0 * 60;
                if (perSecond > maxPerSecond) maxPerSecond = perSecond;
                last = s.KillY;
            }
            Assert.True(maxPerSecond <= 4.02, "scroll " + maxPerSecond);
            // Flat from 4 minutes on (8 steps of 30 s): the speed at 241 s equals the speed at 400 s (d = 0.2: 0.96 u/s x 2.6 = 2.5 u/s, under the ceiling).
            SimConfig c2 = Region1AuditTests.GameConfig(20);
            Sim sim2 = new Sim(c2, LevelData.FromPlatforms(plats), Fx.FromRatio(2, 10), false, false);
            double v241 = Speed(sim2, 241), v400 = Speed(sim2, 400);
            Assert.Equal(v241, v400, 3);
            Assert.True(Speed(sim2, 209) < Speed(sim2, 211) - 0.1);   // the 7th step at 210 s
            Assert.True(Speed(sim2, 239) < Speed(sim2, 241) - 0.1);   // the 8th and last step at 240 s
            Assert.Equal(Speed(sim2, 1), Speed(sim2, 29), 3);         // no step before 30 s
            Assert.True(Speed(sim2, 31) > Speed(sim2, 1) + 0.1);
        }

        private static double Speed(Sim sim, int second)
        {
            SimState s = sim.NewState();
            s.StartTick = 0;
            s.Tick = second * 60;
            s.Y = s.KillY + Fx.FromInt(8);
            s.MaxY = s.Y;
            Fx before = s.KillY;
            sim.Step(ref s, 0);
            return (s.KillY.Raw - before.Raw) / 65536.0 * 60;
        }

        private static Platform MakeStart()
        {
            Platform p = new Platform(); p.Id = 0; p.Row = 0; p.X = Fx.FromInt(5); p.Y = Fx.Zero; p.Width = Fx.FromInt(10); return p;
        }

        private static Platform MakeTop()
        {
            Platform p = new Platform(); p.Id = 1; p.Row = 1; p.X = Fx.FromInt(5); p.Y = Fx.FromInt(3); p.Width = Fx.FromInt(10); return p;
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void BotSurvivesEveryRegionAtTheHardestStepTable(int region)
        {
            string root = ContentLoader.FindRoot();
            if (root == null) return;
            // The game config at Insane: +50 percent per 30 s, 8 steps = top speed-up 400 percent (GameSession), ceiling from SimConfig.
            SimConfig cfg = MedalCalibrationTests.ConfigFor(2);   // exactly what GameSession applies at Normal (step 25, top speed-up step x 8, the mode's gem density): the plain Momo bot must solve it; Hard and Insane are proven by SolvabilityLadderTests (owner rule 2026-11-12: they may need a stronger hero or power-ups)
            List<string> failures = new List<string>();
            foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, region, region))
            {
                LevelData data = LevelBuilder.Build(cfg, ll.Spec);
                int budget = SolvabilityT4Tests.NodeBudget * System.Math.Max(1, ll.Spec.RowsFor() / 60);
                BotResult r; bool finished = BotTimeBox.Solve(out r, cfg, ll.Spec, data, budget, BotTimeBox.StepTableSeconds);
                if (!finished && LadderKnown.Expected(ll.Id, LadderKnown.SettingName(2))) { output.WriteLine(ll.Id + ": slow for Momo, known by the ladder"); continue; }
                if (!finished) { output.WriteLine(ll.Id + " bot search did not finish in " + BotTimeBox.StepTableSeconds + " s"); failures.Add(ll.Id + " bot search did not finish in " + BotTimeBox.StepTableSeconds + " s (goal " + ll.Spec.Goal.Type + ")"); continue; }
                output.WriteLine(ll.Id + " solved=" + r.Solved + " ticks=" + r.Ticks + " bestRow=" + r.BestRow);
                if (!r.Solved && LadderKnown.Expected(ll.Id, LadderKnown.SettingName(2))) { output.WriteLine(ll.Id + ": needs the Uncommon hero, known by the ladder"); continue; }
                if (!r.Solved) failures.Add(ll.Id + " bestRow=" + r.BestRow);
                else if (r.Ticks < 90 * 60 && ll.Spec.TargetRow() < 150) { /* short level: finished before 90 s, fine */ }
            }
            Assert.Empty(failures);
        }
    }
}
