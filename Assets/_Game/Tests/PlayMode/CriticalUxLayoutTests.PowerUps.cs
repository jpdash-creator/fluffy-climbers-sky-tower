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
    /// <summary>Critical UX: the in-run power-up buttons and the free hero power groups, right- and left-handed, at 100 and 130 percent text.</summary>
    public partial class CriticalUxLayoutTests
    {
        // ---- power-ups (docs/15): the in-run buttons on every aspect, at 130 percent text, right- and left-handed ----

        static void GrantAllPowerUps(int each)
        {
            foreach (PowerUpDef d in GameSession.Progress.PowerUpDefs.Implemented) GameSession.Progress.GrantPowerUp(d.Id, each);
        }

        [UnityTest]
        public IEnumerator PowerUpButtonsFitEveryAspect() { return PowerUpRunAudit(100, false); }

        [UnityTest]
        public IEnumerator PowerUpButtonsSurvive130PercentTextAndLeftHandedLayout() { return PowerUpRunAudit(130, true); }

        IEnumerator PowerUpRunAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            for (int i = 1; i <= 2; i++)
                GameSession.Progress.ApplyRun("lvl_001_0" + i, new RunOutcome { Completed = true, StarMask = 1, Score = 100, CoinsCollected = 10 });
            GrantAllPowerUps(3);
            GameSession.CurrentLevelId = "lvl_001_03";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            var problems = new List<string>();
            Assert.AreEqual(9, rc.Hud.Powers.ButtonCount, "one button per owned type, no loadout limit");
            yield return CheckScreen("run-powerups-intro", () => { }, problems);   // the buttons wait until the intro text is gone
            Assert.IsFalse(rc.Hud.Powers.Visible, "hidden during the intro");
            rc.Hud.SkipIntro();
            int frame = 0;
            rc.Input.ScriptedMove = () => SimInput.Right;
            rc.Input.ScriptedJump = () => frame % 45 == 0;
            for (frame = 1; frame <= 60; frame++) yield return null;
            Assert.IsTrue(rc.Hud.Powers.Visible);

            // thumb side: the buttons sit on the jump side, are well over 48 dp, keep at least 8 dp between ALL pairs and never touch the pad
            var rects = new List<Rect>();
            for (int i = 0; i < 7; i++)
            {
                RectTransform b = rc.Hud.Powers.ButtonRect(i);
                Assert.IsNotNull(b, "button " + i);
                Assert.GreaterOrEqual(b.rect.width, UiKit.MinTouchPx - 1f);
                Assert.GreaterOrEqual(b.rect.height, UiKit.MinTouchPx - 1f);
                Assert.IsNotNull(b.GetComponent<A11yLabel>());
                StringAssert.Contains("left", b.GetComponent<A11yLabel>().Text, "spoken label names the units left");
                rects.Add(LayoutRect(b));
            }
            for (int i = 0; i < rects.Count; i++)
            {
                for (int j = i + 1; j < rects.Count; j++)
                    Assert.GreaterOrEqual(RectDistance(rects[i], rects[j]), UiKit.MinSpacingPx, "power-up buttons " + i + " and " + j + " are closer than 8 dp");
                foreach (HoldButton pad in new[] { rc.Hud.Pad.Left, rc.Hud.Pad.Right, rc.Hud.Pad.Jump })
                    Assert.GreaterOrEqual(RectDistance(rects[i], LayoutRect((RectTransform)pad.transform)), UiKit.MinSpacingPx, "power-up button " + i + " is too close to the pad");
            }
            yield return CheckScreen("run-powerups-ready", () => { }, problems);

            // activate every type through the input path: rings drain, counts stay, seconds show, nothing overlaps; Rocket is refused while Flight runs
            foreach (PowerUp t in PowerUps.Implemented)
                rc.Input.LatchPower(t);
            for (frame = 61; frame <= 90; frame++) yield return null;
            Assert.AreEqual(8, rc.Session.State.PwUsed, "eight buttons reached the simulation, the Rocket waits for the Flight");
            yield return CheckScreen("run-powerups-active", () => { }, problems);
            // stacking: another tap on the Glide Cape adds the full 20 s onto the remaining time
            int glideBefore = rc.Session.State.CapeTicks;
            rc.Input.LatchPower(PowerUp.Glide);
            for (frame = 91; frame <= 100; frame++) yield return null;
            Assert.Greater(rc.Session.State.CapeTicks, glideBefore + 1000, "a second tap adds the base time");
            yield return CheckScreen("run-powerups-stacked", () => { }, problems);
            rc.Session.SettlePowerUps(GameSession.Progress);
            Assert.AreEqual(2, GameSession.Progress.PowerUpCount("pw_flight"), "a used unit is gone after the run settles");
            Assert.AreEqual(1, GameSession.Progress.PowerUpCount("pw_glide"), "two taps used two units");
            Assert.AreEqual(3, GameSession.Progress.PowerUpCount("pw_rocket"), "a refused tap costs nothing");
            Report(problems);
        }

        // ---- hero powers (owner Bug List 6, 2026-11-09): NOT a separate bar any more. A free hero power is merged into the power button of its own type, marked FREE;
        // the buttons sit in two side groups by type: left = Flight, Rocket, Double Jump (max 3), right = Magnet, Shield, Slow Time, Wall Stick (max 4). ----

        [UnityTest]
        public IEnumerator HeroPowerButtonsFitEveryAspectNextToSevenBoughtPowerUps() { return HeroPowerRunAudit(100, false); }

        [UnityTest]
        public IEnumerator HeroPowerButtonsSurvive130PercentTextAndLeftHandedLayout() { return HeroPowerRunAudit(130, true); }

        /// <summary>Hero with powers and NO bought power-up: the free powers alone make the buttons, in their type groups, marked FREE.</summary>
        [UnityTest]
        public IEnumerator FreeHeroPowersAloneFormTheTypeGroups() { return HeroOnlyAudit(100, false); }

        [UnityTest]
        public IEnumerator FreeHeroPowersAloneSurvive130PercentTextAndLeftHandedLayout() { return HeroOnlyAudit(130, true); }

        /// <summary>A Rare or Elite hero has ONE free power: one button on its own, still laid out cleanly.</summary>
        [UnityTest]
        public IEnumerator ASingleFreeHeroPowerFormsOneButton() { return HeroOnlyAudit(100, false, RareTestHero()); }

        [UnityTest]
        public IEnumerator ASingleFreeHeroPowerSurvives130PercentTextAndLeftHandedLayout() { return HeroOnlyAudit(130, true, RareTestHero()); }

        static CharacterSpec LegendaryTestHero()
        {
            // a Legendary hero with the 2 powers its tier rule gives since owner Final Change 2 (default combination: Safety Net + Double Jump; built from the rule, not a row)
            return new CharacterSpec { Id = "test_legendary", Name = "Test Legendary", Rarity = CharacterRarity.Legendary, Powers = TierRules.PowersFor("momo", CharacterRarity.Legendary) };
        }

        static CharacterSpec RareTestHero()
        {
            // a Rare hero with the ONE power of its tier (default combination: Wide Platforms)
            return new CharacterSpec { Id = "test_rare", Name = "Test Rare", Rarity = CharacterRarity.Rare, Powers = TierRules.PowersFor("momo", CharacterRarity.Rare) };
        }

        /// <summary>The merged run buttons: at least 48 dp, labelled, same alpha, at least 8 dp from each other and from the pads, inside the safe area, on the side of their type
        /// group (mirrored by the left-handed option) and clear of the combo and speed pills under the top bar (CUX-3/4).</summary>
        static void AssertPowerGroupsLayout(RunController rc, bool leftHanded)
        {
            PowerUpBar bar = rc.Hud.Powers;
            Assert.LessOrEqual(bar.LeftCount, PowerGroups.MaxLeft);
            Assert.LessOrEqual(bar.RightCount, PowerGroups.MaxRight);
            Assert.AreEqual(bar.ButtonCount, bar.LeftCount + bar.RightCount);
            var rects = new List<Rect>();
            for (int i = 0; i < bar.ButtonCount; i++)
            {
                RectTransform b = bar.ButtonRect(i);
                Assert.IsNotNull(b, "button " + i);
                Assert.GreaterOrEqual(b.rect.width, UiKit.MinTouchPx - 1f);
                Assert.GreaterOrEqual(b.rect.height, UiKit.MinTouchPx - 1f);
                Assert.IsNotNull(b.GetComponent<A11yLabel>());
                Assert.AreEqual(ControlPad.ButtonAlpha, b.GetComponent<CanvasGroup>().alpha, 0.001f);
                Assert.AreEqual(PowerGroups.IsLeft(bar.ButtonType(i)), bar.ButtonIsLeft(i), "group of " + bar.ButtonType(i));
                Rect r = LayoutRect(b);
                Vector2 parent = ((RectTransform)b.parent).rect.size;
                Assert.GreaterOrEqual(r.xMin, 0f, "button " + i + " inside the safe area (left)");
                Assert.LessOrEqual(r.xMax, parent.x, "button " + i + " inside the safe area (right)");
                Assert.GreaterOrEqual(r.yMin, 0f, "button " + i + " inside the safe area (bottom)");
                Assert.LessOrEqual(r.yMax, parent.y, "button " + i + " inside the safe area (top)");
                bool onLeftEdge = r.center.x < parent.x * 0.5f;
                Assert.AreEqual(bar.ButtonIsLeft(i) != leftHanded, onLeftEdge, "the left group sits on the left edge (right edge when left-handed): " + bar.ButtonType(i));
                float mid = parent.x * 0.5f, halfPills = RunHud.BannerW + RunHud.BannerGap * 0.5f + UiKit.MinSpacingPx;
                if (onLeftEdge) Assert.LessOrEqual(r.xMax, mid - halfPills, "button " + i + " clear of the pills under the top bar");
                else Assert.GreaterOrEqual(r.xMin, mid + halfPills, "button " + i + " clear of the pills under the top bar");
                rects.Add(r);
            }
            var pads = new List<Rect>();
            foreach (HoldButton pad in new[] { rc.Hud.Pad.Left, rc.Hud.Pad.Right, rc.Hud.Pad.Jump }) pads.Add(LayoutRect((RectTransform)pad.transform));
            for (int i = 0; i < rects.Count; i++)
            {
                for (int j = i + 1; j < rects.Count; j++)
                    Assert.GreaterOrEqual(RectDistance(rects[i], rects[j]), UiKit.MinSpacingPx, "buttons " + i + " and " + j + " are closer than 8 dp");
                for (int j = 0; j < pads.Count; j++)
                    Assert.GreaterOrEqual(RectDistance(rects[i], pads[j]), UiKit.MinSpacingPx, "button " + i + " is too close to pad " + j);
            }
        }

        IEnumerator HeroPowerRunAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            for (int i = 1; i <= 2; i++)
                GameSession.Progress.ApplyRun("lvl_001_0" + i, new RunOutcome { Completed = true, StarMask = 1, Score = 100, CoinsCollected = 10 });
            GrantAllPowerUps(3);
            RunController.HeroOverride = LegendaryTestHero();
            GameSession.CurrentLevelId = "lvl_001_03";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            var problems = new List<string>();
            PowerUpBar bar = rc.Hud.Powers;
            Assert.AreEqual(9, bar.ButtonCount, "all nine types are bought: one merged button each, no separate hero buttons");
            Assert.AreEqual(4, bar.LeftCount, "left group: Double Jump, Rocket, Flight, Glide Cape");
            Assert.AreEqual(5, bar.RightCount, "right group: Shield, Wall Stick, Slow Time, Wide Platforms, Safety Net");
            Assert.AreEqual(2, rc.Session.Hero.Count, "a Legendary hero has two free hero powers (owner Final Change 2)");
            int free = 0;
            for (int i = 0; i < bar.ButtonCount; i++)
            {
                Assert.IsTrue(bar.ButtonHasBought(i), "bought count shown on " + bar.ButtonType(i));
                Assert.AreEqual(rc.Session.Hero.IndexOf(bar.ButtonType(i)) >= 0, bar.ButtonHasFree(i), "FREE only on the hero's own types");
                if (bar.ButtonHasFree(i)) free++;
            }
            Assert.AreEqual(2, free, "the two hero powers are merged into two of the nine buttons");
            Assert.IsFalse(bar.Visible, "hidden during the intro");
            rc.Hud.SkipIntro();
            int frame = 0;
            rc.Input.ScriptedMove = () => SimInput.Right;
            rc.Input.ScriptedJump = () => frame % 45 == 0;
            for (frame = 1; frame <= 60; frame++) yield return null;
            Assert.IsTrue(bar.Visible);
            AssertPowerGroupsLayout(rc, leftHanded);
            for (int i = 0; i < bar.ButtonCount; i++)
            {
                if (bar.ButtonHasFree(i)) Assert.AreEqual("FREE", bar.ButtonTopText(i), "ready free hero power carries the FREE word (not colour only): " + bar.ButtonType(i));
                else Assert.AreEqual("", bar.ButtonTopText(i), "no FREE tag without a hero power: " + bar.ButtonType(i));
                StringAssert.Contains(bar.ButtonHasFree(i) ? "free hero power" : "left", bar.ButtonRect(i).GetComponent<A11yLabel>().Text);
            }
            yield return CheckScreen("run-heropowers", () => { }, problems);   // every aspect (9:16, 9:19.5, 9:21, 3:4), full and notched safe area

            // free first, then bought: the first tap on a type that has a free hero power takes no unit and starts its cooldown; the second tap takes one bought unit
            int idx = -1;
            for (int i = 0; i < bar.ButtonCount; i++) if (bar.ButtonHasFree(i) && bar.ButtonType(i) != PowerUp.SafetyNet) { idx = i; break; }   // a timed power: an armed Safety Net refuses the second tap
            PowerUp first = bar.ButtonType(idx);
            int heroIdx = rc.Session.Hero.IndexOf(first);
            Assert.GreaterOrEqual(heroIdx, 0);
            int stockBefore = rc.Session.PowerStock(first);
            rc.Input.LatchPower(first);
            for (frame = 61; frame <= 75; frame++) yield return null;
            Assert.IsTrue(PowerUps.IsActive(in rc.Session.State, first));
            Assert.AreEqual(stockBefore, rc.Session.PowerStock(first), "the free hero power takes no inventory unit");
            Assert.IsFalse(rc.Session.Hero.FreeAvailable(heroIdx), "its one free use of the run is spent");
            for (int k = 0; k < rc.Session.Hero.Count; k++) if (k != heroIdx) Assert.IsFalse(rc.Session.Hero.FreeAvailable(k), "one free use per run in total: no other hero power is free any more");
            rc.Input.LatchPower(first);
            for (frame = 76; frame <= 90; frame++) yield return null;
            Assert.AreEqual(stockBefore - 1, rc.Session.PowerStock(first), "the second tap uses a bought unit");
            yield return CheckScreen("run-heropowers-cooldown", () => { }, problems);
            Report(problems);
        }

        IEnumerator HeroOnlyAudit(int textPercent, bool leftHanded, CharacterSpec hero = null)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = leftHanded;
            for (int i = 1; i <= 2; i++)
                GameSession.Progress.ApplyRun("lvl_001_0" + i, new RunOutcome { Completed = true, StarMask = 1, Score = 100, CoinsCollected = 10 });
            hero = hero ?? LegendaryTestHero();
            RunController.HeroOverride = hero;
            GameSession.CurrentLevelId = "lvl_001_03";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            var problems = new List<string>();
            PowerUpBar bar = rc.Hud.Powers;
            int want = 0;
            foreach (PowerUp t in PowerUps.Implemented)
                if (rc.Session.Hero.IndexOf(t) >= 0 || rc.Session.OwnedAtStart(t)) want++;
            Assert.GreaterOrEqual(want, hero.Powers.Length, "every hero power has a button");
            Assert.AreEqual(hero.Powers.Length, rc.Session.Hero.Count, "Rare and Elite have one free power, a Legendary two");
            Assert.AreEqual(want, bar.ButtonCount, "one button per type: bought or free");
            for (int i = 0; i < bar.ButtonCount; i++)
                Assert.AreEqual(rc.Session.OwnedAtStart(bar.ButtonType(i)), bar.ButtonHasBought(i), "the bought count only on bought types: " + bar.ButtonType(i));
            rc.Hud.SkipIntro();
            int frame = 0;
            rc.Input.ScriptedMove = () => SimInput.Right;
            rc.Input.ScriptedJump = () => frame % 45 == 0;
            for (frame = 1; frame <= 60; frame++) yield return null;
            AssertPowerGroupsLayout(rc, leftHanded);
            yield return CheckScreen("run-heropowers-only", () => { }, problems);
            Report(problems);
        }

        /// <summary>
        /// Layout rectangle in canvas reference pixels from anchor, anchored position, pivot and size of a child of the HUD root, so it does not
        /// depend on the canvas scale or on the aspect (power-up buttons and pad buttons are siblings).
        /// </summary>
        static Rect LayoutRect(RectTransform rt)
        {
            Vector2 size = rt.rect.size;
            Vector2 parent = ((RectTransform)rt.parent).rect.size;
            float x = rt.anchorMin.x * parent.x + rt.anchoredPosition.x - rt.pivot.x * size.x;
            float y = rt.anchorMin.y * parent.y + rt.anchoredPosition.y - rt.pivot.y * size.y;
            return new Rect(x, y, size.x, size.y);
        }

        /// <summary>Empty space between two rectangles (0 when they touch or overlap; the larger axis gap when separated on both).</summary>
        static float RectDistance(Rect a, Rect b)
        {
            float dx = Mathf.Max(0f, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax));
            float dy = Mathf.Max(0f, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
