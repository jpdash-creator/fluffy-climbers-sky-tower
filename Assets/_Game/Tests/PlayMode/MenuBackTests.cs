using System.Collections;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FluffyClimbers.Tests.PlayMode
{
    /// <summary>The phone's Back button in the menus: pop-up first, then the previous screen, and on Home the "Exit game?" pop-up (driven through MetaController.HandleBack).</summary>
    public sealed class MenuBackTests
    {
        bool savedHelp;
        MetaController meta;

        [SetUp]
        public void SetUp()
        {
            savedHelp = GameSettings.Help;
            GameSession.Reset();
            GameSession.InitForTests(new MemorySaveStore());
            GameSettings.Help = false;
        }

        [TearDown]
        public void TearDown()
        {
            GameSettings.Help = savedHelp;
            foreach (var mc in Object.FindObjectsByType<MetaController>(FindObjectsSortMode.None)) mc.enabled = false;
            LoginFlow.ResetForTests();
            AccountSync.ResetForTests();
            GameSession.Reset();
        }

        IEnumerator Load()
        {
            SceneManager.LoadScene("Meta");
            yield return null;
            yield return null;
            meta = Object.FindFirstObjectByType<MetaController>();
            Assert.AreEqual("Menu", meta.CurrentScreen);
        }

        IEnumerator Back()
        {
            Assert.IsTrue(meta.HandleBack());
            yield return null;
        }

        static GameObject Find(string name)
        {
            foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (rt.name == name && rt.gameObject.activeInHierarchy) return rt.gameObject;
            return null;
        }

        /// <summary>A pop-up or overlay sits on the menu canvas.</summary>
        bool OverlayOpen()
        {
            Transform canvas = meta.GetComponentInChildren<Canvas>().transform;
            foreach (Transform c in canvas)
                if (c.gameObject.activeSelf && (c.name == "Popup" || c.name == "Overlay" || c.name == HelpPopup.RootName)) return true;
            return false;
        }

        [UnityTest]
        public IEnumerator HomeAsksBeforeLeavingAndBackAgainStays()
        {
            yield return Load();
            int quits = 0;
            meta.QuitApp = () => quits++;

            yield return Back();
            Assert.IsTrue(meta.ExitPromptOpen);
            GameObject exit = Find(MetaController.ExitName), stay = Find(MetaController.StayName);
            Assert.IsNotNull(exit);
            Assert.IsNotNull(stay);
            Assert.GreaterOrEqual(((RectTransform)exit.transform).rect.height, UiKit.MinTouchRef);
            Assert.GreaterOrEqual(((RectTransform)stay.transform).rect.height, UiKit.MinTouchRef);

            yield return Back();
            Assert.IsFalse(meta.ExitPromptOpen, "Back again = Stay");
            Assert.IsFalse(OverlayOpen());
            Assert.AreEqual("Menu", meta.CurrentScreen);

            yield return Back();
            Find(MetaController.StayName).GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsFalse(meta.ExitPromptOpen);
            Assert.AreEqual(0, quits);

            yield return Back();
            Find(MetaController.ExitName).GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, quits);
        }

        [UnityTest]
        public IEnumerator EveryScreenGoesBackLikeItsOwnButton()
        {
            yield return Load();

            meta.ShowSettings();
            yield return null;
            yield return Back();
            Assert.AreEqual("Menu", meta.CurrentScreen, "Settings closes like its X");

            meta.ShowMap();
            yield return null;
            yield return Back();
            Assert.AreEqual("Menu", meta.CurrentScreen);

            meta.ShowLevels(GameSession.Repo.GetRegionByIndex(1));
            yield return null;
            yield return Back();
            Assert.AreEqual("Map", meta.CurrentScreen);

            meta.ShowShop();
            yield return null;
            yield return Back();
            Assert.AreEqual("Map", meta.CurrentScreen, "the shop returns to its caller");

            meta.ShowRewards();
            yield return null;
            yield return Back();
            Assert.AreEqual("Map", meta.CurrentScreen);

            meta.ShowLeaderboard();
            yield return null;
            yield return Back();
            Assert.AreEqual("Map", meta.CurrentScreen);

            meta.ShowCharacters();
            yield return null;
            meta.ShowAllHeroes();
            yield return null;
            yield return Back();
            Assert.AreEqual("Characters", meta.CurrentScreen);
            meta.ShowPowers();
            yield return null;
            yield return Back();
            Assert.AreEqual("Characters", meta.CurrentScreen);
            meta.ShowMerge();
            yield return null;
            yield return Back();
            Assert.AreEqual("Characters", meta.CurrentScreen);
            meta.ShowHeroSheet(CharacterCatalog.Momo, meta.ShowCharacters);
            yield return null;
            yield return Back();
            Assert.AreEqual("Characters", meta.CurrentScreen);
            yield return Back();
            Assert.AreEqual("Map", meta.CurrentScreen, "Heroes returns to its caller");
            Assert.IsFalse(meta.ExitPromptOpen);
        }

        [UnityTest]
        public IEnumerator APopupClosesFirstAndTheNextPressLeavesTheScreen()
        {
            yield return Load();
            var region = GameSession.Repo.GetRegionByIndex(1);

            meta.ShowMap();
            yield return null;
            meta.OnRegionTapped(GameSession.Repo.GetRegionByIndex(2));   // locked
            yield return null;
            Assert.IsTrue(OverlayOpen());
            int gems = GameSession.Progress.Gems;
            yield return Back();
            Assert.IsFalse(OverlayOpen());
            Assert.AreEqual("Map", meta.CurrentScreen);
            Assert.AreEqual(gems, GameSession.Progress.Gems);

            meta.ShowLevels(region);
            yield return null;
            var level = GameSession.Repo.LevelsOf(region.Id)[0];
            meta.OnLevelTapped(level);
            yield return null;
            meta.ShowLevelCrownInfo(level);
            yield return null;
            yield return Back();
            Assert.IsNotNull(Find("PLAY"), "the crown card returns to the level pop-up like its X");
            yield return Back();
            Assert.IsFalse(OverlayOpen());
            Assert.AreEqual("Levels", meta.CurrentScreen);

            meta.OnEndlessTapped(region);
            yield return null;
            yield return Back();
            Assert.IsFalse(OverlayOpen());
            Assert.AreEqual("Levels", meta.CurrentScreen);

            meta.ShowSettings();
            yield return null;
            meta.ShowMenuMusic();
            yield return null;
            yield return Back();
            Assert.IsFalse(OverlayOpen());
            Assert.AreEqual("Settings", meta.CurrentScreen);
            yield return Back();
            Assert.AreEqual("Menu", meta.CurrentScreen);
        }

        [UnityTest]
        public IEnumerator HelpClosesWithoutLeavingTheScreen()
        {
            yield return Load();
            meta.ShowMap();
            yield return null;
            meta.ShowHelpForTests(HelpTable.Gameplay);
            yield return null;
            Assert.IsNotNull(meta.CurrentHelp);

            yield return Back();
            Assert.IsNull(meta.CurrentHelp);
            Assert.AreEqual("Map", meta.CurrentScreen);
        }

        [UnityTest]
        public IEnumerator PopupsThatMustBeAnsweredNeverAccept()
        {
            yield return Load();
            Transform canvas = meta.GetComponentInChildren<Canvas>().transform;

            meta.ShowLeaderboardConsent();
            yield return null;
            yield return Back();
            Assert.IsNull(Find(LeaderboardConsentPopup.JoinName), "Not now");
            Assert.IsFalse(OverlayOpen());

            meta.ShowHeroReveal(CharacterCatalog.Momo);
            yield return null;
            yield return Back();
            Assert.IsFalse(OverlayOpen(), "the reveal closes like its OK");
            Assert.AreEqual("Menu", meta.CurrentScreen);

            // the login screen has only choices: Back picks none of them and offers to leave
            string mode = GameSession.Progress.Data.AccountMode;
            LoginFlow.Show(canvas, null);
            yield return null;
            yield return Back();
            Assert.IsTrue(meta.ExitPromptOpen);
            yield return Back();
            Assert.IsFalse(meta.ExitPromptOpen);
            Assert.IsNotNull(Find(LoginScreen.PlayName), "the Play screen is still there");
            Assert.AreEqual(mode, GameSession.Progress.Data.AccountMode);
        }

        /// <summary>Mandatory sign-in (owner 2026-12-17): with the gate on, the Meta scene builds nothing but the Play screen, Back cannot pass it, a failure stays, and a working sign-in opens Home.</summary>
        [UnityTest]
        public IEnumerator NothingOpensBeforeTheSignInPassed()
        {
            var stub = new FluffyClimbers.Monetization.StubAccountService { UseMemoryOnly = true, FailSignIn = true };
            FluffyClimbers.Monetization.Services.Account = stub;
            AccountSync.ResetForTests();
            LoginFlow.ResetForTests();
            LoginFlow.GateOverrideForTests = true;
            AccountSync.OnlineCheck = () => true;
            try
            {
                SceneManager.LoadScene("Meta");
                yield return null;
                yield return null;
                meta = Object.FindFirstObjectByType<MetaController>();
                Assert.AreEqual(LoginFlow.ScreenName, meta.CurrentScreen);
                Assert.IsTrue(LoginFlow.Blocking);
                Assert.IsNull(Find("Settings"), "no Home behind the Play screen");

                yield return Back();
                Assert.IsTrue(meta.ExitPromptOpen);
                yield return Back();
                Assert.AreEqual(LoginFlow.ScreenName, meta.CurrentScreen);

                Find(LoginScreen.PlayName).GetComponent<Button>().onClick.Invoke();
                yield return null;
                Assert.AreEqual(LoginFlow.ScreenName, meta.CurrentScreen, "a failed sign-in stays");
                Assert.IsFalse(LoginFlow.Unlocked);

                stub.FailSignIn = false;
                Find(LoginScreen.PlayName).GetComponent<Button>().onClick.Invoke();
                yield return null;
                yield return null;
                Assert.IsTrue(LoginFlow.Unlocked);
                Assert.AreEqual("Menu", meta.CurrentScreen);
            }
            finally
            {
                LoginFlow.ResetForTests();
                AccountSync.ResetForTests();
                FluffyClimbers.Monetization.Services.Account = null;
            }
        }
    }
}
