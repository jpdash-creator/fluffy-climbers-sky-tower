using System;
using System.Collections;
using FluffyClimbers.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Asking to be allowed to send notifications (owner 2026-12-12; rules in <see cref="NotificationAsk"/>). Only on Home and only when nothing else is open: no login, hero
    /// reveal, sign-in notice, forced update, help or review card. The two own cards are built like the sign-in notice, so the Back button is "Not now".
    /// </summary>
    public sealed partial class MetaController
    {
        public const string NotifyYesName = "NotifyYes", NotifyNotNowName = "NotifyNotNow";
        public const string NotifyCardTitle = "Momo asks", NotifyCardBody = "Want Momo to tell you about free gifts and deals?";
        public const string NotifySettingsTitle = "Momo asks again", NotifySettingsBody = "Want Momo to tell you about free gifts and deals? Turn on notifications in your phone settings.";

        /// <summary>Levels won at the last ask of this app session: one visit to Home never brings two asks in a row.</summary>
        static int askedAtWins = -1;

        public static void ResetNotificationAsksForTests() { askedAtWins = -1; }

        /// <summary>Called when Home is shown.</summary>
        void MaybeAskNotifications()
        {
            if (NotificationService.Device == null || progress == null) return;
            StartCoroutine(AskWhenIdle(screenRoot));
        }

        IEnumerator AskWhenIdle(RectTransform home)
        {
            var wait = new WaitForSecondsRealtime(0.75f);
            int quiet = 0;
            while (home != null && home == screenRoot)
            {
                yield return wait;
                if (home == null || home != screenRoot) yield break;
                quiet = NotificationBlocked() ? 0 : quiet + 1;
                if (quiet < 2) continue;   // two quiet looks in a row: a card that follows another one gets its turn first
                AskNotificationsNow();
                yield break;
            }
        }

        bool NotificationBlocked()
        {
            return popup != null || TopOverlay() != null || CurrentHelp != null || (helpArmed && GameSettings.Help)
                || UpdateGate.Checking || UpdateGate.Required == true || ReviewService.Pending;
        }

        /// <summary>Makes the ask that is due, if any.</summary>
        public void AskNotificationsNow()
        {
            int wins = progress.LevelsWonCount();
            if (askedAtWins == wins) return;
            NotificationAskKind kind = NotificationService.DueAsk(wins);
            if (kind == NotificationAskKind.None) return;
            askedAtWins = wins;
            if (kind == NotificationAskKind.SystemBox)
            {
                NotificationService.AskSystem(false, CountNotificationAsk);   // counted only once the player answered: a box that never appeared is asked again
                return;
            }
            CountNotificationAsk();
            if (kind == NotificationAskKind.MomoCard) ShowNotificationCard(NotifyCardTitle, NotifyCardBody, "Yes", NotificationService.AskSystem);
            else ShowNotificationCard(NotifySettingsTitle, NotifySettingsBody, "Open settings", NotificationService.OpenSettings);
        }

        static void CountNotificationAsk() { NotificationService.AsksDone = NotificationService.AsksDone + 1; }

        bool shownNotificationSwitch;

        /// <summary>Settings shows whether notifications really come through; it is rebuilt when that changes under it.</summary>
        void WatchNotificationSwitch()
        {
            shownNotificationSwitch = NotificationService.SwitchOn;
            NotificationService.Changed = () =>
            {
                if (this != null && CurrentScreen == "Settings" && popup == null && NotificationService.SwitchOn != shownNotificationSwitch) ShowSettings();
            };
        }

        void ShowNotificationCard(string title, string body, string yesLabel, Action yes)
        {
            ClosePopup();
            RectTransform root = UiKit.Rect(canvas.transform, LoginScreen.ConflictRootName);
            UiKit.Stretch(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.8f);
            popup = root;

            const float W = 860f, pad = 40f, momoSize = 220f;
            float btnH = Mathf.Max(130f, UiKit.MinTouchRef);
            RectTransform panel = UiKit.BuildPopupFrame(root, title, art, new Vector2(W, 800f), null);
            float y = LeaderboardScreen.FitPopupTitle(panel);
            Sprite momoHead = ToyKit.Get("icon_heroes");
            if (momoHead != null)
            {
                Image head = UiKit.AddImage(panel, "Momo", momoHead, Color.white);
                head.preserveAspect = true;
                head.raycastTarget = false;
                UiKit.Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(momoSize, momoSize));
                y += momoSize + 20f;
            }
            Text text = UiKit.AddText(panel, "Body", body, 44, Color.white, TextAnchor.UpperCenter);
            UiKit.OnPanel(text);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            UiKit.Place((RectTransform)text.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(W - 2f * pad, 100f));
            float bodyH = Mathf.Ceil(text.preferredHeight) + RewardsScreen.LineH(44) * 0.5f;
            ((RectTransform)text.transform).sizeDelta = new Vector2(W - 2f * pad, bodyH);
            y += bodyH + 24f;

            var size = new Vector2(700f, btnH);
            Button ok = UiKit.AddButton(panel, NotifyYesName, yesLabel, ToyKit.Button(1), Color.white, size, () => { ClosePopup(); yes(); }, 46);
            UiKit.Place((RectTransform)ok.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), size);
            y += btnH + 16f;
            Button later = UiKit.AddButton(panel, NotifyNotNowName, LeaderboardConsentPopup.NotNowLabel, ToyKit.Button(0), Color.white, size, ClosePopup, 46);
            UiKit.Place((RectTransform)later.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), size);
            y += btnH + pad;
            panel.sizeDelta = new Vector2(W, y);
            root.gameObject.AddComponent<GoogleConnectPrompt.BackKey>().OnBack = ClosePopup;
        }
    }
}
