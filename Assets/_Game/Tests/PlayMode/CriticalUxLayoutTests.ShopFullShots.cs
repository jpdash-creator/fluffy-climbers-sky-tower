using System.Collections;
using System.Collections.Generic;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static FluffyClimbers.Tests.UxHarness;

namespace FluffyClimbers.Tests
{
    public partial class CriticalUxLayoutTests
    {
        /// <summary>
        /// Screenshots of the WHOLE Shop for owner review (2026-12-20): every tab scrolled from the top to the end in steps of 600 reference px (the list clamps at its end, so the last
        /// steps repeat the bottom). With BU_SHOTS set the PNGs are named shop-full-<tab>-<step>_9x16 / _9x21; the layout audit of each step runs as in the other shop scroll tests.
        /// </summary>
        [UnityTest]
        public IEnumerator ShopWholePageShots()
        {
            GameSettings.TextPercent = 100;
            ShopScreen.TestPurchasesOverride = null;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            GameSession.Progress.AddGems(300);
            GameSession.Progress.AddCoins(12345);
            int[] tabs = { ShopScreen.TabBundles, ShopScreen.TabVip, ShopScreen.TabCharacter, ShopScreen.TabGems };
            string[] names = { "bundles", "vip", "heroes", "gems" };
            string[] firstBanner = { "Bundles", "Subscription", "Heroes", "Gems" };
            for (int t = 0; t < tabs.Length; t++)
            {
                int tab = tabs[t];
                for (int step = 0; step < 9; step++)
                    yield return CheckShopScroll("shop-full-" + names[t] + "-" + step, () => meta.ShowShop(tab), "Banner_" + firstBanner[t], step * 600f, problems, true);
            }
            Report(problems);
        }
    }
}
