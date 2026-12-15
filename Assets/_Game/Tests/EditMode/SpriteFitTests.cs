using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>The one place that sizes painted pieces (refactor RUN-7): every fit is a UNIFORM scale, so nothing is stretched (CUX-9).</summary>
    [Category("CriticalUX")]
    public class SpriteFitTests
    {
        Texture2D tex;
        Sprite sprite;   // 100 x 50 px at 100 px per unit = 1 x 0.5 world units

        [SetUp]
        public void SetUp()
        {
            tex = new Texture2D(100, 50);
            sprite = Sprite.Create(tex, new Rect(0, 0, 100, 50), new Vector2(0.5f, 0.5f), 100f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(tex);
        }

        [Test]
        public void FitScalesAreUniformFactorsOfTheSpriteSize()
        {
            Assert.AreEqual(2f, SpriteFit.ScaleToBox(sprite, 2f), 1e-5f, "the larger side (1 u) becomes the diameter");
            Assert.AreEqual(3f, SpriteFit.ScaleToWidth(sprite, 3f), 1e-5f);
            Assert.AreEqual(4f, SpriteFit.ScaleToHeight(sprite, 2f), 1e-5f);
            Assert.AreEqual(1.5f, SpriteFit.HeightAtWidth(sprite, 3f), 1e-5f);
            Assert.AreEqual(2.004f, SpriteFit.ScaleToCover(sprite, 2f, 0.5f, 1.002f), 1e-4f, "cover takes the larger of the two factors");
            Assert.AreEqual(1f, SpriteFit.ScaleToBox(null, 1f), 1e-5f, "a missing sprite counts as 1 x 1");
        }

        [Test]
        public void SetUniformGivesEqualXAndYScale()
        {
            var go = new GameObject("fit");
            try
            {
                SpriteFit.SetUniform(go.transform, 1.7f);
                Vector3 s = go.transform.localScale;
                Assert.AreEqual(s.x, s.y, 0f);
                Assert.AreEqual(1f, s.z, 0f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PlacePieceSetsOneScaleAndPutsTheWalkingSurfaceOnTheLine()
        {
            var metric = new PlatformMetric { W = 100f, H = 50f, BodyLeft = 10f, BodyRight = 90f, SurfaceY = 40f, BodyBottom = 5f };
            float s = SpriteFit.ScaleToBody(in metric, 100f, 2f);   // body is 0.8 u wide, wanted 2 u
            Assert.AreEqual(2.5f, s, 1e-5f);
            var go = new GameObject("piece");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                var slot = new PlatformViewSlot();
                slot.PlacePiece(sr, sprite, in metric, s, SpriteDrawMode.Simple);
                Assert.AreSame(sprite, sr.sprite);
                Assert.AreEqual(go.transform.localScale.x, go.transform.localScale.y, 0f, "never stretched");
                Assert.AreEqual(s, slot.BaseScaleX, 0f);
                Assert.AreEqual(-(25f - 40f) / 100f * s, slot.OffY, 1e-5f, "the centre sits (H/2 - surface) below the walking line");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PlaceOnBottomCentresTheSpriteAndKeepsTheScaleUniform()
        {
            var go = new GameObject("part");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                SpriteFit.PlaceOnBottom(sr, sprite, 2f, 5f, 1f, true);
                Vector3 s = go.transform.localScale;
                Assert.AreEqual(s.x, s.y, 0f);
                Assert.AreEqual(2f, s.x, 1e-5f);
                Assert.AreEqual(5f, go.transform.position.x, 1e-5f);
                Assert.AreEqual(1f + 0.5f, go.transform.position.y, 1e-5f, "bottom edge at yBottom: centre half the scaled height (1 u) above");
                Assert.AreEqual(0.75f, sr.color.a, 1e-5f);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
