using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>Gem bundles (docs/26 section 3): the 2,000 bundle data, atomic buying, the paid refresh, the 6 saved offers, the daily offer and the save round trip.</summary>
    public class BundleTests
    {
        static string ProjectRoot { get { return Path.GetDirectoryName(Application.dataPath); } }

        static readonly DateTime T0 = new DateTime(2026, 10, 31, 12, 0, 0, DateTimeKind.Utc);

        ContentRepository repo;
        MemorySaveStore store;
        BundleCatalog catalog;
        DateTime now;

        [SetUp]
        public void SetUp()
        {
            repo = ContentRepository.LoadFromResources();
            store = new MemorySaveStore();
            catalog = BundleCatalog.FromJson(File.ReadAllText(Path.Combine(ProjectRoot, "Content", "economy", "bundles.json")));
            now = T0;
        }

        ProgressService NewService(BundleCatalog bundles = null)
        {
            var svc = TestSave.Service(repo, store);
            svc.Bundles = bundles ?? catalog;
            svc.BundleClock = () => now;
            svc.BundleOfferEnabled = true;
            svc.BundleLocalOffset = TimeSpan.Zero;   // local day = UTC day, deterministic on every machine
            return svc;
        }

        static BundleDef Def(string id, int price, int coins, params BundlePowerUp[] pw)
        {
            var d = new BundleDef { Id = id, Name = id, Tier = 1, PriceGems = price, Coins = coins };
            d.PowerUps.AddRange(pw);
            return d;
        }

        static BundlePowerUp Pw(string id, int count) { return new BundlePowerUp { Id = id, Count = count }; }

        static string Snapshot(ProgressService svc) { return JsonConvert.SerializeObject(svc.Data); }

        // ---- the data ----

        [Test]
        public void TwoThousandBundlesCost200To1000GemsAndAreWorth3To6Times()
        {
            Assert.AreEqual(2000, catalog.Count);
            PowerUpCatalog pw = PowerUpCatalog.BuiltIn();
            var ratios = new List<double>();
            foreach (BundleDef b in catalog.All)
            {
                Assert.That(b.Id, Does.StartWith("bnd_"), "no old bundle_NNNN left");
                Assert.That(b.PriceGems, Is.InRange(200, 1000), b.Id);   // owner Final Change 1 (2026-11-22): 200 to 1,000 gems (was 200 to 500)
                Assert.AreEqual(0, b.PriceGems % 10, b.Id);
                Assert.That(b.PowerUps.Count, Is.InRange(0, 4), b.Id);   // 0 = a cheap bundle: the card plus coins only
                Assert.IsTrue(b.Coins > 0 || b.PowerUps.Count > 0, b.Id + " holds coins or a power-up next to the card");
                Assert.IsTrue(b.Coins == 0 || b.Coins >= 500, b.Id + " has no coins or at least 500");
                Assert.AreEqual(b.PowerUps.Count, b.PowerUps.Select(p => p.Id).Distinct().Count(), b.Id);
                foreach (BundlePowerUp p in b.PowerUps) Assert.That(p.Count, Is.InRange(1, 10), b.Id);
                Assert.IsTrue(b.HiddenCard, b.Id + " holds exactly one hidden card");
                // Worth (coins at coins / 50 + power-ups at their gem prices 100 / 150 / 200 + the EXPECTED card gems 1,040) over the price is 3.0 to 6.0 for EVERY bundle (owner Final Change 1), and the UI shows the same number
                double m = BundleWorth.Multiplier(b, pw, 0);
                Assert.That(m, Is.InRange(3.0, 6.0), b.Id);
                Assert.AreEqual(b.TotalValueGems(pw) / b.PriceGems, m, 1e-9);
                Assert.That(BundleWorth.Text(b), Does.Match("^Worth x[3-6]\\.[0-9]$"), b.Id);
                Assert.That(b.Joke, Is.Not.Empty, b.Id + " has a joke");
                Assert.That(b.Joke.Length, Is.InRange(10, 140), b.Id);
                ratios.Add(m);
            }
            Assert.Greater(ratios.Max() - ratios.Min(), 2.8, "the multiplier is spread over the whole band, not constant");
            Assert.That(ratios.Average(), Is.InRange(4.15, 4.35), "average about 4.25 (rate 50, coins x2, 2026-12-19)");
            Assert.AreEqual(200, catalog.All.Min(b => b.PriceGems));
            Assert.AreEqual(1000, catalog.All.Max(b => b.PriceGems));
        }

        [Test]
        public void TheCardTableIsTheOneTierGemsTable()
        {
            // owner Final Change 1 (2026-11-22): Common 50, Uncommon 40, Rare 10; gem value = hero card gem price
            Assert.AreEqual(new[] { CharacterRarity.Common, CharacterRarity.Uncommon, CharacterRarity.Rare }, BundleCards.Tiers);
            Assert.AreEqual(new[] { 50, 40, 10 }, BundleCards.Weights);
            Assert.AreEqual(new[] { 400, 1200, 3600 }, BundleCards.TierGems);
            for (int i = 0; i < BundleCards.Tiers.Length; i++) Assert.AreEqual(HeroPurchase.GemPrice(BundleCards.Tiers[i]), BundleCards.TierGems[i]);
            Assert.AreEqual(1040.0, BundleCards.ExpectedGems, 1e-9);
        }

        [Test]
        public void WorthIsAMultiplierInGemsWithNoDollars()
        {
            PowerUpCatalog pw = PowerUpCatalog.BuiltIn();
            int gemPrice = pw.Get("pw_safety_net").GemPrice;
            BundleDef d = Def("w", 200, 2000, Pw("pw_safety_net", 2));
            double visible = 2000 / 50.0 + 2.0 * gemPrice;
            Assert.AreEqual(visible / 200.0, BundleWorth.Multiplier(d, pw, 0), 1e-9, "no card: visible contents only");
            Assert.AreEqual(0.0, BundleWorth.Multiplier(null), 1e-9);
            d.HiddenCard = true;
            Assert.AreEqual((visible + BundleCards.ExpectedGems) / 200.0, BundleWorth.Multiplier(d, pw, 0), 1e-9, "the card adds its EXPECTED gem value");
            Assert.AreEqual((visible + BundleCards.ExpectedGems) / 140.0, BundleWorth.Multiplier(d, pw, 140), 1e-9, "the timer offer divides by the gems really paid");
            Assert.That(BundleWorth.Text(d), Does.StartWith("Worth x"));
            Assert.AreEqual(BundleWorth.Text(d), BundleWorth.Text(d, 140), "the timer offer shows the worth at the LIST price (same as the card)");
            Assert.That(BundleWorth.Line(d, 0), Does.Match("^Worth x[0-9]\\.[0-9] for 200 gems$"));
            Assert.That(BundleWorth.Line(d, 140), Does.Match("^Worth x[0-9]\\.[0-9] for 140 gems$"));
        }

        [Test]
        public void NoDollarsInTheBundleUiOrDataSources()
        {
            string[] files =
            {
                "Assets/_Game/Economy/Bundles.cs", "Assets/_Game/Economy/BundleCards.cs", "Assets/_Game/Economy/ProgressService.Bundles.cs",
                "Assets/_Game/Gameplay/BundlesScreen.cs", "Assets/_Game/Gameplay/BundleTimerButton.cs", "Content/economy/bundles.json",
            };
            foreach (string f in files)
            {
                string text = File.ReadAllText(Path.Combine(ProjectRoot, f));
                Assert.That(text.Contains("$"), Is.False, f + " has a dollar sign");
                Assert.That(text.Contains("Usd") || text.Contains("USD"), Is.False, f + " mentions USD");
                Assert.That(text.Contains("Dollar"), Is.False, f + " mentions dollars");
            }
        }

        [Test]
        public void EveryBundleHasItsOwnJokeAndThePoolVersionIs6()
        {
            Assert.AreEqual(6, BundleCatalog.PoolVersion, "old saved offers redraw (pool redrawn 2026-12-19: rate 50, coins x2)");
            Assert.AreEqual(2000, catalog.All.Select(b => b.Joke).Distinct().Count(), "2,000 different one-liners");
        }

        [Test]
        public void BundlesAreUnique()
        {
            Assert.AreEqual(2000, catalog.All.Select(b => b.Id).Distinct().Count());
            Assert.AreEqual(2000, catalog.All.Select(b => b.Name).Distinct().Count());
            int sigs = catalog.All.Select(b => b.Coins + "|" + string.Join(",", b.PowerUps.OrderBy(p => p.Id).Select(p => p.Id + "x" + p.Count))).Distinct().Count();
            Assert.AreEqual(2000, sigs, "no two bundles share their contents");
        }

        [Test]
        public void TheResourcesCopyEqualsTheSourceFile()
        {
            BundleCatalog fromResources = BundleCatalog.LoadFromResources();
            Assert.AreEqual(catalog.Count, fromResources.Count, "Assets/Resources/Content/bundles.json must be the copy written by gen_bundles.py");
            Assert.AreEqual(catalog.All[0].Id, fromResources.All[0].Id);
            Assert.AreEqual(catalog.All[1999].Coins, fromResources.All[1999].Coins);
        }

        [Test]
        public void BrokenJsonGivesAnEmptyCatalogAndSkipsBadEntries()
        {
            Assert.AreEqual(0, BundleCatalog.FromJson("not json").Count);
            BundleCatalog c = BundleCatalog.FromJson("[{\"id\":\"a\",\"name\":\"A\",\"tier\":1,\"priceGems\":200,\"coins\":1000,\"powerups\":[{\"id\":\"pw_nope\",\"count\":1}],\"hiddenCard\":true}," +
                                                      "{\"id\":\"b\",\"name\":\"B\",\"tier\":1,\"priceGems\":200,\"coins\":1000,\"powerups\":[{\"id\":\"pw_safety_net\",\"count\":2}],\"hiddenCard\":true}]");
            Assert.AreEqual(1, c.Count);
            Assert.AreEqual("b", c.All[0].Id);
        }

        // ---- the hidden hero card ----

        static BundleDef CardBundle(string id, int price)
        {
            BundleDef d = Def(id, price, 12000, Pw("pw_safety_net", 1));
            d.HiddenCard = true;
            return d;
        }

        static int TotalCopies(ProgressService svc)
        {
            int n = 0;
            foreach (CharacterSpec c in CharacterDefs.All) n += svc.Copies(c.Id);
            return n;
        }

        [Test]
        public void BuyingAddsExactlyOneCommonUncommonOrRareCardInTheSameSave()
        {
            ProgressService svc = NewService();
            svc.AddGems(5000);
            BundleDef d = CardBundle("c1", 600);
            int before = TotalCopies(svc);
            int saves = 0;
            svc.Changed += () => saves++;
            CharacterSpec card;
            Assert.AreEqual(BundleResult.Ok, svc.TryBuyBundle(d, out card));
            Assert.NotNull(card);
            Assert.That((int)card.Rarity, Is.InRange((int)CharacterRarity.Common, (int)CharacterRarity.Rare), "a bundle card is Common, Uncommon or Rare");
            Assert.AreEqual(before + 1, TotalCopies(svc), "exactly one copy added");
            Assert.AreEqual(card.Id == "momo" ? 2 : 1, svc.Copies(card.Id), "a Common card of the starter hero is one more copy of Momo");
            Assert.AreEqual(1, saves, "wallet, contents and the card in one save");
            Assert.AreEqual(4400, svc.Gems);
        }

        [Test]
        public void ABundleWithoutACardAddsNoCopy()
        {
            ProgressService svc = NewService();
            svc.AddGems(500);
            int before = TotalCopies(svc);
            CharacterSpec card;
            Assert.AreEqual(BundleResult.Ok, svc.TryBuyBundle(Def("n", 300, 1000, Pw("pw_safety_net", 1)), out card));
            Assert.IsNull(card);
            Assert.AreEqual(before, TotalCopies(svc));
        }

        [Test]
        public void AFreshAccountOnlyGetsMomosLineAndAFailedBuyDrawsNothing()
        {
            ProgressService svc = NewService();
            svc.AddGems(600 * 40);
            int copiesBefore = TotalCopies(svc);
            var region1 = new HashSet<string>(new[] { "momo" });
            for (int i = 0; i < 40; i++)
            {
                CharacterSpec card;
                svc.TryBuyBundle(CardBundle("c" + i, 600), out card);
                Assert.IsTrue(region1.Contains(card.LineId), card.Id + ": only region 1 is open, so only the region 1 lines can be the card");
                Assert.IsTrue(card.Rarity >= CharacterRarity.Common && card.Rarity <= CharacterRarity.Rare, card.Id + ": a bundle card is Common, Uncommon or Rare");
            }
            Assert.AreEqual(copiesBefore + 40, TotalCopies(svc), "every purchase added exactly one copy");

            ProgressService poor = NewService();
            poor.AddGems(10);
            string snap = Snapshot(poor);
            CharacterSpec none;
            Assert.AreEqual(BundleResult.NotEnoughGems, poor.TryBuyBundle(CardBundle("c", 600), out none));
            Assert.IsNull(none);
            Assert.AreEqual(snap, Snapshot(poor), "nothing changed, no draw consumed");
        }

        [Test]
        public void TheCardPoolGrowsWithTheOpenRegions()
        {
            ProgressService svc = NewService();
            Assert.AreEqual(1, svc.BundleOpenRegionCount());
            CollectionAssert.AreEquivalent(new[] { "momo" }, svc.BundleCardPool(CharacterRarity.Common).Select(c => c.Id));   // a Common card = the base hero of an open region
            CollectionAssert.AreEquivalent(new[] { "momo_u" }, svc.BundleCardPool(CharacterRarity.Uncommon).Select(c => c.Id));
            CollectionAssert.AreEquivalent(new[] { "momo_r" }, svc.BundleCardPool(CharacterRarity.Rare).Select(c => c.Id));
            CollectionAssert.AreEquivalent(new[] { "momo_e" }, svc.BundleCardPool(CharacterRarity.Epic).Select(c => c.Id));
            svc.Data.UnlockedRegions.Add(repo.GetRegionByIndex(2).Id);
            svc.Data.UnlockedRegions.Add(repo.GetRegionByIndex(3).Id);
            Assert.AreEqual(3, svc.BundleOpenRegionCount());
            CollectionAssert.AreEquivalent(new[] { "momo", "forestgirl", "beachotter" }, svc.BundleCardPool(CharacterRarity.Common).Select(c => c.Id));
            CollectionAssert.AreEquivalent(new[] { "momo_u", "forestgirl_u", "beachotter_u" }, svc.BundleCardPool(CharacterRarity.Uncommon).Select(c => c.Id));
            svc.AddGems(600 * 60);
            var seen = new HashSet<string>();
            for (int i = 0; i < 60; i++)
            {
                CharacterSpec card;
                svc.TryBuyBundle(CardBundle("c" + i, 600), out card);
                seen.Add(card.Id);
            }
            var lines = new HashSet<string>(seen.Select(id => CharacterDefs.Get(id).LineId));
            Assert.IsTrue(lines.IsSubsetOf(new[] { "momo", "forestgirl", "beachotter" }), string.Join(",", seen));   // regions 4 and 5 are closed
            Assert.Greater(seen.Count, 1, "the pick varies");
        }

        [Test]
        public void AnOldPoolSaveRedrawsItsOffers()
        {
            ProgressService a = NewService();
            List<BundleDef> first = a.CurrentBundleOffers();
            Assert.AreEqual(BundleCatalog.PoolVersion, store.Load().Bundles.PoolVersion);
            SaveData saved = store.Load();   // pretend the save came from the old 540 to 3,000 gem pool
            saved.Bundles.PoolVersion = 0;
            store.Save(saved);
            ProgressService b = NewService();
            List<BundleDef> second = b.CurrentBundleOffers();
            Assert.AreEqual(6, second.Count);
            Assert.AreEqual(BundleCatalog.PoolVersion, b.Data.Bundles.PoolVersion);
            Assert.AreEqual(6, first.Count);
        }

        [Test]
        public void CardDrawsAreRepeatableFromTheSeedAndCounter()
        {
            string Run()
            {
                store = new MemorySaveStore();   // each run starts from an empty save (the shared store would carry the seed and counter over)
                var svc = NewService();
                svc.AddGems(60000);
                var ids = new List<string>();
                for (int i = 0; i < 30; i++) { CharacterSpec c; svc.TryBuyBundle(CardBundle("c", 600), out c); ids.Add(c.Id); }
                return string.Join(",", ids);
            }
            Assert.AreEqual(Run(), Run());
        }

        [Test]
        public void TheTimerOfferAlsoGivesTheHiddenCard()
        {
            var svc = NewService(BundleCatalog.FromDefs(new[] { CardBundle("only", 600) }));
            svc.AddGems(2000);
            now = OfferStart(svc, 0);
            Assert.NotNull(svc.CurrentTimerOffer(now));
            int before = TotalCopies(svc);
            CharacterSpec card;
            Assert.AreEqual(BundleResult.Ok, svc.TryBuyTimerOffer(now, out card));
            Assert.NotNull(card);
            Assert.AreEqual(before + 1, TotalCopies(svc));
            Assert.AreEqual(2000 - svc.TimerOfferPrice(CardBundle("only", 600)), svc.Gems);
        }

        [Test]
        public void TheCardCountSurvivesASaveRoundTrip()
        {
            ProgressService a = NewService();
            a.AddGems(2000);
            CharacterSpec c;
            a.TryBuyBundle(CardBundle("c", 600), out c);
            var b = NewService();
            Assert.AreEqual(a.Copies(c.Id), b.Copies(c.Id));
            Assert.AreEqual(1, store.Load().Bundles.CardDraws);
        }

        // ---- buying ----

        [Test]
        public void BuyingPaysGemsAndGrantsEverythingInOneSave()
        {
            ProgressService svc = NewService();
            svc.AddGems(500);
            svc.AddCoins(100);
            svc.GrantPowerUp("pw_safety_net", 2);
            BundleDef d = Def("t1", 300, 12000, Pw("pw_safety_net", 3), Pw("pw_rocket", 1));
            int changed = 0;
            svc.Changed += () => changed++;
            Assert.AreEqual(BundleResult.Ok, svc.TryBuyBundle(d));
            Assert.AreEqual(1, changed, "one save");
            Assert.AreEqual(500 - 300, svc.Gems);
            Assert.AreEqual(12100, svc.Coins);
            Assert.AreEqual(5, svc.PowerUpCount("pw_safety_net"));
            Assert.AreEqual(1, svc.PowerUpCount("pw_rocket"));
        }

        [Test]
        public void BuyingWithTooFewGemsChangesNothing()
        {
            ProgressService svc = NewService();
            svc.AddGems(299);
            string before = Snapshot(svc);
            Assert.AreEqual(BundleResult.NotEnoughGems, svc.TryBuyBundle(Def("t1", 300, 12000, Pw("pw_safety_net", 3))));
            Assert.AreEqual(before, Snapshot(svc));
        }

        [Test]
        public void BuyingABundleWithAnUnknownPowerUpIsRefusedWithoutPartialGrant()
        {
            ProgressService svc = NewService();
            svc.AddGems(1000);
            string before = Snapshot(svc);
            Assert.AreEqual(BundleResult.Invalid, svc.TryBuyBundle(Def("bad", 300, 12000, Pw("pw_safety_net", 3), Pw("pw_unknown", 1))));
            Assert.AreEqual(before, Snapshot(svc), "nothing was granted and no gems were taken");
            Assert.AreEqual(BundleResult.Invalid, svc.TryBuyBundle((BundleDef)null));
            Assert.AreEqual(BundleResult.Invalid, svc.TryBuyBundle("no_such_bundle"));
        }

        [Test]
        public void GrantsSaturateAndStockHasNoCap()
        {
            ProgressService svc = NewService();
            svc.AddGems(1000);
            svc.AddCoins(int.MaxValue - 5);
            svc.GrantPowerUp("pw_shield", 500);
            Assert.AreEqual(BundleResult.Ok, svc.TryBuyBundle(Def("t1", 200, 10000, Pw("pw_shield", 10))));
            Assert.AreEqual(int.MaxValue, svc.Coins);
            Assert.AreEqual(510, svc.PowerUpCount("pw_shield"), "no stock cap");
        }

        [Test]
        public void BuyingByIdUsesTheListPrice()
        {
            ProgressService svc = NewService();
            BundleDef d = catalog.All[0];
            svc.AddGems(d.PriceGems);
            Assert.AreEqual(BundleResult.Ok, svc.TryBuyBundle(d.Id));
            Assert.AreEqual(0, svc.Gems, "no gems back");
        }

        // ---- the six offers and the refresh ----

        [Test]
        public void SixDistinctOffersAreDrawnOnceAndStayStable()
        {
            ProgressService svc = NewService();
            List<BundleDef> a = svc.CurrentBundleOffers();
            Assert.AreEqual(6, a.Count);
            Assert.AreEqual(6, a.Select(b => b.Id).Distinct().Count());
            List<BundleDef> again = svc.CurrentBundleOffers();
            CollectionAssert.AreEqual(a.Select(b => b.Id), again.Select(b => b.Id), "stable until refreshed");
            var restarted = new ProgressService(repo, store, 5) { Bundles = catalog, BundleClock = () => now };
            CollectionAssert.AreEqual(a.Select(b => b.Id), restarted.CurrentBundleOffers().Select(b => b.Id), "saved across restarts");
        }

        [Test]
        public void RefreshCosts25GemsOnlyAndDrawsSixNewDistinctOnes()
        {
            ProgressService svc = NewService();
            svc.AddCoins(650);
            svc.AddGems(60);
            List<string> first = svc.CurrentBundleOffers().Select(b => b.Id).ToList();

            Assert.AreEqual(BundleResult.Ok, svc.RefreshBundleOffers());
            Assert.AreEqual(650, svc.Coins, "no coins are taken");
            Assert.AreEqual(35, svc.Gems);
            List<string> second = svc.CurrentBundleOffers().Select(b => b.Id).ToList();
            Assert.AreEqual(6, second.Distinct().Count());
            Assert.IsEmpty(second.Intersect(first), "all six are new");

            Assert.AreEqual(BundleResult.Ok, svc.RefreshBundleOffers());
            Assert.AreEqual(650, svc.Coins);
            Assert.AreEqual(10, svc.Gems);
            List<string> third = svc.CurrentBundleOffers().Select(b => b.Id).ToList();
            Assert.AreEqual(6, third.Distinct().Count());
            Assert.IsEmpty(third.Intersect(second));
        }

        [Test]
        public void RefreshWithAShortWalletChangesNothingAndCoinsNeverPay()
        {
            ProgressService svc = NewService();
            svc.AddCoins(100000);
            svc.AddGems(24);
            svc.CurrentBundleOffers();
            string before = Snapshot(svc);
            Assert.AreEqual(BundleResult.NotEnoughGems, svc.RefreshBundleOffers());
            Assert.AreEqual(before, Snapshot(svc));
        }

        [Test]
        public void DrawsAreRepeatableFromTheStoredSeedAndCounter()
        {
            ProgressService a = NewService();
            a.AddGems(100);
            ProgressService b = new ProgressService(repo, new MemorySaveStore(), 5) { Bundles = catalog, BundleClock = () => now };
            b.AddGems(100);
            CollectionAssert.AreEqual(a.CurrentBundleOffers().Select(x => x.Id), b.CurrentBundleOffers().Select(x => x.Id));
            a.RefreshBundleOffers();
            b.RefreshBundleOffers();
            CollectionAssert.AreEqual(a.CurrentBundleOffers().Select(x => x.Id), b.CurrentBundleOffers().Select(x => x.Id));
        }

        [Test]
        public void ASmallCatalogStillGivesDistinctOffers()
        {
            var defs = new List<BundleDef>();
            for (int i = 0; i < 8; i++) defs.Add(Def("s" + i, 200, 1000 + i, Pw("pw_safety_net", 1)));
            ProgressService svc = NewService(BundleCatalog.FromDefs(defs));
            svc.AddGems(100);
            Assert.AreEqual(6, svc.CurrentBundleOffers().Select(b => b.Id).Distinct().Count());
            Assert.AreEqual(BundleResult.Ok, svc.RefreshBundleOffers());
            Assert.AreEqual(6, svc.CurrentBundleOffers().Select(b => b.Id).Distinct().Count());
            ProgressService empty = NewService(BundleCatalog.FromDefs(new BundleDef[0]));
            Assert.AreEqual(0, empty.CurrentBundleOffers().Count);
            Assert.AreEqual(BundleResult.Invalid, empty.RefreshBundleOffers());
        }

        // ---- the daily offer (BundleSchedule) ----

        /// <summary>Start of the scheduled offer <paramref name="day"/> days after T0, as UTC (the service runs with a zero local offset).</summary>
        DateTime OfferStart(ProgressService svc, int day)
        {
            return BundleSchedule.StartLocal(svc.BundleScheduleSeed, T0.Date.AddDays(day));
        }

        [Test]
        public void TheOfferRunsOnceADayForSixtyMinutesAtTheScheduledTime()
        {
            ProgressService svc = NewService();
            DateTime start = OfferStart(svc, 0);
            Assert.IsNull(svc.CurrentTimerOffer(start.AddSeconds(-1)));
            BundleDef d = svc.CurrentTimerOffer(start);
            Assert.IsNotNull(d);
            Assert.AreEqual(catalog.All[BundleSchedule.BundleIndex(svc.BundleScheduleSeed, BundleSchedule.DayNumber(start), catalog.Count)].Id, d.Id);
            Assert.AreEqual(3600, svc.TimerOfferSecondsLeft(start));
            Assert.AreEqual(900, svc.TimerOfferSecondsLeft(start.AddMinutes(45)), "opening mid-window shows the remaining time only");
            Assert.AreEqual(1, svc.TimerOfferSecondsLeft(start.AddSeconds(3599)));
            Assert.IsNull(svc.CurrentTimerOffer(start.AddSeconds(3600)), "ends after 60 minutes");
            Assert.AreEqual(0, svc.TimerOfferSecondsLeft(start.AddSeconds(3600)));
            Assert.AreEqual(BundleResult.Invalid, svc.TryBuyTimerOffer(start.AddSeconds(3601)));
        }

        [Test]
        public void TheOfferPriceUsesTodaysPercentRoundedUp()
        {
            ProgressService svc = NewService();
            var seen = new HashSet<int>();
            for (int day = 0; day < 60; day++)
            {
                now = OfferStart(svc, day);
                int percent = svc.TimerOfferPercent(now);
                Assert.That(percent, Is.EqualTo(30).Or.EqualTo(40).Or.EqualTo(50));
                seen.Add(percent);
                Assert.AreEqual((230 * (100 - percent) + 99) / 100, svc.TimerOfferPrice(Def("p", 230, 1)));
                Assert.AreEqual((195 * (100 - percent) + 99) / 100, svc.TimerOfferPrice(Def("p", 195, 1)));
                BundleDef d = svc.CurrentTimerOffer(now);
                Assert.AreEqual((d.PriceGems * (100 - percent) + 99) / 100, svc.TimerOfferPrice(d));
            }
            Assert.AreEqual(3, seen.Count);
        }

        [Test]
        public void BuyingTheOfferPaysTheDiscountAndEndsItForToday()
        {
            ProgressService svc = NewService();
            now = OfferStart(svc, 0);
            BundleDef d = svc.CurrentTimerOffer(now);
            int price = svc.TimerOfferPrice(d);
            svc.AddGems(price - 1);
            string before = Snapshot(svc);
            Assert.AreEqual(BundleResult.NotEnoughGems, svc.TryBuyTimerOffer(now));
            Assert.AreEqual(before, Snapshot(svc));
            svc.AddGems(1);
            Assert.AreEqual(BundleResult.Ok, svc.TryBuyTimerOffer(now));
            Assert.AreEqual(0, svc.Gems, "no gems back");
            Assert.AreEqual(d.Coins, svc.Coins);
            Assert.IsNull(svc.CurrentTimerOffer(now), "one purchase per day");
            Assert.AreEqual(BundleSchedule.DayNumber(now), store.Load().Bundles.OfferDoneDay);
            Assert.IsNull(NewService().CurrentTimerOffer(now.AddSeconds(5)), "saved across restarts");
            Assert.IsNotNull(svc.CurrentTimerOffer(OfferStart(svc, 1)), "tomorrow has its own offer");
        }

        [Test]
        public void ClosingEndsTodayAndAClockSetBackNeverReopens()
        {
            ProgressService svc = NewService();
            now = OfferStart(svc, 1);
            svc.DismissTimerOffer();
            Assert.IsNull(svc.CurrentTimerOffer(now));
            Assert.AreEqual(BundleSchedule.DayNumber(now), svc.BundleOfferDoneDay);
            Assert.IsNull(svc.CurrentTimerOffer(OfferStart(svc, 0)), "a day before the done day");
            Assert.IsNull(svc.CurrentTimerOffer(now));
            now = OfferStart(svc, 0);
            svc.DismissTimerOffer();   // nothing runs: the done day stays
            Assert.AreEqual(BundleSchedule.DayNumber(T0) + 1, svc.BundleOfferDoneDay);
            Assert.IsNotNull(svc.CurrentTimerOffer(OfferStart(svc, 2)));
        }

        [Test]
        public void ResetAndACloudSaveDoNotReopenTheOfferOfToday()
        {
            ProgressService svc = NewService();
            now = OfferStart(svc, 0);
            svc.DismissTimerOffer();
            int done = svc.BundleOfferDoneDay;
            svc.ResetAll(now);
            Assert.AreEqual(done, svc.BundleOfferDoneDay);
            svc.ReplaceData(new SaveData());
            Assert.AreEqual(done, svc.BundleOfferDoneDay);
        }

        [Test]
        public void NeverTheSameBundleTwoDaysInARowEvenWithTwoBundles()
        {
            var defs = new List<BundleDef> { Def("x", 200, 5000, Pw("pw_safety_net", 1)), Def("y", 210, 5000, Pw("pw_shield", 1)) };
            ProgressService svc = NewService(BundleCatalog.FromDefs(defs));
            string last = null;
            for (int day = 0; day < 12; day++)
            {
                BundleDef d = svc.CurrentTimerOffer(OfferStart(svc, day));
                Assert.IsNotNull(d);
                Assert.AreNotEqual(last, d.Id);
                last = d.Id;
            }
        }

        [Test]
        public void TheSeedIsSavedBeforeUseAndTheOfferSurvivesARestart()
        {
            ProgressService svc = NewService();
            int seed = svc.BundleScheduleSeed;
            Assert.AreNotEqual(0, seed);
            Assert.AreEqual(seed, store.Load().Bundles.Seed);
            now = OfferStart(svc, 0);
            string id = svc.CurrentTimerOffer(now).Id;
            now = now.AddSeconds(100);
            ProgressService restarted = NewService();
            Assert.AreEqual(id, restarted.CurrentTimerOffer(now).Id);
            Assert.AreEqual(3500, restarted.TimerOfferSecondsLeft(now));
        }

        [Test]
        public void TheWindowFollowsTheLocalTime()
        {
            ProgressService svc = NewService();
            svc.BundleLocalOffset = TimeSpan.FromMinutes(330);
            DateTime startUtc = OfferStart(svc, 0) - TimeSpan.FromMinutes(330);
            Assert.AreEqual(3600, svc.TimerOfferSecondsLeft(startUtc));
            Assert.IsNull(svc.CurrentTimerOffer(startUtc.AddSeconds(-1)));
        }

        [Test]
        public void NoOfferWhenSwitchedOff()
        {
            ProgressService svc = NewService();
            DateTime start = OfferStart(svc, 0);
            svc.BundleOfferEnabled = false;
            Assert.IsNull(svc.CurrentTimerOffer(start));
            Assert.AreEqual(0, svc.TimerOfferSecondsLeft(start));
        }

        [Test]
        public void TheOldPlayTimeFieldsInASaveAreIgnored()
        {
            SaveData old = JsonConvert.DeserializeObject<SaveData>("{\"version\":2,\"bundles\":{\"seed\":7,\"timerStarted\":true,\"timerNextSec\":3.5,\"timerOffer\":\"bnd_0001\","
                + "\"timerExpiry\":5,\"timerLast\":\"bnd_0002\",\"timerCount\":2,\"cardDraws\":4,\"heroBuys\":3}}");
            Assert.AreEqual(7, old.Bundles.Seed);
            Assert.AreEqual(4, old.Bundles.CardDraws);
            Assert.AreEqual(3, old.Bundles.HeroBuys);
            Assert.AreEqual(0, old.Bundles.OfferDoneDay);
        }

        [Test]
        public void SaveRoundTripKeepsOffersAndCounters()
        {
            ProgressService svc = NewService();
            svc.AddGems(100);
            svc.CurrentBundleOffers();
            svc.RefreshBundleOffers();
            SaveData loaded = store.Load();
            Assert.AreEqual(6, loaded.Bundles.Offers.Count);
            Assert.AreEqual(2, loaded.Bundles.Draws);
            Assert.AreNotEqual(0, loaded.Bundles.Seed);
            // an old save without the field loads with an empty state
            SaveData old = JsonConvert.DeserializeObject<SaveData>("{\"version\":2,\"coins\":5}");
            Assert.IsNotNull(old.Bundles);
            Assert.AreEqual(0, old.Bundles.Offers.Count);
            // a null field is repaired on first use
            old.Bundles = null;
            var m = new MemorySaveStore();
            m.Save(old);
            var healed = new ProgressService(repo, m, 5) { Bundles = catalog, BundleClock = () => now };
            Assert.AreEqual(6, healed.CurrentBundleOffers().Count);
        }

        [Test]
        public void ResetAllClearsTheBundleState()
        {
            ProgressService svc = NewService();
            svc.CurrentBundleOffers();
            svc.ResetAll();
            Assert.AreEqual(0, svc.Data.Bundles.Offers.Count);
            Assert.AreEqual(6, svc.CurrentBundleOffers().Count);
        }
    }

    /// <summary>Other edit mode tests never see the wall-clock daily bundle offer (BundleTests switches it on for its own services).</summary>
    [SetUpFixture]
    public class NoDailyBundleOfferInEditModeTests
    {
        [OneTimeSetUp] public void Off() { ProgressService.BundleOffersOffByDefault = true; }
        [OneTimeTearDown] public void Back() { ProgressService.BundleOffersOffByDefault = false; }
    }
}
