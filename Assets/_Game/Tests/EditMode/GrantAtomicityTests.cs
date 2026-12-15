using System;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Monetization;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>Audit Phase 2: B4 (one save per grant), B5 (cloud fingerprint per power-up type), B6 (gem pack found by product id).</summary>
    public class GrantAtomicityTests
    {
        sealed class CountingStore : ISaveStore
        {
            public readonly MemorySaveStore Inner = new MemorySaveStore();
            public int Saves;
            public SaveData Load() { return Inner.Load(); }
            public void Save(SaveData data) { Saves++; Inner.Save(data); }
        }

        [Test]
        public void OpeningTenChestsSavesOnceSoPaymentAndHeroesLandTogether()
        {
            var store = new CountingStore();
            var svc = new ProgressService(ContentRepository.LoadFromResources(), store, 5);
            svc.Data.Bundles = new BundleSaveData { Seed = 4711 };
            svc.AddGems(10000);
            int before = store.Saves;
            List_Open(svc);
            Assert.AreEqual(before + 1, store.Saves, "one save holds the gems spent, the coins, power-ups and every hero card");
            Assert.AreEqual(6000, svc.Gems, "10 Iron chests cost 4,000 gems");
        }

        static void List_Open(ProgressService svc)
        {
            System.Collections.Generic.List<ChestContents> contents;
            Assert.AreEqual(ChestOpenResult.Ok, svc.TryOpenChests(ChestKind.Iron, 10, out contents));
            Assert.AreEqual(10, contents.Count);
        }

        [Test]
        public void ApplyGrantSavesOnceAndAddsEverything()
        {
            var store = new CountingStore();
            var svc = new ProgressService(ContentRepository.LoadFromResources(), store, 5);
            int gems = svc.Gems, coins = svc.Coins;
            string hero = CharacterDefs.All[0].Id;
            int copies = svc.Copies(hero);
            var g = new Grant { Gems = 7, Coins = 300 };
            g.AddCard(hero).AddCard(hero).AddPowerUp("pw_shield", 2);
            int before = store.Saves;
            svc.ApplyGrant(g);
            Assert.AreEqual(before + 1, store.Saves);
            Assert.AreEqual(gems + 7, svc.Gems);
            Assert.AreEqual(coins + 300, svc.Coins);
            Assert.AreEqual(copies + 2, svc.Copies(hero));
            Assert.AreEqual(2, svc.PowerUpCount("pw_shield"));
        }

        [Test]
        public void FingerprintSeesASwapOfPowerUpTypes()
        {
            var a = new SaveData();
            var b = new SaveData();
            a.Inventory.Powerups["pw_shield"] = 3;
            b.Inventory.Powerups["pw_flight"] = 3;   // same total, other type
            Assert.AreNotEqual(SaveSync.Fingerprint(a), SaveSync.Fingerprint(b));
            var c = new SaveData();
            c.Inventory.Powerups["pw_flight"] = 1;
            c.Inventory.Powerups["pw_shield"] = 2;
            var d = new SaveData();
            d.Inventory.Powerups["pw_shield"] = 2;
            d.Inventory.Powerups["pw_flight"] = 1;
            Assert.AreEqual(SaveSync.Fingerprint(c), SaveSync.Fingerprint(d), "insertion order must not matter");
        }

        [Test]
        public void PaidGemPackIsGrantedEvenWhenContentChangedItsAmount()
        {
            ContentRepository repo = ContentRepository.LoadFromResources();
            GemPackDef pack = null;
            foreach (GemPackDef p in ShopCatalog.FromRepository(repo).GemPacks) if (p.Sku == ProductCatalog.Gems100) pack = p;
            Assert.IsNotNull(pack);
            pack.Gems = 120;   // content differs from the hardcoded 100 of ProductCatalog
            var svc = new ProgressService(repo, new MemorySaveStore(), 5);
            int before = svc.Gems;
            Assert.AreEqual(StorePurchaseOutcome.Granted, svc.ApplyStorePurchase(ProductCatalog.Gems100, "GPA.B6", new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)));
            Assert.Greater(svc.Gems, before);
        }
    }
}
