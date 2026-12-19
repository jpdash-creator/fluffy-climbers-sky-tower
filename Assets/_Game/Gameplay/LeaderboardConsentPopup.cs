using System;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The one-time consent popup of the weekly leaderboards (Planning/LEADERBOARD-DESIGN.md section 5.7). The exact words are fixed by the owner decision and by the privacy policy (POLICY.md section 4a):
    /// they say what is shown and what is sent. "Join leaderboards" stores the consent flag (<c>leaderboardConsent {v, at}</c>); "Not now" stores no consent and the popup never comes back by itself (owner 2026-12-17); the Leaderboard tab keeps a button for it.
    /// Layout: title, body, a Privacy Policy text link, then the two icon actions side by side (green tick, red cross, each with its word); the body height is measured, so it survives the 130 percent text size on every aspect.
    /// </summary>
    public static class LeaderboardConsentPopup
    {
        public const string RootName = "Popup";
        public const string Title = "Show your name on the leaderboards?";
        public const string Body = "Your leaderboard name (the name you chose in Settings, or your Google Play Games name) and profile picture will be shown to other players on the leaderboards. Your runs are sent to our server so it can check your scores. You can play either way, and you can ask us to remove your scores any time (see the Privacy Policy).";
        public const string JoinLabel = "Show my name and photo", NotNowLabel = "Not now", PolicyLabel = "Privacy Policy";
        public const string JoinName = "JoinLeaderboards", NotNowName = "NotNow", PolicyName = "PrivacyPolicy";

        /// <summary>Builds the popup on its own dim layer under <paramref name="canvas"/>. The caller keeps the returned root (and destroys it when an action ran).</summary>
        public static RectTransform Build(Transform canvas, ArtCatalog art, Action onJoin, Action onNotNow, Action onPolicy)
        {
            RectTransform root = PopupShell.NewLayer(canvas, PopupShell.DimNormal, RootName);

            const float W = 860f, pad = 40f;
            float btnH = Mathf.Max(130f, UiKit.MinTouchRef);
            float linkH = Mathf.Max(UiKit.MinTouchRef, 110f);
            float innerW = W - 2f * pad;

            // a throw-away measuring text gives the body height at the current text size (the real one is created in the panel below)
            RectTransform panel = UiKit.BuildPopupFrame(root, Title, art, new Vector2(W, 800f), null);
            int firstChild = panel.childCount;
            Text body = UiKit.AddText(panel, "Body", Body, 44, Color.white, TextAnchor.UpperCenter);
            UiKit.OnPanel(body);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            float top = LeaderboardScreen.FitPopupTitle(panel);
            UiKit.Place((RectTransform)body.transform, new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(innerW, 100f));
            float bodyH = Mathf.Ceil(body.preferredHeight) + RewardsScreen.LineH(44);
            ((RectTransform)body.transform).sizeDelta = new Vector2(innerW, bodyH);

            // One vertical stack from the top, every y from the previous bottom: body, the two icon buttons with their captions, a gap, then the Privacy Policy text link.
            // Everything is top-anchored so the popup's scrolling middle (small aspects) moves it as one block.
            float y = top + bodyH + 24f;
            float size = PopupIconKit.ButtonSize(150f), x = 215f;
            float capH = UiText.LinesH(38, 2) + 8f;   // two caption lines at the current text scale
            Button join, later;
            PopupIconKit.AddTop(panel, JoinName, JoinLabel, JoinLabel, Glyphs.Check, 1, y, onJoin, out join, size, 400f, 2, -x, capH);
            PopupIconKit.AddTop(panel, NotNowName, NotNowLabel, NotNowLabel, Glyphs.Cross, 3, y, onNotNow, out later, size, 400f, 2, x, capH);
            y += size + capH + 24f;
            Button link = UiKit.AddButton(panel, PolicyName, PolicyLabel, ToyKit.Button(2), Color.white, new Vector2(420f, linkH), onPolicy, 44);
            UiKit.Place((RectTransform)link.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(420f, linkH));
            y += linkH + pad;

            PopupShell.Size(panel, W, y, firstChild, top, 0f);
            // The stack is tall at 130 percent text. If the screen gets smaller after the popup was built (another aspect, a resized window) the card must start scrolling then, not run off the bottom:
            // this popup has no bottom-anchored buttons, so the whole stack can move into the scroll viewport at any time (ads and popup review 2026-12-19).
            float stackH = y;
            UiKit.WatchSize(root, (w, h) =>
            {
                if (panel == null || panel.Find("Viewport") != null) return;
                if (stackH > PopupShell.MaxHeight(root) + 0.5f) ToyKit.ScrollPopupMiddle(root, panel, firstChild, top, 0f);
            });
            if (onNotNow != null) PopupShell.SetBack(root, onNotNow);   // Back = Not now
            return root;
        }
    }
}
