using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>The "Update needed" card on Home (see <see cref="UpdateGate"/>): Update opens Google Play; Close game, Back, or leaving Play's screen without installing closes the game.</summary>
    public sealed partial class MetaController
    {
        public const string UpdateTitle = "Update needed", UpdateNowName = "UpdateNow", UpdateCloseName = "UpdateCloseGame";

        RectTransform updatePopup;
        bool installing;

        public bool UpdatePromptOpen { get { return updatePopup != null; } }

        /// <summary>Called when Home is shown.</summary>
        void MaybeRequireUpdate() { StartCoroutine(RequireUpdate()); }

        IEnumerator RequireUpdate()
        {
            IEnumerator check = UpdateGate.Check();
            while (check.MoveNext()) yield return check.Current;
            while (UpdateGate.Checking) yield return null;
            if (UpdateGate.Required == true && (CurrentScreen == "Menu" || CurrentScreen == LoginFlow.ScreenName) && updatePopup == null) ShowUpdatePopup();
        }

        /// <summary>Later cards (hero reveal, choose your save) must not cover it. No allocation.</summary>
        void KeepUpdateOnTop()
        {
            if (updatePopup != null && updatePopup.GetSiblingIndex() != canvas.transform.childCount - 1) updatePopup.SetAsLastSibling();
        }

        void ShowUpdatePopup()
        {
            updatePopup = PopupShell.NewLayer(canvas.transform, 0.75f, LoginScreen.ConflictRootName);

            const float W = 820f, pad = 40f, gap = 24f, bodyH = 220f;
            var size = new Vector2(W - 2f * pad, 150f);
            RectTransform panel = UiKit.BuildPopupFrame(updatePopup, UpdateTitle, art, new Vector2(W, 800f), null);
            int firstChild = panel.childCount;
            float y = LeaderboardScreen.FitPopupTitle(panel) + 20f;
            float top = y;
            Text body = UiKit.AddText(panel, "Body", "A new version of the game is ready. Install it to keep playing.", 44, Color.white);
            UiKit.OnPanel(body);
            body.alignment = TextAnchor.MiddleCenter;
            UiKit.Place((RectTransform)body.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(size.x, bodyH));
            y += bodyH + gap;
            // Pop-up redesign 2026-12-19 (owner): round icon buttons with ONE word under them (names kept for tests)
            Button update = TopIconAction(panel, UpdateNowName, "Update", ToyKit.Get("icon_update"), 1, y, StartInstall, -150f, out float used);
            update.GetComponent<A11yLabel>().Text = "Update the game";
            Button close = TopIconAction(panel, UpdateCloseName, "Exit", ToyKit.Get("icon_exit"), 3, y, QuitGame, 150f, out used);
            close.GetComponent<A11yLabel>().Text = "Close game";
            y += used + pad;
            PopupShell.Size(panel, W, y, firstChild, top, 0f);
            PopupShell.SetBack(updatePopup, QuitGame);   // forced update: Back closes the game
        }

        void StartInstall()
        {
            if (!installing) StartCoroutine(InstallUpdate());
        }

        IEnumerator InstallUpdate()
        {
            installing = true;
            bool ok = false;
            IEnumerator run = UpdateGate.Install(v => ok = v);
            while (run.MoveNext()) yield return run.Current;
            installing = false;
            if (!ok) QuitGame();   // owner rule: not installing closes the game
        }
    }
}
