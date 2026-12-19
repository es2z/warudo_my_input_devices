// VMM-style translucent arc keyboard.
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
        [Label("スペーサーのキーも表示")]
        public bool ShowSpacerKeys = true;

        [DataInput(202)]
        [Label("キーの大きさ (m)")]
        [FloatSlider(0.005f, 0.03f, 0.001f)]
        public float KeySize = 0.016f;

        [DataInput(203)]
        [Label("キーの厚み (m)")]
        [FloatSlider(0.001f, 0.02f, 0.001f)]
        public float KeyThickness = 0.004f;

        public sealed class KeyInfo
        {
            public string Name;
            public int Row;
            public int Col;
            public int Finger;
            public Transform Transform;
            public VmmGlowPart Part;
            public bool IsLeftHand => KeyboardLayout.IsLeftHandFinger(Finger);
        }

        private readonly Dictionary<string, KeyInfo> _keys = new Dictionary<string, KeyInfo>();
        private readonly Dictionary<Keystroke, string> _heldKeys = new Dictionary<Keystroke, string>();

        // Row 0 (space) sits at the origin and the arc extends forward; scaled so F/J end up ~0.38 m in front.
        protected override Vector3 DefaultLocalPosition => new Vector3(0f, 0.95f, 0.30f);
        protected override float DefaultScale => 0.7f;

        protected override int LayoutHash()
        {
            unchecked
            {
                var h = ShowSpacerKeys ? 1 : 0;
                h = h * 31 + KeySize.GetHashCode();
                h = h * 31 + KeyThickness.GetHashCode();
                return h;
            }
        }

        protected override void BuildModel(Transform root)
        {
            _keys.Clear();
            var zOffset = -KeyboardLayout.Radius[0] * Vector3.forward;
            for (var i = 0; i < KeyboardLayout.KeyCodeNames.Length; i++)
            {
                var names = KeyboardLayout.KeyCodeNames[i];
                var angleAdjust = KeyboardLayout.AngleOffset[i] - names.Length * 0.5f * KeyboardLayout.AnglePerItem[i];
                for (var j = 0; j < names.Length; j++)
                {
                    var name = names[j];
                    var isSpacer = name == "_";
                    if (isSpacer && !ShowSpacerKeys) continue;

                    var angleDeg = j * KeyboardLayout.AnglePerItem[i] + angleAdjust;
                    var rad = angleDeg * Mathf.Deg2Rad;
                    var pos = KeyboardLayout.Radius[i] * new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) + zOffset;
                    var mr = AddPart("Key " + name, root, PrimitiveType.Cube, pos, new Vector3(0f, angleDeg, 0f),
                        new Vector3(KeySize, KeyThickness, KeySize), 0, out var part);
                    if (isSpacer) continue;

                    _keys[name] = new KeyInfo
                    {
                        Name = name,
                        Row = i,
                        Col = j,
                        Finger = KeyboardLayout.GetFinger(name),
                        Transform = mr.transform,
                        Part = part,
                    };
                }
            }
        }

        // ---- API for the hub ----------------------------------------------------------------

        /// <summary>Resolve a pressed physical key to the key to animate (applies randomisation). Null = ignore.</summary>
        public string ResolveKeyDown(Keystroke keystroke)
        {
            var name = KeyboardLayout.FromKeystroke(keystroke);
            if (name == null || !_keys.ContainsKey(name)) return null;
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
            var s = WorldScale;
            return key.Transform.position
                   + Up * (KeyThickness * 0.5f * s)
                   + Right * (KeyboardLayout.FingerOffset(key.Finger) * s);
        }

        public Vector3 GetKeyTop(KeyInfo key) => key.Transform.position + Up * (KeyThickness * 0.5f * WorldScale);

        public void Flash(KeyInfo key)
        {
            if (key?.Part != null) key.Part.Glow = 1f;
        }

        public void ReleaseAllHeldKeys() => _heldKeys.Clear();
    }
}
