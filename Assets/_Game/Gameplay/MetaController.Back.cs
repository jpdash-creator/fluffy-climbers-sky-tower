using System;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The Android Back button (Escape in the Input System) in the Meta scene. This is the ONLY reader of the key here (the help popup does not read it themselves), so one press does
    /// exactly one thing: first the topmost pop-up or overlay is closed like its X / Close / Cancel / Not now (never a button that accepts, buys or deletes), otherwise the screen goes back like its own
    /// Back arrow (or its X), and on Home a small "Exit game?" pop-up opens. A card that only has choices (Play screen, choose your save) stays as it is and gets the Exit pop-up on top of it.
    /// </summary>
    public sealed partial class MetaController
    {
        public const string ExitTitle = "Exit game?", ExitName = "ExitGame", StayName = "StayInGame";

        /// <summary>Tests replace the quit call; null = Application.Quit.</summary>
        public Action QuitApp;

        RectTransform exitPopup;

        public bool ExitPromptOpen { get { return exitPopup != null && exitPopup.gameObject.activeSelf; } }

        /// <summary>Called from Update: one press of the key is one <see cref="HandleBack"/>. No work and no allocation without a press.</summary>
        void UpdateBack()
        {
            PhoneBackKey.PrimeOnce();
            if (PhoneBackKey.WasPressedThisFrame()) HandleBack();
        }

        /// <summary>Does what one press of the phone's Back button does. Returns true when something happened.</summary>
        public bool HandleBack()
        {
            if (canvas == null) return false;
            Transform overlay = TopOverlay();
            if (overlay != null)
            {
                BackOnOverlay(overlay);
                return true;
            }
            if (CurrentScreen == LoginFlow.ScreenName) { ShowExitPopup(); return true; }   // behind the sign-in there is nowhere to go back to
            if (screenRoot != null && PressFirst(screenRoot, "Back", "CloseX")) return true;   // the blue arrow; Settings has only the X
            if (CurrentScreen == "Menu") ShowExitPopup();
            else ShowMenu();
            return true;
        }

        /// <summary>The pop-up or overlay drawn on top (the last active one on the canvas), null when only the screen is showing.</summary>
        Transform TopOverlay()
        {
            Transform ct = canvas.transform;
            for (int i = ct.childCount - 1; i >= 0; i--)
            {
                Transform c = ct.GetChild(i);
                if (!c.gameObject.activeSelf) continue;
                string n = c.name;
                if (n == LoginScreen.RootName || n == LoginScreen.ConflictRootName || n == HelpPopup.RootName) return c;
            }
            return null;
        }

        void BackOnOverlay(Transform overlay)
        {
            if (updatePopup != null && overlay == updatePopup) { QuitGame(); return; }   // forced update: Back closes the game
            if (exitPopup != null && overlay == exitPopup) { CloseExitPopup(); return; }   // Back again = Stay
            if (CurrentHelp != null && CurrentHelp.Root == overlay) { CurrentHelp.Dismiss(); return; }
            if (PopupShell.TryBack(overlay)) return;   // a pop-up with its own Back action (the sign-in notice: Back = Not now)
            // the X first; a card without one has its own safe button (leaderboard consent "Not now"; "OK" of an info or result card, where everything is already saved; the chest "Collect")
            if (PressFirst(overlay, "CloseX", LeaderboardConsentPopup.NotNowName, "Cancel", "Close", "OK", "Collect")) return;
            ShowExitPopup();   // login or "choose your save": Back never chooses for the player
        }

        /// <summary>Taps the first usable button under <paramref name="root"/> with one of these names (in this order of preference), exactly like a finger would.</summary>
        static bool PressFirst(Transform root, params string[] names)
        {
            Button[] buttons = root.GetComponentsInChildren<Button>(false);
            for (int n = 0; n < names.Length; n++)
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    Button b = buttons[i];
                    if (b.name != names[n] || !b.IsActive() || !b.IsInteractable()) continue;
                    b.onClick.Invoke();
                    return true;
                }
            }
            return false;
        }

        /// <summary>The "Exit game?" pop-up (content sized): Exit above, Stay below in the thumb area. It sits on its own layer so it never removes a pop-up under it.</summary>
        void ShowExitPopup()
        {
            exitPopup = PopupShell.NewLayer(canvas.transform, PopupShell.DimNormal, LoginScreen.ConflictRootName);

            const float W = 760f, pad = 40f;
            RectTransform panel = UiKit.BuildPopupFrame(exitPopup, ExitTitle, art, new Vector2(W, 600f), null);
            int firstChild = panel.childCount;
            float y = LeaderboardScreen.FitPopupTitle(panel) + 20f;
            float top = y;
            // Pop-up redesign 2026-12-19 (owner): round icon buttons with ONE word under them, side by side (names kept for tests)
            Button exit = TopIconAction(panel, ExitName, "Exit", ToyKit.Get("icon_exit"), 3, y, QuitGame, -150f, out float used);
            exit.GetComponent<A11yLabel>().Text = "Exit game";
            Button stay = TopIconAction(panel, StayName, "Stay", Glyphs.Check, 1, y, CloseExitPopup, 150f, out used);
            stay.GetComponent<A11yLabel>().Text = "Stay in the game";
            y += used + pad;
            PopupShell.Size(panel, W, y, firstChild, top, 0f);
            PopupShell.SetBack(exitPopup, CloseExitPopup);
        }

        /// <summary>
        /// A <see cref="ToyKit.PopupIconAction"/> placed from the panel TOP (the content-sized pop-ups here stack their rows downwards from the title): the round button with its
        /// word under it, <paramref name="topY"/> below the panel top. <paramref name="used"/> = the height taken (button + caption strip). Falls back to the text button when the icon is missing.
        /// </summary>
        static Button TopIconAction(Transform panel, string name, string caption, Sprite icon, int role, float topY, Action action, float x, out float used, float size = 150f)
        {
            Button b = ToyKit.PopupIconAction(panel, name, caption, icon, role, 0f, action, x, size);
            var rt = (RectTransform)b.transform;
            float h = rt.sizeDelta.y;
            UiKit.Place(rt, new Vector2(0.5f, 1f), new Vector2(x, -topY), rt.sizeDelta);
            Transform cap = panel.Find(name + "Caption");
            if (cap != null)
            {
                var crt = (RectTransform)cap;
                UiKit.Place(crt, new Vector2(0.5f, 1f), new Vector2(x, -(topY + h)), crt.sizeDelta);
                h += ToyKit.PopupCaptionH;
            }
            used = h;
            return b;
        }

        void CloseExitPopup()
        {
            if (exitPopup == null) return;
            exitPopup.gameObject.SetActive(false);   // gone for TopOverlay at once (Destroy happens at the end of the frame)
            Destroy(exitPopup.gameObject);
            exitPopup = null;
        }

        void QuitGame()
        {
            if (QuitApp != null) QuitApp();
            else SafeExit.Quit();   // crash fix 2026-12-19: ends the process before Unity shuts down (see SafeExit)
        }
    }
}
