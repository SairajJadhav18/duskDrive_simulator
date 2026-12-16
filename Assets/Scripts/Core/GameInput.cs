using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DuskDrift
{
    /// <summary>
    /// Reads keyboard and gamepad directly. Works with the new Input System package (Unity 6 default)
    /// and falls back to the old Input Manager if that is what the project uses.
    /// Keyboard: WASD / arrows drive, Space drift, Left Shift boost, R restart, Esc pause.
    /// Gamepad: triggers gas/brake, left stick steer, B or RB drift, A boost, Select restart, Start pause.
    /// </summary>
    public static class GameInput
    {
        public static float Throttle()
        {
            float v = 0f;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v -= 1f;
            }
            var g = Gamepad.current;
            if (g != null) v += g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue();
#else
            v = Input.GetAxisRaw("Vertical");
#endif
            return Mathf.Clamp(v, -1f, 1f);
        }

        /// <summary>Positive = steer right.</summary>
        public static float Steer()
        {
            float v = 0f;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v -= 1f;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                float x = g.leftStick.x.ReadValue();
                if (Mathf.Abs(x) > 0.15f) v += x;
            }
#else
            v = Input.GetAxisRaw("Horizontal");
#endif
            return Mathf.Clamp(v, -1f, 1f);
        }

        public static bool Drift()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && k.spaceKey.isPressed) ||
                   (g != null && (g.buttonEast.isPressed || g.rightShoulder.isPressed));
#else
            return Input.GetKey(KeyCode.Space);
#endif
        }

        public static bool Boost()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && k.leftShiftKey.isPressed) || (g != null && g.buttonSouth.isPressed);
#else
            return Input.GetKey(KeyCode.LeftShift);
#endif
        }

        public static bool RestartPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && k.rKey.wasPressedThisFrame) || (g != null && g.selectButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }

        public static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
