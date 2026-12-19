// Key layout / finger mapping ported from VMagicMirror KeyboardProvider (MIT License).
using System.Collections.Generic;
using Warudo.Plugins.Core.Events;

namespace VmmDevices
{
    public static class KeyboardLayout
    {
        // Rows are counted from the near side (row 0 = Ctrl/Space row, row 5 = Esc/F-key row).
        // "_" entries are spacers: drawn as keys but never typed (same as VMM).
        public static readonly string[][] KeyCodeNames =
        {
            new[] { "LControlKey", "LWin", "LMenu", "_", "_", "_", "Space", "_", "_", "_", "_", "_", "_", "RMenu", "RControlKey", "Left", "Down", "Right", "NumPad0", "_", "Decimal", "_" },
            new[] { "LShiftKey", "_", "Z", "X", "C", "V", "B", "N", "M", "Oemcomma", "OemPeriod", "OemQuestion", "OemBackslash", "_", "RShiftKey", "_", "Up", "_", "NumPad1", "NumPad2", "NumPad3", "_" },
            new[] { "CapsLock", "_", "A", "S", "D", "F", "G", "H", "J", "K", "L", "Oemplus", "OemSemicolon", "OemCloseBrackets", "Enter", "_", "_", "_", "NumPad4", "NumPad5", "NumPad6", "_" },
            new[] { "Tab", "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "Oemtilde", "OemOpenBrackets", "_", "_", "Delete", "End", "PageDown", "NumPad7", "NumPad8", "NumPad9", "Add" },
            new[] { "_", "D1", "D2", "D3", "D4", "D5", "D6", "D7", "D8", "D9", "D0", "OemMinus", "OemQuotes", "OemPipe", "Back", "Insert", "Home", "PageUp", "NumLock", "Divide", "Multiply", "Subtract" },
            new[] { "Escape", "_", "_", "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "PrintScreen", "Scroll", "Pause" },
        };

        // Arc layout parameters (radius per row [m], angle offset/step per row [deg]).
        public static readonly float[] Radius = { 0.2f, 0.26f, 0.32f, 0.38f, 0.44f, 0.50f };
        public static readonly float[] AngleOffset = { 0.0f, 2.5f, 0.0f, 2.0f, 0.0f, 0.0f };
        public static readonly float[] AnglePerItem = { 5.0f, 5.0f, 4.0f, 4.0f, 3.0f, 3.0f };

        // Finger numbers: 0-4 = left thumb..little, 5-9 = right thumb..little.
        public const int LeftThumb = 0, LeftIndex = 1, LeftMiddle = 2, LeftRing = 3, LeftLittle = 4;
        public const int RightThumb = 5, RightIndex = 6, RightMiddle = 7, RightRing = 8, RightLittle = 9;

        private static readonly Dictionary<string, int> FingerMapper = new Dictionary<string, int>
        {
            ["LControlKey"] = 4, ["LWin"] = 4, ["LMenu"] = 4, ["Space"] = 0, ["RMenu"] = 9, ["RControlKey"] = 9,
            ["LShiftKey"] = 4, ["Z"] = 4, ["X"] = 3, ["C"] = 2, ["V"] = 1, ["B"] = 1, ["N"] = 6, ["M"] = 6,
            ["Oemcomma"] = 6, ["OemPeriod"] = 7, ["OemQuestion"] = 7, ["OemBackslash"] = 8, ["RShiftKey"] = 9,
            ["CapsLock"] = 4, ["A"] = 4, ["S"] = 3, ["D"] = 2, ["F"] = 1, ["G"] = 1, ["H"] = 6, ["J"] = 6,
            ["K"] = 7, ["L"] = 8, ["Oemplus"] = 8, ["OemSemicolon"] = 8, ["OemCloseBrackets"] = 8, ["Enter"] = 9,
            ["Tab"] = 4, ["Q"] = 4, ["W"] = 3, ["E"] = 2, ["R"] = 1, ["T"] = 1, ["Y"] = 6, ["U"] = 6, ["I"] = 6,
            ["O"] = 7, ["P"] = 8, ["Oemtilde"] = 8, ["OemOpenBrackets"] = 8,
            ["D1"] = 4, ["D2"] = 3, ["D3"] = 2, ["D4"] = 1, ["D5"] = 1, ["D6"] = 1, ["D7"] = 6, ["D8"] = 7,
            ["D9"] = 7, ["D0"] = 8, ["OemMinus"] = 8, ["OemQuotes"] = 8, ["OemPipe"] = 8, ["Back"] = 8,
            ["Escape"] = 4, ["F1"] = 3, ["F2"] = 3, ["F3"] = 2, ["F4"] = 2, ["F5"] = 1, ["F6"] = 1, ["F7"] = 6,
            ["F8"] = 6, ["F9"] = 7, ["F10"] = 7, ["F11"] = 8, ["F12"] = 8,
            ["PrintScreen"] = 7, ["Scroll"] = 7, ["Pause"] = 7,
            ["Left"] = 6, ["Down"] = 7, ["Right"] = 8, ["Up"] = 7,
            ["Delete"] = 6, ["End"] = 7, ["PageDown"] = 8, ["Insert"] = 6, ["Home"] = 7, ["PageUp"] = 8,
            ["NumPad0"] = 6, ["Decimal"] = 8, ["NumPad1"] = 6, ["NumPad2"] = 7, ["NumPad3"] = 8,
            ["NumPad4"] = 6, ["NumPad5"] = 7, ["NumPad6"] = 8, ["NumPad7"] = 6, ["NumPad8"] = 7, ["NumPad9"] = 8,
            ["NumLock"] = 6, ["Divide"] = 7, ["Multiply"] = 8, ["Subtract"] = 8, ["Add"] = 8,
        };

        /// <summary>VMM RandomKeyboardKeys: keys used when "randomize" is on (keeps arm motion moderate).</summary>
        public static readonly string[] RandomKeyNames =
        {
            "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M",
            "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z",
            "D1", "D2", "D3", "D4", "D5", "D6", "D7", "D8", "D9", "D0",
        };

        public static int GetFinger(string key) => FingerMapper.TryGetValue(key, out var f) ? f : LeftLittle;

        public static bool IsLeftHandFinger(int finger) => finger < 5;

        /// <summary>Horizontal offset (in keyboard-right units, metres) from the key centre to the wrist line, per finger.</summary>
        public static float FingerOffset(int finger)
        {
            const float unit = 0.015f;
            switch (finger)
            {
                case LeftThumb: return -2 * unit;
                case LeftIndex: return -2 * unit;
                case LeftMiddle: return 0f;
                case LeftRing: return 1 * unit;
                case LeftLittle: return 2 * unit;
                case RightThumb: return 2 * unit;
                case RightIndex: return 2 * unit;
                case RightMiddle: return 0f;
                case RightRing: return -1 * unit;
                case RightLittle: return -2 * unit;
                default: return 0f;
            }
        }

        /// <summary>Warudo Keystroke (SharpHook key code) -> VMM key name. Returns null when not mapped.</summary>
        public static string FromKeystroke(Keystroke k)
        {
            var name = k.ToString();
            if (name.Length == 1) return name; // A-Z
            if (name.StartsWith("Number") && name.Length == 7) return "D" + name.Substring(6); // Number1 -> D1
            if (name.StartsWith("NumPad") && name.Length == 7 && char.IsDigit(name[6])) return name; // NumPad0-9
            if (name.Length >= 2 && name[0] == 'F' && char.IsDigit(name[1]))
            {
                // F1..F24 -> F1..F12 (F13+ fall back to F12)
                if (int.TryParse(name.Substring(1), out var n)) return "F" + Mathf.Clamp(n, 1, 12);
            }

            switch (name)
            {
                case "Minus": return "OemMinus";
                case "EqualsKey": return "Oemplus";        // JP ';' position (VK_OEM_PLUS)
                case "Backspace": return "Back";
                case "Tab": return "Tab";
                case "CapsLock": return "CapsLock";
                case "OpenBracket": return "OemOpenBrackets";
                case "CloseBracket": return "OemCloseBrackets";
                case "BackSlash": return "OemPipe";
                case "Semicolon": return "OemSemicolon";
                case "Quote": return "OemQuotes";
                case "Backquote": return "Oemtilde";
                case "Enter": return "Enter";
                case "Comma": return "Oemcomma";
                case "Period": return "OemPeriod";
                case "Slash": return "OemQuestion";
                case "Space": return "Space";
                case "Printscreen": return "PrintScreen";
                case "ScrollLock": return "Scroll";
                case "Insert": return "Insert";
                case "Delete": return "Delete";
                case "Home": return "Home";
                case "End": return "End";
                case "PageUp": return "PageUp";
                case "PageDown": return "PageDown";
                case "Up": return "Up";
                case "Down": return "Down";
                case "Left": return "Left";
                case "Right": return "Right";
                case "Escape": return "Escape";
                case "NumLock": return "NumLock";
                case "NumPadDivide": return "Divide";
                case "NumPadMultiply": return "Multiply";
                case "NumPadSubtract": return "Subtract";
                case "NumPadAdd": return "Add";
                case "NumPadEnter": return "Add";
                case "NumPadEquals": return "Add";
                case "NumPadSeparator": return "Decimal";
                case "NumPadDelete": return "Decimal";
                case "NumPadClear": return "NumPad5";
                default: return null;
            }
        }

        private static class Mathf
        {
            public static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
        }
    }
}
