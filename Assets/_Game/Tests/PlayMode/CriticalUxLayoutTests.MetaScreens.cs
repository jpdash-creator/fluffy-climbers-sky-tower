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
    /// <summary>Critical UX audit of the menu, map, levels, settings, heroes and hero-sheet screens on every aspect, safe area and text size (the one public audit is <see cref="UxHarness"/>).</summary>
    public partial class CriticalUxLayoutTests
    {
        [UnityTest]
        public IEnumerator MetaScreensHaveNoOverlapAndFitEveryAspect() { return MetaAudit(100); }

        /// <summary>CUX-5: every screen must survive the 130 percent text size.</summary>
        [UnityTest]
        public IEnumerator MetaScreensSurvive130PercentText() { return MetaAudit(130); }

        IEnumerator MetaAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            RegionDef r1 = GameSession.Repo.GetRegionByIndex(1);
            for (int i = 1; i <= 6; i++)
                GameSession.Progress.ApplyRun("lvl_001_" + i.ToString("D2"), new RunOutcome { Completed = true, StarMask = i % 2 == 0 ? 7 : 3, Score = 100 * i, CoinsCollected = 30 });

            yield return CheckScreen("menu", () => meta.ShowMenu(), problems);
            // Account (docs/35 section 8): Home has no account button any more (B1.c); the pop-up code stays for Settings, so it is audited in the three states, plus the Settings account block signed in and in a build without sign-in.
            yield return CheckScreen("google-prompt", () => { AccountScenario("guest"); meta.ShowMenu(); meta.ShowGooglePrompt(); }, problems);
            RectTransform notice = null;
            yield return CheckScreen("sign-in-notice", () =>
            {
                AccountScenario("guest");
                if (notice != null) Object.DestroyImmediate(notice.gameObject);
                meta.ShowSettings();
                notice = SignInNotice.Ask(Object.FindFirstObjectByType<Canvas>().transform, GameSession.Art, null, null);
            }, problems);
            if (notice != null) Object.DestroyImmediate(notice.gameObject);
            yield return CheckScreen("menu-signed-in", () => { AccountScenario("signed-in"); meta.ShowMenu(); }, problems);
            // Settings (Bug List 1 B2): the compact popup as guest, signed in (Unlink Google Account), in a build without sign-in, with the Admin icon, and with the Save Progress result on its button.
            yield return CheckScreen("settings-signed-in", () => { AccountScenario("signed-in"); meta.ShowSettings(); }, problems);
            yield return CheckScreen("settings-unavailable", () => { AccountScenario("unavailable"); meta.ShowSettings(); }, problems);
            yield return CheckScreen("settings-guest-admin-icon", () => { AccountScenario("guest"); GameSettings.ShowDevRowsForTests = true; meta.ShowSettings(); GameSettings.ShowDevRowsForTests = false; }, problems);
            yield return CheckScreen("settings-guest-saved", () => { AccountScenario("guest"); meta.ShowSettings(); FindRt("SaveProgress").GetComponent<Button>().onClick.Invoke(); }, problems);
            AccountScenario("guest");
            yield return CheckScreen("map", () => meta.ShowMap(), problems);
            yield return CheckScreen("levels", () => meta.ShowLevels(r1), problems);
            yield return CheckScreen("settings-guest", () => meta.ShowSettings(), problems);
            var levels = GameSession.Repo.LevelsOf(r1.Id);
            yield return CheckScreen("level-popup", () => { meta.ShowLevels(r1); meta.OnLevelTapped(levels[2]); }, problems);
            yield return CheckScreen("locked-popup", () => { meta.ShowLevels(r1); meta.OnLevelTapped(levels[12]); }, problems);
            // Power-ups: no loadout any more (2026-10-31); the level and endless popups with and without owned power-ups look the same.
            yield return CheckScreen("endless-popup-empty", () => { meta.ShowLevels(r1); meta.OnEndlessTapped(r1); }, problems);
            GrantAllPowerUps(3);
            yield return CheckScreen("level-popup-with-powerups", () => { meta.ShowLevels(r1); meta.OnLevelTapped(levels[2]); }, problems);
            yield return CheckScreen("endless-popup-with-powerups", () => { meta.ShowLevels(r1); meta.OnEndlessTapped(r1); }, problems);
            yield return CheckScreen("region-locked-popup", () => { meta.ShowMap(); meta.OnRegionTapped(GameSession.Repo.GetRegionByIndex(2)); }, problems);
            yield return CheckScreen("coming-soon-popup", () => { meta.ShowMap(); meta.OnRegionTapped(GameSession.Repo.GetRegionByIndex(6)); }, problems);
            yield return CheckScreen("reset-popup", () => { meta.ShowSettings(); meta.ConfirmReset(); }, problems);
            // Settings extras (docs/38): the Admin popup (both pages), the reset confirm (signed-in text is the longest), the restore result and the hidden code box.
            // Admin (Bug List 1 B3): System Test OFF (PROD READY, the test rows dimmed), ON with the three switches off, ON with every switch on (the tallest), and the hero page.
            yield return CheckScreen("admin-system-off", () => { AdminScenario(false); meta.ShowSettings(); meta.ShowAdmin(); }, problems);
            yield return CheckScreen("admin-system-on", () => { AdminScenario(true, false); meta.ShowSettings(); meta.ShowAdmin(); }, problems);
            yield return CheckScreen("admin-system-on-all-switches", () => { AdminScenario(true, true); meta.ShowSettings(); meta.ShowAdmin(); }, problems);
            yield return CheckScreen("admin-main-rewards-on", () =>
            {
                AdminScenario(true, true);
                GameSession.Progress.AdminSetMainRewardsReady(true);   // E3: the button reads "Main rewards ON"
                meta.ShowSettings();
                meta.ShowAdmin();
                Assert.IsNotNull(FindRt("Main_rewards_ONButton"), "the Main rewards test button shows with System Test on");
            }, problems);
            GameSession.Progress.AdminSetMainRewardsReady(false);
            yield return CheckScreen("admin-heroes", () => { AdminScenario(true, true); meta.ShowSettings(); meta.ShowAdmin(1); }, problems);
            AdminCleanup();
            yield return CheckScreen("settings-reset-confirm", () => { meta.ShowSettings(); GameSession.Progress.SetAccount("google", "test"); meta.ConfirmReset(); }, problems);
            yield return CheckScreen("settings-restored", () => { meta.ShowSettings(); meta.ShowPurchasesRestored(2); }, problems);
            yield return CheckScreen("settings-nothing-to-restore", () => { meta.ShowSettings(); meta.ShowPurchasesRestored(0); }, problems);
            yield return CheckScreen("settings-code-box", () => { meta.ShowSettings(); meta.ShowAdminCodeBox(); }, problems);
            yield return CheckScreen("menu-music", () => { meta.ShowSettings(); meta.ShowMenuMusic(); }, problems);
            yield return CheckScreen("menu-music-locked", () => { MusicCatalog.Choice = "sky_circuit"; meta.ShowSettings(); meta.ShowMenuMusic(); }, problems);
            MusicCatalog.Choice = MusicCatalog.Random;
            GameSession.Progress.SetAccount("guest", "");

            // Characters: the chosen character on the land stage, the row of 3 icon tabs (All Heroes, Merge, Powers; no bottom bar) and the list of OWNED hero cards (one card per copy, no counts)
            yield return CheckScreen("characters", () => meta.ShowCharacters(), problems);
            ProgressService.TestAllCharacters = true;   // Character Test: only the five Common heroes are owned (Uncommon and above stay locked)
            yield return CheckScreen("characters-test", () => meta.ShowCharacters(), problems);
            foreach (CharacterDef hero in new[] { CharacterCatalog.ForestGirl, CharacterCatalog.BeachOtter, CharacterCatalog.CandyGirl, CharacterCatalog.Monk })
            {
                CharacterCatalog.Selected = hero;
                yield return CheckScreen("characters-" + hero.Id, () => meta.ShowCharacters(), problems);
                yield return CheckScreen("hero-reveal-" + hero.Id, () => { meta.ShowMenu(); meta.ShowHeroReveal(hero); }, problems);
            }
            CharacterCatalog.Selected = CharacterCatalog.Momo;
            ProgressService.TestAllCharacters = false;

            // Owned cards (Bug List 5 F2.d): duplicates are more cards (no number anywhere), the tick sits on the first card of the chosen type, and a long list scrolls.
            var savedCopies = new Dictionary<string, int>(GameSession.Progress.Data.Copies);
            var savedRevealed = new List<string>(GameSession.Progress.Data.HeroesRevealed);
            GameSession.Progress.HeroInventory.AddCopies("momo", 1);       // 2 Common Momo
            GameSession.Progress.HeroInventory.AddCopies("momo_u", 2);     // a new card type with 2 copies
            yield return CheckScreen("characters-duplicates", () => meta.ShowCharacters(), problems);
            meta.ShowCharacters();
            yield return null;
            var cardNames = new List<string>();
            int ticks = 0;
            foreach (Image im in Object.FindObjectsByType<Image>(FindObjectsSortMode.None))
            {
                if (im.name.StartsWith("Char_")) cardNames.Add(im.name);
                if (im.name == CharactersScreen.ChosenName) { ticks++; Assert.AreEqual("Char_momo", im.transform.parent.name, "the tick is on the first card of the chosen type"); }
            }
            CollectionAssert.AreEquivalent(new[] { "Char_momo", "Char_momo_2", "Char_momo_u", "Char_momo_u_2" }, cardNames, "one card per copy");
            Assert.AreEqual(1, ticks, "exactly one tick");
            foreach (Text t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
                for (Transform up = t.transform.parent; up != null; up = up.parent)
                    Assert.IsFalse(up.name.StartsWith("Char_"), "no count or text on a hero card");
            GameSession.Progress.HeroInventory.AddCopies("momo", 10);      // 12 Momo
            foreach (string extra in new[] { "forestgirl", "candygirl" }) { GameSession.Progress.HeroInventory.AddCopies(extra, 4); GameSession.Progress.MarkHeroRevealed(extra); }
            yield return CheckScreen("characters-many", () => meta.ShowCharacters(), problems);
            GameSession.Progress.Data.Copies.Clear();
            foreach (KeyValuePair<string, int> kv in savedCopies) GameSession.Progress.Data.Copies[kv.Key] = kv.Value;
            GameSession.Progress.Data.HeroesRevealed.Clear();
            GameSession.Progress.Data.HeroesRevealed.AddRange(savedRevealed);

            // Hero sheet (docs/21): Common Momo on both tabs, plus fake heroes of every higher rarity (long name, long region, maximum stats, powers) so the banner colours and the longest texts are audited.
            yield return CheckScreen("hero-sheet-common", () => meta.ShowHeroSheet(CharacterCatalog.Momo), problems);
            yield return CheckScreen("hero-sheet-common-details", () => { meta.ShowHeroSheet(CharacterCatalog.Momo); meta.CurrentHeroSheet.SelectTab(1); }, problems);
            var maxStats = new CharacterStats { JumpLaunch = 23, MaxSpeed = 12, Control = 45, WallBoostHundredths = 100, CoinFind = 50, GemFind = 5 };
            foreach (CharacterRarity rar in new[] { CharacterRarity.Uncommon, CharacterRarity.Rare, CharacterRarity.Epic, CharacterRarity.Legendary })
            {
                CharacterRarity rr = rar;
                int powers = CharacterDefs.PowerCount[(int)rr];
                var list = new[] { PowerUp.Flight, PowerUp.DoubleJump, PowerUp.SlowTime, PowerUp.Glide };   // up to 4 powers (Legendary)
                var pw = new PowerUp[powers];
                for (int i = 0; i < powers; i++) pw[i] = list[i];
                string label = "hero-sheet-" + rr.ToString().ToLowerInvariant();
                HeroSheetData fake = HeroSheetData.From("Starlight Dragon", rr, "Crystal Caverns of Dawn", maxStats, pw);
                yield return CheckScreen(label, () => meta.ShowHeroSheet(CharacterCatalog.Momo, null, fake), problems);
                yield return CheckScreen(label + "-details", () => { meta.ShowHeroSheet(CharacterCatalog.Momo, null, fake); meta.CurrentHeroSheet.SelectTab(1); }, problems);
            }
            // entry points (owner 2026-11-02): the HOME screen has no (i) button and no hero tap area; the HEROES screen has the (i) button right of the shown hero (at least 48 dp)
            meta.ShowMenu();
            yield return null;
            foreach (Button bt in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                Assert.IsFalse(bt.name == "HeroInfo" || bt.name == "HeroTap", bt.name + " must not exist on the home screen");
            meta.ShowCharacters();
            yield return null;
            // Bug List 6 item 3a/3b: three icon tabs on top, no bottom bar (no Shop / Play / Character buttons, no tab bar behind them)
            foreach (string tab in HeroTabs.ButtonNames) Assert.IsNotNull(FindRt(tab), tab + " is missing on the Heroes screen");
            foreach (string gone in new[] { "TabBar", "TabShop", "TabPlay", "TabCharacters", "TabPower-ups", "AllHeroesButton", "MergeButton" })
                Assert.IsNull(FindRt(gone), gone + " must not exist on the Heroes screen any more");
            Button found = null;
            foreach (Button bt in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (bt.name == "HeroInfo") found = bt;
            Assert.IsNotNull(found, "HeroInfo is missing on the Heroes screen");
            Assert.GreaterOrEqual(((RectTransform)found.transform).rect.width, UiKit.MinTouchPx - 1f, "HeroInfo is smaller than 48 dp");
            found.onClick.Invoke();
            Assert.AreEqual("Hero", meta.CurrentScreen, "HeroInfo must open the hero sheet");
            // Owner 2026-11-25: the red X on the hero sheet returns to the Heroes screen it was opened from, not to the main screen.
            Button sheetClose = null;
            foreach (Button bt in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (bt.name == "Close") sheetClose = bt;
            Assert.IsNotNull(sheetClose, "the hero sheet has no red X");
            sheetClose.onClick.Invoke();
            Assert.AreEqual("Characters", meta.CurrentScreen, "the X on the hero sheet must return to the Heroes screen");
            yield return null;

            // The one-time "New hero joins you!" pop-up (docs/21): card, hero picture, name, rarity and the single OK button on every aspect (and at 130 percent text in the second run).
            yield return CheckScreen("hero-reveal", () => { meta.ShowMenu(); meta.ShowHeroReveal(CharacterCatalog.ForestGirl); }, problems);
            AccountCleanup();
            Report(problems);
        }
    }
}
