using System;
using System.Collections;
using FluffyClimbers.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Asking to be allowed to send notifications (owner 2026-12-17; rules in <see cref="NotificationAsk"/>: once a day for 7 days). Only on Home and only when nothing else is
    /// open: no hero reveal, forced update, help or review card. Android's box first; a refusal, or no box, shows the card that points to the bell in Settings.
    /// </summary>
    public sealed partial class MetaController
    {
        public const string NotifyOkName = "NotifyOk";
        public const string NotifyCardTitle = "Notifications are off", NotifyCardBody = "You can turn them on any time with the bell icon in Settings.";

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

        /// <summary>Makes today's ask, if one is due.</summary>
        public void AskNotificationsNow()
        {
            DateTime now = DateTime.Now;
            NotificationAskKind kind = NotificationService.DueAsk(now);
            if (kind == NotificationAskKind.None) return;
            NotificationService.MarkAsked(now);
            if (kind == NotificationAskKind.BellCard) { ShowNotificationCard(); return; }
            RectTransform home = screenRoot;
            NotificationService.AskSystem(false, answer =>
            {
                if (answer == PermissionAnswer.Allowed) return;
                if (this == null || home == null || home != screenRoot || popup != null) return;   // the player has moved on: never put the card over something else
                ShowNotificationCard();
            });
        }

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

        void ShowNotificationCard()
        {
            ClosePopup();
            RectTransform root = PopupShell.NewLayer(canvas.transform, PopupShell.DimStrong, LoginScreen.ConflictRootName);
            popup = root;

            const float W = 860f, pad = 40f, momoSize = 220f;
            float btnH = Mathf.Max(130f, UiKit.MinTouchRef);
            RectTransform panel = UiKit.BuildPopupFrame(root, NotifyCardTitle, art, new Vector2(W, 800f), null);
            int firstChild = panel.childCount;
            float y = LeaderboardScreen.FitPopupTitle(panel);
            float top = y;
            Sprite momoHead = ToyKit.Get("icon_bell");
            if (momoHead != null)
            {
                Image head = UiKit.AddImage(panel, "Momo", momoHead, Color.white);
                head.preserveAspect = true;
                head.raycastTarget = false;
                UiKit.Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(momoSize, momoSize));
                y += momoSize + 20f;
            }
            Text text = UiKit.AddText(panel, "Body", NotifyCardBody, 44, Color.white, TextAnchor.UpperCenter);
            UiKit.OnPanel(text);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            UiKit.Place((RectTransform)text.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(W - 2f * pad, 100f));
            float bodyH = Mathf.Ceil(text.preferredHeight) + RewardsScreen.LineH(44) * 0.5f;
            ((RectTransform)text.transform).sizeDelta = new Vector2(W - 2f * pad, bodyH);
            y += bodyH + 24f;

            // 2026-12-19 pop-up redesign (owner): the standard round green tick, no caption
            btnH = Mathf.Max(150f, btnH);
            var size = new Vector2(btnH, btnH);
            Button ok = ToyKit.IconButton(panel, NotifyOkName, "OK", 1, Glyphs.Check, size, ClosePopup, 0.56f);
            UiKit.Place((RectTransform)ok.transform, new Vector2(0.5f, 1f), new Vector2(0f, -y), size);
            y += btnH + pad;
            PopupShell.Size(panel, W, y, firstChild, top, 0f);
            PopupShell.SetBack(root, ClosePopup);
        }
    }
}
