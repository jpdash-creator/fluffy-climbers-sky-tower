using System.Collections.Generic;
using System.IO;
using FluffyClimbers.Economy;
using FluffyClimbers.Monetization;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// ECO-2: the economy tables are Content/economy/*.json read through ContentTexts from the Resources copies (Assets/Resources/Content/economy, Tools/content_cli/sync_economy.py).
    /// Every file is there and equals its source, the catalogs load without skipped rows, and the shop packs and subscription plans equal the store product list (Services/Payments/ProductCatalog.cs).
    /// </summary>
    public class EconomyContentTests
    {
        static string ProjectRoot { get { return Path.GetDirectoryName(Application.dataPath); } }

        static readonly string[] Files =
        {
            "powerups", "subscriptions", "rewards", "region_goals", "chests", "hero_prices", "bundle_cards", "gem_packs", "coin_packs"
        };

        [Test]
        public void EveryEconomyFileIsInResourcesAndEqualsItsSource()
        {
            foreach (string name in Files)
            {
                string fromResources = ContentTexts.Get("economy/" + name);
                string source = File.ReadAllText(Path.Combine(ProjectRoot, "Content", "economy", name + ".json"));
                Assert.AreEqual(source.Replace("\r\n", "\n"), fromResources.Replace("\r\n", "\n"), name + ".json: the Resources copy differs from Content/economy (run Tools/content_cli/sync_economy.py)");
            }
        }

        [Test]
        public void TheCatalogsLoadWithoutSkippedRows()
        {
            Assert.AreEqual(12, PowerUpCatalog.BuiltIn().All.Count);
            Assert.AreEqual(4, SubscriptionCatalog.BuiltIn().All.Count);
            Assert.AreEqual(30, RewardCatalog.BuiltIn().DailyActions.Count);
            Assert.AreEqual(40, RewardCatalog.BuiltIn().WeeklyTasks.Count);
            Assert.AreEqual(75, RegionGoalTable.Build(1).Count);
            Assert.AreEqual(75, RegionGoalTable.Build(5).Count);
            Assert.AreEqual(0, RegionGoalTable.Build(6).Count);
            Assert.AreEqual(9, ShopCatalog.BuiltInGemPacks().Count);
            Assert.AreEqual(7, ShopCatalog.BuiltInCoinPacks().Count);
            Assert.AreEqual(2000, BundleCatalog.LoadFromResources().Count);
            Assert.IsEmpty(BundleCatalog.LoadFromResources().Skipped);
        }

        [Test]
        public void ShopGemPacksEqualTheStoreProducts()
        {
            List<FluffyClimbers.Content.GemPackDef> packs = ShopCatalog.BuiltInGemPacks();
            Assert.AreEqual(ProductCatalog.GemPacks.Count, packs.Count);
            for (int i = 0; i < packs.Count; i++)
            {
                GemPackPrice p = ProductCatalog.GemPacks[i];
                Assert.AreEqual(p.Id, packs[i].Sku, "pack " + i);
                Assert.AreEqual(p.Gems, packs[i].Gems, p.Id);
                Assert.AreEqual(p.Usd, packs[i].UsdList, 1e-9, p.Id);
                Assert.AreEqual(p.PromoUsd, packs[i].UsdPromo, 1e-9, p.Id);
                Assert.AreEqual(p.Gems <= ShopCatalog.FirstPurchaseMaxGems, packs[i].FirstPurchaseDouble, p.Id);
            }
        }

        [Test]
        public void SubscriptionPlansEqualTheStoreProducts()
        {
            foreach (SubscriptionDef plan in SubscriptionCatalog.BuiltIn().All)
            {
                ProductDef p = ProductCatalog.Get(ProductCatalog.ForSubscription(plan.Id));
                Assert.IsNotNull(p, plan.Id);
                Assert.AreEqual(p.DisplayName, plan.Name, plan.Id);
                Assert.AreEqual(p.PriceUsd, plan.PriceUsd, 1e-9, plan.Id);
                Assert.AreEqual(p.PeriodDays, plan.Days, plan.Id);
                Assert.AreEqual(p.Gems, plan.InstantGems, plan.Id);
            }
        }

        [Test]
        public void TheTablesReadBackTheOwnerNumbers()
        {
            Assert.AreEqual(new[] { 20000, 60000, 180000, 400000, 1000000 }, HeroPurchase.CoinPrices);
            Assert.AreEqual(new[] { 400, 1200, 3600, 10000, 25000 }, HeroPurchase.GemPrices);
            Assert.AreEqual(new[] { 50, 40, 10 }, BundleCards.Weights);
            Assert.AreEqual(new[] { 50, 30, 20 }, ChestRolls.IronWeights);
            Assert.AreEqual(new[] { 60, 30, 10 }, ChestRolls.GoldenWeights);
            Assert.AreEqual(new[] { 400, 4000, 1500, 15000 }, new[] { ChestRolls.IronPrice, ChestRolls.IronPriceTen, ChestRolls.GoldenPrice, ChestRolls.GoldenPriceTen });
            Assert.AreEqual(400, ChestRolls.CommonCardGems);
        }
    }
}
