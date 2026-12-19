using System;
using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>World map screen of the meta scene: painted pages, region pins, name-tag planner, unlock popup (moved out of MetaController.cs, UI-13; partial class so private members and test reflection keep working).</summary>
    public sealed partial class MetaController
    {
        // World map (Tools/art_pipeline/build_world_map.py): 10 stitched segments of 3 regions each, bottom to top, in the Resources/Map chunks.
        [System.Serializable] class MapChunkMeta { public string file; public int height; }
        [System.Serializable] class MapSpanMeta { public int bottom; public int height; }
        // The painted world-map pages (owner, 2026-10-24): one tall image per 5 regions, with the 5 marker positions (x across, y up from the bottom, 0..1).
        [System.Serializable] class PaintedMarker { public float x, y; public string tagSide; }   // tagSide "below": the name tag is tried below the icon first
        [System.Serializable] class PaintedPage { public string file; public PaintedMarker[] markers = new PaintedMarker[0]; }
        [System.Serializable] class PaintedPages { public int width = 1080, height = 1922; public PaintedPage[] pages = new PaintedPage[0]; }
        [System.Serializable] class WorldMapMeta
        {
            public int width = 1080, totalHeight = 15764;
            public MapChunkMeta[] chunks = new MapChunkMeta[0];
            public MapSpanMeta[] segmentSpans = new MapSpanMeta[0];
        }

        /// <summary>Height of the map's HUD strip below the safe-area top: back button (20 + 150) plus a gap. The map viewport starts under it.</summary>
        /// <summary>Cloud pad under the lowest painted page: as tall as the tab bar plus the Rewards button strip, so the first pin is never covered when the map is scrolled to the bottom.</summary>
        const float MapBottomPad = 0f;   // the painted art (its own clouds at the bottom corners) runs to the bottom edge of the screen: no pad, no blank band (owner 2026-11-02)
        const float MapTopBar = 330f;                                             // fixed bar (home, title, wallet); the map scrolls below it
        static readonly float[] PinRise = { 0.24f, 0.50f, 0.78f };                 // height of a segment's three regions, bottom to top
        static readonly float[] PinSide = { 0.30f, 0.68f, 0.34f };                 // left / right / left, so the pins zig-zag up the map
        // Hand-placed pins (owner list 6, 2026-10-20): region index -> (x across the map, height inside the region's segment), both 0..1.
        static readonly Dictionary<int, Vector2> PinSpots = new Dictionary<int, Vector2>
        {
            { 1, new Vector2(0.20f, 0.30f) },    // on the green grass of the floating meadow
            { 2, new Vector2(0.11f, 0.56f) },    // at the big purple mushroom on the left
            { 7, new Vector2(0.17f, 0.26f) },    // by the big tree on the left
            { 8, new Vector2(0.40f, 0.46f) },    // on the sand dune hump
            { 9, new Vector2(0.81f, 0.64f) },    // just above the red flag of the pirate ship
            { 10, new Vector2(0.88f, 0.14f) },   // on the blue toy block at the right
        };
        static float lastMapOffset = -1f; static int lastMapCurrent = -1;                                          // scroll position kept while visiting a region's levels
        RectTransform mapContent, mapViewport, mapRoot;   // mapRoot = the scroll content (art + bottom cloud pad); mapContent = the painted art only
        ScrollRect mapScroll;
        float mapAspect = 1f, mapWidthSeen = -1f, mapHeightSeen = -1f;
        int mapCurrent;

        // ---------------- world map ----------------

        /// <summary>The painted world map (the 10 stitched region paintings with a pin for every region): the main map (owner, 2026-10-24).</summary>
        public void ShowMap()
        {
            BuildMap();
            MaybeShowHeroReveal();
        }

        void BuildMap()
        {
            NewScreen("Map");
            currentRegionId = null;
            mapContent = null;
            Image bgFill = UiKit.AddImage(screenRoot, "Bg", null, new Color(0.10f, 0.14f, 0.25f, 1f));
            UiKit.Stretch(bgFill.rectTransform);
            bgFill.transform.SetAsFirstSibling();

            WorldMapMeta meta = new WorldMapMeta();
            TextAsset metaAsset = Resources.Load<TextAsset>("Map/world_map");
            if (metaAsset != null) meta = JsonUtility.FromJson<WorldMapMeta>(metaAsset.text);
            // Painted pages replace the old stitched segments when they exist (regions 1-5 on page 1, 6-10 on page 2, ...).
            PaintedPages painted = null;
            TextAsset pagesAsset = Resources.Load<TextAsset>("Map/painted_pages");
            if (pagesAsset != null)
            {
                painted = JsonUtility.FromJson<PaintedPages>(pagesAsset.text);
                if (painted == null || painted.pages == null || painted.pages.Length == 0) painted = null;
            }
            if (painted != null)
            {
                meta = new WorldMapMeta { width = painted.width, totalHeight = painted.height * painted.pages.Length, chunks = new MapChunkMeta[painted.pages.Length], segmentSpans = new MapSpanMeta[0] };
                for (int pi = 0; pi < painted.pages.Length; pi++) meta.chunks[pi] = new MapChunkMeta { file = painted.pages[pi].file, height = painted.height };
                bgFill.color = new Color(0.55f, 0.78f, 1f, 1f);
            }
            int total = Mathf.Max(1, meta.totalHeight);

            // Scrolling viewport below the fixed top bar. Its content keeps the art's aspect, so the map is never stretched.
            mapViewport = UiKit.Rect(screenRoot, "MapViewport");   // full-bleed (under the notch and system bars); the HUD sits in the safe area above it
            mapViewport.SetSiblingIndex(screen.GetSiblingIndex());
            UiKit.Stretch(mapViewport);
            mapViewport.offsetMax = Vector2.zero;   // full screen again (owner 2026-11-02): the map fills the width and runs under the top bar, which only fades over it
            mapViewport.offsetMin = Vector2.zero;   // the map runs to the very bottom of the screen (owner 2026-11-02): the tab bar and the Rewards button sit over it; a cloud pad (MapBottomPad) keeps pins clear of them
            mapViewport.gameObject.AddComponent<RectMask2D>();
            Image hit = mapViewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            mapRoot = UiKit.Rect(mapViewport, "MapScrollContent");
            mapRoot.anchorMin = new Vector2(0f, 1f);
            mapRoot.anchorMax = new Vector2(1f, 1f);
            mapRoot.pivot = new Vector2(0.5f, 1f);
            mapRoot.offsetMin = mapRoot.offsetMax = Vector2.zero;
            mapRoot.gameObject.AddComponent<CanvasGroup>().alpha = 0f;   // shown once the first layout pass has placed it
            mapContent = UiKit.Rect(mapRoot, "MapContent");
            mapContent.anchorMin = new Vector2(0f, 1f);
            mapContent.anchorMax = new Vector2(1f, 1f);
            mapContent.pivot = new Vector2(0.5f, 1f);
            mapContent.offsetMin = mapContent.offsetMax = Vector2.zero;
            mapAspect = (float)meta.width / total;   // content height follows the viewport width (SizeMap), so the art is never stretched
            var scroll = UiKit.ScrollList(mapViewport, mapRoot, sensitivity: 60f);
            mapScroll = scroll;

            // Page textures stream in lazily (MapChunkStreamer): the slots are laid out at once, the pictures load one per frame near the view and are released far from it.
            float bottomPx = 0f;
            var chunkPaths = new List<string>();
            var chunkImages = new List<RawImage>();
            foreach (MapChunkMeta c in meta.chunks)
            {
                var raw = UiKit.Rect(mapContent, c.file).gameObject.AddComponent<RawImage>();
                raw.raycastTarget = false;
                raw.rectTransform.anchorMin = new Vector2(0f, bottomPx / total);
                raw.rectTransform.anchorMax = new Vector2(1f, (bottomPx + c.height) / total);
                raw.rectTransform.offsetMin = raw.rectTransform.offsetMax = Vector2.zero;
                bottomPx += c.height;
                chunkPaths.Add("Map/" + c.file);
                chunkImages.Add(raw);
            }
            var streamer = mapContent.gameObject.AddComponent<MapChunkStreamer>();
            streamer.Init(scroll, mapViewport, mapContent, chunkPaths, chunkImages);

            float currentRise = 0f;
            pinTags.Clear();
            tagLayout = painted;
            int current = Mathf.Clamp(progress.HighestUnlockedRegionIndex(), 1, Mathf.Max(1, GameSession.PlayableRegions));
            mapCurrent = current;
            for (int i = 1; i <= 30; i++)
            {
                RegionDef region = repo.TryGetRegionByIndex(i);
                if (region == null) continue;
                if (painted != null)
                {
                    int pg = (i - 1) / 5, mk = (i - 1) % 5;
                    if (pg >= painted.pages.Length || mk >= painted.pages[pg].markers.Length) continue;   // that page is not painted yet
                    PaintedMarker m = painted.pages[pg].markers[mk];
                    float prise = (pg * painted.height + m.y * painted.height) / total;
                    AddRegionPin(region, new Vector2(m.x, prise), 1, 0f, 0f, TagKit.MapTextMaxWidth, TagSideMode(m.tagSide));
                    if (i == current) currentRise = prise;
                    continue;
                }
                int seg = (i - 1) / 3, k = (i - 1) % 3;
                MapSpanMeta span = seg < meta.segmentSpans.Length ? meta.segmentSpans[seg] : new MapSpanMeta { bottom = seg * 1538, height = 1538 };
                float inSeg = PinRise[k];
                float side = seg % 2 == 0 ? PinSide[k] : 1f - PinSide[k];
                Vector2 spot;
                if (PinSpots.TryGetValue(i, out spot)) { side = spot.x; inSeg = spot.y; }
                float rise = (span.bottom + span.height * inSeg) / total;
                AddRegionPin(region, new Vector2(side, rise));
                if (i == current) currentRise = rise;
            }

            if (painted != null)
            {
                var replanner = mapContent.gameObject.AddComponent<MapTagReplanner>();
                replanner.Content = mapContent;
                replanner.OnSize = ReplanTags;   // plans the tags against the real content size, again when it changes
            }

            // No cloud shapes along the bottom edge: the painted art runs to the bottom of the screen on its own. The six opaque white puffs that were drawn there merged
            // into a flat white band behind the bottom bar (Final Bugs 2 #38).

            // Soft cloud bands over the joins between the painted pages (owner, 2026-10-24: clouds separate the six sets).
            if (painted != null)
            {
                for (int pj = 1; pj < painted.pages.Length; pj++)
                {
                    float seam = pj * (float)painted.height / total;
                    float[] cx = { 0.12f, 0.34f, 0.56f, 0.78f, 0.95f };
                    for (int c = 0; c < cx.Length; c++)
                    {
                        Image cloud = UiKit.AddImage(mapContent, "SeamCloud", Theme.RoundSprite, new Color(1f, 1f, 1f, 0.92f));
                        cloud.type = Image.Type.Sliced;
                        cloud.preserveAspect = false;
                        cloud.pixelsPerUnitMultiplier = 0.3f;
                        cloud.raycastTarget = false;
                        cloud.rectTransform.anchorMin = cloud.rectTransform.anchorMax = new Vector2(cx[c], seam);
                        cloud.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                        cloud.rectTransform.sizeDelta = new Vector2(380f + (c % 2) * 90f, 150f + (c % 3) * 30f);
                        cloud.rectTransform.anchoredPosition = new Vector2(0f, (c % 2 == 0 ? 18f : -14f));
                    }
                }
            }

            // The painted pages 2+ end in a flat white strip (about 130 to 200 px, with a stub of the path) where they meet the page below. On tall screens the first
            // view reaches over that seam and showed a white band. A sky-blue fade (the sky colour of the page tops) over the bottom of each upper page turns it
            // into sky behind the seam clouds; no pin sits there (markers are at 12 percent of a page or higher).
            if (painted != null)
            {
                for (int pj = 1; pj < painted.pages.Length; pj++)
                {
                    float seam = pj * (float)painted.height / total;
                    Image sky = UiKit.AddImage(mapContent, "SeamSky", Theme.GradientDownSprite, new Color(0.51f, 0.87f, 0.98f, 1f));
                    sky.preserveAspect = false;
                    sky.raycastTarget = false;
                    RectTransform sr = sky.rectTransform;
                    sr.anchorMin = new Vector2(0f, seam);
                    sr.anchorMax = new Vector2(1f, seam);
                    sr.pivot = new Vector2(0.5f, 1f);
                    sr.sizeDelta = new Vector2(0f, 260f);
                    sr.anchoredPosition = Vector2.zero;
                    sr.localScale = new Vector3(1f, -1f, 1f);   // the sprite is opaque at the top: flipped, it is opaque at the seam and clear 260 px above it
                    sky.transform.SetAsFirstSibling();
                    sky.transform.SetSiblingIndex(painted.pages.Length);   // above the page pictures, below the pins and clouds
                }
            }

            // Fixed overlay: dark top bar with the home button, the title and the wallet.
            Image bar = UiKit.AddImage(screen, "TopBacking", Theme.GradientDownSprite, new Color(0.04f, 0.06f, 0.16f, 0.50f));   // a fade, not a band
            bar.preserveAspect = false;
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = new Vector2(0f, 1f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.pivot = new Vector2(0.5f, 1f);
            bar.rectTransform.offsetMin = new Vector2(0f, -MapTopBar);
            bar.rectTransform.offsetMax = Vector2.zero;
            AddPillRow();
            AddBack("Menu", ShowMenu);
            AddTabBar(-1, false);   // Shop | Character | Daily Rewards (the Rewards button is the third bar item now, B5.d)
            BundleTimerButton.Attach(screen, progress, art, BundleHost(), RefreshWallet, true, BundleTimerButton.MapLift);   // timer bundle offer, bottom left, raised on the map (docs/26)

            CenterMap(currentRise);
            StartCoroutine(CenterMapAgain(currentRise));
        }

        System.Collections.IEnumerator CenterMapAgain(float rise)
        {
            yield return null;     // again after the first real layout passes (the canvas size and safe area settle then)
            CenterMap(rise);
            if (mapRoot != null) mapRoot.GetComponent<CanvasGroup>().alpha = 1f;
            yield return null;
            CenterMap(rise);
        }

        /// <summary>Content height = viewport width / art aspect. Done by hand: it is exact on the frame it runs and the ScrollRect sees it at once.</summary>
        void SizeMap()
        {
            float w = mapViewport.rect.width;
            mapWidthSeen = w;
            mapHeightSeen = mapViewport.rect.height;
            float artH = w / mapAspect;
            mapContent.sizeDelta = new Vector2(0f, artH);
            mapRoot.sizeDelta = new Vector2(0f, artH + MapBottomPad);   // art plus the cloud pad under it
        }

        void CenterMap(float rise)
        {
            if (mapContent == null || mapViewport == null || mapScroll == null) return;
            Canvas.ForceUpdateCanvases();
            if (mapViewport.rect.height < 2f) return;   // not laid out yet; the next pass does it
            SizeMap();
            float artH = mapContent.rect.height, viewH = mapViewport.rect.height;
            float scrollable = Mathf.Max(1f, artH + MapBottomPad - viewH);
            float n = lastMapOffset >= 0f && lastMapCurrent == mapCurrent
                ? lastMapOffset
                : 1f - Mathf.Clamp01(((1f - rise) * artH - viewH * 0.5f) / scrollable);
            mapScroll.verticalNormalizedPosition = n;     // 0 = bottom of the map, 1 = top (the ScrollRect keeps its own bounds right)
        }

        /// <summary>Where one region's name tag sits: Mode 1 below, 2 above, 4 right, 3 left of the pin, shifted by Dx/Dy map units, text wrapped at MaxW.</summary>
        struct TagSpot { public int Mode; public float Dx, Dy, MaxW, Score; }

        /// <summary>painted_pages.json "tagSide" to a tag mode: below 1, above 2, left 3, right 4, anything else 0 (no preference).</summary>
        public static int TagSideMode(string side)
        {
            switch (side)
            {
                case "below": return 1;
                case "above": return 2;
                case "left": return 3;
                case "right": return 4;
                default: return 0;
            }
        }

        static float TagOverlap(Rect a, Rect b, bool hard)
        {
            float ox = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float oy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            if (ox <= 0f || oy <= 0f) return 0f;
            return hard ? ox * oy + 1000f : ox * oy * 0.01f;
        }

        /// <summary>
        /// Candidate search for every name tag (owner 2026-10-25: no tag covers a pin or another tag). For each pin, in order, candidates are tried
        /// from the most natural to the least: text width (single line, then wrapped at 340 and 240 units), then the shift along the pin's side
        /// (0, +-50, +-100 ... units), then below, above, right, left. A candidate is free when, on the REAL map content size (width and height read from
        /// mapContent once it is laid out, re-planned when that size changes), it stays 44 units inside the edges, keeps 8 units from every pin (160 wide, plus the padlock) and from
        /// every tag placed before it. The first free candidate wins; if none is free the one with the least overlap is used (seam clouds only soften the
        /// choice). Text never shrinks.
        /// </summary>
        static Dictionary<int, TagSpot> PlanTags(List<PinTag> pinList, PaintedPages painted, Vector2 mapSize)
        {
            const float gap = 8f, edge = TagKit.EdgeMargin, cloudHalf = 110f;
            var ownPin = new Rect(-80f, -84f, 168f, 164f);                                   // the pin button plus its padlock (8 right, 4 below)
            var otherPin = new Rect(-80f - gap, -84f - gap, 168f + 2f * gap, 164f + 2f * gap);
            float[] scales = { 1f };   // the REAL map size is planned (mapSize), no guessed scales
            float[] maxWs = { TagKit.MapTextMaxWidth, 340f, 240f, 190f };
            float[] offs = { 0f, 50f, -50f, 100f, -100f, 150f, -150f, 220f, -220f, 300f, -300f, 400f, -400f };
            float[] exts = { 0f, 40f, 90f };   // pushes the tag further from its pin when the pin's own side is crowded
            int[] order = { 1, 2, 4, 3 };   // below, above, right, left
            var plan = new Dictionary<int, TagSpot>();
            var keys = new List<int>();
            var centres = new List<Vector2>();   // map pixels of the painted art (y grows upward)
            var labels = new List<string>();
            var prefers = new List<int>();       // the side the map data asks for first (1 below, 3 left), 0 = no preference
            var hasTags = new List<bool>();      // false: the pin shows no name tag (C1.a, names hidden): it only stays an obstacle for the other tags
            float pw = mapSize.x, ph = mapSize.y / Mathf.Max(1, painted.pages.Length);   // one painted page is ph high; seams sit at multiples of it
            foreach (PinTag pt in pinList)
            {
                keys.Add(pt.Region.Index);
                centres.Add(new Vector2(pt.Anchor.x * mapSize.x, pt.Anchor.y * mapSize.y));   // real pin centres (y grows upward)
                labels.Add(pt.Label);
                prefers.Add(pt.Prefer);
                hasTags.Add(pt.HasTag);
            }
            int n = keys.Count;
            var placedRel = new Rect[n];   // each placed tag, relative to its own pin centre
            for (int k = 0; k < n; k++)
            {
                if (!hasTags[k]) { plan[keys[k]] = new TagSpot { Mode = 1, MaxW = maxWs[0] }; placedRel[k] = new Rect(0f, 0f, 0f, 0f); continue; }
                float bestScore = float.MaxValue;
                var best = new TagSpot { Mode = 1, MaxW = maxWs[0] };
                Rect bestRel = new Rect(0f, 0f, 0f, 0f);
                float widestWord = TagKit.WidestWord(labels[k], 36, false, true);   // a wrap width below this would split a word
                for (int pass = prefers[k] != 0 ? 0 : 1; pass < 2; pass++)
                {
                if (pass == 1 && prefers[k] != 0 && bestScore < 1000f) break;   // the preferred side was free (clouds only soften): keep it, else fall back to every side
                float prevW = -1f;
                for (int wi = 0; wi < maxWs.Length && bestScore > 0f; wi++)
                {
                    float effW = Mathf.Max(maxWs[wi], widestWord);   // widen instead of splitting a word
                    if (Mathf.Abs(effW - prevW) < 0.5f) continue;   // same effective width as the previous candidate (widths run from wide to narrow)
                    prevW = effW;
                    Vector2 sz = TagKit.BackingSize(labels[k], 36, false, true, effW);
                    for (int ei = 0; ei < exts.Length && bestScore > 0f; ei++)
                    for (int oi = 0; oi < offs.Length && bestScore > 0f; oi++)
                    {
                        for (int oo = 0; oo < order.Length && bestScore > 0f; oo++)
                        {
                            int mode = order[oo];
                            if (pass == 0 && mode != prefers[k]) continue;   // the map data asked for one side ("below" or "left"): only that side in the first pass
                            bool vertical = mode == 1 || mode == 2;   // below / above slide sideways, right / left slide up and down
                            float off = offs[oi], ext = exts[ei];
                            if (!vertical && Mathf.Abs(off) > 220f) continue;
                            float dx = vertical ? off : 0f, dy = vertical ? 0f : off;
                            Rect rel;
                            switch (mode)
                            {
                                case 1: rel = new Rect(-sz.x / 2f + dx, -86f - ext - sz.y, sz.x, sz.y); break;     // the tag's top is 6 below the pin's bottom
                                case 2: rel = new Rect(-sz.x / 2f + dx, 86f + ext, sz.x, sz.y); break;
                                case 4: rel = new Rect(90f + ext, -sz.y / 2f + dy, sz.x, sz.y); break;
                                default: rel = new Rect(-90f - ext - sz.x, -sz.y / 2f + dy, sz.x, sz.y); break;
                            }
                            float score = 0f;
                            for (int si = 0; si < scales.Length; si++)
                            {
                                float s = scales[si];
                                Vector2 c = centres[k] * s;
                                var tag = new Rect(c.x + rel.x, c.y + rel.y, rel.width, rel.height);
                                if (tag.xMin < edge) score += (edge - tag.xMin) * 10f + 1000f;
                                if (tag.xMax > pw * s - edge) score += (tag.xMax - (pw * s - edge)) * 10f + 1000f;
                                for (int j = 0; j < n; j++)
                                {
                                    Vector2 cj = centres[j] * s;
                                    Rect pr = j == k ? ownPin : otherPin;
                                    score += TagOverlap(tag, new Rect(cj.x + pr.x, cj.y + pr.y, pr.width, pr.height), true);
                                    if (j < k && placedRel[j].width > 0f)
                                    {
                                        Rect t2 = placedRel[j];
                                        score += TagOverlap(tag, new Rect(cj.x + t2.x - gap, cj.y + t2.y - gap, t2.width + 2f * gap, t2.height + 2f * gap), true);
                                    }
                                }
                                // keep-outs at the bottom of the lowest page (map scrolled to the bottom: map units = canvas units): tab bar strip (Shop | Character | Rewards, no floating Rewards button), bundle timer button
                                const float notchLift = 48f;   // the notch/gesture inset lifts the bottom controls by up to about this much
                                score += TagOverlap(tag, new Rect(0f, 0f, pw * s, ToyKit.TabBarButtonTop + 8f + notchLift), true);
                                score += TagOverlap(tag, new Rect(8f, ToyKit.TabBarReserve + BundleTimerButton.MapLift, 236f + 0.03f * pw * s, 236f + notchLift), true);   // spans the timer button with and without the notch lift
                                for (int pj = 1; pj < painted.pages.Length; pj++)
                                    score += TagOverlap(tag, new Rect(0f, pj * ph * s - cloudHalf, pw * s, cloudHalf * 2f), false);
                            }
                            if (score < bestScore - 0.001f)
                            {
                                bestScore = score;
                                best = new TagSpot { Mode = mode, Dx = dx + (mode == 4 ? ext : (mode == 3 ? -ext : 0f)), Dy = dy + (mode == 2 ? ext : (mode == 1 ? -ext : 0f)), MaxW = effW, Score = score };
                                bestRel = rel;
                            }
                        }
                    }
                }
                }   // pass
                plan[keys[k]] = best;
                placedRel[k] = bestRel;
            }
            return plan;
        }

        /// <summary>A round pin on the map with a slim dark name tag beside it. Locked and not-yet-built regions show a padlock.</summary>
        void AddRegionPin(RegionDef region, Vector2 anchor, int tagMode = 0, float tagDx = 0f, float tagDy = 0f, float tagMaxW = TagKit.MapTextMaxWidth, int preferMode = 0)   // preferMode 1 = the map data asks for the tag below the icon (tried first by PlanTags). mode: 0 beside the pin, 1 below, 2 above, 3 left, 4 right
        {
            bool playable = progress.IsRegionPlayable(region);
            bool unlocked = progress.IsRegionUnlocked(region);
            // Per-setting progress (Final Change 1): "started" = a level cleared on ANY Gameplay setting, "completed" = all levels cleared on ONE setting (the rule that opens the next region).
            bool started = false;
            if (playable) foreach (string id in region.Levels) if (progress.IsLevelCleared(id)) { started = true; break; }
            bool completed = playable && progress.IsRegionCompleteInAnySetting(region);

            // MapNodes order from the art sheet: unlocked, current, completed, locked, teaser, ring.
            int sprite = !playable ? 4 : (!unlocked ? 3 : (completed ? 2 : (started ? 1 : 0)));
            Sprite nodeSprite = art != null ? ArtCatalog.Pick(art.MapNodes, sprite) : null;

            // The painted medallion of this region (docs/16 section D, owner 2026-10-24); the old node art is the fallback.
            string slug = region.Id.Length > 11 ? region.Id.Substring(11) : region.Id;
            Sprite painted = Resources.Load<Sprite>("Art/Pins/pin_" + slug);
            bool current = region.Index == mapCurrent && unlocked && playable;
            float pin = painted != null ? 160f : 110f;
            Button b = UiKit.AddButton(mapContent, "Region" + region.Index, "", painted != null ? painted : nodeSprite, Color.white, new Vector2(pin, pin), () => OnRegionTapped(region), 40);
            b.GetComponent<A11yLabel>().Text = region.Name + (unlocked ? "" : (playable ? ", locked" : ", coming soon"));
            RectTransform rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            b.GetComponent<Image>().preserveAspect = true;
            if (painted != null)
            {
                if (!(playable && unlocked)) b.GetComponent<Image>().color = new Color(0.55f, 0.58f, 0.68f, 1f);   // locked: grey, with a padlock on top
                if (!(playable && unlocked))
                {
                    Image lk = UiKit.AddImage(rt, "Lock", ToyKit.Get("icon_lock"), Color.white);
                    lk.rectTransform.anchorMin = lk.rectTransform.anchorMax = new Vector2(1f, 0f);
                    lk.rectTransform.pivot = new Vector2(1f, 0f);
                    lk.rectTransform.sizeDelta = new Vector2(72f, 72f);
                    lk.rectTransform.anchoredPosition = new Vector2(8f, -4f);
                    lk.raycastTarget = false;
                }
                else if (current)
                {
                    Image ring = UiKit.AddImage(rt, "CurrentRing", Glyphs.Ring, new Color(1f, 0.82f, 0.2f, 1f));
                    UiKit.Anchors(ring.rectTransform, Vector2.zero, Vector2.one, new Vector2(-14f, -14f), new Vector2(14f, 14f));
                    ring.raycastTarget = false;
                }
            }

            // The name tag is built from the real map size (see ReplanTags): first a default one below the pin, replaced once the map has its size.
            var pt = new PinTag { Region = region, Pin = rt, Anchor = anchor, Label = MapLabel(region), Open = playable && unlocked, Prefer = preferMode, HasTag = region.Index >= ComingSoonFromRegion || TagKit.ShowRegionNames };   // only the real name; locked regions keep the padlock on the pin
            pinTags.Add(pt);
            BuildPinTag(pt, tagMode, tagDx, tagDy, tagMaxW);
        }

        /// <summary>First region of the map that shows as "Coming Soon" (owner Bug List 1 B5.c: regions 6 to 30 carry the placeholder on the map only, the data keeps the real name).</summary>
        public const int ComingSoonFromRegion = 6;
        public const string ComingSoonLabel = "Coming Soon";

        /// <summary>The text of a region's name tag on the map: the real name for regions 1-5, "Coming Soon" from region 6.</summary>
        public static string MapLabel(RegionDef region)
        {
            return region != null && region.Index >= ComingSoonFromRegion ? ComingSoonLabel : (region != null ? region.Name : "");
        }

        /// <summary>One pin and its name tag (rebuilt when the planner moves it).</summary>
        sealed class PinTag { public RegionDef Region; public RectTransform Pin; public Vector2 Anchor; public string Label; public bool Open; public int Prefer; public bool HasTag; public GameObject Tag; }

        readonly List<PinTag> pinTags = new List<PinTag>();
        PaintedPages tagLayout;

        /// <summary>Runs the tag planner once the map content has its real size, and again whenever that size changes (aspect, rotation).</summary>
        sealed class MapTagReplanner : MonoBehaviour
        {
            public RectTransform Content;
            public System.Action<Vector2> OnSize;
            Vector2 last = new Vector2(-1f, -1f);

            void LateUpdate()
            {
                if (Content == null || OnSize == null) return;
                Vector2 s = Content.rect.size;
                if (s.x < 2f || s.y < 2f) return;
                if ((s - last).sqrMagnitude < 0.25f) return;
                last = s;
                OnSize(s);
            }
        }

        void ReplanTags(Vector2 size)
        {
            if (tagLayout == null || pinTags.Count == 0) return;
            Dictionary<int, TagSpot> plan = PlanTags(pinTags, tagLayout, size);
            foreach (PinTag pt in pinTags)
            {
                TagSpot sp;
                if (pt.Pin != null && plan.TryGetValue(pt.Region.Index, out sp)) BuildPinTag(pt, sp.Mode, sp.Dx, sp.Dy, sp.MaxW);
            }
        }

        void BuildPinTag(PinTag pt, int tagMode, float tagDx, float tagDy, float tagMaxW)
        {
            if (pt.Tag != null) { pt.Tag.SetActive(false); Destroy(pt.Tag); pt.Tag = null; }
            if (!pt.HasTag) return;   // C1.a: names hidden (TagKit.ShowRegionNames false) for the available regions: the pin shows only its icon
            RectTransform rt = pt.Pin;
            bool open = pt.Open;
            // The backing is measured from the text (TagKit): padding >= 12 dp sides / 6 dp top and bottom, solid, long names wrap between words.
            Text name;
            Image tag = TagKit.Build(rt, "NameBacking", pt.Label, 36, open ? Color.white : new Color(0.95f, 0.95f, 1f, 1f),
                open ? new Color(0.05f, 0.08f, 0.22f, TagKit.MapBackingAlpha) : new Color(0.04f, 0.04f, 0.12f, TagKit.MapBackingAlpha), tagMaxW, out name,
                false, true, TagKit.PadX, TagKit.PadY, TagKit.MapTagMinAlpha);   // B5.b: 30 percent more transparent; locked tags are darker so the text keeps 4.5:1
            pt.Tag = tag.gameObject;
            Vector2 tagSize = tag.rectTransform.sizeDelta;
            bool tagRight = pt.Anchor.x < 0.5f;
            if (tagMode == 2)
            {
                UiKit.Place(tag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 6f), tagSize);
                tag.rectTransform.pivot = new Vector2(0.5f, 0f);
            }
            else if (tagMode == 3 || tagMode == 4)
            {
                bool right = tagMode == 4;
                UiKit.Place(tag.rectTransform, new Vector2(right ? 1f : 0f, 0.5f), new Vector2(right ? 10f : -10f, 0f), tagSize);
                tag.rectTransform.pivot = new Vector2(right ? 0f : 1f, 0.5f);
            }
            else if (tagMode == 1)
            {
                // painted pages: the name sits under the marker, centred
                UiKit.Place(tag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -6f), tagSize);
                tag.rectTransform.pivot = new Vector2(0.5f, 1f);
            }
            else
            {
                UiKit.Place(tag.rectTransform, new Vector2(tagRight ? 1f : 0f, 0.5f), new Vector2(tagRight ? 10f : -10f, 0f), tagSize);
                tag.rectTransform.pivot = new Vector2(tagRight ? 0f : 1f, 0.5f);
            }
            tag.rectTransform.anchoredPosition += new Vector2(tagDx, tagDy);   // the planner's free spot (PlanTags)
            TagKit.KeepInside(tag.rectTransform, mapContent);   // safety net: near the left or right edge the tag shifts inward instead of being cut
        }

        public void OnRegionTapped(RegionDef region)
        {
            if (mapScroll != null) { lastMapOffset = mapScroll.verticalNormalizedPosition; lastMapCurrent = mapCurrent; }
            if (!progress.IsRegionPlayable(region)) { ShowMessage("Coming soon", region.Name + " is not open yet."); return; }
            if (progress.IsRegionUnlocked(region)) { ShowLevels(region); return; }
            ShowUnlockPopup(region);
        }

        void ShowUnlockPopup(RegionDef region)
        {
            int price = progress.GemSkipPrice(region);
            RegionDef prev = repo.GetRegionByIndex(region.Index - 1);
            bool isNext = region.Index == progress.HighestUnlockedRegionIndex() + 1;
            // Final Change 1: a region opens when ALL levels of the region before it are cleared on ONE Gameplay setting (any of the five).
            string body = "Clear all " + prev.Levels.Count + " levels of " + prev.Name + " on one gameplay setting to open " + region.Name + ".";
            if (isNext) body += "\nOr skip ahead for " + price + " gems (you have " + progress.Gems + ").";
            OpenPopup(region.Name + " is locked", body);
            if (isNext)
            {
                // Enough gems: one tap unlocks. Too few: the same button opens the Gems page, whose Back returns to the map (owner 2026-12-12).
                // Pop-up redesign 2026-12-19 (owner): a green button with the gem icon and the number (like the gem revive button); the GameObject name and the accessibility label say "Unlock for N gems".
                string unlockWords = "Unlock for " + price + " gems";
                float ubH = Mathf.Max(130f, UiKit.MinTouchRef);
                Button ub = UiKit.AddButton(popup.Find("Panel"), unlockWords, price.ToString(), ToyKit.Button(1), Color.white, new Vector2(520f, ubH), () =>
                {
                    SkipResult r = progress.TrySkipToRegion(region);
                    if (r == SkipResult.Ok) ShowMap();
                    else if (r == SkipResult.NotEnoughGems) { ClosePopup(); ShowShop(ShopScreen.TabGems); }
                }, 52);
                UiKit.Place((RectTransform)ub.transform, new Vector2(0.5f, 0f), new Vector2(0f, 230f), new Vector2(520f, ubH));
                ub.GetComponent<A11yLabel>().Text = unlockWords;
                Text ubText = ub.GetComponentInChildren<Text>();
                Sprite gemIcon = ToyKit.Get("icon_gem");
                if (gemIcon == null && ubText != null) ubText.text = unlockWords;   // no icon file: keep the words so the button is never a bare number
                if (gemIcon != null)
                {
                    if (ubText != null)
                    {
                        var utr = (RectTransform)ubText.transform;
                        utr.offsetMin = new Vector2(ubH * 0.78f, utr.offsetMin.y);
                        utr.offsetMax = new Vector2(-16f, utr.offsetMax.y);
                        ubText.horizontalOverflow = HorizontalWrapMode.Wrap;
                        ubText.verticalOverflow = VerticalWrapMode.Truncate;
                        ubText.resizeTextForBestFit = true;
                        ubText.resizeTextMinSize = 30;
                        ubText.resizeTextMaxSize = 56;
                    }
                    Image gi = UiKit.AddImage(ub.transform, "Icon", gemIcon, Color.white);
                    gi.raycastTarget = false;
                    RectTransform gr = gi.rectTransform;
                    gr.anchorMin = gr.anchorMax = new Vector2(0f, 0.5f);
                    gr.pivot = new Vector2(0.5f, 0.5f);
                    gr.anchoredPosition = new Vector2(ubH * 0.42f, 0f);
                    gr.sizeDelta = new Vector2(ubH * 0.56f, ubH * 0.56f);
                }
            }
            PopupButton("Close", Btn(0), Color.white, 60f, ClosePopup);
        }

    }
}
