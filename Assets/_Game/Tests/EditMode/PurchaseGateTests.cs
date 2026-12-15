using System;
using FluffyClimbers.Monetization;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>Audit B7: one shared "store purchase pending" guard that survives screen rebuilds.</summary>
    public class PurchaseGateTests
    {
        /// <summary>A store that answers only when the test says so.</summary>
        sealed class DeferredPay : IPaymentService
        {
            public Action<PurchaseResult> Pending;
            public int Started;
            public bool Throw;
            public bool IsInitialized { get { return true; } }
            public event Action<PurchaseResult> RecoveredPurchase { add { } remove { } }
            public event Action<PurchaseResult> ActiveSubscriptionFound { add { } remove { } }
            public void Initialize() { }
            public string GetLocalizedPrice(string productId) { return null; }
            public void Purchase(string productId, Action<PurchaseResult> done)
            {
                if (Throw) throw new InvalidOperationException("boom");
                Started++;
                Pending = done;
            }
            public void Restore(Action<bool, string> done) { }
            public void Answer(PurchaseStatus s) { Action<PurchaseResult> d = Pending; Pending = null; d(new PurchaseResult { Status = s, ProductId = "p" }); }
        }

        long now;

        [SetUp]
        public void SetUp() { now = 1000; PurchaseGate.ResetForTests(() => now); }

        [TearDown]
        public void TearDown() { PurchaseGate.ResetForTests(); }

        [Test]
        public void SecondTapWhilePendingIsIgnoredEvenFromAnotherScreenInstance()
        {
            var pay = new DeferredPay();
            int calls = 0;
            Assert.IsTrue(PurchaseGate.Run(pay, "p", r => calls++));
            Assert.IsTrue(PurchaseGate.IsPending);
            // The screen is rebuilt: a new instance has no flag of its own, but the gate still blocks.
            Assert.IsFalse(PurchaseGate.Run(pay, "p", r => calls++));
            Assert.AreEqual(1, pay.Started);
            pay.Answer(PurchaseStatus.Success);
            Assert.AreEqual(1, calls);
        }

        [TestCase(PurchaseStatus.Success)]
        [TestCase(PurchaseStatus.Failed)]
        [TestCase(PurchaseStatus.Cancelled)]
        [TestCase(PurchaseStatus.Pending)]
        [TestCase(PurchaseStatus.Unavailable)]
        public void GateIsReleasedBeforeTheCallbackForEveryOutcome(PurchaseStatus status)
        {
            var pay = new DeferredPay();
            bool pendingInCallback = true;
            PurchaseGate.Run(pay, "p", r => pendingInCallback = PurchaseGate.IsPending);
            pay.Answer(status);
            Assert.IsFalse(pendingInCallback);
            Assert.IsFalse(PurchaseGate.IsPending);
            Assert.IsTrue(PurchaseGate.Run(pay, "p", null), "a new purchase can start after the answer");
        }

        [Test]
        public void GateIsReleasedWhenStartingThrows()
        {
            var pay = new DeferredPay { Throw = true };
            Assert.Throws<InvalidOperationException>(() => PurchaseGate.Run(pay, "p", null));
            Assert.IsFalse(PurchaseGate.IsPending);
        }

        [Test]
        public void GateFreesItselfWhenTheStoreNeverAnswers()
        {
            var pay = new DeferredPay();
            PurchaseGate.Run(pay, "p", null);
            now += PurchaseGate.TimeoutSeconds - 1;
            Assert.IsTrue(PurchaseGate.IsPending);
            now += 1;
            Assert.IsFalse(PurchaseGate.IsPending);
        }

        [Test]
        public void ALateAnswerOfATimedOutPurchaseDoesNotFreeTheNewOne()
        {
            var first = new DeferredPay();
            var second = new DeferredPay();
            PurchaseGate.Run(first, "p", null);
            now += PurchaseGate.TimeoutSeconds;
            Assert.IsTrue(PurchaseGate.Run(second, "p", null));
            first.Answer(PurchaseStatus.Cancelled);
            Assert.IsTrue(PurchaseGate.IsPending, "the stale answer must not release the newer purchase");
            second.Answer(PurchaseStatus.Success);
            Assert.IsFalse(PurchaseGate.IsPending);
        }
    }
}
