using System;
using FluffyClimbers.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The generic purchase flow of every shop screen (UI-9): the confirm pop-up, the "not enough" answer, the info pop-up and the store purchase with its standard pending, failed
    /// and unavailable answers, plus the one success sound (DEC-4). The product specifics are hooks: the message texts, the label of the buy button, the grant callback (money
    /// is granted by the caller's <c>apply</c> function, never here) and where "get more" leads (<see cref="Popups.OpenGems"/>). The only shared state is <see cref="PurchaseGate"/>.
    /// Menu screens only: no per-frame code. Can move to a core assembly with PurchaseGate and IPaymentService.
    /// </summary>
    public static class Purchases
    {
        /// <summary>
        /// What the flow needs from the screen that hosts it: the shared modal pop-up (title, body, panel height; buttons by label, primary or not, and y from the panel bottom) and
        /// the place where the player gets more of the premium currency. Each member is optional; the flow does nothing it has no hook for.
        /// </summary>
        public sealed class Popups
        {
            public Action<string, string, float> OpenPopup;
            public Func<string, bool, float, Action, Button> PopupButton;
            public Action ClosePopup;
            /// <summary>Takes the player to where more premium currency (gems) is sold (the shop's Gems tab). Null = no such place (hosts without a shop).</summary>
            public Action OpenGems;
        }

        /// <summary>The sound of every successful purchase (DEC-4).</summary>
        public static void PlaySuccess()
        {
            UiHooks.Play(Sfx.PowerUp);
        }

        /// <summary>A message pop-up: title, body and one OK button (<paramref name="okY"/> up from the bottom).</summary>
        public static void Info(Popups p, string title, string body, float height = 860f, float okY = 60f)
        {
            if (p == null || p.OpenPopup == null) return;
            p.OpenPopup(title, body, height);
            if (p.PopupButton != null) p.PopupButton("OK", false, okY, p.ClosePopup);
        }

        /// <summary>
        /// The confirmation before a purchase: <paramref name="body"/> says what is bought and for how much, the primary button (<paramref name="buyLabel"/>) runs
        /// <paramref name="onBuy"/> (the grant hook), "Cancel" closes. Nothing is charged here.
        /// </summary>
        public static void Confirm(Popups p, string title, string body, string buyLabel, Action onBuy, float height = 1180f, string priceIcon = null, string priceText = null)
        {
            if (p == null || p.OpenPopup == null || p.PopupButton == null) return;
            p.OpenPopup(title, body, height);
            Button buy = p.PopupButton(buyLabel, true, 230f, onBuy);
            // Owner 2026-12-19: a price confirm shows the currency icon and the number (a11y label keeps the full words); without a number the button stays as the host made it.
            if (buy != null && !string.IsNullOrEmpty(priceIcon) && !string.IsNullOrEmpty(priceText)) PriceButton(buy, priceIcon, priceText, buyLabel);
            p.PopupButton("Cancel", false, 60f, p.ClosePopup);
        }

        /// <summary>
        /// Turns a kit button into a green "icon + number" price button (like the gem revive button): the currency icon at the left, the number as the text, the GameObject name unchanged,
        /// <paramref name="a11y"/> as the full spoken action ("Buy for 400 gems"). Used by every confirm and offer pop-up (owner 2026-12-19).
        /// </summary>
        public static void PriceButton(Button b, string iconName, string priceText, string a11y)
        {
            IconTextButton(b, ToyKit.Get(iconName), priceText, a11y);
        }

        /// <summary>The same icon-at-the-left plus short text look with any sprite (the green tick with "Claim" on the reward cards). Keeps the name; sets the spoken label.</summary>
        public static void IconTextButton(Button b, Sprite icon, string priceText, string a11y)
        {
            if (b == null) return;
            A11yLabel al = b.GetComponent<A11yLabel>();
            if (al == null) al = b.gameObject.AddComponent<A11yLabel>();
            al.Text = a11y;
            Image bg = b.GetComponent<Image>();
            if (bg != null) bg.sprite = ToyKit.Button(1);   // green
            RectTransform brt = (RectTransform)b.transform;
            float h = brt.rect.height > 1f ? brt.rect.height : brt.sizeDelta.y;
            if (h < 1f) h = 130f;
            Text t = b.GetComponentInChildren<Text>();
            if (t != null)
            {
                t.text = priceText;
                var tr = (RectTransform)t.transform;
                tr.offsetMin = new Vector2(h * 0.78f, tr.offsetMin.y);
                tr.offsetMax = new Vector2(-16f, tr.offsetMax.y);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Truncate;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 30;
                t.resizeTextMaxSize = 52;
            }
            if (icon != null)
            {
                Image ic = UiKit.AddImage(b.transform, "Icon", icon, Color.white);
                ic.raycastTarget = false;
                RectTransform r = ic.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = new Vector2(h * 0.42f, 0f);
                r.sizeDelta = new Vector2(h * 0.56f, h * 0.56f);
            }
        }

        /// <summary>
        /// "Not enough coins" style answer: what is needed and what the player has, a hint line, an optional primary button to get more (<paramref name="getLabel"/> and
        /// <paramref name="onGet"/>, which close the pop-up themselves) and Close. Nothing is charged.
        /// </summary>
        public static void NotEnough(Popups p, string currency, int price, int have, string hint, string getLabel, Action onGet)
        {
            if (p == null || p.OpenPopup == null) return;
            p.OpenPopup("Not enough " + currency, "You need " + UiNumber.Full(price) + " " + currency + " and have " + UiNumber.Full(have) + ".\n" + hint, 1180f + ToyKit.PopupCaptionH);   // the strip under the icon button for its word
            if (p.PopupButton == null) return;
            if (onGet != null)
            {
                Button get = p.PopupButton(getLabel, true, 230f + ToyKit.PopupCaptionH, onGet);
                Sprite coin = currency == "coins" ? ToyKit.Get("icon_coin") : ToyKit.Get("icon_gem");
                if (get != null && coin != null)
                {
                    // Owner 2026-12-19: the currency icon with ONE word under it instead of the wide text button (same name and action).
                    Transform panel = get.transform.parent;
                    get.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(get.gameObject);
                    ToyKit.PopupIconAction(panel, getLabel, getLabel, coin, 1, 230f + ToyKit.PopupCaptionH, onGet);
                }
            }
            p.PopupButton("Close", false, 60f, p.ClosePopup);
        }

        /// <summary>
        /// Too few gems (DEC-2): always takes the player to the Gems tab, from every shop screen, chest page, bundle and timer offer. A host with no Gems tab gets the plain
        /// "Not enough gems" answer instead, so the player is never left without an explanation.
        /// </summary>
        public static void TooFewGems(Popups p, int price, int have)
        {
            if (p == null) return;
            if (p.OpenGems != null)
            {
                if (p.ClosePopup != null) p.ClosePopup();
                p.OpenGems();
                return;
            }
            NotEnough(p, "gems", price, have, "Open the Gems tab in the shop to get more.", null, null);
        }

        /// <summary>The answer of a store purchase to show the player; <see cref="Granted"/> is true only when the content was added now (plays the success sound).</summary>
        public sealed class StoreReply
        {
            public string Title, Text;
            public bool Granted;
        }

        /// <summary>
        /// A real store purchase for <paramref name="productId"/> through <paramref name="pay"/>, guarded by <see cref="PurchaseGate"/> (a second tap, also from a rebuilt screen, is ignored;
        /// returns false then). On success <paramref name="apply"/> grants and saves, once per transaction, and returns the reply to show (it sets <c>r.Reject</c> when the content could not be
        /// added, so the store refunds). A cancel shows nothing; pending, failed and unavailable get the standard answers (<paramref name="pendingText"/> is the product's own sentence).
        /// <paramref name="done"/> runs on the main thread with the reply; the grant never depends on it (the screen may be gone when the store answers).
        /// </summary>
        public static bool Store(IPaymentService pay, string productId, Func<PurchaseResult, StoreReply> apply, string pendingText, Action<StoreReply> done)
        {
            if (PurchaseGate.IsPending) return false;
            pay.Initialize();
            return PurchaseGate.Run(pay, productId, r =>
            {
                StoreReply reply;
                if (r.Status == PurchaseStatus.Success) reply = apply(r);
                else if (r.Status == PurchaseStatus.Cancelled) return;
                else if (r.Status == PurchaseStatus.Pending) reply = new StoreReply { Title = "Purchase pending", Text = pendingText };
                else reply = new StoreReply
                {
                    Title = "Purchase failed",
                    Text = r.Status == PurchaseStatus.Unavailable ? "The store is not available right now. Check your connection and try again." : "The purchase did not go through. You were not charged."
                };
                if (reply.Granted) PlaySuccess();
                if (done != null) done(reply);
            });
        }

        /// <summary>The standard answer of <see cref="StoreReply"/> when the content could not be added: the purchase is rejected (refunded by the store).</summary>
        public static StoreReply Rejected(PurchaseResult r, string title, string text)
        {
            r.Reject = true;
            return new StoreReply { Title = title, Text = text };
        }
    }
}
