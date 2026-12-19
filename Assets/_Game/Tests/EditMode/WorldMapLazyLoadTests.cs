using FluffyClimbers.Gameplay;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>The pure chunk-window decisions of the lazily loaded world map (MapChunkWindow).</summary>
    public class WorldMapLazyLoadTests
    {
        static bool[] Flags(int n, params int[] on) { var f = new bool[n]; foreach (int i in on) f[i] = true; return f; }

        [Test]
        public void ViewAtTheBottomSeesTheFirstChunks()
        {
            float vb, vt; int first, last;
            MapChunkWindow.ViewFractions(0f, 10000f, 2000f, out vb, out vt);
            MapChunkWindow.Visible(5, vb, vt, out first, out last);
            Assert.AreEqual(0, first);
            Assert.AreEqual(0, last);   // 0..20 percent is exactly chunk 0
        }

        [Test]
        public void ViewAtTheTopSeesTheLastChunk()
        {
            float vb, vt; int first, last;
            MapChunkWindow.ViewFractions(1f, 10000f, 2500f, out vb, out vt);
            MapChunkWindow.Visible(5, vb, vt, out first, out last);
            Assert.AreEqual(3, first);
            Assert.AreEqual(4, last);
        }

        [Test]
        public void InitialViewLoadsVisibleChunksBeforeNeighbours()
        {
            int n = 5;
            Assert.AreEqual(0, MapChunkWindow.NextToLoad(n, 0, 1, Flags(n), Flags(n), Flags(n)));
            Assert.AreEqual(1, MapChunkWindow.NextToLoad(n, 0, 1, Flags(n, 0), Flags(n), Flags(n)));
            Assert.AreEqual(2, MapChunkWindow.NextToLoad(n, 0, 1, Flags(n, 0, 1), Flags(n), Flags(n)));   // then the neighbour above
            Assert.AreEqual(-1, MapChunkWindow.NextToLoad(n, 0, 1, Flags(n, 0, 1, 2), Flags(n), Flags(n)));
        }

        [Test]
        public void ScrollingTowardTheBottomWantsTheNextChunkBeforeItIsVisible()
        {
            int n = 5;   // view on chunk 3 only, chunk 2 is the next one below
            Assert.IsTrue(MapChunkWindow.IsWanted(2, n, 3, 3));
            Assert.IsFalse(MapChunkWindow.IsVisible(2, 3, 3));
            Assert.AreEqual(2, MapChunkWindow.NextToLoad(n, 3, 3, Flags(n, 3), Flags(n), Flags(n)));
            Assert.AreEqual(4, MapChunkWindow.NextToLoad(n, 3, 3, Flags(n, 2, 3), Flags(n), Flags(n)));
        }

        [Test]
        public void PendingAndFailedChunksAreNotRequestedAgain()
        {
            int n = 3;
            Assert.AreEqual(1, MapChunkWindow.NextToLoad(n, 0, 1, Flags(n), Flags(n, 0), Flags(n)));
            Assert.AreEqual(1, MapChunkWindow.NextToLoad(n, 0, 1, Flags(n), Flags(n), Flags(n, 0)));
            Assert.AreEqual(-1, MapChunkWindow.NextToLoad(n, 0, 0, Flags(n), Flags(n), Flags(n, 0, 1)));
        }

        [Test]
        public void FarChunksAreReleasedNearOnesAreKept()
        {
            int n = 6;
            Assert.IsTrue(MapChunkWindow.IsReleasable(0, 4, 5));
            Assert.IsFalse(MapChunkWindow.IsReleasable(2, 4, 5));
            Assert.AreEqual(0, MapChunkWindow.NextToRelease(n, 4, 5, Flags(n, 0, 3, 4, 5)));
            Assert.AreEqual(-1, MapChunkWindow.NextToRelease(n, 4, 5, Flags(n, 3, 4, 5)));
        }

        [Test]
        public void ResidentSetNeverExceedsTheCapAndVisibleChunksAreNeverReleased()
        {
            int n = 8;
            var resident = Flags(n, 0, 1, 2, 3);   // full: a non-visible chunk is not requested
            Assert.AreEqual(-1, MapChunkWindow.NextToLoad(n, 2, 2, resident, Flags(n), Flags(n)));
            // simulate scrolling up one chunk at a time
            var res = new bool[n]; var none = new bool[n];
            for (int v = 0; v < n; v++)
            {
                for (int step = 0; step < 20; step++)
                {
                    int rel = MapChunkWindow.NextToRelease(n, v, v, res);
                    if (rel >= 0) { Assert.IsFalse(MapChunkWindow.IsVisible(rel, v, v)); res[rel] = false; }
                    int next = MapChunkWindow.NextToLoad(n, v, v, res, none, none);
                    if (next < 0) break;
                    res[next] = true;
                    int count = 0; foreach (bool b in res) if (b) count++;
                    Assert.LessOrEqual(count, MapChunkWindow.MaxResident);
                }
                Assert.IsTrue(res[v], "visible chunk " + v + " resident");
            }
        }

        [Test]
        public void OverTheCapTheFarthestInvisibleChunkGoes()
        {
            int n = 8;
            Assert.AreEqual(0, MapChunkWindow.NextToRelease(n, 2, 2, Flags(n, 0, 1, 2, 3, 4)));
        }

        [Test]
        public void EmptyAndSingleChunkMaps()
        {
            int first, last;
            MapChunkWindow.Visible(0, 0f, 1f, out first, out last);
            Assert.AreEqual(-1, last);
            Assert.AreEqual(-1, MapChunkWindow.NextToLoad(0, first, last, new bool[0], new bool[0], new bool[0]));
            Assert.AreEqual(-1, MapChunkWindow.NextToRelease(0, first, last, new bool[0]));
            MapChunkWindow.Visible(1, 0.2f, 0.9f, out first, out last);
            Assert.AreEqual(0, first); Assert.AreEqual(0, last);
            Assert.AreEqual(0, MapChunkWindow.NextToLoad(1, 0, 0, Flags(1), Flags(1), Flags(1)));
            Assert.AreEqual(-1, MapChunkWindow.NextToLoad(1, 0, 0, Flags(1, 0), Flags(1), Flags(1)));
        }

        [Test]
        public void ViewTallerThanTheMapShowsEverything()
        {
            float vb, vt; int first, last;
            MapChunkWindow.ViewFractions(0.5f, 1000f, 2000f, out vb, out vt);
            MapChunkWindow.Visible(5, vb, vt, out first, out last);
            Assert.AreEqual(0, first);
            Assert.AreEqual(4, last);
        }
    }
}
