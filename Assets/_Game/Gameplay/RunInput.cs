using FluffyClimbers.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FluffyClimbers.Gameplay
{
    /// <summary>Supplies the input word (SimInput bits) for each simulation tick. Used by the development-only Autopilot.</summary>
    public interface IInputSource
    {
        int ReadTick();
    }

    /// <summary>
    /// Reads touch (and keyboard / mouse for editor testing) every frame and hands the simulation one input word per tick.
    /// Jump presses are latched until the next tick so no tap is lost between fixed steps.
    /// </summary>
    public sealed class RunInputReader
    {
        bool jumpLatched, jumpHeld;
        int powerLatched;  // SimInput power bits (PowerUps.InputBit), latched like the jump until the next tick
        int keyboardMove;

        /// <summary>Optional override for tests: when set, Update() uses it instead of the devices.</summary>
        public System.Func<int> ScriptedMove;
        public System.Func<bool> ScriptedJump;

        /// <summary>The on-screen controls (set by the HUD once built).</summary>
        public ControlPad Pad;

        /// <summary>Development / test hook (the Autopilot): when set, ReadTick() takes the input word from it instead of the devices.</summary>
        public IInputSource Source;

        public void Update()
        {
            if (ScriptedMove != null || ScriptedJump != null)
            {
                keyboardMove = ScriptedMove != null ? ScriptedMove() : 0;
                if (ScriptedJump != null && ScriptedJump()) jumpLatched = true;
                return;
            }

            // On-screen pad (touch and mouse both arrive through the UI event system).
            keyboardMove = 0;
            jumpHeld = false;
            if (Pad != null)
            {
                if (Pad.Jump != null && Pad.Jump.Held) jumpHeld = true;   // Glide Cape: the jump button held down in the air
                if (Pad.Left != null && Pad.Left.Held) keyboardMove |= SimInput.Left;
                if (Pad.Right != null && Pad.Right.Held) keyboardMove |= SimInput.Right;
                if (Pad.Jump != null && Pad.Jump.PressedEdge) { jumpLatched = true; Pad.Jump.PressedEdge = false; }
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) keyboardMove |= SimInput.Left;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) keyboardMove |= SimInput.Right;
                if (kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) jumpLatched = true;
                if (kb.spaceKey.isPressed || kb.upArrowKey.isPressed || kb.wKey.isPressed) jumpHeld = true;
                // editor keys 1..9: Flight, Rocket, Double Jump, Wall Stick, Shield, Glide Cape, Slow Time, Wide Platforms, Safety Net
                if (kb.digit1Key.wasPressedThisFrame) LatchPower(PowerUp.Flight);
                if (kb.digit2Key.wasPressedThisFrame) LatchPower(PowerUp.Rocket);
                if (kb.digit3Key.wasPressedThisFrame) LatchPower(PowerUp.DoubleJump);
                if (kb.digit4Key.wasPressedThisFrame) LatchPower(PowerUp.WallStick);
                if (kb.digit5Key.wasPressedThisFrame) LatchPower(PowerUp.Shield);
                if (kb.digit6Key.wasPressedThisFrame) LatchPower(PowerUp.Glide);
                if (kb.digit7Key.wasPressedThisFrame) LatchPower(PowerUp.SlowTime);
                if (kb.digit8Key.wasPressedThisFrame) LatchPower(PowerUp.WidePlatforms);
                if (kb.digit9Key.wasPressedThisFrame) LatchPower(PowerUp.SafetyNet);
            }
        }

        /// <summary>Input word for the next simulation tick (movement bits plus the Jump edge, which is then cleared).</summary>
        public int ReadTick()
        {
            if (Source != null) return Source.ReadTick();
            int move = keyboardMove;
            if ((move & SimInput.Left) != 0 && (move & SimInput.Right) != 0) move = 0;   // both pressed cancels
            int bits = move;
            if (jumpLatched)
            {
                bits |= SimInput.Jump;
                jumpLatched = false;
            }
            bits |= powerLatched;
            if (jumpHeld) bits |= SimInput.JumpHeld;
            powerLatched = 0;
            return bits;
        }

        /// <summary>A power-up button was pressed: the activation bit of the type goes into the next tick's input (never lost between ticks).</summary>
        public void LatchPower(PowerUp type)
        {
            powerLatched |= PowerUps.InputBit(type);
        }

        public void Clear()
        {
            jumpLatched = false;
            jumpHeld = false;
            powerLatched = 0;
            keyboardMove = 0;
        }
    }
}
