using FluffyClimbers.Economy;
using FluffyClimbers.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>Home screen buttons (Bug List 1, B1.a to B1.e): one end-to-end Play icon button and the Settings button just above it.</summary>
    public sealed partial class MetaController
    {
        /// <summary>Gap to the screen (safe area) edges and between the stacked buttons, reference px. The side margin is the normal 16 dp-ish 16 units used by every screen.</summary>
        const float HomeSideMargin = 16f, HomeBottomMargin = 24f, HomeGap = 16f;
        const float HomePlayHeight = 170f, HomeSettingsSize = 150f;
        /// <summary>Distance from the screen bottom to the underside of the Settings button (Play height + margins).</summary>
        const float HomeSettingsBottom = HomeBottomMargin + HomePlayHeight + HomeGap;

        /// <summary>Play: a green icon-only button across the whole safe width (minus the side margins) at the bottom; Settings: a blue plate with the gear above it at the right.</summary>
        void AddHomeButtons()
        {
            float h = Mathf.Max(HomePlayHeight, UiKit.MinTouchRef);
            Button play = ToyKit.IconButton(screen, "Play", "Play", 1, ToyKit.Get("icon_play"), new Vector2(900f, h), ShowMap, 0.6f);
            var prt = (RectTransform)play.transform;
            prt.anchorMin = new Vector2(0f, 0f);
            prt.anchorMax = new Vector2(1f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.offsetMin = new Vector2(HomeSideMargin, HomeBottomMargin);
            prt.offsetMax = new Vector2(-HomeSideMargin, HomeBottomMargin + h);
            RenameGlyphToIcon(play);

            float s = Mathf.Max(HomeSettingsSize, UiKit.MinTouchRef);
            Button settings = ToyKit.IconButton(screen, "Settings", "Settings", 2, ToyKit.Get("icon_settings"), new Vector2(s, s), ShowSettings, 0.62f);
            var srt = (RectTransform)settings.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(1f, 0f);
            srt.sizeDelta = new Vector2(s, s);
            srt.anchoredPosition = new Vector2(-HomeSideMargin, HomeBottomMargin + h + HomeGap);
            RenameGlyphToIcon(settings);
            AddHomeDailyAdButton(s, h);
        }

        public const string HomeDailyAdName = "DailyAd", HomeDailyAdCaptionName = "DailyAdCaption";
        public const string HomeFreeGemsName = "FreeGems", HomeFreeGemsCaptionName = "FreeGemsCaption";
        /// <summary>Owner 2026-12-20: width of the caption rows of the left column (the button is centred under its caption), height of a caption row and the gap between a caption and the button above it.</summary>
        const float HomeCaptionW = 330f, HomeCaptionH = 48f, HomeCaptionGap = 4f, HomeFreeStackGap = 20f;
        /// <summary>Y of the top of the Settings button (the bundle timer sits above it on the right).</summary>
        public static float HomeSettingsTop() { return HomeSettingsBottom + Mathf.Max(HomeSettingsSize, UiKit.MinTouchRef); }

        /// <summary>
        /// Owner 2026-12-20: the left column of Home, bottom to top: the "Free power-up" button (same bottom as Settings) with its caption above, a gap, the "Free gems" button with its caption above. Each button is
        /// centred under its caption (the caption box starts at the left margin). A claimed or unavailable item is left out with its caption and the others drop down, so the column never has a hole.
        /// Both open Rewards on the Daily tab; the ads start loading now so they are ready when it opens.
        /// </summary>
        void AddHomeDailyAdButton(float size, float playHeight)
        {
            if (progress == null) return;
            bool power = !progress.DailyAdPowerUpClaimed && (AdGate.Removed || AdsConfig.IsConfigured);
            bool gems = FreeGemsAd.Available(progress);
            float y = HomeBottomMargin + playHeight + HomeGap;
            float step = size + HomeCaptionGap + HomeCaptionH + HomeFreeStackGap;
            if (power)
            {
                AdGate.Preload(AdPlacements.DailyPowerUp);
                AddHomeFreeItem(HomeDailyAdName, HomeDailyAdCaptionName, "Free power-up", "Free power-up, watch an ad", ToyKit.AdsIcon, size, y);
                y += step;
            }
            if (gems)
            {
                AdGate.Preload(AdPlacements.ShopFreeGems);
                Sprite gem = ToyKit.Get("icon_gem");
                AddHomeFreeItem(HomeFreeGemsName, HomeFreeGemsCaptionName, "Free gems", "Free gems, watch an ad", gem != null ? gem : ToyKit.AdsIcon, size, y);
            }
        }

        void AddHomeFreeItem(string name, string captionName, string caption, string label, Sprite icon, float size, float y)
        {
            Button b = ToyKit.IconButton(screen, name, label, 1, icon, new Vector2(size, size), () => ShowRewards(RewardTab.Daily), 0.62f);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(HomeSideMargin + (HomeCaptionW - size) * 0.5f, y);   // centred under the caption
            RenameGlyphToIcon(b);
            Text cap = UiKit.AddText(screen, captionName, caption, 36, Color.white, TextAnchor.MiddleCenter, true);
            cap.raycastTarget = false;
            cap.horizontalOverflow = HorizontalWrapMode.Overflow;
            var crt = cap.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0f, 0f);
            crt.pivot = new Vector2(0f, 0f);
            crt.sizeDelta = new Vector2(HomeCaptionW, HomeCaptionH);
            crt.anchoredPosition = new Vector2(HomeSideMargin, y + size + HomeCaptionGap);
        }

        /// <summary>The painted symbol on a plate button is called "Icon" (the final OpenArt art can replace the sprite without code changes).</summary>
        static void RenameGlyphToIcon(Button b)
        {
            Transform g = b != null ? b.transform.Find("Glyph") : null;
            if (g != null) g.name = "Icon";
        }
    }
}
