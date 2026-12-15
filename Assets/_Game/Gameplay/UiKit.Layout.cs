using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// GENERIC (reusable in another game): RectTransform anchoring helpers for code-built uGUI. Everything is plain arithmetic on a RectTransform, no game names.
    /// <list type="bullet">
    /// <item><see cref="TopStretch(RectTransform,float,float,float)"/>: a full-width band hung from the top edge, <c>y</c> px down, <c>h</c> tall, <c>inset</c> px in from both sides.</item>
    /// <item><see cref="TopCentre"/>: a box centred horizontally, top edge <c>y</c> px below the parent top.</item>
    /// <item><see cref="TopLeft"/>: a box whose top-left corner is <c>x</c>, <c>y</c> px from the parent top-left corner.</item>
    /// <item><see cref="Anchors(RectTransform,float,float,float,float,Vector2,Vector2)"/>: free anchors plus offsets (relative boxes).</item>
    /// <item><see cref="Anchor"/>: one anchor point, a pivot, a position and a size.</item>
    /// </list>
    /// Hooks: none; callers decide the numbers. All return the RectTransform so calls chain.
    /// </summary>
    public static partial class UiKit
    {
        /// <summary>A full-width band hung from the top edge of its parent: top at <paramref name="y"/> px, <paramref name="h"/> tall, <paramref name="inset"/> px in from the left and right.</summary>
        public static RectTransform TopStretch(RectTransform rt, float y, float h, float inset = 0f)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(inset, -(y + h));
            rt.offsetMax = new Vector2(-inset, -y);
            return rt;
        }

        /// <summary>Creates a child named <paramref name="name"/> and makes it a <see cref="TopStretch(RectTransform,float,float,float)"/> band.</summary>
        public static RectTransform TopStretch(Transform parent, string name, float y, float h, float inset = 0f)
        {
            return TopStretch(Rect(parent, name), y, h, inset);
        }

        /// <summary>Top-centre anchor with a top-centre pivot: <paramref name="y"/> px below the parent top, <paramref name="w"/> by <paramref name="h"/>. Lets stacked rows be placed from measured heights.</summary>
        public static RectTransform TopCentre(RectTransform rt, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Top-left anchor with a top-left pivot: the box's top-left corner is <paramref name="x"/> right of and <paramref name="y"/> below the parent's top-left corner.</summary>
        public static RectTransform TopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Free anchors (0..1 of the parent) plus pixel offsets from those anchors.</summary>
        public static RectTransform Anchors(RectTransform rt, float x0, float y0, float x1, float y1, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        /// <summary>Anchors and offsets given as vectors.</summary>
        public static RectTransform Anchors(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        /// <summary>One anchor point (both anchors), an explicit pivot, a position from the anchor and a size. <see cref="Place"/> is the same with pivot = anchor.</summary>
        public static RectTransform Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }
    }
}
