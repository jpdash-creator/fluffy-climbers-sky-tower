using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>The pickup style table (refactor RUN-9) holds exactly the sizes, tints, sounds and effects the run view used before it existed.</summary>
    public class PickupStyleTests
    {
        static PickupStyle Style(PickupKind kind, int tag = 0)
        {
            var pk = new Pickup { Kind = kind, Tag = tag };
            return PickupStyles.Of(in pk);
        }

        [Test]
        public void DrawnSizesFollowTheOldTable()
        {
            Assert.AreEqual(1.0f, Style(PickupKind.Star).Diameter, 1e-5f);
            Assert.AreEqual(0.75f, Style(PickupKind.Gem, 0).Diameter, 1e-5f);
            Assert.AreEqual(0.95f, Style(PickupKind.Gem, 2).Diameter, 1e-5f);
            Assert.AreEqual(1.05f, Style(PickupKind.Gem, 3).Diameter, 1e-5f);
            Assert.AreEqual(1.3f, Style(PickupKind.Gem, SimConfig.DoubleGemTag).Diameter, 1e-5f, "a double gem is clearly bigger (CUX-6)");
            Assert.AreEqual(1.1f, Style(PickupKind.HiddenGem, 0).Diameter, 1e-5f);
            Assert.AreEqual(1.35f, Style(PickupKind.HiddenGem, 1).Diameter, 1e-5f);
            Assert.AreEqual(PickupStyles.RingDiameter, Style(PickupKind.Ring).Diameter, 1e-5f);
            Assert.AreEqual(2.2f, RunView.RingDiameter, 1e-5f);
            Assert.AreEqual(0.7f, Style(PickupKind.Coin).Diameter, 1e-5f);
        }

        [Test]
        public void SoundsFollowTheOldTable()
        {
            Assert.AreEqual(Sfx.Star, Style(PickupKind.Star).Sound);
            Assert.AreEqual(Sfx.Star, Style(PickupKind.Ring).Sound, "a ring counts as a star pickup (audit B1)");
            Assert.AreEqual(Sfx.Gem, Style(PickupKind.Gem).Sound);
            Assert.AreEqual(Sfx.Gem, Style(PickupKind.HiddenGem).Sound);
            Assert.AreEqual(Sfx.Coin, Style(PickupKind.Coin).Sound);
        }

        [Test]
        public void PicturesAndTintsFollowTheOldTable()
        {
            Assert.AreEqual(PickupPicture.Star, Style(PickupKind.Star).Picture);
            Assert.AreEqual(PickupPicture.Star, Style(PickupKind.Ring).Picture);
            Assert.AreEqual(PickupPicture.Gem, Style(PickupKind.Gem, 1).Picture);
            Assert.AreEqual(1, Style(PickupKind.Gem, 1).PictureIndex);
            Assert.AreEqual(2, Style(PickupKind.Gem, SimConfig.DoubleGemTag).PictureIndex, "a double gem uses the biggest gem picture");
            Assert.AreEqual(2, Style(PickupKind.HiddenGem).PictureIndex);
            Assert.IsFalse(Style(PickupKind.Star).HasTint, "stars keep their own colours");
            Assert.IsFalse(Style(PickupKind.Coin).HasTint);
            Assert.AreEqual(new Color(1f, 0.95f, 0.55f, 1f), Style(PickupKind.Gem, SimConfig.DoubleGemTag).Tint, "a double gem is gold");
            Assert.AreEqual(new Color(0.65f, 0.9f, 1f), Style(PickupKind.Gem, 1).Tint);
            Assert.AreEqual(new Color(1f, 0.6f, 1f, 1f), Style(PickupKind.HiddenGem).Tint);
            Assert.AreEqual(new Color(0.35f, 0.9f, 1f, 0.9f), Style(PickupKind.Ring).Tint);
        }

        [Test]
        public void CollectEffectsFollowTheOldTable()
        {
            PickupStyle star = Style(PickupKind.Star);
            Assert.IsTrue(star.FxBehindHero);
            Assert.AreEqual(1.1f, star.FxSize, 1e-5f);
            Assert.AreEqual(0.5f, star.FxLife, 1e-5f);
            Assert.AreEqual(0.9f, star.FxRise, 1e-5f);
            Assert.AreEqual(Color.white, star.FxTint);

            PickupStyle gem = Style(PickupKind.Gem, SimConfig.DoubleGemTag);
            Assert.AreEqual(PickupPicture.Gem, gem.FxPicture);
            Assert.AreEqual(0.9f, gem.FxSize, 1e-5f);
            Assert.AreEqual(new Color(1f, 0.85f, 0.3f), gem.FxTint, "the effect of a double gem uses the legendary rarity tint, as before");

            PickupStyle ring = Style(PickupKind.Ring);
            Assert.IsFalse(ring.FxBehindHero);
            Assert.IsTrue(ring.FxOnlyWithoutPaintedArt, "the painted ring plays its own burst frames");
            Assert.AreEqual(2.4f, ring.FxSize, 1e-5f);

            PickupStyle coin = Style(PickupKind.Coin);
            Assert.AreEqual(PickupPicture.Sparkle, coin.FxPicture);
            Assert.AreEqual(0.3f, coin.FxLife, 1e-5f);
            Assert.IsTrue(coin.FxBehindHero);
        }
    }
}
