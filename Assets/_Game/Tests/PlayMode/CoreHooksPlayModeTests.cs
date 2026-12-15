using FluffyClimbers.Gameplay;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// Guard for the core UI hooks (asmdef split): the game must have connected the reusable core UI (sound and Reduced motion) WITHOUT this test calling the installer,
    /// i.e. through the real installation points (RuntimeInitializeOnLoad SubsystemRegistration, GameSettings static constructor). A new hook that is not installed there fails here.
    /// </summary>
    [Category("CriticalUX")]
    public class CoreHooksPlayModeTests
    {
        [Test]
        public void EveryCoreHookIsInstalledByTheGame()
        {
            Assert.IsNotNull(UiHooks.PlaySfx, "UiHooks.PlaySfx must be installed (CoreHooks.Install): taps and purchases would be silent");
            Assert.IsNotNull(UiKit.ReducedMotion, "UiKit.ReducedMotion must be installed (CoreHooks.Install): lists would ignore Reduced motion");
            Assert.IsTrue(CoreHooks.IsInstalled);
        }

        [Test]
        public void ReducedMotionHookFollowsTheGameSetting()
        {
            Assert.AreEqual(GameSettings.ReducedMotion, UiKit.ReducedMotion(), "the core hook must read the game's setting");
        }

        [Test]
        public void InstallIsIdempotentAndKeepsAnInstalledHook()
        {
            var keep = UiHooks.PlaySfx;
            var keepRm = UiKit.ReducedMotion;
            try
            {
                int calls = 0;
                UiHooks.PlaySfx = s => calls++;
                CoreHooks.Install();
                CoreHooks.Install();
                UiHooks.Play(Sfx.Tap);
                Assert.AreEqual(1, calls, "Install only fills empty slots: a hook a test installed stays");
            }
            finally { UiHooks.PlaySfx = keep; UiKit.ReducedMotion = keepRm; }
            CoreHooks.Install();
            Assert.IsTrue(CoreHooks.IsInstalled);
        }

        [Test]
        public void ANullSlotIsRefilledByInstall()
        {
            var keep = UiHooks.PlaySfx;
            UiHooks.PlaySfx = null;
            Assert.DoesNotThrow(() => UiHooks.Play(Sfx.Tap), "no hook = silent, never a crash (CUX-10)");
            CoreHooks.Install();
            Assert.IsNotNull(UiHooks.PlaySfx);
            UiHooks.PlaySfx = keep;
        }
    }
}
