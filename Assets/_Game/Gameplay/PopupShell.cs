using System;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The one modal pop-up shell (generic, no game names; can move into a core UI assembly). It builds the full-screen dim layer, the framed card (title, optional round X, via
    /// <see cref="UiKit.BuildPopupFrame"/>), registers the Back-key action and caps the card height to the safe area, so every pop-up has the same stack, safe-area, height and back behaviour.
    /// Hooks: <c>dimAlpha</c> (dim level), <c>art</c> (the frame art catalogue), <c>onClose</c> (the X; null = no X), <c>onBack</c> (the phone Back key; null = the screen's X/Cancel
    /// press is used, see <see cref="TryBack"/>), <c>name</c> (root name the layout audit and the Back reader know), and the CONTENT: the caller fills <see cref="Card.Panel"/> and calls
    /// <see cref="Fit"/> with the content height. The shell draws no motion; if a caller animates a card it must skip the animation when <c>GameSettings.ReducedMotion</c> is on.
    /// Stack: the caller closes the previous pop-up first (<c>ClosePopup()</c>) and keeps the returned <see cref="Card.Root"/>; the Back reader takes the last active root on the canvas.
    /// </summary>
    public static class PopupShell
    {
        /// <summary>Root name of a modal pop-up layer (the layout audit and the Back reader treat it as modal).</summary>
        public const string RootName = "Popup";
        public const float DimNormal = 0.65f, DimStrong = 0.8f;
        /// <summary>Space kept free above and below a card inside the safe area (reference px); 0 = the card may use the whole safe height, as every pop-up did before the shell.</summary>
        public const float EdgeMargin = 0f;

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

        /// <summary>Dim layer plus framed card of <paramref name="size"/> (height capped by <see cref="MaxHeight"/>); the Back key runs <paramref name="onBack"/> (when null and there is an X, the X).</summary>
        public static Card Open(Transform parent, string title, ArtCatalog art, Vector2 size, Action onClose, float dimAlpha = DimNormal, Action onBack = null, string name = RootName)
        {
            var card = new Card { Root = NewLayer(parent, dimAlpha, name) };
            // the height is NOT capped here: callers size the card to their content and cap it themselves (ToyKit.FitPopupHeight / ScrollPopupMiddle, or Fit below); a cap here shortens the card while the content keeps its positions
            card.Panel = UiKit.BuildPopupFrame(card.Root, title, art, size, onClose);
            if (onBack != null) SetBack(card.Root, onBack);
            return card;
        }

        /// <summary>Tallest a card may be: the safe-area height minus the edge margins (never below 600).</summary>
        public static float MaxHeight()
        {
            return Mathf.Max(600f, UiKit.SafeSizeRef().y - 2f * EdgeMargin);
        }

        /// <summary>Sets the card height to <paramref name="contentHeight"/>, capped to <see cref="MaxHeight"/>; returns the height used.</summary>
        public static float Fit(RectTransform panel, float contentHeight)
        {
            float h = Mathf.Min(contentHeight, MaxHeight());
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, h);
            return h;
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
