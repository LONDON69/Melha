using UnityEngine;
using UnityEngine.InputSystem;

namespace Melha
{
    /// <summary>Keyboard and gamepad input. The level tester can also drive it.</summary>
    public static class Inputs
    {
        public static bool Auto;                       // true while the automatic level tester plays
        public static Vector2 AutoMove; public static bool AutoJump;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Auto = false; AutoMove = Vector2.zero; AutoJump = false; }

        public static Vector2 Move()
        {
            if (Auto) return AutoMove;
            Vector2 v = Vector2.zero;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
            }
            var g = Gamepad.current;
            if (g != null) v += g.leftStick.ReadValue();
            return Vector2.ClampMagnitude(v, 1f);
        }

        public static bool Jump()
        {
            if (Auto) { bool j = AutoJump; AutoJump = false; return j; }
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
        }

        public static bool JumpHeld()
        {
            if (Auto) return true;
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.spaceKey.isPressed) || (g != null && g.buttonSouth.isPressed);
        }

        public static bool Confirm()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame);
        }

        public static bool UnlockAll() { var k = Keyboard.current; return k != null && k.uKey.wasPressedThisFrame; }

        public static bool Restart() { var k = Keyboard.current; return k != null && k.rKey.wasPressedThisFrame; }

        public static bool Pause()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame)) || (g != null && g.startButton.wasPressedThisFrame);
        }
    }
}
