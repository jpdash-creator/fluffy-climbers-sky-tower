using UnityEngine;
using UnityEngine.InputSystem;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The phone's Back button (Escape in the Input System), for the menus and the run. On Android the keyboard device only comes into existence with the
    /// first key event, and that event is often dropped while the device is created, so the first Back press of every app launch was lost. Two parts fix it:
    /// <see cref="PrimeOnce"/> makes the game send itself one harmless Shift press at startup, so the device exists before the player presses anything, and
    /// the key is read with an input action, which (unlike polling <c>Keyboard.current</c>) sees a press and release that arrive in the same frame on a new device.
    /// </summary>
    public static class PhoneBackKey
    {
        static InputAction action;

        static InputAction Listener
        {
            get
            {
                if (action == null)
                {
                    action = new InputAction("PhoneBack", InputActionType.Button, "<Keyboard>/escape");
                    action.Enable();
                }
                return action;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void StartListening() { Listener.Enable(); }

        static bool primed;

        /// <summary>Call every frame from the first scene's controller; it does its work once per app launch, on Android only.</summary>
        public static void PrimeOnce()
        {
            if (primed || Application.platform != RuntimePlatform.Android || !Application.isFocused || Time.frameCount < 10) return;
            primed = true;
            try
            {
                AndroidJavaObject activity;
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        long now;
                        using (var clock = new AndroidJavaClass("android.os.SystemClock")) now = clock.CallStatic<long>("uptimeMillis");
                        const int ShiftLeft = 59, VirtualKeyboard = -1, SourceKeyboard = 0x101;
                        for (int downThenUp = 0; downThenUp < 2; downThenUp++)
                            using (var key = new AndroidJavaObject("android.view.KeyEvent", now, now, downThenUp, ShiftLeft, 0, 0, VirtualKeyboard, 0, 0, SourceKeyboard))
                                activity.Call<bool>("dispatchKeyEvent", key);
                    }
                    catch (System.Exception e) { Debug.LogWarning("[PhoneBackKey] could not prime the keyboard: " + e.Message); }
                    finally { activity.Dispose(); }
                }));
            }
            catch (System.Exception e) { Debug.LogWarning("[PhoneBackKey] could not prime the keyboard: " + e.Message); }
        }

        /// <summary>True in the frame the Back button (or Escape) went down.</summary>
        public static bool WasPressedThisFrame() { return Listener.WasPressedThisFrame(); }
    }
}
