using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// GENERIC view-engine piece (no game names): helpers for index-based "slot" arrays, one struct per simulated object instead of several parallel arrays.
    /// A view keeps one slot per platform / pickup / hazard index; the slot holds everything the view stores for that index (renderer, cached transform,
    /// base scale, pose, offsets, attached parts). The three operations every slot array needs are here: <see cref="Resize"/> / <see cref="Grow"/> when the
    /// simulated world grows, and <see cref="ShiftDown"/> when an endless world re-bases (the first k indices are dropped and every slot moves down by k,
    /// so a stored second frame, pose or attached part always stays with ITS object). All in place; the only allocation is the rare array growth.
    /// Hooks: none (pure data helpers). The slot struct itself is owned by the view that uses it (see <see cref="PlatformViewSlot"/>).
    /// </summary>
    public static class ViewSlots
    {
        /// <summary>Makes the array exactly n long (new when null); existing slots keep their place.</summary>
        public static void Resize<T>(ref T[] slots, int n)
        {
            if (slots == null) slots = new T[n];
            else if (slots.Length != n) System.Array.Resize(ref slots, n);
        }

        /// <summary>Makes the array at least n long (new when null); never shrinks.</summary>
        public static void Grow<T>(ref T[] slots, int n)
        {
            if (slots == null) slots = new T[n];
            else if (slots.Length < n) System.Array.Resize(ref slots, n);
        }

        /// <summary>Moves the contents of a slot array down by k (the first k are dropped) and clears the tail. In place, no allocation.</summary>
        public static void ShiftDown<T>(T[] slots, int k)
        {
            if (slots == null || k <= 0) return;
            if (k >= slots.Length) { System.Array.Clear(slots, 0, slots.Length); return; }
            System.Array.Copy(slots, k, slots, 0, slots.Length - k);
            System.Array.Clear(slots, slots.Length - k, k);
        }
    }

    /// <summary>
    /// Everything a run view stores for one platform index: its pooled renderer, the cached transform, the uniform base scale of the painted piece, the painted pose in use
    /// (0 = not a posed platform), the sprite offset that puts the piece's walking surface on the platform line, and one attached part (e.g. a roof) that follows the platform.
    /// </summary>
    public struct PlatformViewSlot
    {
        public SpriteRenderer Sr;
        public Transform Tf;
        public float BaseScaleX;
        public int Pose;
        public float OffX, OffY;
        public SpriteRenderer Attached;

        /// <summary>
        /// Puts a painted piece on this platform: the sprite, the draw mode, ONE uniform scale (never stretched, CUX-9) and the offset that puts the piece's walking surface on the platform line.
        /// <paramref name="metric"/> is the measured island of the DRAWN sprite (its pixels per unit are read from the sprite).
        /// </summary>
        public void PlacePiece(SpriteRenderer sr, Sprite sprite, in PlatformMetric metric, float scale, SpriteDrawMode mode)
        {
            sr.sprite = sprite;
            sr.drawMode = mode;
            SpriteFit.SetUniform(sr.transform, scale);
            BaseScaleX = scale;
            OffY = SpriteFit.SurfaceOffsetY(in metric, sprite.pixelsPerUnit, scale);
        }

        /// <summary>True while a renderer is assigned (the platform is inside the window).</summary>
        public bool Live { get { return Sr != null; } }

        /// <summary>Gives the renderer back to the pool and clears the live fields (pose, scale and offsets stay: the next Setup rewrites them). Returns false when the slot was not live.</summary>
        public bool Release(System.Collections.Generic.Stack<SpriteRenderer> pool)
        {
            if (Sr == null) return false;
            Sr.gameObject.SetActive(false);
            pool.Push(Sr);
            Sr = null;
            Tf = null;
            return true;
        }
    }
}
