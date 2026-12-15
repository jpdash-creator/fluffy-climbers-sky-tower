using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// GENERIC view-engine piece (no game names): the ONE place where a painted sprite is sized and placed. Every method scales a sprite UNIFORMLY (the same factor on x and y), so
    /// a picture is never stretched out of shape (owner rule CUX-9: no non-uniform scale, no stretched platform piece). The run view fits platform pieces, pickups, hazards,
    /// effects and backgrounds only through these helpers, so the no-stretch rule can be checked here once. Pure functions on a sprite, a pixel metric and numbers; the only
    /// hook is <see cref="PlatformMetric"/> (measured walkable island of a platform picture: body left/right, surface height, in the sprite's pixels).
    /// </summary>
    public static class SpriteFit
    {
        /// <summary>Uniform scale that makes the sprite's larger side exactly <paramref name="diameter"/> world units (a null sprite counts as 1 x 1).</summary>
        public static float ScaleToBox(Sprite sprite, float diameter)
        {
            Vector2 size = sprite != null ? (Vector2)sprite.bounds.size : Vector2.one;
            return diameter / Mathf.Max(size.x, size.y);
        }

        /// <summary>Uniform scale that makes the sprite exactly <paramref name="worldWidth"/> wide.</summary>
        public static float ScaleToWidth(Sprite sprite, float worldWidth)
        {
            return worldWidth / Mathf.Max(0.01f, sprite.bounds.size.x);
        }

        /// <summary>Uniform scale that makes the sprite exactly <paramref name="worldHeight"/> tall.</summary>
        public static float ScaleToHeight(Sprite sprite, float worldHeight)
        {
            return worldHeight / Mathf.Max(0.01f, sprite.bounds.size.y);
        }

        /// <summary>Height of the sprite after <see cref="ScaleToWidth"/>.</summary>
        public static float HeightAtWidth(Sprite sprite, float worldWidth)
        {
            return sprite.bounds.size.y * worldWidth / Mathf.Max(0.01f, sprite.bounds.size.x);
        }

        /// <summary>Cover fit: the smallest uniform scale at which the sprite fills a width x height rectangle (the rest is cropped, never stretched); <paramref name="margin"/> 1.002 hides edge pixel rows.</summary>
        public static float ScaleToCover(Sprite sprite, float width, float height, float margin)
        {
            Vector2 size = sprite.bounds.size;
            return Mathf.Max(width / size.x, height / size.y) * margin;
        }

        /// <summary>Uniform scale that makes the measured walkable body (BodyRight - BodyLeft pixels at <paramref name="pixelsPerUnit"/>) exactly <paramref name="bodyWorldWidth"/> wide.</summary>
        public static float ScaleToBody(in PlatformMetric metric, float pixelsPerUnit, float bodyWorldWidth)
        {
            return bodyWorldWidth / ((metric.BodyRight - metric.BodyLeft) / pixelsPerUnit);
        }

        /// <summary>Vertical offset of a piece's centre that puts its walking surface on the platform line (the centre sits H/2 - SurfaceY pixels below the surface).</summary>
        public static float SurfaceOffsetY(in PlatformMetric metric, float pixelsPerUnit, float scale)
        {
            return -(metric.H * 0.5f - metric.SurfaceY) / pixelsPerUnit * scale;
        }

        /// <summary>Sets the same scale on x and y (z stays 1).</summary>
        public static void SetUniform(Transform t, float scale)
        {
            t.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// THE attached-part anchor rule (owner refactor RUN-10), part 1: a part that STANDS ON the platform's walking surface. Its centre sits <paramref name="centreLift"/> above the surface
        /// line (half the part's drawn height, plus or minus a small sink), centred on the platform's current x. Used by overlays, the rolling log, the lintel and the shelter roof.
        /// </summary>
        public static void AnchorOnSurface(Transform t, float x, float surfaceY, float centreLift)
        {
            t.position = new Vector3(x, surfaceY + centreLift, 0f);
        }

        /// <summary>The attached-part anchor rule, part 2: a part that HANGS UNDER the surface (a stem, a pivot knob). Its top edge is <paramref name="drop"/> below the surface line, so its centre is <paramref name="halfHeight"/> lower still.</summary>
        public static void AnchorUnderSurface(Transform t, float x, float surfaceY, float drop, float halfHeight)
        {
            t.position = new Vector3(x, surfaceY - drop - halfHeight, 0f);
        }

        /// <summary>Draws a part uniformly scaled to a world width, centred on x, its bottom edge at yBottom (soft fields get a little transparency).</summary>
        public static void PlaceOnBottom(SpriteRenderer sr, Sprite sprite, float worldWidth, float x, float yBottom, bool soft)
        {
            if (sprite == null) return;
            sr.sprite = sprite;
            Vector2 sz = sprite.bounds.size;
            float sc = worldWidth / Mathf.Max(0.01f, sz.x);
            Transform t = sr.transform;
            t.localScale = new Vector3(sc, sc, 1f);
            AnchorOnSurface(t, x, yBottom, sz.y * sc * 0.5f);
            Color c = sr.color;
            c.a = soft ? 0.75f : 1f;
            sr.color = c;
        }
    }
}
