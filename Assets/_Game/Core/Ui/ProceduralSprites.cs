using System.Collections.Generic;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// GENERIC view-engine piece (no game names): the ONE cache and the ONE texture bake for code-drawn sprites. A procedural sprite (a swirl, a ring, a slab, a fallback shape) is
    /// baked ONCE per app run under a key and reused by every run and retry; before, each retry built a new texture that was never destroyed (refactor audit B3). Hooks: the caller
    /// passes the bake function (<see cref="Get"/>) or a per-pixel function (<see cref="Bake"/>); the cache never knows what the picture shows. Named sprites go through
    /// <see cref="Get"/> (setup time), sprites with a computed key through <see cref="TryGet"/> / <see cref="Store"/> so a cache hit allocates nothing.
    /// </summary>
    public static class ProceduralSprites
    {
        /// <summary>Colour of the pixel (x, y) of a bake; y grows upwards in texture space.</summary>
        public delegate Color32 PixelFn(int x, int y);

        static readonly Dictionary<string, Sprite> named = new Dictionary<string, Sprite>();
        static readonly Dictionary<int, Sprite> keyed = new Dictionary<int, Sprite>();

        /// <summary>The sprite baked under <paramref name="key"/>; bakes it with <paramref name="bake"/> on the first call (or when Unity destroyed the old one).</summary>
        public static Sprite Get(string key, System.Func<Sprite> bake)
        {
            Sprite sp;
            if (named.TryGetValue(key, out sp) && sp != null) return sp;
            sp = bake();
            named[key] = sp;
            return sp;
        }

        /// <summary>The cached sprite of a computed key, or false.</summary>
        public static bool TryGet(int key, out Sprite sprite)
        {
            return keyed.TryGetValue(key, out sprite) && sprite != null;
        }

        /// <summary>Remembers a sprite under a computed key and returns it.</summary>
        public static Sprite Store(int key, Sprite sprite)
        {
            keyed[key] = sprite;
            return sprite;
        }

        /// <summary>Bakes a texture pixel by pixel and wraps it in a sprite (the sprite size in world units is w / pixelsPerUnit by h / pixelsPerUnit). <paramref name="name"/> may be null.</summary>
        public static Sprite Bake(int w, int h, PixelFn pixel, Vector2 pivot, float pixelsPerUnit, FilterMode filter, TextureWrapMode wrap, string name = null,
            SpriteMeshType meshType = SpriteMeshType.Tight, Vector4 border = default(Vector4))
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = filter, wrapMode = wrap };
            if (name != null) tex.name = name;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = pixel(x, y);
            tex.SetPixels32(px);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, pixelsPerUnit, 0, meshType, border);
            if (name != null) sp.name = name;
            return sp;
        }
    }
}
