using System;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Generic form controls of the kit (can move into a core UI assembly): <see cref="Switch"/> = the on/off pill (round knob right = on, with the screen-reader text "label, on/off"),
    /// <see cref="InputBox"/> = a one-line text field on a dim plate with a placeholder, <see cref="LeadingIcon"/> = a painted icon at the left of a kit button whose "Label" text moves right.
    /// Hooks: the caller gives the value getter/setter (Switch), the placeholder and limits (InputBox), the sprite and insets (LeadingIcon) and places the returned control itself.
    /// </summary>
    public static class ControlKit
    {
        /// <summary>The switch button (named label + "Toggle", the kit blue/green pill with a knob). A tap runs <paramref name="set"/>(!get()), redraws the pill, then <paramref name="after"/> (may be null). Not placed: the caller places it.</summary>
        public static Button Switch(RectTransform parent, string label, Vector2 size, Func<bool> get, Action<bool> set, Action after = null)
        {
            bool on0 = get();
            Button b = UiKit.AddButton(parent, label + "Toggle", "", ToyKit.Button(on0 ? 1 : 2), Color.white, size, null);
            Image knob = UiKit.AddImage(b.transform, "Knob", Theme.RoundSprite, Color.white);
            knob.type = Image.Type.Sliced;
            UiKit.Anchor(knob.rectTransform, new Vector2(on0 ? 0.74f : 0.26f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86f, 86f));
            Image ring = UiKit.AddImage(knob.transform, "Ring", Theme.RingSprite, UiKit.ButtonInk);
            ring.type = Image.Type.Sliced;
            ring.preserveAspect = false;
            UiKit.Stretch(ring.rectTransform);
            b.GetComponent<A11yLabel>().Text = label + (on0 ? ", on" : ", off");
            b.onClick.AddListener(() =>
            {
                set(!get());
                bool on = get();
                b.GetComponent<Image>().sprite = ToyKit.Button(on ? 1 : 2);
                knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = new Vector2(on ? 0.74f : 0.26f, 0.5f);
                b.GetComponent<A11yLabel>().Text = label + (on ? ", on" : ", off");
                if (after != null) after();
            });
            return b;
        }

        /// <summary>A one-line text field (named <paramref name="name"/>, children "Text" and "Placeholder") on a dim plate; centred at <paramref name="y"/> below the top of <paramref name="panel"/>. Returns the InputField.</summary>
        public static InputField InputBox(Transform panel, string name, string hintText, string a11y, float y, float width, float height, int characterLimit)
        {
            RectTransform fieldRt = UiKit.Rect(panel, name);
            UiKit.Place(fieldRt, new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(width, height));
            var bg = fieldRt.gameObject.AddComponent<Image>();
            bg.color = Theme.SurfaceDim;
            Text input = UiKit.AddText(fieldRt, "Text", "", 52, Theme.Ink, TextAnchor.MiddleCenter);
            UiText.Plain(input);
            input.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Stretch((RectTransform)input.transform);
            Text hint = UiKit.AddText(fieldRt, "Placeholder", hintText, 44, Theme.InkSoft, TextAnchor.MiddleCenter);
            UiText.Plain(hint);
            UiKit.Stretch((RectTransform)hint.transform);
            InputField field = fieldRt.gameObject.AddComponent<InputField>();
            field.textComponent = input;
            field.placeholder = hint;
            field.characterLimit = characterLimit;
            field.contentType = InputField.ContentType.Standard;
            fieldRt.gameObject.AddComponent<A11yLabel>().Text = a11y;
            return field;
        }

        /// <summary>Adds the painted icon at the left of the kit button <paramref name="b"/> (vertically centred, <paramref name="inset"/> from the edge) and moves its "Label" right of it (<paramref name="labelGap"/> after the icon; the right inset only when <paramref name="labelRight"/> is not NaN). A missing sprite adds nothing unless <paramref name="keepSpace"/>. Returns the icon image or null.</summary>
        public static Image LeadingIcon(Button b, Sprite sp, float side, float inset, float labelGap, float labelRight, bool keepSpace)
        {
            if (sp == null && !keepSpace) return null;
            Image ic = UiKit.AddImage(b.transform, "Icon", sp, Color.white);
            ic.preserveAspect = true;
            ic.raycastTarget = false;
            UiKit.Anchor(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(inset, 0f), new Vector2(side, side));
            Transform t = b.transform.Find("Label");
            if (t != null)
            {
                var trt = (RectTransform)t;
                if (float.IsNaN(labelRight)) trt.offsetMin = new Vector2(inset + side + labelGap, trt.offsetMin.y);
                else UiKit.Anchors(trt, Vector2.zero, Vector2.one, new Vector2(inset + side + labelGap, 0f), new Vector2(labelRight, 0f));
            }
            return ic;
        }
    }
}
