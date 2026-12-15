using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using static FluffyClimbers.Simulation.Tests.SimTestKit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// The five region rows (data) for <see cref="RegionPlatformTheory"/>. Every region quirk of the old Region1-5PlatformTests lives here: the special-kind predicate, the caps,
    /// the seed counts, the expected kind counts, the verbatim set / no-wall / other-region asserts and the per-kind placement rules.
    /// </summary>
    public static class RegionQuirkRows
    {
        private static readonly object Gate = new object();
        private static RegionQuirks[] all;

        public static RegionQuirks[] All
        {
            get
            {
                lock (Gate)
                {
                    if (all == null) all = new[] { Region1(), Region2(), Region3(), Region4(), Region5() };
                    return all;
                }
            }
        }

        public static RegionQuirks For(int region) { return All[region - 1]; }

        /// <summary>xunit MemberData: one row per region.</summary>
        public static IEnumerable<object[]> Rows()
        {
            foreach (RegionQuirks q in All) yield return new object[] { q };
        }

        // ------------------------------------------------------------------ region 1 (Meadow Springs, bounce flowers)

        private static RegionQuirks Region1()
        {
            return new RegionQuirks
            {
                Region = 1, Signature = SignatureKind.BounceFlowers, EndlessOffset = Fx.Zero,
                // region 1 generics since 2026-11-10
                IsSpecial = k => PlatformKinds.IsRegion1New(k) || k == PlatformKind.Bounce || k == PlatformKind.Crumble || k == PlatformKind.Moving,
                PlacementMinLevel = 2, DemandingRules = false, HazardCapPercent = 30, LaunchCapPercent = 30,
                MustBePlaced = new[] { PlatformKind.Bounce },
                BotSeeds = 10, ClearGhostForAttempts = true, EndlessBotSeeds = 6,
                AllocationLevel = 24, AllocationMustContain = k => k == PlatformKind.DragonflyDart || k == PlatformKind.DewdropMirrorLeaf,
                // all seven new platforms + Dragonfly Dart, Dewdrop Mirror Leaf and Clover Swap, the flower and the two generics (Crumble, Moving)
                EndlessSeenCount = 13, EndlessDemandingRules = false,
                PlatformRule = (c, bad) =>
                {
                    Platform p = c.Platform; SimConfig cfg = c.Cfg; LevelData d = c.Data; LoadedLevel ll = c.Level; int i = c.Seed;
                    if (!PlatformKinds.IsRegion1New(p.Kind)) return;
                    if (p.Kind == PlatformKind.ThornBush && p.Width < cfg.ThornMinWidth) bad.Add(ll.Id + ": thorn bush narrower than " + cfg.ThornMinWidth);
                    if (p.Kind == PlatformKind.WindPetal && p.Width < cfg.WindMinWidth) bad.Add(ll.Id + ": wind petal narrower than " + cfg.WindMinWidth);
                    if (p.Kind == PlatformKind.ThornBush && p.Dir == 0) bad.Add(ll.Id + ": thorn without side");
                    if (p.Kind == PlatformKind.Dandelion && p.Dir == 0) bad.Add(ll.Id + ": dandelion without direction");
                    if (p.Kind == PlatformKind.WindPetal && p.Dir == 0) bad.Add(ll.Id + ": wind petal without direction");
                    if (p.Kind == PlatformKind.HiveLift)
                    {
                        Fx below = FirstYOfRow(d, p.Row - 1), above = FirstYOfRow(d, p.Row + 1);
                        if (p.Y - below < cfg.HiveGapMin - Fx.FromRatio(1, 100) || p.Y - below > cfg.NormalGapMax - cfg.HiveBobAmplitude + Fx.FromRatio(1, 100)) bad.Add(ll.Id + " seed " + i + ": hive gap below " + D(p.Y - below).ToString("F2"));
                        if (above.Raw != 0 && (above - p.Y < cfg.HiveGapMin - Fx.FromRatio(1, 100) || above - p.Y > cfg.NormalGapMax - cfg.HiveBobAmplitude + Fx.FromRatio(1, 100))) bad.Add(ll.Id + " seed " + i + ": hive gap above " + D(above - p.Y).ToString("F2"));
                    }
                    if (p.Kind == PlatformKind.Dandelion)
                    {
                        // the next row sits where the arrow points
                        Platform next = d.Platforms.FirstOrDefault(q => q.Row == p.Row + 1);
                        if (next.Id != 0 && (next.X - p.X) * p.Dir < Fx.FromRatio(9, 10) && next.Width <= Fx.FromInt(4))
                            bad.Add(ll.Id + " seed " + i + ": platform after the dandelion is not in the arrow direction (dx " + D(next.X - p.X).ToString("F2") + " dir " + p.Dir + ")");
                    }
                },
                OtherRegionChecks = q =>
                {
                    string root = ContentLoader.FindRoot();
                    if (root == null) return;
                    SimConfig cfg = new SimConfig();
                    foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, 2, 5))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion1New(p.Kind), ll.Id + " has " + p.Kind);
                },
            };
        }

        // ------------------------------------------------------------------ region 2 (Mushroom Grove, bounce caps)

        private static RegionQuirks Region2()
        {
            return new RegionQuirks
            {
                Region = 2, Signature = SignatureKind.BounceCaps, EndlessOffset = Fx.Zero,
                IsSpecial = k => PlatformKinds.IsRegion2New(k) || k == PlatformKind.BounceCap || k == PlatformKind.Crumble || k == PlatformKind.Slippery,
                HazardCapPercent = 40, LaunchCapPercent = 30, DemandingCapPercent = 30,
                MustBePlaced = new[] { PlatformKind.BounceCap, PlatformKind.Crumble, PlatformKind.Slippery },
                MustNotBePlaced = new[] { PlatformKind.FairyRing },   // Fairy Ring is removed from region 2 (owner 2026-11-25)
                // eight new platforms (six + Teeter Cap, Fog Puff Drift of Final Change 6) (Fairy Ring removed 2026-11-25), the cap and the two generics appear
                EndlessSeenCount = 11,
                PlatformRule = (c, bad) =>
                {
                    Platform p = c.Platform; SimConfig cfg = c.Cfg; LevelData d = c.Data; LoadedLevel ll = c.Level; int i = c.Seed;
                    if (p.Kind == PlatformKind.FairyRing)
                    {
                        if (p.Width < Fx.FromRatio(44, 10)) bad.Add(ll.Id + ": fairy ring narrower than 4.4 (" + D(p.Width) + ")");
                        if (p.Amplitude < Fx.FromRatio(6, 10) || p.Amplitude > Fx.FromRatio(8, 10)) bad.Add(ll.Id + ": hole half width " + D(p.Amplitude));
                        if (p.Width / 2 - p.Amplitude < Fx.FromRatio(14, 10)) bad.Add(ll.Id + ": a ring half is narrower than 1.4 u");
                    }
                    if (p.Kind == PlatformKind.OrbitCap)
                    {
                        if (p.Period != cfg.OrbitPeriodTicks) bad.Add(ll.Id + ": orbit period " + p.Period);
                        if (p.X - p.Width / 2 - p.Amplitude < Fx.Zero || p.X + p.Width / 2 + p.Amplitude > cfg.ScreenWidth) bad.Add(ll.Id + ": orbit lap leaves the walls");
                    }
                    if (p.Kind == PlatformKind.SporePop && p.Dir == 0) bad.Add(ll.Id + ": spore pop without direction");
                    if (p.Kind == PlatformKind.SporePop && (p.X < cfg.ScreenWidth / 2 ? p.Dir != 1 : p.Dir != -1)) bad.Add(ll.Id + ": spore pop does not point to the middle");
                    if (p.Kind == PlatformKind.SproutLift || p.Kind == PlatformKind.OrbitCap)
                    {
                        Fx lo = p.Kind == PlatformKind.SproutLift ? cfg.HiveGapMin : cfg.OrbitGapMin;
                        Fx hi = p.Kind == PlatformKind.SproutLift ? cfg.NormalGapMax : cfg.NormalGapMax - cfg.OrbitAmplitudeY;
                        Fx tol = Fx.FromRatio(1, 100);
                        Fx below = FirstYOfRow(d, p.Row - 1), above = FirstYOfRow(d, p.Row + 1);
                        if (p.Y - below < lo - tol || p.Y - below > hi + tol) bad.Add(ll.Id + " seed " + i + ": " + p.Kind + " gap below " + D(p.Y - below).ToString("F2"));
                        if (above.Raw != 0 && (above - p.Y < lo - tol || above - p.Y > hi + tol)) bad.Add(ll.Id + " seed " + i + ": " + p.Kind + " gap above " + D(above - p.Y).ToString("F2"));
                    }
                },
                SetChecks = q =>
                {
                    PlatformKind[] set = RegionPlatformSets.For(SignatureKind.BounceCaps);
                    Assert.Equal(8, set.Length);   // Fairy Ring (18) was removed from the plans 2026-11-25 (enum value and rules stay for old data); Final Change 6 added Teeter Cap, Fog Puff Drift (47, 48); Spore Funnel (49) was removed 2026-11-26
                    Assert.DoesNotContain(PlatformKind.FairyRing, set);
                    Assert.All(set, k => Assert.True(PlatformKinds.IsRegion2New(k)));
                    Assert.Equal(new[] { PlatformKind.Crumble, PlatformKind.Slippery }, RegionPlatformSets.GenericsFor(SignatureKind.BounceCaps));
                    Assert.Equal(new[] { PlatformKind.Crumble, PlatformKind.Moving }, RegionPlatformSets.GenericsFor(SignatureKind.BounceFlowers));   // region 1 got two gentle generics (owner 2026-11-10)
                    Assert.Equal(11, RegionPlatformSets.For(SignatureKind.StickyGum).Length);   // region 4 has its own set since D5 (+ the four of Final Change 6)
                    Assert.Equal(11, RegionPlatformSets.For(SignatureKind.SwingingGongs).Length);   // region 5: seven kinds (Region5PlatformTests) + the four of Final Change 6
                    Assert.True(PlatformKinds.IsHazardType(PlatformKind.DizzySpores) && PlatformKinds.IsHazardType(PlatformKind.SporePop));
                    Assert.True(PlatformKinds.IsDemanding(PlatformKind.FairyRing) && PlatformKinds.IsDemanding(PlatformKind.OrbitCap));
                    // the enum values of regions 1 and 2 are stable
                    Assert.Equal(14, (int)PlatformKind.Seesaw);
                    Assert.Equal(15, (int)PlatformKind.SquishCap);
                    Assert.Equal(21, (int)PlatformKind.SporePop);
                },
                OtherRegionChecks = q =>
                {
                    string root = ContentLoader.FindRoot();
                    if (root == null) return;
                    SimConfig cfg = new SimConfig();
                    foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, 4, 5))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion2New(p.Kind), ll.Id + " has " + p.Kind);
                    foreach (LoadedLevel ll in Region(2))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion1New(p.Kind), ll.Id + " has " + p.Kind);
                },
            };
        }

        // ------------------------------------------------------------------ region 3 (Sunny Beach, drifting platforms)

        private static RegionQuirks Region3()
        {
            return new RegionQuirks
            {
                Region = 3, Signature = SignatureKind.DriftingPlatforms, EndlessOffset = Fx.Zero,
                IsSpecial = k => PlatformKinds.IsRegion3New(k) || k == PlatformKind.Moving || k == PlatformKind.Crumble || k == PlatformKind.Vanishing,
                HazardCapPercent = 40, LaunchCapPercent = 30, DemandingCapPercent = 30,   // owner 2026-12-01: equal split between the categories
                MustBePlaced = new[] { PlatformKind.Moving, PlatformKind.Crumble, PlatformKind.Vanishing },
                // eleven new platforms (seven + the four Final Change 6 kinds), the drifting platform and the two generics appear
                EndlessSeenCount = 14,
                RowRule = (c, bad) =>
                {
                    if (c.Kind == PlatformKind.SurfBoostWave && c.Spec.Goal.Type == GoalType.NoWallBounce) bad.Add(c.Tag + ": surf boost in a no-wall-bounce level");
                },
                PlatformRule = (c, bad) =>
                {
                    Platform p = c.Platform; SimConfig cfg = c.Cfg; LevelData d = c.Data; LoadedLevel ll = c.Level; int i = c.Seed;
                    if (p.Kind == PlatformKind.SurfBoostWave)
                    {
                        if (p.Width < Fx.FromInt(3)) bad.Add(ll.Id + ": surf wave narrower than 3 (" + D(p.Width) + ")");
                        if (p.Dir == 0 || (p.X != cfg.ScreenWidth / 2 && p.Dir != (p.X < cfg.ScreenWidth / 2 ? 1 : -1))) bad.Add(ll.Id + ": surf wave does not point to the middle");
                    }
                    if (p.Kind == PlatformKind.SandcastleStep)
                    {
                        if (p.Width < (ll.Spec.LevelIndex <= cfg.SandcastleNarrowMaxLevel ? cfg.SandcastleMinWidth : Fx.FromInt(3))) bad.Add(ll.Id + ": sandcastle narrower than " + D(cfg.SandcastleMinWidth) + " (" + D(p.Width) + ")");   // 2 u since Quick Fixes 2
                        if (p.Dir == 0 || p.Amplitude != cfg.SandcastleRise) bad.Add(ll.Id + ": sandcastle without riser or side");
                        Fx below = FirstYOfRow(d, p.Row - 1);
                        if (p.Y - below > cfg.NormalGapMax - cfg.SandcastleRise + Fx.FromRatio(1, 100)) bad.Add(ll.Id + " seed " + i + ": sandcastle climb gap " + D(p.Y - below).ToString("F2"));
                    }
                    if (p.Kind == PlatformKind.TurtleShuttle)
                    {
                        if (p.Period <= 2 * cfg.TurtlePauseTicks) bad.Add(ll.Id + ": turtle period " + p.Period);
                        if (p.X - p.Width / 2 - p.Amplitude < Fx.Zero || p.X + p.Width / 2 + p.Amplitude > cfg.ScreenWidth) bad.Add(ll.Id + ": turtle path leaves the walls");
                        if (p.Amplitude * 2 < cfg.MoverMinLane) bad.Add(ll.Id + ": turtle glide too short " + D(p.Amplitude));
                    }
                    if (p.Kind == PlatformKind.PufferfishPad && p.Width < cfg.PufferMinWidth) bad.Add(ll.Id + ": puffer narrower than 3");
                    if (p.Kind == PlatformKind.ClamShellPad && p.Phase >= cfg.ClamCycleTicks) bad.Add(ll.Id + ": clam phase");
                    if (p.Kind == PlatformKind.SinkingRaft)
                    {
                        Fx lo = cfg.HiveGapMin, hi = cfg.NormalGapMax - cfg.RaftSinkDepth, tol = Fx.FromRatio(1, 100);
                        Fx below = FirstYOfRow(d, p.Row - 1), above = FirstYOfRow(d, p.Row + 1);
                        if (p.Y - below < lo - tol || p.Y - below > hi + tol) bad.Add(ll.Id + " seed " + i + ": raft gap below " + D(p.Y - below).ToString("F2"));
                        if (above.Raw != 0 && (above - p.Y < lo - tol || above - p.Y > hi + tol)) bad.Add(ll.Id + " seed " + i + ": raft gap above " + D(above - p.Y).ToString("F2"));
                    }
                },
                SetChecks = q =>
                {
                    PlatformKind[] set = RegionPlatformSets.For(SignatureKind.DriftingPlatforms);
                    Assert.Equal(11, set.Length);   // 7 + the four Final Change 6 kinds (Region3NewPlatformTests)
                    Assert.All(set, k => Assert.True(PlatformKinds.IsRegion3New(k)));
                    Assert.Equal(new[] { PlatformKind.Crumble, PlatformKind.Vanishing }, RegionPlatformSets.GenericsFor(SignatureKind.DriftingPlatforms));
                    Assert.Equal(11, RegionPlatformSets.For(SignatureKind.StickyGum).Length);   // region 4 has its own set since D5
                    Assert.Equal(11, RegionPlatformSets.For(SignatureKind.SwingingGongs).Length);   // region 5 got its seven kinds (Region5PlatformTests)
                    LevelSpec spec = Region(3).First(l => l.Spec.LevelIndex == 5).Spec;
                    PlatformKind[] options = SpecialPlatforms.Options(spec, PlatformKind.Moving);
                    Assert.Equal(15, options.Length);   // 11 new + drifting twice + Crumble + Vanishing
                    Assert.Equal(2, options.Count(k => k == PlatformKind.Moving));
                    Assert.Equal(1, options.Count(k => k == PlatformKind.Crumble));
                    Assert.Equal(1, options.Count(k => k == PlatformKind.Vanishing));
                    Assert.True(PlatformKinds.IsHazardType(PlatformKind.KelpTangle) && PlatformKinds.IsHazardType(PlatformKind.PufferfishPad));
                    Assert.True(PlatformKinds.IsDemanding(PlatformKind.SinkingRaft) && PlatformKinds.IsDemanding(PlatformKind.TurtleShuttle));
                    Assert.True(PlatformKinds.IsLaunch(PlatformKind.ClamShellPad));
                    Assert.Equal(21, (int)PlatformKind.SporePop);
                    Assert.Equal(22, (int)PlatformKind.SurfBoostWave);
                    Assert.Equal(23, (int)PlatformKind.SandcastleStep);
                    Assert.Equal(24, (int)PlatformKind.ClamShellPad);
                    Assert.Equal(25, (int)PlatformKind.SinkingRaft);
                    Assert.Equal(26, (int)PlatformKind.TurtleShuttle);
                    Assert.Equal(27, (int)PlatformKind.KelpTangle);
                    Assert.Equal(28, (int)PlatformKind.PufferfishPad);
                },
                NoWallChecks = q =>
                {
                    List<LoadedLevel> levels = Region(3);
                    LoadedLevel lvl7 = levels.First(l => l.Spec.Goal.Type == GoalType.NoWallBounce);   // the No Wall Touch level of the region (Final Change 1: the approved placement, SpecialLevelTests)
                    Assert.Equal(SpecialLevelType.NoWallTouch, SpecialLevels.TypeOf(lvl7.Spec));
                    Assert.DoesNotContain(PlatformKind.SurfBoostWave, SpecialPlatforms.Options(lvl7.Spec, PlatformKind.Moving));
                    SimConfig cfg = new SimConfig();
                    for (int i = 0; i < 30; i++)
                        foreach (Platform p in LevelBuilder.Build(cfg, lvl7.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i))).Platforms)
                            Assert.NotEqual(PlatformKind.SurfBoostWave, p.Kind);
                    // other levels do have it
                    Assert.Contains(PlatformKind.SurfBoostWave, SpecialPlatforms.Options(levels.First(l => l.Spec.LevelIndex == 6).Spec, PlatformKind.Moving));
                },
                OtherRegionChecks = q =>
                {
                    string root = ContentLoader.FindRoot();
                    if (root == null) return;
                    SimConfig cfg = new SimConfig();
                    foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, 4, 5))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion3New(p.Kind), ll.Id + " has " + p.Kind);
                    foreach (LoadedLevel ll in Region(3))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion1New(p.Kind) || PlatformKinds.IsRegion2New(p.Kind) || p.Kind == PlatformKind.BounceCap, ll.Id + " has " + p.Kind);
                },
            };
        }

        // ------------------------------------------------------------------ region 4 (Candy Canyon, sticky gum)

        private static RegionQuirks Region4()
        {
            return new RegionQuirks
            {
                Region = 4, Signature = SignatureKind.StickyGum, EndlessOffset = Fx.Zero,
                IsSpecial = k => PlatformKinds.IsRegion4New(k) || k == PlatformKind.Sticky || k == PlatformKind.Crumble || k == PlatformKind.Slippery,
                HazardCapPercent = 30, DemandingCapPercent = 30,
                MustBePlaced = new[] { PlatformKind.Sticky, PlatformKind.Crumble, PlatformKind.Slippery },
                EndlessBotSeeds = 20,
                // eleven new platforms (seven + the four of Final Change 6), the sticky signature and the two generics appear
                EndlessSeenCount = 14,
                RowRule = (c, bad) =>
                {
                    PlatformKind k = c.Kind, below = c.Below; string tag = c.Tag;
                    if (k == PlatformKind.TaffyStretch && below == PlatformKind.Sticky) bad.Add(tag + ": taffy right after sticky gum");
                    if (k == PlatformKind.Sticky && below == PlatformKind.TaffyStretch) bad.Add(tag + ": sticky gum right after taffy");
                    if (PlatformKinds.IsLaunch(k)) bad.Add(tag + ": region 4 has no launchers");
                    if (k == PlatformKind.PinwheelGust && c.Spec.Goal.Type == GoalType.NoWallBounce) bad.Add(tag + ": pinwheel in a no-wall-bounce level");
                },
                PlatformRule = (c, bad) =>
                {
                    Platform p = c.Platform; SimConfig cfg = c.Cfg; LevelData d = c.Data; LoadedLevel ll = c.Level; int i = c.Seed;
                    Fx reach = p.Width / 2 + (p.Kind == PlatformKind.TaffyStretch || p.Kind == PlatformKind.JellyWobble ? p.Amplitude : Fx.Zero);
                    if (PlatformKinds.IsRegion4New(p.Kind) && (p.X - reach < Fx.Zero || p.X + reach > cfg.ScreenWidth)) bad.Add(ll.Id + " seed " + i + ": " + p.Kind + " leaves the walls at its widest / wobble");
                    if (p.Kind == PlatformKind.CandyBowl && (p.Width < Fx.FromInt(2) || p.Width > Fx.FromInt(8))) bad.Add(ll.Id + ": bowl width " + D(p.Width));
                    if (p.Kind == PlatformKind.FizzVent && (p.Width < Fx.FromInt(2) || p.Width > Fx.FromInt(4))) bad.Add(ll.Id + ": vent width " + D(p.Width));
                    if (p.Kind == PlatformKind.LicoriceBelt)
                    {
                        if (p.Width < Fx.FromInt(3)) bad.Add(ll.Id + ": belt narrower than 3 (" + D(p.Width) + ")");
                        if (p.Dir == 0) bad.Add(ll.Id + ": belt without Dir");
                        Platform next = FirstOfRow(d, p.Row + 1);
                        if (next.Row == p.Row + 1 && (next.X - p.X) * p.Dir > Fx.FromRatio(5, 100)) bad.Add(ll.Id + " seed " + i + " row " + p.Row + ": belt carries TOWARD the next platform");
                    }
                    if (p.Kind == PlatformKind.TaffyStretch)
                    {
                        if (p.Width != cfg.TaffyMinWidth) bad.Add(ll.Id + ": taffy width " + D(p.Width));
                        if (p.Period != cfg.TaffyPeriodTicks) bad.Add(ll.Id + ": taffy period " + p.Period);
                        if (p.Amplitude > cfg.TaffyAmplitude) bad.Add(ll.Id + ": taffy stretch too long");
                    }
                    if (p.Kind == PlatformKind.JellyWobble)
                    {
                        if (p.Width < cfg.JellyMinWidth) bad.Add(ll.Id + ": jelly narrower than 3 (" + D(p.Width) + ")");
                        if (p.Amplitude > cfg.JellyAmplitude) bad.Add(ll.Id + ": jelly wobble too big");
                    }
                    if (p.Kind == PlatformKind.PinwheelGust)
                    {
                        if (p.Width < Fx.FromInt(2) || p.Width > Fx.FromInt(4)) bad.Add(ll.Id + ": pinwheel width " + D(p.Width));
                        if (p.X < cfg.ScreenWidth / 2 ? p.Dir != 1 : p.Dir != -1) bad.Add(ll.Id + ": pinwheel does not push to the middle");
                    }
                },
                EndlessRowRule = (kinds, r) =>
                {
                    PlatformKind k = kinds[r];
                    if (k == PlatformKind.TaffyStretch) Assert.NotEqual(PlatformKind.Sticky, kinds[r - 1]);
                    if (k == PlatformKind.Sticky) Assert.NotEqual(PlatformKind.TaffyStretch, kinds[r - 1]);
                },
                EndlessLevelRule = (d, cfg) =>
                {
                    // the belt carries away from the next platform in endless too
                    foreach (Platform p in d.Platforms)
                    {
                        if (p.Kind != PlatformKind.LicoriceBelt || p.Row >= 319) continue;
                        Platform next = FirstOfRow(d, p.Row + 1);
                        Assert.False((next.X - p.X) * p.Dir > Fx.FromRatio(5, 100), "endless belt row " + p.Row + " carries toward the next platform");
                    }
                },
                SetChecks = q =>
                {
                    PlatformKind[] set = RegionPlatformSets.For(SignatureKind.StickyGum);
                    Assert.Equal(11, set.Length);   // the seven of doc 30 + the four of Final Change 6 (Region4NewPlatformTests)
                    Assert.All(set, k => Assert.True(PlatformKinds.IsRegion4New(k) && PlatformKinds.IsRegionNew(k)));
                    Assert.Equal(new[] { PlatformKind.Crumble, PlatformKind.Slippery }, RegionPlatformSets.GenericsFor(SignatureKind.StickyGum));
                    Assert.Equal(11, RegionPlatformSets.For(SignatureKind.SwingingGongs).Length);   // region 5: its seven kinds (Region5PlatformTests) + the four of Final Change 6
                    LevelSpec spec = Region(4).First(l => l.Spec.LevelIndex == 5).Spec;
                    PlatformKind[] options = SpecialPlatforms.Options(spec, PlatformKind.Sticky);
                    Assert.Equal(14, options.Length);   // 11 new + Sticky + Crumble + Slippery
                    Assert.Equal(1, options.Count(k => k == PlatformKind.Sticky));
                    Assert.Equal(1, options.Count(k => k == PlatformKind.Crumble));
                    Assert.Equal(1, options.Count(k => k == PlatformKind.Slippery));
                    Assert.True(PlatformKinds.IsHazardType(PlatformKind.JellyWobble) && PlatformKinds.IsHazardType(PlatformKind.PinwheelGust));
                    Assert.True(PlatformKinds.IsDemanding(PlatformKind.LicoriceBelt) && PlatformKinds.IsDemanding(PlatformKind.TaffyStretch));
                    Assert.False(PlatformKinds.IsLaunch(PlatformKind.FizzVent) || PlatformKinds.IsHazardType(PlatformKind.CandyBowl));
                    Assert.Equal(28, (int)PlatformKind.PufferfishPad);
                    Assert.Equal(29, (int)PlatformKind.CandyBowl);
                    Assert.Equal(30, (int)PlatformKind.FlossGlide);
                    Assert.Equal(31, (int)PlatformKind.FizzVent);
                    Assert.Equal(32, (int)PlatformKind.LicoriceBelt);
                    Assert.Equal(33, (int)PlatformKind.TaffyStretch);
                    Assert.Equal(34, (int)PlatformKind.JellyWobble);
                    Assert.Equal(35, (int)PlatformKind.PinwheelGust);
                },
                NoWallChecks = q =>
                {
                    List<LoadedLevel> levels = Region(4);
                    LoadedLevel lvl7 = levels.First(l => l.Spec.Goal.Type == GoalType.NoWallBounce);   // the No Wall Touch level of the region (Final Change 1: the approved placement, SpecialLevelTests)
                    Assert.Equal(SpecialLevelType.NoWallTouch, SpecialLevels.TypeOf(lvl7.Spec));
                    Assert.DoesNotContain(PlatformKind.PinwheelGust, SpecialPlatforms.Options(lvl7.Spec, PlatformKind.Sticky));
                    SimConfig cfg = new SimConfig();
                    for (int i = 0; i < 30; i++)
                        foreach (Platform p in LevelBuilder.Build(cfg, lvl7.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(i))).Platforms)
                            Assert.NotEqual(PlatformKind.PinwheelGust, p.Kind);
                    Assert.Contains(PlatformKind.PinwheelGust, SpecialPlatforms.Options(levels.First(l => l.Spec.LevelIndex == 6).Spec, PlatformKind.Sticky));
                },
                OtherRegionChecks = q =>
                {
                    string root = ContentLoader.FindRoot();
                    if (root == null) return;
                    SimConfig cfg = new SimConfig();
                    foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, 1, 3))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion4New(p.Kind), ll.Id + " has " + p.Kind);
                    foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, 5, 5))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion4New(p.Kind), ll.Id + " has " + p.Kind);
                    foreach (LoadedLevel ll in Region(4))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion1New(p.Kind) || PlatformKinds.IsRegion2New(p.Kind) || PlatformKinds.IsRegion3New(p.Kind) || p.Kind == PlatformKind.BounceCap || p.Kind == PlatformKind.Moving || p.Kind == PlatformKind.Vanishing || p.Kind == PlatformKind.Bounce, ll.Id + " has " + p.Kind);
                },
            };
        }

        // ------------------------------------------------------------------ region 5 (Zen Mountain, swinging gongs)

        private static RegionQuirks Region5()
        {
            return new RegionQuirks
            {
                Region = 5, Signature = SignatureKind.SwingingGongs, EndlessOffset = Fx.FromRatio(345, 10000),
                IsSpecial = k => PlatformKinds.IsRegion5New(k) || k == PlatformKind.Moving || k == PlatformKind.Vanishing,
                HazardCapPercent = 30, DemandingCapPercent = 30, ZoneBansVanishing = true,
                MustBePlaced = new[] { PlatformKind.Moving, PlatformKind.Vanishing },
                EndlessBotSeeds = 20,
                // eleven new platforms (seven of doc 30 + four Final Change 6) and the two generics appear
                EndlessSeenCount = 13,
                PlatformRule = (c, bad) =>
                {
                    Platform p = c.Platform; SimConfig cfg = c.Cfg; LevelData d = c.Data; LoadedLevel ll = c.Level; int i = c.Seed; LevelSpec spec = c.Spec;
                    Fx reach = p.Width / 2 + (p.Kind == PlatformKind.SwingPlank || p.Kind == PlatformKind.LanternLift ? p.Amplitude : Fx.Zero);
                    if (PlatformKinds.IsRegion5New(p.Kind) && (p.X - reach < Fx.Zero || p.X + reach > cfg.ScreenWidth)) bad.Add(ll.Id + " seed " + i + ": " + p.Kind + " leaves the walls at its widest swing");
                    if (p.Kind == PlatformKind.BambooFlick)
                    {
                        if (p.Width != cfg.FlickWidth && p.Width != Fx.FromInt(2)) bad.Add(ll.Id + ": flick width " + D(p.Width));
                        if (p.Dir == 0 || (p.X != cfg.ScreenWidth / 2 && p.Dir != (p.X < cfg.ScreenWidth / 2 ? 1 : -1))) bad.Add(ll.Id + ": flick does not fling to the middle");
                        Platform next = FirstOfRow(d, p.Row + 1);
                        if (next.Row == p.Row + 1)
                        {
                            Fx gap = next.Y - p.Y;
                            if (gap < cfg.FlickGapMin - F(1) || gap > cfg.FlickGapMax + F(1)) bad.Add(ll.Id + " seed " + i + " row " + p.Row + ": gap above a flick " + D(gap));
                            if ((next.X - p.X) * p.Dir <= Fx.Zero) bad.Add(ll.Id + " seed " + i + " row " + p.Row + ": the platform after a flick is not in its direction");
                            Fx dx = Fx.Abs(next.X - p.X);
                            if (dx > cfg.FlickNextDxMax + F(1)) bad.Add(ll.Id + " seed " + i + " row " + p.Row + ": platform after a flick too far (" + D(dx) + ")");
                        }
                    }
                    if (p.Kind == PlatformKind.LanternLift && (p.Width < Fx.FromInt(2) || p.Width > Fx.FromInt(5))) bad.Add(ll.Id + ": lantern width " + D(p.Width));
                    if (p.Kind == PlatformKind.LanternLift && p.Amplitude > cfg.PathRun) bad.Add(ll.Id + ": lantern sway too big");
                    if (p.Kind == PlatformKind.KoiStone && p.Width < Fx.FromInt(2)) bad.Add(ll.Id + ": koi stone narrower than 2 (" + D(p.Width) + ")");
                    if (p.Kind == PlatformKind.SwingPlank)
                    {
                        if (p.Period < cfg.PlankMinPeriodTicks) bad.Add(ll.Id + ": plank period " + p.Period);
                        if (p.Amplitude * 2 < cfg.MoverMinLane) bad.Add(ll.Id + ": plank swing too short");
                        if (p.Width < Fx.FromInt(2) || p.Width > Fx.FromInt(6)) bad.Add(ll.Id + ": plank width " + D(p.Width));
                    }
                    if (p.Kind == PlatformKind.PagodaRidge && (p.Width < F(200) || p.Width > F(450))) bad.Add(ll.Id + ": ridge width " + D(p.Width));
                    if (p.Kind == PlatformKind.MalletSmash)
                    {
                        if (p.Width < F(300)) bad.Add(ll.Id + ": mallet platform narrower than 3 (" + D(p.Width) + ")");
                        if (p.X < cfg.ScreenWidth / 2 ? p.Dir != -1 : p.Dir != 1) bad.Add(ll.Id + ": mallet not at the wall end");
                    }
                    if (p.Kind == PlatformKind.RollingLog && ((p.Width != cfg.LogPlatformWidth && p.Width != cfg.LogMinWidth) || p.Period != cfg.LogPeriodTicks)) bad.Add(ll.Id + ": log track " + D(p.Width) + " period " + p.Period);
                    if (PlatformKinds.IsRegion5New(p.Kind) && spec.Goal.Type == GoalType.NoWallBounce && p.Kind == PlatformKind.BambooFlick && (p.X < F(150) || p.X > F(850))) { /* fine: the flick goes toward the middle */ }
                },
                LayoutRule = (c, bad) =>
                {
                    SimConfig cfg = c.Cfg; LevelData d = c.Data; LoadedLevel ll = c.Level; int i = c.Seed;
                    // gaps next to the rising kinds (a Flick below a lantern keeps its own 2.0 to 2.2 u gap: the flick flight peaks at 2.76 u, and nothing sits above the lantern before it rises)
                    for (int r = 1; r < d.Rows; r++)
                    {
                        Platform a = FirstOfRow(d, r), b = FirstOfRow(d, r + 1);
                        if (a.Row != r || b.Row != r + 1) continue;
                        Fx gap = b.Y - a.Y;
                        if ((a.Kind == PlatformKind.LanternLift || b.Kind == PlatformKind.LanternLift) && a.Kind != PlatformKind.BambooFlick && gap < cfg.LanternGapMin - F(1)) bad.Add(ll.Id + " seed " + i + " row " + r + ": gap next to a lantern " + D(gap));
                        if ((a.Kind == PlatformKind.SwingPlank || b.Kind == PlatformKind.SwingPlank) && gap < cfg.PlankGapMin - F(1)) bad.Add(ll.Id + " seed " + i + " row " + r + ": gap next to a plank " + D(gap));
                    }
                },
                EndlessLevelRule = (d, cfg) =>
                {
                    // the platform after a flick sits in its direction in endless too
                    foreach (Platform p in d.Platforms)
                    {
                        if (p.Kind != PlatformKind.BambooFlick || p.Row >= 319) continue;
                        Platform next = FirstOfRow(d, p.Row + 1);
                        Assert.True((next.X - p.X) * p.Dir > Fx.Zero, "endless flick row " + p.Row + ": the next platform is not in the flick direction");
                        Assert.InRange(D(next.Y - p.Y), 1.99, 2.21);
                    }
                },
                SetChecks = q =>
                {
                    PlatformKind[] set = RegionPlatformSets.For(SignatureKind.SwingingGongs);
                    Assert.Equal(11, set.Length);   // 7 of doc 30 + the four Final Change 6 kinds (Region5NewPlatformTests)
                    Assert.All(set, k => Assert.True(PlatformKinds.IsRegion5New(k) && PlatformKinds.IsRegionNew(k)));
                    Assert.Equal(new[] { PlatformKind.Moving, PlatformKind.Vanishing }, RegionPlatformSets.GenericsFor(SignatureKind.SwingingGongs));
                    LevelSpec spec = Region(5).First(l => l.Spec.LevelIndex == 5).Spec;
                    PlatformKind[] options = SpecialPlatforms.Options(spec, SignatureKinds.PlatformFor(SignatureKind.SwingingGongs));
                    Assert.Equal(13, options.Length);   // 11 new + Moving + Vanishing (the gongs are objects, the signature adds no platform option)
                    Assert.Equal(1, options.Count(k => k == PlatformKind.Moving));
                    Assert.Equal(1, options.Count(k => k == PlatformKind.Vanishing));
                    Assert.Equal(5, options.Count(PlatformKinds.IsHazardType));   // Mallet, Log + Torii Lintel, Incense Mist Bank, Water Bamboo Tipper
                    Assert.Equal(1, options.Count(PlatformKinds.IsLaunch));
                    Assert.Equal(3, options.Count(PlatformKinds.IsDemanding));   // Swing Plank, Pagoda Ridge + Prayer Scroll Runner
                    Assert.True(PlatformKinds.IsHazardType(PlatformKind.MalletSmash) && PlatformKinds.IsHazardType(PlatformKind.RollingLog));
                    Assert.True(PlatformKinds.IsDemanding(PlatformKind.SwingPlank) && PlatformKinds.IsDemanding(PlatformKind.PagodaRidge));
                    Assert.True(PlatformKinds.IsLaunch(PlatformKind.BambooFlick));
                    Assert.False(PlatformKinds.IsLaunch(PlatformKind.LanternLift) || PlatformKinds.IsHazardType(PlatformKind.KoiStone) || PlatformKinds.IsDemanding(PlatformKind.KoiStone));
                    Assert.Equal(35, (int)PlatformKind.PinwheelGust);
                    Assert.Equal(36, (int)PlatformKind.BambooFlick);
                    Assert.Equal(37, (int)PlatformKind.LanternLift);
                    Assert.Equal(38, (int)PlatformKind.KoiStone);
                    Assert.Equal(39, (int)PlatformKind.SwingPlank);
                    Assert.Equal(40, (int)PlatformKind.PagodaRidge);
                    Assert.Equal(41, (int)PlatformKind.MalletSmash);
                    Assert.Equal(42, (int)PlatformKind.RollingLog);
                    Assert.False(PlatformKinds.IsRegion4New(PlatformKind.BambooFlick) || PlatformKinds.IsRegion5New(PlatformKind.PinwheelGust));
                },
                OtherRegionChecks = q =>
                {
                    string root = ContentLoader.FindRoot();
                    if (root == null) return;
                    SimConfig cfg = new SimConfig();
                    foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, 1, 4))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion5New(p.Kind), ll.Id + " has " + p.Kind);
                    foreach (LoadedLevel ll in Region(5))
                        foreach (Platform p in LevelBuilder.Build(cfg, ll.Spec.WithAttemptSeed(RandomLayoutTests.AttemptSeed(1))).Platforms)
                            Assert.False(PlatformKinds.IsRegion1New(p.Kind) || PlatformKinds.IsRegion2New(p.Kind) || PlatformKinds.IsRegion3New(p.Kind) || PlatformKinds.IsRegion4New(p.Kind)
                                || p.Kind == PlatformKind.BounceCap || p.Kind == PlatformKind.Bounce || p.Kind == PlatformKind.Sticky || p.Kind == PlatformKind.Slippery, ll.Id + " has " + p.Kind);
                },
            };
        }
    }
}
