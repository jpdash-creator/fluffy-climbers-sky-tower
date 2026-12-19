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
    /// <summary>Level screen of the meta scene: region header, Endless/Time Attack entry, level path, level and special-level popups (moved out of MetaController.cs, UI-13; partial class so private members and test reflection keep working).</summary>
    public sealed partial class MetaController
    {
        // ---------------- level select ----------------

        public void ShowLevels(RegionDef region)
        {
            NewScreen("Levels");
            currentRegionId = region.Id;
            RegionArt ra = art != null ? art.ForRegion(region.Index) : null;
            LevelBackground(ra);
            AddLevelsWallet(region);
            AddBack("Map", ShowMap);
            List<LevelDef> levels = repo.LevelsOf(region.Id);

            // Fixed header, from the top (owner Final Change 1, 2026-11-22): the wallet pills and the two progress pills (they end at 236), THEN the five Gameplay
            // settings, THEN the region name row with the Endless button, then the scrolling level path.
            float gameplayRowH = BuildGameplayRow(screen, LevelHeaderTop);   // the row plus the gap below it (MetaController.Gameplay.cs)

            float titleTop = LevelHeaderTop + gameplayRowH;
            float titleH = LevelTitleRowHeight();
            float endlessH = EndlessButtonHeight(), endlessW = EndlessButtonWidth();
            RectTransform titleRow = UiKit.Rect(screen, "TitleRow");
            titleRow.anchorMin = new Vector2(0f, 1f);
            titleRow.anchorMax = new Vector2(1f, 1f);
            titleRow.pivot = new Vector2(0.5f, 1f);
            titleRow.anchoredPosition = new Vector2(0f, -titleTop);
            titleRow.sizeDelta = new Vector2(-32f, titleH);
            Text hdr = UiKit.AddText(titleRow, "Header", region.Name, 64, Color.white, TextAnchor.MiddleLeft, true);
            var hrt = (RectTransform)hdr.transform;
            UiKit.Anchors(hrt, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-(endlessW + 12f), 0f));

            // ONE button for Endless and Time Attack (the Endless popup holds START and Time Attack): slightly wider than before, the two glyphs side by side.
            Button endlessIcon = UiKit.AddButton(titleRow, "Endless", "", ToyKit.Button(1), Color.white, new Vector2(endlessW, endlessH), () => OnEndlessTapped(region));
            endlessIcon.GetComponent<A11yLabel>().Text = "Endless and Time Attack";
            endlessIcon.GetComponent<Image>().raycastTarget = true;
            var ert = (RectTransform)endlessIcon.transform;
            UiKit.Place(ert, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(endlessW, endlessH));
            ert.pivot = new Vector2(1f, 0.5f);
            float glyph = Mathf.Round(Mathf.Min(endlessH * 0.62f, endlessW * 0.41f));
            AddEndlessGlyph(ert, EndlessGlyphName, Glyphs.Infinity, -endlessW * 0.235f, glyph);
            AddEndlessGlyph(ert, TimeAttackGlyphName, TimedIcons.Stopwatch, endlessW * 0.235f, glyph);

            // A winding path of round nodes, level 1 at the bottom (docs/16 section C): three levels per row on a snake road, and the path scrolls; it opens on
            // the current level of the selected Gameplay setting. The header rows above stay fixed.
            RectTransform vp = UiKit.Rect(screen, "PathViewport");
            UiKit.Anchors(vp, Vector2.zero, Vector2.one, new Vector2(0f, ToyKit.TabBarReserve + 8f), new Vector2(0f, -(titleTop + titleH + LevelHeaderGap)));   // the path starts below the region name row
            vp.gameObject.AddComponent<RectMask2D>();
            var vhit = vp.gameObject.AddComponent<Image>();
            vhit.color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = UiKit.Rect(vp, "PathContent");
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(1f, 0f);
            content.pivot = new Vector2(0.5f, 0f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 1200f);
            var cg = content.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;   // shown once the first layout pass has placed the nodes
            var scroll = UiKit.ScrollList(vp, content, sensitivity: 60f);

            levelPath = new LevelPathUi { Region = region, Levels = levels, Scroll = scroll, Content = content };
            BuildLevelNodes(levelPath);
            StartCoroutine(LayoutPath(levelPath));
            AddTabBar(-1, false);
        }

        // ---- level screen header geometry (canvas units below the top of the safe area) ----

        /// <summary>Top of the Gameplay row: the wallet pills end at 128, the two progress pills at 236.</summary>
        const float LevelHeaderTop = 244f;
        /// <summary>Gap between the region name row and the path.</summary>
        const float LevelHeaderGap = 8f;
        /// <summary>Size of a level node on the path.</summary>
        const float LevelNodeSize = 150f;

        /// <summary>Names of the two glyphs on the Endless button of the level screen (tests look them up).</summary>
        public const string EndlessGlyphName = "EndlessGlyph", TimeAttackGlyphName = "TimeAttackGlyph";

        /// <summary>Height of the Endless button on the level screen: 136, never below 48 dp on the real screen.</summary>
        public static float EndlessButtonHeight() { return Mathf.Max(136f, UiKit.MinTouchRef); }

        /// <summary>Width of the Endless button: one and a half times its height (204 x 136; it was 136 x 136), room for the infinity and the stopwatch glyph side by side.</summary>
        public static float EndlessButtonWidth() { return Mathf.Round(EndlessButtonHeight() * 1.5f); }

        /// <summary>
        /// Height of the region name row: the Endless button plus a little air, and never less than TWO lines of the region name at the current text size
        /// (a long name on a narrow screen at 130 percent text wraps; it must not run into the Gameplay row above or the path below).
        /// </summary>
        static float LevelTitleRowHeight()
        {
            return Mathf.Max(EndlessButtonHeight() + 8f, UiText.LinesH(64f, 2) + 4f);
        }

        /// <summary>One white glyph on the Endless button, <paramref name="x"/> right of its centre (never stretched: the image keeps its aspect).</summary>
        static void AddEndlessGlyph(RectTransform button, string name, Sprite glyph, float x, float size)
        {
            Image g = UiKit.AddImage(button, name, glyph, Color.white);
            g.preserveAspect = true;
            RectTransform rt = g.rectTransform;
            UiKit.Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(size, size));
        }

        // ---- the level path of the selected Gameplay setting ----

        /// <summary>
        /// The live level path of the level screen. Stars, locks and the current level are kept PER Gameplay setting (Final Change 1), so each setting has its own path
        /// through the region: when the setting changes the nodes are rebuilt and the road is re-split into its lit and dim part, without drawing the road texture again.
        /// </summary>
        sealed class LevelPathUi
        {
            public RegionDef Region;
            public List<LevelDef> Levels;
            public ScrollRect Scroll;
            public RectTransform Content;
            public RectTransform[] Nodes;
            /// <summary>The road, four pieces of ONE texture: 0 = the rows below the last open level (lit), 1 = the lit part of its row, 2 = the dim part of its row, 3 = the rows above (dim).</summary>
            public RawImage[] Line;
            public float YBase, RowPitch, ContentH;
            public bool LaidOut;
            /// <summary>Index of the current level (first open, not cleared) and of the last open level of the selected setting.</summary>
            public int Current, LastUnlocked;
        }

        LevelPathUi levelPath;

        /// <summary>
        /// (Re)builds the level nodes for the SELECTED Gameplay setting: lock state, cleared look, the three stars, the medal and the current-level marker all come
        /// from that setting. Earlier nodes are removed first. About 25 small objects, no texture work: cheap enough for a tap on a setting.
        /// </summary>
        void BuildLevelNodes(LevelPathUi ui)
        {
            int mode = GameSettings.Difficulty;
            List<LevelDef> levels = ui.Levels;
            if (ui.Nodes != null)
            {
                for (int i = 0; i < ui.Nodes.Length; i++)
                {
                    if (ui.Nodes[i] == null) continue;
                    ui.Nodes[i].name = "LevelOld";               // Destroy runs at the end of the frame: until then the old node is hidden and out of the way of name look-ups
                    ui.Nodes[i].gameObject.SetActive(false);
                    Destroy(ui.Nodes[i].gameObject);
                }
            }
            int current = -1, lastUnlocked = 0;
            for (int i = 0; i < levels.Count; i++)
            {
                if (!progress.IsLevelUnlocked(levels[i], mode)) continue;
                lastUnlocked = i;
                if (current < 0 && !progress.IsLevelCleared(levels[i].Id, mode)) current = i;
            }
            var nodes = new RectTransform[levels.Count];
            for (int i = 0; i < levels.Count; i++)
            {
                bool isCur = i == current;
                RectTransform n = AddLevelNode(levels[i], ui.Content, isCur);
                n.anchorMin = n.anchorMax = new Vector2(ui.LaidOut ? PathX(i) : 0.5f, 0f);
                n.pivot = new Vector2(0.5f, 0.5f);
                n.sizeDelta = new Vector2(LevelNodeSize, LevelNodeSize);
                n.localScale = Vector3.one * (isCur ? 1.15f : 1f);
                if (ui.LaidOut) n.anchoredPosition = new Vector2(0f, ui.YBase + PathRow(i) * ui.RowPitch);
                nodes[i] = n;
            }
            ui.Nodes = nodes;
            ui.Current = Mathf.Max(0, current);
            ui.LastUnlocked = lastUnlocked;
        }

        /// <summary>
        /// The Gameplay setting changed (MetaController.Gameplay.cs): the two progress pills, every node (stars, lock, medal, current marker), the lit part of the road
        /// and the scroll position follow the new setting. No-op when the level screen is not open.
        /// </summary>
        void RefreshLevelPath()
        {
            LevelPathUi ui = levelPath;
            if (ui == null || ui.Content == null) return;
            RefreshRegionPills(ui.Region);
            BuildLevelNodes(ui);
            ApplyPathProgress(ui);
        }

        /// <summary>Splits the road at the last open level of the selected setting and scrolls so its current level sits in the middle. Needs the first layout pass.</summary>
        void ApplyPathProgress(LevelPathUi ui)
        {
            if (ui == null || !ui.LaidOut || ui.Scroll == null) return;
            SplitPathLine(ui);
            float vpH = ((RectTransform)ui.Scroll.viewport).rect.height;
            float y = ui.YBase + PathRow(ui.Current) * ui.RowPitch;
            float span = Mathf.Max(1f, ui.ContentH - vpH);
            ui.Scroll.StopMovement();
            ui.Scroll.verticalNormalizedPosition = Mathf.Clamp01((y - vpH * 0.5f) / span);
        }

        /// <summary>
        /// Horizontal position (0..1) of level node <paramref name="i"/> and of the flowing line: one smooth wave, level 1 at the far left, then the
        /// middle, the far right, the middle, the far left again. Neighbours are always at least a node apart sideways, so the path can be tight.
        /// </summary>
        // The level path is a snake (owner's sketch, 2026-10-24): three levels run left to right along a row, the road makes a hairpin turn at the
        // right edge, three levels run right to left, a hairpin at the left edge, and so on up the screen. Level 1 is at the far left of the bottom row.
        const int PathPerRow = 3;
        /// <summary>
        /// Smallest vertical distance between path rows. Node centre to the bottom of its stars is 125 (75 + 4 + 46), and a level number at 130 percent text
        /// is up to about 144 tall (72 above its centre), so the stars of level N+3 clear the number of level N from 197 up; 230 keeps a safe margin. Bug List 6 fix.
        /// </summary>
        const float MinPathRowPitch = 230f;
        static readonly float[] PathLanesLtr = { 0.16f, 0.50f, 0.84f };

        /// <summary>Horizontal position (0..1) of level node <paramref name="i"/> on the snake.</summary>
        static float PathX(int i)
        {
            int row = i / PathPerRow, k = i % PathPerRow;
            return (row % 2 == 0) ? PathLanesLtr[k] : PathLanesLtr[PathPerRow - 1 - k];
        }

        /// <summary>Row of node <paramref name="i"/>, counted from the bottom.</summary>
        static int PathRow(int i) { return i / PathPerRow; }

        /// <summary>
        /// The road as a list of smooth points (canvas units) through every node, with a rounded hairpin turn between rows. A uniform Catmull-Rom spline
        /// through the node centres and one apex point per turn: no straight stretches between rows, no dots. Each point carries the index of the
        /// node it leads to (used to fade the part of the road that is still locked).
        /// </summary>
        static void BuildRoad(int count, float w, float yBase, float rowPitch, System.Collections.Generic.List<Vector2> pts, System.Collections.Generic.List<int> toNode)
        {
            var key = new System.Collections.Generic.List<Vector2>();
            var keyNode = new System.Collections.Generic.List<int>();
            // lead-in: the road starts a little before level 1
            key.Add(new Vector2(PathX(0) * w - 70f, yBase)); keyNode.Add(0);
            for (int i = 0; i < count; i++)
            {
                float y = yBase + PathRow(i) * rowPitch;
                key.Add(new Vector2(PathX(i) * w, y)); keyNode.Add(i);
                bool lastOfRow = (i % PathPerRow) == PathPerRow - 1;
                if (lastOfRow && i + 1 < count)
                {
                    bool toRight = PathRow(i) % 2 == 0;
                    float apexX = (toRight ? 0.975f : 0.025f) * w;
                    key.Add(new Vector2(apexX, y + rowPitch * 0.5f)); keyNode.Add(i + 1);
                }
            }
            key.Insert(0, key[0] + (key[0] - key[1]));     // phantom end points for the spline
            keyNode.Insert(0, 0);
            key.Add(key[key.Count - 1] + (key[key.Count - 1] - key[key.Count - 2]));
            keyNode.Add(keyNode[keyNode.Count - 1]);
            for (int k = 1; k + 2 < key.Count; k++)
            {
                Vector2 p0 = key[k - 1], p1 = key[k], p2 = key[k + 1], p3 = key[k + 2];
                int steps = Mathf.Max(28, Mathf.CeilToInt((p2 - p1).magnitude * 1.5f / 1.2f));   // a stamp at least every 1.2 px: one unbroken line
                for (int st = 0; st < steps; st++)
                {
                    float t = st / (float)steps, t2 = t * t, t3 = t2 * t;
                    Vector2 q = 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    pts.Add(q);
                    toNode.Add(keyNode[k + 1]);
                }
            }
        }

        /// <summary>Share of the road's opacity that the part leading to still locked levels keeps.</summary>
        const float PathLockedFade = 0.45f;

        /// <summary>
        /// Draws the road as ONE thin translucent white line (a hair of navy around it) into a single texture, under the nodes. The whole road is drawn at full strength
        /// ONCE; four images share the texture and <see cref="SplitPathLine"/> shows the part behind the last open level lit and the rest faded, so a change of the
        /// Gameplay setting (another level is the last open one) never draws the texture again (no hitch, CUX-1).
        /// </summary>
        RawImage[] BuildPathLine(RectTransform content, float w, float h, System.Collections.Generic.List<Vector2> pts)
        {
            const float sc = 1f;
            int tw = Mathf.Max(8, Mathf.RoundToInt(w * sc)), th = Mathf.Max(8, Mathf.RoundToInt(h * sc));
            var oa = new float[tw * th];   // navy hairline alpha
            var fa = new float[tw * th];   // white fill alpha
            for (int pass = 0; pass < 2; pass++)
            {
                float radius = (pass == 0 ? 8.5f : 5f) * sc;
                float[] dst = pass == 0 ? oa : fa;
                float baseAlpha = pass == 0 ? 0.22f : 0.6f;
                for (int n = 0; n < pts.Count; n++)
                {
                    float sa = baseAlpha;
                    int cx = Mathf.RoundToInt(pts[n].x * sc), cy = Mathf.RoundToInt(pts[n].y * sc), r = Mathf.CeilToInt(radius) + 1;
                    for (int dy = -r; dy <= r; dy++)
                    {
                        int py = cy + dy;
                        if (py < 0 || py >= th) continue;
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int pxx = cx + dx;
                            if (pxx < 0 || pxx >= tw) continue;
                            float cov = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                            float v = sa * cov;
                            if (v > dst[py * tw + pxx]) dst[py * tw + pxx] = v;   // the strongest stamp wins: overlapping stamps never add up
                        }
                    }
                }
            }
            var px = new Color[tw * th];
            var navy = new Color(0.06f, 0.14f, 0.34f);
            for (int i = 0; i < px.Length; i++)
            {
                float a = Mathf.Max(oa[i], fa[i]);
                if (a <= 0f) { px[i] = Color.clear; continue; }
                Color c = Color.Lerp(navy, Color.white, fa[i] / a);
                c.a = a;
                px[i] = c;
            }
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px);
            tex.Apply();
            var parts = new RawImage[4];
            for (int i = parts.Length - 1; i >= 0; i--)
            {
                var raw = UiKit.Rect(content, i == 0 ? "PathLine" : "PathLine" + i).gameObject.AddComponent<RawImage>();
                raw.texture = tex;
                raw.raycastTarget = false;
                raw.transform.SetAsFirstSibling();   // under the nodes
                parts[i] = raw;
                SetPathPart(raw, 0f, i == 0 ? 1f : 0f, 0f, h, h, 1f);   // the whole road in piece 0 until SplitPathLine cuts it
            }
            return parts;
        }

        /// <summary>
        /// Shows the road lit up to the last open level of the selected Gameplay setting and faded beyond it. The road is a snake, three levels per row: every row below the
        /// row of that level is lit, every row above it is faded, and its own row is cut at the level (the side the road comes from is lit). The row bands end at the
        /// hairpin apex between two rows, so each half of a turn belongs to the row it touches. Only rectangles and UV rectangles change: no texture work.
        /// </summary>
        void SplitPathLine(LevelPathUi ui)
        {
            if (ui.Line == null) return;
            float h = ui.ContentH;
            int last = Mathf.Clamp(ui.LastUnlocked, 0, Mathf.Max(0, ui.Levels.Count - 1));
            int row = PathRow(last);
            float y0 = row == 0 ? 0f : Mathf.Clamp(ui.YBase + (row - 0.5f) * ui.RowPitch, 0f, h);
            float y1 = Mathf.Clamp(ui.YBase + (row + 0.5f) * ui.RowPitch, 0f, h);
            float x = PathX(last);
            bool leftToRight = row % 2 == 0;
            SetPathPart(ui.Line[0], 0f, 1f, 0f, y0, h, 1f);
            SetPathPart(ui.Line[1], leftToRight ? 0f : x, leftToRight ? x : 1f, y0, y1, h, 1f);
            SetPathPart(ui.Line[2], leftToRight ? x : 0f, leftToRight ? 1f : x, y0, y1, h, PathLockedFade);
            SetPathPart(ui.Line[3], 0f, 1f, y1, h, h, PathLockedFade);
        }

        /// <summary>
        /// One piece of the road: the part of the texture from <paramref name="x0"/> to <paramref name="x1"/> (fractions of the width) and <paramref name="y0"/> to
        /// <paramref name="y1"/> (canvas units from the bottom of the content, which is <paramref name="h"/> high), drawn exactly where it lies. An empty piece is switched off.
        /// </summary>
        static void SetPathPart(RawImage raw, float x0, float x1, float y0, float y1, float h, float alpha)
        {
            if (raw == null) return;
            bool show = x1 - x0 > 0.0005f && y1 - y0 > 0.5f && h > 0.5f;
            raw.enabled = show;
            if (!show) return;
            RectTransform rt = raw.rectTransform;
            rt.anchorMin = new Vector2(x0, 0f);
            rt.anchorMax = new Vector2(x1, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, y0);
            rt.sizeDelta = new Vector2(0f, y1 - y0);
            raw.uvRect = new Rect(x0, y0 / h, x1 - x0, (y1 - y0) / h);
            raw.color = new Color(1f, 1f, 1f, alpha);
        }

        /// <summary>
        /// After the first layout pass: places the nodes on the snake so that TEN levels fit the real height of the view (owner, 2026-10-24),
        /// draws the road once, and scrolls so the current level of the selected Gameplay setting sits in the middle.
        /// </summary>
        System.Collections.IEnumerator LayoutPath(LevelPathUi ui)
        {
            yield return null;
            if (ui == null || ui != levelPath || ui.Scroll == null || ui.Content == null) yield break;   // the screen was left or rebuilt meanwhile
            RectTransform vpr = (RectTransform)ui.Scroll.viewport;
            float vpH = vpr.rect.height, w = vpr.rect.width;
            const float starRoom = 56f, edge = 24f;
            // level 10 is the first node of row 3: rows 0..3 span three row gaps; they plus one node and its stars fill the view
            float rowPitch = Mathf.Clamp((vpH - LevelNodeSize - starRoom - 2f * edge) / 3f, MinPathRowPitch, 600f);   // never below MinPathRowPitch: the path scrolls, so a short view shows fewer levels instead of overlapping stars and numbers
            float yBase = edge + starRoom + LevelNodeSize * 0.5f;
            int count = ui.Levels.Count;
            int rows = (count + PathPerRow - 1) / PathPerRow;
            float contentH = yBase * 2f + (rows - 1) * rowPitch;
            ui.Content.sizeDelta = new Vector2(0f, contentH);
            ui.YBase = yBase;
            ui.RowPitch = rowPitch;
            ui.ContentH = contentH;
            ui.LaidOut = true;
            RectTransform[] nodes = ui.Nodes;   // the nodes of the setting that is selected NOW (a tap during the first frame already rebuilt them)
            for (int i = 0; nodes != null && i < nodes.Length; i++)
            {
                if (nodes[i] == null) continue;
                nodes[i].anchorMin = nodes[i].anchorMax = new Vector2(PathX(i), 0f);
                nodes[i].anchoredPosition = new Vector2(0f, yBase + PathRow(i) * rowPitch);
            }
            var pts = new System.Collections.Generic.List<Vector2>();
            var toNode = new System.Collections.Generic.List<int>();
            BuildRoad(count, w, yBase, rowPitch, pts, toNode);
            ui.Line = BuildPathLine(ui.Content, w, contentH, pts);
            ApplyPathProgress(ui);
            var cg = ui.Content.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
        }

        /// <summary>Endless start popup: best floor and START. There is no loadout any more: every owned power-up is available in the run.</summary>
        public void OnEndlessTapped(RegionDef region)
        {
            int best = progress.EndlessBestFloor(region.Id);
            // Content-sized: content ends at 521 (best-floor pill), then the best Pace / Time block (doc 46), the Time Attack line, one row with START and Time Attack (at least 48 dp) and a margin. One close: the X in the frame.
            int mode = GameSettings.Difficulty;
            PaceValue bestPace = progress.EndlessBestPace(region.Id, mode);
            int bestAlive = progress.EndlessBestSurvived(region.Id, mode);
            int bestEndlessCrown = progress.EndlessBestCrown(region.Id, mode);
            float recordTop = 440f + CrownInfoUi.RowHeight() + 14f;   // the single crown line (best crown | best floors) sits at 440, under the region name (352 to 432)
            float taLineTop = recordTop + TimedUi.RecordBlockHeight(bestPace.IsValid || bestAlive > 0) + 10f;
            TimeAttackRecord taRec = progress.TimeAttackBest(region.Id, mode);
            CharacterSpec penalisedHero = PenaltyUi.PenalisedHero(region);   // region penalty (owner Final Change 2): icon between START and Time Attack, message above the row
            float penaltyH = penalisedHero != null ? PenaltyUi.NoteHeight() + 10f : 0f;
            OpenPopup("Endless", "", taLineTop + TimeAttackLineHeight(taRec) + 8f + penaltyH + EndlessActionRowHeight());
            Transform panel = popup.Find("Panel");
            Destroy(panel.Find("Body").gameObject);
            Transform endTitle = panel.Find("Title");
            if (endTitle != null) { var etr = (RectTransform)endTitle; etr.anchoredPosition = new Vector2(0f, etr.anchoredPosition.y); etr.sizeDelta = new Vector2(540f, etr.sizeDelta.y); }   // centred on the panel (the frame leaves room for the X by shifting it 30 left)
            Image inf = UiKit.AddImage(panel, "EndlessIcon", ToyKit.Button(1), Color.white);
            inf.type = Image.Type.Sliced;
            inf.preserveAspect = false;
            inf.pixelsPerUnitMultiplier = 2.6f;
            UiKit.Place(inf.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(150f, 150f));
            inf.rectTransform.pivot = new Vector2(0.5f, 1f);
            ToyKit.AddGlyph(inf.transform, Glyphs.Infinity, 0.72f);
            Text rname = UiKit.AddText(panel, "Region", region.Name, 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            UiText.Plain(rname);
            UiKit.Place((RectTransform)rname.transform, new Vector2(0.5f, 1f), new Vector2(0f, -352f), new Vector2(760f, 80f));
            // Owner 2026-11-13: ONE compact line without a dark backing: best crown (tap for the calculation) | best floors.
            CrownInfoUi.BuildRow(panel, 440f,
                bestEndlessCrown > 0 ? bestEndlessCrown.ToString() : "0",
                (bestEndlessCrown > 0 ? "This week's best crown " + bestEndlessCrown : "No crown yet this week") + ". Tap to see how the crown is calculated.",
                () => ShowEndlessCrownInfo(region),
                ToyKit.Get("icon_tower"), best > 0 ? best.ToString() : "-", best > 0 ? "Best " + best + " floors" : "No floors yet");
            TimedUi.RecordBlock(panel, recordTop, mode, bestPace, bestAlive, true);
            AddTimeAttackEntry((RectTransform)panel, region, mode, taLineTop);
            AddEndlessActionRow((RectTransform)panel, region, penalisedHero, () => OnEndlessTapped(region));   // START (Endless) and Time Attack: two green buttons on one row
        }

        /// <summary>Opens the endless tower of a region in the Run scene.</summary>
        public void StartEndless(RegionDef region)
        {
            GameSession.SelectEndless(region.Id);
            LoadRunScene();
        }

        /// <summary>Name of the medal badge on a level node.</summary>
        public const string MedalBadgeName = "MedalBadge";

        /// <summary>
        /// Doc 46: the medal of the CURRENT Gameplay mode (not the best over all five) is the corner pip at the top left of the node (the gem or special badge is the pip at the top right); nothing without medal data.
        /// Replaces an earlier badge, so the level screen can refresh it when the Gameplay mode changes.
        /// </summary>
        void ApplyMedalBadge(RectTransform node, LevelDef level, bool unlocked)
        {
            Transform old = node.Find(MedalBadgeName);
            if (old != null) { old.name = "MedalBadgeOld"; old.gameObject.SetActive(false); Destroy(old.gameObject); }
            MedalLevel medal = unlocked ? progress.Medal(level.Id, GameSettings.Difficulty) : MedalLevel.None;
            if (medal == MedalLevel.None) return;
            Image mi = UiKit.AddImage(node, MedalBadgeName, MedalIcons.For(medal, true), Color.white);
            mi.rectTransform.anchorMin = mi.rectTransform.anchorMax = new Vector2(0f, 1f);
            mi.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            // The corner pip rule mirrored to the top LEFT corner (see CornerPipPosition): the 64 px medal ends 20 px inside the tile's left edge (x -44..20 of the 150 px tile,
            // y 0..64), so it is left of a two-digit level number at 130 percent text (the number starts at about x 20), inside the height of the tile (clear of the stars of the row
            // above) and inside the path view (the left lane is at 16 percent of the view). It used to sit at x -18..46 and ran into the number.
            mi.rectTransform.anchoredPosition = CornerPipPositionLeft(MedalBadgeSize);
            mi.rectTransform.sizeDelta = new Vector2(MedalBadgeSize, MedalBadgeSize);
            mi.gameObject.AddComponent<A11yLabel>().Text = MedalIcons.Name(medal) + " medal, " + GameSettings.DifficultyNames[Mathf.Clamp(GameSettings.Difficulty, 0, GameSettings.DifficultyNames.Length - 1)];
        }

        // The medal badges follow a change of the Gameplay setting with the rest of the node: RefreshLevelPath rebuilds every node (Final Change 1).

        // Sprite order of ui_level_nodes after slicing: 0 plain bubble, 1 gem bubble (garbled text), 2 crown, 3 padlock,
        // 4 = three small pieces (NOT a node), 5 large bubble.
        /// <summary>
        /// One level node for the SELECTED Gameplay setting (Final Change 1): locked / open / cleared, the three stars and the medal are those of that setting.
        /// Only the gem badge looks at every setting: the gems of a level are paid once, so it reads "collected" once the level is cleared in ANY setting.
        /// </summary>
        RectTransform AddLevelNode(LevelDef level, Transform parent, bool isCurrent)
        {
            int mode = GameSettings.Difficulty;
            bool unlocked = progress.IsLevelUnlocked(level, mode);
            bool cleared = progress.IsLevelCleared(level.Id, mode);
            int stars = unlocked ? progress.StarsOf(level.Id, mode) : 0;
            bool boss = level.LevelClass == LevelDef.ClassHighlyComplex;
            bool complex = level.LevelClass == LevelDef.ClassComplex;
            SpecialLevelType special = level.SpecialType;   // owner Final Change 1: one of the special types, or None (Regular Run)
            // Final Bugs 1 (owner 2026-11-26): a LOCKED tile is the normal tile (its number and badges) under a translucent black layer with the small pin lock at the bottom right,
            // so it no longer uses the padlock bubble (sprite 3) that hid the number. It stays tappable (OnLevelTapped explains what to clear first).
            int sprite = boss ? 2 : (unlocked && cleared ? 5 : 0);
            Color tint = Color.white;
            if (unlocked && !boss && cleared) tint = new Color(1f, 0.93f, 0.55f, 1f);   // completed: warm gold bubble
            else if (isCurrent) tint = new Color(1f, 1f, 0.7f, 1f);                     // current: bright
            Sprite nodeSprite = art != null ? ArtCatalog.Pick(art.LevelNodes, sprite) : null;
            Button b = UiKit.AddButton(parent, "Level" + level.Index, "", nodeSprite, tint, new Vector2(190f, 190f), () => OnLevelTapped(level), 40);
            RectTransform rt = (RectTransform)b.transform;
            b.GetComponent<Image>().preserveAspect = true;
            string setting = GameSettings.DifficultyNames[Mathf.Clamp(mode, 0, GameSettings.DifficultyNames.Length - 1)];
            b.GetComponent<A11yLabel>().Text = "Level " + level.Index + (special != SpecialLevelType.None ? ", " + SpecialLevels.Name(special) : "")
                + (unlocked ? ", " + stars + " of 3 stars on " + setting + (isCurrent ? ", current level" : "") : ", locked on " + setting + ", " + LockedLine(level, mode).ToLowerInvariant());
            if (!boss)
            {
                Text num = UiKit.AddText(rt, "Num", level.Index.ToString(), 72, UiKit.ButtonInk);
                UiText.Plain(num);
                UiKit.Stretch((RectTransform)num.transform);
            }
            // Economy review 2026-11-13: the gem icon alone (no numeral, no tick since 2026-11-16) marks the levels that hold gems (via the gem-level helper).
            int milestoneGems = RewardCalculator.MilestoneGemsOf(level);
            if (milestoneGems > 0 && art != null && art.GemIcon != null) AddGemBadge(rt, milestoneGems, progress.IsLevelCleared(level.Id));   // collected = cleared in ANY setting
            else if (special != SpecialLevelType.None) AddSpecialBadge(rt, special);   // a special level is never a gem level: the badge takes the gem badge's corner
            ApplyMedalBadge(rt, level, true);   // none on a locked level (nothing cleared in this setting yet)
            if (!unlocked) AddLockedShade(rt, nodeSprite);
            for (int s = 0; s < 3 && unlocked; s++)
            {
                Sprite star = art != null ? (s < stars ? art.StarFilled : art.StarEmpty) : null;
                Image si = UiKit.AddImage(rt, "S" + s, star, s < stars ? Color.white : new Color(1f, 1f, 1f, 0.45f));
                RectTransform srt = si.rectTransform;
                UiKit.Anchor(srt, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2((s - 1) * 49f, -4f), new Vector2(46f, 46f));
            }
            return rt;
        }

        /// <summary>Names of the milestone gem badge parts on a level tile.</summary>
        public const string GemBadgeName = "GemBadge";

        /// <summary>
        /// The gem badge on the top right of a level tile: the gem icon only (no numeral, no tick; owner 2026-11-16). The medal sits top left; the level number stays in the middle.
        /// </summary>
        /// <summary>Size of the gem badge on a level tile (reference px).</summary>
        public const float GemBadgeSize = 48f;
        /// <summary>
        /// The corner pip rule of a level tile (CUX-3, PlayMode run 2026-11-22). The tile is LevelNodeSize (150) wide on the path and its number is centred: two digits at 130 percent
        /// text are about 110 wide, so the number's box ends about 130 from the tile's left edge. A badge in the top right corner therefore starts
        /// <see cref="BadgeClearOfNumber"/> (20) px inside the tile's right edge, i.e. at x = 130, and hangs out over the right edge like a pip on the rim of the bubble; its top is the
        /// tile's top. So it never shares a column with the number (whatever the text size), stays inside the height of the tile (the stars are below the tile, the stars of the row
        /// above are above it) and the medal keeps the top left corner. The gem badge and the special badge both use it; a level never has both.
        /// </summary>
        public const float BadgeClearOfNumber = 20f;

        /// <summary>Size of the medal badge on a level tile (reference px).</summary>
        public const float MedalBadgeSize = 64f;

        /// <summary>The same pip mirrored to the top LEFT corner (anchor = the tile's top left corner, pivot = the badge centre): the medal badge.</summary>
        public static Vector2 CornerPipPositionLeft(float size)
        {
            return new Vector2(BadgeClearOfNumber - size * 0.5f, -size * 0.5f);
        }

        /// <summary>Anchored position (anchor = the tile's top right corner, pivot = the badge centre) of a square corner pip of the given size, see <see cref="BadgeClearOfNumber"/>.</summary>
        public static Vector2 CornerPipPosition(float size)
        {
            return new Vector2(-BadgeClearOfNumber + size * 0.5f, -size * 0.5f);
        }

        void AddGemBadge(RectTransform node, int gems, bool claimed)
        {
            // A corner pip (CornerPipPosition): 48 px, x 130..178 of the 150 px tile (28 px over its right edge), y 0..48 from its top. It touches the rim of the bubble and is clear of
            // the level number at every text size (it used to sit 30 px inside the corner and ran into a two-digit number). The path lanes leave room for it: the right lane ends
            // at 84 percent of the view, so even the scaled current tile keeps its pip inside the scroll area.
            // Collected = the level was cleared in ANY Gameplay setting (the gems are paid once per level). The tile keeps the plain icon (no tick, owner 2026-11-16);
            // the accessibility text says "collected", and the level popup shows the tick.
            Image gem = UiKit.AddImage(node, GemBadgeName, art.GemIcon, Color.white);
            UiKit.Anchor(gem.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), CornerPipPosition(GemBadgeSize), new Vector2(GemBadgeSize, GemBadgeSize));
            gem.gameObject.AddComponent<A11yLabel>().Text = claimed ? "Gems of this level collected" : "Gems to collect in this level";
        }

        /// <summary>Name of the special level badge on a level tile and of its glyph text.</summary>
        public const string SpecialBadgeName = "SpecialBadge";
        /// <summary>Size of the special badge (reference px). It is a corner pip like the gem badge (<see cref="CornerPipPosition"/>): x 130..186 of the 150 px tile, y 0..56.</summary>
        public const float SpecialBadgeSize = 56f;

        /// <summary>Name of the translucent black layer over a locked level tile and of the small padlock in its bottom right corner (Final Bugs 1).</summary>
        public const string LockedShadeName = "LockedShade", LockedIconName = "LockIcon";
        /// <summary>Name, font (reference px) and width of the "Clear level N first" line on the level popup of a locked level.</summary>
        public const string LockedLineName = "LockedLine";
        public const float LockedLineFont = 40f, LockedLineWidth = 760f;
        /// <summary>Alpha of the black layer over a locked tile (about 55 percent).</summary>
        public const float LockedShadeAlpha = 0.55f;
        /// <summary>Side of the padlock in the bottom right corner of a locked tile (reference px); it stays fully inside the 150 px tile and below the number.</summary>
        public const float LockedIconSize = 44f;

        /// <summary>The line that says what to clear first for a locked level: the last OPEN level of the region in this Gameplay setting, or the region unlock reason when the whole region is locked.</summary>
        string LockedLine(LevelDef level, int mode)
        {
            RegionDef region = repo.GetRegion(level.Region);
            int lastOpen = progress.LastOpenLevelIndex(region, mode);
            RegionDef prev = region != null ? repo.TryGetRegionByIndex(region.Index - 1) : null;
            return LevelLockText.Line(lastOpen, region != null ? region.Name : "", prev != null ? prev.Name : "", prev != null && prev.Levels != null ? prev.Levels.Count : 0);
        }

        /// <summary>
        /// A locked tile (Final Bugs 1): the tile's own shape in 55 percent black over its number and badges (same sprite, same rect, one uniform scale), and the pin lock
        /// (icon_lock, the sprite of the locked region pins) at the bottom right, inside the tile. Neither takes taps: the tile button underneath opens the level popup.
        /// </summary>
        void AddLockedShade(RectTransform node, Sprite tileSprite)
        {
            Image shade = UiKit.AddImage(node, LockedShadeName, tileSprite, new Color(0f, 0f, 0f, LockedShadeAlpha));
            shade.preserveAspect = true;
            shade.raycastTarget = false;
            UiKit.Stretch(shade.rectTransform);
            Image lk = UiKit.AddImage(node, LockedIconName, ToyKit.Get("icon_lock"), Color.white);
            lk.preserveAspect = true;
            lk.raycastTarget = false;
            lk.rectTransform.anchorMin = lk.rectTransform.anchorMax = new Vector2(1f, 0f);
            lk.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            lk.rectTransform.anchoredPosition = new Vector2(-2f, 0f);   // centred on the tile's bottom right corner like the lock on a region pin: it never reaches into the number's box (CUX-3)
            lk.rectTransform.sizeDelta = new Vector2(LockedIconSize, LockedIconSize);
        }

        /// <summary>
        /// The special level badge on the top right of a level tile (owner Final Change 1, 2026-11-22): a dark disc with the type's own glyph (SpecialLevels.Glyph: a different
        /// character per type, so the six types never differ by colour alone) and an accessibility label with the type name and its rule. A special level is never a gem level,
        /// so the badge uses the corner pip of the gem badge (CornerPipPosition): to the right of the level number at every text size, inside the height of the tile, so nothing
        /// overlaps the number, the medal badge (top left) or the three stars (under the tile), CUX-3.
        /// </summary>
        void AddSpecialBadge(RectTransform node, SpecialLevelType type)
        {
            Image disc = UiKit.AddImage(node, SpecialBadgeName, Theme.RoundSprite, new Color(Theme.Ink.r, Theme.Ink.g, Theme.Ink.b, 0.94f));
            disc.type = Image.Type.Sliced;
            disc.pixelsPerUnitMultiplier = Mathf.Max(0.2f, 44f / (SpecialBadgeSize * 0.5f));
            disc.raycastTarget = false;
            disc.rectTransform.anchorMin = disc.rectTransform.anchorMax = new Vector2(1f, 1f);
            disc.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            disc.rectTransform.anchoredPosition = CornerPipPosition(SpecialBadgeSize);   // the pip starts right of a two-digit level number at 130 percent text, so the widest glyph (W, M) never meets it
            disc.rectTransform.sizeDelta = new Vector2(SpecialBadgeSize, SpecialBadgeSize);
            Sprite painted = SpecialIcons.For(type);   // Final Change 6: the five new types have a painted round icon (letter glyph stays when the file is missing)
            if (painted != null)
            {
                disc.color = Color.clear;
                Image pic = UiKit.AddImage(disc.transform, "Icon", painted, Color.white);
                pic.preserveAspect = true;
                pic.raycastTarget = false;
                UiKit.Stretch(pic.rectTransform);
            }
            else
            {
                Text glyph = UiKit.AddText(disc.transform, "Glyph", SpecialLevels.Glyph(type), 42, Color.white, TextAnchor.MiddleCenter, true);
                glyph.fontSize = Mathf.RoundToInt(UiKit.MinBodyTextPx);   // a badge glyph, not body text: it keeps its size at 130 percent text so it stays inside the disc and clear of the level number
                UiText.Plain(glyph);
                glyph.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.Stretch((RectTransform)glyph.transform);
            }
            disc.gameObject.AddComponent<A11yLabel>().Text = "Special level: " + SpecialLevels.Name(type) + ". " + SpecialLevels.RuleText(type);
        }

        // ---- special level popup geometry (reference px from the top of the panel; TextScale 1.0 / 1.3 in brackets). Public and pure so a test can check the rects. ----
        /// <summary>Fixed font size of the two-line title of a special level popup ("Level 9" / "One Life").</summary>
        public const int SpecialPopupTitleFont = 50;
        /// <summary>Top of the goal line: the bottom of the title box (52 + 130).</summary>
        public const float SpecialPopupGoalTop = 182f;
        /// <summary>Gap between the goal line and the rule.</summary>
        public const float SpecialPopupGap = 4f;
        /// <summary>Gap between the rule and the stars.</summary>
        public const float SpecialPopupStarGap = 12f;
        /// <summary>Height of the goal line: one line of the 46 px goal text (60 / 78).</summary>
        public static float SpecialPopupGoalHeight() { return UiText.LineH(46f); }
        /// <summary>Height of the rule box: two lines of body text (105 / 137); a one-line rule is centred in it.</summary>
        public static float SpecialPopupRuleHeight() { return Mathf.Ceil(2f * UiKit.MinBodyTextPx * UiKit.TextScale * 1.25f); }
        /// <summary>How far the stars and everything below them move down on a special level popup (they start at 290 on a plain one): 73 / 123.</summary>
        public static float SpecialPopupShift()
        {
            return SpecialPopupGoalTop + SpecialPopupGoalHeight() + SpecialPopupGap + SpecialPopupRuleHeight() + SpecialPopupStarGap - 290f;
        }

        public void OnLevelTapped(LevelDef level)
        {
            // Everything on this popup is the SELECTED Gameplay setting's (Final Change 1): each setting has its own path, stars and locks.
            int mode = GameSettings.Difficulty;
            bool levelOpen = progress.IsLevelUnlocked(level, mode);   // Final Bugs 1: a locked level opens the same popup, with PLAY disabled and a line saying what to clear first
            LevelSpec spec = LevelSpecFactory.Build(level, repo.GetRegion(level.Region));
            int starsHave = progress.StarsOf(level.Id, mode);
            // Content-sized: the content ends at 536 (pills) or 646 (best score); then a gap, the PLAY button (at least 48 dp) and a bottom margin.
            float playSize = Mathf.Max(150f, UiKit.MinTouchRef);
            // Doc 46: medals under the stars (only when the level has medal targets) and the best Pace and Time of the chosen Gameplay mode after the pills.
            int bestCrown = progress.BestCrown(level.Id, mode);   // owner 2026-11-12: the crown of the chosen Gameplay setting replaces the old best score
            bool hasBestScore = bestCrown > 0;
            bool hasMedals = MedalStrip.HasTargets(level.Id, mode);
            float medalsH = hasMedals ? MedalStrip.Height + 12f : 0f;
            // Special level (owner Final Change 1, 2026-11-22). The type NAME is the second line of the title ("Level 9" / "One Life", inside the fixed 130 px title box, so it
            // costs no height); the one-sentence RULE sits between the goal and the stars and everything below it moves down by SpecialPopupShift. The goal starts where the title box
            // ends, in a box of its own line height, so title, goal, rule and stars keep their gaps at 130 percent text (PlayMode run 2026-11-22: the goal had been moved UP into the title).
            string specialName = RunSession.SpecialName(spec);
            string rule = RunSession.GoalRule(spec);
            float specialGoalH = SpecialPopupGoalHeight(), specialRuleH = SpecialPopupRuleHeight();
            float specialShift = specialName != null ? SpecialPopupShift() : 0f;
            PaceValue bestPace = progress.BestPace(level.Id, mode);
            int bestTicks = progress.BestTime(level.Id, mode);
            bool hasRecord = bestPace.IsValid || bestTicks > 0;
            // Owner 2026-11-13: ONE compact crown line (crown + best crown + (i), separator, coin + percent) without a dark backing; under 3 stars a small plain line tells what a clear pays.
            float yRow = 440f + medalsH + specialShift;
            float rowH = CrownInfoUi.RowHeight();
            float yRecord = yRow + rowH + 14f;
            float contentEnd = yRecord + TimedUi.RecordBlockHeight(hasRecord);
            // Region penalty (owner Final Change 2): a non-Common hero away from its home region shows a penalty icon right of PLAY and the short message above the row.
            CharacterSpec penalised = levelOpen ? PenaltyUi.PenalisedHero(repo.GetRegion(level.Region)) : null;   // a locked level cannot be played, so no penalty hint there
            float penaltyH = penalised != null ? PenaltyUi.NoteHeight() + 10f : 0f;
            // Locked level (Final Bugs 1): one line under the disabled PLAY button says what to clear first; the panel grows by its measured height (wraps at 130 percent text).
            string lockLine = levelOpen ? null : LockedLine(level, mode);
            float lockH = lockLine != null ? BundlesScreen.TextHeight(lockLine, LockedLineFont, LockedLineWidth) + 10f : 0f;
            OpenPopup(specialName != null ? "Level " + level.Index + "\n" + specialName : "Level " + level.Index, "", contentEnd + 30f + penaltyH + lockH + playSize + 56f);
            Transform panel = popup.Find("Panel");
            Destroy(panel.Find("Body").gameObject);

            // Everything is centred on the panel: the goal, the three stars, then what a clear pays as icon pills (no sentences).
            Text goal = UiKit.AddText(panel, "Goal", RunSession.DescribeGoal(spec), 46, Theme.Ink, TextAnchor.MiddleCenter, true);
            UiText.Plain(goal);
            UiKit.Place((RectTransform)goal.transform, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(760f, 110f));
            if (specialName != null)
            {
                // Title: two lines ("Level 9" and the type name) at a fixed size that fits the 130 px title box at every text scale (2 lines x 50 px x the display line height of
                // about 1.15 = 115), so the title never reaches the goal line or grows with the text setting. Still at least 16 sp.
                Text titleText = panel.Find("Title").GetComponent<Text>();
                titleText.fontSize = SpecialPopupTitleFont;
                titleText.resizeTextMaxSize = SpecialPopupTitleFont;
                titleText.gameObject.AddComponent<A11yLabel>().Text = "Level " + level.Index + ", special level: " + specialName;
                // Goal: below the title box, one line high. Rule: the sentence (italic) under it, room for two lines.
                goal.rectTransform.anchoredPosition = new Vector2(0f, -SpecialPopupGoalTop);
                goal.rectTransform.sizeDelta = new Vector2(800f, specialGoalH);   // 800 of the 860 px panel: the longest goal ("Floor 150 with 3 combo jumps", about 750 px at 130 percent text) stays on one line
                Text ruleText = UiKit.AddText(panel, "Rule", rule, 38, Theme.Ink, TextAnchor.MiddleCenter, true);
                ruleText.fontStyle = FontStyle.Italic;
                UiText.Plain(ruleText);
                UiKit.Place((RectTransform)ruleText.transform, new Vector2(0.5f, 1f), new Vector2(0f, -(SpecialPopupGoalTop + specialGoalH + SpecialPopupGap)), new Vector2(760f, specialRuleH));
                ruleText.gameObject.AddComponent<A11yLabel>().Text = specialName + ": " + rule;
            }
            for (int i = 0; i < 3; i++)
            {
                bool got = i < starsHave;
                Image star = UiKit.AddImage(panel, "Star" + i, art != null ? (got ? art.StarFilled : art.StarEmpty) : null, got ? Color.white : new Color(1f, 1f, 1f, 0.55f));
                UiKit.Place(star.rectTransform, new Vector2(0.5f, 1f), new Vector2((i - 1) * 170f, -290f - specialShift), new Vector2(130f, 130f));
                star.rectTransform.pivot = new Vector2(0.5f, 1f);
            }
            if (hasMedals) MedalStrip.Build(panel, 430f + specialShift, level.Id, mode, progress.Medal(level.Id, mode), MedalLevel.None);
            // Rate table (RunPayRates): a level already cleared in THIS setting pays 50 percent per completed run (up to 10 paid runs a day); otherwise the best first-clear rate (100 percent with 3 stars)
            bool clearedHere = progress.IsLevelCleared(level.Id, mode);
            int paidPercent = clearedHere ? FluffyClimbers.Economy.RunPayRates.CompletedRepeat : FluffyClimbers.Economy.RunPayRates.CompletedFirst3;
            // Economy review 2026-11-13: milestone levels (5/10/15/20/25) add a third group, the first-clear gems (gem icon, amount, a tick once claimed) after the coin percent.
            int milestoneGems = RewardCalculator.MilestoneGemsOf(level);
            bool gemsClaimed = progress.IsLevelCleared(level.Id);   // cleared in ANY setting: the gems are paid once per level
            CrownInfoUi.BuildRow(panel, yRow,
                hasBestScore ? bestCrown.ToString() : "0",
                (hasBestScore ? "This week's best crown " + bestCrown : "No crown yet this week") + ". Tap to see how the crown is calculated.",
                () => ShowLevelCrownInfo(level),
                art != null ? art.CoinIcon : null, paidPercent + "%", "Coins paid: " + paidPercent + " percent" + (clearedHere ? " (level cleared), up to 10 times a day" : ", full pay on first clear"),
                milestoneGems > 0 && art != null ? art.GemIcon : null, milestoneGems > 0 ? milestoneGems.ToString() : null,
                milestoneGems > 0 ? milestoneGems + (milestoneGems == 1 ? " gem" : " gems") + " for the first clear" + (gemsClaimed ? ", claimed" : "") : null, gemsClaimed);
            TimedUi.RecordBlock(panel, yRecord, mode, bestPace, bestTicks, false);
            Button play = ToyKit.PopupAction(popup.Find("Panel"), "PLAY", Btn(1), Color.white, 60f, () =>
            {
                if (!levelOpen) return;   // belt and braces: the button is not interactable on a locked level
                GameSession.CurrentLevelId = level.Id;
                GameSession.EndlessMode = false;
                LoadRunScene();
            }, 0f);
            if (!levelOpen)
            {
                // disabled: faded and not tappable (never colour alone: the line above it says why), still the full touch size; the label tells a screen reader why
                play.interactable = false;
                var fade = play.gameObject.AddComponent<CanvasGroup>();
                fade.alpha = 0.45f;
                play.GetComponent<A11yLabel>().Text = "Play, not available. " + lockLine;
                Text why = UiKit.AddText(panel, LockedLineName, lockLine, (int)LockedLineFont, Theme.Ink, TextAnchor.MiddleCenter, true);
                UiKit.OnPanel(why);
                why.horizontalOverflow = HorizontalWrapMode.Wrap;
                UiKit.Place((RectTransform)why.transform, new Vector2(0.5f, 0f), new Vector2(0f, 60f + playSize + 10f), new Vector2(LockedLineWidth, lockH - 10f));
            }
            if (penalised != null)
            {
                float badge = PenaltyUi.BadgeSize();
                PenaltyUi.AddBadge((RectTransform)panel, penalised, playSize / 2f + 30f + badge / 2f, 60f + (playSize - badge) / 2f, () => ShowPenaltyInfo(penalised, () => OnLevelTapped(level)));
                PenaltyUi.AddNote((RectTransform)panel, penalised, 60f + playSize + 10f);
            }
            // One close only: the X in the popup frame (the second red X next to PLAY was removed, emulator report 2 item 7).
        }

    }
}
