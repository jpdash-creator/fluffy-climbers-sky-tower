using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// Difficulty of the 25-level regions. DIFFICULTY SCORE 0..100 (defined by the owner/lead from the old region 1 report):
    /// five measured parts, each normalised between the easiest and the hardest of the OLD region 1 levels 1..15 (ok % and width inverted):
    ///   precision = (61.8 - ok%) / (61.8 - 32.5) x 0.35;  width = (4.13 - width) / (4.13 - 2.65) x 0.20;  scroll = (scroll - 0.69) / (2.40 - 0.69) x 0.20;
    ///   special = (special% - 20) / (59 - 20) x 0.15;  gap = (gap - 2.62) / (3.73 - 2.62) x 0.10;  composite c = sum;
    ///   score = 5 + 95 x (c - c_L1) / (c_L15 - c_L1), c_L1 and c_L15 = the composites of OLD region 1 level 1 and 15.
    /// The measurement is DifficultyReportTests.Measure's probe (default hero Momo, 3 attempt seeds i + 300) without the bot solve.
    ///
    /// Owner decision 2026-11-28: the per-level LAYOUT targets (row gap, platform width, two-row jumps; level field "layout", Content/config/level_layouts.json) win
    /// over the old score curve. The score targets are now the MEASURED scores of the shipped layouts, recorded per level in Content/config/difficulty_curve.json
    /// "scores". The content difficulty "d" is no longer solved: it still drives the scroll speed (which must not change), specials, hazards and pickups.
    /// Gated tests (category Difficulty, environment variables, not part of a normal run):
    ///   CALIBRATE_CURVE=1  measures every level of regions 1 to 5 and records the scores in Content/config/difficulty_curve.json ("d" is kept);
    ///   DIFFICULTY_CURVE=1 measures the shipped levels, writes Tests/Simulation/DIFFICULTY_CURVE_REPORT.md and fails when a level is more than 3 points off its recorded score.
    /// </summary>
    [Trait("Category", "Difficulty")]
    public class DifficultyCurveTests
    {
        private readonly ITestOutputHelper output;
        public DifficultyCurveTests(ITestOutputHelper output) { this.output = output; }

        /// <summary>The old score targets: only the level CLASS of each index still follows them (owner 2026-11-28: classes by index stay as they are).</summary>
        public static readonly double[] ClassTarget =
        {
            5, 20, 26.7, 33.3, 40, 44, 48, 52, 56, 60, 63, 66, 69, 72, 75, 77.5, 80, 82.5, 85, 87.5, 90, 92.5, 95, 97.5, 100
        };
        public const double MaxError = 3.0;

        /// <summary>Old region 1 level 1 and level 15 (old DIFFICULTY_REPORT values: gap, width, special %, scroll, ok %).</summary>
        static readonly double[] OldL1 = { 2.62, 4.13, 20, 0.69, 61.8 };
        static readonly double[] OldL15 = { 3.56, 2.65, 59, 2.40, 33.7 };

        public static double Composite(double gap, double width, double special, double scroll, double ok)
        {
            return 0.35 * (61.8 - ok) / (61.8 - 32.5) + 0.20 * (4.13 - width) / (4.13 - 2.65) + 0.20 * (scroll - 0.69) / (2.40 - 0.69)
                 + 0.15 * (special - 20) / (59 - 20) + 0.10 * (gap - 2.62) / (3.73 - 2.62);
        }

        public static double Score(double gap, double width, double special, double scroll, double ok)
        {
            double c1 = Composite(OldL1[0], OldL1[1], OldL1[2], OldL1[3], OldL1[4]);
            double c15 = Composite(OldL15[0], OldL15[1], OldL15[2], OldL15[3], OldL15[4]);
            return 5 + 95 * (Composite(gap, width, special, scroll, ok) - c1) / (c15 - c1);
        }

        public sealed class Meas { public double Gap, Width, Special, Scroll, Ok, Score; }

        /// <summary>Spine statistics and the option probe of <paramref name="seeds"/> attempt layouts of the spec (same numbers as DifficultyReportTests.Measure).</summary>
        public static Meas Measure(SimConfig cfg, LevelSpec spec, int seeds)
        {
            double gap = 0, width = 0, scroll = 0, ok = 0, spineShare = 0;
            long n = 0; int okN = 0;
            for (int i = 0; i < seeds; i++)
            {
                LevelSpec s = spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i + 300));
                LevelData d = LevelBuilder.Build(cfg, s);
                Sim sim = new Sim(cfg, d, s);
                scroll += DifficultyReportTests.BaseScroll(cfg, s);
                double prevY = 0; int prevRow = 0, sn = 0, sp = 0;
                foreach (Platform p in d.Platforms)
                    if (p.Row == prevRow + 1)
                    {
                        double y = p.Y.Raw / 65536.0;
                        gap += y - prevY; width += p.Width.Raw / 65536.0; n++; sn++;
                        if (p.Kind != PlatformKind.Normal && p.Kind != PlatformKind.Crumble) sp++;
                        prevY = y; prevRow = p.Row;
                    }
                spineShare += sp / (double)Math.Max(1, sn);
                LevelBot probe = new LevelBot(sim, s, d, 1000);
                int[] clocks = { 0, 101, 233 };
                int lastRow = -1;
                double okSum = 0; int okCount = 0;
                for (int pi = 1; pi < d.Platforms.Length; pi++)
                {
                    Platform p = d.Platforms[pi];
                    if (p.Row == lastRow || p.Row > d.Rows - 3) continue;
                    lastRow = p.Row;
                    foreach (int t0 in clocks)
                    {
                        SimState st = sim.NewState();
                        st.Tick = t0; st.StartTick = t0;
                        st.GroundId = pi; st.Grounded = true; st.Row = p.Row; st.BestGroundId = pi;
                        st.X = sim.PlatformX(pi, t0); st.Y = p.Y; st.MaxY = p.Y; st.KillY = p.Y - Fx.FromInt(60);
                        int tried, prog;
                        probe.MeasureOptions(st, out tried, out prog);
                        if (tried > 0) { okSum += prog / (double)tried; okCount++; }
                    }
                }
                ok += okSum / Math.Max(1, okCount); okN++;
            }
            Meas m = new Meas();
            m.Gap = gap / Math.Max(1, n); m.Width = width / Math.Max(1, n); m.Special = spineShare / seeds * 100; m.Scroll = scroll / seeds;
            m.Ok = ok / Math.Max(1, okN) * 100;
            m.Score = Score(m.Gap, m.Width, m.Special, m.Scroll, m.Ok);
            return m;
        }

        static int Threads()
        {
            return int.Parse(Environment.GetEnvironmentVariable("CURVE_THREADS") ?? "6");
        }

        [Fact]
        public void ScoreFormulaReproducesTheOldRegion1Numbers()
        {
            // old region 1 levels 1..15 (gap, width, special %, scroll, ok %) from the old DIFFICULTY_REPORT; the lead's scores
            double[][] old =
            {
                new[] { 2.62, 4.13, 20, 0.69, 61.8 }, new[] { 2.70, 3.95, 39, 0.78, 56.7 }, new[] { 3.02, 3.67, 39, 1.14, 50.3 }, new[] { 3.15, 3.71, 39, 1.24, 48.3 },
                new[] { 3.06, 3.86, 32, 1.35, 49.6 }, new[] { 3.39, 3.46, 48, 1.45, 43.8 }, new[] { 3.45, 3.46, 48, 1.56, 41.0 }, new[] { 3.54, 3.24, 48, 1.66, 39.5 },
                new[] { 3.64, 3.29, 48, 1.77, 38.9 }, new[] { 3.47, 3.08, 43, 1.87, 37.8 }, new[] { 3.73, 3.03, 49, 1.98, 35.4 }, new[] { 3.69, 2.91, 49, 2.08, 35.7 },
                new[] { 3.70, 2.79, 49, 2.19, 34.3 }, new[] { 3.67, 2.74, 49, 2.29, 32.5 }, new[] { 3.56, 2.65, 59, 2.40, 33.7 }
            };
            int[] expect = { 5, 22, 40, 44, 39, 61, 66, 73, 75, 77, 86, 88, 93, 96, 100 };
            for (int i = 0; i < 15; i++)
                Assert.Equal(expect[i], (int)Math.Round(Score(old[i][0], old[i][1], old[i][2], old[i][3], old[i][4])));
        }

        static string CurveFile(string root) { return Path.Combine(root, "Content", "config", "difficulty_curve.json"); }

        /// <summary>The recorded score per level id ("scores" of difficulty_curve.json).</summary>
        static SortedDictionary<string, double> RecordedScores(string root)
        {
            var r = new SortedDictionary<string, double>(StringComparer.Ordinal);
            using (var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(CurveFile(root))))
            {
                System.Text.Json.JsonElement sc;
                if (doc.RootElement.TryGetProperty("scores", out sc))
                    foreach (var kv in sc.EnumerateObject()) r[kv.Name] = kv.Value.GetDouble();
            }
            return r;
        }

        static Meas[] MeasureAll(List<LoadedLevel> levels)
        {
            SimConfig cfg = new SimConfig();
            int seeds = int.Parse(Environment.GetEnvironmentVariable("CURVE_SEEDS") ?? "3");
            Meas[] ms = new Meas[levels.Count];
            Parallel.For(0, levels.Count, new ParallelOptions { MaxDegreeOfParallelism = Threads() }, i => { ms[i] = Measure(cfg, levels[i].Spec, seeds); });
            return ms;
        }

        [Fact]
        public void EveryShippedLevelHasALayoutAndARecordedScore()
        {
            string root = ContentLoader.FindRoot();
            if (root == null) return;
            var scores = RecordedScores(root);
            List<LoadedLevel> levels = ContentLoader.LoadRegions(root, 1, 5);
            Assert.Equal(125, scores.Count);
            foreach (LoadedLevel l in levels)
            {
                Assert.True(scores.ContainsKey(l.Id), l.Id + " has no recorded score");
                LayoutSpec p = l.Spec.Layout;
                Assert.True(p != null, l.Id + " has no layout");
                Assert.True(p.GapMinCenti >= LayoutSpec.MinGapCenti && p.GapMaxCenti >= p.GapMinCenti, l.Id + " gap range");
                Assert.Equal(100, p.Weight2 + p.Weight3 + p.Weight4 + p.Weight6);
            }
        }

        [Fact]
        public void Calibrate()
        {
            if (Environment.GetEnvironmentVariable("CALIBRATE_CURVE") != "1") return;
            string root = ContentLoader.FindRoot();
            List<LoadedLevel> levels = ContentLoader.LoadRegions(root, 1, 5);
            Meas[] ms = MeasureAll(levels);
            SortedDictionary<string, double> d = new SortedDictionary<string, double>(StringComparer.Ordinal);
            using (var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(CurveFile(root))))
                foreach (var kv in doc.RootElement.GetProperty("d").EnumerateObject()) d[kv.Name] = kv.Value.GetDouble();
            CultureInfo ic = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder();
            sb.Append("{\n  \"version\": 1,\n  \"note\": \"d = content difficulty per level (scroll speed, specials, hazards, pickups; applied by Tools/content_cli/migrate_levels_25.py). scores = measured difficulty score of the shipped layouts (owner 2026-11-28: the layout targets win), written by DifficultyCurveTests.Calibrate.\",\n  \"d\": {\n");
            sb.Append(string.Join(",\n", d.Select(kv => "    \"" + kv.Key + "\": " + kv.Value.ToString("0.0##", ic))));
            sb.Append("\n  },\n  \"scores\": {\n");
            sb.Append(string.Join(",\n", levels.Select((l, i) => "    \"" + l.Id + "\": " + ms[i].Score.ToString("0.0", ic))));
            sb.Append("\n  }\n}\n");
            File.WriteAllText(CurveFile(root), sb.ToString());
        }

        [Fact]
        public void WriteCurveReport()
        {
            if (Environment.GetEnvironmentVariable("DIFFICULTY_CURVE") != "1") return;
            string root = ContentLoader.FindRoot();
            SimConfig cfg = new SimConfig();
            List<LoadedLevel> levels = ContentLoader.LoadRegions(root, 1, 5);
            Assert.Equal(125, levels.Count);
            var scores = RecordedScores(root);
            Meas[] ms = MeasureAll(levels);
            CultureInfo ic = CultureInfo.InvariantCulture;
            StringBuilder md = new StringBuilder();
            md.AppendLine("# Difficulty curve report (regions 1-5, 25 levels each)");
            md.AppendLine();
            md.AppendLine("Generated by DifficultyCurveTests.WriteCurveReport (DIFFICULTY_CURVE=1; 3 attempt layouts per level, default hero Momo). Score = the difficulty score 0..100 defined in the class comment of DifficultyCurveTests (old region 1 level 1 = 5, old level 15 = 100). Owner 2026-11-28: the per-level layout targets win over the old curve; the recorded score (difficulty_curve.json \"scores\") is the measured value of the shipped layout. Allowed drift: +-" + MaxError.ToString("0.#", ic) + " points.");
            md.AppendLine();
            md.AppendLine("| level | goal | d (eff) | gap | width | special % | scroll | ok % | recorded | measured | drift |");
            md.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
            double maxErr = 0; string worst = "";
            for (int i = 0; i < levels.Count; i++)
            {
                LoadedLevel l = levels[i]; Meas m = ms[i];
                double t = scores[l.Id], err = m.Score - t;
                if (Math.Abs(err) > maxErr) { maxErr = Math.Abs(err); worst = l.Id; }
                md.AppendLine("| " + l.Id + " | " + l.Spec.Goal.Type + " | " + (l.Spec.EffectiveDifficulty(cfg).Raw / 65536.0).ToString("F3", ic) + " | " + m.Gap.ToString("F2", ic)
                    + " | " + m.Width.ToString("F2", ic) + " | " + m.Special.ToString("F0", ic) + " | " + m.Scroll.ToString("F2", ic) + " | " + m.Ok.ToString("F1", ic)
                    + " | " + t.ToString("F1", ic) + " | " + m.Score.ToString("F1", ic) + " | " + (Math.Round(err, 1) + 0.0).ToString("+0.0;-0.0;0.0", ic) + " |");
            }
            md.AppendLine();
            md.AppendLine("Max absolute drift: " + maxErr.ToString("F2", ic) + " (" + worst + ")");
            output.WriteLine(md.ToString());
            File.WriteAllText(Path.Combine(root, "Tests", "Simulation", "DIFFICULTY_CURVE_REPORT.md"), md.ToString());
            Assert.True(maxErr <= MaxError, "max curve drift " + maxErr.ToString("F2", ic) + " at " + worst);
        }

        [Fact]
        public void ClassesAndSpecialGoalsFollowTheCadence()
        {
            string root = ContentLoader.FindRoot();
            if (root == null) return;
            foreach (int region in new[] { 1, 2, 3, 4, 5 })
            {
                List<LoadedLevel> ls = ContentLoader.LoadRegions(root, region, region);
                Assert.Equal(25, ls.Count);
                for (int i = 0; i < ls.Count; i++)
                {
                    int idx = ls[i].Spec.LevelIndex;
                    Assert.Equal(i + 1, idx);
                    string want = idx == 25 ? "highly_complex" : ClassTarget[idx - 1] < 30 ? "simple" : ClassTarget[idx - 1] < 55 ? "medium" : ClassTarget[idx - 1] < 75 ? "hard" : "complex";
                    Assert.True(ls[i].ClassName == want, ls[i].Id + " class " + ls[i].ClassName + " should be " + want);
                    // Owner Final Change 1 (2026-11-22): the gem levels 5/10/15/20/25 are plain reach-floor levels; the six special types sit on the approved levels (SpecialLevelTests.Placement)
                    GoalType g = ls[i].Spec.Goal.Type;
                    SpecialLevelType type = SpecialLevels.TypeOf(ls[i].Spec);
                    GoalType want2 = type == SpecialLevelType.NoWallTouch ? GoalType.NoWallBounce : type == SpecialLevelType.ComboGates ? GoalType.ComboGates : type == SpecialLevelType.SkyHoops ? GoalType.SkyHoops : type == SpecialLevelType.RivalRace ? GoalType.RivalRace : GoalType.ReachFloor;
                    Assert.True(g == want2, ls[i].Id + " goal " + g);
                    if (idx % 5 == 0) Assert.True(type == SpecialLevelType.None && g == GoalType.ReachFloor, ls[i].Id + " is a gem level: Regular Run");
                }
            }
        }
    }
}
