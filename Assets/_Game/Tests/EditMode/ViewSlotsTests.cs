using System.Collections.Generic;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace FluffyClimbers.Tests
{
    /// <summary>The generic slot-array helpers behind the run view (refactor RUN-4): Resize, Grow, ShiftDown and the platform slot release.</summary>
    public class ViewSlotsTests
    {
        [Test]
        public void ResizeAndGrowKeepTheSlotsInPlace()
        {
            PlatformViewSlot[] a = null;
            ViewSlots.Resize(ref a, 3);
            a[2].OffY = 2.5f;
            ViewSlots.Grow(ref a, 2);
            Assert.AreEqual(3, a.Length, "Grow never shrinks");
            ViewSlots.Resize(ref a, 5);
            Assert.AreEqual(5, a.Length);
            Assert.AreEqual(2.5f, a[2].OffY, 0f);
            ViewSlots.Resize(ref a, 4);
            Assert.AreEqual(4, a.Length, "Resize is exact");
        }

        [Test]
        public void ShiftDownMovesEveryFieldOfASlotTogether()
        {
            var slots = new PlatformViewSlot[6];
            for (int i = 0; i < slots.Length; i++) { slots[i].Pose = i + 1; slots[i].BaseScaleX = 10f + i; slots[i].OffY = 20f + i; }
            ViewSlots.ShiftDown(slots, 2);
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(i + 3, slots[i].Pose, "slot " + i);
                Assert.AreEqual(12f + i, slots[i].BaseScaleX, 0f);
                Assert.AreEqual(22f + i, slots[i].OffY, 0f);
            }
            Assert.AreEqual(0, slots[4].Pose, "the tail is cleared");
            Assert.AreEqual(0, slots[5].Pose);
            ViewSlots.ShiftDown(slots, 100);
            for (int i = 0; i < slots.Length; i++) Assert.AreEqual(0, slots[i].Pose, "shifting by more than the length clears all");
            ViewSlots.ShiftDown<PlatformViewSlot>(null, 3);   // no throw
        }

        [Test]
        public void ReleasingALiveSlotPoolsItsRendererOnce()
        {
            var go = new GameObject("slotTest");
            try
            {
                var pool = new Stack<SpriteRenderer>();
                var slot = new PlatformViewSlot { Sr = go.AddComponent<SpriteRenderer>() };
                slot.Tf = slot.Sr.transform;
                Assert.IsTrue(slot.Live);
                Assert.IsTrue(slot.Release(pool));
                Assert.IsFalse(go.activeSelf);
                Assert.IsFalse(slot.Live);
                Assert.IsNull(slot.Tf);
                Assert.AreEqual(1, pool.Count);
                Assert.IsFalse(slot.Release(pool), "a second release does nothing");
                Assert.AreEqual(1, pool.Count);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
