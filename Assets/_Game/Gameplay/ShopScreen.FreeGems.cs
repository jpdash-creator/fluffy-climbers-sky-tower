using FluffyClimbers.Economy;
using FluffyClimbers.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The "Free gems" card of the Gems and Coins page (ads review 2026-12-19, placement shop_free_gems): one centred card above "No Ads" with the gem icon, "+2 gems per ad, N left today" and a green
    /// button with the Ads icon and the word FREE. At most <see cref="ShopAdRewards.DailyCap"/> ads a day, <see cref="ShopAdRewards.GemsPerAd"/> gems each. The card exists only when this
    /// placement has an ad unit (a release build with the placeholder id shows no card) or Remove Ads is owned (the reward is then given without an ad, still capped).
    /// </summary>
    public sealed partial class ShopScreen
    {
        public const string FreeGemsCardName = "FreeGemsCard";
        public const string FreeGemsButtonName = "FreeGemsWatch";
        bool freeGemsBusy;
        RectTransform freeGemsBanner;   // the scroll target of FreeGemsSection (null while the card is not offered)

        /// <summary>True when the card is offered: an ad unit is set for the placement, or ads are removed.</summary>
        public static bool FreeGemsOffered { get { return AdGate.Removed || AdsConfig.RewardedUnitId(AdPlacements.ShopFreeGems) != null; } }

        void BuildFreeGemsSection(RectTransform pageList)
        {
            if (!FreeGemsOffered) return;
            int left = progress.ShopAdGemsLeftToday;
            if (left > 0) AdGate.Preload(AdPlacements.ShopFreeGems);   // starts the ad load now, so the button works when tapped
            freeGemsBanner = ShopChrome.SectionBanner(pageList, "Free gems");
            float titleH = UiText.LinesH(UiKit.MinBodyTextPx, 2) + 6f;
            float bodyH = UiText.LinesH(UiKit.MinBodyTextPx, 2) + 6f;
            const float iconSize = 150f;
            float cardH = PileTop + iconSize + 4f + titleH + bodyH + 12f + StripH + 9f;

            RectTransform row = UiKit.Rect(pageList, "FreeGemsGrid");
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = cardH + CardGap;

            RectTransform crt = ShopChrome.Card(row, FreeGemsCardName, ShopChrome.FrameColor.Gold);
            crt.anchorMin = new Vector2(0.5f - AdsCardWidthFraction * 0.5f, 1f);
            crt.anchorMax = new Vector2(0.5f + AdsCardWidthFraction * 0.5f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0f, cardH);

            ShopKit.PriceStrip(crt, "Fill", StripH);

            Image icon = UiKit.AddImage(crt, "FreeGemsIcon", ToyKit.Get("icon_gem"), Color.white);   // decorative: the title says it
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UiKit.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -PileTop), new Vector2(iconSize, iconSize));

            Text title = UiKit.AddText(crt, "Title", "Free gems", 46, Theme.Ink, TextAnchor.MiddleCenter, true);
            UiText.Plain(title);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            UiText.Shrink(title, 46);
            RectTransform trt = title.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f); trt.pivot = new Vector2(0.5f, 1f);
            float top = PileTop + iconSize + 4f;
            trt.offsetMin = new Vector2(8f, -(top + titleH)); trt.offsetMax = new Vector2(-8f, -top);

            string bodyText = left > 0 ? "+" + ShopAdRewards.GemsPerAd + " gems per ad, " + left + " left today" : "Back tomorrow";
            Text body = UiKit.AddText(crt, "Body", bodyText, 38, Theme.Ink, TextAnchor.MiddleCenter, true);
            UiText.Plain(body);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            UiText.Shrink(body, 38);
            RectTransform brt = body.rectTransform;
            brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(1f, 1f); brt.pivot = new Vector2(0.5f, 1f);
            float bTop = top + titleH;
            brt.offsetMin = new Vector2(8f, -(bTop + bodyH)); brt.offsetMax = new Vector2(-8f, -bTop);

            string a11y = left > 0 ? "Watch an ad for " + ShopAdRewards.GemsPerAd + " free gems, " + left + " left today" : "Free gems, none left today, back tomorrow";
            Button watch = BottomButton(crt, FreeGemsButtonName, 1, ToyKit.AdsIcon, left > 0 ? "FREE" : "Done", a11y, TapFreeGems, 9f + 11f, 22f);
            if (left <= 0)
            {
                Image bi = watch.GetComponent<Image>();
                if (bi != null) bi.color = new Color(0.62f, 0.62f, 0.62f, 0.9f);   // dimmed, still tappable: the tap says why
            }
        }

        /// <summary>Taps the Free gems button: the rewarded ad, then the gems (capped per day) and a small confirmation. No ad ready, or the cap reached, says so and keeps the page as it is.</summary>
        public void TapFreeGems()
        {
            if (freeGemsBusy) return;
            if (progress.ShopAdGemsLeftToday <= 0) { Info("Back tomorrow", "You have used today's free gems. More are waiting tomorrow."); return; }
            if (!AdGate.IsRewardedReady(AdPlacements.ShopFreeGems)) { Info("Ad not ready", RunHud.AdNotReadyText); return; }
            freeGemsBusy = true;
            AdGate.ShowRewarded(AdPlacements.ShopFreeGems, granted =>
            {
                freeGemsBusy = false;
                if (screen == null) return;          // left the shop while the ad was up
                if (!granted) return;                // early close or error: nothing is paid, the button stays
                int gems = progress.ClaimShopAdGems();
                RefreshWallet();
                RebuildKeepScroll();
                if (gems > 0) Info("Free gems", "+" + gems + " gems added.");
            });
        }
    }
}
