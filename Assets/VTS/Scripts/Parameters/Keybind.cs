using UnityEngine;
using System.Collections.Generic;

namespace StarlightLab.VTS
{
    public record Keybind
    {
        public KeyCode key;
        public string act;
        public float value;

        public Keybind(string[] parts)
        {
            var keyText = MapCustomKeyName(parts[1].Replace("\"", ""));
            key = (KeyCode)System.Enum.Parse(typeof(KeyCode), keyText, true);
            act = parts[2].Replace("\"", "");
        }

        public static string MapCustomKeyName(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            string cleaned = input.Replace("\"", "").Trim().ToLowerInvariant();

            if (cleaned == "backspace" || cleaned == "bs")
            {
                return "Backspace";
            }

            if (_keyMap.TryGetValue(cleaned, out string keyCodeName))
            {
                return keyCodeName;
            }

            return cleaned;
        }

        public string ToConfigLine()
        {
            string revertedKey = RevertKeyCode(key);
            string escapedAct = EscapeForConfig(act);
            return $"bind \"{revertedKey}\" \"{escapedAct}\"";
        }

        public static string EscapeForConfig(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            return raw.Replace("\"", "\\\"");
        }

        public static string RevertKeyCode(KeyCode keyCode)
        {
            if (keyCode >= KeyCode.Alpha0 && keyCode <= KeyCode.Alpha9)
            {
                return ((int)(keyCode - KeyCode.Alpha0)).ToString();
            }

            if (keyCode >= KeyCode.Keypad0 && keyCode <= KeyCode.Keypad9)
            {
                return "kp" + ((int)(keyCode - KeyCode.Keypad0));
            }

            if (_revertMap.TryGetValue(keyCode, out string customName))
            {
                return customName;
            }

            return keyCode.ToString().ToLowerInvariant();
        }

        private static readonly Dictionary<KeyCode, string> _revertMap = new()
        {
            { KeyCode.Escape, "esc" },
            { KeyCode.Space, "space" },
            { KeyCode.Return, "enter" },
            { KeyCode.KeypadEnter, "kp_enter" },
            { KeyCode.Tab, "tab" },
            { KeyCode.Backspace, "backspace" },
            { KeyCode.Delete, "del" },
            { KeyCode.Insert, "ins" },
            { KeyCode.Home, "home" },
            { KeyCode.End, "end" },
            { KeyCode.PageUp, "pgup" },
            { KeyCode.PageDown, "pgdn" },
            { KeyCode.CapsLock, "capslock" },
            { KeyCode.Numlock, "numlock" },
            { KeyCode.ScrollLock, "scrolllock" },
            { KeyCode.Print, "print" },
            { KeyCode.Pause, "pause" },

            { KeyCode.UpArrow, "up" },
            { KeyCode.DownArrow, "down" },
            { KeyCode.LeftArrow, "left" },
            { KeyCode.RightArrow, "right" },

            { KeyCode.LeftShift, "shift" },
            { KeyCode.RightShift, "rshift" },
            { KeyCode.LeftControl, "ctrl" },
            { KeyCode.RightControl, "rctrl" },
            { KeyCode.LeftAlt, "alt" },
            { KeyCode.RightAlt, "ralt" },

            { KeyCode.KeypadPlus, "kp_plus" },
            { KeyCode.KeypadMinus, "kp_minus" },
            { KeyCode.KeypadMultiply, "kp_multiply" },
            { KeyCode.KeypadDivide, "kp_divide" },
            { KeyCode.KeypadPeriod, "kp_period" },

            { KeyCode.BackQuote, "`" },
            { KeyCode.Minus, "-" },
            { KeyCode.Equals, "=" },
            { KeyCode.LeftBracket, "[" },
            { KeyCode.RightBracket, "]" },
            { KeyCode.Backslash, "\\" },
            { KeyCode.Semicolon, ";" },
            { KeyCode.Quote, "'" },
            { KeyCode.Comma, "," },
            { KeyCode.Period, "." },
            { KeyCode.Slash, "/" },

            { KeyCode.Mouse0, "mouse1" },
            { KeyCode.Mouse1, "mouse2" },
            { KeyCode.Mouse2, "mouse3" }
        };

        private static readonly Dictionary<string, string> _keyMap = new()
        {
            { "esc", "Escape" },
            { "escape", "Escape" },
            { "space", "Space" },
            { "enter", "Return" },
            { "return", "Return" },
            { "tab", "Tab" },
            { "backspace", "BackQuote" },
            { "delete", "Delete" },
            { "del", "Delete" },
            { "insert", "Insert" },
            { "ins", "Insert" },
            { "home", "Home" },
            { "end", "End" },
            { "pageup", "PageUp" },
            { "pgup", "PageUp" },
            { "pagedown", "PageDown" },
            { "pgdn", "PageDown" },
            { "capslock", "CapsLock" },
            { "numlock", "Numlock" },
            { "scrolllock", "ScrollLock" },
            { "print", "Print" },
            { "pause", "Pause" },

            { "up", "UpArrow" },
            { "uparrow", "UpArrow" },
            { "down", "DownArrow" },
            { "downarrow", "DownArrow" },
            { "left", "LeftArrow" },
            { "leftarrow", "LeftArrow" },
            { "right", "RightArrow" },
            { "rightarrow", "RightArrow" },

            { "shift", "LeftShift" },
            { "lshift", "LeftShift" },
            { "leftshift", "LeftShift" },
            { "rshift", "RightShift" },
            { "rightshift", "RightShift" },
            { "ctrl", "LeftControl" },
            { "control", "LeftControl" },
            { "lctrl", "LeftControl" },
            { "leftctrl", "LeftControl" },
            { "leftcontrol", "LeftControl" },
            { "rctrl", "RightControl" },
            { "rightctrl", "RightControl" },
            { "rightcontrol", "RightControl" },
            { "alt", "LeftAlt" },
            { "lalt", "LeftAlt" },
            { "leftalt", "LeftAlt" },
            { "ralt", "RightAlt" },
            { "rightalt", "RightAlt" },

            { "f1", "F1" },
            { "f2", "F2" },
            { "f3", "F3" },
            { "f4", "F4" },
            { "f5", "F5" },
            { "f6", "F6" },
            { "f7", "F7" },
            { "f8", "F8" },
            { "f9", "F9" },
            { "f10", "F10" },
            { "f11", "F11" },
            { "f12", "F12" },

            { "0", "Alpha0" },
            { "1", "Alpha1" },
            { "2", "Alpha2" },
            { "3", "Alpha3" },
            { "4", "Alpha4" },
            { "5", "Alpha5" },
            { "6", "Alpha6" },
            { "7", "Alpha7" },
            { "8", "Alpha8" },
            { "9", "Alpha9" },

            { "kp0", "Keypad0" },
            { "keypad0", "Keypad0" },
            { "kp1", "Keypad1" },
            { "keypad1", "Keypad1" },
            { "kp2", "Keypad2" },
            { "keypad2", "Keypad2" },
            { "kp3", "Keypad3" },
            { "keypad3", "Keypad3" },
            { "kp4", "Keypad4" },
            { "keypad4", "Keypad4" },
            { "kp5", "Keypad5" },
            { "keypad5", "Keypad5" },
            { "kp6", "Keypad6" },
            { "keypad6", "Keypad6" },
            { "kp7", "Keypad7" },
            { "keypad7", "Keypad7" },
            { "kp8", "Keypad8" },
            { "keypad8", "Keypad8" },
            { "kp9", "Keypad9" },
            { "keypad9", "Keypad9" },
            { "kp_enter", "KeypadEnter" },
            { "keypadenter", "KeypadEnter" },
            { "kp_plus", "KeypadPlus" },
            { "keypadplus", "KeypadPlus" },
            { "kp_minus", "KeypadMinus" },
            { "keypadminus", "KeypadMinus" },
            { "kp_multiply", "KeypadMultiply" },
            { "keypadmultiply", "KeypadMultiply" },
            { "kp_divide", "KeypadDivide" },
            { "keypaddivide", "KeypadDivide" },
            { "kp_period", "KeypadPeriod" },
            { "keypadperiod", "KeypadPeriod" },

            { "`", "BackQuote" },
            { "~", "BackQuote" },
            { "backquote", "BackQuote" },
            { "tilde", "BackQuote" },
            { "-", "Minus" },
            { "minus", "Minus" },
            { "=", "Equals" },
            { "equals", "Equals" },
            { "[", "LeftBracket" },
            { "leftbracket", "LeftBracket" },
            { "]", "RightBracket" },
            { "rightbracket", "RightBracket" },
            { "\\", "Backslash" },
            { "backslash", "Backslash" },
            { ";", "Semicolon" },
            { "semicolon", "Semicolon" },
            { "'", "Quote" },
            { "quote", "Quote" },
            { ",", "Comma" },
            { "comma", "Comma" },
            { ".", "Period" },
            { "period", "Period" },
            { "/", "Slash" },
            { "slash", "Slash" },

            { "mouse1", "Mouse0" },
            { "mouse2", "Mouse1" },
            { "mouse3", "Mouse2" },
            { "mwheelup", "None" },
            { "mwheeldown", "None" }
        };
    }
}