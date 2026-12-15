using FluffyClimbers.Simulation;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The Fluffy-specific painted motions of the special platforms (owner refactor RUN-1): the Anim* hooks that <see cref="FluffyPlatformViews"/> registers as
    /// <see cref="PlatformViewDef.Animate"/>. Each is a pure function of the platform data, the Sim clocks and the tick (no per-frame allocation) and moves ONLY the base sprite and the
    /// attached part of its platform; every part is placed by the one anchor rule (<see cref="SpriteFit.AnchorOnSurface"/> / <see cref="SpriteFit.AnchorUnderSurface"/>) at a uniform scale.
    /// Daisy, seesaw, turtle, ladybug, pinwheel, pier, clouds and log live here; another game brings its own hooks and keeps the rest of the view.
    /// </summary>
    public sealed partial class SpecialPlatformFx
    {
        // ------------------------------------------------------------------ helpers

        /// <summary>Ease out back from t = 0 (flat) to t = 1 (open): overshoots a little then settles at 1.</summary>
        static float SpringBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return Mathf.Lerp(0.3f, 1f, 1f + c3 * u * u * u + c1 * u * u);
        }

        /// <summary>The attached part of platform i and its two animation frames; false when the platform has none.</summary>
        static bool PartOf(SpecialPlatformFx fx, int i, out SpriteRenderer ov, out Sprite a1, out Sprite a2)
        {
            if (i >= fx.slots.Length || fx.slots[i].Part == null) { ov = null; a1 = null; a2 = null; return false; }
            ov = fx.slots[i].Part;
            a1 = ov.sprite;
            a2 = fx.slots[i].Alt;
            return true;
        }

        /// <summary>A cloud that fills its whole zone (width x height above the platform): three soft layers, each uniformly scaled to the zone width, at the bottom, the middle and the top.</summary>
        void PlaceCloud(int i, SpriteRenderer low, Sprite sprite, float width, float height, float x, float y)
        {
            PlaceLayer(low, sprite, width, x, y, height, 0f);
            if (i < slots.Length && slots[i].CloudMid != null) PlaceLayer(slots[i].CloudMid, slots[i].CloudMid.sprite, width, x, y, height, 0.5f);
            if (i < slots.Length && slots[i].CloudTop != null) PlaceLayer(slots[i].CloudTop, slots[i].CloudTop.sprite, width, x, y, height, 1f);
        }

        static void PlaceLayer(SpriteRenderer sr, Sprite sprite, float width, float x, float y, float height, float at)
        {
            if (sprite == null) return;
            float h = SpriteFit.HeightAtWidth(sprite, width);
            SpriteFit.PlaceOnBottom(sr, sprite, width, x, y + at * Mathf.Max(0f, height - h), true);
        }

        /// <summary>Drawn rotation of a Seesaw Leaf, degrees (positive = counterclockwise): 0 empty, up to SeesawTiltDegrees toward the low side under the hero, eased over 8 ticks.</summary>
        public static float SeesawAngle(Sim sim, in SimState s, int id, int tick, bool reducedMotion)
        {
            int tilt = sim.SeesawTilt(s, id);
            if (tilt == 0) return 0f;
            float ease = reducedMotion ? 1f : Mathf.Clamp01((tick - s.LandTick) / 8f);
            return -tilt * SeesawTiltDegrees * ease;
        }

        // ------------------------------------------------------------------ base-sprite motions

        /// <summary>Teeter Cap: the cap rocks left and right up to 8 degrees all the time (the Sim tilt: the hero slides to the low side).</summary>
        internal static void AnimTeeter(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            if (baseSr != null) baseSr.transform.rotation = Quaternion.Euler(0f, 0f, -sim.TeeterTilt(in p, tick).F() * 8f);
        }

        /// <summary>Moon Jelly Chain: the jelly pulses all the time (a slow soft brightness pulse, 1.2 s; far below 3 per second).</summary>
        internal static void AnimMoonJelly(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            if (baseSr != null)
            {
                float v = fx.reduced ? 1f : 0.88f + 0.12f * Mathf.Sin(tick * 0.087f + p.Id);
                Color c = baseSr.color; c.r = v; c.g = v; baseSr.color = c;
            }
        }

        internal static void AnimDaisy(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            int[] ct = s.CrumbleTick;
            int phase = sim.SnapPhase(p.Id, tick, ct);
            if (baseSr != null) { Color c = baseSr.color; c.a = phase == 2 ? 0.25f : 1f; baseSr.color = c; }   // shut: you fall through
            if (fx.slots[i].Painted && baseSr != null)
            {
                // Squash (a deliberate animation, not a stretched image: the bake itself is uniform): flat while counting until 70 percent, then down to 0.45
                // by the close, flat (0.3) and dim while shut, and a springy rebound (ease out back) around the reopen. Reduced motion: no squash, the dim only.
                // The walking surface stays where it is: the centre rises by the share of the sprite that sits below the surface.
                int since = ct[p.Id] >= 0 ? tick - ct[p.Id] : -1;
                int closeT = sim.Cfg.SnapCloseTicks, shutEnd = closeT + sim.Cfg.SnapReopenTicks;
                float late = phase == 2 ? 1f : (phase == 1 ? Mathf.Clamp01((since - closeT * 0.7f) / (closeT * 0.3f)) : 0f);
                float k = 1f;
                if (!fx.reduced)
                {
                    if (phase == 1) k = Mathf.Lerp(1f, 0.45f, late);
                    else if (phase == 2) k = since >= shutEnd - 8 ? SpringBack((since - (shutEnd - 8)) / 22f) : Mathf.Lerp(0.45f, 0.3f, Mathf.Clamp01((since - closeT) / 12f));
                    else if (since >= shutEnd && since < shutEnd + 14) k = SpringBack((since - (shutEnd - 8)) / 22f);
                }
                Transform bt = baseSr.transform;
                Vector3 ls = bt.localScale;
                bt.localScale = new Vector3(ls.x, ls.x * k, ls.z);
                Vector3 bp = bt.position;
                bp.y += (y - bp.y) * (1f - k);   // (y - bp.y) is the distance from the sprite centre up to the surface
                bt.position = bp;
            }
        }

        internal static void AnimLadybug(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            if (fx.slots[i].Painted && baseSr != null)
            {
                float x1 = sim.PlatformX(p.Id, tick + 1, s.CrumbleTick).F();
                float face = x1 > x + 0.0001f ? 1f : (x1 < x - 0.0001f ? -1f : 1f);
                baseSr.flipX = face > 0f;   // the art looks left: mirror it when the bug runs right
            }
        }

        internal static void AnimTurtle(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            if (fx.slots[i].Painted && baseSr != null)
            {
                // The painted turtle looks RIGHT: it faces the way of its next glide (right from the end of the left pause to the end of the right glide, then left),
                // so it never swims backwards. The art is mirrored about the shell centre; the position itself comes from the Sim (TurtleOffset).
                float ahead = sim.PlatformX(p.Id, tick + sim.Cfg.TurtlePauseTicks + 2).F();
                if (Mathf.Abs(ahead - x) > 0.02f) baseSr.flipX = ahead < x;
            }
        }

        /// <summary>The painted art looks toward +1: it mirrors to Platform.Dir (the belt tread, the flick and the mallet point the way the platform pushes). The loop frames come from the pose hook.</summary>
        internal static void AnimFlipToDir(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            if (fx.slots[i].Painted && baseSr != null) baseSr.flipX = p.Dir < 0;
        }

        /// <summary>Rolling Log: the log rolls along the track (position from the Sim, LogX); its sprite sits on the walking surface at the scale of the track piece.</summary>
        internal static void AnimLog(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer lg = fx.slots[i].Part;
            if (lg == null) return;
            float lx = sim.LogX(p.Id, tick).F();
            Transform lt = lg.transform;
            if (fx.slots[i].Painted && fx.logArt != null)
            {
                float ks = (baseSr != null ? baseSr.transform.localScale.x : 1f) * sim.Cfg.LogWidth.F() / 1.2f;   // the log is a quarter bigger (uniform scale)
                float lh = fx.logArt.rect.height / fx.logArt.pixelsPerUnit * ks;
                SpriteFit.AnchorOnSurface(lt, lx, y, lh * 0.5f);
                SpriteFit.SetUniform(lt, ks);
            }
            else
            {
                Vector2 bs = fx.blank != null ? (Vector2)fx.blank.bounds.size : Vector2.one;
                float lw = sim.Cfg.LogWidth.F(), lh = 0.55f;
                SpriteFit.AnchorOnSurface(lt, lx, y, lh * 0.5f);
                lt.localScale = new Vector3(lw / Mathf.Max(0.01f, bs.x), lh / Mathf.Max(0.01f, bs.y), 1f);   // flat-colour placeholder block (no painted art), not a picture
            }
        }

        /// <summary>Sprout Lift: the painted stem hangs under the cap (own sprite, same uniform scale as the cap) and rises with it.</summary>
        internal static void AnimSprout(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer st = fx.slots[i].Part;
            if (st != null && fx.stem != null)
            {
                float ks = baseSr != null ? baseSr.transform.localScale.x : 1f;
                float sppu = fx.stem.pixelsPerUnit;
                float sh = fx.stem.rect.height / sppu * ks;
                Transform t = st.transform;
                SpriteFit.AnchorUnderSurface(t, x, y, fx.stemTopDropPx / sppu * ks, sh * 0.5f);
                SpriteFit.SetUniform(t, ks);
            }
        }

        /// <summary>Seesaw Leaf: the painted leaf tilts, the painted knob (own sprite, uniform scale of the leaf) stays under its middle.</summary>
        internal static void AnimSeesaw(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            float angle = SeesawAngle(sim, in s, p.Id, tick, fx.reduced);
            if (baseSr != null) baseSr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            SpriteRenderer kn = fx.slots[i].Part;
            if (kn != null && fx.knob != null)
            {
                float ks = baseSr != null ? baseSr.transform.localScale.x : 1f;
                float kppu = fx.knob.pixelsPerUnit;
                float kh = fx.knob.rect.height / kppu * ks;
                Transform t = kn.transform;
                SpriteFit.AnchorUnderSurface(t, x, y, fx.knobTopDropPx / kppu * ks, kh * 0.5f);
                SpriteFit.SetUniform(t, ks);
            }
        }

        // ------------------------------------------------------------------ attached-part motions (the Final Change 6 overlays)

        internal static void AnimDewdrop(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (!PartOf(fx, i, out ov, out a1, out a2)) return;
            SpriteFit.PlaceOnBottom(ov, a1, 0.9f, x, y + 0.02f, false);
        }

        internal static void AnimDragonfly(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (!PartOf(fx, i, out ov, out a1, out a2)) return;
            int ph = sim.DartPhase(p.Id, tick, s.CrumbleTick);
            Sprite perched = fx.Part("dragonfly_perched");
            bool flying = ph == 2 || ph == 4;
            Sprite pic = flying && a2 != null ? a2 : (perched != null ? perched : a1);
            // the art looks left: mirrored while it flies (or is about to fly) to the right; on the way back and at the far end it faces back
            int heading = (p.Dir == 0 ? 1 : p.Dir) * (ph >= 3 ? -1 : 1);
            ov.flipX = heading > 0;
            SpriteFit.PlaceOnBottom(ov, pic, 1.3f, x, y + 0.02f, false);
        }

        internal static void AnimFog(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (!PartOf(fx, i, out ov, out a1, out a2)) return;
            fx.PlaceCloud(i, ov, a1, sim.Cfg.FogCloudWidth.F(), sim.Cfg.FogHeight.F(), sim.FogX(p.Id, tick).F(), y);
        }

        internal static void AnimFoam(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (!PartOf(fx, i, out ov, out a1, out a2)) return;
            float fade = 0f;
            if (s.GroundId == p.Id) fade = Mathf.Clamp01((float)(s.Tick - s.LandTick) / Mathf.Max(1, sim.Cfg.FoamFadeTicks));   // the heap swells while the footing fades
            Sprite f = (a2 != null && p.Width.F() >= 6f && p.Id % 2 == 1) ? a2 : fx.Part("foam_heap_1");
            float off = (p.Id % 2 == 0 ? -0.22f : 0.22f) * p.Width.F();
            SpriteFit.PlaceOnBottom(ov, f != null ? f : a1, 1.1f + 0.9f * fade, x + off, y - 0.02f, false);
        }

        internal static void AnimMagnet(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (!PartOf(fx, i, out ov, out a1, out a2)) return;
            // a solid icon in front of its platform (behind the hero) with a gentle size pulse (about once a second; none with reduced motion)
            float pulse = fx.reduced ? 1f : 1f + 0.08f * Mathf.Sin(tick * 0.105f + p.Id);
            SpriteFit.PlaceOnBottom(ov, a1, MagnetIconWidth * pulse, x, y - 0.1f, false);
        }

        /// <summary>Pinwheel Gust: the cut wheel turns about its hub on the painted stick, at the scale of its platform piece (uniform, never stretched); the base art mirrors to Platform.Dir.</summary>
        internal static void AnimPinwheel(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (PartOf(fx, i, out ov, out a1, out a2) && baseSr != null && baseSr.sprite != null)
            {
                Transform t = ov.transform;
                int k = p.Width.F() < 2.5f ? 0 : (p.Width.F() < 3.5f ? 1 : 2);
                float ks = baseSr.transform.localScale.x, ppu = baseSr.sprite.pixelsPerUnit;
                int dir = p.Dir < 0 ? -1 : 1;
                float ws = PinwheelWheelScale(ks, ppu, a1.pixelsPerUnit);
                SpriteFit.SetUniform(t, ws);
                t.position = new Vector3(x + dir * PinwheelHubPx[k].x / ppu * ks, y + PinwheelHubPx[k].y / ppu * ks, 0f);
                ov.flipX = dir < 0;
                t.rotation = Quaternion.Euler(0f, 0f, fx.reduced ? 0f : -dir * (tick % 3600) * (360f * PinwheelTurnsPerSecond / SimConfig.TicksPerSecond));
            }
            AnimFlipToDir(fx, i, in p, sim, in s, tick, x, y, baseSr);
        }

        internal static void AnimSprinkler(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (!PartOf(fx, i, out ov, out a1, out a2)) return;
            bool fire = sim.SprinklerFiring(in p, tick);
            ov.enabled = fire;
            if (fire) SpriteFit.PlaceOnBottom(ov, (!fx.reduced && a2 != null && (tick / 5) % 2 == 1) ? a2 : fx.Part("sour_burst_a"), SprinklerBurstWidth, x, y + 0.35f, true);
        }

        internal static void AnimTorii(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (!PartOf(fx, i, out ov, out a1, out a2)) return;
            float sc = SpriteFit.ScaleToHeight(a1, 2.9f);   // underside of the lintel sits LintelHeight (2.6 u) above the slab
            SpriteFit.SetUniform(ov.transform, sc);
            SpriteFit.AnchorOnSurface(ov.transform, x, y, a1.bounds.size.y * sc * 0.5f);
        }

        internal static void AnimIncense(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (!PartOf(fx, i, out ov, out a1, out a2)) return;
            Sprite f = (!fx.reduced && a2 != null && (tick / 20) % 2 == 1) ? a2 : fx.Part("incense_mist_a");
            if (f == null) f = a1;
            if (fx.slots[i].CloudMid != null) fx.slots[i].CloudMid.sprite = f;
            if (fx.slots[i].CloudTop != null) fx.slots[i].CloudTop.sprite = f;
            fx.PlaceCloud(i, ov, f, sim.Cfg.MistHalfWidth.F() * 2f, sim.Cfg.MistHeight.F(), sim.MistX(p.Id, tick).F(), y);   // the cloud drifts with the Sim zone
        }

        /// <summary>Splitting Pier: the painted halves slide apart by the half gap of the Sim; their inner edges sit at x -/+ halfGap.</summary>
        internal static void AnimPier(SpecialPlatformFx fx, int i, in Platform p, Sim sim, in SimState s, int tick, float x, float y, SpriteRenderer baseSr)
        {
            SpriteRenderer ov; Sprite a1, a2;
            if (!PartOf(fx, i, out ov, out a1, out a2)) return;
            Transform t = ov.transform;
            float half = sim.PierHalfGap(in p, tick).F();
            float hw = p.Width.F() * 0.5f;
            float sc = baseSr != null ? baseSr.transform.localScale.x : 1f;
            SpriteFit.SetUniform(t, sc);
            float by = baseSr != null ? baseSr.transform.position.y : y;
            if (baseSr != null) { Vector3 bp = baseSr.transform.position; bp.x = x - half - hw * 0.5f; baseSr.transform.position = bp; }
            t.position = new Vector3(x + half + hw * 0.5f, by, 0f);
        }
    }
}
