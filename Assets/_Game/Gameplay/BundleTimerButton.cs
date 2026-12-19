using System;
using FluffyClimbers.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The daily bundle offer (docs/26 section 3, BundleSchedule): a round-ish button at the bottom-left above the tab bar with the bag icon, today's
    /// percent and the time left as mm:ss, shown on the home and world-map screens only while the offer runs (never during a run: this component only
    /// exists on those menu screens). A player who arrives mid-window sees the remaining time. A tap opens a popup with the bundle, its chips, the
    /// discounted price and a Buy button; the popup's X and its "Hide offer" button end today's offer. The popup belongs to the day it was opened on.
    ///
    /// Performance: Update adds one float per frame; everything else runs once per second. The countdown strings are cached as they are first shown,
    /// so a frame allocates nothing (the button text changes only when the whole second changes).
    /// Layout: a round-cornered plate of 220 px (about 80 dp) at the bottom LEFT, just above the tab bar (above the Shop tab), on the home and map screens:
    /// "30%" on top, the bag in the middle, mm:ss at the bottom, in three non-overlapping rows (they hold at 130 percent text).
    /// </summary>
    public sealed class BundleTimerButton : MonoBehaviour
    {
        const float W = 220f, H = 220f;

        /// <summary>Extra height of the timer button on the World Map screen only (canvas px): keeps it clear of the Meadow Springs pin and tag at the bottom of the map. PlanTags uses the same value.</summary>
        public const float MapLift = 300f;

        static readonly string[] Mmss = new string[BundleSchedule.DurationMinutes * 60 + 1];

        ProgressService progress;
        ArtCatalog art;
        ShopScreen.Host host;
        Action refreshWallet;
        GameObject buttonGo;
        Text timeText;
        Text popupTime;
        Text offText;
        A11yLabel buttonLabel;
        int popupDay;   // day number of the offer the open popup shows
        int shownPercent;
        int shown = -1;
        bool visible = true;
        float acc;

        /// <summary>Adds the button (hidden until an offer runs) to a menu screen. Safe to call on every screen build; the old screen's copy is destroyed with it.</summary>
        public static BundleTimerButton Attach(RectTransform screen, ProgressService progress, ArtCatalog art, ShopScreen.Host host, Action refreshWallet, bool visible = true, float bottomLift = 0f, bool homeRight = false, float homeBottom = 0f)
        {
            if (screen == null || progress == null) return null;
            RectTransform root = UiKit.Rect(screen, "BundleTimer");
            root.anchorMin = root.anchorMax = new Vector2(homeRight ? 1f : 0f, 0f);   // Home (owner 2026-12-20): bottom RIGHT, directly above the Settings button
            root.pivot = new Vector2(homeRight ? 1f : 0f, 0f);
            root.anchoredPosition = homeRight ? new Vector2(-16f, homeBottom) : new Vector2(16f, ToyKit.TabBarReserve + 8f + bottomLift);   // bottomLift: the world map raises it (MapLift) so it clears the Meadow Springs pin and tag
            root.sizeDelta = new Vector2(W, H);
            var t = root.gameObject.AddComponent<BundleTimerButton>();
            t.progress = progress;
            t.art = art;
            t.host = host;
            // DEC-2: too few gems goes to the shop's Gems tab; the Home and map host has no shop of its own, so the tap finds the meta controller (looked up on the tap only)
            if (host != null && host.OpenGemsTab == null) host.OpenGemsTab = () => { MetaController m = FindFirstObjectByType<MetaController>(); if (m != null) m.ShowShop(ShopScreen.TabGems); };
            t.refreshWallet = refreshWallet;
            t.visible = visible;
            t.Build(root);
            t.Refresh();
            return t;
        }

        /// <summary>"59:59" for a number of seconds (cached, 0 to the offer's 60 minutes).</summary>
        public static string FormatTime(int seconds)
        {
            int s = Mathf.Clamp(seconds, 0, Mmss.Length - 1);
            string text = Mmss[s];
            if (text == null)
            {
                text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
                Mmss[s] = text;
            }
            return text;
        }

        void Build(RectTransform root)
        {
            Button b = UiKit.AddButton(root, "BundleOffer", "", ToyKit.Button(0), Color.white, new Vector2(W, H), OpenOffer);
            b.GetComponent<Image>().raycastTarget = true;
            buttonLabel = b.GetComponent<A11yLabel>();
            UiKit.Stretch((RectTransform)b.transform);
            buttonGo = b.gameObject;

            Image bag = UiKit.AddImage(b.transform, "Bag", BundlesScreen.BagIcon(art), Color.white);
            bag.preserveAspect = true;
            UiKit.Place(bag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(72f, 72f));

            Text off = offText = UiKit.AddText(b.transform, "Off", "", 42, UiKit.PanelInk, TextAnchor.MiddleCenter, true);
            UiKit.OnPanel(off);
            off.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ort = (RectTransform)off.transform;
            ort.anchorMin = new Vector2(0f, 0f);
            ort.anchorMax = new Vector2(1f, 0f);
            ort.pivot = new Vector2(0.5f, 0f);
            ort.offsetMin = new Vector2(4f, 152f);
            ort.offsetMax = new Vector2(-4f, 218f);

            timeText = UiKit.AddText(b.transform, "Time", "00:00", 42, UiKit.PanelInk, TextAnchor.MiddleCenter, true);
            UiKit.OnPanel(timeText);
            timeText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var trt = (RectTransform)timeText.transform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 0f);
            trt.pivot = new Vector2(0.5f, 0f);
            trt.offsetMin = new Vector2(4f, 2f);
            trt.offsetMax = new Vector2(-4f, 68f);
        }

        void Update()
        {
            acc += Time.unscaledDeltaTime;
            if (acc < 1f) return;
            acc -= (int)acc;
            Refresh();
        }

        /// <summary>Shows or hides the button and updates the countdown, only when the whole second changed.</summary>
        void Refresh()
        {
            DateTime now = progress.BundleClock();
            int left = progress.TimerOfferSecondsLeft(now);
            if (left == shown) return;
            shown = left;
            bool on = visible && left > 0 && progress.CurrentTimerOffer(now) != null;
            if (buttonGo.activeSelf != on) buttonGo.SetActive(on);
            bool samePopup = popupTime != null && progress.TimerOfferDay(now) == popupDay;
            if (popupTime != null && !samePopup) UiKit.SetText(popupTime, FormatTime(0));
            if (!on) return;
            ShowPercent(progress.TimerOfferPercent(now));
            string t = FormatTime(left);
            UiKit.SetText(timeText, t);
            if (samePopup) UiKit.SetText(popupTime, t);
        }

        void ShowPercent(int percent)
        {
            if (percent == shownPercent) return;
            shownPercent = percent;
            UiKit.SetText(offText, percent + "%");
            buttonLabel.Text = "Special bundle offer, " + percent + " percent off. Opens the offer.";
        }

        // ---------------- the popup ----------------

        void Info(string title, string body)
        {
            Purchases.Info(host.Popups(), title, body, 860f, 60f);
        }

        /// <summary>Opens the offer popup (the button's tap; also called by the layout test).</summary>
        public void OpenOffer()
        {
            DateTime now = progress.BundleClock();
            BundleDef def = progress.CurrentTimerOffer(now);
            if (def == null)
            {
                shown = -1;
                Refresh();
                return;
            }
            popupDay = progress.TimerOfferDay(now);
            int price = progress.TimerOfferPrice(def, now);
            string title = progress.TimerOfferPercent(now) + "% OFF!";
            if (host.NewOverlay == null)
            {
                host.OpenPopup(title, def.Name + "\n" + BundlesScreen.Describe(def, ", ") + "\n" + BundleWorth.Text(def) + "\nNow " + UiNumber.Full(price) + " gems, was " + UiNumber.Full(def.PriceGems) + ".", 1180f);
                Purchases.PriceButton(host.PopupButton("Buy for " + UiNumber.Full(price) + " gems", true, 230f, Buy), "icon_gem", UiNumber.Full(price), "Buy for " + UiNumber.Full(price) + " gems");
                host.PopupButton("Close", false, 60f, () => { DismissPopupOffer(); host.ClosePopup(); });
                return;
            }

            RectTransform overlay = host.NewOverlay();
            // every row is placed from its real (text-scale aware) height, top to bottom, with 12 px gaps; the panel grows when the rows need it
            // The top band holds the "i" (left, 48 dp), the bag (middle, dropped on a short canvas) and the worth pill (right): they never overlap the name below.
            const float W = 780f, gap = 12f, bagTop = 190f, panelW = 860f, side = 56f;
            float bagSize = 150f;
            float canvasH = (overlay.rect.height > 1f ? overlay.rect.height : UiKit.CanvasSizeRef().y) * Mathf.Clamp01(UiKit.SafeAreaNormalized().height);   // the real overlay, the screen size before the first layout pass
            string worthText = BundleWorth.Text(def);   // worth at the LIST price, same as the normal card: the discount shows only in the cheaper gem price
            string wasText = "Was " + UiNumber.Full(def.PriceGems) + " gems. Ends in:";
            float bandH = Mathf.Max(bagSize, UiKit.MinTouchPx, BundlesScreen.WorthTextH(50f));
            float nameY = bagTop + bandH + gap, nameH = BundlesScreen.TextHeight(def.Name, 50f, W);
            float chipY = nameY + nameH + gap, chipH = BundlesScreen.ChipBlockHeight(BundlesScreen.ChipRows(def));   // the chips include the hero card icon with its "?"
            float wasY = chipY + chipH + gap, wasH = BundlesScreen.TextHeight(wasText, 44f, W);
            float leftY = wasY + wasH + 4f, leftH = BundlesScreen.TextHeight("00:00", 64f, W);
            // as tall as its content (a fixed minimum left a large empty area above the buttons, Final Bugs 2 #31)
            float panelH = leftY + leftH + 412f;
            if (panelH > canvasH * 0.96f)
            {
                // a short canvas (3:4) at large text: the decorative bag goes and the band shrinks to the 48 dp "i" row, everything below moves up so the panel still fits
                float shortBand = Mathf.Max(UiKit.MinTouchPx, BundlesScreen.WorthTextH(50f));
                float up = bandH - shortBand;
                bagSize = 0f; nameY -= up; chipY -= up; wasY -= up; leftY -= up; panelH -= up;
            }
            // 412 = the two buttons below (Buy up from 230, Hide offer up from 60) and a gap
            RectTransform panel = PopupFrame.Build(overlay, title, art, new Vector2(panelW, panelH), HideOffer);
            Transform closeX = panel.Find("CloseX");
            if (closeX != null) closeX.GetComponent<A11yLabel>().Text = "Close and end today's offer";

            int middleStart = panel.childCount;   // everything added from here to the buttons scrolls when the screen is too short
            if (bagSize > 0f)
            {
                Image bag = UiKit.AddImage(panel, "Bag", BundlesScreen.BagIcon(art), Color.white);
                bag.preserveAspect = true;
                UiKit.TopCentre(bag.rectTransform, bagTop, bagSize, bagSize);
            }

            // the same "i" as on the Bundles page (top left) and the worth pill (top right)
            BundlesScreen.AddInfoButton(panel, "BundleInfo", new Vector2(0f, 1f), new Vector2(side, -bagTop),
                "About " + def.Name + ": what is inside, the hero chance and the worth", () => BundlesScreen.ShowInfo(host, progress, art, def, price, OpenOffer));
            BundlesScreen.AddWorthText(panel, worthText, new Vector2(1f, 1f), new Vector2(-side, -bagTop), 300f, 50f);   // italic "Worth x2.1" in the font of the 50 px name

            Text name = UiKit.AddText(panel, "Name", def.Name, 50, UiKit.PanelInk, TextAnchor.MiddleCenter, true);
            UiKit.OnPanel(name);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiText.Shrink(name);
            UiKit.TopCentre((RectTransform)name.transform, nameY, W, nameH);

            BundlesScreen.AddChipsCentered(panel, def, art, panelW, chipY, true);   // the chip rows sit in the middle, not against the left edge

            Text was = UiKit.AddText(panel, "Was", wasText, 44, UiKit.PanelInk, TextAnchor.MiddleCenter);
            UiKit.OnPanel(was);
            was.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.TopCentre((RectTransform)was.transform, wasY, W, wasH);

            popupTime = UiKit.AddText(panel, "Left", FormatTime(progress.TimerOfferSecondsLeft(now)), 64, UiKit.PanelInk, TextAnchor.MiddleCenter, true);
            UiKit.OnPanel(popupTime);
            UiKit.TopCentre((RectTransform)popupTime.transform, leftY, W, leftH);

            ToyKit.ScrollPopupMiddle(overlay, panel, middleStart, bagTop - 6f, 372f);   // 372: clear of the Buy button (230 up from the bottom, 130 tall)
            Purchases.PriceButton(ToyKit.PopupAction(panel, "Buy for " + UiNumber.Full(price) + " gems", ToyKit.Button(1), Color.white, 230f, Buy), "icon_gem", UiNumber.Full(price), "Buy for " + UiNumber.Full(price) + " gems");
            float hideSize = Mathf.Max(130f, UiKit.MinTouchRef);   // owner 2026-12-19: Hide offer is the red cross (the spoken label keeps the words)
            Button hide = ToyKit.GlyphButton(panel, "Hide offer", "Hide offer", 3, Glyphs.Cross, new Vector2(hideSize, hideSize), HideOffer, false, 0.56f);
            UiKit.Place((RectTransform)hide.transform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(hideSize, hideSize));
        }

        void Buy()
        {
            DateTime now = progress.BundleClock();
            BundleDef def = progress.CurrentTimerOffer(now);
            if (def == null || progress.TimerOfferDay(now) != popupDay)   // a popup left open never buys another day's offer
            {
                host.CloseOverlay();
                Info("Offer ended", "This offer has ended.");
                shown = -1;
                Refresh();
                return;
            }
            int price = progress.TimerOfferPrice(def, now);
            if (progress.Gems < price)
            {
                host.CloseOverlay();
                Purchases.TooFewGems(host.Popups(), price, progress.Gems);   // DEC-2: to the Gems tab
                return;
            }
            CharacterSpec card;
            BundleResult r = progress.TryBuyTimerOffer(now, out card);
            host.CloseOverlay();
            BundlesScreen.ShowResult(host, refreshWallet, def, r, card, price);
            shown = -1;
            Refresh();
        }

        /// <summary>Ends today's offer, but only the one this popup shows.</summary>
        void DismissPopupOffer()
        {
            if (progress.TimerOfferDay(progress.BundleClock()) == popupDay) progress.DismissTimerOffer();
        }

        void HideOffer()
        {
            DismissPopupOffer();
            host.CloseOverlay();
            shown = -1;
            Refresh();
        }
    }
}
