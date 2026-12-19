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
    /// <summary>Critical UX: the shop (all tabs, sections, promo, price buttons, scrolling banners), the shop list ends and the power-up cards.</summary>
    public partial class CriticalUxLayoutTests
    {
        /// <summary>Rewards: a region name never breaks inside a word, and the list ends above the tab row with room to scroll the last card fully into view.</summary>
        [UnityTest]
        public IEnumerator RewardsRegionNamesAndListEndAreSafe()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                UiKit.SafeAreaNormalized = () => FullSafe;
                meta.ShowRewards(RewardTab.Main);
                yield return ApplyAspect(a, holder);
                yield return null;
                foreach (Text t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
                {
                    if (t.name != "Name" || t.transform.parent == null || !t.transform.parent.name.StartsWith("Slot") || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text)) continue;
                    if (t.horizontalOverflow != HorizontalWrapMode.Overflow || t.text.IndexOf(' ') >= 0)
                        problems.Add(a.Name + ": region name \"" + t.text + "\" may wrap inside a word");
                }
                RectTransform tabs = FindRt("Tabs");
                foreach (ScrollRect sr in Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None))
                {
                    if (sr.viewport == null || tabs == null || !sr.gameObject.activeInHierarchy) continue;
                    if (CanvasBox(sr.viewport).yMin < CanvasBox(tabs).yMax - 0.5f) problems.Add(a.Name + ": the rewards list runs under the tab row");
                    var vl = sr.content.GetComponent<VerticalLayoutGroup>();
                    if (vl != null && vl.padding.bottom < 48) problems.Add(a.Name + ": rewards list has no end padding for the last card");
                }
            }
            Restore(holder);
            Report(problems);
        }

        /// <summary>Shop lists: the scroll content is longer than the cards by the end padding, so the last card can be pulled fully above the tab bar.</summary>
        [Test]
        public void ShopListsHaveEndPadding()
        {
            Assert.GreaterOrEqual(ShopChrome.ScrollEndPad, 24f);
        }

        // ---- shop (docs/14): all four tabs, both sections, promo on and off, and the shop popups ----

        [UnityTest]
        public IEnumerator ShopScreenHasNoOverlapAndFitsEveryAspect() { return ShopAudit(100); }

        /// <summary>CUX-5: the shop survives the 130 percent text size too.</summary>
        [UnityTest]
        public IEnumerator ShopScreenSurvives130PercentText() { return ShopAudit(130); }

        /// <summary>Bug List 2 C2.a: the first yellow banner scrolls with the list. Every tab, every aspect: at the top the banner is the first item under the Momo art;
        /// scrolled down it has left the viewport, the Momo art is still fully visible (the viewport starts below it) and nothing overlaps.</summary>
        [UnityTest]
        public IEnumerator ShopFirstBannerScrollsAwayAndMomoArtStaysVisible() { return ShopScrollAudit(100); }

        [UnityTest]
        public IEnumerator ShopFirstBannerScrollsAwayAt130PercentText() { return ShopScrollAudit(130); }

        IEnumerator ShopScrollAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            ShopScreen.TestPurchasesOverride = null;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            GameSession.Progress.AddGems(300);
            GameSession.Progress.AddCoins(12345);
            int[] tabs = { ShopScreen.TabBundles, ShopScreen.TabVip, ShopScreen.TabCharacter, ShopScreen.TabGems };
            string[] firstBanner = { "Bundles", "Subscription", "Heroes", "Gems" };
            for (int t = 0; t < tabs.Length; t++)
            {
                int tab = tabs[t];
                string banner = "Banner_" + firstBanner[t];
                yield return CheckShopScroll("shop-scroll-top-" + firstBanner[t], () => meta.ShowShop(tab), banner, 0f, problems);
                yield return CheckShopScroll("shop-scroll-down-" + firstBanner[t], () => meta.ShowShop(tab), banner, 100000f, problems);   // clamped to the end of the list
                yield return CheckShopScroll("shop-scroll-mid-" + firstBanner[t], () => meta.ShowShop(tab), banner, ShopChrome.BannerBlockH + 300f, problems);
            }
            Report(problems);
        }

        /// <summary>Bug List 3 D2.a/b: ShowShop() with no arguments selects Gems / Coins at scroll 0; the Character page opens at its top (Heroes banner), not at Power-ups.</summary>
        [UnityTest]
        public IEnumerator ShopDefaultEntryIsGemsCoinsAtTopAndCharacterStartsAtTop()
        {
            ShopScreen.TestPurchasesOverride = null;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            meta.ShowShop();
            yield return null;
            yield return null;
            if (meta.CurrentShop.Tab != ShopScreen.TabGems) problems.Add("default entry opened tab " + meta.CurrentShop.Tab + ", expected Gems / Coins");
            if (meta.CurrentShop.Section != 0) problems.Add("default entry section " + meta.CurrentShop.Section + ", expected the top");
            RectTransform list = FindRt("ShopList");
            if (list == null || list.anchoredPosition.y > 0.5f) problems.Add("default entry: Gems list not at scroll 0");
            meta.ShowShop(ShopScreen.TabCharacter);
            yield return null;
            yield return null;
            list = FindRt("ShopList");
            if (list == null || list.anchoredPosition.y > 0.5f) problems.Add("Character page not at scroll 0 (Heroes banner hidden)");
            if (meta.CurrentShop.Section != 0) problems.Add("Character page section " + meta.CurrentShop.Section + ", expected 0");
            Report(problems);
        }

        /// <summary>Shows a shop tab at every aspect, scrolls its list by <paramref name="scrollPx"/> (reference px, clamped) and audits the result.</summary>
        static IEnumerator CheckShopScroll(string screen, System.Action show, string bannerName, float scrollPx, List<string> all)
        {
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                foreach (Rect safe in new[] { FullSafe, NotchSafe })
                {
                    Rect s = safe;
                    UiKit.SafeAreaNormalized = () => s;
                    show();
                    yield return ApplyAspect(a, holder);
                    yield return null;
                    string tag = screen + "@" + a.Name + (safe == NotchSafe ? "+notch" : "");
                    RectTransform list = FindRt("ShopList");
                    RectTransform vp = list != null ? list.parent as RectTransform : null;
                    if (list == null || vp == null) { all.Add(tag + ": no ShopList/ShopViewport"); continue; }
                    LayoutRebuilder.ForceRebuildLayoutImmediate(list);
                    float maxY = Mathf.Max(0f, list.rect.height - vp.rect.height);
                    list.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrollPx, 0f, maxY));
                    Canvas.ForceUpdateCanvases();
                    yield return null;
                    Rect vpBox = CanvasBox(vp);
                    RectTransform scene = FindRt("Scene");
                    RectTransform bannerRt = FindRt(bannerName, list);
                    if (scene == null) all.Add(tag + ": Momo scene missing");
                    else if (CanvasBox(scene).yMin < vpBox.yMax - 1.5f) all.Add(tag + ": the list viewport covers the Momo art (art bottom " + CanvasBox(scene).yMin + ", viewport top " + vpBox.yMax + ")");
                    RectTransform shopBody = FindRt("ShopBody");
                    if (shopBody != null && shopBody.Find("Ribbon") != null) all.Add(tag + ": a fixed banner is still in the page header");
                    if (bannerRt == null) all.Add(tag + ": first banner " + bannerName + " is not inside the scrolling list");
                    else
                    {
                        Rect bb = CanvasBox(bannerRt);
                        float pos = list.anchoredPosition.y;
                        if (pos <= 0.5f)
                        {
                            if (bb.yMax > vpBox.yMax + 1.5f || bb.yMin < vpBox.yMin) all.Add(tag + ": at the top the first banner is not the first visible item (" + bb + " viewport " + vpBox + ")");
                        }
                        else if (pos >= ShopChrome.BannerBlockH + 8f && bb.yMin < vpBox.yMax - 1.5f)
                            all.Add(tag + ": scrolled down by " + Mathf.RoundToInt(pos) + " but the first banner is still in view (" + bb + " viewport " + vpBox + ")");
                    }
                    all.AddRange(Audit(tag, a, safe));
                }
            }
            Restore(holder);
        }

        /// <summary>
        /// Both price buttons of every hero card (coins on top, gems below): present, inside the card, at least 48 dp, at least 8 dp apart, not overlapping, each with its
        /// currency icon and its price as a number that fits (never colour alone), on every aspect with and without a notch.
        /// </summary>
        static IEnumerator CheckHeroPriceButtons(MetaController meta, List<string> problems)
        {
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                foreach (Rect safe in new[] { FullSafe, NotchSafe })
                {
                    Rect s = safe;
                    UiKit.SafeAreaNormalized = () => s;
                    meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection);
                    yield return ApplyAspect(a, holder);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    string tag = "hero-price-buttons@" + a.Name + (safe == NotchSafe ? "+notch" : "");
                    foreach (CharacterRarity tier in HeroPurchase.Tiers)
                    {
                        string name = HeroPurchase.RarityName(tier);
                        RectTransform card = FindRt("HeroCard_" + name);
                        if (card == null) { problems.Add(tag + ": no card " + name); continue; }
                        var coins = card.Find("BuyHeroCoins") as RectTransform;
                        var gems = card.Find("BuyHeroGems") as RectTransform;
                        if (coins == null || gems == null) { problems.Add(tag + ": " + name + " needs a coin button and a gem button"); continue; }
                        Rect box = CanvasBox(card), cb = CanvasBox(coins), gb = CanvasBox(gems);
                        foreach (var pair in new[] { new { Button = coins, Box = cb, Price = HeroPurchase.CoinPrice(tier), What = "coin" }, new { Button = gems, Box = gb, Price = HeroPurchase.GemPrice(tier), What = "gem" } })
                        {
                            string who = tag + ": " + name + " " + pair.What + " button";
                            if (pair.Box.width < UiKit.MinTouchPx - 1f || pair.Box.height < UiKit.MinTouchPx - 1f) problems.Add(who + " is under 48 dp " + pair.Box);
                            if (pair.Box.xMin < box.xMin - 1f || pair.Box.xMax > box.xMax + 1f || pair.Box.yMin < box.yMin - 1f || pair.Box.yMax > box.yMax + 1f) problems.Add(who + " leaves its card " + pair.Box + " " + box);
                            Transform icon = pair.Button.Find("Icon");
                            if (icon == null || icon.GetComponent<Image>().sprite == null) problems.Add(who + " has no currency icon");
                            var label = pair.Button.Find("Label").GetComponent<Text>();
                            if (label.text != pair.Price.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)) problems.Add(who + " shows '" + label.text + "' instead of " + pair.Price);
                            if (label.preferredWidth > label.rectTransform.rect.width + 1f) problems.Add(who + ": the price is wider than its room");
                        }
                        if (cb.Overlaps(gb)) problems.Add(tag + ": " + name + " buttons overlap");
                        float gap = Mathf.Max(cb.yMin, gb.yMin) - Mathf.Min(cb.yMax, gb.yMax);
                        if (gap < UiKit.MinTouchPx / 6f - 1f) problems.Add(tag + ": " + name + " buttons are only " + gap + " apart (8 dp)");
                    }
                }
            }
            Restore(holder);
        }

        IEnumerator ShopAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            ShopScreen.TestPurchasesOverride = null;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            GameSession.Progress.AddGems(300);
            GameSession.Progress.AddCoins(12345);

            // Release layout: the gem buttons say "Not available yet".
            yield return CheckScreen("shop-tab-gems", () => meta.ShowShop(ShopScreen.TabGems, ShopScreen.GemsSection), problems);
            yield return CheckScreen("shop-tab-gems-coins-section", () => meta.ShowShop(ShopScreen.TabGems, ShopScreen.CoinsSection), problems);
            // Free gems card (ads review 2026-12-19): scrolled into view so the screenshot and the audit see it (it sits between the gem packs and Remove Ads)
            yield return CheckScreen("shop-tab-gems-free-gems", () =>
            {
                meta.ShowShop(ShopScreen.TabGems, ShopScreen.FreeGemsSection);
                Assert.IsNotNull(FindRt(ShopScreen.FreeGemsCardName), "the Free gems card is on the Gems page (a development build uses Google's sample unit)");
            }, problems);
            // Remove Ads section between the gems and the coins (owner 2026-11-17): for sale, then owned ("Ads removed", disabled).
            yield return CheckScreen("shop-tab-gems-remove-ads", () => { meta.ShowShop(ShopScreen.TabGems, ShopScreen.GemsSection); RectTransform adsCard = FindRt(ShopScreen.RemoveAdsCardName); Assert.IsNotNull(adsCard, "the Remove Ads card is on the Gems page"); Assert.IsNull(adsCard.Find("Price"), "the price is on the button, not a loose text above it (owner 2026-11-20)"); Transform adsBuy = adsCard.Find(ShopScreen.RemoveAdsBuyName); Assert.IsNotNull(adsBuy, "the buy button"); Text adsBuyText = adsBuy.GetComponentInChildren<Text>(); Assert.IsNotNull(adsBuyText); StringAssert.Contains("$", adsBuyText.text, "the price reads on the green button"); }, problems);
            yield return CheckScreen("shop-tab-gems-remove-ads-owned", () => { GameSession.Progress.ApplyStorePurchase(ProductCatalog.AdsRemove, "ux-test", System.DateTime.UtcNow); meta.ShowShop(ShopScreen.TabGems, ShopScreen.GemsSection); }, problems);
            GameSession.Progress.Data.AdsRemoved = false;
            yield return CheckScreen("shop-tab-character-powerups", () => meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.PowerupsSection), problems);
            yield return CheckScreen("shop-tab-character-powerups-bought", () => { meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.PowerupsSection); meta.CurrentShop.TapBuyPowerUp(GameSession.Progress.PowerUpDefs.Get("pw_flight"), PowerUpCurrency.Coins); }, problems);
            // Shop 2a: Power-ups are coins only: no power-up gem buy button anywhere on the Character page (the hero cards have their own two buttons, checked below) (CriticalUX)
            meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.PowerupsSection);
            yield return null;
            foreach (UnityEngine.UI.Button b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b.name == "BuyGems") problems.Add("shop-2a: a gem buy button is still on the Character page");
            // Treasure Chest screen (docs/22 point 3): rows, the (i) texts, the confirmation, the single and the ten reveal
            yield return CheckScreen("treasure-chests", () => meta.ShowTreasureChests(), problems);
            // VIP tab (owner issue 35): one scrollable page, Subscription section first, Chests under it; the old 'Chests' tab is gone
            yield return CheckScreen("shop-tab-vip", () => meta.ShowShop(ShopScreen.TabVip), problems);
            yield return CheckScreen("shop-tab-vip-chests-section", () => meta.ShowShop(ShopScreen.TabVip, ShopScreen.VipChestsSection), problems);
            yield return CheckScreen("shop-tab-character-heroes-section", () => meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection), problems);   // Heroes banner + the 2 x 2 hero cards (Bug List 4 E2), coin and gem price buttons
            // Owner Final Bugs 3 (2026-11-28): every hero card has TWO price buttons, coins and gems, on every aspect and safe area
            yield return CheckHeroPriceButtons(meta, problems);
            // Heroes section popups (E2.c, E2.e): the (i) of each tier, "No Rare heroes yet" (nothing charged), the confirm popup and the hero reveal (gems topped up first, so later screens see the same wallet)
            foreach (CharacterRarity tier in HeroPurchase.Tiers)
            {
                CharacterRarity t = tier;
                yield return CheckScreen("shop-heroes-info-" + HeroPurchase.RarityName(t).ToLowerInvariant(), () => { meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection); meta.CurrentShop.TapHeroInfo(t); }, problems);
            }
            yield return CheckScreen("shop-heroes-none-popup", () => { meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection); meta.CurrentShop.TapHeroBuy(CharacterRarity.Rare, PowerUpCurrency.Gems); }, problems);
            yield return CheckScreen("shop-heroes-none-popup-legendary", () => { meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection); meta.CurrentShop.TapHeroBuy(CharacterRarity.Legendary, PowerUpCurrency.Gems); }, problems);
            yield return CheckScreen("shop-heroes-confirm-popup", () => { GameSession.Progress.AddGems(HeroPurchase.GemPrice(CharacterRarity.Uncommon)); meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection); meta.CurrentShop.TapHeroBuy(CharacterRarity.Uncommon, PowerUpCurrency.Gems); }, problems);   // gems for the card first (1,200), else the tap goes to the Gems tab
            yield return CheckScreen("shop-heroes-confirm-popup-coins", () => { GameSession.Progress.AddCoins(HeroPurchase.CoinPrice(CharacterRarity.Uncommon)); meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection); meta.CurrentShop.TapHeroBuy(CharacterRarity.Uncommon, PowerUpCurrency.Coins); }, problems);
            yield return CheckScreen("shop-heroes-reveal", () =>
            {
                GameSession.Progress.AddGems(HeroPurchase.GemPrice(CharacterRarity.Uncommon));
                meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection);
                meta.CurrentShop.TapHeroBuy(CharacterRarity.Uncommon, PowerUpCurrency.Gems);
                ClickByName("Buy for");
            }, problems);
            yield return CheckScreen("treasure-confirm", () => { GameSession.Progress.AddGems(ChestRolls.Price(ChestKind.Golden, 10)); meta.ShowTreasureChests(); meta.CurrentTreasure.TapBuy(ChestKind.Golden, 10); }, problems);
            yield return CheckScreen("treasure-reveal-single", () => { GameSession.Progress.AddGems(ChestRolls.Price(ChestKind.Iron, 1)); meta.ShowTreasureChests(); meta.CurrentTreasure.OpenNow(ChestKind.Iron, 1); meta.CurrentTreasure.Reveal.Skip(); }, problems);
            yield return CheckScreen("treasure-reveal-ten", () => { GameSession.Progress.AddGems(ChestRolls.Price(ChestKind.Golden, 10)); meta.ShowTreasureChests(); meta.CurrentTreasure.OpenNow(ChestKind.Golden, 10); meta.CurrentTreasure.Reveal.Skip(); }, problems);
            // Bug List 5 F3: the chests hold a hero card too. The "i" popup of each chest, the Open 1 reveal with a hero row, the Open 10 reveal with a list of hero rows
            yield return CheckScreen("treasure-info-iron", () => { meta.ShowShop(ShopScreen.TabVip, ShopScreen.VipChestsSection); meta.CurrentTreasure.ShowInfo(ChestKind.Iron); }, problems);
            yield return CheckScreen("treasure-info-gold", () => { meta.ShowShop(ShopScreen.TabVip, ShopScreen.VipChestsSection); meta.CurrentTreasure.ShowInfo(ChestKind.Golden); }, problems);
            yield return CheckScreen("treasure-reveal-iron-ten", () => { GameSession.Progress.AddGems(ChestRolls.Price(ChestKind.Iron, 10)); meta.ShowTreasureChests(); meta.CurrentTreasure.OpenNow(ChestKind.Iron, 10); meta.CurrentTreasure.Reveal.Skip(); }, problems);
            yield return CheckScreen("shop-tab-bundles", () => meta.ShowShop(ShopScreen.TabBundles), problems);
            yield return CheckScreen("shop-gems-notbuyable-popup", () => { meta.ShowShop(); meta.CurrentShop.TapGemPack(3); }, problems);

            // Development layout: "Buy (test)" and the test purchase popups.
            ShopScreen.TestPurchasesOverride = true;
            yield return CheckScreen("shop-gems-test", () => meta.ShowShop(ShopScreen.TabGems, ShopScreen.GemsSection), problems);
            yield return CheckScreen("shop-test-buy-popup", () => { meta.ShowShop(); meta.CurrentShop.TapGemPack(6); }, problems);
            yield return CheckScreen("shop-tab-character-powerups-test", () => meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.PowerupsSection), problems);
            ShopScreen.TestPurchasesOverride = null;

            // Coin popups: confirm above 50 gems, not enough gems, done.
            yield return CheckScreen("shop-coin-confirm-popup", () => { meta.ShowShop(ShopScreen.TabGems, ShopScreen.CoinsSection); meta.CurrentShop.TapCoinPack(4); }, problems);
            yield return CheckScreen("shop-coin-short-goes-to-gems",() => { meta.ShowShop(ShopScreen.TabGems, ShopScreen.CoinsSection); meta.CurrentShop.TapCoinPack(6); }, problems);
            yield return CheckScreen("shop-coins-done-popup", () => { meta.ShowShop(ShopScreen.TabGems, ShopScreen.CoinsSection); meta.CurrentShop.TapCoinPack(0); }, problems);

            // Promo off: list prices only, no crossed-out price and no Launch offer badge.
            GameSettings.LaunchPromo = false;
            yield return CheckScreen("shop-gems-list-prices", () => meta.ShowShop(ShopScreen.TabGems, ShopScreen.GemsSection), problems);
            yield return CheckScreen("shop-coins-list-prices", () => meta.ShowShop(ShopScreen.TabGems, ShopScreen.CoinsSection), problems);
            GameSettings.LaunchPromo = true;

            // Power-up shop: the not-enough-coins popup (with an empty wallet) points to the coins section.
            GameSession.Progress.TrySpendCoins(GameSession.Progress.Coins);
            yield return CheckScreen("treasure-need-gems", () => { GameSession.Progress.TrySpendGems(GameSession.Progress.Gems); meta.ShowTreasureChests(); meta.CurrentTreasure.TapBuy(ChestKind.Iron, 1); }, problems);
            yield return CheckScreen("shop-tab2-not-enough-popup", () => { meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.PowerupsSection); meta.CurrentShop.TapBuyPowerUp(GameSession.Progress.PowerUpDefs.Get("pw_rocket"), PowerUpCurrency.Coins); }, problems);

            yield return CheckScreen("shop-heroes-short-goes-to-gems", () => { meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection); meta.CurrentShop.TapHeroBuy(CharacterRarity.Uncommon, PowerUpCurrency.Gems); }, problems);   // empty wallet: to the Gems tab
            yield return CheckScreen("shop-heroes-not-enough-popup", () => { meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.HeroesSection); meta.CurrentShop.TapHeroBuy(CharacterRarity.Uncommon, PowerUpCurrency.Coins); }, problems);   // empty wallet: the coin popup

            // Rewards (docs/26 section 4): the three tabs with something claimable (stars, points, play time), and the "Reward!" card
            for (int lvl = 1; lvl <= 9; lvl++) GameSession.Progress.ApplyRun("lvl_001_0" + lvl, new RunOutcome { Completed = true, StarMask = 7, Score = 100, CoinsCollected = 10 });
            GameSession.Progress.RecordLogin();
            GameSession.Progress.AddPlaySeconds(600);
            yield return CheckScreen("rewards-main", () => meta.ShowRewards(RewardTab.Main), problems);
            yield return CheckScreen("rewards-daily", () => meta.ShowRewards(RewardTab.Daily), problems);
            yield return CheckScreen("rewards-weekly", () => meta.ShowRewards(RewardTab.Weekly), problems);
            yield return CheckScreen("rewards-main-region3", () => { meta.ShowRewards(RewardTab.Main); meta.CurrentRewards.SelectRegion(3); }, problems);   // a locked region: lock on the circle, the locked note on top, goals at 0
            yield return CheckScreen("rewards-main-comingsoon", () => { meta.ShowRewards(RewardTab.Main); meta.CurrentRewards.SelectRegion(8); }, problems);   // Coming Soon: one centred locked card, no goals
            yield return CheckScreen("rewards-reward-card", () =>
            {
                // the small icon card: gem, coin, two power-up types and one hero face with "x2" (rows of chips, the widest case)
                meta.ShowRewards(RewardTab.Main);
                var sample = new RewardClaimOutcome { Result = RewardClaimResult.Ok, Gems = 40, Coins = 2000 };
                sample.PowerUpIds.Add("pw_flight"); sample.PowerUpIds.Add("pw_flight"); sample.PowerUpIds.Add("pw_shield");
                sample.HeroIds.Add("forestgirl"); sample.HeroIds.Add("forestgirl");
                meta.CurrentRewards.ShowClaimed(sample);
            }, problems);
            // ready states of the redesign: yellow region-goal cards with the green Claim button, Claim All, and a claimed (green, check, open chest) look
            for (int lvl = 10; lvl <= 15; lvl++) GameSession.Progress.ApplyRun("lvl_001_" + lvl.ToString("00"), new RunOutcome { Completed = true, StarMask = 7, Score = 100, CoinsCollected = 10 });
            GameSession.Progress.AddPlaySeconds(120 * 60);
            yield return CheckScreen("rewards-main-ready", () => { meta.ShowRewards(RewardTab.Main); meta.CurrentRewards.SelectRegion(1); }, problems);
            yield return CheckScreen("rewards-weekly-ready", () => meta.ShowRewards(RewardTab.Weekly), problems);
            yield return CheckScreen("rewards-daily-ready", () => meta.ShowRewards(RewardTab.Daily), problems);
            yield return CheckScreen("rewards-daily-claimed", () => { meta.ShowRewards(RewardTab.Daily); GameSession.Progress.TryClaimReward(RewardTab.Daily, "dp2_100"); meta.ShowRewards(RewardTab.Daily); }, problems);
            // Daily free power-up card (owner 2026-11-17): ad ready, ad not ready (dimmed), then claimed today.
            yield return CheckScreen("rewards-daily-ad-powerup-ready", () => { Services.Ads = new StubAdService { Immediate = true }; meta.ShowRewards(RewardTab.Daily); Assert.IsNotNull(FindRt(RewardsScreen.AdPowerUpCardName), "the card is on the Daily tab"); }, problems);
            yield return CheckScreen("rewards-daily-ad-powerup-not-ready", () => { Services.Ads = new StubAdService { Immediate = true, Ready = false }; meta.ShowRewards(RewardTab.Daily); }, problems);
            Services.Ads = new StubAdService { Immediate = true };
            yield return CheckScreen("rewards-daily-ad-powerup-claimed", () => { meta.ShowRewards(RewardTab.Daily); meta.CurrentRewards.ClaimDailyAdPowerUp(); meta.ShowRewards(RewardTab.Daily); }, problems);
            Services.Reset();
            yield return CheckScreen("rewards-main-claimed", () =>
            {
                // region 1: the first goals of two groups claimed (green check cards), the rest still ready or open; the circle keeps its dot while something is left
                GameSession.Progress.TryClaimRegionGoal("g2_1_clear_5");
                GameSession.Progress.TryClaimRegionGoal("g2_1_stars_25");
                meta.ShowRewards(RewardTab.Main);
                meta.CurrentRewards.SelectRegion(1);
            }, problems);
            yield return CheckScreen("rewards-weekly-claimed", () => { GameSession.Progress.TryClaimReward(RewardTab.Weekly, "w2_play120"); meta.ShowRewards(RewardTab.Weekly); }, problems);   // compact cards: claimed look
            Report(problems);
        }

        /// <summary>Bug List 6 item 8: a shop power-up card ALWAYS says "x1" (what one purchase gives) and never changes after a purchase; the owned count is only in Heroes > Powers.</summary>
        [UnityTest]
        public IEnumerator ShopPowerUpCardsAlwaysSayX1AndNeverChangeAfterAPurchase()
        {
            ShopScreen.TestPurchasesOverride = null;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            GameSession.Progress.ResetAll();
            GameSession.Progress.AddCoins(50000);
            GameSession.Progress.GrantPowerUp("pw_glide", 5);   // owning some must not change the card either
            meta.ShowShop(ShopScreen.TabCharacter, ShopScreen.PowerupsSection);
            yield return null;
            yield return null;
            AssertShopCardsSayX1(9);
            int before = GameSession.Progress.PowerUpCount("pw_flight");
            meta.CurrentShop.TapBuyPowerUp(GameSession.Progress.PowerUpDefs.Get("pw_flight"), PowerUpCurrency.Coins);
            yield return null;
            yield return null;
            Assert.AreEqual(before + 1, GameSession.Progress.PowerUpCount("pw_flight"), "the purchase went through");
            AssertShopCardsSayX1(9);
        }

        static void AssertShopCardsSayX1(int cards)
        {
            int n = 0;
            foreach (Text t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (t.name != "Owned" || !t.gameObject.activeInHierarchy) continue;
                n++;
                Assert.AreEqual(ShopScreen.PerPurchaseText, t.text, "a shop power-up card always says x1");
            }
            Assert.AreEqual("x1", ShopScreen.PerPurchaseText);
            Assert.AreEqual(cards, n, "one x1 line per power-up card");
        }
    }
}
