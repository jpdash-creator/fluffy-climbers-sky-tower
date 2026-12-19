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
    /// <summary>Locked region (owner 2026-12-12): with too few gems "Unlock for N gems" opens the Gems page, and Back returns to the map.</summary>
    public sealed class RegionUnlockShopTests
    {
        bool savedHelp;

        [SetUp]
        public void SetUp()
        {
            savedHelp = GameSettings.Help;
            GameSession.InitForTests(new MemorySaveStore());
            GameSettings.Help = false;
        }

        [TearDown]
        public void TearDown() { GameSettings.Help = savedHelp; }

        [UnityTest]
        public IEnumerator TooFewGemsOpensTheGemsPageAndBackReturnsToTheMap()
        {
            SceneManager.LoadScene("Meta");
            yield return null;
            yield return null;
            var meta = Object.FindFirstObjectByType<MetaController>();
            var region = GameSession.Repo.GetRegionByIndex(2);
            Assert.Less(GameSession.Progress.Gems, GameSession.Progress.GemSkipPrice(region), "a fresh save cannot pay");

            meta.ShowMap();
            yield return null;
            meta.OnRegionTapped(region);
            yield return null;
            Button unlock = null;
            foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (b.name.StartsWith("Unlock for")) unlock = b;   // the button shows the gem icon and the number; its name and accessibility label carry the words
            }
            Assert.IsNotNull(unlock, "the unlock button");
            Assert.IsTrue(unlock.interactable, "it can be tapped without enough gems");
            unlock.onClick.Invoke();
            yield return null;

            Assert.AreEqual("Shop", meta.CurrentScreen);
            Assert.AreEqual(ShopScreen.TabGems, meta.CurrentShop.Tab);
            Assert.IsFalse(GameSession.Progress.IsRegionUnlocked(region), "nothing was unlocked");

            Button back = null;
            foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name == "Back") back = b;
            Assert.IsNotNull(back);
            back.onClick.Invoke();
            yield return null;
            Assert.AreEqual("Map", meta.CurrentScreen);
        }
    }
}
