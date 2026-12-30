using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DuskDrift
{
    /// <summary>
    /// Reads keyboard and gamepad directly. Works with the new Input System package (Unity 6 default)
    /// and falls back to the old Input Manager if that is what the project uses.
    /// Keyboard: WASD / arrows drive, Space drift, Left Shift boost, Q shield, E power-up, R restart, Esc pause, G garage.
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

        /// <summary>M toggles all sound on and off.</summary>
        public static bool MutePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return KeyDown(Key.M);
#else
            return Input.GetKeyDown(KeyCode.M);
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

        // ---------- Shield / power-ups ----------

        /// <summary>Q on keyboard, left bumper on a gamepad.</summary>
        public static bool ShieldPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && k.qKey.wasPressedThisFrame) || (g != null && g.leftShoulder.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Q);
#endif
        }

        /// <summary>E on keyboard, X / square on a gamepad.</summary>
        public static bool PowerUpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && k.eKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        // ---------- Air tricks (the same keys, but only while the car is flying) ----------

        /// <summary>Q on keyboard (flat spin), left bumper on a gamepad.</summary>
        public static bool TrickSpinPressed() => ShieldPressed();

        /// <summary>E on keyboard (barrel roll), X / square on a gamepad.</summary>
        public static bool TrickRollPressed() => PowerUpPressed();

        /// <summary>C on keyboard (side tilt), Y / triangle on a gamepad.</summary>
        public static bool TrickTiltPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && k.cKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.C);
#endif
        }

        // ---------- Mouse ----------

        public static bool MouseGas()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
#endif
        }

        public static bool MouseBrake()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
            return Input.GetMouseButton(1);
#endif
        }

        public static Vector2 MousePosition()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }

        // ---------- Level select ----------

        /// <summary>Keys 1, 2, 3 pick a level. Returns -1 when nothing was pressed.</summary>
        public static int LevelHotkey()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return -1;
            if (k.digit1Key.wasPressedThisFrame) return 0;
            if (k.digit2Key.wasPressedThisFrame) return 1;
            if (k.digit3Key.wasPressedThisFrame) return 2;
            return -1;
#else
            if (Input.GetKeyDown(KeyCode.Alpha1)) return 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return 1;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return 2;
            return -1;
#endif
        }

        /// <summary>Tab or d-pad right = next level, d-pad left = previous. 0 when nothing was pressed.</summary>
        public static int LevelCycle()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            if ((k != null && k.tabKey.wasPressedThisFrame) || (g != null && g.dpad.right.wasPressedThisFrame)) return 1;
            if (g != null && g.dpad.left.wasPressedThisFrame) return -1;
            return 0;
#else
            return Input.GetKeyDown(KeyCode.Tab) ? 1 : 0;
#endif
        }

        /// <summary>T flips the garage between level select (a race) and a time trial.</summary>
        public static bool ModeTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return KeyDown(Key.T);
#else
            return Input.GetKeyDown(KeyCode.T);
#endif
        }

        // ---------- Menus (garage) ----------

#if ENABLE_INPUT_SYSTEM
        static bool KeyDown(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
#endif

        /// <summary>-1 for left (A, left arrow, d-pad left), +1 for right, 0 for nothing. Edge-triggered.</summary>
        public static int MenuHorizontal()
        {
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            if (KeyDown(Key.A) || KeyDown(Key.LeftArrow) || (g != null && g.dpad.left.wasPressedThisFrame)) return -1;
            if (KeyDown(Key.D) || KeyDown(Key.RightArrow) || (g != null && g.dpad.right.wasPressedThisFrame)) return 1;
            return 0;
#else
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) return -1;
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) return 1;
            return 0;
#endif
        }

        /// <summary>-1 for up (W, up arrow), +1 for down (S, down arrow). Edge-triggered.</summary>
        public static int MenuVertical()
        {
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            if (KeyDown(Key.W) || KeyDown(Key.UpArrow) || (g != null && g.dpad.up.wasPressedThisFrame)) return -1;
            if (KeyDown(Key.S) || KeyDown(Key.DownArrow) || (g != null && g.dpad.down.wasPressedThisFrame)) return 1;
            return 0;
#else
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) return -1;
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) return 1;
            return 0;
#endif
        }

        /// <summary>Enter, keypad Enter or Space; A / cross on a gamepad.</summary>
        public static bool ConfirmPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            return KeyDown(Key.Enter) || KeyDown(Key.NumpadEnter) || KeyDown(Key.Space) || (g != null && g.buttonSouth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
#endif
        }

        /// <summary>Escape or Backspace; B / circle on a gamepad.</summary>
        public static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            return KeyDown(Key.Escape) || KeyDown(Key.Backspace) || (g != null && g.buttonEast.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
#endif
        }

        /// <summary>G opens the garage from a race; Y / triangle on a gamepad.</summary>
        public static bool GaragePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            return KeyDown(Key.G) || (g != null && g.buttonNorth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.G);
#endif
        }

        /// <summary>Q in the garage: previous model of the chosen class; left shoulder on a gamepad.</summary>
        public static bool ModelPrevPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            return KeyDown(Key.Q) || (g != null && g.leftShoulder.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Q);
#endif
        }

        /// <summary>E in the garage: next model of the chosen class; right shoulder on a gamepad.</summary>
        public static bool ModelNextPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            return KeyDown(Key.E) || (g != null && g.rightShoulder.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }
    }
}
