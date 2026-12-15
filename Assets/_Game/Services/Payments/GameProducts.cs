using UnityEngine;

namespace FluffyClimbers.Monetization
{
    /// <summary>
    /// Game-side hook installer for the core services assembly (FluffyCore.Services): tells <see cref="StubPaymentService"/> where this game's product table is.
    /// Installed (idempotent) at runtime start, on every editor domain load (so EditMode tests see it) and by <see cref="ProductCatalog"/>'s own static constructor.
    /// </summary>
    public static class GameProducts
    {
        public static void Install() { StubPaymentService.ProductLookup = ProductCatalog.Get; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnRuntimeStart() { Install(); }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void OnEditorLoad() { Install(); }
#endif
    }
}
