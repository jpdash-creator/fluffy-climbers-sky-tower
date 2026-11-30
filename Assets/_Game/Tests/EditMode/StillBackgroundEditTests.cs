using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>Which pictures a run may show behind the tower (owner 2026-11-30: one still picture per attempt).</summary>
    [Category("CriticalUX")]
    public class StillBackgroundEditTests
    {
        [Test]
        public void EveryPlayableRegionOffersItsPicturesAndCandyCanyonLeavesOutTheNearOne()
        {
            var art = Resources.Load<ArtCatalog>("ArtCatalog");
            Assert.IsNotNull(art);
            for (int index = 1; index <= 5; index++)
            {
                RegionArt region = art.ForRegion(index);
                var pictures = RunView.BackgroundPicturesFor(region);
                if (index == 4) CollectionAssert.AreEqual(new[] { region.BgFar, region.BgMid }, pictures);
                else CollectionAssert.AreEqual(new[] { region.BgFar, region.BgMid, region.BgNear }, pictures);
                CollectionAssert.AllItemsAreNotNull(pictures);
            }
        }

        [Test]
        public void ARegionWithoutThreePicturesStillWorks()
        {
            Assert.AreEqual(0, RunView.BackgroundPicturesFor(null).Count);
            Assert.AreEqual(0, RunView.BackgroundPicturesFor(new RegionArt { Index = 6 }).Count);
            var texture = new Texture2D(2, 2);
            Sprite only = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            CollectionAssert.AreEqual(new[] { only }, RunView.BackgroundPicturesFor(new RegionArt { Index = 6, BgMid = only }));
            Object.DestroyImmediate(only);
            Object.DestroyImmediate(texture);
        }
    }
}
