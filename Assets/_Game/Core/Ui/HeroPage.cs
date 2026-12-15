using System;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Generic building blocks of the tile-list pages (All Heroes, Powers, Merge; can move into a core UI assembly): <see cref="Header"/> = round Back button on the left plus a centred
    /// display title, <see cref="ScrollArea"/> = masked, scrollable list viewport under the header, <see cref="PlaceTile"/> = puts a (rarity) tile on a column grid by anchors.
    /// Hooks: the caller supplies the title, the Back action, the margins, the grid size and fills the tiles; the geometry is the same on every page so the pages line up.
    /// </summary>
    public static class HeroPage
    {
        /// <summary>Back button (named "Back") and the centred title (named "Title") in the top strip of <paramref name="body"/>; <paramref name="bs"/> = button size.</summary>
        public static Text Header(RectTransform body, string title, float bs, Action back)
        {
            Button b = ToyKit.GlyphButton(body, "Back", "Back", 2, Glyphs.Left, new Vector2(bs, bs), () => { if (back != null) back(); });
            UiKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(bs, bs));
            Text t = UiKit.AddText(body, "Title", title, 72, Color.white, TextAnchor.MiddleCenter, true);
            RectTransform tr = t.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.offsetMin = new Vector2(bs + 40f, -(16f + bs));
            tr.offsetMax = new Vector2(-(bs + 40f), -16f);
            return t;
        }

        /// <summary>A masked viewport ("ListViewport") under <paramref name="top"/> with a top-anchored "ListContent" and a scroll list on it; returns the content, the caller sets its height.</summary>
        public static RectTransform ScrollArea(RectTransform body, float top, float margin, out ScrollRect scroll)
        {
            RectTransform vp = UiKit.Rect(body, "ListViewport");
            UiKit.Anchors(vp, Vector2.zero, Vector2.one, new Vector2(margin, 12f), new Vector2(-margin, -top));
            vp.gameObject.AddComponent<RectMask2D>();
            var hit = vp.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = UiKit.Rect(vp, "ListContent");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            scroll = UiKit.ScrollList(vp, content, sensitivity: 60f);
            return content;
        }

        /// <summary>Puts the tile whose inner box is <paramref name="inner"/> (from RarityUi.Box) in column <paramref name="col"/> (may be fractional: a centred short row) of <paramref name="cols"/>, <paramref name="y"/> below the content top.</summary>
        public static void PlaceTile(RectTransform inner, float col, int cols, float y, float h, float gap)
        {
            RectTransform outer = (RectTransform)inner.parent;
            outer.anchorMin = new Vector2(col / cols, 1f);
            outer.anchorMax = new Vector2((col + 1f) / cols, 1f);
            outer.pivot = new Vector2(0.5f, 1f);
            outer.sizeDelta = new Vector2(-gap, h);
            outer.anchoredPosition = new Vector2(0f, -y);
        }
    }
}
