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

        /// <summary>
        /// Ads review 2026-12-19: the free daily power-up ad sat on the Daily tab of Rewards and got 2 impressions in a week. While today's one is unclaimed (and ads work or are removed) Home shows an
        /// Ads icon button with the caption "Free power-up" left of Settings; a tap opens Rewards on the Daily tab, where the card plays the ad. It also starts loading that ad now, so it is ready when the card opens.
        /// </summary>
        void AddHomeDailyAdButton(float settingsSize, float playHeight)
        {
            if (progress == null || progress.DailyAdPowerUpClaimed) return;
            if (!AdGate.Removed && !AdsConfig.IsConfigured) return;
            AdGate.Preload(AdPlacements.DailyPowerUp);
            Button b = ToyKit.IconButton(screen, HomeDailyAdName, "Free power-up, watch an ad", 1, ToyKit.AdsIcon, new Vector2(settingsSize, settingsSize), () => ShowRewards(RewardTab.Daily), 0.62f);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(settingsSize, settingsSize);
            float y = HomeBottomMargin + playHeight + HomeGap;
            rt.anchoredPosition = new Vector2(-(HomeSideMargin + settingsSize + HomeGap), y);
            RenameGlyphToIcon(b);
            Text cap = UiKit.AddText(screen, HomeDailyAdCaptionName, "Free power-up", 36, Color.white, TextAnchor.MiddleCenter, true);
            cap.raycastTarget = false;
            cap.horizontalOverflow = HorizontalWrapMode.Overflow;
            var crt = cap.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 0f);
            crt.pivot = new Vector2(0.5f, 0f);
            crt.sizeDelta = new Vector2(settingsSize + HomeGap + 90f, 48f);
            crt.anchoredPosition = new Vector2(-(HomeSideMargin + settingsSize + HomeGap + settingsSize * 0.5f), y + settingsSize + 4f);
        }

        /// <summary>The painted symbol on a plate button is called "Icon" (the final OpenArt art can replace the sprite without code changes).</summary>
        static void RenameGlyphToIcon(Button b)
        {
            Transform g = b != null ? b.transform.Find("Glyph") : null;
            if (g != null) g.name = "Icon";
        }
    }
}
