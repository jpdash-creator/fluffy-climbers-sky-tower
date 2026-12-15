using FluffyClimbers.Simulation;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>Which painted family of the region's art a platform kind is drawn from when it has no art of its own: the plain platform (narrow / medium / long by width), the crumbling one, the moving one or the bounce pad. The numbers equal the width-kind ids of the region art (0 plain, 1 crumble, 2 moving, 3 bounce).</summary>
    public enum PlatformArtFamily : byte { Plain = 0, Crumble = 1, Moving = 2, Bounce = 3 }

    /// <summary>The extra sprite of a region's art that belongs to one platform kind: a pivot knob under it, a stem under it, or a rolling object on it.</summary>
    public enum RegionPartKind : byte { None, Knob, Stem, Log }

    /// <summary>A colour animation of the base sprite that belongs to the mechanic: a vanishing platform blinks to a ghost, a crumbling one fades.</summary>
    public enum PlatformFadeMode : byte { None, Ghost, Crumble }

    /// <summary>What a pose hook may read: the simulation, the reduced-motion setting and whether the art has the cut pinwheel wheel. Built once per frame (a plain struct, no allocation).</summary>
    public readonly struct PlatformViewEnv
    {
        public readonly Sim Sim;
        public readonly bool Reduced;
        public readonly bool HasPinwheelWheel;

        public PlatformViewEnv(Sim sim, bool reduced, bool hasPinwheelWheel)
        {
            Sim = sim;
            Reduced = reduced;
            HasPinwheelWheel = hasPinwheelWheel;
        }
    }

    /// <summary>Hook: the painted pose (animation frame) of a posed platform at a tick, read from the simulation clocks. -1 is the resting pose.</summary>
    public delegate int PoseFn(in PlatformViewEnv env, in Platform p, int tick, in SimState s);
    /// <summary>Hook: the walkable width the painted pose shows (poses of some kinds are different widths).</summary>
    public delegate float PoseWidthFn(in Platform p, int pose);
    /// <summary>Hook: the sorting order of the base sprite (to draw a platform in front of its neighbour).</summary>
    public delegate int OrderFn(in Platform p);
    /// <summary>Hook: the extra sprite of a platform when the art has no part under a fixed name (second frame in <paramref name="second"/>); null = none.</summary>
    public delegate Sprite PartFn(SpecialPlatformFx fx, in Platform p, out Sprite second);
    /// <summary>Hook: the motion of a platform that is part of its mechanic, run every frame after the base position is set. <paramref name="x"/> and <paramref name="y"/> are the centre and walking-surface height from the simulation.</summary>
    public delegate void AnimateFn(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr);

    /// <summary>
    /// GENERIC view-engine piece: everything the platform view needs to know about ONE platform kind, in one record (owner refactor RUN-1). Instead of switches on the kind spread over the
    /// run view, the view reads the definition of the kind: placeholder tint, art family, sorting, whether its painted pieces are poses, the attached extra sprite (a region part, named
    /// parts of the level art, up to two more cloud layers) and its sorting, and a collection of hooks. Hooks (all optional, the game fills them): <see cref="Pose"/> and
    /// <see cref="PoseWidth"/> choose the painted pose and its width from the simulation clocks, <see cref="Part"/> finds an extra sprite that has no fixed name, <see cref="BaseOrder"/>
    /// orders the base sprite, <see cref="Animate"/> moves the parts and the base. The game's table (see <see cref="PlatformViewTable"/>) is the only place that knows kinds by name.
    /// </summary>
    public sealed class PlatformViewDef
    {
        /// <summary>Placeholder tint of the plain platform while the kind has no painted art (no drawn cues, CUX-7).</summary>
        public Color Tint = Color.white;
        public PlatformArtFamily Family = PlatformArtFamily.Plain;
        public PlatformFadeMode Fade = PlatformFadeMode.None;
        /// <summary>True: the painted pieces of the kind are poses (piece Dir = pose) chosen per frame by <see cref="Pose"/>.</summary>
        public bool Posed;
        public PoseFn Pose = NoPose;
        public PoseWidthFn PoseWidth = FullWidth;
        /// <summary>True: until painted poses exist the placeholder breathes with the simulation width (it is scaled by the width the Sim reports).</summary>
        public bool WidthPlaceholder;
        public OrderFn BaseOrder = NoOrder;

        // ---- attached extra sprite (one pooled renderer per platform, anchored by the platform) ----
        public RegionPartKind RegionPart = RegionPartKind.None;
        /// <summary>Names of the first and second frame of the part in the level art; null = none.</summary>
        public string Part1, Part2;
        /// <summary>When set the part is one of <see cref="VariantCount"/> numbered pictures ("prefix1".."prefixN") picked by the platform id, and the extra cloud layers use the next ids.</summary>
        public string VariantPrefix;
        public int VariantCount;
        public PartFn PartHook;
        /// <summary>Sorting order of the part: 3 above the platform (below pickups, gongs and the hero), 0 level with it, negative behind the platforms (air fields never cover the next platform, CUX-3).</summary>
        public int PartOrder = 3;
        /// <summary>True: a cloud that fills its whole zone (two more layers of the part).</summary>
        public bool Cloud;
        public AnimateFn Animate;

        /// <summary>The pose hook of a kind that is not posed.</summary>
        public static int NoPose(in PlatformViewEnv env, in Platform p, int tick, in SimState s) { return 0; }
        /// <summary>The pose width of a kind whose poses all have the platform's own width.</summary>
        public static float FullWidth(in Platform p, int pose) { return p.Width.F(); }
        static int NoOrder(in Platform p) { return 0; }
    }

    /// <summary>The table of platform view definitions, indexed by the kind number; a kind without a registered definition gets the plain default. Built once at startup, read per frame (an array index, no allocation).</summary>
    public sealed class PlatformViewTable
    {
        readonly PlatformViewDef[] defs;
        readonly PlatformViewDef fallback = new PlatformViewDef();

        public PlatformViewTable(int kindCount)
        {
            defs = new PlatformViewDef[kindCount];
        }

        /// <summary>The definition of a kind, created on first use so the builder can fill it in.</summary>
        public PlatformViewDef Define(PlatformKind kind)
        {
            int k = (int)kind;
            if (defs[k] == null) defs[k] = new PlatformViewDef();
            return defs[k];
        }

        /// <summary>The definition of a kind (the plain default when the game registered none).</summary>
        public PlatformViewDef Of(PlatformKind kind)
        {
            int k = (int)kind;
            return k >= 0 && k < defs.Length && defs[k] != null ? defs[k] : fallback;
        }
    }
}
