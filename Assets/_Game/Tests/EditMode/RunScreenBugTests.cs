using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>Run screen bug fixes of the refactor audit (B1, B2, B3, B10).</summary>
    public class RunScreenBugTests
    {
        [Test]
        public void B1_ARingTakenCountsAsAPickupSoItsEffectAndSoundPlay()
        {
            var s = new SimState();
            int before = RunController.PickedCount(in s);
            s.Rings = 1;
            Assert.Greater(RunController.PickedCount(in s), before, "a ring must raise the picked count");
            int a = RunController.PickedCount(in s);
            s.Stars = 1; s.Gems = 1; s.HiddenGems = 1; s.Coins = 1;
            Assert.AreEqual(a + 4, RunController.PickedCount(in s), "every other pickup kind still counts once");
        }

        static Sprite NewSprite()
        {
            var tex = new Texture2D(2, 2);
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }

        [Test]
        public void B2_TheSecondAnimationFrameFollowsItsPlatformThroughAnEndlessRebase()
        {
            Sprite a = NewSprite(), b = NewSprite(), c = NewSprite();
            try
            {
                var fx = new SpecialPlatformFx((n, sp, o) => null, false);
                fx.SetAltFrameForTest(3, a);
                fx.SetAltFrameForTest(5, b);
                fx.SetAltFrameForTest(1, c);   // below the window: leaves with the first 2 platforms
                fx.ShiftDown(2);
                Assert.IsNull(fx.AltFrameOf(5), "the old slot of platform 5 must not keep a frame");
                Assert.AreSame(a, fx.AltFrameOf(1), "platform 3 is platform 1 now and keeps its own frame");
                Assert.AreSame(b, fx.AltFrameOf(3), "platform 5 is platform 3 now and keeps its own frame");
                Assert.IsNull(fx.AltFrameOf(2), "a platform without a frame stays without one");
                fx.ShiftDown(100);
                for (int i = 0; i < 8; i++) Assert.IsNull(fx.AltFrameOf(i));
            }
            finally
            {
                Object.DestroyImmediate(a.texture); Object.DestroyImmediate(a);
                Object.DestroyImmediate(b.texture); Object.DestroyImmediate(b);
                Object.DestroyImmediate(c.texture); Object.DestroyImmediate(c);
            }
        }

        [Test]
        public void B2_ReleasingAPlatformClearsItsSecondFrame()
        {
            Sprite a = NewSprite();
            try
            {
                var fx = new SpecialPlatformFx((n, sp, o) => null, false);
                fx.SetAltFrameForTest(2, a);
                fx.Release(2);
                Assert.IsNull(fx.AltFrameOf(2));
            }
            finally { Object.DestroyImmediate(a.texture); Object.DestroyImmediate(a); }
        }

        [Test]
        public void B3_ProceduralRunSpritesAreBakedOnceAndReusedOnEveryRetry()
        {
            Sprite g1 = RunView.SharedGalaxy(), w1 = RunView.SharedWhite(), r1 = RunView.SharedRing();
            Assert.IsTrue(g1 != null && w1 != null && r1 != null);
            Assert.AreSame(g1, RunView.SharedGalaxy());
            Assert.AreSame(w1, RunView.SharedWhite());
            Assert.AreSame(r1, RunView.SharedRing());
        }

        [Test]
        public void B10_AMoonJellyLaunchPlaysTheBounceSoundLikeEveryOtherLaunchKind()
        {
            Assert.IsTrue(RunView.IsBounceSound(PlatformKind.MoonJellyChain));
            Assert.IsTrue(RunView.IsBounceSound(PlatformKind.Bounce));
            Assert.IsTrue(RunView.IsBounceSound(PlatformKind.Dandelion));
            Assert.IsFalse(RunView.IsBounceSound(PlatformKind.Normal));
        }
    }
}
