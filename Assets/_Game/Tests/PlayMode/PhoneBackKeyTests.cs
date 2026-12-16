using System.Collections;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace FluffyClimbers.Tests
{
    public class PhoneBackKeyTests
    {
        /// <summary>What Android does on the first Back press after a launch: the keyboard appears, and the key goes down and up before the next frame.</summary>
        [UnityTest]
        public IEnumerator TheFirstPressOnAKeyboardThatJustAppearedIsSeen()
        {
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSettings.EditorInputBehaviorInPlayMode editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Keyboard kb = null;
            try
            {
                PhoneBackKey.WasPressedThisFrame();   // the game is already listening
                yield return null;
                yield return null;
                kb = InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Escape));
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                InputSystem.Update();
                Assert.IsTrue(PhoneBackKey.WasPressedThisFrame(), "a press and release in one update on a new keyboard must count as one Back press");
            }
            finally
            {
                if (kb != null) InputSystem.RemoveDevice(kb);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }
        }
    }
}
