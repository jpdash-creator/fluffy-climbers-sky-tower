using FluffyClimbers.Simulation;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The platform view definitions of THIS game (owner refactor RUN-1): the one table that knows platform kinds by name for drawing. Per kind it fills a
    /// <see cref="PlatformViewDef"/>: placeholder tint, art family, fade, whether the painted pieces are poses and the pose hooks that read the simulation clocks, the attached part
    /// (knob, stem, log, named level-art parts, cloud layers, sorting) and the motion hook (<see cref="SpecialPlatformFx"/> Anim* methods: daisy, seesaw, turtle, ladybug, pinwheel, pier,
    /// clouds, log). A new platform kind is one entry here (and its hooks), nothing in the run view. Everything here is pure: no allocation per frame.
    /// </summary>
    public static class FluffyPlatformViews
    {
        public static readonly PlatformViewTable Table = Build();

        /// <summary>The definition of a kind (the plain default for kinds without one).</summary>
        public static PlatformViewDef Of(PlatformKind kind) { return Table.Of(kind); }

        static PlatformViewTable Build()
        {
            int max = 0;
            foreach (PlatformKind k in System.Enum.GetValues(typeof(PlatformKind))) if ((int)k > max) max = (int)k;
            var t = new PlatformViewTable(max + 1);

            // ---- art families and fades of the generic kinds ----
            t.Define(PlatformKind.Moving).Family = PlatformArtFamily.Moving;
            t.Define(PlatformKind.Crumble).Family = PlatformArtFamily.Crumble;
            t.Define(PlatformKind.Crumble).Fade = PlatformFadeMode.Crumble;
            t.Define(PlatformKind.Bounce).Family = PlatformArtFamily.Bounce;
            t.Define(PlatformKind.BounceCap).Family = PlatformArtFamily.Bounce;
            t.Define(PlatformKind.Vanishing).Fade = PlatformFadeMode.Ghost;

            // ---- placeholder tints (a colour hint only, no drawn cues, CUX-7) until the painted pieces exist ----
            Tint(t, PlatformKind.Sticky, 1f, 0.7f, 0.9f);
            Tint(t, PlatformKind.Slippery, 0.7f, 0.9f, 1f);
            Tint(t, PlatformKind.Vanishing, 0.8f, 0.7f, 1f);
            Tint(t, PlatformKind.WindPetal, 1f, 0.82f, 0.92f);
            Tint(t, PlatformKind.HiveLift, 1f, 0.86f, 0.45f);
            Tint(t, PlatformKind.SnapDaisy, 1f, 1f, 0.78f);
            Tint(t, PlatformKind.Dandelion, 0.96f, 0.96f, 0.75f);
            Tint(t, PlatformKind.ThornBush, 0.55f, 0.78f, 0.5f);
            Tint(t, PlatformKind.Ladybug, 1f, 0.6f, 0.55f);
            Tint(t, PlatformKind.Seesaw, 0.72f, 1f, 0.72f);
            // Final Change 6, region 1 additions (ids 44 and 45): placeholders only (dragonfly blue, dewdrop silver-green), no drawn cues (CUX-7), until the painted pieces exist
            Tint(t, PlatformKind.DragonflyDart, 0.6f, 0.82f, 1f);
            Tint(t, PlatformKind.DewdropMirrorLeaf, 0.78f, 1f, 0.9f);
            // 2026-11-26 (id 62): clover lime placeholder
            Tint(t, PlatformKind.CloverSwap, 0.72f, 0.95f, 0.5f);
            // Region 2 placeholders (Mushroom Grove: purple, teal, glow cyan, warm pink) until the painted pieces of the T73 packet exist
            Tint(t, PlatformKind.SquishCap, 0.85f, 0.7f, 1f);
            Tint(t, PlatformKind.SproutLift, 0.6f, 0.95f, 0.75f);
            Tint(t, PlatformKind.PuffFloat, 0.9f, 0.85f, 1f);
            Tint(t, PlatformKind.FairyRing, 0.75f, 0.6f, 0.95f);
            Tint(t, PlatformKind.OrbitCap, 0.55f, 0.95f, 0.95f);
            Tint(t, PlatformKind.DizzySpores, 0.85f, 0.6f, 0.45f);
            Tint(t, PlatformKind.SporePop, 1f, 0.7f, 0.8f);
            // Final Change 6, region 2 additions (ids 47 and 48): placeholders only, no drawn cues, until the painted pieces exist
            Tint(t, PlatformKind.TeeterCap, 1f, 0.82f, 0.6f);
            Tint(t, PlatformKind.FogPuffDrift, 0.75f, 0.85f, 0.8f);
            // Region 3 placeholders (Sunny Beach: aqua, sand, coral pink, driftwood, sea green, kelp green, pufferfish gold) until the painted pieces are imported
            Tint(t, PlatformKind.SurfBoostWave, 0.55f, 0.9f, 0.95f);
            Tint(t, PlatformKind.SandcastleStep, 0.98f, 0.86f, 0.62f);
            Tint(t, PlatformKind.ClamShellPad, 1f, 0.72f, 0.75f);
            Tint(t, PlatformKind.SinkingRaft, 0.8f, 0.6f, 0.4f);
            Tint(t, PlatformKind.TurtleShuttle, 0.55f, 0.85f, 0.5f);
            Tint(t, PlatformKind.KelpTangle, 0.35f, 0.6f, 0.35f);
            Tint(t, PlatformKind.PufferfishPad, 1f, 0.88f, 0.45f);
            // Final Change 6, region 3 placeholders (moon jelly pale blue, pier weathered wood, undertow pad deep teal, sea foam white-blue) until the painted pieces are imported
            Tint(t, PlatformKind.MoonJellyChain, 0.7f, 0.85f, 1f);
            Tint(t, PlatformKind.SplittingPier, 0.78f, 0.62f, 0.45f);
            Tint(t, PlatformKind.UndertowPad, 0.4f, 0.65f, 0.8f);
            Tint(t, PlatformKind.SeaFoamPad, 0.9f, 0.97f, 1f);
            // Region 4 placeholders (Candy Canyon: pink, mint, cream, caramel, licorice, taffy gold, strawberry jelly) until the painted pieces are imported
            Tint(t, PlatformKind.CandyBowl, 1f, 0.78f, 0.88f);
            Tint(t, PlatformKind.FlossGlide, 1f, 0.82f, 0.93f);
            Tint(t, PlatformKind.FizzVent, 0.66f, 0.95f, 0.85f);
            Tint(t, PlatformKind.LicoriceBelt, 0.55f, 0.3f, 0.35f);
            Tint(t, PlatformKind.TaffyStretch, 0.98f, 0.8f, 0.42f);
            Tint(t, PlatformKind.JellyWobble, 1f, 0.5f, 0.55f);
            Tint(t, PlatformKind.PinwheelGust, 0.96f, 0.92f, 1f);
            // Final Change 6 region 4 placeholders (strawberry scoop pink, caramel amber, sour mint, sugar-glass pale pink) until the painted pieces exist; no code-drawn cues (CUX-7)
            Tint(t, PlatformKind.MeltingScoop, 1f, 0.62f, 0.7f);
            Tint(t, PlatformKind.CaramelMagnet, 0.85f, 0.55f, 0.25f);
            Tint(t, PlatformKind.SourSprinklerCannon, 0.6f, 0.95f, 0.7f);
            Tint(t, PlatformKind.SugarGlassLedge, 1f, 0.88f, 0.94f);
            // Region 5 placeholders (Bamboo Temple: bamboo green, lantern orange, river stone, plank wood, jade roof, lacquer red, log brown) until the painted pieces are imported
            Tint(t, PlatformKind.BambooFlick, 0.62f, 0.85f, 0.45f);
            Tint(t, PlatformKind.LanternLift, 1f, 0.62f, 0.3f);
            Tint(t, PlatformKind.KoiStone, 0.72f, 0.74f, 0.78f);
            Tint(t, PlatformKind.SwingPlank, 0.78f, 0.6f, 0.38f);
            Tint(t, PlatformKind.PagodaRidge, 0.42f, 0.78f, 0.62f);
            Tint(t, PlatformKind.MalletSmash, 0.85f, 0.35f, 0.3f);
            Tint(t, PlatformKind.RollingLog, 0.7f, 0.58f, 0.4f);
            // Final Change 6, region 5 placeholders (paper scroll cream, torii vermilion, incense jade, bamboo water green) until the painted pieces exist; no code-drawn cue (CUX-7)
            Tint(t, PlatformKind.PrayerScrollRunner, 0.98f, 0.94f, 0.8f);
            Tint(t, PlatformKind.ToriiLintel, 0.88f, 0.28f, 0.2f);
            Tint(t, PlatformKind.IncenseMistBank, 0.6f, 0.82f, 0.7f);
            Tint(t, PlatformKind.WaterBambooTipper, 0.5f, 0.78f, 0.62f);

            // ---- painted poses: the painted pieces of these kinds are animation frames chosen from the simulation clocks ----
            // Spore Pop (calm -1, swollen 1, flat 2), Clam Shell Pad (open -1, shut 1), Pufferfish Pad (calm -1, swelling 1, puffed 2), region 4: Licorice Belt (tread frame A -1, B 1),
            // Taffy Stretch (4 widths: narrow -1, 2nd 1, 3rd 2, wide 3), Jelly Wobble (calm -1, squashed 1), Pinwheel Gust (whole pinwheel -1, base without the wheel 1), region 5: Bamboo Flick,
            // Mallet Smash; Final Change 6: mirror leaf normal / shimmer, moon jelly unarmed / armed, melting scoop full / melted / core, clover leaf calm / swap, sugar glass intact / cracked left /
            // cracked right, sprinkler closed / lid / firing, tipper empty / full / tipped / pour, prayer scroll open / half / rolled
            Pose(t, PlatformKind.SporePop, PoseSporePop);
            Pose(t, PlatformKind.ClamShellPad, PoseClam);
            Pose(t, PlatformKind.PufferfishPad, PosePuffer);
            Pose(t, PlatformKind.LicoriceBelt, PoseLicorice);
            Pose(t, PlatformKind.PinwheelGust, PosePinwheel);
            Pose(t, PlatformKind.TaffyStretch, PoseTaffy).PoseWidth = TaffyWidth;
            Pose(t, PlatformKind.JellyWobble, PoseJelly);
            Pose(t, PlatformKind.BambooFlick, PoseBamboo);
            Pose(t, PlatformKind.MalletSmash, PoseMallet);
            Pose(t, PlatformKind.DewdropMirrorLeaf, PoseDewdrop);
            Pose(t, PlatformKind.CloverSwap, PoseClover).BaseOrder = CloverOrder;
            Pose(t, PlatformKind.MoonJellyChain, PoseMoonJelly);
            Pose(t, PlatformKind.MeltingScoop, PoseMelting).PoseWidth = MeltingWidth;
            Pose(t, PlatformKind.SugarGlassLedge, PoseGlass);
            Pose(t, PlatformKind.SourSprinklerCannon, PoseSprinkler);
            Pose(t, PlatformKind.WaterBambooTipper, PoseTipper);
            Pose(t, PlatformKind.PrayerScrollRunner, PosePrayer).PoseWidth = PrayerWidth;
            // until the painted poses exist the placeholder breathes with the Sim width
            t.Define(PlatformKind.TaffyStretch).WidthPlaceholder = true;
            t.Define(PlatformKind.MeltingScoop).WidthPlaceholder = true;
            t.Define(PlatformKind.PrayerScrollRunner).WidthPlaceholder = true;

            // ---- attached parts and motion (Final Change 6 parts are cut into Resources/Art/Fc6/r<region>/<name>) ----
            Part(t, PlatformKind.Seesaw).RegionPart = RegionPartKind.Knob;
            Part(t, PlatformKind.SproutLift).RegionPart = RegionPartKind.Stem;
            Part(t, PlatformKind.RollingLog).RegionPart = RegionPartKind.Log;
            t.Define(PlatformKind.SproutLift).PartOrder = -1;   // the stem is behind the cap
            Part(t, PlatformKind.DewdropMirrorLeaf, "dewdrop");
            Part(t, PlatformKind.DragonflyDart, "dragonfly_perched", "dragonfly_buzz");
            Part(t, PlatformKind.SeaFoamPad, "foam_heap_1", "foam_heap_2");
            Part(t, PlatformKind.CaramelMagnet, "magnet_idle");
            Part(t, PlatformKind.PinwheelGust, "pinwheel_wheel");
            Part(t, PlatformKind.SourSprinklerCannon, "sour_burst_a", "sour_burst_b").PartOrder = -2;   // air fields sit behind the platforms (CUX-3)
            Part(t, PlatformKind.ToriiLintel, "torii");
            Part(t, PlatformKind.SplittingPier).PartHook = PierPart;
            t.Define(PlatformKind.SplittingPier).PartOrder = 0;
            PlatformViewDef fog = Part(t, PlatformKind.FogPuffDrift);
            fog.VariantPrefix = "spore_cloud_";
            fog.VariantCount = 3;
            fog.PartOrder = -2;
            fog.Cloud = true;
            PlatformViewDef mist = Part(t, PlatformKind.IncenseMistBank, "incense_mist_a", "incense_mist_b");
            mist.PartOrder = -2;
            mist.Cloud = true;

            t.Define(PlatformKind.SnapDaisy).Animate = SpecialPlatformFx.AnimDaisy;
            t.Define(PlatformKind.Ladybug).Animate = SpecialPlatformFx.AnimLadybug;
            t.Define(PlatformKind.TurtleShuttle).Animate = SpecialPlatformFx.AnimTurtle;
            t.Define(PlatformKind.LicoriceBelt).Animate = SpecialPlatformFx.AnimFlipToDir;
            t.Define(PlatformKind.BambooFlick).Animate = SpecialPlatformFx.AnimFlipToDir;
            t.Define(PlatformKind.MalletSmash).Animate = SpecialPlatformFx.AnimFlipToDir;
            t.Define(PlatformKind.PinwheelGust).Animate = SpecialPlatformFx.AnimPinwheel;
            t.Define(PlatformKind.RollingLog).Animate = SpecialPlatformFx.AnimLog;
            t.Define(PlatformKind.SproutLift).Animate = SpecialPlatformFx.AnimSprout;
            t.Define(PlatformKind.Seesaw).Animate = SpecialPlatformFx.AnimSeesaw;
            t.Define(PlatformKind.TeeterCap).Animate = SpecialPlatformFx.AnimTeeter;
            t.Define(PlatformKind.MoonJellyChain).Animate = SpecialPlatformFx.AnimMoonJelly;
            t.Define(PlatformKind.DewdropMirrorLeaf).Animate = SpecialPlatformFx.AnimDewdrop;
            t.Define(PlatformKind.DragonflyDart).Animate = SpecialPlatformFx.AnimDragonfly;
            t.Define(PlatformKind.FogPuffDrift).Animate = SpecialPlatformFx.AnimFog;
            t.Define(PlatformKind.SeaFoamPad).Animate = SpecialPlatformFx.AnimFoam;
            t.Define(PlatformKind.CaramelMagnet).Animate = SpecialPlatformFx.AnimMagnet;
            t.Define(PlatformKind.SourSprinklerCannon).Animate = SpecialPlatformFx.AnimSprinkler;
            t.Define(PlatformKind.ToriiLintel).Animate = SpecialPlatformFx.AnimTorii;
            t.Define(PlatformKind.IncenseMistBank).Animate = SpecialPlatformFx.AnimIncense;
            t.Define(PlatformKind.SplittingPier).Animate = SpecialPlatformFx.AnimPier;
            return t;
        }

        static void Tint(PlatformViewTable t, PlatformKind kind, float r, float g, float b)
        {
            t.Define(kind).Tint = new Color(r, g, b, 1f);
        }

        static PlatformViewDef Pose(PlatformViewTable t, PlatformKind kind, PoseFn pose)
        {
            PlatformViewDef d = t.Define(kind);
            d.Posed = true;
            d.Pose = pose;
            return d;
        }

        static PlatformViewDef Part(PlatformViewTable t, PlatformKind kind, string first = null, string second = null)
        {
            PlatformViewDef d = t.Define(kind);
            d.Part1 = first;
            d.Part2 = second;
            return d;
        }

        // ------------------------------------------------------------------ pose hooks (read the Sim clocks; -1 = resting pose)

        /// <summary>Spore Pop: its landing clock (calm, swollen, flat).</summary>
        static int PoseSporePop(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { int ph = e.Sim.SporePopPhase(p.Id, tick, s.CrumbleTick); return ph == 0 ? -1 : (ph == 1 ? 1 : 2); }
        /// <summary>Clam Shell Pad: (tick + Phase) % 144 &lt; 72 = open.</summary>
        static int PoseClam(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { return e.Sim.ClamOpen(p.Id, tick) ? -1 : 1; }
        /// <summary>Pufferfish Pad: (tick + Phase) % 180: 0..95 calm, 96..131 swelling, 132..179 puffed.</summary>
        static int PosePuffer(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { int ph = e.Sim.PufferPhase(p.Id, tick); return ph == 0 ? -1 : (ph == 1 ? 1 : 2); }
        /// <summary>Region 4: the belt alternates two loop frames (reduced motion: still).</summary>
        static int PoseLicorice(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { return e.Reduced ? -1 : ((tick / 6) % 2 == 0 ? -1 : 1); }
        /// <summary>Pose 1 = the pinwheel base without its wheel (the wheel is its own turning sprite); without the part the whole painted pinwheel.</summary>
        static int PosePinwheel(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { return e.HasPinwheelWheel ? 1 : -1; }
        /// <summary>Taffy Stretch: the painted width nearest its Sim width (four steps).</summary>
        static int PoseTaffy(in PlatformViewEnv e, in Platform p, int tick, in SimState s)
        {
            float span = 2f * p.Amplitude.F();
            int step = span < 0.01f ? 0 : Mathf.RoundToInt((e.Sim.WidthAt(p.Id, tick, s.CrumbleTick).F() - p.Width.F()) / span * 3f);   // nearest of the four painted widths
            return step <= 0 ? -1 : step;
        }
        /// <summary>Jelly Wobble: squashed for the first 24 ticks of a wobble; it shakes all the time (owner 2026-11-30).</summary>
        static int PoseJelly(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { return !e.Reduced && (tick / (e.Sim.Cfg.JellyWaveTicks / 2)) % 2 == 0 ? 1 : -1; }
        /// <summary>Region 5: Bamboo Flick sprung for the half second after it flicked the player.</summary>
        static int PoseBamboo(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { return s.GroundId == p.Id && tick - s.LandTick < 30 ? 1 : -1; }
        /// <summary>Region 5: Mallet Smash down from the smash until it lifts again.</summary>
        static int PoseMallet(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { return e.Sim.MalletDown(p.Id, tick) ? 1 : -1; }
        static int PoseDewdrop(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { return e.Sim.WanderMoving(p.Id, tick) ? 1 : -1; }
        /// <summary>Clover Swap: the swap pose while the pair passes (the Sim clock).</summary>
        static int PoseClover(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { return p.Mode == 0 && p.Amplitude.Raw != 0 && e.Sim.CloverTelegraph(tick) ? 1 : -1; }
        /// <summary>The pair of Clover Swap passes through each other: the right member is drawn in front (reset for a pooled renderer).</summary>
        static int CloverOrder(in Platform p) { return p.Mode != Movers.Circle && p.Phase == 1 ? 1 : 0; }
        static int PoseMoonJelly(in PlatformViewEnv e, in Platform p, int tick, in SimState s)
        {
            int k = e.Sim.JellyIndexOf(p.Id);
            return k >= 1 && s.JellyArm == k && s.Tick - s.JellyTick <= e.Sim.Cfg.JellyChainWindowTicks ? 1 : -1;
        }
        static int PoseMelting(in PlatformViewEnv e, in Platform p, int tick, in SimState s)
        {
            float bw = p.Width.F(), cw = e.Sim.WidthAt(p.Id, tick, s.CrumbleTick).F();
            float mw = MeltingWidth(in p, 1);
            return Mathf.Abs(cw - bw) <= Mathf.Abs(cw - mw) && Mathf.Abs(cw - bw) <= Mathf.Abs(cw - 1f) ? -1 : (Mathf.Abs(cw - mw) <= Mathf.Abs(cw - 1f) ? 1 : 2);
        }
        static int PoseGlass(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { int side = e.Sim.GlassCrackedSide(p.Id, tick, s.CrumbleTick); return side == 0 ? -1 : (side < 0 ? 1 : 2); }
        static int PoseSprinkler(in PlatformViewEnv e, in Platform p, int tick, in SimState s) { int sp = e.Sim.SprinklerPose(in p, tick); return sp == 0 ? -1 : sp; }
        /// <summary>Water Bamboo Tipper: its own cycle: empty, full (second half of the fill), tipped, pouring while it rights itself, empty again.</summary>
        static int PoseTipper(in PlatformViewEnv e, in Platform p, int tick, in SimState s)
        {
            int ph = e.Sim.TipperPhase(p.Id, tick, s.CrumbleTick);
            if (ph == 1) return 2;
            if (ph == 2) return 3;
            return e.Sim.TipperClock(in p, tick) >= e.Sim.Cfg.TipperFillTicks / 2 ? 1 : -1;
        }
        static int PosePrayer(in PlatformViewEnv e, in Platform p, int tick, in SimState s)
        {
            float len = e.Sim.ScrollLength(in p, p.Id, tick, s.CrumbleTick).F();
            float full = p.Width.F(), half = PrayerWidth(in p, 1), roll = 1.2f;
            return Mathf.Abs(len - full) <= Mathf.Abs(len - half) && Mathf.Abs(len - full) <= Mathf.Abs(len - roll) ? -1 : (Mathf.Abs(len - half) <= Mathf.Abs(len - roll) ? 1 : 2);
        }

        // ------------------------------------------------------------------ pose width hooks

        /// <summary>Walkable width the painted pose of a Taffy Stretch shows (four steps from the narrow 2.4 u to the wide 5.2 u: 2.4, 3.3, 4.3, 5.2).</summary>
        static float TaffyWidth(in Platform p, int pose)
        {
            float narrow = p.Width.F(), span = 2f * p.Amplitude.F();
            return narrow + span * (pose < 0 ? 0 : pose) / 3f;
        }
        /// <summary>Melting Scoop: full, melted (66 percent) and the 1 u core are separate painted pieces.</summary>
        static float MeltingWidth(in Platform p, int pose) { return pose == 1 ? Mathf.Floor(p.Width.F() * 6.6f + 0.5f) / 10f : (pose == 2 ? 1f : p.Width.F()); }
        /// <summary>Prayer Scroll Runner: open, half rolled, the 1.2 u roll.</summary>
        static float PrayerWidth(in Platform p, int pose) { return pose == 1 ? Mathf.Floor((p.Width.F() + 1.2f) * 5f + 0.5f) / 10f : (pose == 2 ? 1.2f : p.Width.F()); }

        // ------------------------------------------------------------------ part hooks

        /// <summary>The Splitting Pier's second half: the mirrored right piece of the region art (the painted pier is two halves, each half the width of the pier).</summary>
        static Sprite PierPart(SpecialPlatformFx fx, in Platform p, out Sprite second)
        {
            second = null;
            return fx.PierHalfSprite(in p);
        }
    }
}
