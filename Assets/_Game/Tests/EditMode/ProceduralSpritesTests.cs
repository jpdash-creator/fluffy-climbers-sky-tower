using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>The one cache and bake for code-drawn sprites (refactor RUN-8; audit B3: no new texture on every retry).</summary>
    public class ProceduralSpritesTests
    {
        [Test]
        public void GetBakesOnceAndReturnsTheSameSpriteAfterwards()
        {
            int bakes = 0;
            string key = "test.once." + System.Guid.NewGuid().ToString("N");
            Sprite a = ProceduralSprites.Get(key, () => { bakes++; return ProceduralSprites.Bake(2, 2, (x, y) => new Color32(255, 0, 0, 255), new Vector2(0.5f, 0.5f), 2f, FilterMode.Point, TextureWrapMode.Clamp, "t"); });
            Sprite b = ProceduralSprites.Get(key, () => { bakes++; return null; });
            Assert.AreSame(a, b);
            Assert.AreEqual(1, bakes);
            Object.DestroyImmediate(a.texture);
            Object.DestroyImmediate(a);
        }

        [Test]
        public void ADestroyedSpriteIsBakedAgain()
        {
            string key = "test.destroyed." + System.Guid.NewGuid().ToString("N");
            Sprite a = ProceduralSprites.Get(key, () => ProceduralSprites.Bake(2, 2, (x, y) => new Color32(0, 255, 0, 255), new Vector2(0.5f, 0.5f), 2f, FilterMode.Point, TextureWrapMode.Clamp));
            Object.DestroyImmediate(a.texture);
            Object.DestroyImmediate(a);
            Sprite b = ProceduralSprites.Get(key, () => ProceduralSprites.Bake(2, 2, (x, y) => new Color32(0, 0, 255, 255), new Vector2(0.5f, 0.5f), 2f, FilterMode.Point, TextureWrapMode.Clamp));
            Assert.IsNotNull(b);
            Object.DestroyImmediate(b.texture);
            Object.DestroyImmediate(b);
        }

        [Test]
        public void KeyedSpritesAreStoredAndFound()
        {
            int key = 0x5eed0001;
            Sprite none;
            Sprite sp = ProceduralSprites.Bake(4, 2, (x, y) => new Color32((byte)(x * 10), (byte)(y * 10), 0, 255), new Vector2(0.5f, 0.5f), 2f, FilterMode.Point, TextureWrapMode.Clamp);
            Assert.AreSame(sp, ProceduralSprites.Store(key, sp));
            Assert.IsTrue(ProceduralSprites.TryGet(key, out none));
            Assert.AreSame(sp, none);
            Assert.IsFalse(ProceduralSprites.TryGet(key + 1, out none));
            Object.DestroyImmediate(sp.texture);
            Object.DestroyImmediate(sp);
            Assert.IsFalse(ProceduralSprites.TryGet(key, out none), "a destroyed sprite is not served again");
        }

        [Test]
        public void BakeMakesTheRequestedSizeAndPixels()
        {
            Sprite sp = ProceduralSprites.Bake(4, 2, (x, y) => new Color32((byte)(x * 10), (byte)(y * 10), 0, 255), new Vector2(0.5f, 0.5f), 2f, FilterMode.Point, TextureWrapMode.Clamp, "shape");
            Assert.AreEqual("shape", sp.name);
            Assert.AreEqual(4, sp.texture.width);
            Assert.AreEqual(2, sp.texture.height);
            Assert.AreEqual(new Vector2(2f, 1f), (Vector2)sp.bounds.size, "4 x 2 px at 2 px per unit");
            Color32 px = sp.texture.GetPixel(3, 1);
            Assert.AreEqual(30, px.r);
            Assert.AreEqual(10, px.g);
            Object.DestroyImmediate(sp.texture);
            Object.DestroyImmediate(sp);
        }
    }
}
