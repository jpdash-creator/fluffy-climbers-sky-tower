using System.Collections.Generic;
using FluffyClimbers.Simulation;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>Creates a sprite renderer under the run world (RunView.NewSprite).</summary>
    public delegate SpriteRenderer SpriteFactory(string name, Sprite sprite, int order);

    /// <summary>
    /// Presentation of the region 1 to 3 special platforms (doc 24, doc 30). Owner decision 2026-11-01: platform behaviour is discovered by the player, so NO
    /// code-drawn cues are drawn on any platform (no arrows, bees, pips, warning icons, speed lines). What stays is the painted sprite and the motion
    /// that is the mechanic itself: the Snap Daisy dims and squashes while it closes, the Seesaw leaf tilts around its painted knob, the Ladybug mirrors
    /// to its running direction. Without painted art the platform falls back to the tinted normal platform. One pooled sprite: the painted Seesaw knob.
    /// Refactor RUN-1: this file is the generic "attached part" layer (slots, pooled part renderers, cloud layers, region parts, named level-art parts, attach and release); WHAT a kind
    /// attaches and how it moves is read from its <see cref="PlatformViewDef"/> (<see cref="FluffyPlatformViews"/>), and the Fluffy-specific painted motions (daisy, seesaw, turtle,
    /// ladybug, pinwheel, pier, clouds, log) are the Anim* hooks in SpecialPlatformFx.Motions.cs.
    /// </summary>
    public sealed partial class SpecialPlatformFx
    {
        const int OverlayOrder = 3;   // above the platform (0), below pickups (5), gongs (6) and the player (10)
        /// <summary>Drawn tilt of the Seesaw Leaf, degrees (owner 2026-12-01); RunView lowers or lifts the hero standing on it to match.</summary>
        public const float SeesawTiltDegrees = 15f;
        /// <summary>Pinwheel Gust wheel: turns per second (owner 2026-12-01: 0.5, so 3 blade passes a second); no turning with reduced motion.</summary>
        public const float PinwheelTurnsPerSecond = 0.5f;
        /// <summary>Width of the Caramel Magnet icon, world units.</summary>
        public const float MagnetIconWidth = 0.9f;
        /// <summary>Width of the drawn Sour Sprinkler burst, world units (about 2.3 u tall; the push zone is the Sim's).</summary>
        public const float SprinklerBurstWidth = 1.2f;
        /// <summary>Uniform scale of the cut pinwheel wheel: its painted pixels at the pixel size of the platform piece (about 1.1 u wide).</summary>
        public static float PinwheelWheelScale(float platformScale, float platformPixelsPerUnit, float wheelPixelsPerUnit)
        {
            return platformScale * wheelPixelsPerUnit / platformPixelsPerUnit;
        }
        /// <summary>Hub of the pinwheel in the painted w2 / w3 / w4 pieces: pixels right of the piece centre and above its walking surface (printed by Tools/art_pipeline/bake_pinwheel_wheel.py).</summary>
        static readonly Vector2[] PinwheelHubPx = { new Vector2(-9f, 121.5f), new Vector2(-18.5f, 121.5f), new Vector2(-29f, 121.5f) };

        readonly SpriteFactory make;
        readonly bool reduced;
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        /// <summary>Everything this layer keeps per platform index (one struct instead of five parallel arrays, so Resize, ShiftDown and Release cannot drift apart).</summary>
        struct FxSlot
        {
            public SpriteRenderer Part;                     // the platform's own extra sprite: painted Seesaw knob, stem, log or overlay (null for every other kind)
            public SpriteRenderer CloudMid, CloudTop;       // the two more layers of a fog / mist cloud (it fills its whole zone)
            public Sprite Alt;                              // second animation frame of the overlay (null = none)
            public bool Painted;                            // platform has painted art (RegionArt.KindPieces)
        }
        FxSlot[] slots = new FxSlot[0];
        Sprite knob;                    // seesaw pivot knob sprite (own sprite: the leaf tilts, the knob stays) and its top distance below the surface, in baked pixels
        float knobTopDropPx;
        Sprite stem;                    // sprout lift stem sprite (painted, behind the platform) and its top distance below the surface, in baked pixels
        float stemTopDropPx;
        Sprite logArt;                  // rolling log of region 5 (own painted sprite) or null = tinted placeholder block
        Sprite blank;                   // plain white sprite for the placeholder log
        // Final Change 6 overlays (Resources/Art/Fc6/r<region>/<name>.png, cut by Tools/art_pipeline/bake_fc6_parts.py); a missing part draws nothing (CUX-10)
        readonly Dictionary<string, Sprite> fc6 = new Dictionary<string, Sprite>();
        int fc6Region = -1;
        RegionArt regionArt;

        public SpecialPlatformFx(SpriteFactory factory, bool reducedMotion)
        {
            make = factory;
            reduced = reducedMotion;
        }

        /// <summary>Region art in use: its Final Change 6 parts are loaded once per region (no per-frame lookups that allocate).</summary>
        public void SetRegion(RegionArt ra)
        {
            regionArt = ra;
            if (ra == null || ra.Index == fc6Region) return;
            fc6Region = ra.Index;
            fc6.Clear();
            Sprite[] all = Resources.LoadAll<Sprite>("Art/Fc6/r" + ra.Index);
            if (all != null) for (int k = 0; k < all.Length; k++) fc6[all[k].name] = all[k];
        }

        /// <summary>True when the region has the cut pinwheel wheel (then the platform shows the base without it).</summary>
        public bool HasPinwheelWheel { get { return fc6.ContainsKey("pinwheel_wheel"); } }

        Sprite Part(string name)
        {
            Sprite sp;
            return fc6.TryGetValue(name, out sp) ? sp : null;
        }

        /// <summary>The extra sprite of a kind from its definition (the level-art part by name, a numbered variant picked by the platform id, or its own hook), the second frame in <paramref name="second"/>; null when the kind has none or the part is missing.</summary>
        Sprite OverlayFor(PlatformViewDef def, in Platform p, out Sprite second)
        {
            second = null;
            if (def.PartHook != null) return def.PartHook(this, in p, out second);
            if (def.VariantPrefix != null) return Part(def.VariantPrefix + (1 + p.Id % def.VariantCount));
            if (def.Part2 != null) second = Part(def.Part2);
            return def.Part1 != null ? Part(def.Part1) : null;
        }

        /// <summary>The mirrored right half of a Splitting Pier from the region art (the painted pier is two halves); null without art.</summary>
        internal Sprite PierHalfSprite(in Platform p)
        {
            if (regionArt == null) return null;
            int k = regionArt.KindPieceIndex(PlatformKind.SplittingPier, 1, p.Width.F() * 0.5f);   // the mirrored right half
            return k >= 0 ? regionArt.KindPieces[k].Sprite : null;
        }

        /// <summary>Seesaw pivot knob of the region art (null = no knob).</summary>
        public void SetKnob(Sprite sprite, float topDropPx)
        {
            knob = sprite;
            knobTopDropPx = topDropPx;
        }

        /// <summary>Sprout Lift stem of the region art (null = no stem).</summary>
        public void SetStem(Sprite sprite, float topDropPx)
        {
            stem = sprite;
            stemTopDropPx = topDropPx;
        }

        /// <summary>Rolling Log object of the region art (null = placeholder block) and the plain sprite the placeholder is made of.</summary>
        public void SetLog(Sprite sprite, Sprite plain)
        {
            logArt = sprite;
            blank = plain;
        }

        /// <summary>True for the platform kinds this class dresses.</summary>
        public static bool Handles(PlatformKind k) { return PlatformKinds.IsRegionNew(k); }

        /// <summary>Tint of the placeholder base platform (a colour hint for the placeholder; no drawn cues). Read from the kind's definition.</summary>
        public static Color Tint(PlatformKind k)
        {
            return FluffyPlatformViews.Of(k).Tint;
        }

        // ------------------------------------------------------------------ lifecycle

        public void Resize(int n)
        {
            ViewSlots.Grow(ref slots, n);
        }

        /// <summary>Endless re-base: platform ids moved down by k (the first k platforms left the window). Releases their parts and moves the per-platform slots down (the second animation frame moves with its platform). No allocation.</summary>
        public void ShiftDown(int k)
        {
            if (k <= 0) return;
            for (int i = 0; i < k && i < slots.Length; i++) Release(i);
            ViewSlots.ShiftDown(slots, k);
        }

        /// <param name="hasArt">True when RunView drew the painted piece of this platform (the squash of the Snap Daisy only applies to painted art).</param>
        public void Attach(int i, Platform p, bool hasArt)
        {
            Resize(i + 1);
            Release(i);
            PlatformViewDef def = FluffyPlatformViews.Of(p.Kind);
            slots[i].Painted = hasArt;
            // The only extra sprites: the painted Seesaw pivot knob, the Sprout stem, the log (art, not cues) and the cut Final Change 6 parts. Nothing else is drawn on top of a special platform.
            Sprite part = null;
            switch (def.RegionPart)
            {
                case RegionPartKind.Knob: part = hasArt ? knob : null; break;
                case RegionPartKind.Stem: part = hasArt ? stem : null; break;
                case RegionPartKind.Log: part = hasArt && logArt != null ? logArt : blank; break;   // the log is a moving object: a tinted block until its sprite exists
            }
            slots[i].Alt = null;
            if (part == null && hasArt)
            {
                Sprite second;
                part = OverlayFor(def, in p, out second);
                slots[i].Alt = second;
            }
            if (part == null) return;
            SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : make("fx" + p.Id, part, OverlayOrder);
            sr.gameObject.SetActive(true);
            sr.sprite = part;
            sr.sortingOrder = def.PartOrder;   // the stem is behind the cap; air fields sit behind the platforms
            sr.flipX = false;
            sr.enabled = true;
            sr.color = p.Kind == PlatformKind.RollingLog && !(hasArt && logArt != null) ? Tint(PlatformKind.RollingLog) * 0.8f : Color.white;
            sr.transform.rotation = Quaternion.identity;
            slots[i].Part = sr;
            if (def.Cloud)
            {
                slots[i].CloudMid = Layer(p, part);
                slots[i].CloudTop = Layer(p, part);
                if (def.VariantPrefix != null)
                {
                    Sprite m = Part(def.VariantPrefix + (1 + (p.Id + 1) % def.VariantCount)), t = Part(def.VariantPrefix + (1 + (p.Id + 2) % def.VariantCount));
                    if (m != null) slots[i].CloudMid.sprite = m;
                    if (t != null) slots[i].CloudTop.sprite = t;
                }
            }
        }

        SpriteRenderer Layer(Platform p, Sprite sprite)
        {
            SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : make("fx" + p.Id, sprite, OverlayOrder);
            sr.gameObject.SetActive(true);
            sr.sprite = sprite;
            sr.sortingOrder = -2;   // a cloud is behind the platforms (CUX-3)
            sr.flipX = false;
            sr.enabled = true;
            sr.color = Color.white;
            sr.transform.rotation = Quaternion.identity;
            return sr;
        }

        void Free(ref SpriteRenderer sr)
        {
            if (sr == null) return;
            sr.gameObject.SetActive(false);
            pool.Push(sr);
            sr = null;
        }

        public void Release(int i)
        {
            if (i >= slots.Length) return;
            Free(ref slots[i].Part);
            Free(ref slots[i].CloudMid);
            Free(ref slots[i].CloudTop);
            slots[i].Painted = false;
            slots[i].Alt = null;
        }

        /// <summary>The second animation frame stored for platform i (null = none). Read by tests.</summary>
        public Sprite AltFrameOf(int i) { return i >= 0 && i < slots.Length ? slots[i].Alt : null; }

        /// <summary>Test hook: stores a second animation frame for platform i.</summary>
        public void SetAltFrameForTest(int i, Sprite frame)
        {
            Resize(i + 1);
            slots[i].Alt = frame;
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>
        /// Platform motion that IS the mechanic (no drawn cues): runs the kind's <see cref="PlatformViewDef.Animate"/> hook (Snap Daisy dims / squashes while it closes, the Seesaw tilts,
        /// the Ladybug mirrors to its running direction, overlays place themselves). <paramref name="x"/> / <paramref name="y"/> are the current centre and surface height from the Sim.
        /// </summary>
        public void Update(int i, Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            if (i >= slots.Length) return;
            AnimateFn animate = FluffyPlatformViews.Of(p.Kind).Animate;
            if (animate != null) animate(this, i, in p, sim, in s, tick, x, y, baseSr);
        }
    }
}
