// VMM-style translucent keyboard with real key widths, optional arc and optional left/right split.
using System.Collections.Generic;
using UnityEngine;
using Warudo.Core.Attributes;
using Warudo.Plugins.Core.Events;

namespace VmmDevices
{
    [AssetType(Id = "dd70bc48-3c87-4788-a51e-9587b876f807", Title = "VMM キーボード", Category = VmmConst.Category)]
    public class VmmKeyboardAsset : VmmDeviceAssetBase
    {
        [DataInput(200)]
        [Section("キーボード")]
        [Label("打鍵位置をランダム化")]
        [Description("ONにすると、実際に押したキーではなくA〜Z・0〜9のどれかをランダムに叩きます(入力内容が配信に映らないようにするため)。")]
        public bool RandomizeKeys = false;

        [DataInput(201)]
        [Label("配列")]
        [Description("配列に無いキー(コンパクトでの Home やテンキーなど)は、近いキーを叩く動きで代用します。")]
        public VmmKeyboardLayoutType Layout = VmmKeyboardLayoutType.Compact;

        [DataInput(202)]
        [Label("左右分離")]
        [HiddenIf(nameof(IsGlove80))]
        public bool Split = false;

        [DataInput(203)]
        [Label("左右の間隔 (m)")]
        [HiddenIf(nameof(HideSplitOptions))]
        [FloatSlider(0f, 0.5f, 0.005f)]
        public float SplitGap = 0.12f;

        [DataInput(204)]
        [Label("左右の角度 (度)")]
        [Description("正の値で「ハの字」(左右それぞれの奥側が内向き、前腕の向きに揃う形)になります。")]
        [HiddenIf(nameof(HideSplitOptions))]
        [FloatSlider(-30f, 30f, 0.5f)]
        public float SplitAngle = 10f;

        [DataInput(209)]
        [Label("テント角 (度)")]
        [Description("Glove80 のみ。左右それぞれの内側を持ち上げます。")]
        [HiddenIf(nameof(HideGlove80Options))]
        [FloatSlider(0f, 45f, 0.5f)]
        public float TentAngle = 0f;

        [DataInput(210)]
        [Label("キーウェルの深さ (m)")]
        [Description("Glove80 のみ。ホームポジションの周りのキーがどれだけ持ち上がるか (お椀の深さ)。")]
        [HiddenIf(nameof(HideGlove80Options))]
        [FloatSlider(0f, 0.04f, 0.001f)]
        public float KeyWellDepth = 0.012f;

        [DataInput(205)]
        [Label("弧の半径 (m, 0 = まっすぐ)")]
        [Description("VMagicMirror のように手前側を中心に弧を描く配置にします。左右分離・Glove80 では使いません。")]
        [HiddenIf(nameof(HideArc))]
        [FloatSlider(0f, 2f, 0.01f)]
        public float ArcRadius = 0.45f;

        // ---- hand / arm tuning while typing on this keyboard (0 = default) ---------------------

        [DataInput(300)]
        [Section("打つときの手と腕 (0 が標準)")]
        [Label("手を置く奥行き (m, + で奥)")]
        [Description("手が届いていないときはプラスに。指先の向きに沿って手を前後に動かします。")]
        [FloatSlider(-0.1f, 0.1f, 0.001f)]
        public float HandForwardOffset = 0f;

        [DataInput(301)]
        [Label("キーボードからの手の高さ (m, - で近づける)")]
        [FloatSlider(-0.05f, 0.05f, 0.001f)]
        public float HandHeightOffset = 0f;

        [DataInput(302)]
        [Label("肘の高さ (- で肘を下げて前腕で高さを取る / + で肘を上げて上腕で取る)")]
        [Description("手の位置はそのままで、腕の形だけを変えます。上から覆いかぶさる感じがするときはマイナスに。")]
        [FloatSlider(-1f, 1f, 0.01f)]
        public float ElbowHeight = 0f;

        [DataInput(303)]
        [Label("肩の開き (- で脇を締める / + で脇を開く)")]
        [FloatSlider(-1f, 1f, 0.01f)]
        public float ShoulderOpen = 0f;

        // ---- typing stability ----------------------------------------------------------------

        [DataInput(310)]
        [Section("打鍵の安定度")]
        [Label("ホームポジションに留める強さ (0=VMM と同じ / 1=動かない)")]
        [Description("0 は VMagicMirror と同じで、打ったキーの位置まで手全体が移動します。1 にすると手はホームポジション (左手 ASDF / 右手 JKL;) から動きません。")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float HomeStability = 0.7f;

        [DataInput(311)]
        [Label("打鍵の上下の動き (倍, 1=VMM と同じ / 0=動かない)")]
        [Description("キーを押すたびに手が上下する量です。Hub の「打鍵後に手を浮かせる高さ」に掛け算されます。")]
        [FloatSlider(0f, 1.5f, 0.01f)]
        public float KeyBounce = 0.5f;

        /// <summary>Home-row keys per hand, used to find where the hand rests while typing.</summary>
        public static readonly string[] LeftHomeKeys = { "A", "S", "D", "F" };

        public static readonly string[] RightHomeKeys = { "J", "K", "L", "Semicolon" };

        protected bool IsGlove80() => Layout == VmmKeyboardLayoutType.Glove80;
        protected bool HideSplitOptions() => !Split && !IsGlove80();
        protected bool HideGlove80Options() => !IsGlove80();
        protected bool HideArc() => Split || IsGlove80();

        [DataInput(206)]
        [Label("キーの間隔 (m)")]
        [FloatSlider(0.012f, 0.03f, 0.0005f)]
        public float KeyPitch = 0.019f;

        [DataInput(207)]
        [Label("キーの大きさ (m)")]
        [FloatSlider(0.005f, 0.03f, 0.0005f)]
        public float KeySize = 0.017f;

        [DataInput(208)]
        [Label("キーの厚み (m)")]
        [FloatSlider(0.001f, 0.02f, 0.0005f)]
        public float KeyThickness = 0.004f;

        public sealed class KeyInfo
        {
            public string Name;
            public int Finger;
            public Transform Transform;
            public VmmGlowPart Part;
            public bool IsLeftHand => KeyboardLayout.IsLeftHandFinger(Finger);
        }

        private readonly Dictionary<string, KeyInfo> _keys = new Dictionary<string, KeyInfo>();
        private readonly Dictionary<Keystroke, string> _heldKeys = new Dictionary<Keystroke, string>();

        // Space row sits at the origin, rows extend forward (+Z); origin is the G|H boundary.
        protected override Vector3 DefaultLocalPosition => new Vector3(0f, 0.9f, 0.28f); // VMM refKeyboardPosition

        protected override int CurrentDataVersion => 2;

        protected override void MigrateFrom(int version)
        {
            // v1 used VMagicMirror's angle-per-index arc at a default scale of 0.7; v2 is real-size.
            if (version < 2 && Transform != null && Mathf.Abs(Transform.Scale.x - 0.7f) < 0.0001f)
            {
                Transform.Scale = Vector3.one;
                BroadcastDataInput(nameof(Transform));
            }
        }

        protected override int LayoutHash()
        {
            unchecked
            {
                var h = (int)Layout;
                h = h * 31 + (Split ? 1 : 0);
                h = h * 31 + SplitGap.GetHashCode();
                h = h * 31 + SplitAngle.GetHashCode();
                h = h * 31 + ArcRadius.GetHashCode();
                h = h * 31 + KeyPitch.GetHashCode();
                h = h * 31 + KeySize.GetHashCode();
                h = h * 31 + KeyThickness.GetHashCode();
                h = h * 31 + TentAngle.GetHashCode();
                h = h * 31 + KeyWellDepth.GetHashCode();
                return h;
            }
        }

        protected override void BuildModel(Transform root)
        {
            _keys.Clear();
            var p = KeyPitch;
            var homeZ = 2f * p;

            if (IsGlove80())
            {
                foreach (var def in KeyboardLayout.BuildGlove80(p, SplitGap, SplitAngle, TentAngle, KeyWellDepth))
                {
                    var mr = AddPart("Key " + def.Name, root, PrimitiveType.Cube, def.Position, def.Euler,
                        new Vector3(KeySize, KeyThickness, KeySize), 0, out var part);
                    if (def.Name.StartsWith("*")) continue; // display-only key
                    _keys[def.Name] = new KeyInfo { Name = def.Name, Finger = def.Finger, Transform = mr.transform, Part = part };
                }

                return;
            }

            var defs = KeyboardLayout.Build(Layout);

            if (Split)
            {
                // A split board has a space key on each half.
                var space = defs.Find(d => d.Name == "Space");
                if (space != null)
                {
                    space.Width = 2.75f;
                    space.X = KeyboardLayout.CenterX - 1.6f;
                    defs.Add(new KeyDef { Name = "*SpaceR", Row = 0, Width = 2.75f, X = KeyboardLayout.CenterX + 1.6f, Finger = KeyboardLayout.RightThumb });
                }
            }

            foreach (var def in defs)
            {
                var x = (def.X - KeyboardLayout.CenterX) * p;
                var z = (def.Row == 5 ? 5.5f : def.Row) * p;
                var pos = new Vector3(x, 0f, z);
                var yaw = 0f;

                if (Split)
                {
                    var left = KeyboardLayout.IsLeftHandFinger(def.Finger);
                    var side = left ? -1f : 1f;
                    var pivot = new Vector3(side * SplitGap * 0.5f, 0f, homeZ);
                    yaw = left ? SplitAngle : -SplitAngle;
                    pos = pivot + Quaternion.Euler(0f, yaw, 0f) * (new Vector3(x + side * SplitGap * 0.5f, 0f, z) - pivot);
                }
                else if (ArcRadius > 0.01f)
                {
                    var r = ArcRadius + z;
                    var angle = x / r;
                    pos = new Vector3(r * Mathf.Sin(angle), 0f, r * Mathf.Cos(angle) - ArcRadius);
                    yaw = angle * Mathf.Rad2Deg;
                }

                var width = Mathf.Max(0.002f, def.Width * p - (p - KeySize));
                var mr = AddPart("Key " + def.Name, root, PrimitiveType.Cube, pos, new Vector3(0f, yaw, 0f),
                    new Vector3(width, KeyThickness, KeySize), 0, out var part);
                if (def.Name.StartsWith("*")) continue; // display-only key

                _keys[def.Name] = new KeyInfo { Name = def.Name, Finger = def.Finger, Transform = mr.transform, Part = part };
            }
        }

        // ---- API for the hub ----------------------------------------------------------------

        /// <summary>Resolve a pressed physical key to the key to animate (fallback + randomisation). Null = ignore.</summary>
        public string ResolveKeyDown(Keystroke keystroke)
        {
            var name = KeyboardLayout.FromKeystroke(keystroke);
            if (!_keys.ContainsKey(name))
            {
                string found = null;
                foreach (var alt in KeyboardLayout.Alternatives(name))
                {
                    if (!_keys.ContainsKey(alt)) continue;
                    found = alt;
                    break;
                }

                if (found == null) return null;
                name = found;
            }

            if (RandomizeKeys)
            {
                name = KeyboardLayout.RandomKeyNames[Random.Range(0, KeyboardLayout.RandomKeyNames.Length)];
            }

            _heldKeys[keystroke] = name;
            return name;
        }

        /// <summary>Resolve a released physical key to the key that was animated on key down. Null = ignore.</summary>
        public string ResolveKeyUp(Keystroke keystroke)
        {
            if (_heldKeys.TryGetValue(keystroke, out var name))
            {
                _heldKeys.Remove(keystroke);
                return name;
            }

            return null;
        }

        public bool TryGetKey(string name, out KeyInfo key)
        {
            key = null;
            return name != null && _keys.TryGetValue(name, out key) && key.Transform != null;
        }

        /// <summary>World position of the key top surface, shifted by the finger offset (where the wrist line should be).</summary>
        public Vector3 GetFingerTarget(KeyInfo key)
        {
            var t = key.Transform;
            var s = WorldScale;
            return t.position
                   + t.up * (KeyThickness * 0.5f * s)
                   + t.right * (KeyboardLayout.FingerOffset(key.Finger) * (KeyPitch / 0.019f) * s);
        }

        /// <summary>Press feedback: glow and/or VMM "Text" effect (each can be switched off).</summary>
        public void Flash(KeyInfo key)
        {
            if (key == null) return;
            if (key.Part != null) key.Part.Glow = 1f;
            if (key.Transform != null)
            {
                var t = key.Transform;
                EmitTextEffect(t.position + t.up * (KeyThickness * 0.5f * WorldScale), t.up, KeyLabel(key.Name));
            }
        }

        public VmmKeyboardAsset()
        {
            TextEffectEnabled = true; // VMagicMirror's keyboard "Text" effect is on by default
        }

        private static string KeyLabel(string name)
        {
            if (name.Length == 1) return name;
            if (name.StartsWith("Number") && name.Length == 7) return name.Substring(6);
            switch (name)
            {
                case "Minus": return "-";
                case "EqualsKey": return "=";
                case "OpenBracket": return "[";
                case "CloseBracket": return "]";
                case "BackSlash": return "\\";
                case "Semicolon": return ";";
                case "Quote": return "'";
                case "Backquote": return "`";
                case "Comma": return ",";
                case "Period": return ".";
                case "Slash": return "/";
                case "Backspace": return "BS";
                case "Escape": return "Esc";
                case "Delete": return "Del";
                case "PageDown": return "PgDn";
                case "PageUp": return "PgUp";
                default: return name;
            }
        }

        public void ReleaseAllHeldKeys() => _heldKeys.Clear();
    }
}
