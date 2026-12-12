using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>First-time help (owner 2026-11-25): the seen marks, the Help switch that turns itself off when every topic was seen, Show help again, the save fields and the table itself.</summary>
    public class HelpTests
    {
        const string HelpKey = "settings.help";
        const string HelpDefaultKey = "settings.help.defaulton";
        int? oldHelp, oldDefault;

        static int? Stored(string key) { return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null; }

        static void Restore(string key, int? value)
        {
            if (value.HasValue) PlayerPrefs.SetInt(key, value.Value);
            else PlayerPrefs.DeleteKey(key);
        }

        [SetUp]
        public void SetUp()
        {
            oldHelp = Stored(HelpKey);
            oldDefault = Stored(HelpDefaultKey);
            GameSession.Reset();
            PlayerPrefs.SetInt(HelpKey, 0);
            PlayerPrefs.DeleteKey(HelpDefaultKey);
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Reset();
            Restore(HelpKey, oldHelp);
            Restore(HelpDefaultKey, oldDefault);
            PlayerPrefs.Save();
        }

        static ProgressService NewService()
        {
            return new ProgressService(ContentRepository.LoadFromResources(), new MemorySaveStore(), 5);
        }

        static List<string> AllIds() { return new List<string>(HelpTable.AllIds()); }

        // ---------------- pure list logic ----------------

        [Test]
        public void MarksAreAddedOnceAndReset()
        {
            var seen = new List<string>();
            Assert.IsFalse(HelpProgress.IsSeen(seen, "map"));
            Assert.IsTrue(HelpProgress.Mark(seen, "map"));
            Assert.IsFalse(HelpProgress.Mark(seen, "map"), "a second mark is not a change");
            Assert.IsTrue(HelpProgress.IsSeen(seen, "map"));
            Assert.IsFalse(HelpProgress.Mark(seen, ""));
            HelpProgress.Reset(seen);
            Assert.AreEqual(0, seen.Count);
            Assert.IsFalse(HelpProgress.IsSeen(seen, "map"));
        }

        [Test]
        public void AllSeenNeedsEveryId()
        {
            var seen = new List<string> { "a", "b" };
            Assert.IsTrue(HelpProgress.AllSeen(seen, new[] { "a", "b" }));
            Assert.IsFalse(HelpProgress.AllSeen(seen, new[] { "a", "b", "c" }));
            Assert.IsTrue(HelpProgress.AllSeen(seen, new string[0]));
        }

        // ---------------- the switch, the marks and the auto-off ----------------

        [Test]
        public void HelpShowsOnlyWhenTheSwitchIsOnAndTheTopicIsNew()
        {
            ProgressService p = NewService();
            Assert.IsFalse(HelpState.ShouldShow(p, HelpTable.Map));
            GameSettings.Help = true;
            Assert.IsTrue(HelpState.ShouldShow(p, HelpTable.Map));
            HelpState.MarkSeen(p, new[] { HelpTable.Map });
            Assert.IsFalse(HelpState.ShouldShow(p, HelpTable.Map), "shown once only");
            Assert.IsTrue(HelpState.ShouldShow(p, HelpTable.Levels));
            Assert.IsFalse(HelpState.ShouldShow(p, "no_such_topic"));
            GameSettings.Help = false;
        }

        [Test]
        public void UnseenKeepsOrderAndSkipsSeenAndUnknown()
        {
            ProgressService p = NewService();
            GameSettings.Help = true;
            HelpState.MarkSeen(p, new[] { HelpTable.ShopSubscription });
            List<string> unseen = HelpState.Unseen(p, new[] { HelpTable.ShopSubscription, HelpTable.ShopChests, "nope" });
            CollectionAssert.AreEqual(new[] { HelpTable.ShopChests }, unseen);
            GameSettings.Help = false;
            Assert.AreEqual(0, HelpState.Unseen(p, new[] { HelpTable.ShopChests }).Count, "switch off: nothing is due");
        }

        [Test]
        public void SwitchTurnsItselfOffWhenEveryTopicIsSeen()
        {
            ProgressService p = NewService();
            GameSettings.Help = true;
            List<string> ids = AllIds();
            Assert.Greater(ids.Count, 10);
            for (int i = 0; i < ids.Count - 1; i++)
            {
                Assert.IsFalse(HelpState.MarkSeen(p, new[] { ids[i] }), "still topics left at " + i);
                Assert.IsTrue(GameSettings.Help, "the switch stays on while a topic is left");
            }
            Assert.IsTrue(HelpState.MarkSeen(p, new[] { ids[ids.Count - 1] }), "the last topic turns the switch off");
            Assert.IsFalse(GameSettings.Help);
            CollectionAssert.AreEquivalent(ids, p.Data.HelpSeen);
        }

        [Test]
        public void MarkingSeveralTopicsAtOnceCanFinishTheSet()
        {
            ProgressService p = NewService();
            GameSettings.Help = true;
            Assert.IsTrue(HelpState.MarkSeen(p, AllIds()));
            Assert.IsFalse(GameSettings.Help);
        }

        [Test]
        public void ShowHelpAgainForgetsTheMarksAndTurnsTheSwitchOn()
        {
            ProgressService p = NewService();
            GameSettings.Help = true;
            HelpState.MarkSeen(p, AllIds());
            Assert.IsFalse(GameSettings.Help);
            HelpState.ShowAgain(p);
            Assert.IsTrue(GameSettings.Help);
            Assert.AreEqual(0, p.Data.HelpSeen.Count);
            Assert.IsTrue(HelpState.ShouldShow(p, HelpTable.Map));
            GameSettings.Help = false;
        }

        [Test]
        public void MarksSurviveASaveRoundTripAndAQuietSaveRaisesTheQuietEvent()
        {
            var store = new MemorySaveStore();
            var p = new ProgressService(ContentRepository.LoadFromResources(), store, 5);
            int quiet = 0, loud = 0;
            p.QuietChanged += () => quiet++;
            p.Changed += () => loud++;
            Assert.IsFalse(p.IsHelpSeen(HelpTable.Map));
            p.MarkHelpSeen(new[] { HelpTable.Map, HelpTable.Levels }, HelpTable.AllIds());
            Assert.AreEqual(1, quiet, "one quiet save for both marks");
            Assert.AreEqual(0, loud, "a help mark is not a wallet change");
            p.MarkHelpSeen(new[] { HelpTable.Map }, HelpTable.AllIds());
            Assert.AreEqual(1, quiet, "nothing new, nothing saved");
            var again = new ProgressService(ContentRepository.LoadFromResources(), store, 5);
            Assert.IsTrue(again.IsHelpSeen(HelpTable.Map));
            Assert.IsTrue(again.IsHelpSeen(HelpTable.Levels));
            Assert.IsFalse(again.IsHelpSeen(HelpTable.Merge));
        }

        [Test]
        public void ResetProgressKeepsTheHelpMarks()
        {
            ProgressService p = NewService();
            p.MarkHelpSeen(new[] { HelpTable.Map }, HelpTable.AllIds());
            p.ResetAll();
            Assert.IsTrue(p.IsHelpSeen(HelpTable.Map), "the marks belong to the phone, not to the progress");
        }

        // ---------------- save fields ----------------

        [Test]
        public void SaveFieldsAreAdditiveAndTheSwitchTravelsWithTheSettings()
        {
            Assert.AreEqual(0, JsonConvert.DeserializeObject<SaveData>("{\"version\":1}").HelpSeen.Count, "an old save loads with no marks");
            var d = new SaveData();
            d.HelpSeen.Add("map");
            string json = JsonConvert.SerializeObject(d);
            StringAssert.Contains("\"helpSeen\":[\"map\"]", json);
            var a = new SyncedSettings();
            var b = new SyncedSettings { Help = false };
            Assert.IsTrue(a.Help, "default ON");
            Assert.IsFalse(a.SameAs(b));
            Assert.IsFalse(a.SameAs(new SyncedSettings { HelpDefaultOn = true }));
            StringAssert.Contains("\"help\":false", JsonConvert.SerializeObject(b));
            Assert.IsFalse(JsonConvert.DeserializeObject<SyncedSettings>("{\"help\":false}").HelpDefaultOn, "an older block has no marker");
        }

        // ---------------- on by default (owner 2026-12-12) ----------------

        /// <summary>A save written before the change: the old default "off" in its settings, no marker.</summary>
        static SaveData OldSave(params string[] seen)
        {
            var d = new SaveData { Settings = new SyncedSettings { Help = false } };
            d.HelpSeen.AddRange(seen);
            return d;
        }

        /// <summary>A start of the app on this save: the session, then what EnsureInit does for Help. The device's PlayerPrefs stay as they are.</summary>
        static ProgressService Start(MemorySaveStore store)
        {
            int? device = Stored(HelpKey);
            GameSession.InitForTests(store);
            Restore(HelpKey, device);   // InitForTests forgets the stored switch; a real start does not
            GameSettings.MigrateHelpDefault(GameSession.Progress);
            return GameSession.Progress;
        }

        static void FreshDevice()
        {
            PlayerPrefs.DeleteKey(HelpKey);
            PlayerPrefs.DeleteKey(HelpDefaultKey);
        }

        /// <summary>What AccountSync.ApplyCloud does with the Help switch.</summary>
        static void Adopt(ProgressService p, SaveData cloud)
        {
            p.ReplaceData(JsonConvert.DeserializeObject<SaveData>(JsonConvert.SerializeObject(cloud)));
            GameSettings.ApplyFromSave(p.Data.Settings);
        }

        [Test]
        public void ANewPlayerStartsWithHelpOn()
        {
            FreshDevice();
            Assert.IsTrue(GameSettings.Help, "the shipped default");
            ProgressService p = Start(new MemorySaveStore());
            Assert.IsTrue(GameSettings.Help);
            Assert.IsTrue(p.Data.Settings.Help);
            Assert.IsTrue(HelpState.ShouldShow(p, HelpTable.Map));
        }

        [Test]
        public void TestSessionsStartWithHelpOff()
        {
            GameSession.InitForTests(new MemorySaveStore());
            Assert.IsFalse(GameSettings.Help);
            PlayerPrefs.DeleteKey(HelpKey);
            Assert.IsFalse(GameSettings.Help, "also after the preferences are cleared");
        }

        [Test]
        public void AnExistingPlayerIsSwitchedOnOnceAndKeepsTheMarks()
        {
            var store = new MemorySaveStore();
            store.Save(OldSave(HelpTable.Map));
            GameSession.InitForTests(store);
            ProgressService p = GameSession.Progress;
            int events = 0;
            p.QuietChanged += () => events++;
            p.Changed += () => events++;
            GameSettings.MigrateHelpDefault(p);
            Assert.AreEqual(0, events, "an app update alone is not a change to upload");
            Assert.IsTrue(GameSettings.Help);
            Assert.IsTrue(p.Data.Settings.HelpDefaultOn);
            CollectionAssert.AreEqual(new[] { HelpTable.Map }, p.Data.HelpSeen);

            GameSettings.Help = false;
            Start(store);
            Assert.IsFalse(GameSettings.Help, "off stays off after a reload");
            FreshDevice();
            Start(store);
            Assert.IsFalse(GameSettings.Help, "the save alone carries it");
        }

        [Test]
        public void TheSwitchStaysOffWhenEveryTopicWasSeen()
        {
            var store = new MemorySaveStore();
            store.Save(OldSave(AllIds().ToArray()));
            ProgressService p = Start(store);
            Assert.IsFalse(GameSettings.Help);
            Assert.AreEqual(AllIds().Count, p.Data.HelpSeen.Count);
        }

        [Test]
        public void SwitchedOffStaysOffAcrossACloudAdopt()
        {
            var store = new MemorySaveStore();
            store.Save(OldSave());
            ProgressService p = Start(store);
            GameSettings.Help = false;
            SaveData cloud = JsonConvert.DeserializeObject<SaveData>(JsonConvert.SerializeObject(p.Data));

            // a second device that updated on its own, then takes the cloud save
            FreshDevice();
            var second = new MemorySaveStore();
            second.Save(OldSave());
            p = Start(second);
            Assert.IsTrue(GameSettings.Help);
            Adopt(p, cloud);
            Assert.IsFalse(GameSettings.Help);
            Start(second);
            Assert.IsFalse(GameSettings.Help);

            // a cloud save written by an older app version (no marker) does not switch it on again
            Adopt(GameSession.Progress, OldSave());
            Assert.IsFalse(GameSettings.Help);
            Assert.IsFalse(GameSession.Progress.Data.Settings.Help);
        }

        [Test]
        public void AnOlderCloudSaveDoesNotSwitchANewDeviceOff()
        {
            FreshDevice();
            ProgressService p = Start(new MemorySaveStore());
            Adopt(p, OldSave());
            Assert.IsTrue(GameSettings.Help);
            Adopt(p, OldSave(AllIds().ToArray()));
            Assert.IsFalse(GameSettings.Help, "nothing left to show");
        }

        [Test]
        public void SettingsSnapshotCarriesTheSwitch()
        {
            GameSettings.Help = true;
            Assert.IsTrue(GameSettings.Snapshot().Help);
            GameSettings.Help = false;
            Assert.IsFalse(GameSettings.Snapshot().Help);
        }

        // ---------------- the table ----------------

        [Test]
        public void TheTableIsConsistent()
        {
            var ids = new HashSet<string>();
            foreach (HelpTopic t in HelpTable.All)
            {
                Assert.IsTrue(ids.Add(t.Id), "duplicate id " + t.Id);
                Assert.IsNotNull(HelpTable.Get(t.Id));
                Assert.GreaterOrEqual(t.Pages.Length, 1, t.Id);
                Assert.LessOrEqual(t.Pages.Length, 3, t.Id + ": a topic has at most 3 pages");
                foreach (HelpPage pg in t.Pages)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(pg.Title), t.Id);
                    Assert.GreaterOrEqual(pg.Rows.Length, 2, t.Id + "/" + pg.Title);
                    Assert.LessOrEqual(pg.Rows.Length, 6, t.Id + "/" + pg.Title);
                    foreach (HelpRow r in pg.Rows)
                    {
                        Assert.IsFalse(string.IsNullOrEmpty(r.Text), t.Id);
                        Assert.LessOrEqual(r.Text.Length, 160, t.Id + ": keep rows short: " + r.Text);
                        Assert.IsNotNull(HelpIcons.Get(r.Icon), t.Id + ": the icon '" + r.Icon + "' does not exist");
                    }
                }
            }
            Assert.IsTrue(ids.SetEquals(new[]
            {
                "map", "levels", "heroes", "merge", "powers", "all_heroes", "hero_sheet", "shop_bundles", "shop_subscription", "shop_chests", "shop_heroes", "shop_powers", "shop_gems",
                "gameplay", "leaderboard", "rewards_main", "rewards_daily", "rewards_weekly", "settings"
            }), "topic ids are permanent (stored in the save)");
        }

        [Test]
        public void EveryTopicIsReachableFromAScreenOrTheRunStart()
        {
            var reached = new HashSet<string> { HelpTable.Gameplay };   // shown before the first run (MetaController.LoadRunScene)
            foreach (string screen in new[] { "Map", "Levels", "Characters", "Merge", "Powers", "AllHeroes", "Hero", "Leaderboard", "Settings", "Shop", "Rewards", "Menu", "Boot" })
                for (int sub = 0; sub < 4; sub++)
                    foreach (string id in HelpTable.IdsFor(screen, sub)) reached.Add(id);
            foreach (string id in HelpTable.AllIds()) Assert.IsTrue(reached.Contains(id), id + " is not reachable");
            Assert.AreEqual(0, HelpTable.IdsFor("Menu", 0).Length, "Home is two buttons: no help");
            Assert.AreEqual(2, HelpTable.IdsFor("Shop", 1).Length, "VIP tab = Subscription and Chests");
            Assert.AreEqual(2, HelpTable.IdsFor("Shop", 2).Length, "Character tab = Heroes and Power-ups");
            CollectionAssert.AreEqual(new[] { HelpTable.ShopBundles }, HelpTable.IdsFor("Shop", 0));
            CollectionAssert.AreEqual(new[] { HelpTable.ShopGems }, HelpTable.IdsFor("Shop", 3));
            CollectionAssert.AreEqual(new[] { HelpTable.RewardsDaily }, HelpTable.IdsFor("Rewards", 1));
        }

        [Test]
        public void PagesOfJoinsTheTopicsInOrder()
        {
            List<HelpPage> pages = HelpState.PagesOf(new[] { HelpTable.ShopSubscription, HelpTable.ShopChests });
            Assert.AreEqual(HelpTable.Get(HelpTable.ShopSubscription).Pages.Length + HelpTable.Get(HelpTable.ShopChests).Pages.Length, pages.Count);
            Assert.AreSame(HelpTable.Get(HelpTable.ShopSubscription).Pages[0], pages[0]);
        }
    }
}
