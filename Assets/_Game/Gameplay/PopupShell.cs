using System;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The one modal pop-up shell (generic, no game names; can move into a core UI assembly). It builds the full-screen dim layer, the framed card (title, optional round X, via
    /// <see cref="UiKit.BuildPopupFrame"/>), registers the Back-key action and sizes the card (<see cref="Size"/>: width and height, scrolling the content only when it is taller than the safe area), so every pop-up has the same stack, safe-area, height and back behaviour.
    /// Hooks: <c>dimAlpha</c> (dim level), <c>art</c> (the frame art catalogue), <c>onClose</c> (the X; null = no X), <c>onBack</c> (the phone Back key; null = the screen's X/Cancel
    /// press is used, see <see cref="TryBack"/>), <c>name</c> (root name the layout audit and the Back reader know), and the CONTENT: the caller fills <see cref="Card.Panel"/> and calls
    /// <see cref="Size"/> with the content height. The shell draws no motion; if a caller animates a card it must skip the animation when <c>GameSettings.ReducedMotion</c> is on.
    /// Stack: the caller closes the previous pop-up first (<c>ClosePopup()</c>) and keeps the returned <see cref="Card.Root"/>; the Back reader takes the last active root on the canvas.
    /// </summary>
    public static class PopupShell
    {
        /// <summary>Root name of a modal pop-up layer (the layout audit and the Back reader treat it as modal).</summary>
        public const string RootName = "Popup";
        public const float DimNormal = 0.65f, DimStrong = 0.8f;

        /// <summary>The two rects of an open pop-up: the full-screen dim layer and the card on it.</summary>
        public sealed class Card
        {
            public RectTransform Root, Panel;
        }

        /// <summary>The Back key action of a pop-up root (set by <see cref="Open"/> / <see cref="SetBack"/>, run by the one Back reader).</summary>
        public sealed class BackAction : MonoBehaviour
        {
            public Action OnBack;
        }

        /// <summary>A stretched, raycast-blocking dim layer under <paramref name="parent"/> (no card): for pop-ups that draw their own card.</summary>
        public static RectTransform NewLayer(Transform parent, float dimAlpha = DimNormal, string name = RootName)
        {
            RectTransform root = UiKit.Rect(parent, name);
            UiKit.Stretch(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, dimAlpha);
            return root;
        }

        /// <summary>The framed card (title, X) on an EXISTING layer <paramref name="root"/> (for hosts that create their own dim layer); registers <paramref name="onBack"/> when given.</summary>
        public static RectTransform BuildCard(RectTransform root, string title, ArtCatalog art, Vector2 size, Action onClose, Action onBack = null)
        {
            RectTransform panel = UiKit.BuildPopupFrame(root, title, art, size, onClose);
            if (onBack != null) SetBack(root, onBack);
            return panel;
        }

        /// <summary>Dim layer plus framed card of <paramref name="size"/>; the Back key runs <paramref name="onBack"/> (null: the X, via the Back reader). The height is not capped here: size the content with <see cref="Size"/>.</summary>
        public static Card Open(Transform parent, string title, ArtCatalog art, Vector2 size, Action onClose, float dimAlpha = DimNormal, Action onBack = null, string name = RootName)
        {
            var card = new Card { Root = NewLayer(parent, dimAlpha, name) };
            card.Panel = BuildCard(card.Root, title, art, size, onClose, onBack);
            return card;
        }

        /// <summary>Tallest a card may be: the safe-area height minus the edge margins (never below 600); the same cap <see cref="ToyKit.FitPopupHeight"/> uses.</summary>
        public static float MaxHeight(RectTransform overlay)
        {
            float h = overlay != null && overlay.rect.height > 1f ? overlay.rect.height : UiKit.CanvasSizeRef().y;
            return ToyKit.PopupMaxHeight(h, UiKit.SafeAreaNormalized());
        }

        /// <summary>
        /// Sizes a finished card: width <paramref name="width"/> and height <paramref name="contentHeight"/>, exactly like <c>panel.sizeDelta = new Vector2(width, contentHeight)</c> when the content
        /// fits the safe area (so every pop-up that fits keeps its layout pixel for pixel). Only when the content is taller, the children of <paramref name="panel"/> from
        /// <paramref name="firstContentChild"/> on (anchored to the panel top) move into a scroll viewport from <paramref name="contentTop"/> below the panel top to <paramref name="reserve"/> above its
        /// bottom (<see cref="ToyKit.ScrollPopupMiddle"/>) and the card is capped to the safe area, so nothing is cut or overlapping. Call it BEFORE adding bottom-anchored buttons.
        /// <paramref name="firstContentChild"/> is the <c>panel.childCount</c> read right after the frame was built.
        /// </summary>
        public static void Size(RectTransform panel, float width, float contentHeight, int firstContentChild = -1, float contentTop = 0f, float reserve = 0f)
        {
            panel.sizeDelta = new Vector2(width, contentHeight);
            var overlay = panel.parent as RectTransform;
            if (overlay == null || firstContentChild < 0 || contentHeight <= MaxHeight(overlay) + 0.5f) return;
            ToyKit.ScrollPopupMiddle(overlay, panel, firstContentChild, contentTop, reserve);
        }

        /// <summary>Registers what the phone Back key does on this pop-up root.</summary>
        public static void SetBack(Transform root, Action onBack)
        {
            var b = root.GetComponent<BackAction>();
            if (b == null) b = root.gameObject.AddComponent<BackAction>();
            b.OnBack = onBack;
        }

        /// <summary>Runs the registered Back action of <paramref name="root"/>; false when it has none.</summary>
        public static bool TryBack(Transform root)
        {
            var b = root.GetComponent<BackAction>();
            if (b == null || b.OnBack == null) return false;
            b.OnBack();
            return true;
        }
    }
}
