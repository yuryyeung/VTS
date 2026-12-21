using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace StarlightLab.VTS
{
    public static class VTSInput
    {
        public static bool GetKeyDown(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return QueryNewInput(key, InputQueryMode.Down);
#elif ENABLE_LEGACY_INPUT_MANAGER && !ENABLE_INPUT_SYSTEM
            return UnityEngine.Input.GetKeyDown(key);
#elif ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(key) || QueryNewInput(key, InputQueryMode.Down);
#else
            return false;
#endif
        }

        public static bool GetKey(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return QueryNewInput(key, InputQueryMode.Held);
#elif ENABLE_LEGACY_INPUT_MANAGER && !ENABLE_INPUT_SYSTEM
            return UnityEngine.Input.GetKey(key);
#elif ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKey(key) || QueryNewInput(key, InputQueryMode.Held);
#else
            return false;
#endif
        }

        public static bool GetKeyUp(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return QueryNewInput(key, InputQueryMode.Up);
#elif ENABLE_LEGACY_INPUT_MANAGER && !ENABLE_INPUT_SYSTEM
            return UnityEngine.Input.GetKeyUp(key);
#elif ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyUp(key) || QueryNewInput(key, InputQueryMode.Up);
#else
            return false;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static bool GetKeyNew(KeyCode key, bool isUp)
        {
            if (key == KeyCode.Mouse0 || key == KeyCode.Mouse1 || key == KeyCode.Mouse2)
            {
                var mouse = Mouse.current;
                if (mouse == null) return false;
                ButtonControl btn = key switch
                {
                    KeyCode.Mouse0 => mouse.leftButton,
                    KeyCode.Mouse1 => mouse.rightButton,
                    _ => mouse.middleButton
                };
                return isUp ? btn.wasReleasedThisFrame : btn.isPressed;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null) return false;

            if (!TryMapKeyCodeToKey(key, out Key mappedKey)) return false;
            var control = keyboard[mappedKey];
            if (control == null) return false;

            return isUp ? control.wasReleasedThisFrame : control.isPressed;
        }

        private static readonly Dictionary<KeyCode, Key> _keyMap = new()
        {
            { KeyCode.Escape, Key.Escape },
            { KeyCode.Space, Key.Space },
            { KeyCode.Return, Key.Enter },
            { KeyCode.KeypadEnter, Key.NumpadEnter },
            { KeyCode.Tab, Key.Tab },
            { KeyCode.Backspace, Key.Backspace },
            { KeyCode.Delete, Key.Delete },
            { KeyCode.Insert, Key.Insert },
            { KeyCode.Home, Key.Home },
            { KeyCode.End, Key.End },
            { KeyCode.PageUp, Key.PageUp },
            { KeyCode.PageDown, Key.PageDown },
            { KeyCode.CapsLock, Key.CapsLock },
            { KeyCode.Numlock, Key.NumLock },
            { KeyCode.ScrollLock, Key.ScrollLock },
            { KeyCode.Print, Key.PrintScreen },
            { KeyCode.Pause, Key.Pause },

            { KeyCode.UpArrow, Key.UpArrow },
            { KeyCode.DownArrow, Key.DownArrow },
            { KeyCode.LeftArrow, Key.LeftArrow },
            { KeyCode.RightArrow, Key.RightArrow },

            { KeyCode.LeftShift, Key.LeftShift },
            { KeyCode.RightShift, Key.RightShift },
            { KeyCode.LeftControl, Key.LeftCtrl },
            { KeyCode.RightControl, Key.RightCtrl },
            { KeyCode.LeftAlt, Key.LeftAlt },
            { KeyCode.RightAlt, Key.RightAlt },

            { KeyCode.KeypadPlus, Key.NumpadPlus },
            { KeyCode.KeypadMinus, Key.NumpadMinus },
            { KeyCode.KeypadMultiply, Key.NumpadMultiply },
            { KeyCode.KeypadDivide, Key.NumpadDivide },
            { KeyCode.KeypadPeriod, Key.NumpadPeriod },

            { KeyCode.BackQuote, Key.Backquote },
            { KeyCode.Minus, Key.Minus },
            { KeyCode.Equals, Key.Equals },
            { KeyCode.LeftBracket, Key.LeftBracket },
            { KeyCode.RightBracket, Key.RightBracket },
            { KeyCode.Backslash, Key.Backslash },
            { KeyCode.Semicolon, Key.Semicolon },
            { KeyCode.Quote, Key.Quote },
            { KeyCode.Comma, Key.Comma },
            { KeyCode.Period, Key.Period },
            { KeyCode.Slash, Key.Slash }
        };

        private static bool TryMapKeyCodeToKey(KeyCode keyCode, out Key result)
        {
            if (_keyMap.TryGetValue(keyCode, out result)) return true;

            // A - Z
            if (keyCode >= KeyCode.A && keyCode <= KeyCode.Z)
            {
                result = Key.A + (keyCode - KeyCode.A);
                return true;
            }

            // Alpha0 - Alpha9
            if (keyCode >= KeyCode.Alpha0 && keyCode <= KeyCode.Alpha9)
            {
                result = keyCode == KeyCode.Alpha0
                    ? Key.Digit0
                    : Key.Digit1 + (keyCode - KeyCode.Alpha1);
                return true;
            }

            // Keypad0 - Keypad9
            if (keyCode >= KeyCode.Keypad0 && keyCode <= KeyCode.Keypad9)
            {
                result = Key.Numpad0 + (keyCode - KeyCode.Keypad0);
                return true;
            }

            // F1 - F12
            if (keyCode >= KeyCode.F1 && keyCode <= KeyCode.F12)
            {
                result = Key.F1 + (keyCode - KeyCode.F1);
                return true;
            }

            result = Key.None;
            return false;
        }
#endif
    }
}