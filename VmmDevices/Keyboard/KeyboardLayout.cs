// Physical keyboard layouts (ANSI-style key widths) with finger assignment.
// Key names are Warudo Keystroke enum names, so a pressed key maps 1:1 to a key on the model.
// Display-only keys (modifiers etc. that Warudo does not report) use names prefixed with "*".
// Finger assignment follows touch typing / VMagicMirror KeyboardProvider (MIT License).
using System.Collections.Generic;
using UnityEngine;
using Warudo.Core.Attributes;
using Warudo.Plugins.Core.Events;

namespace VmmDevices
{
    public enum VmmKeyboardLayoutType
    {
        [Label("コンパクト (テンキー・ナビキーなし / 矢印あり)")] Compact,
        [Label("テンキーレス (ナビキーあり)")] Tenkeyless,
        [Label("フルサイズ (テンキーあり)")] Full,
        [Label("Glove80 (左右分離・キーウェル・親指クラスター)")] Glove80,
    }

    public sealed class KeyDef
    {
        public string Name;
        public int Row;        // 0 = space row (near) .. 5 = function row (far)
        public float X;        // key centre, in key units from the left edge of the main block
        public float Width;    // in key units
        public int Finger;     // 0-4 left thumb..little, 5-9 right thumb..little

        // Ergonomic layouts place every key explicitly (keyboard-local metres / degrees).
        public bool HasPose;
        public Vector3 Position;
        public Vector3 Euler;
    }

    public static class KeyboardLayout
    {
        /// <summary>The G|H boundary (in key units) - the keyboard origin, so both hands are centred.</summary>
        public const float CenterX = 6.75f;

        public const int LeftThumb = 0, LeftIndex = 1, LeftMiddle = 2, LeftRing = 3, LeftLittle = 4;
        public const int RightThumb = 5, RightIndex = 6, RightMiddle = 7, RightRing = 8, RightLittle = 9;

        /// <summary>VMM RandomKeyboardKeys: keys used when "randomize" is on (keeps arm motion moderate).</summary>
        public static readonly string[] RandomKeyNames =
        {
            "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M",
            "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z",
            "Number1", "Number2", "Number3", "Number4", "Number5", "Number6", "Number7", "Number8", "Number9", "Number0",
        };

        private static readonly Dictionary<string, int> Fingers = new Dictionary<string, int>
        {
            // left hand
            ["*LCtrl"] = 4, ["*LWin"] = 4, ["*LAlt"] = 0, ["*LShift"] = 4, ["CapsLock"] = 4, ["Tab"] = 4,
            ["Backquote"] = 4, ["Escape"] = 4, ["Number1"] = 4, ["Q"] = 4, ["A"] = 4, ["Z"] = 4,
            ["Number2"] = 3, ["W"] = 3, ["S"] = 3, ["X"] = 3, ["F1"] = 3, ["F2"] = 3,
            ["Number3"] = 2, ["E"] = 2, ["D"] = 2, ["C"] = 2, ["F3"] = 2, ["F4"] = 2,
            ["Number4"] = 1, ["Number5"] = 1, ["R"] = 1, ["T"] = 1, ["F"] = 1, ["G"] = 1, ["V"] = 1, ["B"] = 1,
            ["F5"] = 1, ["F6"] = 1,
            ["Space"] = 0,
            // right hand
            ["Number6"] = 6, ["Number7"] = 6, ["Y"] = 6, ["U"] = 6, ["H"] = 6, ["J"] = 6, ["N"] = 6, ["M"] = 6,
            ["F7"] = 6, ["F8"] = 6,
            ["Number8"] = 7, ["I"] = 7, ["K"] = 7, ["Comma"] = 7, ["F9"] = 7, ["F10"] = 7,
            ["Number9"] = 8, ["O"] = 8, ["L"] = 8, ["Period"] = 8, ["F11"] = 8,
            ["Number0"] = 9, ["Minus"] = 9, ["EqualsKey"] = 9, ["Backspace"] = 9, ["P"] = 9, ["OpenBracket"] = 9,
            ["CloseBracket"] = 9, ["BackSlash"] = 9, ["Semicolon"] = 9, ["Quote"] = 9, ["Enter"] = 9, ["Slash"] = 9,
            ["*RShift"] = 9, ["F12"] = 9, ["*RAlt"] = 5, ["*RCtrl"] = 9, ["*Fn"] = 9,
            // arrows / navigation / numpad (right hand)
            ["Left"] = 6, ["Down"] = 7, ["Up"] = 7, ["Right"] = 8,
            ["Printscreen"] = 6, ["ScrollLock"] = 7, ["*Pause"] = 8,
            ["Insert"] = 6, ["Home"] = 7, ["PageUp"] = 8, ["Delete"] = 6, ["End"] = 7, ["PageDown"] = 8,
            ["NumLock"] = 6, ["NumPadDivide"] = 7, ["NumPadMultiply"] = 8, ["NumPadSubtract"] = 9,
            ["NumPad7"] = 6, ["NumPad8"] = 7, ["NumPad9"] = 8, ["NumPadAdd"] = 9,
            ["NumPad4"] = 6, ["NumPad5"] = 7, ["NumPad6"] = 8,
            ["NumPad1"] = 6, ["NumPad2"] = 7, ["NumPad3"] = 8, ["NumPadEnter"] = 9,
            ["NumPad0"] = 5, ["NumPadDelete"] = 8,
        };

        public static bool IsLeftHandFinger(int finger) => finger < 5;

        public static List<KeyDef> Build(VmmKeyboardLayoutType layout)
        {
            var keys = new List<KeyDef>();
            var compact = layout == VmmKeyboardLayoutType.Compact;

            // ---- main block (15u wide) ----
            Row(keys, 5, 0f, ("Escape", 1f), (null, 1f), ("F1", 1f), ("F2", 1f), ("F3", 1f), ("F4", 1f), (null, 0.5f),
                ("F5", 1f), ("F6", 1f), ("F7", 1f), ("F8", 1f), (null, 0.5f), ("F9", 1f), ("F10", 1f), ("F11", 1f), ("F12", 1f));
            Row(keys, 4, 0f, ("Backquote", 1f), ("Number1", 1f), ("Number2", 1f), ("Number3", 1f), ("Number4", 1f), ("Number5", 1f),
                ("Number6", 1f), ("Number7", 1f), ("Number8", 1f), ("Number9", 1f), ("Number0", 1f), ("Minus", 1f), ("EqualsKey", 1f),
                ("Backspace", 2f));
            Row(keys, 3, 0f, ("Tab", 1.5f), ("Q", 1f), ("W", 1f), ("E", 1f), ("R", 1f), ("T", 1f), ("Y", 1f), ("U", 1f), ("I", 1f),
                ("O", 1f), ("P", 1f), ("OpenBracket", 1f), ("CloseBracket", 1f), ("BackSlash", 1.5f));
            Row(keys, 2, 0f, ("CapsLock", 1.75f), ("A", 1f), ("S", 1f), ("D", 1f), ("F", 1f), ("G", 1f), ("H", 1f), ("J", 1f), ("K", 1f),
                ("L", 1f), ("Semicolon", 1f), ("Quote", 1f), ("Enter", 2.25f));

            if (compact)
            {
                // 75%-style: right shift shortened, arrow cluster tucked into the bottom-right corner.
                Row(keys, 1, 0f, ("*LShift", 2.25f), ("Z", 1f), ("X", 1f), ("C", 1f), ("V", 1f), ("B", 1f), ("N", 1f), ("M", 1f),
                    ("Comma", 1f), ("Period", 1f), ("Slash", 1f), ("*RShift", 1f), ("Up", 1f)); // Up sits above Down
                Row(keys, 0, 0f, ("*LCtrl", 1.25f), ("*LWin", 1.25f), ("*LAlt", 1.25f), ("Space", 6.25f), ("*RAlt", 1f), ("*Fn", 1f),
                    ("*RCtrl", 1f), (null, 0.25f), ("Left", 1f), ("Down", 1f), ("Right", 1f));
            }
            else
            {
                Row(keys, 1, 0f, ("*LShift", 2.25f), ("Z", 1f), ("X", 1f), ("C", 1f), ("V", 1f), ("B", 1f), ("N", 1f), ("M", 1f),
                    ("Comma", 1f), ("Period", 1f), ("Slash", 1f), ("*RShift", 2.75f));
                Row(keys, 0, 0f, ("*LCtrl", 1.25f), ("*LWin", 1.25f), ("*LAlt", 1.25f), ("Space", 6.25f), ("*RAlt", 1.25f), ("*Fn", 1.25f),
                    ("*RCtrl", 1.25f));

                // navigation cluster
                const float nav = 15.25f;
                Row(keys, 5, nav, ("Printscreen", 1f), ("ScrollLock", 1f), ("*Pause", 1f));
                Row(keys, 4, nav, ("Insert", 1f), ("Home", 1f), ("PageUp", 1f));
                Row(keys, 3, nav, ("Delete", 1f), ("End", 1f), ("PageDown", 1f));
                Row(keys, 1, nav, (null, 1f), ("Up", 1f));
                Row(keys, 0, nav, ("Left", 1f), ("Down", 1f), ("Right", 1f));
            }

            if (layout == VmmKeyboardLayoutType.Full)
            {
                const float pad = 18.5f;
                Row(keys, 4, pad, ("NumLock", 1f), ("NumPadDivide", 1f), ("NumPadMultiply", 1f), ("NumPadSubtract", 1f));
                Row(keys, 3, pad, ("NumPad7", 1f), ("NumPad8", 1f), ("NumPad9", 1f), ("NumPadAdd", 1f));
                Row(keys, 2, pad, ("NumPad4", 1f), ("NumPad5", 1f), ("NumPad6", 1f));
                Row(keys, 1, pad, ("NumPad1", 1f), ("NumPad2", 1f), ("NumPad3", 1f), ("NumPadEnter", 1f));
                Row(keys, 0, pad, ("NumPad0", 2f), ("NumPadDelete", 1f));
            }

            foreach (var k in keys)
            {
                k.Finger = Fingers.TryGetValue(k.Name, out var f) ? f : k.X < CenterX ? LeftLittle : RightLittle;
            }

            return keys;
        }

        private static void Row(List<KeyDef> keys, int row, float startX, params (string name, float width)[] items)
        {
            var x = startX;
            foreach (var (name, width) in items)
            {
                if (name != null) keys.Add(new KeyDef { Name = name, Row = row, X = x + width * 0.5f, Width = width });
                x += width;
            }
        }

        private static readonly string[] None = new string[0];

        /// <summary>
        /// When the pressed key does not exist on the chosen layout, animate a nearby key instead
        /// (so the hand still moves, e.g. numpad digits -> number row on a compact keyboard).
        /// Returns candidates in priority order; the first one that exists on the layout is used.
        /// </summary>
        public static string[] Alternatives(string name)
        {
            switch (name)
            {
                case "Insert": return new[] { "Backspace", "Delete" };
                case "Home": return new[] { "Backspace" };
                case "PageUp": return new[] { "Backspace", "PageDown" };
                case "Delete": return new[] { "BackSlash", "Backspace" };
                case "End": return new[] { "BackSlash", "Home" };
                case "PageDown": return new[] { "BackSlash" };
                case "Printscreen":
                case "ScrollLock":
                    return new[] { "F12", "F10" };
                case "F11":
                case "F12":
                    return new[] { "F10" };
                case "CapsLock": return new[] { "Escape" };
                case "EqualsKey": return new[] { "Minus" };
                case "NumPadDivide": return new[] { "Slash" };
                case "NumPadMultiply": return new[] { "Number8" };
                case "NumPadSubtract": return new[] { "Minus" };
                case "NumPadAdd":
                case "NumPadEquals":
                    return new[] { "EqualsKey", "Minus" };
                case "NumPadEnter": return new[] { "Enter" };
                case "NumPadDelete":
                case "NumPadSeparator":
                    return new[] { "Period" };
                case "NumPadClear": return new[] { "Number5" };
                default:
                    if (name.StartsWith("NumPad") && name.Length == 7 && char.IsDigit(name[6])) return new[] { "Number" + name[6] };
                    if (name.Length >= 3 && name[0] == 'F' && char.IsDigit(name[1])) return new[] { "F12", "F10" }; // F13-F24
                    return None;
            }
        }

        // ---- Glove80 (MoErgo) ----------------------------------------------------------------
        // Factory QWERTY layer. Rows far (0 = function row) -> near (5 = bottom row);
        // columns outer (0, little finger) -> inner (5, index finger). null = no key.

        private static readonly string[][] Glove80Left =
        {
            new[] { "F1", "F2", "F3", "F4", "F5", null },
            new[] { "EqualsKey", "Number1", "Number2", "Number3", "Number4", "Number5" },
            new[] { "Tab", "Q", "W", "E", "R", "T" },
            new[] { "Escape", "A", "S", "D", "F", "G" },
            new[] { "*LShift", "Z", "X", "C", "V", "B" },
            new[] { "*LMagic", "Backquote", "Home", "Left", "Right", null },
        };

        private static readonly string[][] Glove80Right =
        {
            new[] { "F10", "F9", "F8", "F7", "F6", null },
            new[] { "Minus", "Number0", "Number9", "Number8", "Number7", "Number6" },
            new[] { "BackSlash", "P", "O", "I", "U", "Y" },
            new[] { "Quote", "Semicolon", "L", "K", "J", "H" },
            new[] { "*RShift", "Slash", "Period", "Comma", "M", "N" },
            new[] { "PageDown", "CloseBracket", "OpenBracket", "Down", "Up", null },
        };

        // Thumb clusters, inner -> outer.
        private static readonly string[] Glove80LeftThumbUpper = { "*LLower", "*LCtrl", "*LShiftT" };
        private static readonly string[] Glove80LeftThumbLower = { "Backspace", "Delete", "*LAlt" };
        private static readonly string[] Glove80RightThumbUpper = { "*RUpper", "*RCtrl", "*RShiftT" };
        private static readonly string[] Glove80RightThumbLower = { "Space", "Enter", "*RAlt" };

        // Column stagger in key units (outer -> inner): middle finger column sits furthest forward.
        private static readonly float[] Glove80Stagger = { -0.25f, -0.2f, 0.1f, 0.3f, 0.1f, 0.05f };

        /// <param name="pitch">key pitch (m)</param>
        /// <param name="gap">distance between the halves' inner edges (m)</param>
        /// <param name="splay">yaw of each half (deg, + = far ends toward the centre)</param>
        /// <param name="tent">tenting (deg, + = inner edges raised)</param>
        /// <param name="wellDepth">key-well depth (m): how much the outer keys rise around the home position</param>
        public static List<KeyDef> BuildGlove80(float pitch, float gap, float splay, float tent, float wellDepth)
        {
            var keys = new List<KeyDef>();
            BuildGlove80Half(keys, true, pitch, gap, splay, tent, wellDepth);
            BuildGlove80Half(keys, false, pitch, gap, splay, tent, wellDepth);
            return keys;
        }

        private static void BuildGlove80Half(List<KeyDef> keys, bool left, float p, float gap, float splay, float tent, float well)
        {
            var rows = left ? Glove80Left : Glove80Right;
            var pivot = new Vector3((left ? -1f : 1f) * gap * 0.5f, 0f, 2f * p); // inner edge, home row
            var tentRot = Quaternion.AngleAxis(left ? tent : -tent, Vector3.forward);
            var yawRot = Quaternion.Euler(0f, left ? splay : -splay, 0f);

            for (var r = 0; r < rows.Length; r++)
            {
                for (var c = 0; c < rows[r].Length; c++)
                {
                    var name = rows[r][c];
                    if (name == null) continue;
                    var z = (5 - r) + (r == 0 ? 0.25f : 0f) + Glove80Stagger[c];
                    AddGlove80Key(keys, name, left, c, z, Glove80ColumnFinger(left, c), true, Vector3.zero, p, gap, well, pivot, tentRot, yawRot);
                }
            }

            // Thumb cluster: an arc below and inside the index-finger columns, sloping down toward the outside.
            var thumbFinger = left ? LeftThumb : RightThumb;
            var thumbYaw = left ? -16f : 16f;
            var thumbRoll = left ? 12f : -12f;
            var upper = left ? Glove80LeftThumbUpper : Glove80RightThumbUpper;
            var lower = left ? Glove80LeftThumbLower : Glove80RightThumbLower;
            for (var i = 0; i < 3; i++)
            {
                var euler = new Vector3(0f, thumbYaw, thumbRoll);
                AddGlove80Key(keys, upper[i], left, 6.3f - i * 1.05f, -1.1f - i * 0.3f, thumbFinger, false, euler, p, gap, well, pivot, tentRot, yawRot);
                AddGlove80Key(keys, lower[i], left, 6.1f - i * 1.05f, -2.15f - i * 0.3f, thumbFinger, false, euler, p, gap, well, pivot, tentRot, yawRot);
            }
        }

        private static int Glove80ColumnFinger(bool left, int column)
        {
            int finger;
            switch (column)
            {
                case 0:
                case 1: finger = LeftLittle; break;
                case 2: finger = LeftRing; break;
                case 3: finger = LeftMiddle; break;
                default: finger = LeftIndex; break;
            }

            return left ? finger : finger + 5;
        }

        /// <param name="u">column coordinate in key units, outer (0) -> inner (5)</param>
        /// <param name="zUnits">row coordinate in key units, near (bottom row = 0) -> far</param>
        private static void AddGlove80Key(List<KeyDef> keys, string name, bool left, float u, float zUnits, int finger, bool inWell,
            Vector3 extraEuler, float p, float gap, float well, Vector3 pivot, Quaternion tentRot, Quaternion yawRot)
        {
            var side = left ? -1f : 1f;
            var x = side * ((5.5f - u) * p + gap * 0.5f);
            var z = zUnits * p;
            var y = 0f;
            var rot = Quaternion.Euler(extraEuler);
            if (inWell)
            {
                // Concave bowl centred on the middle-finger column / home row.
                var du = (u - 3f) / 2.5f;
                var dz = (zUnits - 2f) / 2.5f;
                y = well * (du * du + 0.8f * dz * dz);
                var dydx = well * 2f * du / 2.5f / p * (left ? 1f : -1f); // u grows toward the centre on both halves
                var dydz = well * 0.8f * 2f * dz / 2.5f / p;
                rot = Quaternion.FromToRotation(Vector3.up, new Vector3(-dydx, 1f, -dydz).normalized) * rot;
            }
            else
            {
                y = well * 0.4f;
            }

            var pos = new Vector3(x, y, z);
            pos = pivot + tentRot * (pos - pivot);
            rot = tentRot * rot;
            pos = pivot + yawRot * (pos - pivot);
            rot = yawRot * rot;
            keys.Add(new KeyDef { Name = name, Finger = finger, Width = 1f, HasPose = true, Position = pos, Euler = rot.eulerAngles });
        }

        /// <summary>Horizontal offset (in key-row direction, metres at 19 mm pitch) from the key centre to the wrist line, per finger.</summary>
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

        public static string FromKeystroke(Keystroke k) => k.ToString();
    }
}
