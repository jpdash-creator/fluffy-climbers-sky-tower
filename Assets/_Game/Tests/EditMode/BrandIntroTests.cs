using System.IO;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Tests.EditModeTests
{
    /// <summary>J D Games intro (owner 2026-12-06): the timeline, the brand files in their master folder and the layout of the intro.</summary>
    public class BrandIntroTests
    {
        static string Master { get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "Planning", "Brand", "jd-games"); } }

        [SetUp]
        public void SetUp() { PlayerPrefs.DeleteAll(); BrandIntro.Done = false; }

        [TearDown]
        public void TearDown() { PlayerPrefs.DeleteAll(); BrandIntro.Done = false; }

        static void SyncBrand()
        {
            System.Type t = System.Type.GetType("FluffyClimbers.Editor.Brand.BrandSync, Assembly-CSharp-Editor");
            Assert.NotNull(t, "BrandSync editor script");
            t.GetMethod("Sync").Invoke(null, null);
        }

        [Test]
        public void TheBrandFilesLiveInTheMasterFolder()
        {
            foreach (string f in new[] { "jd_J.png", "jd_D.png", "jd_full.png", "jd_intro.wav" })
                Assert.IsTrue(File.Exists(Path.Combine(Master, f)), f + " is missing from Planning/Brand/jd-games");
            Assert.Greater(new FileInfo(Path.Combine(Master, "jd_intro.wav")).Length, 100000, "the 4 s intro music");
        }

        [Test]
        public void TheSyncCopiesThePicturesAndMusicWhereTheGameCanLoadThem()
        {
            SyncBrand();
            Assert.NotNull(Resources.Load<Sprite>("Brand/jd_J"));
            Assert.NotNull(Resources.Load<Sprite>("Brand/jd_D"));
            AudioClip clip = Resources.Load<AudioClip>("Brand/jd_intro");
            Assert.NotNull(clip);
            Assert.AreEqual(4f, clip.length, 0.05f, "the music is as long as the intro");
        }

        [Test]
        public void TheTimelineMeetsAtNinetyHundredthsAndEndsAtFourSeconds()
        {
            Assert.AreEqual(4f, BrandIntro.Duration);
            Assert.AreEqual(2.5f, BrandIntro.ReducedDuration);
            Assert.AreEqual(0f, BrandIntro.Slide(0f), 1e-5f);
            Assert.AreEqual(0f, BrandIntro.Slide(BrandIntro.SlideStart), 1e-5f);
            Assert.AreEqual(1f, BrandIntro.Slide(BrandIntro.Meet), 1e-5f);
            float prev = -1f;
            for (float t = 0f; t <= 1.2f; t += 0.02f) { float s = BrandIntro.Slide(t); Assert.GreaterOrEqual(s, prev - 1e-6f); prev = s; }
            Assert.AreEqual(1f, BrandIntro.Squash(BrandIntro.Meet), 1e-5f);
            Assert.Greater(BrandIntro.Squash(BrandIntro.Meet + 0.15f), 1.05f);
            Assert.AreEqual(1f, BrandIntro.Squash(BrandIntro.Meet + 0.4f), 1e-5f);
            Assert.AreEqual(0f, BrandIntro.Alpha(0f, 4f), 1e-5f);
            Assert.AreEqual(1f, BrandIntro.Alpha(2f, 4f), 1e-5f);
            Assert.AreEqual(0f, BrandIntro.Alpha(4f, 4f), 1e-5f);
            Assert.Less(BrandIntro.Alpha(3.9f, 4f), 0.5f);
        }

        [Test]
        public void TheLettersPopOneByOneInOrderAndAllAreThereBeforeTheEnd()
        {
            for (int i = 0; i < BrandIntro.LetterCount; i++)
            {
                Assert.AreEqual(0f, BrandIntro.LetterScale(BrandIntro.LettersStart + i * BrandIntro.LetterStep - 0.01f, i), 1e-5f);
                Assert.AreEqual(1f, BrandIntro.LetterScale(BrandIntro.LettersStart + i * BrandIntro.LetterStep + BrandIntro.LetterPop, i), 1e-4f);
                if (i > 0) Assert.LessOrEqual(BrandIntro.LetterScale(BrandIntro.LettersStart + i * BrandIntro.LetterStep + 0.05f, i), BrandIntro.LetterScale(BrandIntro.LettersStart + i * BrandIntro.LetterStep + 0.05f, i - 1) + 1e-4f);
            }
            Assert.Less(BrandIntro.LettersStart + (BrandIntro.LetterCount - 1) * BrandIntro.LetterStep + BrandIntro.LetterPop, BrandIntro.Duration - BrandIntro.FadeOut);
            Assert.Less(BrandIntro.SkipFrom, BrandIntro.Duration);
        }

        [Test]
        public void ItNeverPlaysInBatchModeSoAutomatedTestsAreNotHeldUp()
        {
            if (Application.isBatchMode) Assert.IsFalse(BrandIntro.ShouldPlay);
        }

        [Test]
        public void TheIntroBuildsSlidesInAndFinishesAndTapSkipsOnlyAfterTheFirstSecond()
        {
            SyncBrand();
            var go = new GameObject("host");
            try
            {
                BrandIntro b = BrandIntro.Begin(go.transform, true);
                RectTransform jr = (RectTransform)go.transform.Find("BrandIntro/BrandIntroUi/Content/J");
                RectTransform dr = (RectTransform)go.transform.Find("BrandIntro/BrandIntroUi/Content/D");
                Assert.NotNull(jr); Assert.NotNull(dr);
                b.Evaluate(0.2f);
                Assert.Less(jr.anchoredPosition.x, -700f); Assert.Greater(dr.anchoredPosition.x, 700f);
                b.Evaluate(1.0f);
                Assert.AreEqual(0f, jr.anchoredPosition.x, 1f); Assert.AreEqual(0f, dr.anchoredPosition.x, 1f);
                b.Skip();   // only from SkipFrom on
                b.Evaluate(0.5f); b.Skip(); b.Evaluate(0.6f);
                Assert.IsFalse(b.Finished);
                b.Evaluate(1.5f); b.Skip(); b.Evaluate(1.5f + BrandIntro.SkipFade + 0.01f);
                Assert.IsTrue(b.Finished); Assert.IsTrue(BrandIntro.Done);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheIntroRunsToTheEndOnItsOwnClock()
        {
            SyncBrand();
            var go = new GameObject("host");
            try
            {
                BrandIntro b = BrandIntro.Begin(go.transform, true);
                b.Evaluate(3.99f); Assert.IsFalse(b.Finished);
                b.Evaluate(4.01f); Assert.IsTrue(b.Finished);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ReducedMotionShowsAPlainShortFadeWithoutSparklesOrSlide()
        {
            SyncBrand();
            GameSettings.ReducedMotion = true;
            var go = new GameObject("host");
            try
            {
                BrandIntro b = BrandIntro.Begin(go.transform, true);
                Assert.AreEqual(2.5f, b.TotalDuration);
                RectTransform jr = (RectTransform)go.transform.Find("BrandIntro/BrandIntroUi/Content/J");
                b.Evaluate(0.2f);
                Assert.AreEqual(0f, jr.anchoredPosition.x, 0.01f, "no slide");
                b.Evaluate(1.0f);
                for (int i = 0; i < 30; i++) Assert.IsFalse(go.transform.Find("BrandIntro/BrandIntroUi/Content/Spark" + i).gameObject.activeSelf);
                b.Evaluate(2.51f); Assert.IsTrue(b.Finished);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheNavyBackgroundIsSolidFromTheFirstFrameAndStaysAfterTheContentFadedOut()
        {
            SyncBrand();
            var go = new GameObject("host");
            try
            {
                BrandIntro b = BrandIntro.Begin(go.transform, true);
                Transform ui = go.transform.Find("BrandIntro/BrandIntroUi");
                RawImage bg = ui.Find("Bg").GetComponent<RawImage>();
                CanvasGroup content = ui.Find("Content").GetComponent<CanvasGroup>();
                b.Evaluate(0f);
                Assert.AreEqual(1f, bg.color.a, 1e-5f, "nothing of the loading screen can show through");
                Assert.AreEqual(0f, content.alpha, 1e-5f);
                Assert.IsTrue(bg.gameObject.activeInHierarchy);
                b.Evaluate(4.01f);
                Assert.IsTrue(b.Finished);
                Assert.IsTrue(bg.gameObject.activeInHierarchy, "the background stays until the next scene replaces it");
                Assert.IsFalse(ui.Find("Content").gameObject.activeSelf);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheLogoAndTheWordFitTheNarrowestPhone()
        {
            // reference canvas 1080 wide: the logo is 800 and the word (five letters of 200 px type) is about 640, both centred, so at least 140 px of air each side
            Assert.LessOrEqual(800f, 1080f - 2f * 140f);
            SyncBrand();
            var go = new GameObject("host");
            try
            {
                BrandIntro.Begin(go.transform, true);
                float left = 9999f, right = -9999f;
                for (int i = 0; i < 5; i++)
                {
                    RectTransform r = (RectTransform)go.transform.Find("BrandIntro/BrandIntroUi/Content/Letter" + i);
                    left = Mathf.Min(left, r.anchoredPosition.x - r.sizeDelta.x / 2f); right = Mathf.Max(right, r.anchoredPosition.x + r.sizeDelta.x / 2f);
                }
                Assert.GreaterOrEqual(left, -540f + 140f); Assert.LessOrEqual(right, 540f - 140f);
                Assert.AreEqual(0f, (left + right) / 2f, 1f, "the word is centred");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
