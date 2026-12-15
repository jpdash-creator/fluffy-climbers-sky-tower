using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>How the text of a <see cref="HudPill"/> sits between its icon and the far edge.</summary>
    public enum HudPillAlign { Start, End, Center }

    /// <summary>How a <see cref="HudPill"/> takes part in a layout row (a HorizontalLayoutGroup of the parent).</summary>
    public enum HudPillLayout
    {
        /// <summary>No LayoutElement: the parent group sizes it, or the caller places it.</summary>
        None,
        /// <summary>A share of the row: flexible width = <see cref="HudPillStyle.Flex"/>, minimum height = <see cref="HudPillStyle.Height"/>.</summary>
        Flex,
        /// <summary>A fixed width (<see cref="HudPillStyle.Width"/>) and height (<see cref="HudPillStyle.Height"/>).</summary>
        Fixed,
    }

    /// <summary>Numbers of one pill look. Reference px; insets are measured from the START edge (the icon side) and the END edge, and flip when the HUD is mirrored (left-handed layout).</summary>
    public struct HudPillStyle
    {
        public float Radius;               // glass corner radius
        public float IconSize, IconInset;  // square icon, distance of its near edge from the start edge
        public bool IconKeepAspect;        // the icon image keeps its sprite aspect
        public bool OmitMissingIcon;       // no icon image at all when the sprite is null (the text then starts at TextStartNoIcon)
        public float TextStart, TextEnd, TextStartNoIcon;
        public HudPillAlign Align;
        public int FontSize;
        public bool Shrink;                // the font shrinks (down to the body-text minimum) until the value fits Width - TextStart - TextEnd
        public HudPillLayout Layout;
        public float Flex, Width, Height;
    }

    /// <summary>The parts of a built pill: the glass panel (root), the icon (null when omitted) and the value text.</summary>
    public struct HudPillParts
    {
        public Image Panel, Icon;
        public Text Value;
    }

    /// <summary>
    /// ONE icon + value pill for every HUD, popup row and result row: a dark glass panel, a square icon at the start edge and a value text. The generic piece owns the geometry
    /// (mirroring for the left-handed layout, insets, layout-row membership, shrink-to-fit) and nothing about a game; the hooks are the <see cref="HudPillStyle"/> numbers the caller
    /// passes (a game's pill presets live next to its screens, for example RunHud.BarPill, RunHud.TimedStyle, RunHud.StatStyle), the icon sprite and the value colour. Names, accessibility
    /// label and the text a pill shows stay with the caller. No allocation after Build.
    /// </summary>
    public static class HudPill
    {
        public static HudPillParts Build(Transform parent, string panelName, string valueName, Sprite icon, Color iconColor, Color valueColor, in HudPillStyle st, bool mirror = false, string a11y = null)
        {
            var parts = new HudPillParts();
            Image pill = Theme.GlassPanel(parent, panelName, st.Radius);
            parts.Panel = pill;
            if (st.Layout != HudPillLayout.None)
            {
                var le = pill.gameObject.AddComponent<LayoutElement>();
                if (st.Layout == HudPillLayout.Flex)
                {
                    le.preferredWidth = 0f;
                    le.minWidth = 0f;
                    le.flexibleWidth = st.Flex;
                    le.minHeight = st.Height;
                }
                else
                {
                    le.preferredWidth = st.Width;
                    le.minWidth = st.Width;
                    le.preferredHeight = st.Height;
                    le.flexibleWidth = 0f;
                }
            }
            bool hasIcon = icon != null || !st.OmitMissingIcon;
            float sign = mirror ? -1f : 1f;
            if (hasIcon)
            {
                Image ic = UiKit.AddImage(pill.transform, "Icon", icon, iconColor);
                if (st.IconKeepAspect) ic.preserveAspect = true;
                RectTransform irt = ic.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(mirror ? 1f : 0f, 0.5f);
                irt.pivot = new Vector2(mirror ? 1f : 0f, 0.5f);
                irt.anchoredPosition = new Vector2(sign * st.IconInset, 0f);
                irt.sizeDelta = new Vector2(st.IconSize, st.IconSize);
                parts.Icon = ic;
            }
            TextAnchor anchor = TextAnchor.MiddleCenter;
            if (st.Align == HudPillAlign.Start) anchor = mirror ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            else if (st.Align == HudPillAlign.End) anchor = mirror ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            Text t = UiKit.AddText(pill.transform, valueName, "", st.FontSize, valueColor, anchor, true);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float start = hasIcon ? st.TextStart : st.TextStartNoIcon;
            var trt = (RectTransform)t.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(mirror ? st.TextEnd : start, 0f);
            trt.offsetMax = new Vector2(mirror ? -start : -st.TextEnd, 0f);
            parts.Value = t;
            if (a11y != null) pill.gameObject.AddComponent<A11yLabel>().Text = a11y;
            return parts;
        }

        /// <summary>Sets the value and, when the style shrinks, makes the font smaller (never below the body-text minimum) until it fits the pill. Call at build time for fixed values.</summary>
        public static void SetValue(in HudPillParts p, in HudPillStyle st, string value)
        {
            UiKit.SetText(p.Value, value);
            if (!st.Shrink) return;
            int min = Mathf.CeilToInt(UiKit.MinBodyTextPx);
            float room = st.Width - st.TextStart - st.TextEnd;
            while (p.Value.fontSize > min && p.Value.preferredWidth > room) p.Value.fontSize--;
        }
    }
}
