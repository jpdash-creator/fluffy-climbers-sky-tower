using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>Owner 2026-12-02 (Final Bug 6): the pinwheel wheel is drawn at its painted size (about 1.1 u) and the Caramel Magnet icon 0.9 u wide.</summary>
    public class FinalBugs6SizeTests
    {
        [Test]
        public void MagnetIconAndSprinklerBurstWidths()
        {
            Assert.AreEqual(0.9f, SpecialPlatformFx.MagnetIconWidth, 0.001f);
            Assert.AreEqual(1.2f, SpecialPlatformFx.SprinklerBurstWidth, 0.001f);
        }

        [Test]
        public void ThePinwheelWheelKeepsThePixelSizeOfItsPlatformPiece()
        {
            // one wheel pixel is as large on screen as one platform pixel: wheel world width = wheel pixels x (platform scale / platform pixels per unit)
            Sprite wheel = Resources.Load<Sprite>("Art/Fc6/r4/pinwheel_wheel");
            Assert.IsNotNull(wheel);
            const float platformScale = 1f, platformPpu = 167f;   // the bake of the pinwheel pieces (platform_set.json ppuBake)
            float s = SpecialPlatformFx.PinwheelWheelScale(platformScale, platformPpu, wheel.pixelsPerUnit);
            Assert.AreEqual(wheel.rect.width * platformScale / platformPpu, wheel.bounds.size.x * s, 0.001f);
            Assert.AreEqual(1.11f, wheel.bounds.size.x * s, 0.03f, "the painted wheel is about 1.1 u wide");
        }
    }
}
