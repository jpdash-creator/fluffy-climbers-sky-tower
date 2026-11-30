using System.Collections;
using System.Collections.Generic;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// Owner 2026-11-30: the gameplay background is completely still. One of the region's pictures per attempt, cover-fitted, never moving; region 4 never shows its near
    /// picture; a retry picks again, a revive keeps the picture. Plays the real Run scene.
    /// </summary>
    [Category("CriticalUX")]
    public class StillBackgroundTests
    {
        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            GameSession.Reset();
            GameSession.InitForTests(new MemorySaveStore());
            GoogleConnectPrompt.ResetForTests();
            GoogleConnectPrompt.AutoShow = false;
            RunView.BackgroundPickOverride = -1;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            RunView.BackgroundPickOverride = -1;
            RunView.AspectOverride = 0f;
            foreach (var rc in Object.FindObjectsByType<RunController>(FindObjectsSortMode.None)) rc.enabled = false;
            GameSession.Reset();
        }

        static IEnumerator LoadRun(string levelId)
        {
            GameSession.CurrentLevelId = levelId;
            var op = SceneManager.LoadSceneAsync("Run");
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
        }

        static SpriteRenderer Backdrop(RunController rc)
        {
            Transform t = rc.View.transform.Find("RunWorld/" + RunView.BackdropName);
            Assert.IsNotNull(t, "the run has a background picture");
            return t.GetComponent<SpriteRenderer>();
        }

        /// <summary>Where the middle of the picture is, relative to the middle of the screen.</summary>
        static Vector2 OnScreen(RunController rc)
        {
            return (Vector2)(Backdrop(rc).bounds.center - rc.View.Camera.transform.position);
        }

        [UnityTest]
        public IEnumerator TheBackgroundDoesNotMoveAsTheHeroClimbs()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            rc.Pause();   // the climb is fabricated below; the simulation stands still
            yield return null;
            SpriteRenderer sr = Backdrop(rc);
            Sprite picture = sr.sprite;
            Vector3 scale = sr.transform.localScale;
            float startCam = rc.View.CameraY;
            Assert.Less(OnScreen(rc).magnitude, 0.01f, "centred on the screen");
            foreach (int climbed in new[] { 7, 40, 333 })
            {
                rc.Session.State.KillY = Fx.FromInt(climbed);
                rc.View.SnapToState();
                yield return null;
                Assert.Greater(rc.View.CameraY, startCam + climbed - 5f, "the camera climbed");
                Assert.Less(OnScreen(rc).magnitude, 0.01f, "the picture stays at the same place on screen after " + climbed + " u");
                Assert.AreSame(picture, sr.sprite);
                Assert.AreEqual(scale, sr.transform.localScale);
            }
        }

        [UnityTest]
        public IEnumerator OnePictureOnlyCoverFittedOnEveryAspect()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Pause();
            RegionArt region = GameSession.Art.ForRegion(1);
            var all = new HashSet<Sprite> { region.BgFar, region.BgMid, region.BgNear };
            int shown = 0;
            foreach (SpriteRenderer r in rc.View.GetComponentsInChildren<SpriteRenderer>(true))
                if (all.Contains(r.sprite)) shown++;
            Assert.AreEqual(1, shown, "exactly one background picture is drawn");

            foreach (float aspect in new[] { 9f / 16f, 9f / 19.5f, 9f / 21f, 3f / 4f })
            {
                RunView.AspectOverride = aspect;
                yield return null;
                SpriteRenderer sr = Backdrop(rc);
                float halfW = rc.View.Camera.transform.position.x, halfH = halfW / aspect;
                Vector3 scale = sr.transform.localScale;
                Assert.AreEqual(scale.x, scale.y, 0.0001f, "uniform scale, never stretched");
                Assert.GreaterOrEqual(sr.bounds.extents.x, halfW, "covers the width at " + aspect);
                Assert.GreaterOrEqual(sr.bounds.extents.y, halfH, "covers the height at " + aspect);
                Assert.Less(Mathf.Min(sr.bounds.extents.x / halfW, sr.bounds.extents.y / halfH), 1.01f, "cover fit: no more cropping than needed");
                Assert.Less(OnScreen(rc).magnitude, 0.01f);
            }
        }

        [UnityTest]
        public IEnumerator ARetryCanChangeThePictureAndAReviveKeepsIt()
        {
            yield return LoadRun("lvl_001_01");
            var rc = Object.FindFirstObjectByType<RunController>();
            var seen = new HashSet<Sprite> { rc.View.BackgroundPicture };
            for (int attempt = 0; attempt < 40 && seen.Count < 2; attempt++)
            {
                rc.StartRun("lvl_001_01");
                yield return null;
                seen.Add(rc.View.BackgroundPicture);
            }
            Assert.Greater(seen.Count, 1, "the picture is picked again for every attempt");

            RunView view = rc.View;
            Sprite picture = view.BackgroundPicture;
            rc.Hud.SkipIntro();
            GameSession.Progress.AddGems(100);
            rc.Session.State.Dead = true;
            for (int i = 0; i < 5; i++) yield return null;
            rc.Hud.OnRevive();
            yield return null;
            Assert.IsFalse(rc.Session.Over, "revived");
            Assert.AreSame(view, rc.View);
            Assert.AreSame(picture, rc.View.BackgroundPicture, "a revive keeps the picture");
        }

        [UnityTest]
        public IEnumerator CandyCanyonNeverShowsItsNearPicture()
        {
            yield return LoadRun("lvl_004_01");
            var rc = Object.FindFirstObjectByType<RunController>();
            RegionArt region = GameSession.Art.ForRegion(4);
            var seen = new HashSet<Sprite>();
            for (int pick = 0; pick < 3; pick++)
            {
                RunView.BackgroundPickOverride = pick;
                rc.StartRun("lvl_004_01");
                yield return null;
                seen.Add(rc.View.BackgroundPicture);
            }
            RunView.BackgroundPickOverride = -1;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                rc.StartRun("lvl_004_01");
                yield return null;
                seen.Add(rc.View.BackgroundPicture);
            }
            CollectionAssert.AreEquivalent(new[] { region.BgFar, region.BgMid }, seen);
        }
    }
}
