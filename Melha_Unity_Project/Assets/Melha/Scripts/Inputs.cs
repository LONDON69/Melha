using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Melha
{
    /// <summary>Small wrapper so the game works with keyboard, mouse and gamepad.</summary>
    public static class Inputs
    {
#if ENABLE_INPUT_SYSTEM
        public static Vector2 Move()
        {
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

        public static Vector2 Look()
        {
            Vector2 v = Vector2.zero;
            if (Mouse.current != null) v += Mouse.current.delta.ReadValue();
            var g = Gamepad.current;
            if (g != null) v += g.rightStick.ReadValue() * 12f;
            return v;
        }

        public static bool Jump()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
        }

        public static bool StartGame()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                || (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame));
        }

        public static bool Restart()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.rKey.wasPressedThisFrame) || (g != null && g.selectButton.wasPressedThisFrame);
        }

        public static bool Escape() { var k = Keyboard.current; return k != null && k.escapeKey.wasPressedThisFrame; }
        public static bool Recenter()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.cKey.wasPressedThisFrame) || (g != null && g.rightStickButton.wasPressedThisFrame);
        }
        public static bool Click() { var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; }
#else
        public static Vector2 Move() => Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        public static Vector2 Look() => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
        public static bool Jump() => Input.GetKeyDown(KeyCode.Space);
        public static bool StartGame() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
        public static bool Restart() => Input.GetKeyDown(KeyCode.R);
        public static bool Escape() => Input.GetKeyDown(KeyCode.Escape);
        public static bool Recenter() => Input.GetKeyDown(KeyCode.C);
        public static bool Click() => Input.GetMouseButtonDown(0);
#endif
    }
}
