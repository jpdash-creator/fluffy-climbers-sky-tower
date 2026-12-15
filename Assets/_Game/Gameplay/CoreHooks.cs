#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The one installer that connects the reusable core UI (UiKit, ShopKit, Purchases) to this game: the tap and purchase sounds (UiHooks.PlaySfx = AudioManager.Play)
    /// and Reduced motion (UiKit.ReducedMotion follows GameSettings). Idempotent and safe to call from anywhere, any number of times: it only fills a slot that is still empty,
    /// so a test that installed its own hook keeps it. Callers: GameSettings' static constructor (every settings read), BootLoader.Awake, a RuntimeInitializeOnLoad method
    /// (SubsystemRegistration, before any scene) and, in the editor, an InitializeOnLoad method (EditMode tests). Guard test: CoreHooksTests (EditMode and PlayMode).
    /// A new hook of the core is added HERE and nowhere else.
    /// </summary>
    public static class CoreHooks
    {
        /// <summary>Fills every core hook that is still empty. No allocation after the first call.</summary>
        public static void Install()
        {
            if (UiHooks.PlaySfx == null) UiHooks.PlaySfx = AudioManager.Play;
            if (UiKit.ReducedMotion == null) UiKit.ReducedMotion = ReducedMotionNow;
        }

        /// <summary>True when every core hook is installed (used by the guard test).</summary>
        public static bool IsInstalled { get { return UiHooks.PlaySfx != null && UiKit.ReducedMotion != null; } }

        static bool ReducedMotionNow() { return GameSettings.ReducedMotion; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void InstallBeforeAnyScene() { Install(); }

#if UNITY_EDITOR
        [InitializeOnLoadMethod]
        static void InstallInEditor() { Install(); }
#endif
    }
}
