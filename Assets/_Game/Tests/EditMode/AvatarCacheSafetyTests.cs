using NUnit.Framework;
using FluffyClimbers.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Tests
{
    /// <summary>Avatar pictures are never destroyed while an Image still shows them or before the grace frames passed (crash cluster: GPU upload of a destroyed texture).</summary>
    public class AvatarCacheSafetyTests
    {
        GameObject host;

        [SetUp]
        public void SetUp()
        {
            AvatarCache.Loader = (url, done) => done(new Texture2D(8, 8));
            AvatarCache.Clear();
            AvatarCache.ProcessPending(int.MaxValue, s => false);
        }

        [TearDown]
        public void TearDown()
        {
            AvatarCache.Loader = null;
            AvatarCache.Clear();
            AvatarCache.ProcessPending(int.MaxValue, s => false);
            if (host != null) Object.DestroyImmediate(host);
        }

        static Sprite Load(string url)
        {
            Sprite got = null;
            AvatarCache.Request(url, s => got = s);
            return got;
        }

        [Test]
        public void ShownSpriteSurvivesClearAndAnUnshownOneIsDestroyedOnlyAfterTheGraceFrames()
        {
            Sprite shown = Load("https://x/shown.png");
            Sprite free = Load("https://x/free.png");
            Texture2D shownTex = shown.texture;
            host = new GameObject("img", typeof(Image));
            host.GetComponent<Image>().sprite = shown;

            AvatarCache.Clear();
            Assert.AreEqual(0, AvatarCache.Count);
            Assert.AreEqual(2, AvatarCache.PendingCount);
            Assert.IsTrue(shown != null && free != null, "nothing is destroyed at once");

            AvatarCache.ProcessPending(Time.frameCount, null);
            Assert.AreEqual(2, AvatarCache.PendingCount, "inside the grace frames nothing is destroyed");

            int later = Time.frameCount + AvatarCache.GraceFrames + 1;
            AvatarCache.ProcessPending(later, null);
            Assert.IsTrue(shown != null && shownTex != null, "a sprite an Image shows is kept");
            Assert.IsTrue(free == null, "an unshown sprite is destroyed after the grace");
            Assert.AreEqual(1, AvatarCache.PendingCount);

            host.GetComponent<Image>().sprite = null;
            AvatarCache.ProcessPending(later + 1000, null);
            Assert.IsTrue(shown == null && shownTex == null);
            Assert.AreEqual(0, AvatarCache.PendingCount);
        }

        [Test]
        public void TrimDetachesWithoutDestroyingAndMaxEntriesHoldsAfterTheQueueDrains()
        {
            Sprite first = null;
            for (int i = 0; i <= AvatarCache.MaxEntries; i++)
            {
                Sprite s = Load("https://x/" + i + ".png");
                if (i == 0) first = s;
            }
            Assert.AreEqual(AvatarCache.MaxEntries + 1, AvatarCache.Count);
            host = new GameObject("img", typeof(Image));
            host.GetComponent<Image>().sprite = first;

            AvatarCache.Trim();
            Assert.AreEqual(0, AvatarCache.Count);
            Assert.IsTrue(first != null, "Trim never destroys at once");
            Assert.Null(AvatarCache.Peek("https://x/0.png"), "detached pictures are not handed out again");

            AvatarCache.ProcessPending(Time.frameCount + AvatarCache.GraceFrames + 1, null);
            Assert.IsTrue(first != null, "still shown, still alive");
            Assert.AreEqual(1, AvatarCache.PendingCount);
            Assert.LessOrEqual(AvatarCache.Count, AvatarCache.MaxEntries);
        }
    }
}
