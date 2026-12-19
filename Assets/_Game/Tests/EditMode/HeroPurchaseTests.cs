using System.Collections.Generic;
using System.Linq;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// Shop Heroes section (Bug List 4 E2): the price table, the random pick from open regions only, no charge when a tier has no hero, exactly one copy, repeatable picks,
    /// the not-enough and failure paths (nothing changes), for coins and for gems and the save. Plus the tier plate colours stay readable (CUX-5).
    /// </summary>
    public class HeroPurchaseTests
    {
        ContentRepository repo;
        MemorySaveStore store;

        [SetUp]
        public void SetUp()
        {
            repo = ContentRepository.LoadFromResources();
            store = new MemorySaveStore();
        }

        ProgressService NewService(int gems = 1000000, int seed = 12345)
        {
            var svc = TestSave.Service(repo, store);
            svc.Data.Gems = gems;
            svc.Data.Coins = 777;   // paying in gems never touches coins
            svc.Data.Bundles = new BundleSaveData { Seed = seed };
            return svc;
        }

        static string Snapshot(ProgressService svc) { return JsonConvert.SerializeObject(svc.Data); }

        static CharacterSpec Base(string id, int region) { return new CharacterSpec { Id = id, Name = id, Rarity = CharacterRarity.Common, Region = region }; }
        static CharacterSpec Tier(string id, string line, CharacterRarity r) { return new CharacterSpec { Id = id, Name = id, Rarity = r, Line = line, IsMergeTier = true }; }

        // ---- the one price table ----

        [Test]
        public void ThePriceTableIsTheOwnerTable()
        {
            // coins or gems (owner Final Bugs 3, 2026-11-28); gems = coins / 50 for Common to Rare; Elite 400,000 and Legendary 1,000,000 coins (owner 2026-12-19)
            CollectionAssert.AreEqual(new[] { 20000, 60000, 180000, 400000, 1000000 }, HeroPurchase.Tiers.Select(HeroPurchase.CoinPrice).ToArray());
            Assert.AreEqual(400, HeroPurchase.GemPrice(CharacterRarity.Common));
            Assert.AreEqual(1200, HeroPurchase.GemPrice(CharacterRarity.Uncommon));
            Assert.AreEqual(3600, HeroPurchase.GemPrice(CharacterRarity.Rare));
            Assert.AreEqual(10000, HeroPurchase.GemPrice(CharacterRarity.Epic));
            Assert.AreEqual(25000, HeroPurchase.GemPrice(CharacterRarity.Legendary));
            Assert.AreEqual(HeroPurchase.Tiers.Length, HeroPurchase.GemPrices.Length);
            Assert.AreEqual(HeroPurchase.Tiers.Length, HeroPurchase.CoinPrices.Length);
            // the card gem value used in every worth number = the shop gem price (unchanged)
            CollectionAssert.AreEqual(new[] { 400, 1200, 3600, 10000, 25000 }, HeroPurchase.Tiers.Select(r => ChestRolls.CardGems(r)).ToArray());
        }

        [Test]
        public void TheCardsRunCommonToLegendaryAndEpicIsCalledElite()
        {
            CollectionAssert.AreEqual(new[] { CharacterRarity.Common, CharacterRarity.Uncommon, CharacterRarity.Rare, CharacterRarity.Epic, CharacterRarity.Legendary }, HeroPurchase.Tiers);
            CollectionAssert.AreEqual(new[] { "Common", "Uncommon", "Rare", "Elite", "Legendary" }, HeroPurchase.Tiers.Select(HeroPurchase.RarityName).ToArray());
        }

        [Test]
        public void TheInfoLinesComeFromTheTierRules()
        {
            foreach (CharacterRarity r in HeroPurchase.Tiers)
            {
                if (r == CharacterRarity.Common) continue;   // Common has no tier rule (two short lines, checked below)
                TierRule rule = TierRules.RuleFor(r);
                List<string> lines = HeroPurchase.InfoLines(r);
                Assert.AreEqual(3, lines.Count);
                if (rule.PowerCount == 0) StringAssert.Contains("No hero power", lines[0]);   // owner Final Change 2: Uncommon has no power, Rare and Elite one, Legendary two
                else { StringAssert.Contains(rule.PowerCount.ToString(), lines[0]); StringAssert.Contains("once per run", lines[0]); }   // Bug List 4: one free use per run, no separate cooldown
                StringAssert.Contains(TierRules.JumpBandText(r), lines[1]);
                StringAssert.Contains("Milestone bonus +" + FluffyClimbers.Simulation.CoinPayoutRules.HeroBonusCoins((int)r) + " coins", lines[2]);   // owner 2026-11-13: the hero bonus by rarity replaced the run bonus range
                StringAssert.Contains(FluffyClimbers.Simulation.CoinPayoutRules.HeroBonusGemsByRarity[(int)r] + " gems", lines[2]);
            }
            Assert.AreEqual(2, HeroPurchase.InfoLines(CharacterRarity.Common).Count);
        }

        // ---- the pick ----

        [Test]
        public void ThePickIsOnlyOfTheRightRarityAndOnlyFromOpenRegions()
        {
            var all = new List<CharacterSpec>
            {
                Base("b1", 1), Base("b2", 2), Base("b3", 3),
                Tier("r1", "b1", CharacterRarity.Rare), Tier("r2", "b2", CharacterRarity.Rare), Tier("r3", "b3", CharacterRarity.Rare),
                Tier("u2", "b2", CharacterRarity.Uncommon), Tier("e2", "b2", CharacterRarity.Epic),
            };
            System.Func<int, bool> only2 = region => region == 2;   // region 1 is always open
            var seen = new HashSet<string>();
            for (ulong roll = 0; roll < 200; roll++)
            {
                CharacterSpec c = HeroPurchase.Pick(CharacterRarity.Rare, all, only2, roll);
                Assert.IsNotNull(c);
                Assert.AreEqual(CharacterRarity.Rare, c.Rarity);
                seen.Add(c.Id);
            }
            CollectionAssert.AreEquivalent(new[] { "r1", "r2" }, seen, "region 3 stays closed, both open Rare heroes can come");
            Assert.IsNull(HeroPurchase.Pick(CharacterRarity.Legendary, all, only2, 5), "no hero of that rarity: null");
            Assert.AreEqual("e2", HeroPurchase.Pick(CharacterRarity.Epic, all, only2, 99).Id);
        }

        [Test]
        public void TheRollIsRepeatableAndDiffersBetweenBuysSeedsAndTiers()
        {
            Assert.AreEqual(HeroPurchase.Roll(7, 3, CharacterRarity.Rare), HeroPurchase.Roll(7, 3, CharacterRarity.Rare));
            Assert.AreNotEqual(HeroPurchase.Roll(7, 3, CharacterRarity.Rare), HeroPurchase.Roll(7, 4, CharacterRarity.Rare));
            Assert.AreNotEqual(HeroPurchase.Roll(7, 3, CharacterRarity.Rare), HeroPurchase.Roll(8, 3, CharacterRarity.Rare));
            Assert.AreNotEqual(HeroPurchase.Roll(7, 3, CharacterRarity.Rare), HeroPurchase.Roll(7, 3, CharacterRarity.Epic));
        }

        // ---- buying ----

        [Test]
        public void BuyingPaysTheGemsAndAddsExactlyOneCopyOfAnOpenUncommonHero()
        {
            ProgressService svc = NewService(1500);
            int before = svc.Copies("momo_u");
            CharacterSpec hero;
            Assert.AreEqual(HeroBuyResult.Ok, svc.TryBuyHero(CharacterRarity.Uncommon, PowerUpCurrency.Gems, out hero));
            CollectionAssert.Contains(new[] { "momo_u" }, hero.Id, "only region 1 is open: Momo is its only active line, never an inactive hero");
            Assert.AreEqual(1500 - 1200, svc.Gems);
            Assert.AreEqual(777, svc.Coins, "no coin option: coins untouched");
            Assert.AreEqual(before + 1, svc.Copies("momo_u"), "exactly one copy");
            Assert.AreEqual(1, svc.Data.Bundles.HeroBuys);
        }

        [Test]
        public void AllPricesAreChargedForTheirTier()
        {
            foreach (CharacterRarity r in HeroPurchase.Tiers)
            {
                ProgressService svc = NewService(1000000);
                if (svc.HeroBuyPool(r).Count == 0) continue;
                CharacterSpec hero;
                Assert.AreEqual(HeroBuyResult.Ok, svc.TryBuyHero(r, PowerUpCurrency.Gems, out hero));
                Assert.AreEqual(1000000 - HeroPurchase.GemPrice(r), svc.Gems);
                Assert.AreEqual(777, svc.Coins);
            }
        }

        [Test]
        public void TheStateIsSavedImmediately()
        {
            ProgressService svc = NewService(1500);
            CharacterSpec hero;
            svc.TryBuyHero(CharacterRarity.Uncommon, PowerUpCurrency.Gems, out hero);
            SaveData saved = store.Load();
            Assert.AreEqual(300, saved.Gems);
            Assert.AreEqual(1, saved.Bundles.HeroBuys);
            int copies;
            Assert.IsTrue(saved.Copies.TryGetValue(hero.Id, out copies));
            Assert.GreaterOrEqual(copies, 1);
        }

        [Test]
        public void OnlyHeroesOfOpenRegionsCanBeBought()
        {
            ProgressService svc = NewService(100000);   // 40 Uncommon cards at 1,200 gems below
            Assert.AreEqual(1, svc.HeroBuyPool(CharacterRarity.Uncommon).Count, "Region 1: Momo only (the other lines are inactive)");
            foreach (CharacterRarity r in new[] { CharacterRarity.Rare, CharacterRarity.Epic, CharacterRarity.Legendary })
                Assert.AreEqual(1, svc.HeroBuyPool(r).Count, r + ": one active hero in Region 1, none from the closed regions");
            svc.Data.UnlockedRegions.Add(repo.GetRegionByIndex(2).Id);
            svc.Data.UnlockedRegions.Add(repo.GetRegionByIndex(3).Id);
            var allowed = new HashSet<string>(new[] { "momo_u", "forestgirl_u", "beachotter_u" });
            Assert.IsTrue(allowed.SetEquals(svc.HeroBuyPool(CharacterRarity.Uncommon).Select(c => c.Id)));
            var got = new HashSet<string>();
            for (int i = 0; i < 40; i++)
            {
                CharacterSpec hero;
                Assert.AreEqual(HeroBuyResult.Ok, svc.TryBuyHero(CharacterRarity.Uncommon, PowerUpCurrency.Gems, out hero));
                Assert.IsTrue(allowed.Contains(hero.Id), hero.Id + " is from a closed region");
                got.Add(hero.Id);
            }
            Assert.Greater(got.Count, 1, "40 buys show more than one of the eleven open heroes");
        }

        [Test]
        public void ARarityWithNoOpenHeroChargesNothingAndChangesNothing()
        {
            ProgressService svc = NewService(100000);
            foreach (CharacterRarity r in HeroPurchase.Tiers)
            {
                if (svc.HeroBuyPool(r).Count != 0) continue;   // none today: Region 1 has heroes of every tier (a future empty tier must still charge nothing)
                string before = Snapshot(svc);
                CharacterSpec hero;
                Assert.AreEqual(HeroBuyResult.NoHeroes, svc.TryBuyHero(r, PowerUpCurrency.Gems, out hero));
                Assert.IsNull(hero);
                Assert.AreEqual(100000, svc.Gems);
                Assert.AreEqual(before, Snapshot(svc), "not a field of the save moved");
            }
        }

        [Test]
        public void TooFewGemsIsRefusedWithNothingChanged()
        {
            ProgressService svc = NewService(1199);
            svc.Data.Coins = 1000000;
            string before = Snapshot(svc);
            CharacterSpec hero;
            Assert.AreEqual(HeroBuyResult.NotEnoughGems, svc.TryBuyHero(CharacterRarity.Uncommon, PowerUpCurrency.Gems, out hero));
            Assert.IsNull(hero);
            Assert.AreEqual(1199, svc.Gems);
            Assert.AreEqual(1000000, svc.Coins, "coins cannot pay for a hero");
            Assert.AreEqual(before, Snapshot(svc));
        }

        [Test]
        public void BuyingWithCoinsPaysTheCoinPriceKeepsTheGemsSavesOnceAndIsABoughtCopy()
        {
            ProgressService svc = NewService(777);
            svc.Data.Coins = 70000;
            int before = svc.Copies("momo_u"), saves = 0;
            svc.Changed += () => saves++;
            CharacterSpec hero;
            Assert.AreEqual(HeroBuyResult.Ok, svc.TryBuyHero(CharacterRarity.Uncommon, PowerUpCurrency.Coins, out hero));
            Assert.AreEqual(1, saves, "one save: the payment and the copy together");
            Assert.AreEqual(70000 - 60000, svc.Coins);
            Assert.AreEqual(777, svc.Gems);
            Assert.AreEqual(before + 1, svc.Copies(hero.Id));
            Assert.AreEqual(1, svc.Ledger.Heroes[hero.Id].Copies, "a bought copy, whatever the currency");
            Assert.AreEqual(10000, store.Load().Coins);
            Assert.AreEqual(1, svc.Data.Bundles.HeroBuys);
        }

        [Test]
        public void TooFewCoinsIsRefusedWithNothingChangedEvenWithEnoughGems()
        {
            ProgressService svc = NewService(1000000);
            svc.Data.Coins = 23999;
            string before = Snapshot(svc);
            CharacterSpec hero;
            Assert.AreEqual(HeroBuyResult.NotEnoughCoins, svc.TryBuyHero(CharacterRarity.Uncommon, PowerUpCurrency.Coins, out hero));
            Assert.IsNull(hero);
            Assert.AreEqual(before, Snapshot(svc));
        }

        [Test]
        public void ARarityThatIsNotSoldFailsWithNothingChanged()
        {
            ProgressService svc = NewService(100000);
            string before = Snapshot(svc);
            CharacterSpec hero;
            Assert.AreEqual(HeroBuyResult.Invalid, svc.TryBuyHero((CharacterRarity)99, PowerUpCurrency.Gems, out hero));
            Assert.AreEqual(before, Snapshot(svc));
        }

        [Test]
        public void ACommonCardCostsFourHundredGemsAndGivesAnOpenRegionBaseHero()
        {
            ProgressService svc = NewService(500);
            CharacterSpec hero;
            Assert.AreEqual(HeroBuyResult.Ok, svc.TryBuyHero(CharacterRarity.Common, PowerUpCurrency.Gems, out hero));
            Assert.AreEqual(100, svc.Gems);
            Assert.AreEqual("momo", hero.Id, "only region 1 is open: Momo is the one Common hero");
            Assert.AreEqual(CharacterRarity.Common, hero.Rarity);
            svc.Data.Gems = 399;
            Assert.AreEqual(HeroBuyResult.NotEnoughGems, svc.TryBuyHero(CharacterRarity.Common, PowerUpCurrency.Gems, out hero));
        }

        [Test]
        public void PicksAreRepeatablePerSeedAndDifferByAccount()
        {
            List<string> Sequence(int seed)
            {
                ProgressService svc = TestSave.Service(repo);
                svc.Data.Gems = 100000000;
                svc.Data.Bundles = new BundleSaveData { Seed = seed };
                svc.Data.UnlockedRegions.Add(repo.GetRegionByIndex(2).Id);
                svc.Data.UnlockedRegions.Add(repo.GetRegionByIndex(3).Id);
                var ids = new List<string>();
                for (int i = 0; i < 25; i++) { CharacterSpec c; svc.TryBuyHero(CharacterRarity.Uncommon, PowerUpCurrency.Gems, out c); ids.Add(c.Id); }
                return ids;
            }
            CollectionAssert.AreEqual(Sequence(777), Sequence(777), "same seed, same picks");
            CollectionAssert.AreNotEqual(Sequence(777), Sequence(778), "another account draws another sequence");
        }

        [Test]
        public void TheBuyCounterSurvivesASaveRoundTrip()
        {
            ProgressService a = NewService(5000);
            CharacterSpec hero;
            Assert.AreEqual(HeroBuyResult.Ok, a.TryBuyHero(CharacterRarity.Uncommon, PowerUpCurrency.Gems, out hero));
            Assert.AreEqual(HeroBuyResult.Ok, a.TryBuyHero(CharacterRarity.Uncommon, PowerUpCurrency.Gems, out hero));
            Assert.AreEqual(2, store.Load().Bundles.HeroBuys);
            Assert.AreEqual(12345, store.Load().Bundles.Seed);
        }

        // ---- CUX-5: the tier plates stay readable ----

        [Category("CriticalUX")]
        [Test]
        public void CUX_TierPlateTextIsReadable()
        {
            foreach (CharacterRarity r in HeroPurchase.Tiers)
            {
                Color plate = ShopScreen.HeroPlateColor(r);
                Assert.GreaterOrEqual(UiKit.Contrast(BundlesScreen.RarityInk(r), plate), 4.5f, r + " name on its plate");
                Assert.GreaterOrEqual(UiKit.Contrast(UiKit.PanelInk, plate), 4.5f, r + " ink on its plate");
            }
            var plates = HeroPurchase.Tiers.Select(r => ColorUtility.ToHtmlStringRGB(ShopScreen.HeroPlateColor(r))).Distinct().Count();
            Assert.AreEqual(5, plates, "every tier has its own plate colour");
        }
    }
}
