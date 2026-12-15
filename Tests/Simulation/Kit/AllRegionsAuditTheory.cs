using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using static FluffyClimbers.Simulation.Tests.SimTestKit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// AllRegionsAuditTheory (TST-9): the per-region audits that ran for one region only (swinging drift platforms: region 3; gong sweeps and pickup clearance: region 5; nothing for
    /// region 4) now run for ALL five regions and all 125 shipped levels, one test case per region. Invariants: no swinging platform sweeps through a neighbour, no pickup sits inside
    /// a platform, no gong (where a level has hazards) sweeps a standing spot, a pickup or a platform, hazards stay inside the walls, every level has its three stars. Hooks: the
    /// per-region minimum number of gongs (data below); the geometry helpers are public so other audits can reuse them.
    /// </summary>
    [Trait("Category", "AllRegionsAudit")]
    public class AllRegionsAuditTheory
    {
        private readonly ITestOutputHelper output;
        public AllRegionsAuditTheory(ITestOutputHelper output) { this.output = output; }

        public static IEnumerable<object[]> Regions()
        {
            for (int r = 1; r <= 5; r++) yield return new object[] { r };
        }

        /// <summary>Region quirk as data: gongs the placement filter must keep in play over the 25 levels (only region 5 has gongs; 0 = not asserted).</summary>
        public static int MinGongs(int region) { return region == 5 ? 100 : 0; }

        // sweep interval of a platform's horizontal extent over time
        // (a Clover Swap member rests as a plain slab: its Amplitude is the distance to its mate, 2026-11-26)
        static double Swing(Platform p) { return p.Kind == PlatformKind.CloverSwap ? 0 : D(p.Amplitude); }
        public static double L(Platform p) { return D(p.X) - D(p.Width) / 2 - Swing(p); }
        public static double R(Platform p) { return D(p.X) + D(p.Width) / 2 + Swing(p); }

        /// <summary>Platforms (not the floor) a player standing anywhere on the surface could be hit on by gong <paramref name="h"/> at some tick.</summary>
        public static List<string> StandingSweeps(SimConfig cfg, LevelData data, int tickLimit)
        {
            Sim sim = new Sim(cfg, data, new LevelSpec());
            List<string> found = new List<string>();
            double hitR = D(cfg.PlayerHitRadius);
            for (int g = 0; g < data.Hazards.Length; g++)
            {
                Hazard h = data.Hazards[g];
                double r = D(h.Radius) + hitR;
                for (int i = 0; i < data.Platforms.Length; i++)
                {
                    Platform p = data.Platforms[i];
                    if (D(p.Width) >= 9) continue;
                    double top = D(p.Y) + D(cfg.PlayerCenterY);
                    if (Math.Abs(top - D(h.Y)) > D(h.Amplitude) + r + 1) continue;
                    double halfExt = D(p.Width) / 2 + D(cfg.LandingMargin) + (p.Kind == PlatformKind.Moving ? D(p.Amplitude) : 0);
                    bool hit = false;
                    int period = h.Period;
                    for (int t = 0; t < period && !hit; t++)
                    {
                        Fx gx, gy;
                        sim.HazardPosition(g, t, out gx, out gy);
                        double dy = top - D(gy);
                        if (Math.Abs(dy) >= r) continue;
                        double dx = Math.Sqrt(r * r - dy * dy);
                        double lo = D(gx) - dx, hi = D(gx) + dx;
                        if (hi >= D(p.X) - halfExt && lo <= D(p.X) + halfExt) hit = true;
                    }
                    if (hit) found.Add("gong#" + g + " (y=" + D(h.Y).ToString("F2") + " r=" + D(h.Radius).ToString("F2") + " amp=" + D(h.Amplitude).ToString("F2") + ") sweeps standing spot of platform #" + p.Id + " row " + p.Row + " " + p.Kind + " x=" + D(p.X).ToString("F2") + " w=" + D(p.Width).ToString("F2") + " y=" + D(p.Y).ToString("F2"));
                }
            }
            return found;
        }

        private static IEnumerable<LevelData> Built(int region, out List<LoadedLevel> levels)
        {
            levels = Region(region);
            SimConfig cfg = new SimConfig();
            List<LevelData> list = new List<LevelData>();
            foreach (LoadedLevel ll in levels) list.Add(LevelBuilder.Build(cfg, ll.Spec));
            return list;
        }

        [Theory]
        [MemberData(nameof(Regions))]
        public void SwingingPlatformsNeverSweepThroughNeighbours(int region)
        {
            int total = 0;
            List<LoadedLevel> levels;
            List<LevelData> datas = Built(region, out levels).ToList();
            Assert.Equal(25, levels.Count);
            for (int li = 0; li < levels.Count; li++)
            {
                LoadedLevel ll = levels[li];
                Platform[] p = datas[li].Platforms;
                int n = 0, moving = 0, offscreen = 0;
                for (int i = 0; i < p.Length; i++)
                {
                    if (p[i].Kind == PlatformKind.Moving) moving++;
                    if (L(p[i]) < -0.001 || R(p[i]) > 10.001) offscreen++;
                    for (int j = i + 1; j < p.Length; j++)
                    {
                        if (Swing(p[i]) == 0 && Swing(p[j]) == 0) continue;
                        double dy = Math.Abs(D(p[i].Y) - D(p[j].Y));
                        if (dy > 0.9) continue;
                        double gap = Math.Max(L(p[j]) - R(p[i]), L(p[i]) - R(p[j]));
                        if (gap < 0.05) { n++; if (n <= 3) output.WriteLine(ll.Id + " #" + p[i].Id + " " + p[i].Kind + " x=" + D(p[i].X).ToString("F1") + " w=" + D(p[i].Width).ToString("F1") + " a=" + D(p[i].Amplitude).ToString("F1") + " vs #" + p[j].Id + " " + p[j].Kind + " x=" + D(p[j].X).ToString("F1") + " w=" + D(p[j].Width).ToString("F1") + " a=" + D(p[j].Amplitude).ToString("F1") + " dy=" + dy.ToString("F2") + " gap=" + gap.ToString("F2")); }
                    }
                }
                total += n;
                output.WriteLine(ll.Id + " plats=" + p.Length + " moving=" + moving + " swingOverlaps=" + n + " offscreen=" + offscreen);
            }
            output.WriteLine("TOTAL " + total);
            Assert.Equal(0, total);
        }

        [Theory]
        [MemberData(nameof(Regions))]
        public void PickupsNeverSitInsideAPlatform(int region)
        {
            int total = 0;
            List<LoadedLevel> levels;
            List<LevelData> datas = Built(region, out levels).ToList();
            for (int li = 0; li < levels.Count; li++)
            {
                LoadedLevel ll = levels[li];
                LevelData d = datas[li];
                int n = 0; string first = "";
                foreach (Pickup k in d.Pickups)
                    foreach (Platform p in d.Platforms)
                    {
                        double dy = D(k.Y) - D(p.Y);
                        if (dy < -0.45 || dy > 0.25) continue;
                        if (D(k.X) < L(p) || D(k.X) > R(p)) continue;
                        n++; if (first == "") first = k.Kind + "#" + k.Id + "@" + D(k.X).ToString("F1") + "," + D(k.Y).ToString("F2") + " in plat#" + p.Id + " " + p.Kind + " x=" + D(p.X).ToString("F1") + " w=" + D(p.Width).ToString("F1") + " y=" + D(p.Y).ToString("F2");
                    }
                output.WriteLine(ll.Id + " goal=" + ll.Spec.Goal.Type + " pickups=" + d.Pickups.Length + " inPlatform=" + n + " " + first);
                total += n;
            }
            Assert.Equal(0, total);
        }

        [Theory]
        [MemberData(nameof(Regions))]
        public void GongsNeverSweepAStandingSpotAndEveryLevelKeepsItsThreeStars(int region)
        {
            int totalSweeps = 0, totalGongs = 0;
            SimConfig cfg = new SimConfig();
            List<LoadedLevel> levels;
            List<LevelData> datas = Built(region, out levels).ToList();
            for (int li = 0; li < levels.Count; li++)
            {
                LoadedLevel ll = levels[li];
                LevelData d = datas[li];
                StackStats st = StackAnalysis.Scan(d.Platforms);
                int stars = 0, gems = 0, hidden = 0, inPlat = 0;
                foreach (Pickup pk in d.Pickups)
                {
                    if (pk.Kind == PickupKind.Star) stars++;
                    else if (pk.Kind == PickupKind.Gem) gems++;
                    else if (pk.Kind == PickupKind.HiddenGem) hidden++;
                    if (!LevelBuilder.IsPickupClearOfPlatforms(d.Platforms, pk)) inPlat++;
                }
                int outside = 0;
                foreach (Hazard h in d.Hazards)
                    if (D(h.X) - D(h.Amplitude) - D(h.Radius) < 0 || D(h.X) + D(h.Amplitude) + D(h.Radius) > 10) outside++;
                List<string> sweeps = StandingSweeps(cfg, d, 0);
                output.WriteLine(ll.Id + " goal=" + ll.Spec.Goal.Type + " rows=" + d.Rows + " plats=" + d.Platforms.Length + " gongs=" + d.Hazards.Length + " stack=" + st.MaxCluster + " win3=" + st.MaxIn3u + " minGap=" + D(st.MinOverlapGap).ToString("F2")
                    + " stars=" + stars + " gems=" + gems + " hidden=" + hidden + " pickupsInPlatformZone=" + inPlat + " gongsOutsideWalls=" + outside + " standingSweeps=" + sweeps.Count);
                foreach (string s in sweeps) output.WriteLine("    " + s);
                totalSweeps += sweeps.Count; totalGongs += d.Hazards.Length;
                Assert.Equal(3, stars);
                Assert.Equal(0, inPlat - (ll.Spec.Goal.Type == GoalType.FindHiddenGem ? 1 : 0));   // the hidden gem (goal object of the gem level) floats over its side platform
                Assert.Equal(0, outside);
            }
            Assert.True(totalSweeps == 0, totalSweeps + " gong/platform standing-spot sweeps");
            Assert.True(totalGongs >= MinGongs(region), "placement filter must keep gongs in play, kept " + totalGongs);
        }

        [Theory]
        [MemberData(nameof(Regions))]
        public void GongsAvoidPlatformsAndPickups(int region)
        {
            int bad = 0;
            SimConfig cfg = new SimConfig();
            List<LoadedLevel> levels;
            List<LevelData> datas = Built(region, out levels).ToList();
            for (int li = 0; li < levels.Count; li++)
            {
                LoadedLevel ll = levels[li];
                LevelData d = datas[li];
                Sim sim = new Sim(cfg, d, ll.Spec);
                // star/gem inside a gong's swept disc
                int pickupInGong = 0, gongInPlatform = 0; double minGapX = 99; string minInfo = "";
                for (int k = 0; k < d.Pickups.Length; k++)
                {
                    Pickup pk = d.Pickups[k];
                    for (int g = 0; g < d.Hazards.Length; g++)
                    {
                        Hazard h = d.Hazards[g];
                        if (Math.Abs(D(h.Y) - D(pk.Y)) > D(h.Amplitude) + 3) continue;
                        bool hit = false;
                        for (int t = 0; t < h.Period && !hit; t += 2)
                        {
                            Fx gx, gy; sim.HazardPosition(g, t, out gx, out gy);
                            double dx = D(gx) - D(pk.X), dy = D(gy) - D(pk.Y);
                            if (Math.Sqrt(dx * dx + dy * dy) < D(h.Radius) + 0.45 + 0.3) hit = true;
                        }
                        if (hit) { pickupInGong++; output.WriteLine(ll.Id + " " + pk.Kind + " #" + pk.Id + " at " + D(pk.X).ToString("F2") + "," + D(pk.Y).ToString("F2") + " is inside gong#" + g + " swing"); break; }
                    }
                }
                for (int g = 0; g < d.Hazards.Length; g++)
                {
                    Hazard h = d.Hazards[g];
                    for (int i = 0; i < d.Platforms.Length; i++)
                    {
                        Platform p = d.Platforms[i];
                        if (D(p.Width) >= 9) continue;
                        // gong disc crossing the platform slab (surface +-0.2) while above/below a wide span
                        bool over = false;
                        for (int t = 0; t < h.Period && !over; t += 2)
                        {
                            Fx gx, gy; sim.HazardPosition(g, t, out gx, out gy);
                            double cy = Math.Max(D(p.Y) - 0.25, Math.Min(D(gy), D(p.Y)));
                            double cx = Math.Max(D(p.X) - D(p.Width) / 2, Math.Min(D(gx), D(p.X) + D(p.Width) / 2));
                            double dx = D(gx) - cx, dy = D(gy) - cy;
                            if (Math.Sqrt(dx * dx + dy * dy) < D(h.Radius) * 0.6) over = true;
                        }
                        if (over) { gongInPlatform++; output.WriteLine(ll.Id + " gong#" + g + " passes through platform #" + p.Id + " row " + p.Row + " x=" + D(p.X).ToString("F2") + " y=" + D(p.Y).ToString("F2")); }
                    }
                }
                for (int i = 0; i < d.Platforms.Length; i++)
                    for (int j = i + 1; j < d.Platforms.Length && D(d.Platforms[j].Y) - D(d.Platforms[i].Y) < 1.5; j++)
                    {
                        Platform a = d.Platforms[i], b = d.Platforms[j];
                        if (D(a.Width) >= 9 || D(b.Width) >= 9) continue;
                        double gap = Math.Abs(D(a.X) - D(b.X)) - D(a.Width) / 2 - D(b.Width) / 2 - D(a.Amplitude) - D(b.Amplitude);
                        if (gap < minGapX) { minGapX = gap; minInfo = "#" + a.Id + " " + a.Kind + " / #" + b.Id + " " + b.Kind + " row " + a.Row + " dy=" + (D(b.Y) - D(a.Y)).ToString("F2"); }
                    }
                bad += pickupInGong + gongInPlatform;
                output.WriteLine(ll.Id + " pickupsInGong=" + pickupInGong + " gongThroughPlatform=" + gongInPlatform + " minSameRowGap=" + minGapX.ToString("F2") + " " + minInfo);
            }
            Assert.Equal(0, bad);
        }
    }
}
