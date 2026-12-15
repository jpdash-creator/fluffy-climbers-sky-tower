using System.Collections;
using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// TST-12 (REFACTOR-AUDIT): the Meta, shop, merge, powers, VIP and bundle screens had no left-handed pass (only the run screens did). One small audit of
    /// those screens with the left-handed layout switched on, at 100 and 130 percent text, on every aspect and safe area, through the shared
    /// <see cref="UxHarness"/>. It lives in its own file so the big CriticalUxTests.cs is not touched; when that file is split (TST-5) these screens
    /// can move into the aspect x text x handedness case table. Category CriticalUX.
    /// </summary>
    [Category("CriticalUX")]
    public class LeftHandedMetaUxTests
    {
        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            GameSession.Reset();
            GameSession.InitForTests(new MemorySaveStore());
            GoogleConnectPrompt.ResetForTests();
            GoogleConnectPrompt.AutoShow = false;
            ShopScreen.TestPurchasesOverride = null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            foreach (var mc in Object.FindObjectsByType<MetaController>(FindObjectsSortMode.None)) mc.enabled = false;
            UiKit.SafeAreaNormalized = () => new Rect(0f, 0f, 1f, 1f);
            RunView.AspectOverride = 0f;
            ShopScreen.TestPurchasesOverride = null;
            PlayerPrefs.DeleteAll();          // also clears LeftHanded and TextPercent
            GameSettings.ApplyTextScale();
            GameSession.Reset();
        }

        [UnityTest]
        public IEnumerator MenuLevelsAndSettingsAreCleanLeftHanded() { return Audit(100, MenuScreens); }

        [UnityTest]
        public IEnumerator MenuLevelsAndSettingsAreCleanLeftHandedAt130PercentText() { return Audit(130, MenuScreens); }

        [UnityTest]
        public IEnumerator ShopTabsAreCleanLeftHanded() { return Audit(100, ShopScreens); }

        [UnityTest]
        public IEnumerator ShopTabsAreCleanLeftHandedAt130PercentText() { return Audit(130, ShopScreens); }

        [UnityTest]
        public IEnumerator HeroScreensMergePowersAndVipAreCleanLeftHanded() { return Audit(100, HeroScreens); }

        [UnityTest]
        public IEnumerator HeroScreensMergePowersAndVipAreCleanLeftHandedAt130PercentText() { return Audit(130, HeroScreens); }

        // ---------------- screen lists: (tag, show action) pairs, each rebuilt from scratch per aspect ----------------

        delegate IEnumerator ScreenList(MetaController meta, List<string> problems);

        static IEnumerator MenuScreens(MetaController meta, List<string> problems)
        {
            RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
            for (int i = 1; i <= 6; i++)
                GameSession.Progress.ApplyRun("lvl_001_" + i.ToString("D2"), new RunOutcome { Completed = true, StarMask = i % 2 == 0 ? 7 : 3, Score = 100 * i, CoinsCollected = 30 });
            var levels = GameSession.Repo.LevelsOf(r1.Id);
            yield return UxHarness.CheckScreen("lh-menu", () => meta.ShowMenu(), problems);
            yield return UxHarness.CheckScreen("lh-levels", () => meta.ShowLevels(r1), problems);
            yield return UxHarness.CheckScreen("lh-level-popup", () => { meta.ShowLevels(r1); meta.OnLevelTapped(levels[2]); }, problems);
            yield return UxHarness.CheckScreen("lh-settings", () => meta.ShowSettings(), problems);
        }

        static IEnumerator ShopScreens(MetaController meta, List<string> problems)
        {
            GameSession.Progress.AddGems(300);
            GameSession.Progress.AddCoins(12345);
            yield return UxHarness.CheckScreen("lh-shop-gems", () => meta.ShowShop(ShopScreen.TabGems, ShopScreen.GemsSection), problems);
            yield return UxHarness.CheckScreen("lh-shop-coins", () => meta.ShowShop(ShopScreen.TabGems, ShopScreen.CoinsSection), problems);
            yield return UxHarness.CheckScreen("lh-shop-powerups", () => meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.PowerupsSection), problems);
            yield return UxHarness.CheckScreen("lh-shop-heroes", () => meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection), problems);
            yield return UxHarness.CheckScreen("lh-shop-bundles", () => meta.ShowShop(ShopScreen.TabBundles), problems);
            yield return UxHarness.CheckScreen("lh-shop-vip", () => meta.ShowShop(ShopScreen.TabVip), problems);
            yield return UxHarness.CheckScreen("lh-shop-vip-chests", () => meta.ShowShop(ShopScreen.TabVip, ShopScreen.VipChestsSection), problems);
            yield return UxHarness.CheckScreen("lh-treasure-chests", () => meta.ShowTreasureChests(), problems);
            yield return UxHarness.CheckScreen("lh-subscription", () => { GameSession.Progress.ResetAll(); meta.ShowSubscription(); }, problems);
            yield return UxHarness.CheckScreen("lh-subscription-info", () => { GameSession.Progress.ResetAll(); meta.ShowSubscription(); meta.CurrentSubscription.ShowInfo("weekly"); }, problems);
        }

        static IEnumerator HeroScreens(MetaController meta, List<string> problems)
        {
            yield return UxHarness.CheckScreen("lh-all-heroes", () => { GameSession.Progress.ResetAll(); meta.ShowAllHeroes(); }, problems);
            yield return UxHarness.CheckScreen("lh-all-heroes-owned", () => { OwnedHeroes(); meta.ShowAllHeroes(); }, problems);
            yield return UxHarness.CheckScreen("lh-merge-list", () => { OwnedHeroes(); meta.ShowMerge(); }, problems);
            yield return UxHarness.CheckScreen("lh-merge-selected", () => { OwnedHeroes(); meta.ShowMerge(); meta.CurrentMerge.SelectType("momo"); }, problems);
            yield return UxHarness.CheckScreen("lh-powers", () => { GivePowers(); meta.ShowPowers(); }, problems);
            yield return UxHarness.CheckScreen("lh-powers-info", () => { GivePowers(); meta.ShowPowers(); meta.CurrentPowers.OpenInfo("pw_rocket"); }, problems);
        }

        /// <summary>A save with the Momo copies a merge needs and one more hero of each Common line, so the lists have rows.</summary>
        static void OwnedHeroes()
        {
            GameSession.Progress.ResetAll();
            GameSession.Progress.AddCopies("momo", 2);
            foreach (KeyValuePair<string, int> kv in new Dictionary<string, int> { { "forestgirl", 4 }, { "candygirl", 3 }, { "beachotter", 2 }, { "momo", 1 } })
            {
                GameSession.Progress.AddCopies(kv.Key, kv.Value);
                GameSession.Progress.MarkHeroRevealed(kv.Key);
            }
        }

        static void GivePowers()
        {
            GameSession.Progress.ResetAll();
            GameSession.Progress.GrantPowerUp("pw_flight", 3);
            GameSession.Progress.GrantPowerUp("pw_glide", 12);
            GameSession.Progress.GrantPowerUp("pw_wallstick", 99);
        }

        static IEnumerator Audit(int textPercent, ScreenList screens)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = true;
            yield return UxHarness.Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            yield return screens(meta, problems);
            UxHarness.Report(problems, "Left-handed Critical UX violations");
        }
    }
}
