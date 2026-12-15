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
    /// <summary>Critical UX: the Heroes screen family (All Heroes, Merge, Powers), its tabs, back navigation and shared background.</summary>
    public partial class CriticalUxLayoutTests
    {
        // ---- Merge screen (docs/34): ready, not enough copies, top tier, a full grid, and the "New hero" result card ----

        [UnityTest]
        public IEnumerator MergeScreenHasNoOverlapAndFitsEveryAspect() { return MergeAudit(100); }

        /// <summary>CUX-5: the Merge screen survives the 130 percent text size too.</summary>
        [UnityTest]
        public IEnumerator MergeScreenSurvives130PercentText() { return MergeAudit(130); }

        /// <summary>A clean save: Momo with 3 copies (mergeable), and with <paramref name="full"/> also 4 Capi, 3 Bonbon and 2 Otto (only types with 3 or more copies are listed) so the list has two rows.</summary>
        static void MergeState(bool full)
        {
            GameSession.Progress.ResetAll();
            GameSession.Progress.AddCopies("momo", 2);
            if (!full) return;
            foreach (KeyValuePair<string, int> kv in new Dictionary<string, int> { { "forestgirl", 4 }, { "candygirl", 3 }, { "beachotter", 2 }, { "momo", 1 } })
            {
                GameSession.Progress.AddCopies(kv.Key, kv.Value);
                GameSession.Progress.MarkHeroRevealed(kv.Key);
            }
        }

        /// <summary>Owner 2026-11-09: all 25 ACTIVE heroes owned (3 copies of each type below Legendary, 1 Legendary): the biggest hero lists the game can have (20 mergeable types x 3 cards = 60 merge cards, 25 hero types in All Heroes).</summary>
        static void Region1Full()
        {
            GameSession.Progress.ResetAll();
            foreach (string line in new[] { "momo", "forestgirl", "beachotter", "candygirl", "monk" })
                foreach (string suffix in new[] { "", "_u", "_r", "_e", "_l" })
                {
                    GameSession.Progress.AddCopies(line + suffix, suffix == "_l" ? 1 : 3);
                    GameSession.Progress.MarkHeroRevealed(line + suffix);
                }
        }

        IEnumerator MergeAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            // the list: only hero types with 3 or more copies, one card per copy, no numbers
            yield return CheckScreen("merge-list", () => { MergeState(false); meta.ShowMerge(); }, problems);
            yield return CheckScreen("merge-full-grid", () => { MergeState(true); meta.ShowMerge(); }, problems);
            yield return CheckScreen("merge-not-enough", () => { GameSession.Progress.ResetAll(); meta.ShowMerge(); }, problems);   // Momo with his one starting copy: an empty list
            // All 25 active heroes owned: 20 mergeable types, 60 cards (a long scrolling grid), top and scrolled, plus a selected Rare type
            yield return CheckScreen("merge-region1-all", () => { Region1Full(); meta.ShowMerge(); }, problems);
            yield return CheckScreen("merge-region1-selected-rare", () => { Region1Full(); meta.ShowMerge(); meta.CurrentMerge.SelectType("forestgirl_r"); }, problems);
            // selection: three of one type (green ticks, three filled slots, Merge enabled), a wrong mix (Merge disabled with the hint)
            yield return CheckScreen("merge-selected-3", () => { MergeState(true); meta.ShowMerge(); meta.CurrentMerge.SelectType("momo"); }, problems);
            yield return CheckScreen("merge-selected-capi", () => { MergeState(true); meta.ShowMerge(); meta.CurrentMerge.SelectType("forestgirl"); }, problems);
            yield return CheckScreen("merge-wrong-selection", () => { MergeState(true); meta.ShowMerge(); var m = meta.CurrentMerge; m.TapCard(0); m.TapCard(1); m.TapCard(m.Cards.Count - 1); }, problems);
            yield return CheckScreen("merge-one-selected", () => { MergeState(true); meta.ShowMerge(); meta.CurrentMerge.TapCard(0); }, problems);
            // after a merge: the three consumed cards are gone, the type vanished (1 Momo left), the result card is on top
            yield return CheckScreen("merge-after", () => { MergeState(false); meta.ShowMerge(); meta.CurrentMerge.SelectType("momo"); meta.CurrentMerge.TapMerge(); }, problems);
            Assert.AreEqual(1, GameSession.Progress.Copies("momo_u"), "the audit's merge produced the Uncommon hero");
            Assert.AreEqual(0, meta.CurrentMerge.Cards.Count, "the merged type left the list");
            Report(problems);
        }

        // ---- All Heroes (Bug List 5 F2.c): top of the list, scrolled, the details popup of a locked and of an owned hero ----

        [UnityTest]
        public IEnumerator AllHeroesScreenHasNoOverlapAndFitsEveryAspect() { return AllHeroesAudit(100); }

        /// <summary>CUX-5: the All Heroes screen survives the 130 percent text size too.</summary>
        [UnityTest]
        public IEnumerator AllHeroesScreenSurvives130PercentText() { return AllHeroesAudit(130); }

        IEnumerator AllHeroesAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            yield return CheckScreen("all-heroes", () => { GameSession.Progress.ResetAll(); meta.ShowAllHeroes(); }, problems);
            yield return CheckScreen("all-heroes-scrolled", () => { GameSession.Progress.ResetAll(); meta.ShowAllHeroes(); meta.CurrentAllHeroes.ScrollTo(0.5f); }, problems);
            yield return CheckScreen("all-heroes-bottom", () => { GameSession.Progress.ResetAll(); meta.ShowAllHeroes(); meta.CurrentAllHeroes.ScrollTo(1f); }, problems);
            yield return CheckScreen("all-heroes-owned", () => { MergeState(true); GameSession.Progress.AddCopies("momo_u", 1); meta.ShowAllHeroes(); }, problems);
            // All 25 active heroes owned (full colour cards), top, a quarter and the bottom, and the details of a new hero
            yield return CheckScreen("all-heroes-region1-owned", () => { Region1Full(); meta.ShowAllHeroes(); }, problems);
            yield return CheckScreen("all-heroes-region1-scrolled", () => { Region1Full(); meta.ShowAllHeroes(); meta.CurrentAllHeroes.ScrollTo(0.2f); }, problems);
            yield return CheckScreen("all-heroes-region1-info", () => { Region1Full(); meta.ShowAllHeroes(); meta.CurrentAllHeroes.OpenInfo("forestgirl_l"); }, problems);
            // details popups: a real locked hero, a not-yet-made tier, and an owned hero
            yield return CheckScreen("all-heroes-info", () => { GameSession.Progress.ResetAll(); meta.ShowAllHeroes(); meta.CurrentAllHeroes.OpenInfo("momo_u"); }, problems);
            yield return CheckScreen("all-heroes-info-legendary", () => { GameSession.Progress.ResetAll(); meta.ShowAllHeroes(); meta.CurrentAllHeroes.OpenInfo("monk_legendary"); }, problems);
            yield return CheckScreen("all-heroes-info-owned", () => { GameSession.Progress.ResetAll(); meta.ShowAllHeroes(); meta.CurrentAllHeroes.OpenInfo("momo"); }, problems);
            // Back returns to the Heroes screen
            meta.ShowAllHeroes();
            yield return null;
            Button back = null;
            foreach (Button bt in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (bt.name == "Back") back = bt;
            Assert.IsNotNull(back, "All Heroes has a Back button");
            back.onClick.Invoke();
            Assert.AreEqual("Characters", meta.CurrentScreen, "Back returns to the Hero screen");
            Report(problems);
        }

        // ---- Heroes screen, Bug List 6 item 3: the three tabs (All Heroes, Merge, Powers), no bottom bar, one background ----

        [UnityTest]
        public IEnumerator PowersScreenHasNoOverlapAndFitsEveryAspect() { return PowersAudit(100); }

        /// <summary>CUX-5: the Powers screen survives the 130 percent text size too.</summary>
        [UnityTest]
        public IEnumerator PowersScreenSurvives130PercentText() { return PowersAudit(130); }

        static void GivePowers()
        {
            GameSession.Progress.ResetAll();
            GameSession.Progress.GrantPowerUp("pw_flight", 3);
            GameSession.Progress.GrantPowerUp("pw_glide", 12);
            GameSession.Progress.GrantPowerUp("pw_wallstick", 99);
        }

        IEnumerator PowersAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            yield return CheckScreen("powers", () => { GameSession.Progress.ResetAll(); meta.ShowPowers(); }, problems);
            yield return CheckScreen("powers-owned", () => { GivePowers(); meta.ShowPowers(); }, problems);
            yield return CheckScreen("powers-scrolled", () => { GivePowers(); meta.ShowPowers(); meta.CurrentPowers.ScrollTo(1f); }, problems);
            yield return CheckScreen("powers-info", () => { GivePowers(); meta.ShowPowers(); meta.CurrentPowers.OpenInfo("pw_rocket"); }, problems);   // the longest description
            Report(problems);
        }

        static Button FindButtonNamed(string name)
        {
            foreach (Button bt in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if (bt.name == name && bt.gameObject.activeInHierarchy) return bt;
            return null;
        }

        /// <summary>Bug List 6 item 3a: the Powers tab lists all 7 power-ups, each with the number owned at the BOTTOM RIGHT of its card; no buy button; a tap shows only name and description.</summary>
        [UnityTest]
        public IEnumerator PowersTabListsSevenPowerUpsWithOwnedCountAtBottomRight()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            GivePowers();
            meta.ShowPowers();
            yield return null;
            yield return null;
            Assert.AreEqual("Powers", meta.CurrentScreen);
            Assert.AreEqual(9, meta.CurrentPowers.Cards.Count, "all 9 power-ups (Bug List 4: Magnet replaced by Safety Net, Glide Cape, Wide Platforms)");
            var expected = new Dictionary<string, int> { { "pw_flight", 3 }, { "pw_rocket", 0 }, { "pw_doublejump", 0 }, { "pw_glide", 12 }, { "pw_shield", 0 }, { "pw_slowtime", 0 }, { "pw_wallstick", 99 }, { "pw_safety_net", 0 }, { "pw_wide_platforms", 0 } };
            Assert.AreEqual(9, expected.Count);
            foreach (KeyValuePair<string, int> kv in expected)
            {
                RectTransform card = FindRt("Power_" + kv.Key);
                Assert.IsNotNull(card, "card of " + kv.Key);
                Text owned = null;
                foreach (Text t in card.GetComponentsInChildren<Text>()) if (t.name == PowersScreen.OwnedName) owned = t;
                Assert.IsNotNull(owned, "owned number on " + kv.Key);
                Assert.AreEqual(kv.Value.ToString(), owned.text, "owned count of " + kv.Key);
                var cc = new Vector3[4];
                card.GetWorldCorners(cc);
                Vector3 mid = (cc[0] + cc[2]) * 0.5f, at = owned.rectTransform.position;
                Assert.AreEqual(mid.x, at.x, 0.05f * (cc[2].x - cc[0].x), kv.Key + ": the number is centred horizontally on the card (Bug List 8 item 1d)");
                var oc = new Vector3[4];
                owned.rectTransform.GetWorldCorners(oc);
                Assert.Greater(oc[2].x - oc[0].x, 0.6f * (cc[2].x - cc[0].x), kv.Key + ": the number box is wide (most of the card width)");
                Assert.Less(at.y, mid.y, kv.Key + ": the number is on the bottom half of the card");
            }
            foreach (Button bt in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                Assert.IsFalse(bt.name.StartsWith("Buy"), bt.name + ": the Powers tab has no buy button");
            // a tap on a card opens only the name and the description
            Assert.IsTrue(meta.CurrentPowers.OpenInfo("pw_shield"));
            yield return null;
            Assert.AreEqual("pw_shield", meta.CurrentPowers.OpenInfoFor.Id);
            RectTransform pop = FindRt(PowersScreen.InfoPopupName);
            Assert.IsNotNull(pop, "the details popup");
            var shown = new List<string>();
            foreach (Text t in pop.GetComponentsInChildren<Text>()) shown.Add(t.text);
            CollectionAssert.AreEquivalent(new[] { "Shield", GameSession.Progress.PowerUpDefs.Get("pw_shield").Description }, shown, "only the name and the description");
            meta.CurrentPowers.CloseInfo();
            // a unit gained elsewhere (the shop) shows here
            GameSession.Progress.GrantPowerUp("pw_flight", 1);
            meta.ShowPowers();
            yield return null;
            Assert.AreEqual(4, GameSession.Progress.PowerUpCount("pw_flight"));
            foreach (Text t in FindRt("Power_pw_flight").GetComponentsInChildren<Text>()) if (t.name == PowersScreen.OwnedName) Assert.AreEqual("4", t.text);
        }

        /// <summary>Bug List 8 items 1c/1e: Back of the Heroes and Rewards screens returns to where they were opened (World map, Level screen, home); the "i" of All Heroes opens the hero stat sheet and Back returns to All Heroes.</summary>
        [UnityTest]
        public IEnumerator BackReturnsToTheScreenThatOpenedHeroesAndRewards()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
            // Heroes from the World map
            meta.ShowMap();
            yield return null;
            meta.ShowCharacters();
            yield return null;
            FindButtonNamed("Back").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Map", meta.CurrentScreen, "Heroes opened from the World map goes back to it");
            // Heroes from the Level screen, through All Heroes and a hero sheet
            meta.ShowLevels(r1);
            yield return null;
            meta.ShowCharacters();
            yield return null;
            FindButtonNamed(HeroTabs.ButtonNames[HeroTabs.AllHeroes]).onClick.Invoke();
            yield return null;
            meta.CurrentAllHeroes.OpenInfo("momo");
            yield return null;
            Assert.AreEqual(HeroSheetScreen.ScreenName, meta.CurrentScreen, "the i opens the existing hero stat sheet");
            FindButtonNamed("Back").onClick.Invoke();
            yield return null;
            Assert.AreEqual(AllHeroesScreen.ScreenName, meta.CurrentScreen, "Back from the sheet returns to All Heroes");
            FindButtonNamed("Back").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Characters", meta.CurrentScreen);
            FindButtonNamed("Back").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Levels", meta.CurrentScreen, "Heroes opened from the Level screen goes back to it");
            // Rewards from the World map and from the Level screen
            meta.ShowMap();
            yield return null;
            meta.ShowRewards();
            yield return null;
            FindButtonNamed("Back").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Map", meta.CurrentScreen, "Rewards opened from the World map goes back to it");
            meta.ShowLevels(r1);
            yield return null;
            meta.ShowRewards();
            yield return null;
            FindButtonNamed("Back").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Levels", meta.CurrentScreen, "Rewards opened from the Level screen goes back to it");
        }

        /// <summary>Bug List 6 item 3a: the three tabs switch between All Heroes, Merge and Powers, the tab of the page showing is selected, Back returns to the Heroes screen, and none of the pages has the old yellow button or a bottom bar.</summary>
        [UnityTest]
        public IEnumerator HeroTabsSwitchPagesAndShowTheSelectedTab()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            meta.ShowCharacters();
            yield return null;
            Assert.AreEqual("Characters", meta.CurrentScreen);
            for (int i = 0; i < 3; i++) StringAssert.DoesNotContain("selected", FindButtonNamed(HeroTabs.ButtonNames[i]).GetComponent<A11yLabel>().Text, "no tab is selected on the Heroes landing screen");
            string[] screens = { AllHeroesScreen.ScreenName, MergeScreen.ScreenName, PowersScreen.ScreenName };
            for (int target = 0; target < 3; target++)
            {
                meta.ShowCharacters();
                yield return null;
                FindButtonNamed(HeroTabs.ButtonNames[target]).onClick.Invoke();   // from the landing screen
                yield return null;
                Assert.AreEqual(screens[target], meta.CurrentScreen, "tab " + target + " opens its page");
                for (int i = 0; i < 3; i++)
                {
                    Button tab = FindButtonNamed(HeroTabs.ButtonNames[i]);
                    Assert.IsNotNull(tab, HeroTabs.ButtonNames[i] + " on the " + screens[target] + " page");
                    Assert.AreEqual(i == target, tab.GetComponent<A11yLabel>().Text.Contains("selected"), "selected state of tab " + i + " on page " + target);
                }
                Assert.IsNull(FindRt("TabBar"), "no bottom bar on the " + screens[target] + " page");
                Assert.IsNull(FindRt("AllHeroesButton"), "no old yellow All Heroes button");
                // from this page to the next one
                int next = (target + 1) % 3;
                FindButtonNamed(HeroTabs.ButtonNames[next]).onClick.Invoke();
                yield return null;
                Assert.AreEqual(screens[next], meta.CurrentScreen, "tab " + next + " from page " + target);
                FindButtonNamed("Back").onClick.Invoke();
                yield return null;
                Assert.AreEqual("Characters", meta.CurrentScreen, "Back returns to the Heroes screen");
            }
        }

        /// <summary>Bug List 6 item 3a: the All Heroes and Powers pages take the Merge screen's background (same painted slot or gradient, no yellow).</summary>
        [UnityTest]
        public IEnumerator HeroPagesShareTheMergeBackground()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            meta.ShowMerge();
            yield return null;
            Sprite mergeBg = BackgroundSprite("MergeBackground");
            Assert.IsNotNull(mergeBg, "the Merge background");
            meta.ShowAllHeroes();
            yield return null;
            Assert.AreSame(mergeBg, BackgroundSprite("AllHeroesBackground"), "All Heroes uses the Merge background");
            meta.ShowPowers();
            yield return null;
            Assert.AreSame(mergeBg, BackgroundSprite("PowersBackground"), "Powers uses the Merge background");
        }

        static Sprite BackgroundSprite(string root)
        {
            RectTransform bg = FindRt(root);
            if (bg == null) return null;
            foreach (Image im in bg.GetComponentsInChildren<Image>()) if (im.name == "Bg") return im.sprite;
            return null;
        }
    }
}
