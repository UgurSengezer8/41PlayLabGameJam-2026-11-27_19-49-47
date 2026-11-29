using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DenekMenuKit
{
    public enum MenuKey { Enter, NumpadEnter, Space, Escape, Backspace, Tab, Q, E, W, A, S, D, UpArrow, DownArrow, LeftArrow, RightArrow }

    // Hem yeni Input System hem eski Input Manager ile çalışır (Player Settings > Active Input Handling ne olursa olsun).
    public static class MenuInput
    {
        static Vector2 lastMouse = new Vector2(float.NaN, float.NaN);
        static int movedFrame = -1; static bool movedValue;

        public static bool Down(MenuKey k)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (k)
            {
                case MenuKey.Enter: return kb.enterKey.wasPressedThisFrame;
                case MenuKey.NumpadEnter: return kb.numpadEnterKey.wasPressedThisFrame;
                case MenuKey.Space: return kb.spaceKey.wasPressedThisFrame;
                case MenuKey.Escape: return kb.escapeKey.wasPressedThisFrame;
                case MenuKey.Backspace: return kb.backspaceKey.wasPressedThisFrame;
                case MenuKey.Tab: return kb.tabKey.wasPressedThisFrame;
                case MenuKey.Q: return kb.qKey.wasPressedThisFrame;
                case MenuKey.E: return kb.eKey.wasPressedThisFrame;
                case MenuKey.W: return kb.wKey.wasPressedThisFrame;
                case MenuKey.A: return kb.aKey.wasPressedThisFrame;
                case MenuKey.S: return kb.sKey.wasPressedThisFrame;
                case MenuKey.D: return kb.dKey.wasPressedThisFrame;
                case MenuKey.UpArrow: return kb.upArrowKey.wasPressedThisFrame;
                case MenuKey.DownArrow: return kb.downArrowKey.wasPressedThisFrame;
                case MenuKey.LeftArrow: return kb.leftArrowKey.wasPressedThisFrame;
                case MenuKey.RightArrow: return kb.rightArrowKey.wasPressedThisFrame;
            }
            return false;
#else
            switch (k)
            {
                case MenuKey.Enter: return Input.GetKeyDown(KeyCode.Return);
                case MenuKey.NumpadEnter: return Input.GetKeyDown(KeyCode.KeypadEnter);
                case MenuKey.Space: return Input.GetKeyDown(KeyCode.Space);
                case MenuKey.Escape: return Input.GetKeyDown(KeyCode.Escape);
                case MenuKey.Backspace: return Input.GetKeyDown(KeyCode.Backspace);
                case MenuKey.Tab: return Input.GetKeyDown(KeyCode.Tab);
                case MenuKey.Q: return Input.GetKeyDown(KeyCode.Q);
                case MenuKey.E: return Input.GetKeyDown(KeyCode.E);
                case MenuKey.W: return Input.GetKeyDown(KeyCode.W);
                case MenuKey.A: return Input.GetKeyDown(KeyCode.A);
                case MenuKey.S: return Input.GetKeyDown(KeyCode.S);
                case MenuKey.D: return Input.GetKeyDown(KeyCode.D);
                case MenuKey.UpArrow: return Input.GetKeyDown(KeyCode.UpArrow);
                case MenuKey.DownArrow: return Input.GetKeyDown(KeyCode.DownArrow);
                case MenuKey.LeftArrow: return Input.GetKeyDown(KeyCode.LeftArrow);
                case MenuKey.RightArrow: return Input.GetKeyDown(KeyCode.RightArrow);
            }
            return false;
#endif
        }

        // ekran pikseli, sol alttan (Input.mousePosition gibi)
        public static Vector2 MousePosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current; return m != null ? m.position.ReadValue() : new Vector2(-9999, -9999);
#else
                return Input.mousePosition;
#endif
            }
        }

        public static bool MouseDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        // fare bu karede hareket etti mi (klavye seçimini fare üzerinde durduğu için ezmesin)
        public static bool MouseMoved
        {
            get
            {
                if (movedFrame == Time.frameCount) return movedValue;
                var p = MousePosition;
                movedValue = !float.IsNaN(lastMouse.x) && (p - lastMouse).sqrMagnitude > 0.01f;
                lastMouse = p; movedFrame = Time.frameCount;
                return movedValue;
            }
        }
    }
}
