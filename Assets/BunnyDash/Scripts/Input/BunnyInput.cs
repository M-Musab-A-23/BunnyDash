using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace BunnyDash
{
    /// <summary>
    /// Keyboard, mouse and touch input for Bunny Dash. Call <see cref="Tick"/> once per frame, then read the flags.
    /// Works with both the classic Input Manager and the new Input System.
    /// Swipes (mouse drag or finger) map to lanes, jump and slide; a short tap is a jump.
    /// </summary>
    public static class BunnyInput
    {
        public static bool Left, Right, Jump, Slide, Tap;
        public static bool Pause, Confirm, Restart, Back, Mute, Fullscreen, Demo, Quit, Shop, Settings;

        static bool pointerWasDown, swiped;
        static int stickX, stickY;
        static Vector2 pointerStart;

        public static void Tick()
        {
            Left = Down(KeyCode.LeftArrow) || Down(KeyCode.A);
            Right = Down(KeyCode.RightArrow) || Down(KeyCode.D);
            Jump = Down(KeyCode.UpArrow) || Down(KeyCode.W) || Down(KeyCode.Space);
            Slide = Down(KeyCode.DownArrow) || Down(KeyCode.S) || Down(KeyCode.LeftShift);
            Pause = Down(KeyCode.Escape) || Down(KeyCode.P);
            Confirm = Down(KeyCode.Space) || Down(KeyCode.Return) || Down(KeyCode.KeypadEnter);
            Restart = Down(KeyCode.R);
            Back = Down(KeyCode.Escape);
            Mute = Down(KeyCode.M);
            Fullscreen = Down(KeyCode.F11) || Down(KeyCode.F);
            Demo = Down(KeyCode.F2);
            Quit = Down(KeyCode.Q);
            Shop = Down(KeyCode.C);
            Settings = Down(KeyCode.O);

            Gamepad();

            // swipe / tap
            Tap = false;
            bool down = PointerHeld();
            Vector2 pos = PointerPosition();
            if (down && !pointerWasDown) { pointerStart = pos; swiped = false; }
            if (down && !swiped)
            {
                Vector2 d = pos - pointerStart;
                if (d.magnitude > Screen.height * 0.06f)
                {
                    swiped = true;
                    if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) { if (d.x > 0) Right = true; else Left = true; }
                    else { if (d.y > 0) Jump = true; else Slide = true; }
                }
            }
            if (!down && pointerWasDown && !swiped) Tap = true;
            pointerWasDown = down;
        }

        /// <summary>Gamepad with the usual Xbox layout: stick to move, A jump, B slide / back, Y shop, Start pause.</summary>
        static void Gamepad()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            bool a = Input.GetKeyDown(KeyCode.JoystickButton0), b = Input.GetKeyDown(KeyCode.JoystickButton1);
            Jump |= a; Confirm |= a;
            Slide |= b; Back |= b;
            Shop |= Input.GetKeyDown(KeyCode.JoystickButton3);
            Pause |= Input.GetKeyDown(KeyCode.JoystickButton7);
            Restart |= Input.GetKeyDown(KeyCode.JoystickButton2);

            // the stick counts once each time it is pushed
            float ax = Input.GetAxisRaw("Horizontal"), ay = Input.GetAxisRaw("Vertical");
            int x = ax > 0.55f ? 1 : ax < -0.55f ? -1 : 0, y = ay > 0.55f ? 1 : ay < -0.55f ? -1 : 0;
            if (x != stickX) { Left |= x < 0; Right |= x > 0; stickX = x; }
            if (y != stickY) { Jump |= y > 0; Slide |= y < 0; stickY = y; }
#endif
        }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static bool Down(KeyCode code)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (code)
            {
                case KeyCode.LeftArrow: return kb.leftArrowKey.wasPressedThisFrame;
                case KeyCode.RightArrow: return kb.rightArrowKey.wasPressedThisFrame;
                case KeyCode.UpArrow: return kb.upArrowKey.wasPressedThisFrame;
                case KeyCode.DownArrow: return kb.downArrowKey.wasPressedThisFrame;
                case KeyCode.A: return kb.aKey.wasPressedThisFrame;
                case KeyCode.D: return kb.dKey.wasPressedThisFrame;
                case KeyCode.W: return kb.wKey.wasPressedThisFrame;
                case KeyCode.S: return kb.sKey.wasPressedThisFrame;
                case KeyCode.C: return kb.cKey.wasPressedThisFrame;
                case KeyCode.O: return kb.oKey.wasPressedThisFrame;
                case KeyCode.Space: return kb.spaceKey.wasPressedThisFrame;
                case KeyCode.LeftShift: return kb.leftShiftKey.wasPressedThisFrame;
                case KeyCode.Escape: return kb.escapeKey.wasPressedThisFrame;
                case KeyCode.P: return kb.pKey.wasPressedThisFrame;
                case KeyCode.Return: return kb.enterKey.wasPressedThisFrame;
                case KeyCode.KeypadEnter: return kb.numpadEnterKey.wasPressedThisFrame;
                case KeyCode.R: return kb.rKey.wasPressedThisFrame;
                case KeyCode.M: return kb.mKey.wasPressedThisFrame;
                case KeyCode.F: return kb.fKey.wasPressedThisFrame;
                case KeyCode.F11: return kb.f11Key.wasPressedThisFrame;
                case KeyCode.F2: return kb.f2Key.wasPressedThisFrame;
                case KeyCode.Q: return kb.qKey.wasPressedThisFrame;
            }
            return false;
        }

        static bool PointerHeld()
        {
            var t = Touchscreen.current;
            if (t != null && t.primaryTouch.press.isPressed) return true;
            var m = Mouse.current;
            return m != null && m.leftButton.isPressed;
        }

        static Vector2 PointerPosition()
        {
            var t = Touchscreen.current;
            if (t != null && t.primaryTouch.press.isPressed) return t.primaryTouch.position.ReadValue();
            var m = Mouse.current;
            return m != null ? m.position.ReadValue() : Vector2.zero;
        }
#else
        static bool Down(KeyCode code) { return Input.GetKeyDown(code); }
        static bool PointerHeld() { return Input.GetMouseButton(0); }
        static Vector2 PointerPosition() { return Input.mousePosition; }
#endif
    }
}
