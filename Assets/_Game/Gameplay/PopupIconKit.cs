using System;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Pop-up redesign of 2026-12-19, group C: wraps <see cref="ToyKit.PopupIconAction"/> so a caption may wrap on two lines, the A11yLabel carries the full action words and the
    /// GameObject name stays the one the tests look for. The button's bottom edge sits <paramref name="y"/> above the panel bottom, the caption strip is <see cref="CaptionH"/> under it.
    /// </summary>
    public static class PopupIconKit
    {
        /// <summary>Height of the caption strip for <paramref name="lines"/> lines (one line is <see cref="ToyKit.PopupCaptionH"/>).</summary>
        public static float CaptionH(int lines) { return ToyKit.PopupCaptionH * Mathf.Max(1, lines); }

        /// <summary>Button size used by these pop-ups (never below the 48 dp touch minimum).</summary>
        public static float ButtonSize(float size = 140f) { return Mathf.Max(size, UiKit.MinTouchRef); }

        /// <summary>
        /// Adds the icon button named <paramref name="name"/> with the short <paramref name="caption"/> under it. <paramref name="captionW"/> and <paramref name="lines"/> let a longer word wrap;
        /// <paramref name="y"/> is the distance of the BUTTON bottom from the panel bottom and must already include <see cref="CaptionH"/>.
        /// </summary>
        public static Button Add(Transform panel, string name, string caption, string a11y, Sprite icon, int role, float y, Action action, float x = 0f, float size = 140f, float captionW = 0f, int lines = 1)
        {
            size = ButtonSize(size);
            Button b = ToyKit.PopupIconAction(panel, name, caption, icon, role, y, action, x, size);
            A11yLabel a = b.GetComponent<A11yLabel>();
            if (a != null && !string.IsNullOrEmpty(a11y)) a.Text = a11y;
            Transform capT = panel.Find(name + "Caption");
            if (capT != null)
            {
                Text cap = capT.GetComponent<Text>();
                float h = CaptionH(lines);
                float w = captionW > 0f ? captionW : size + 90f;
                if (lines > 1 && cap != null)
                {
                    cap.horizontalOverflow = HorizontalWrapMode.Wrap;
                    cap.verticalOverflow = VerticalWrapMode.Overflow;
                }
                UiKit.Place((RectTransform)capT, new Vector2(0.5f, 0f), new Vector2(x, y - h), new Vector2(w, h));
            }
            return b;
        }

        /// <summary>
        /// Top-anchored variant for cards that stack their content downward: the icon button's TOP edge sits <paramref name="top"/> below the parent top, the caption strip
        /// (<see cref="CaptionH"/> of <paramref name="lines"/>) right under it. Returns the height used (button + caption). A missing icon falls back to a plain text button with the caption as its label.
        /// </summary>
        public static float AddTop(Transform parent, string name, string caption, string a11y, Sprite icon, int role, float top, Action action, out Button button, float size = 140f, float captionW = 0f, int lines = 1, float x = 0f, float captionH = 0f)
        {
            size = ButtonSize(size);
            float capH = captionH > 0f ? captionH : CaptionH(lines);
            if (icon == null)
            {
                float h = Mathf.Max(130f, UiKit.MinTouchRef);
                button = UiKit.AddButton(parent, name, caption, ToyKit.Button(role), Color.white, new Vector2(Mathf.Max(captionW, 420f), h), action, 46);
                UiKit.Place((RectTransform)button.transform, new Vector2(0.5f, 1f), new Vector2(x, -top), new Vector2(Mathf.Max(captionW, 420f), h));
                return h;
            }
            button = ToyKit.IconButton(parent, name, string.IsNullOrEmpty(a11y) ? caption : a11y, role, icon, new Vector2(size, size), action, 0.6f);
            UiKit.Place((RectTransform)button.transform, new Vector2(0.5f, 1f), new Vector2(x, -top), new Vector2(size, size));
            Text cap = UiKit.AddText(parent, name + "Caption", caption, 38, Theme.Ink, TextAnchor.UpperCenter, true);
            UiText.Plain(cap);
            cap.raycastTarget = false;
            cap.horizontalOverflow = lines > 1 ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            cap.verticalOverflow = VerticalWrapMode.Overflow;
            Outline rim = cap.GetComponent<Outline>();
            if (rim != null) rim.enabled = false;   // ink on the light card needs no dark rim (CUX-5)
            UiKit.Place((RectTransform)cap.transform, new Vector2(0.5f, 1f), new Vector2(x, -(top + size)), new Vector2(captionW > 0f ? captionW : size + 90f, capH));
            return size + capH;
        }
    }
}
