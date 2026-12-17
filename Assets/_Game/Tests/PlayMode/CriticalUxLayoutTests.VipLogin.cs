using System.Collections;
using System.Collections.Generic;
using System.Text;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Monetization;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static FluffyClimbers.Tests.UxHarness;

namespace FluffyClimbers.Tests
{
    /// <summary>Critical UX: the exit, update and unlock cards, the VIP page, the login screens and the choose-your-save pop-up.</summary>
    public partial class CriticalUxLayoutTests
    {
        // ---- VIP page (docs/26 section 2, renamed from Subscription): release and test layouts, an active plan with Claim, the claimed state with countdown, the popups ----

        /// <summary>CUX-3: the "Exit game?" card, the forced update card and the locked region card with its always-tappable unlock button (owner 2026-12-12).</summary>
        [UnityTest]
        public IEnumerator ExitUpdateAndUnlockCardsFitEveryAspect()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            var r2 = GameSession.Repo.GetRegionByIndex(2);
            yield return CheckScreen("card-region-locked", () => { meta.ShowMap(); meta.OnRegionTapped(r2); }, problems);
            yield return CheckScreen("card-exit-game", () => { if (!meta.ExitPromptOpen) { meta.ShowMenu(); meta.HandleBack(); } }, problems);
            meta.HandleBack();   // Stay
            yield return null;
            UpdateGate.Reset();
            UpdateGate.CheckOverride = done => Answered(done);
            yield return CheckScreen("card-update-needed", () => meta.ShowMenu(), problems);
            Assert.IsTrue(meta.UpdatePromptOpen);
            UpdateGate.Reset();
            Report(problems);
        }

        static IEnumerator Answered(System.Action<bool> done) { done(true); yield break; }

        [UnityTest]
        public IEnumerator VipScreenHasNoOverlapAndFitsEveryAspect() { return SubscriptionAudit(100); }

        /// <summary>CUX-5: the VIP page survives the 130 percent text size too.</summary>
        [UnityTest]
        public IEnumerator VipScreenSurvives130PercentText() { return SubscriptionAudit(130); }

        /// <summary>Clean wallet, optionally with a running plan; the show action may run once per aspect, so every state is rebuilt from scratch.</summary>
        static void SubscriptionState(string plan, bool claimedToday)
        {
            GameSession.Progress.ResetAll();
            GameSession.Progress.SubscriptionClock = () => System.DateTime.UtcNow;
            GameSession.Progress.SubscriptionLocalOffset = null;
            if (plan == null) return;
            GameSession.Progress.GrantTestSubscriptionPurchase(plan, true);
            if (claimedToday) GameSession.Progress.ClaimDaily();
        }

        IEnumerator SubscriptionAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            ShopScreen.TestPurchasesOverride = null;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();

            // Release layout: price buttons only, the buy tap says "Not available yet".
            yield return CheckScreen("vip-release", () => { SubscriptionState(null, false); meta.ShowSubscription(); }, problems);
            yield return CheckScreen("vip-release-buy-popup", () => { SubscriptionState(null, false); meta.ShowSubscription(); meta.CurrentSubscription.TapBuy("weekly"); }, problems);
            yield return CheckScreen("vip-plan-info-weekly", () => { SubscriptionState(null, false); meta.ShowSubscription(); meta.CurrentSubscription.ShowInfo("weekly"); }, problems);
            yield return CheckScreen("vip-plan-info-weekly-plus", () => { SubscriptionState(null, false); meta.ShowSubscription(); meta.CurrentSubscription.ShowInfo("weekly_plus"); }, problems);
            yield return CheckScreen("vip-plan-info-monthly", () => { SubscriptionState(null, false); meta.ShowSubscription(); meta.CurrentSubscription.ShowInfo("monthly"); }, problems);
            yield return CheckScreen("vip-plan-info-premium", () => { SubscriptionState(null, false); meta.ShowSubscription(); meta.CurrentSubscription.ShowInfo("monthly_premium"); }, problems);
            yield return CheckScreen("vip-opened-from-shop", () => { SubscriptionState(null, false); meta.ShowShop(); meta.ShowSubscription(); }, problems);

            // Development layout: the test note, the confirm popup, then an active plan.
            ShopScreen.TestPurchasesOverride = true;
            yield return CheckScreen("vip-test", () => { SubscriptionState(null, false); meta.ShowSubscription(); }, problems);
            yield return CheckScreen("vip-test-confirm-popup", () => { SubscriptionState(null, false); meta.ShowSubscription(); meta.CurrentSubscription.TapBuy("monthly"); }, problems);
            yield return CheckScreen("vip-weekly-active-claim", () => { SubscriptionState("weekly", false); meta.ShowSubscription(); }, problems);
            yield return CheckScreen("vip-weekly-claimed-popup", () => { SubscriptionState("weekly", false); meta.ShowSubscription(); meta.CurrentSubscription.TapClaim(); }, problems);
            yield return CheckScreen("vip-weekly-come-back-tomorrow", () => { SubscriptionState("weekly", true); meta.ShowSubscription(); }, problems);
            yield return CheckScreen("vip-monthly-active-claim", () => { SubscriptionState("monthly", false); meta.ShowSubscription(); }, problems);
            yield return CheckScreen("vip-monthly-come-back-tomorrow", () => { SubscriptionState("monthly", true); meta.ShowSubscription(); }, problems);
            yield return CheckScreen("vip-other-plan-popup", () => { SubscriptionState("monthly", false); meta.ShowSubscription(); meta.CurrentSubscription.TapBuy("weekly"); }, problems);
            ShopScreen.TestPurchasesOverride = null;
            Report(problems);
        }

        // ---- login screen and the choose-your-save popup (docs/35) ----

        [UnityTest]
        public IEnumerator LoginScreensHaveNoOverlapAndFitEveryAspect() { return LoginAudit(100); }

        /// <summary>CUX-5: the login screen and the conflict popup survive the 130 percent text size too.</summary>
        [UnityTest]
        public IEnumerator LoginScreensSurvive130PercentText() { return LoginAudit(130); }

        static GameObject loginTestCanvas;

        static void DropLoginCanvas()
        {
            if (loginTestCanvas != null) Object.DestroyImmediate(loginTestCanvas);
            loginTestCanvas = null;
        }

        static void ShowLoginTest(bool conflict, string message = null, bool silent = false)
        {
            DropLoginCanvas();
            MetaUiActive(false);
            Canvas canvas = UiKit.CreateCanvas("LoginTestUi", 20);
            loginTestCanvas = canvas.gameObject;
            if (conflict)
            {
                // the biggest numbers the cards must hold
                var device = new SaveSummary { LevelsCleared = 75, Gems = 1234567, Coins = 12345678, HeroCopies = 120, LastPlayedUtc = "2026-11-03T10:00:00Z" };
                var google = new SaveSummary { LevelsCleared = 1, Gems = 0, Coins = 0, HeroCopies = 1, LastPlayedUtc = "2026-10-01T10:00:00Z" };
                LoginScreen.BuildConflict(canvas.transform, device, google, "A Very Long Player Display Name", () => { }, () => { });
            }
            else
            {
                LoginScreen.LoginView view = LoginScreen.BuildLogin(canvas.transform, GameSession.Art, () => { });
                if (message != null) LoginScreen.SetWaiting(view, silent, silent, message);
            }
        }

        IEnumerator LoginAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            yield return Load("Meta");
            var problems = new List<string>();
            yield return CheckScreen("login", () => ShowLoginTest(false), problems);
            yield return CheckScreen("login-offline", () => ShowLoginTest(false, AccountSync.OfflineText), problems);
            yield return CheckScreen("login-cloud-unreachable", () => ShowLoginTest(false, AccountSync.CloudCheckText), problems);
            yield return CheckScreen("login-silent", () => ShowLoginTest(false, LoginFlow.SigningInText, true), problems);
            yield return CheckScreen("login-conflict", () => ShowLoginTest(true), problems);
            DropLoginCanvas();
            MetaUiActive(true);
            Report(problems);
        }
    }
}
