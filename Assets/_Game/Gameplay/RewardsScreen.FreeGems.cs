using System;
using System.Collections.Generic;
using FluffyClimbers.Economy;
using FluffyClimbers.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// "Free gems" card of the Daily tab (owner 2026-12-20; it left the Shop): sits to the right of the Free power-up card on the same row, with EXACTLY the same height.
    /// Bold header, one smaller italic line ("+2 gems per ad, 3 left today", "Back tomorrow" when none is left) and a small green FREE pill at the bottom; the whole card is the button. At most
    /// <see cref="ShopAdRewards.DailyCap"/> ads a day, <see cref="ShopAdRewards.GemsPerAd"/> gems each (placement <see cref="AdPlacements.ShopFreeGems"/>, key kept). The card is not drawn
    /// while <see cref="FreeGemsAd.Offered"/> is false; the Free power-up card then takes the whole row.
    /// This file also holds the row helpers both cards share (<see cref="NewFreeCard"/>, <see cref="AddFreePill"/>, <see cref="LayoutFreeRow"/>).
    /// </summary>
    public sealed partial class RewardsScreen
    {
        public const string FreeGemsCardName = "DailyFreeGemsCard";
        public const string FreeGemsButtonName = "DailyFreeGemsButton";
        const string GemsBackTomorrow = "Back tomorrow";

        /// <summary>Card metrics (canvas units): inner side padding, top padding, gap header to note, gap note to pill, bottom padding, gap between the two cards; the note is smaller (owner 2026-12-20) but never below 30.</summary>
        const float FreePadX = 8f, FreePadTop = 6f, FreeTitleGap = 6f, FreeBtnGap = 2f, FreePadBot = 16f, FreeCardGap = 10f, FreePillMinH = 66f;
        const int FreeNotePx = 30, FreeNoteMinPx = 30, FreeTitleMinPx = 36;

        Text freeGemsBody;
        bool freeGemsBusy;

        /// <summary>The pieces of one Free card, so the row layout can measure and place them. Owner 2026-12-20: the WHOLE card is the button (<see cref="Button"/> stretches over it and holds the texts and the pill as children).</summary>
        sealed class FreeCardParts
        {
            public RectTransform Card, Pill;
            public Text Title, Note;
            public Button Button;
            public string[] Alts;
            public float PillH;
        }

        FreeCardParts BuildFreeGemsPart(RectTransform row)
        {
            int left = progress.ShopAdGemsLeftToday;
            bool none = left <= 0;
            bool adReady = !none && AdGate.IsRewardedReady(AdPlacements.ShopFreeGems);
            if (!none) AdGate.Preload(AdPlacements.ShopFreeGems);   // starts the ad load now, so the card works when tapped
            string note = none ? GemsBackTomorrow : "+" + ShopAdRewards.GemsPerAd + " gems per ad, " + left + " left today";
            string a11y = none ? "Free gems, none left today, back tomorrow"
                : "Watch an ad for " + ShopAdRewards.GemsPerAd + " free gems, " + left + " left today" + (adReady ? "" : ", not ready yet");
            var p = NewFreeCard(row, FreeGemsCardName, FreeGemsButtonName, "Free gems", note, none, a11y, TapFreeGems);
            freeGemsBody = p.Note;
            if (!none) p.Alts = new[] { RunHud.AdNotReadyText, AdHintNoReward };
            AddFreePill(p, none ? "Done" : "FREE", !none, !none && !adReady, none);
            return p;
        }

        /// <summary>
        /// One half-row card: plate, then the stretched button (name <paramref name="buttonName"/>, the whole card is the touch target, locked when <paramref name="done"/>) holding the bold header ("Title")
        /// and the smaller italic note ("Hint"). Texts and pill are children of the button, so the audit sees them as its own label (no overlap); they never take taps. Geometry: <see cref="LayoutFreeRow"/>.
        /// </summary>
        FreeCardParts NewFreeCard(RectTransform row, string cardName, string buttonName, string header, string note, bool done, string a11y, Action onClick)
        {
            var p = new FreeCardParts { Card = UiKit.Rect(row, cardName) };
            Image plate = Plate(p.Card, "Plate", "plate_cream", StateTint(done ? CardState.Done : CardState.Ready), CardCorner);
            UiKit.Stretch(plate.rectTransform);

            p.Button = UiKit.AddHitArea(p.Card, buttonName, a11y, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(UiKit.MinTouchPx, UiKit.MinTouchPx), onClick);
            UiKit.Stretch((RectTransform)p.Button.transform);   // the whole card
            if (done) p.Button.interactable = false;
            Transform host = p.Button.transform;

            p.Title = UiKit.AddText(host, "Title", header, BodyPx, UiKit.PanelInk, TextAnchor.MiddleCenter, true);   // bold display header at the usual size
            UiKit.OnPanel(p.Title);
            p.Title.horizontalOverflow = HorizontalWrapMode.Wrap;
            p.Title.verticalOverflow = VerticalWrapMode.Truncate;
            UiText.Shrink(p.Title, p.Title.fontSize);
            p.Title.resizeTextMinSize = Mathf.RoundToInt(FreeTitleMinPx);

            p.Note = UiKit.AddText(host, "Hint", note, FreeNotePx, UiKit.PanelInk, TextAnchor.MiddleCenter);
            p.Note.fontSize = Mathf.RoundToInt(FreeNotePx * UiKit.TextScale);   // AddText lifts to the 16 sp body size; these two notes are smaller on purpose (owner 2026-12-20)
            p.Note.fontStyle = FontStyle.Italic;
            UiKit.OnPanel(p.Note);
            p.Note.horizontalOverflow = HorizontalWrapMode.Wrap;
            p.Note.verticalOverflow = VerticalWrapMode.Truncate;
            UiText.Shrink(p.Note, p.Note.fontSize);
            p.Note.resizeTextMinSize = FreeNoteMinPx;
            return p;
        }

        /// <summary>The small green FREE pill (Ads icon + word) at the bottom centre of a card: a picture only (no raycast), the card is the button. <paramref name="dim"/> greys it (not ready, claimed).</summary>
        void AddFreePill(FreeCardParts p, string label, bool withIcon, bool dimNotReady, bool locked)
        {
            float pillH = Mathf.Max(FreePillMinH, Mathf.Ceil(UiText.FontPx(42f) * UiText.LineFactor) + 10f);
            p.PillH = pillH;
            Sprite sp = ToyKit.Button(1);
            Image img = UiKit.AddImage(p.Button.transform, "FreePill", sp, Color.white);
            img.raycastTarget = false;
            UiKit.StylePlate(img, sp, new Vector2(220f, pillH));
            p.Pill = img.rectTransform;
            Text t = UiKit.AddText(p.Pill, "Label", label, 42, UiKit.ButtonInk, TextAnchor.MiddleCenter, true);
            UiText.Plain(t);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            UiText.Shrink(t, t.fontSize);
            var tr = t.rectTransform;
            UiKit.Stretch(tr);
            if (withIcon) tr.offsetMin = new Vector2(pillH * 0.9f, 0f);   // room for the Ads icon at the left
            if (withIcon)
            {
                Image ic = UiKit.AddImage(p.Pill, "Icon", ToyKit.AdsIcon, Color.white);   // the Ads icon: the pill is never blank
                ic.raycastTarget = false;
                UiKit.Anchor(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(pillH * 0.5f, 0f), new Vector2(pillH * 0.56f, pillH * 0.56f));
            }
            if (locked || dimNotReady)
            {
                img.color = new Color(0.62f, 0.62f, 0.62f, 0.9f);
                t.color = new Color(0.10f, 0.06f, 0.14f, 0.85f);
            }
        }

        /// <summary>
        /// Sizes and places the cards of the Free row. ONE height for all of them: padding + header (one line) + the note (the tallest of every text a note can show, in both cards, at the real
        /// card width, one or two lines) + the small pill; the row has that fixed height and every card fills it, so the two cards are always equally tall (CUX-3) and nothing spills at 130 percent text.
        /// Two cards share the row with a small gap (left: Free power-up, right: Free gems); one card takes the whole row.
        /// </summary>
        void LayoutFreeRow(RectTransform row, List<FreeCardParts> parts)
        {
            int n = parts.Count;
            float cardW = (ListCardWidth() - (n - 1) * FreeCardGap) / n;
            float textW = Mathf.Max(1f, cardW - 2f * FreePadX);
            float pillH = 0f;
            float titleH = Mathf.Ceil(parts[0].Title.fontSize * UiText.WrapLineFactor);
            float noteOne = 0f, noteMeasured = 0f;
            for (int i = 0; i < n; i++)
            {
                FreeCardParts p = parts[i];
                pillH = Mathf.Max(pillH, p.PillH);
                noteOne = Mathf.Max(noteOne, Mathf.Ceil(p.Note.fontSize * UiText.WrapLineFactor));
                noteMeasured = Mathf.Max(noteMeasured, UiText.WrappedHeight(p.Note, p.Note.text, textW));
                if (p.Alts != null) for (int a = 0; a < p.Alts.Length; a++) noteMeasured = Mathf.Max(noteMeasured, UiText.WrappedHeight(p.Note, p.Alts[a], textW));
            }
            float noteH = Mathf.Min(noteOne * 2f, Mathf.Max(noteOne, noteMeasured));   // one line when everything fits on one, otherwise two (best fit shrinks the rest)
            float h = FreePadTop + titleH + FreeTitleGap + noteH + FreeBtnGap + pillH + FreePadBot;

            var le = row.GetComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = h;
            for (int i = 0; i < n; i++)
            {
                FreeCardParts p = parts[i];
                RectTransform c = p.Card;
                c.anchorMin = new Vector2(i / (float)n, 0f);
                c.anchorMax = new Vector2((i + 1) / (float)n, 1f);
                c.pivot = new Vector2(0.5f, 0.5f);
                c.offsetMin = new Vector2(i == 0 ? 0f : FreeCardGap * 0.5f, 0f);
                c.offsetMax = new Vector2(i == n - 1 ? 0f : -FreeCardGap * 0.5f, 0f);

                RectTransform trt = p.Title.rectTransform;
                trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f); trt.pivot = new Vector2(0.5f, 1f);
                trt.offsetMin = new Vector2(FreePadX, -(FreePadTop + titleH)); trt.offsetMax = new Vector2(-FreePadX, -FreePadTop);
                float noteTop = FreePadTop + titleH + FreeTitleGap;
                RectTransform nrt = p.Note.rectTransform;
                nrt.anchorMin = new Vector2(0f, 1f); nrt.anchorMax = new Vector2(1f, 1f); nrt.pivot = new Vector2(0.5f, 1f);
                nrt.offsetMin = new Vector2(FreePadX, -(noteTop + noteH)); nrt.offsetMax = new Vector2(-FreePadX, -noteTop);

                float pillW = Mathf.Max(pillH * 2f, Mathf.Min(220f, textW));
                UiKit.Anchor(p.Pill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, FreePadBot), new Vector2(pillW, pillH));
            }
        }

        /// <summary>Taps the Free gems button: the rewarded ad, then the gems (capped per day), the wallet and the cards are redrawn ("3 left" becomes "2 left") and the small reward card shows the gems. No ad ready says so in the card.</summary>
        public void TapFreeGems()
        {
            if (freeGemsBusy || progress.ShopAdGemsLeftToday <= 0) return;
            if (!AdGate.IsRewardedReady(AdPlacements.ShopFreeGems))
            {
                if (freeGemsBody != null) freeGemsBody.text = RunHud.AdNotReadyText;
                return;
            }
            freeGemsBusy = true;
            AdGate.ShowRewarded(AdPlacements.ShopFreeGems, granted =>
            {
                freeGemsBusy = false;
                if (root == null) return;   // left the screen while the ad was up
                if (!granted)
                {
                    if (freeGemsBody != null) freeGemsBody.text = AdHintNoReward;
                    return;
                }
                int gems = progress.ClaimShopAdGems();
                if (gems <= 0) { Render(true); return; }
                var outcome = new RewardClaimOutcome { Result = RewardClaimResult.Ok, Gems = gems };
                AfterClaim(outcome);   // wallet pills, sound, redraw (the cards show the new count) and the small reward card with the gems
            });
        }
    }
}
