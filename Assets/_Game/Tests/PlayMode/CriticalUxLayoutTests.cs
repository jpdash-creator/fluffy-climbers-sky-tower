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
    /// <summary>Enforces the critical UX rules (docs/11, CUX-3/4/5): no overlapping text or buttons, nothing outside the safe area, touch targets of at least 48 dp and text of at least 16 sp on every supported aspect ratio. Category CriticalUX.
    /// The canvas follows the camera's target texture, so each aspect is simulated by rendering to a texture of that size. The layout kit (aspects, safe areas, scene load, the one audit, reporting) is the public <see cref="UxHarness"/>; this class is split by screen family into the CriticalUxLayoutTests.*.cs partial files.</summary>
    [Category("CriticalUX")]
    public partial class CriticalUxLayoutTests
    {
        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            GameSession.Reset();
            GameSession.InitForTests(new MemorySaveStore());
            GoogleConnectPrompt.ResetForTests();
            GoogleConnectPrompt.AutoShow = false;   // Bug List 1 B1.c: the Google connect pop-up is tested on its own, not over every Home screen
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            foreach (var rc in Object.FindObjectsByType<RunController>(FindObjectsSortMode.None)) rc.enabled = false;
            foreach (var mc in Object.FindObjectsByType<MetaController>(FindObjectsSortMode.None)) mc.enabled = false;
            UiKit.SafeAreaNormalized = () => new Rect(0f, 0f, 1f, 1f);
            RunView.AspectOverride = 0f;
            RunController.HeroOverride = null;
            PlayerPrefs.DeleteAll();
            GameSettings.ApplyTextScale();
            GameSettings.ApplyFlags();    // the admin audits turn System Test switches on: back to production behaviour
            GameSettings.ShowDevRowsForTests = false;
            Services.Account = null;      // account scenarios use stub services: back to the default
            AccountSync.ResetForTests();
            GameSession.Reset();
        }

        // ---- emulator report 2 regressions (2026-11-02): settings reset button, level popup, rewards region names, list ends ----

        static Rect CanvasBox(RectTransform rt)
        {
            Canvas c = rt.GetComponentInParent<Canvas>().rootCanvas;
            return ToCanvasUnits(rt, Camera.main, c.scaleFactor);
        }

        static RectTransform FindRt(string name, Transform under = null)
        {
            foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
            {
                if (rt.name != name || !rt.gameObject.activeInHierarchy) continue;
                if (under != null && !IsDescendant(rt, under)) continue;
                return rt;
            }
            return null;
        }

        /// <summary>The touch-target rule is in dp on the real density: 720 x 1280 at 320 dpi needs 144 reference px (the old fixed 126 was 42 dp).</summary>
        [Test]
        public void TouchMinimumFollowsRealDensity()
        {
            Assert.GreaterOrEqual(UiKit.MinTouchRefFor(320f, 720, 1280), 143.9f, "720x1280 @320 dpi");
            Assert.GreaterOrEqual(UiKit.MinTouchRefFor(320f, 1080, 1920), UiKit.MinTouchPx - 0.1f, "1080x1920 @320 dpi never drops below the reference minimum");
            Assert.AreEqual(UiKit.MinTouchPx, UiKit.MinTouchRefFor(420f, 1080, 1920), 0.5f, "1080x1920 @420 dpi stays at the 411 dp reference");
            Assert.AreEqual(UiKit.MinTouchPx, UiKit.MinTouchRefFor(0f, 1080, 1920), 0.01f, "unknown dpi falls back");
        }
    }
}
