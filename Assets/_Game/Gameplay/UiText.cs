using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// GENERIC (reusable in another game): the small text helpers every uGUI menu needs, kept in one place so no screen repeats them.
    /// <list type="bullet">
    /// <item><see cref="Plain"/>: switch the shadow outline off (dark ink on a light plate, or a text that carries its own backing).</item>
    /// <item><see cref="Shrink"/> / <see cref="ShrinkTruncate"/>: best fit from the created size down to the minimum body size (CUX-5: never below 16 sp).</item>
    /// <item><see cref="LineH"/> / <see cref="LinesH"/>: the height of a one-line / n-line text slot, with ONE safe factor each (see the constants).</item>
    /// <item><see cref="WrappedHeight"/>: the measured height of a text wrapped to a width.</item>
    /// </list>
    /// Hooks: the minimum size (<see cref="UiKit.MinBodyTextPx"/>) and the text scale (<see cref="UiKit.TextScale"/>) come from UiKit; nothing here knows a screen.
    /// </summary>
    public static class UiText
    {
        /// <summary>Height of ONE line of the game fonts per unit of font size. A text slot of one line is this tall.</summary>
        public const float LineFactor = 1.3f;

        /// <summary>
        /// Height per line of WRAPPED text: Nunito ascender plus descender is 1.364, so any smaller factor cuts the last wrapped line
        /// (Final Bugs 2 #21, #22; audit B8). Use <see cref="LinesH"/> whenever a text may take more than one line.
        /// </summary>
        public const float WrapLineFactor = 1.4f;

        /// <summary>The font size a text of <paramref name="px"/> really gets (16 sp minimum, times the accessibility text scale), as created by <see cref="UiKit.AddText"/>.</summary>
        public static int FontPx(float px) { return Mathf.RoundToInt(Mathf.Max(px, UiKit.MinBodyTextPx) * UiKit.TextScale); }

        /// <summary>Height of a slot for ONE line of text created at size <paramref name="px"/>.</summary>
        public static float LineH(float px) { return Mathf.Ceil(FontPx(px) * LineFactor); }

        /// <summary>Height of a slot for <paramref name="lines"/> lines of wrapped text created at size <paramref name="px"/> (never cuts the last line).</summary>
        public static float LinesH(float px, int lines) { return Mathf.Max(1, lines) * Mathf.Ceil(FontPx(px) * WrapLineFactor); }

        /// <summary>Switches the outline off (dark ink on a light plate needs none). Works on a Text or an Image that carries one; returns it for chaining.</summary>
        public static T Plain<T>(T t) where T : Component
        {
            if (t == null) return null;
            var o = t.GetComponent<Outline>();
            if (o != null) o.enabled = false;
            return t;
        }

        /// <summary>Best fit from the current font size (or <paramref name="maxSize"/> when above 0) down to the 16 sp minimum. Overflow modes are left as they are.</summary>
        public static Text Shrink(Text t, int maxSize = 0)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.RoundToInt(UiKit.MinBodyTextPx);
            t.resizeTextMaxSize = maxSize > 0 ? maxSize : t.fontSize;
            return t;
        }

        /// <summary><see cref="Shrink"/> that also wraps and truncates: the text stays inside its box instead of spilling out.</summary>
        public static Text ShrinkTruncate(Text t, int maxSize = 0)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return Shrink(t, maxSize);
        }

        /// <summary>
        /// Height the text needs for <paramref name="s"/> wrapped at <paramref name="width"/> canvas units, at its full font size (best fit never counts as room).
        /// The larger of two measures: the true one (width scaled by pixelsPerUnit) and the one Text.preferredHeight uses (width unscaled), so a rect of this
        /// height holds the text whatever the canvas scale and the layout audit agrees with it.
        /// </summary>
        public static float WrappedHeight(Text t, string s, float width)
        {
            if (t == null || string.IsNullOrEmpty(s)) return 0f;
            float ppu = Mathf.Max(0.01f, t.pixelsPerUnit);
            float scaled = t.cachedTextGeneratorForLayout.GetPreferredHeight(s, t.GetGenerationSettings(new Vector2(width * ppu, 0f))) / ppu;
            float plain = t.cachedTextGeneratorForLayout.GetPreferredHeight(s, t.GetGenerationSettings(new Vector2(width, 0f))) / ppu;
            return Mathf.Ceil(Mathf.Max(scaled, plain));
        }

        /// <summary><see cref="WrappedHeight(Text,string,float)"/> for the text the component holds now.</summary>
        public static float WrappedHeight(Text t, float width) { return t == null ? 0f : WrappedHeight(t, t.text, width); }
    }
}
