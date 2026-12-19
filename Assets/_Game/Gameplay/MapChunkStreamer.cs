using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Pure decisions for the lazily loaded world-map pages (Play Console ANR hypothesis 2026-12-19: five big textures were loaded in one go on the main thread).
    /// Chunk 0 is the bottom page. View fractions run 0 (bottom of the map) to 1 (top). No Unity types, so it is unit tested in EditMode.
    /// </summary>
    public static class MapChunkWindow
    {
        /// <summary>Most chunks held in memory at once (visible ones always count, so a very tall view may exceed it).</summary>
        public const int MaxResident = 4;
        /// <summary>Chunks beyond the visible range that are requested ahead of the scroll.</summary>
        public const int Margin = 1;
        /// <summary>A resident chunk further than this many chunks from the visible range is released.</summary>
        public const int ReleaseDistance = 2;

        /// <summary>First and last chunk that touch the view [viewBottom, viewTop] (fractions of the whole map height, 0 = bottom). Empty map: first 0, last -1.</summary>
        public static void Visible(int count, float viewBottom, float viewTop, out int first, out int last)
        {
            if (count <= 0) { first = 0; last = -1; return; }
            if (viewTop < viewBottom) { float t = viewBottom; viewBottom = viewTop; viewTop = t; }
            first = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(viewBottom) * count), 0, count - 1);
            // a view edge exactly on a seam belongs to the chunk below the top edge
            float top = Mathf.Clamp01(viewTop) * count;
            last = Mathf.Clamp(Mathf.CeilToInt(top - 0.0001f) - 1, first, count - 1);
        }

        /// <summary>The view as map fractions from the normalized scroll position (1 = top, 0 = bottom), the content height and the viewport height.</summary>
        public static void ViewFractions(float normalized, float contentHeight, float viewHeight, out float viewBottom, out float viewTop)
        {
            float h = Mathf.Max(1f, contentHeight);
            float scrollable = Mathf.Max(0f, h - viewHeight);
            float bottomPx = Mathf.Clamp01(normalized) * scrollable;
            viewBottom = bottomPx / h;
            viewTop = Mathf.Min(1f, (bottomPx + Mathf.Min(viewHeight, h)) / h);
        }

        /// <summary>Distance in chunks from the visible range (0 inside it).</summary>
        public static int Distance(int index, int first, int last)
        {
            if (index < first) return first - index;
            if (index > last) return index - last;
            return 0;
        }

        public static bool IsVisible(int index, int first, int last) { return index >= first && index <= last; }

        /// <summary>Wanted = visible plus the margin on both sides.</summary>
        public static bool IsWanted(int index, int count, int first, int last)
        {
            return index >= 0 && index < count && Distance(index, first, last) <= Margin;
        }

        /// <summary>True when a resident chunk is far enough from the view to be released.</summary>
        public static bool IsReleasable(int index, int first, int last)
        {
            return Distance(index, first, last) > ReleaseDistance;
        }

        /// <summary>
        /// The next chunk to request, or -1. Visible chunks come first (lowest index first), then the margin,
        /// nearest first. A non-visible chunk is only requested while resident + pending is below MaxResident. Chunks that are resident, pending or failed are skipped.
        /// </summary>
        public static int NextToLoad(int count, int first, int last, bool[] resident, bool[] pending, bool[] failed)
        {
            int busy = 0;
            for (int i = 0; i < count; i++) if (resident[i] || pending[i]) busy++;
            for (int v = first; v <= last; v++)
                if (v >= 0 && v < count && !resident[v] && !pending[v] && !failed[v]) return v;
            if (busy >= MaxResident) return -1;
            for (int d = 1; d <= Margin; d++)
            {
                int lo = first - d, hi = last + d;
                if (lo >= 0 && lo < count && !resident[lo] && !pending[lo] && !failed[lo]) return lo;
                if (hi >= 0 && hi < count && !resident[hi] && !pending[hi] && !failed[hi]) return hi;
            }
            return -1;
        }

        /// <summary>The resident chunk to release now, or -1: the farthest releasable one, or (over the cap) the farthest non-visible one. Visible chunks are never returned.</summary>
        public static int NextToRelease(int count, int first, int last, bool[] resident)
        {
            int resCount = 0;
            for (int i = 0; i < count; i++) if (resident[i]) resCount++;
            int best = -1, bestDist = -1;
            for (int i = 0; i < count; i++)
            {
                if (!resident[i] || IsVisible(i, first, last)) continue;
                int d = Distance(i, first, last);
                bool over = resCount > MaxResident;
                if (!over && d <= ReleaseDistance) continue;
                if (d > bestDist) { bestDist = d; best = i; }
            }
            return best;
        }
    }

    /// <summary>
    /// Loads the world-map page textures one request at a time while the map scrolls and releases pages that are far away (CUX-1: no load hitch on the main thread).
    /// Slots whose page is not ready stay transparent over the sky colour behind the map; a page that fails to load shows the old flat colour. Everything is released
    /// when the map screen is destroyed.
    /// </summary>
    public sealed class MapChunkStreamer : MonoBehaviour
    {
        sealed class Slot { public string Path; public RawImage Raw; }

        static readonly Color Empty = new Color(1f, 1f, 1f, 0f);
        static readonly Color FailedColor = new Color(0.2f, 0.3f, 0.5f, 1f);

        readonly List<Slot> slots = new List<Slot>();
        ScrollRect scroll;
        RectTransform viewport, content;
        bool[] resident, pending, failed;
        Texture2D[] textures;
        ResourceRequest[] requests;
        int pendingCount;
        float lastN = -2f, lastContentH = -1f, lastViewH = -1f;

        /// <summary>Bottom-to-top slots. The streamer takes over the RawImage texture and colour.</summary>
        public void Init(ScrollRect scrollRect, RectTransform viewportRect, RectTransform contentRect, IList<string> resourcePaths, IList<RawImage> images)
        {
            scroll = scrollRect; viewport = viewportRect; content = contentRect;
            for (int i = 0; i < resourcePaths.Count; i++)
            {
                slots.Add(new Slot { Path = resourcePaths[i], Raw = images[i] });
                images[i].texture = null;
                images[i].color = Empty;
            }
            int n = slots.Count;
            resident = new bool[n]; pending = new bool[n]; failed = new bool[n];
            textures = new Texture2D[n]; requests = new ResourceRequest[n];
            enabled = n > 0;
        }

        void LateUpdate()
        {
            int n = slots.Count;
            if (n == 0 || scroll == null || viewport == null || content == null) return;
            float viewH = viewport.rect.height, contentH = content.rect.height;
            if (viewH < 2f || contentH < 2f) return;   // not laid out yet

            // finish requests (only polled while some are outstanding)
            bool changed = false;
            if (pendingCount > 0)
            {
                for (int i = 0; i < n; i++)
                {
                    if (!pending[i] || !requests[i].isDone) continue;
                    pending[i] = false; pendingCount--;
                    Texture2D tex = requests[i].asset as Texture2D;
                    requests[i] = null;
                    if (tex == null) { failed[i] = true; slots[i].Raw.color = FailedColor; }
                    else { textures[i] = tex; resident[i] = true; slots[i].Raw.texture = tex; slots[i].Raw.color = Color.white; }
                    changed = true;
                }
            }

            float nrm = scroll.verticalNormalizedPosition;
            if (!changed && pendingCount == 0 && Mathf.Abs(nrm - lastN) < 0.0005f && Mathf.Abs(contentH - lastContentH) < 0.5f && Mathf.Abs(viewH - lastViewH) < 0.5f && !NeedsWork(nrm, viewH, contentH)) return;
            lastN = nrm; lastContentH = contentH; lastViewH = viewH;

            float vb, vt;
            MapChunkWindow.ViewFractions(nrm, contentH, viewH, out vb, out vt);
            int first, last;
            MapChunkWindow.Visible(n, vb, vt, out first, out last);

            int rel = MapChunkWindow.NextToRelease(n, first, last, resident);
            if (rel >= 0) Release(rel);

            if (pendingCount == 0)   // one request at a time: at most one page upload per frame
            {
                int next = MapChunkWindow.NextToLoad(n, first, last, resident, pending, failed);
                if (next >= 0) Request(next);
            }
        }

        bool NeedsWork(float nrm, float viewH, float contentH)
        {
            int n = slots.Count, first, last;
            float vb, vt;
            MapChunkWindow.ViewFractions(nrm, contentH, viewH, out vb, out vt);
            MapChunkWindow.Visible(n, vb, vt, out first, out last);
            return MapChunkWindow.NextToLoad(n, first, last, resident, pending, failed) >= 0 || MapChunkWindow.NextToRelease(n, first, last, resident) >= 0;
        }

        void Request(int i)
        {
            try
            {
                ResourceRequest r = Resources.LoadAsync<Texture2D>(slots[i].Path);
                if (r == null) { failed[i] = true; slots[i].Raw.color = FailedColor; return; }
                requests[i] = r; pending[i] = true; pendingCount++;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[WorldMap] page load failed: " + slots[i].Path + " " + e.Message);
                failed[i] = true; slots[i].Raw.color = FailedColor;
            }
        }

        void Release(int i)
        {
            Slot s = slots[i];
            if (s.Raw != null) { s.Raw.texture = null; s.Raw.color = Empty; }
            if (textures[i] != null) Resources.UnloadAsset(textures[i]);
            textures[i] = null; resident[i] = false;
        }

        void OnDestroy()
        {
            if (slots.Count == 0) return;
            for (int i = 0; i < slots.Count; i++)
            {
                if (resident[i] && textures[i] != null) { Resources.UnloadAsset(textures[i]); textures[i] = null; resident[i] = false; }
                if (pending[i] && requests[i] != null)
                {
                    // the load cannot be cancelled: unload its texture as soon as it lands
                    requests[i].completed += op =>
                    {
                        Object a = ((ResourceRequest)op).asset;
                        if (a != null) Resources.UnloadAsset(a);
                    };
                    pending[i] = false;
                }
            }
            pendingCount = 0;
        }
    }
}
