using FluffyClimbers.Economy;
using FluffyClimbers.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// "Daily free power-up" (owner 2026-11-17; docs/33): one card at the top of the Daily tab, under the scene header. Once per local day (the same day as the Daily rewards) the player can
    /// watch a rewarded ad (placement <see cref="AdPlacements.DailyPowerUp"/>) and gets ONE unit of a seeded-random implemented power-up (ProgressService.ClaimDailyAdPowerUp, saved at once).
    /// The button shows the Ads icon (accessibility label "Watch an ad"); it is dimmed while no ad is loaded (a tap says so) and reads "Claimed" once today's unit was taken (nothing to tap until tomorrow).
    /// Since 2026-12-20 the card is half a row (next to Free gems, see RewardsScreen.FreeGems.cs): bold header, one smaller italic line, the FREE button at the bottom; the row height is measured
    /// from the texts of both cards (CUX-3) so nothing spills and both cards are always equally tall.
    /// </summary>
    public sealed partial class RewardsScreen
    {
        public const string AdPowerUpCardName = "DailyAdPowerUpCard";
        public const string AdPowerUpButtonName = "DailyAdPowerUpButton";
        /// <summary>The hint lines the card can show: the two states and the two messages a tap can put there. The card has room for the longest of them.</summary>
        const string AdHintOpen = "Watch an ad for 1 random power-up.", AdHintClaimed = "Claimed today. A new one tomorrow.", AdHintNoReward = "No reward. Watch the whole ad to get it.";

        Text adPowerUpBody;
        bool adPowerUpBusy;
        public const string FreeRowName = "DailyFreeRow";

        /// <summary>
        /// Builds the Free row of the Daily tab (owner 2026-12-20): the Free power-up card on the left and, when <see cref="FreeGemsAd.Offered"/>, the Free gems card on the right,
        /// both with the SAME height (see <see cref="LayoutFreeRow"/>). Tests look the cards up by <see cref="AdPowerUpCardName"/> and <see cref="FreeGemsCardName"/> inside the row <see cref="FreeRowName"/>.
        /// </summary>
        void BuildDailyAdPowerUpCard(RectTransform content)
        {
            RectTransform row = UiKit.Rect(content, FreeRowName);
            FixedHeight(row, 0f);
            var parts = new System.Collections.Generic.List<FreeCardParts>(2);
            parts.Add(BuildAdPowerUpPart(row));
            if (FreeGemsAd.Offered) parts.Add(BuildFreeGemsPart(row));
            LayoutFreeRow(row, parts);
        }

        FreeCardParts BuildAdPowerUpPart(RectTransform row)
        {
            bool claimed = progress.DailyAdPowerUpClaimed;
            bool adReady = !claimed && AdGate.IsRewardedReady(AdPlacements.DailyPowerUp);   // IsReady also starts loading an ad
            string a11y = claimed ? "Free power-up, claimed today" : (adReady ? "Watch an ad for 1 random power-up" : "Watch an ad for 1 random power-up, not ready yet");
            var p = NewFreeCard(row, AdPowerUpCardName, AdPowerUpButtonName, "Free power-up", claimed ? AdHintClaimed : AdHintOpen, claimed, a11y, ClaimDailyAdPowerUp);
            adPowerUpBody = p.Note;
            if (!claimed) p.Alts = new[] { RunHud.AdNotReadyText, AdHintNoReward };
            AddFreePill(p, claimed ? "Claimed" : "FREE", !claimed, !claimed && !adReady, claimed);
            return p;
        }

        /// <summary>Taps "Watch Ad": plays the rewarded ad, then grants the power-up once (also callable from tests).</summary>
        public void ClaimDailyAdPowerUp()
        {
            if (adPowerUpBusy || progress.DailyAdPowerUpClaimed) return;
            if (!AdGate.IsRewardedReady(AdPlacements.DailyPowerUp))
            {
                if (adPowerUpBody != null) adPowerUpBody.text = RunHud.AdNotReadyText;
                return;
            }
            adPowerUpBusy = true;
            AdGate.ShowRewarded(AdPlacements.DailyPowerUp, granted =>
            {
                adPowerUpBusy = false;
                if (root == null) return;   // left the screen while the ad was up
                if (!granted)
                {
                    if (adPowerUpBody != null) adPowerUpBody.text = AdHintNoReward;
                    return;
                }
                string pid = progress.ClaimDailyAdPowerUp();
                if (pid == null) { Render(true); return; }
                var outcome = new RewardClaimOutcome { Result = RewardClaimResult.Ok };
                outcome.PowerUpIds.Add(pid);
                AfterClaim(outcome);
            });
        }
    }
}
