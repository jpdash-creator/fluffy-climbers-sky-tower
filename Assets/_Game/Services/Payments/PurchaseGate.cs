using System;

namespace FluffyClimbers.Monetization
{
    /// <summary>
    /// ONE guard for "a store purchase is pending", shared by every screen (audit B7). It is static on purpose: a screen that is rebuilt, closed and reopened while the
    /// store sheet is open must not offer a second purchase, so the flag cannot live on a screen instance. Game-agnostic (only IPaymentService), so it can move to a core assembly.
    /// Released when the store answers (success, failure, cancel, pending), when starting throws, and by a safety timeout if the answer never comes (app paused or killed store sheet).
    /// </summary>
    public static class PurchaseGate
    {
        /// <summary>Longest a purchase may stay pending before the gate frees itself (seconds).</summary>
        public const long TimeoutSeconds = 180;

        static bool pending;
        static int token;
        static long startedAt;
        static Func<long> clock = DefaultClock;

        static long DefaultClock() { return DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond; }

        /// <summary>True while a purchase is waiting for the store (and has not timed out).</summary>
        public static bool IsPending
        {
            get
            {
                if (pending && clock() - startedAt >= TimeoutSeconds) pending = false;
                return pending;
            }
        }

        /// <summary>Takes the gate. False (nothing started) when another purchase is pending.</summary>
        public static bool TryBegin(out int gateToken)
        {
            if (IsPending) { gateToken = 0; return false; }
            pending = true;
            startedAt = clock();
            gateToken = ++token;
            return true;
        }

        /// <summary>Frees the gate. A stale token (a purchase that already timed out and was replaced) is ignored.</summary>
        public static void End(int gateToken)
        {
            if (gateToken == token) pending = false;
        }

        /// <summary>
        /// Starts a store purchase if none is pending. Returns false when ignored (a second tap). The gate is freed before done runs, once, for every outcome;
        /// done is the caller's grant-and-save callback and runs exactly once on the main thread like IPaymentService.Purchase.
        /// </summary>
        public static bool Run(IPaymentService pay, string productId, Action<PurchaseResult> done)
        {
            int t;
            if (!TryBegin(out t)) return false;
            bool answered = false;
            try
            {
                pay.Purchase(productId, r =>
                {
                    if (answered) return;
                    answered = true;
                    End(t);
                    if (done != null) done(r);
                });
            }
            catch
            {
                End(t);
                throw;
            }
            return true;
        }

        /// <summary>Tests only: clears the gate and restores the real clock.</summary>
        public static void ResetForTests(Func<long> testClock = null)
        {
            pending = false;
            token++;
            clock = testClock ?? DefaultClock;
        }
    }
}
