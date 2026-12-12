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
            if (UpdateGate.Required == true && CurrentScreen == "Menu" && updatePopup == null) ShowUpdatePopup();
        }

        /// <summary>Later cards (hero reveal, sign-in notice) must not cover it. No allocation.</summary>
        void KeepUpdateOnTop()
        {
            if (updatePopup != null && updatePopup.GetSiblingIndex() != canvas.transform.childCount - 1) updatePopup.SetAsLastSibling();
        }

        void ShowUpdatePopup()
        {
            updatePopup = UiKit.Rect(canvas.transform, LoginScreen.ConflictRootName);
            UiKit.Stretch(updatePopup);
            var dim = updatePopup.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.75f);

            const float W = 820f, pad = 40f, gap = 24f, bodyH = 220f;
            float btnH = Mathf.Max(150f, UiKit.MinTouchRef);
            var size = new Vector2(W - 2f * pad, btnH);
            RectTransform panel = UiKit.BuildPopupFrame(updatePopup, UpdateTitle, art, new Vector2(W, 800f), null);
            float y = LeaderboardScreen.FitPopupTitle(panel) + 20f;
            Text body = UiKit.AddText(panel, "Body", "A new version of the game is ready. Install it to keep playing.", 44, Color.white);
            UiKit.OnPanel(body);
            body.alignment = TextAnchor.MiddleCenter;
            UiKit.Place((RectTransform)body.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(size.x, bodyH));
            y += bodyH + gap;
            Button update = UiKit.AddButton(panel, UpdateNowName, "Update", ToyKit.Button(1), Color.white, size, StartInstall, 46);
            UiKit.Place((RectTransform)update.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), size);
            y += btnH + gap;
            Button close = UiKit.AddButton(panel, UpdateCloseName, "Close game", ToyKit.Button(0), Color.white, size, QuitGame, 46);
            UiKit.Place((RectTransform)close.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), size);
            y += btnH + pad;
            panel.sizeDelta = new Vector2(W, y);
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
