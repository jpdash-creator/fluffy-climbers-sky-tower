using System;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Monetization;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// Ad placements of owner 2026-11-17: the restart interstitial rule (pure), "Double the coins", the daily free power-up, "Remove Ads" (non-consumable) and the AdGate that makes
    /// every ad placement obey it. Pure logic only: no scene, no SDK.
    /// </summary>
    public class AdFeatureTests
    {
        static readonly DateTime Now = new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);
        ContentRepository repo;

        [SetUp]
        public void SetUp()
        {
            repo = ContentRepository.LoadFromResources();
            AdGate.AdsRemoved = null;
            Services.Reset();
            AdsConfig.Reset();
            StoreLink.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            AdGate.AdsRemoved = null;
            Services.Reset();
        }

        ProgressService NewProgress(DateTime local) { return TestSave.Service(repo, clock: () => local); }

        // ---- interstitial rule ----

        /// <summary>In-memory stand-in for the device store: nothing is written to PlayerPrefs, so no state leaks between tests.</summary>
        sealed class FakeCountStore : IInterstitialCountStore
        {
            public int Value;
            public int Load() { return Value; }
            public void Save(int count) { Value = count; }
        }

        static void CountUpToTheExitBeforeTheAd(InterstitialPolicy p)
        {
            for (int i = 1; i < p.EveryN; i++) Assert.IsFalse(p.OnExit(true, true), "exit event " + i);
        }

        [Test]
        public void EveryThirdExitEventShowsAnAdWithNoTimeGap()
        {
            var p = new InterstitialPolicy();
            Assert.AreEqual(3, InterstitialPolicy.DefaultEveryNthExit, "ads review 2026-12-19: 3 (was 5)");
            Assert.AreEqual(3, p.EveryN);
            for (int round = 0; round < 3; round++)   // back to back: no minimum time between two ads
            {
                CountUpToTheExitBeforeTheAd(p);
                Assert.IsNull(p.LastSkipReason, "nothing was due");
                Assert.IsTrue(p.OnExit(true, true), "3rd exit event");
                p.MarkShown();
                Assert.AreEqual(0, p.Exits);
            }
        }

        [Test]
        public void InterstitialNeedsConsentAndALoadedAdAndNeverBlocksTheExit()
        {
            // every refusal is asked on a CANDIDATE exit (the 5th or later), so it is the guard that says no, not the counter
            var p = new InterstitialPolicy();
            CountUpToTheExitBeforeTheAd(p);
            Assert.IsFalse(p.OnExit(false, true), "no consent: no ad");
            Assert.AreEqual(InterstitialPolicy.SkipNoConsent, p.LastSkipReason);
            Assert.IsTrue(p.Pending);
            Assert.IsFalse(p.OnExit(true, false), "no ad loaded: skipped at once");
            Assert.AreEqual(InterstitialPolicy.SkipNotLoaded, p.LastSkipReason);
            Assert.IsTrue(p.Pending);
            Assert.IsTrue(p.OnExit(true, true), "the pending ad shows at the first exit that allows it");
            Assert.IsTrue(p.OnExit(true, true), "and stays pending until it was really shown");
        }

        [Test]
        public void ExitCountSurvivesANewPolicyInstance()
        {
            var store = new FakeCountStore();
            var first = new InterstitialPolicy(store);
            var first5 = new InterstitialPolicy(store, 5);
            for (int i = 0; i < 3; i++) Assert.IsFalse(first5.OnExit(true, true));
            Assert.AreEqual(3, store.Value, "saved on every exit, before any app kill");

            var reopened = new InterstitialPolicy(store, 5);
            Assert.AreEqual(3, reopened.Exits);
            Assert.IsFalse(reopened.OnExit(true, true), "4th");
            Assert.IsTrue(reopened.OnExit(true, true), "5th, two exits after the restart");
            store.Value = 5;

            var killedWhilePending = new InterstitialPolicy(store, 5);
            Assert.IsTrue(killedWhilePending.Pending, "a due ad stays due over a restart");
            Assert.IsTrue(killedWhilePending.OnExit(true, true));
            killedWhilePending.MarkShown();
            Assert.AreEqual(0, store.Value);
            Assert.AreEqual(0, new InterstitialPolicy(store, 5).Exits, "a shown ad is saved as 0");
        }

        [Test]
        public void StoredCountOutOfRangeIsClamped()
        {
            Assert.AreEqual(0, new InterstitialPolicy(new FakeCountStore { Value = -3 }).Exits);
            Assert.AreEqual(InterstitialPolicy.DefaultEveryNthExit, new InterstitialPolicy(new FakeCountStore { Value = 999 }).Exits);
        }

        [Test]
        public void RemoveAdsSkipsTheExitInterstitial()
        {
            var old = AdGate.AdsRemoved;
            try
            {
                Services.Ads = new StubAdService { Immediate = true };
                var p = new InterstitialPolicy();
                AdGate.AdsRemoved = () => true;
                Assert.IsFalse(AdGate.IsInterstitialReady(AdPlacements.RestartInterstitial), "ads removed: the exit policy is never given a ready ad");
                CountUpToTheExitBeforeTheAd(p);
                Assert.IsFalse(p.OnExit(true, AdGate.IsInterstitialReady(AdPlacements.RestartInterstitial)), "no ad on a candidate exit with Remove Ads");
                bool? shown = null;
                AdGate.ShowInterstitial(AdPlacements.RestartInterstitial, s => shown = s);
                Assert.AreEqual(false, shown, "the exit callback still runs, so navigation goes on");
                AdGate.AdsRemoved = () => false;
                Assert.IsTrue(p.OnExit(true, AdGate.IsInterstitialReady(AdPlacements.RestartInterstitial)), "control: without Remove Ads the same exit shows");
            }
            finally { AdGate.AdsRemoved = old; }
        }

        [Test]
        public void InterstitialConfigPlaceholdersShowNothingInReleaseAndSampleInDev()
        {
            const string P = AdsConfig.PlaceholderInterstitialUnitId;
            Assert.IsNull(AdsConfig.ResolveInterstitialUnitId(P, P, false, false), "release + placeholders = no interstitial");
            Assert.AreEqual(AdsConfig.SampleInterstitialUnitId, AdsConfig.ResolveInterstitialUnitId(P, P, false, true));
            Assert.AreEqual("ca-app-pub-1/2", AdsConfig.ResolveInterstitialUnitId(P, "ca-app-pub-1/2", false, false), "default is the fallback");
            Assert.AreEqual("ca-app-pub-1/3", AdsConfig.ResolveInterstitialUnitId("ca-app-pub-1/3", "ca-app-pub-1/2", false, false));
            Assert.AreEqual("ca-app-pub-3940256099942544/1033173712", AdsConfig.SampleInterstitialUnitId);
        }

        [Test]
        public void StubInterstitialCompletesOnceAndNotReadyShowsNothing()
        {
            var ads = new StubAdService { Immediate = true };
            bool? shown = null;
            ads.ShowInterstitial(AdPlacements.RestartInterstitial, s => shown = s);
            Assert.AreEqual(true, shown);
            Assert.AreEqual(1, ads.InterstitialCount);
            ads.Ready = false;
            ads.ShowInterstitial(AdPlacements.RestartInterstitial, s => shown = s);
            Assert.AreEqual(false, shown);
            Assert.AreEqual(1, ads.InterstitialCount);
        }

        // ---- double the coins ----

        [Test]
        public void DoubleCoinsAddsThePayoutOnceMoreAndSaves()
        {
            var store = new MemorySaveStore();
            var progress = TestSave.Service(repo, store);
            int before = progress.Coins;
            var reward = new RewardResult { PayoutCoins = 130, PickupCoins = 10, HeroBonusCoins = 50 };   // the results screen shows +190: that is what doubles
            Assert.AreEqual(190, reward.TotalCoins);
            Assert.AreEqual(190, ProgressService.DoubleCoinsAmount(reward));
            Assert.AreEqual(190, progress.GrantDoubleCoins(reward));
            Assert.AreEqual(before + 190, progress.Coins, "the shown coins are paid a second time");
            Assert.AreEqual(before + 190, TestSave.Service(repo, store).Coins, "saved at once");
            Assert.AreEqual(0, progress.GrantDoubleCoins(new RewardResult { PayoutCoins = 0 }));
        }

        // ---- daily free power-up ----

        [Test]
        public void DailyAdPowerUpIsOneUnitPerDayAndComesBackTomorrow()
        {
            DateTime day = new DateTime(2026, 11, 17, 9, 0, 0);
            var store = new MemorySaveStore();
            var progress = TestSave.Service(repo, store, clock: () => day);
            Assert.IsFalse(progress.DailyAdPowerUpClaimed);
            int total = Total(progress);
            string id = progress.ClaimDailyAdPowerUp();
            Assert.IsNotNull(id);
            Assert.IsNotNull(progress.PowerUpDefs.Get(id), "an implemented power-up");
            Assert.AreEqual(total + 1, Total(progress), "exactly one unit");
            Assert.IsTrue(progress.DailyAdPowerUpClaimed);
            Assert.IsNull(progress.ClaimDailyAdPowerUp(), "once per day");
            Assert.AreEqual(total + 1, Total(progress));
            var reloaded = TestSave.Service(repo, store, clock: () => day);
            Assert.IsTrue(reloaded.DailyAdPowerUpClaimed, "saved: a restart does not re-open it");
            day = day.AddDays(1);
            Assert.IsFalse(progress.DailyAdPowerUpClaimed, "a new local day opens it again");
            Assert.IsNotNull(progress.ClaimDailyAdPowerUp());
            Assert.AreEqual(total + 2, Total(progress));
        }

        static int Total(ProgressService p)
        {
            int n = 0;
            foreach (PowerUpDef d in p.PowerUpDefs.Implemented) n += p.PowerUpCount(d.Id);
            return n;
        }

        // ---- Remove Ads: product, purchase, restore ----

        [Test]
        public void RemoveAdsIsTheFourteenthLiveProductAndANonConsumable()
        {
            ProductDef d = ProductCatalog.Get(ProductCatalog.AdsRemove);
            Assert.IsNotNull(d);
            Assert.AreEqual("com.jdlabs.fluffyclimbers.ads.remove", d.Id);
            Assert.AreEqual(ProductKind.NonConsumable, d.Kind);
            Assert.AreEqual(2.99, d.PriceUsd, 0.0001);
            Assert.IsTrue(d.Live);
            int live = 0;
            foreach (ProductDef p in ProductCatalog.All) if (p.Live) live++;
            Assert.AreEqual(14, live, "9 gem packs + 4 subscriptions + Remove Ads");
            Assert.AreEqual(ProductCatalog.AdsRemove, ProgressService.AdsRemoveProductId, "Economy and Services keep the same id");
        }

        [Test]
        public void RemoveAdsPurchaseSetsTheFlagOnceAndSurvivesReloadAndReset()
        {
            var store = new MemorySaveStore();
            var progress = TestSave.Service(repo, store);
            Assert.IsFalse(progress.AdsRemoved);
            Assert.AreEqual(StorePurchaseOutcome.Granted, progress.ApplyStorePurchase(ProductCatalog.AdsRemove, "GPA.9", Now));
            Assert.IsTrue(progress.AdsRemoved);
            Assert.AreEqual(StorePurchaseOutcome.Duplicate, progress.ApplyStorePurchase(ProductCatalog.AdsRemove, "GPA.9", Now), "the same order twice");
            Assert.AreEqual(1, progress.Purchases.Count);
            Assert.IsTrue(TestSave.Service(repo, store).AdsRemoved, "saved");
            progress.ResetAll(Now);
            Assert.IsTrue(progress.AdsRemoved, "Reset progress never takes a purchase away");
        }

        [Test]
        public void RestoreFromRecordsSetsTheFlagAgain()
        {
            var progress = TestSave.Service(repo);
            progress.ApplyStorePurchase(ProductCatalog.AdsRemove, "GPA.9", Now);
            progress.Data.AdsRemoved = false;   // a save that lost the flag but kept the purchase record (cloud save, another device)
            Assert.AreEqual(1, progress.RestoreFromRecords(Now));
            Assert.IsTrue(progress.AdsRemoved);
            Assert.AreEqual(0, progress.RestoreFromRecords(Now), "nothing more to restore");
        }

        [Test]
        public void RestoreFromTheStoreReGrantsAnOwnedRemoveAds()
        {
            var progress = TestSave.Service(repo);
            var pay = new StubPaymentService();
            pay.Initialize();
            pay.Owned.Add(new PurchaseResult { Status = PurchaseStatus.Success, ProductId = ProductCatalog.AdsRemove, TransactionId = "GPA.77" });
            StoreLink.RestoreResult res = null;
            StoreLink.RestoreFromStore(pay, progress, r => res = r);
            Assert.IsNotNull(res);
            Assert.AreEqual(StoreLink.RestoreStatus.Restored, res.Status);
            Assert.IsTrue(progress.AdsRemoved);
        }

        // ---- AdGate ----

        [Test]
        public void WithoutTheFlagTheGateUsesTheRealAdService()
        {
            var ads = new StubAdService { Immediate = true };
            Services.Ads = ads;
            AdGate.AdsRemoved = () => false;
            bool got = false;
            AdGate.ShowRewarded(AdPlacements.DoubleReward, g => got = g);
            Assert.IsTrue(got);
            Assert.AreEqual(1, ads.ShowCount, "an ad was shown");
            ads.Ready = false;
            Assert.IsFalse(AdGate.IsRewardedReady(AdPlacements.DoubleReward));
        }

        [Test]
        public void WithAdsRemovedEveryRewardedPlacementPaysAtOnceWithoutAnAd()
        {
            var ads = new StubAdService { Immediate = true, Ready = false };   // not even loaded
            Services.Ads = ads;
            AdGate.AdsRemoved = () => true;
            foreach (string placement in AdPlacements.All)
            {
                Assert.IsTrue(AdGate.IsRewardedReady(placement), placement);
                bool got = false;
                AdGate.ShowRewarded(placement, g => got = g);
                Assert.IsTrue(got, placement + " grants at once");
            }
            Assert.AreEqual(0, ads.ShowCount, "no ad was ever shown");
        }

        [Test]
        public void WithAdsRemovedNoInterstitialIsEverShown()
        {
            var ads = new StubAdService { Immediate = true };
            Services.Ads = ads;
            AdGate.AdsRemoved = () => true;
            Assert.IsFalse(AdGate.IsInterstitialReady(AdPlacements.RestartInterstitial));
            bool? shown = null;
            AdGate.ShowInterstitial(AdPlacements.RestartInterstitial, s => shown = s);
            Assert.AreEqual(false, shown, "onDone runs at once, nothing shown");
            Assert.AreEqual(0, ads.InterstitialCount);
            AdGate.AdsRemoved = () => false;
            Assert.IsTrue(AdGate.IsInterstitialReady(AdPlacements.RestartInterstitial));
        }

        // ---- preloading ----

        /// <summary>Records which placements were asked for (asking is what makes the real service start a load).</summary>
        sealed class AskRecorder : IAdService
        {
            public readonly System.Collections.Generic.List<string> Rewarded = new System.Collections.Generic.List<string>();
            public readonly System.Collections.Generic.List<string> Interstitial = new System.Collections.Generic.List<string>();
            public bool IsReady(string placement) { Rewarded.Add(placement); return false; }
            public void ShowRewarded(string placement, Action<bool> onDone) { if (onDone != null) onDone(false); }
            public bool IsInterstitialReady(string placement) { Interstitial.Add(placement); return false; }
            public void ShowInterstitial(string placement, Action<bool> onDone) { if (onDone != null) onDone(false); }
        }

        [Test]
        public void ALevelRunStartAsksOnlyForReviveAndDoubleAndNotTheDailyOrShopAd()
        {
            var rec = new AskRecorder();
            Services.Ads = rec;
            AdGate.AdsRemoved = () => false;
            AdGate.PreloadForRun(true, false);
            CollectionAssert.AreEquivalent(new[] { AdPlacements.Revive, AdPlacements.DoubleReward }, rec.Rewarded);
            Assert.AreEqual(0, rec.Interstitial.Count, "the interstitial is not due soon: no request");
        }

        [Test]
        public void AnEndlessRunStartAsksOnlyForRevive()
        {
            var rec = new AskRecorder();
            Services.Ads = rec;
            AdGate.AdsRemoved = () => false;
            AdGate.PreloadForRun(false, false);
            CollectionAssert.AreEqual(new[] { AdPlacements.Revive }, rec.Rewarded);
        }

        [Test]
        public void TheInterstitialIsAskedForOnlyWhenTheNextExitIsDue()
        {
            var rec = new AskRecorder();
            Services.Ads = rec;
            AdGate.AdsRemoved = () => false;
            AdGate.PreloadForRun(true, true);
            CollectionAssert.AreEqual(new[] { AdPlacements.RestartInterstitial }, rec.Interstitial);
        }

        sealed class PreloadRecorder : IAdService, IAdPreload
        {
            public int Preloads, ReadyAsks;
            public bool IsReady(string placement) { return false; }
            public void ShowRewarded(string placement, Action<bool> onDone) { if (onDone != null) onDone(false); }
            public bool IsInterstitialReady(string placement) { ReadyAsks++; return false; }
            public void ShowInterstitial(string placement, Action<bool> onDone) { if (onDone != null) onDone(false); }
            public void PreloadInterstitial(string placement) { Preloads++; }
        }

        [Test]
        public void PreloadInterstitialUsesTheLoadCallAndNeverTheReadyQuestion()
        {
            var svc = new PreloadRecorder();
            Services.Ads = svc;
            AdGate.AdsRemoved = () => false;
            AdGate.PreloadInterstitial(AdPlacements.RestartInterstitial);
            Assert.AreEqual(1, svc.Preloads);
            Assert.AreEqual(0, svc.ReadyAsks, "a ready check must not be what starts a load any more");
        }

        [Test]
        public void PreloadDoesNothingWithAdsRemoved()
        {
            var rec = new AskRecorder();
            Services.Ads = rec;
            AdGate.AdsRemoved = () => true;
            AdGate.PreloadForRun(true, true);
            AdGate.PreloadInterstitial(AdPlacements.RestartInterstitial);
            AdGate.Preload(AdPlacements.DailyPowerUp);
            Assert.AreEqual(0, rec.Rewarded.Count);
            Assert.AreEqual(0, rec.Interstitial.Count);
        }

        // ---- ads review 2026-12-19: N from config, near-due, freshness, shop gems ----

        [Test]
        public void ExitCountNIsClampedAndDefaultsToThree()
        {
            Assert.AreEqual(3, InterstitialPolicy.ClampEveryN(0));
            Assert.AreEqual(3, InterstitialPolicy.ClampEveryN(-4));
            Assert.AreEqual(2, InterstitialPolicy.ClampEveryN(1));
            Assert.AreEqual(4, InterstitialPolicy.ClampEveryN(4));
            Assert.AreEqual(10, InterstitialPolicy.ClampEveryN(99));
            Assert.AreEqual(3, AdsConfig.InterstitialEveryNthExit, "the shipped ads_config.json asks for 3");
        }

        [Test]
        public void NearDueIsTheExitBeforeTheDueOne()
        {
            var p = new InterstitialPolicy(null, 3);
            Assert.IsFalse(p.NearDue, "0 exits: two exits away");
            p.OnExit(true, true);
            Assert.IsFalse(p.NearDue, "1 exit: two exits to go counting the due one");
            p.OnExit(true, true);
            Assert.IsTrue(p.NearDue, "2 exits: the next one is due, load now");
            Assert.IsFalse(p.Pending);
            Assert.IsTrue(p.OnExit(true, true));
            Assert.IsTrue(p.NearDue, "pending counts as near due too");
            p.MarkShown();
            Assert.IsFalse(p.NearDue, "a shown ad starts the cycle over, nothing is loaded until it is near");
        }

        [Test]
        public void AnExpiredOrOldAdIsNotFresh()
        {
            Assert.IsTrue(AdFreshness.IsFresh(true, 0.0));
            Assert.IsTrue(AdFreshness.IsFresh(true, AdFreshness.MaxAgeSeconds - 1.0));
            Assert.IsFalse(AdFreshness.IsFresh(true, AdFreshness.MaxAgeSeconds), "older than 55 minutes: load a new one");
            Assert.IsFalse(AdFreshness.IsFresh(true, 7200.0));
            Assert.IsFalse(AdFreshness.IsFresh(false, 1.0), "the SDK says it cannot show");
            Assert.IsFalse(AdFreshness.IsFresh(true, -1.0));
            Assert.Less(AdFreshness.MaxAgeSeconds, 3600.0, "Google's limit is one hour");
        }

        [Test]
        public void ShopGemAdsPayTwoGemsThreeTimesADayAndComeBackTomorrow()
        {
            DateTime day = new DateTime(2026, 12, 19, 10, 0, 0);
            ProgressService progress = TestSave.Service(repo, clock: () => day);
            int gems0 = progress.Gems;
            Assert.AreEqual(ShopAdRewards.DailyCap, progress.ShopAdGemsLeftToday);
            for (int i = 1; i <= ShopAdRewards.DailyCap; i++)
            {
                Assert.AreEqual(ShopAdRewards.GemsPerAd, progress.ClaimShopAdGems(), "ad " + i);
                Assert.AreEqual(gems0 + i * ShopAdRewards.GemsPerAd, progress.Gems);
            }
            Assert.AreEqual(0, progress.ShopAdGemsLeftToday);
            Assert.AreEqual(0, progress.ClaimShopAdGems(), "the cap holds");
            Assert.AreEqual(gems0 + ShopAdRewards.DailyCap * ShopAdRewards.GemsPerAd, progress.Gems);
            day = day.AddDays(1);
            Assert.AreEqual(ShopAdRewards.DailyCap, progress.ShopAdGemsLeftToday, "a new reward day opens them again");
            Assert.AreEqual(ShopAdRewards.GemsPerAd, progress.ClaimShopAdGems());
        }

        [Test]
        public void ShopGemClaimsDoNotTouchTheDailyPowerUpClaim()
        {
            ProgressService progress = NewProgress(new DateTime(2026, 12, 19, 10, 0, 0));
            progress.ClaimShopAdGems();
            Assert.IsFalse(progress.DailyAdPowerUpClaimed);
            Assert.IsNotNull(progress.ClaimDailyAdPowerUp());
            Assert.AreEqual(ShopAdRewards.DailyCap - 1, progress.ShopAdGemsLeftToday);
        }

        [Test]
        public void TheShippedConfigGivesRevivePlacementsItsOwnUnitAndLeavesShopAdsToTheOwner()
        {
            AdsConfig.Reset();
            Assert.IsNotNull(AdsConfig.RewardedUnitId(AdPlacements.Revive));
            // editor / development context always uses Google's sample unit, so the card exists here; in a release build the shop unit is still a placeholder until the owner adds it
            Assert.IsTrue(ShopScreen.FreeGemsOffered);
            Assert.IsTrue(AdsConfig.ResolveUnitId("REPLACE_WITH_REWARDED_UNIT_ID", "REPLACE_WITH_REWARDED_UNIT_ID", false, false) == null, "release + placeholders = no shop ad");
        }
    }
}
