using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BunnyDash
{
    /// <summary>
    /// Keyboard / mouse / touch input for Bunny Dash. Uses the new Input System when it is enabled in
    /// Player Settings, otherwise the classic Input Manager, so the game works with either setting.
    /// </summary>
    public static class BunnyInput
    {
#if ENABLE_INPUT_SYSTEM
        static bool Down(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
        static bool Held(Key k) { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }

        static bool PointerDown()
        {
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) return true;
            var t = Touchscreen.current;
            return t != null && t.primaryTouch.press.wasPressedThisFrame;
        }

        static bool PointerHeld()
        {
            var m = Mouse.current;
            if (m != null && m.leftButton.isPressed) return true;
            var t = Touchscreen.current;
            return t != null && t.primaryTouch.press.isPressed;
        }

        public static bool JumpPressed { get { return Down(Key.Space) || Down(Key.UpArrow) || Down(Key.W) || PointerDown(); } }
        public static bool JumpHeld { get { return Held(Key.Space) || Held(Key.UpArrow) || Held(Key.W) || PointerHeld(); } }
        public static bool DiveHeld { get { return Held(Key.DownArrow) || Held(Key.S); } }
        public static bool PausePressed { get { return Down(Key.P) || Down(Key.Escape); } }
        public static bool MutePressed { get { return Down(Key.M); } }
        public static bool QuitPressed { get { return Down(Key.Q); } }
        public static bool FullscreenPressed { get { return Down(Key.F11) || Down(Key.F); } }
        public static bool FpsPressed { get { return Down(Key.F3); } }
        public static bool DemoPressed { get { return Down(Key.F2); } }
        public static bool ConfirmPressed { get { return Down(Key.Space) || Down(Key.Enter) || Down(Key.NumpadEnter) || Down(Key.UpArrow) || Down(Key.W) || PointerDown(); } }
#else
        static bool PointerDown() { return Input.GetMouseButtonDown(0); }
        static bool PointerHeld() { return Input.GetMouseButton(0); }

        public static bool JumpPressed { get { return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || PointerDown(); } }
        public static bool JumpHeld { get { return Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) || PointerHeld(); } }
        public static bool DiveHeld { get { return Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S); } }
        public static bool PausePressed { get { return Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape); } }
        public static bool MutePressed { get { return Input.GetKeyDown(KeyCode.M); } }
        public static bool QuitPressed { get { return Input.GetKeyDown(KeyCode.Q); } }
        public static bool FullscreenPressed { get { return Input.GetKeyDown(KeyCode.F11) || Input.GetKeyDown(KeyCode.F); } }
        public static bool FpsPressed { get { return Input.GetKeyDown(KeyCode.F3); } }
        public static bool DemoPressed { get { return Input.GetKeyDown(KeyCode.F2); } }
        public static bool ConfirmPressed { get { return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || PointerDown(); } }
#endif
    }
}
