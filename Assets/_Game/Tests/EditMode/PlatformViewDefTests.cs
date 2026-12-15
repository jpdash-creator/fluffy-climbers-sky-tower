using System.Collections.Generic;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// The platform view definition table (refactor RUN-1, RUN-10): pose selection and its order, sorting, art families, tints and the attached-part anchor rule are pinned against the
    /// run view as it was before the table existed (the old switch is copied below as the reference).
    /// </summary>
    public class PlatformViewDefTests
    {
        // The kinds whose painted pieces are poses (the old RunView.PosedKind list).
        static readonly PlatformKind[] OldPosed =
        {
            PlatformKind.SporePop, PlatformKind.ClamShellPad, PlatformKind.PufferfishPad, PlatformKind.LicoriceBelt, PlatformKind.TaffyStretch, PlatformKind.JellyWobble, PlatformKind.PinwheelGust,
            PlatformKind.BambooFlick, PlatformKind.MalletSmash, PlatformKind.DewdropMirrorLeaf, PlatformKind.MoonJellyChain, PlatformKind.MeltingScoop, PlatformKind.CloverSwap,
            PlatformKind.SugarGlassLedge, PlatformKind.SourSprinklerCannon, PlatformKind.WaterBambooTipper, PlatformKind.PrayerScrollRunner
        };

        [Test]
        public void ExactlyTheOldKindsAreHandledAsPosed()
        {
            var expected = new HashSet<PlatformKind>(OldPosed);
            foreach (PlatformKind k in System.Enum.GetValues(typeof(PlatformKind)))
            {
                PlatformViewDef d = FluffyPlatformViews.Of(k);
                Assert.AreEqual(expected.Contains(k), d.Posed, "Posed of " + k);
                if (d.Posed) Assert.AreNotEqual(new PoseFn(PlatformViewDef.NoPose), d.Pose, "a posed kind needs its own pose hook: " + k);
            }
        }

        // ---- the old RunView.PoseOf / PoseWidth, verbatim, as the reference ----
        static float OldPoseWidth(Platform p, int pose)
        {
            if (p.Kind == PlatformKind.MeltingScoop) return pose == 1 ? Mathf.Floor(p.Width.F() * 6.6f + 0.5f) / 10f : (pose == 2 ? 1f : p.Width.F());
            if (p.Kind == PlatformKind.PrayerScrollRunner) return pose == 1 ? Mathf.Floor((p.Width.F() + 1.2f) * 5f + 0.5f) / 10f : (pose == 2 ? 1.2f : p.Width.F());
            if (p.Kind != PlatformKind.TaffyStretch) return p.Width.F();
            float narrow = p.Width.F(), span = 2f * p.Amplitude.F();
            return narrow + span * (pose < 0 ? 0 : pose) / 3f;
        }

        static int OldPoseOf(Sim sim, bool reduced, bool wheel, Platform p, int tick, in SimState s)
        {
            switch (p.Kind)
            {
                case PlatformKind.SporePop: { int ph = sim.SporePopPhase(p.Id, tick, s.CrumbleTick); return ph == 0 ? -1 : (ph == 1 ? 1 : 2); }
                case PlatformKind.ClamShellPad: return sim.ClamOpen(p.Id, tick) ? -1 : 1;
                case PlatformKind.PufferfishPad: { int ph = sim.PufferPhase(p.Id, tick); return ph == 0 ? -1 : (ph == 1 ? 1 : 2); }
                case PlatformKind.LicoriceBelt: return reduced ? -1 : ((tick / 6) % 2 == 0 ? -1 : 1);
                case PlatformKind.PinwheelGust: return wheel ? 1 : -1;
                case PlatformKind.TaffyStretch:
                    {
                        float span = 2f * p.Amplitude.F();
                        int step = span < 0.01f ? 0 : Mathf.RoundToInt((sim.WidthAt(p.Id, tick, s.CrumbleTick).F() - p.Width.F()) / span * 3f);
                        return step <= 0 ? -1 : step;
                    }
                case PlatformKind.JellyWobble: return !reduced && (tick / (sim.Cfg.JellyWaveTicks / 2)) % 2 == 0 ? 1 : -1;
                case PlatformKind.BambooFlick: return s.GroundId == p.Id && tick - s.LandTick < 30 ? 1 : -1;
                case PlatformKind.MalletSmash: return sim.MalletDown(p.Id, tick) ? 1 : -1;
                case PlatformKind.DewdropMirrorLeaf: return sim.WanderMoving(p.Id, tick) ? 1 : -1;
                case PlatformKind.CloverSwap: return p.Mode == 0 && p.Amplitude.Raw != 0 && sim.CloverTelegraph(tick) ? 1 : -1;
                case PlatformKind.MoonJellyChain:
                    {
                        int k = sim.JellyIndexOf(p.Id);
                        return k >= 1 && s.JellyArm == k && s.Tick - s.JellyTick <= sim.Cfg.JellyChainWindowTicks ? 1 : -1;
                    }
                case PlatformKind.MeltingScoop:
                    {
                        float bw = p.Width.F(), cw = sim.WidthAt(p.Id, tick, s.CrumbleTick).F();
                        float mw = OldPoseWidth(p, 1);
                        return Mathf.Abs(cw - bw) <= Mathf.Abs(cw - mw) && Mathf.Abs(cw - bw) <= Mathf.Abs(cw - 1f) ? -1 : (Mathf.Abs(cw - mw) <= Mathf.Abs(cw - 1f) ? 1 : 2);
                    }
                case PlatformKind.SugarGlassLedge: { int side = sim.GlassCrackedSide(p.Id, tick, s.CrumbleTick); return side == 0 ? -1 : (side < 0 ? 1 : 2); }
                case PlatformKind.SourSprinklerCannon: { int sp = sim.SprinklerPose(in p, tick); return sp == 0 ? -1 : sp; }
                case PlatformKind.WaterBambooTipper:
                    {
                        int ph = sim.TipperPhase(p.Id, tick, s.CrumbleTick);
                        if (ph == 1) return 2;
                        if (ph == 2) return 3;
                        return sim.TipperClock(in p, tick) >= sim.Cfg.TipperFillTicks / 2 ? 1 : -1;
                    }
                case PlatformKind.PrayerScrollRunner:
                    {
                        float len = sim.ScrollLength(in p, p.Id, tick, s.CrumbleTick).F();
                        float full = p.Width.F(), half = OldPoseWidth(p, 1), roll = 1.2f;
                        return Mathf.Abs(len - full) <= Mathf.Abs(len - half) && Mathf.Abs(len - full) <= Mathf.Abs(len - roll) ? -1 : (Mathf.Abs(len - half) <= Mathf.Abs(len - roll) ? 1 : 2);
                    }
                default: return 0;
            }
        }

        [Test]
        public void PoseHooksChooseTheSamePoseAsTheOldRunViewAtEveryTick()
        {
            foreach (PlatformKind kind in OldPosed)
            {
                var p = new Platform { Id = 0, Row = 0, Kind = kind, X = Fx.FromInt(5), Y = Fx.FromInt(2), Width = Fx.FromInt(4), Amplitude = Fx.FromRatio(15, 10), Period = 120, Phase = 0, Dir = 1, Mode = 0 };
                var sim = new Sim(new SimConfig(), new[] { p }, Fx.Zero, false);
                PlatformViewDef def = FluffyPlatformViews.Of(kind);
                for (int variant = 0; variant < 2; variant++)
                {
                    foreach (bool reduced in new[] { false, true })
                    {
                        foreach (bool wheel in new[] { false, true })
                        {
                            var env = new PlatformViewEnv(sim, reduced, wheel);
                            for (int tick = 0; tick < 720; tick += 3)
                            {
                                SimState s = sim.NewState();
                                s.Tick = tick;
                                if (variant == 1) { s.GroundId = 0; s.LandTick = tick - 7; s.JellyArm = 1; s.JellyTick = tick - 3; }
                                int expected = OldPoseOf(sim, reduced, wheel, p, tick, in s);
                                int actual = def.Pose(in env, in p, tick, in s);
                                Assert.AreEqual(expected, actual, kind + " tick " + tick + " reduced " + reduced + " wheel " + wheel + " variant " + variant);
                            }
                        }
                    }
                }
                for (int pose = -1; pose <= 3; pose++)
                    Assert.AreEqual(OldPoseWidth(p, pose), def.PoseWidth(in p, pose), 0f, kind + " pose width " + pose);
            }
        }

        [Test]
        public void SortingOrdersMatchTheOldRunViewAndEffects()
        {
            foreach (PlatformKind kind in System.Enum.GetValues(typeof(PlatformKind)))
            {
                int expected = kind == PlatformKind.SproutLift ? -1 : (kind == PlatformKind.FogPuffDrift || kind == PlatformKind.SourSprinklerCannon || kind == PlatformKind.IncenseMistBank ? -2 : (kind == PlatformKind.SplittingPier ? 0 : 3));
                Assert.AreEqual(expected, FluffyPlatformViews.Of(kind).PartOrder, "part order of " + kind);
            }
            var left = new Platform { Kind = PlatformKind.CloverSwap, Phase = 0 };
            var right = new Platform { Kind = PlatformKind.CloverSwap, Phase = 1 };
            var alone = new Platform { Kind = PlatformKind.CloverSwap, Phase = 1, Mode = Movers.Circle };
            PlatformViewDef clover = FluffyPlatformViews.Of(PlatformKind.CloverSwap);
            Assert.AreEqual(0, clover.BaseOrder(in left));
            Assert.AreEqual(1, clover.BaseOrder(in right), "the right clover member is drawn in front");
            Assert.AreEqual(0, clover.BaseOrder(in alone), "a lone clover is level");
            var plain = new Platform { Kind = PlatformKind.Normal, Phase = 1 };
            Assert.AreEqual(0, FluffyPlatformViews.Of(PlatformKind.Normal).BaseOrder(in plain));
        }

        [Test]
        public void ArtFamiliesFadesAndTintsMatchTheOldRunView()
        {
            Assert.AreEqual(PlatformArtFamily.Crumble, FluffyPlatformViews.Of(PlatformKind.Crumble).Family);
            Assert.AreEqual(PlatformArtFamily.Moving, FluffyPlatformViews.Of(PlatformKind.Moving).Family);
            Assert.AreEqual(PlatformArtFamily.Bounce, FluffyPlatformViews.Of(PlatformKind.Bounce).Family);
            Assert.AreEqual(PlatformArtFamily.Bounce, FluffyPlatformViews.Of(PlatformKind.BounceCap).Family);
            Assert.AreEqual(PlatformArtFamily.Plain, FluffyPlatformViews.Of(PlatformKind.Normal).Family);
            Assert.AreEqual(PlatformArtFamily.Plain, FluffyPlatformViews.Of(PlatformKind.SnapDaisy).Family);
            Assert.AreEqual(PlatformFadeMode.Ghost, FluffyPlatformViews.Of(PlatformKind.Vanishing).Fade);
            Assert.AreEqual(PlatformFadeMode.Crumble, FluffyPlatformViews.Of(PlatformKind.Crumble).Fade);
            Assert.AreEqual(PlatformFadeMode.None, FluffyPlatformViews.Of(PlatformKind.Normal).Fade);

            Assert.AreEqual(Color.white, FluffyPlatformViews.Of(PlatformKind.Normal).Tint);
            Assert.AreEqual(new Color(1f, 0.7f, 0.9f, 1f), FluffyPlatformViews.Of(PlatformKind.Sticky).Tint);
            Assert.AreEqual(new Color(0.8f, 0.7f, 1f, 1f), FluffyPlatformViews.Of(PlatformKind.Vanishing).Tint);
            Assert.AreEqual(new Color(1f, 0.82f, 0.92f, 1f), FluffyPlatformViews.Of(PlatformKind.WindPetal).Tint);
            Assert.AreEqual(new Color(0.5f, 0.78f, 0.62f, 1f), FluffyPlatformViews.Of(PlatformKind.WaterBambooTipper).Tint);
            Assert.AreEqual(SpecialPlatformFx.Tint(PlatformKind.CloverSwap), FluffyPlatformViews.Of(PlatformKind.CloverSwap).Tint);

            foreach (PlatformKind k in new[] { PlatformKind.TaffyStretch, PlatformKind.MeltingScoop, PlatformKind.PrayerScrollRunner })
                Assert.IsTrue(FluffyPlatformViews.Of(k).WidthPlaceholder, "the placeholder of " + k + " breathes with the Sim width");
            Assert.IsFalse(FluffyPlatformViews.Of(PlatformKind.SporePop).WidthPlaceholder);
        }

        [Test]
        public void EveryKindThatMovesItsOwnPartsHasAMotionHook()
        {
            PlatformKind[] animated =
            {
                PlatformKind.SnapDaisy, PlatformKind.Ladybug, PlatformKind.TurtleShuttle, PlatformKind.LicoriceBelt, PlatformKind.BambooFlick, PlatformKind.MalletSmash, PlatformKind.PinwheelGust,
                PlatformKind.RollingLog, PlatformKind.SproutLift, PlatformKind.Seesaw, PlatformKind.TeeterCap, PlatformKind.MoonJellyChain, PlatformKind.DewdropMirrorLeaf, PlatformKind.DragonflyDart,
                PlatformKind.FogPuffDrift, PlatformKind.SeaFoamPad, PlatformKind.CaramelMagnet, PlatformKind.SourSprinklerCannon, PlatformKind.ToriiLintel, PlatformKind.IncenseMistBank, PlatformKind.SplittingPier
            };
            var set = new HashSet<PlatformKind>(animated);
            foreach (PlatformKind k in System.Enum.GetValues(typeof(PlatformKind)))
                Assert.AreEqual(set.Contains(k), FluffyPlatformViews.Of(k).Animate != null, "motion hook of " + k);
        }

        [Test]
        public void TheAnchorRulePutsAPartOnOrUnderTheWalkingSurface()
        {
            var go = new GameObject("anchor");
            try
            {
                SpriteFit.AnchorOnSurface(go.transform, 3f, 10f, 0.75f);
                Assert.AreEqual(new Vector3(3f, 10.75f, 0f), go.transform.position, "the centre sits the lift above the surface line");
                SpriteFit.AnchorUnderSurface(go.transform, 4f, 10f, 0.25f, 0.5f);
                Assert.AreEqual(new Vector3(4f, 9.25f, 0f), go.transform.position, "the top hangs the drop below the surface, the centre half a height lower");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
