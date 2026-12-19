// VMM-style floating gamepad. The pad stays where it floats; hands reach for its grips (per user's choice).
// Looks (switchable):
//   - VMM model (new): VMagicMirror's gamepad model by Negyek (CC BY 4.0), split into per-part meshes
//   - Simple (old): primitives
//   - Prop: any Warudo prop (e.g. a workshop controller) follows this asset
using UnityEngine;
using UnityEngine.InputSystem;
using Warudo.Core.Attributes;
using Warudo.Plugins.Core.Assets.Prop;

namespace VmmDevices
{
    public enum VmmPadButton
    {
        [Label("× (A)")] Cross,
        [Label("○ (B)")] Circle,
        [Label("□ (X)")] Square,
        [Label("△ (Y)")] Triangle,
        [Label("L1")] L1,
        [Label("R1")] R1,
        [Label("L2")] L2,
        [Label("R2")] R2,
        [Label("Share / Create")] Share,
        [Label("Options")] Options,
        [Label("L3")] L3,
        [Label("R3")] R3,
        [Label("PS")] PS,
        [Label("タッチパッド")] TouchPad,
        [Label("十字キー上")] DPadUp,
        [Label("十字キー下")] DPadDown,
        [Label("十字キー左")] DPadLeft,
        [Label("十字キー右")] DPadRight,
    }

    public enum VmmPadInputSource
    {
        [Label("ブループリント経由 (FS Input Receiver など)")] Bridge,
        [Label("Unity Input System (Warudo標準・XInput)")] UnityInputSystem,
    }

    public enum VmmGamepadModelStyle
    {
        [Label("VMM モデル (新・パーツごとに色指定可)")] Vmm,
        [Label("シンプル (旧)")] Simple,
        [Label("Warudo のプロップを使う")] Prop,
    }

    [AssetType(Id = "9b81a11b-62ed-4802-bfdb-b50faa6cd5fc", Title = "VMM ゲームパッド", Category = VmmConst.Category)]
    public class VmmGamepadAsset : VmmDeviceAssetBase
    {
        [Markdown(7)]
        public string InputStatus = "";

        [Markdown(8)]
        public string ModelStatus = "";

        // ---- input ---------------------------------------------------------------------------

        [DataInput(200)]
        [Section("ゲームパッド")]
        [Label("入力元")]
        [Description("通常は Unity Input System のままで動きます(DS4Windows の仮想 Xbox パッドを読みます。Warudo が背面でも動作確認済み)。FS Input Receiver などから渡したい場合は「ブループリント経由」にして、VMM ゲームパッド入力ノードに値を渡してください。")]
        public VmmPadInputSource InputSource = VmmPadInputSource.UnityInputSystem;

        [DataInput(201)]
        [Label("コントローラ番号 (Unity Input System)")]
        [HiddenIf(nameof(HideControllerIndex))]
        [IntegerSlider(0, 3)]
        public int ControllerIndex = 0;

        [DataInput(204)]
        [Label("スティックの傾き角度")]
        [FloatSlider(0f, 40f, 1f)]
        public float StickTiltAngle = 20f;

        [DataInput(205)]
        [Label("スティックのデッドゾーン")]
        [FloatSlider(0f, 0.9f, 0.01f)]
        public float StickDeadZone = 0.25f;

        // ---- model ---------------------------------------------------------------------------

        [DataInput(210)]
        [Section("モデル")]
        [Label("見た目")]
        [Description("VMM モデルは VMagicMirror のゲームパッドモデル (作者 Negyek, CC BY 4.0) を使っています。")]
        public VmmGamepadModelStyle ModelStyle = VmmGamepadModelStyle.Vmm;

        [DataInput(211)]
        [Label("使うプロップ")]
        [Description("このアセットの位置にプロップが付いてきます。プロップ側の「親 (アタッチ先)」は空にしてください。色はプロップ側の設定で変えます。")]
        [HiddenIf(nameof(HidePropOptions))]
        public PropAsset PropModel;

        [DataInput(212)]
        [Label("プロップの位置補正 (m)")]
        [HiddenIf(nameof(HidePropOptions))]
        public Vector3 PropPositionOffset = Vector3.zero;

        [DataInput(213)]
        [Label("プロップの回転補正 (度)")]
        [HiddenIf(nameof(HidePropOptions))]
        public Vector3 PropRotationOffset = Vector3.zero;

        [DataInput(214)]
        [Label("プロップの大きさ")]
        [HiddenIf(nameof(HidePropOptions))]
        [FloatSlider(0.01f, 10f, 0.01f)]
        public float PropScale = 1f;

        // ---- part colours (body = 基本色) -------------------------------------------------------

        [DataInput(229)]
        [Section("パーツの色 (本体は「基本色」)")]
        [HiddenIf(nameof(HidePartColors))]
        [Label("前面パーツも本体と同じ色にする")]
        [Description("VMM モデルの L1/R1 の間にある前面パーツ (シンプルではタッチパッド) を、基本色で塗ります。オフにすると下の「アクセント」で別の色にできます。")]
        public bool AccentFollowsBody = true;

        [DataInput(230)]
        [HiddenIf(nameof(HideAccentColor))]
        [Label("アクセント (L1/R1 の間の前面パーツ / シンプル: タッチパッド)")]
        public Color AccentColor = new Color(1f, 1f, 1f, 1f);

        [DataInput(231)]
        [HiddenIf(nameof(HidePartColors))]
        [Label("スティック")]
        public Color StickColor = new Color(0.15f, 0.58f, 0.95f, 1f);

        [DataInput(232)]
        [HiddenIf(nameof(HidePartColors))]
        [Label("スティック・十字キーの土台")]
        public Color StickBaseColor = new Color(0.17f, 0.17f, 0.17f, 1f);

        [DataInput(233)]
        [HiddenIf(nameof(HidePartColors))]
        [Label("十字キー")]
        public Color DPadColor = new Color(0.15f, 0.58f, 0.95f, 1f);

        [DataInput(234)]
        [HiddenIf(nameof(HidePartColors))]
        [Label("×○□△ ボタン")]
        public Color FaceButtonColor = new Color(0.18f, 0.18f, 0.18f, 1f);

        [DataInput(235)]
        [HiddenIf(nameof(HidePartColors))]
        [Label("×○□△ を1つずつ色分けする")]
        public bool IndividualFaceButtonColors = false;

        [DataInput(236)]
        [HiddenIf(nameof(HideIndividualFaceColors))]
        [Label("× (A)")]
        public Color CrossColor = new Color(0.4f, 0.6f, 1f, 1f);

        [DataInput(237)]
        [HiddenIf(nameof(HideIndividualFaceColors))]
        [Label("○ (B)")]
        public Color CircleColor = new Color(1f, 0.4f, 0.4f, 1f);

        [DataInput(238)]
        [HiddenIf(nameof(HideIndividualFaceColors))]
        [Label("□ (X)")]
        public Color SquareColor = new Color(0.95f, 0.55f, 0.85f, 1f);

        [DataInput(239)]
        [HiddenIf(nameof(HideIndividualFaceColors))]
        [Label("△ (Y)")]
        public Color TriangleColor = new Color(0.35f, 0.85f, 0.65f, 1f);

        [DataInput(240)]
        [HiddenIf(nameof(HidePartColors))]
        [Label("L1 / R1")]
        public Color ShoulderColor = new Color(0.12f, 0.12f, 0.12f, 1f);

        [DataInput(241)]
        [HiddenIf(nameof(HidePartColors))]
        [Label("L2 / R2")]
        public Color TriggerColor = new Color(0.12f, 0.12f, 0.12f, 1f);

        [DataInput(242)]
        [HiddenIf(nameof(HidePartColors))]
        [Label("Share / Options / PS")]
        public Color CenterButtonColor = new Color(0.18f, 0.18f, 0.18f, 1f);

        // Old single button colour (v1/v2); kept only to migrate it into the per-part colours.
        [DataInput(290)]
        [Hidden]
        public Color ButtonColor = LegacyButtonColorDefault;

        private static readonly Color LegacyButtonColorDefault = new Color(0.95f, 0.95f, 1f, 1f);
        private static readonly Color LegacyAccentColorDefault = new Color(0.35f, 0.55f, 1f, 1f);

        // ---- grip ----------------------------------------------------------------------------

        [DataInput(220)]
        [Section("持ち手 (手首IKターゲット)")]
        [Label("左手首の位置 (右手は左右反転)")]
        [Description("パッドの中心から見た左手首の位置 (m)。X: 外側がマイナス / Y: 上 / Z: 奥。手が低いときは Y を上げてください。")]
        public Vector3 GripOffset = DefaultGripOffset;

        [DataInput(221)]
        [Label("手首の回転補正 (右手は左右反転)")]
        [Description("X を増やすと指先が下を向きます。")]
        public Vector3 GripRotationOffset = DefaultGripRotationOffset;

        private static readonly Vector3 DefaultGripOffset = new Vector3(-0.075f, 0.015f, -0.07f);
        private static readonly Vector3 DefaultGripRotationOffset = new Vector3(10f, 0f, 0f);

        [Trigger(222)]
        [Label("持ち手を既定値に戻す")]
        public void ResetGrip()
        {
            SetDataInput(nameof(GripOffset), DefaultGripOffset, true);
            SetDataInput(nameof(GripRotationOffset), DefaultGripRotationOffset, true);
        }

        public VmmGamepadAsset()
        {
            // VMM model's body colour (dark grey). Saved scenes keep whatever was chosen.
            BaseColor = new Color(0.22f, 0.23f, 0.22f, 1f);
        }

        protected override int CurrentDataVersion => 3;

        protected override void MigrateFrom(int version)
        {
            if (version < 2)
            {
                // v1 defaults held the pad ~5-10 cm too low (wrist below the pad + fingers pitched 30° down).
                if ((GripOffset - new Vector3(-0.085f, -0.02f, -0.065f)).sqrMagnitude < 1e-8f)
                    SetDataInput(nameof(GripOffset), DefaultGripOffset, true);
                if ((GripRotationOffset - new Vector3(30f, 0f, 0f)).sqrMagnitude < 1e-6f)
                    SetDataInput(nameof(GripRotationOffset), DefaultGripRotationOffset, true);
            }

            if (version < 3)
            {
                // v2 had one "button" colour and one "accent" colour (sticks + touch bar). Carry user choices over.
                if (!SameColor(ButtonColor, LegacyButtonColorDefault))
                {
                    foreach (var key in new[] { nameof(FaceButtonColor), nameof(DPadColor), nameof(ShoulderColor), nameof(TriggerColor), nameof(CenterButtonColor) })
                        SetDataInput(key, ButtonColor, true);
                }

                // (a brand-new asset also arrives here with version 0: its colours are already the new defaults)
                if (SameColor(AccentColor, LegacyAccentColorDefault)) SetDataInput(nameof(AccentColor), Color.white, true);
                else if (!SameColor(AccentColor, Color.white)) SetDataInput(nameof(StickColor), AccentColor, true);
            }
        }

        private static bool SameColor(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f && Mathf.Abs(a.b - b.b) < 0.002f;

        // ---- runtime state -------------------------------------------------------------------

        private const int ButtonCount = 18;
        private const int SlotBody = 0, SlotAccent = 1, SlotStick = 2, SlotStickBase = 3, SlotDPad = 4, SlotDPadBase = 5,
            SlotCross = 6, SlotCircle = 7, SlotSquare = 8, SlotTriangle = 9, SlotShoulder = 10, SlotTrigger = 11, SlotCenter = 12;

        private static readonly string[] MToonPreference = { "VRM/MToon" };

        private readonly bool[] _pressed = new bool[ButtonCount];
        private readonly VmmGlowPart[] _buttonParts = new VmmGlowPart[ButtonCount];
        private readonly Transform[] _pressTransforms = new Transform[ButtonCount];
        private readonly Vector3[] _pressBasePositions = new Vector3[ButtonCount];
        private Transform _leftStickPivot;
        private Transform _rightStickPivot;
        private Transform _dpadPivot;
        private Vector2 _dpadTilt;
        private Vector2 _leftStick;
        private Vector2 _rightStick;
        private Vector2 _prevLeftStick;
        private Vector2 _prevRightStick;
        private bool _leftActivity;
        private bool _rightActivity;
        private string _lastInputStatus = "";
        private string _lastModelStatus = "";

        public Vector2 LeftStick => _leftStick;
        public Vector2 RightStick => _rightStick;

        protected bool HideControllerIndex() => InputSource != VmmPadInputSource.UnityInputSystem;
        protected bool HidePropOptions() => ModelStyle != VmmGamepadModelStyle.Prop;
        protected bool HidePartColors() => ModelStyle == VmmGamepadModelStyle.Prop;
        protected bool HideIndividualFaceColors() => HidePartColors() || !IndividualFaceButtonColors;
        protected bool HideAccentColor() => HidePartColors() || AccentFollowsBody;

        protected override Vector3 DefaultLocalPosition => new Vector3(0f, 1.0f, 0.24f); // VMM GamepadProvider.basePosition
        protected override Vector3 DefaultLocalEuler => new Vector3(-15f, 0f, 0f);

        // The VMM model has real shading in its shape, so prefer the lit toon shader when ShaderMode = Auto.
        protected override string[] AutoShaderPreference => ModelStyle == VmmGamepadModelStyle.Vmm ? MToonPreference : null;

        protected override int LayoutHash() => (int)ModelStyle;

        protected override Color GetSlotColor(int slot)
        {
            Color c;
            switch (slot)
            {
                case SlotAccent: c = AccentFollowsBody ? BaseColor : AccentColor; break;
                case SlotStick: c = StickColor; break;
                case SlotStickBase:
                case SlotDPadBase: c = StickBaseColor; break;
                case SlotDPad: c = DPadColor; break;
                case SlotCross: c = IndividualFaceButtonColors ? CrossColor : FaceButtonColor; break;
                case SlotCircle: c = IndividualFaceButtonColors ? CircleColor : FaceButtonColor; break;
                case SlotSquare: c = IndividualFaceButtonColors ? SquareColor : FaceButtonColor; break;
                case SlotTriangle: c = IndividualFaceButtonColors ? TriangleColor : FaceButtonColor; break;
                case SlotShoulder: c = ShoulderColor; break;
                case SlotTrigger: c = TriggerColor; break;
                case SlotCenter: c = CenterButtonColor; break;
                default: c = BaseColor; break;
            }

            return VmmMath.WithAlpha(c, Opacity);
        }

        protected override int ExtraAppearanceHash()
        {
            unchecked
            {
                var h = AccentColor.GetHashCode() * 2 + (AccentFollowsBody ? 1 : 0);
                h = h * 31 + StickColor.GetHashCode();
                h = h * 31 + StickBaseColor.GetHashCode();
                h = h * 31 + DPadColor.GetHashCode();
                h = h * 31 + FaceButtonColor.GetHashCode();
                h = h * 31 + (IndividualFaceButtonColors ? 1 : 0);
                h = h * 31 + CrossColor.GetHashCode();
                h = h * 31 + CircleColor.GetHashCode();
                h = h * 31 + SquareColor.GetHashCode();
                h = h * 31 + TriangleColor.GetHashCode();
                h = h * 31 + ShoulderColor.GetHashCode();
                h = h * 31 + TriggerColor.GetHashCode();
                h = h * 31 + CenterButtonColor.GetHashCode();
                return h;
            }
        }

        // ---- model building ------------------------------------------------------------------

        protected override void BuildModel(Transform root)
        {
            for (var i = 0; i < ButtonCount; i++)
            {
                _buttonParts[i] = null;
                _pressTransforms[i] = null;
            }

            _leftStickPivot = _rightStickPivot = _dpadPivot = null;
            switch (ModelStyle)
            {
                case VmmGamepadModelStyle.Vmm:
                    BuildVmmModel(root);
                    break;
                case VmmGamepadModelStyle.Simple:
                    BuildSimpleModel(root);
                    break;
                // Prop: nothing to build, the prop asset is moved instead.
            }
        }

        private void BuildVmmModel(Transform root)
        {
            var meshes = VmmGamepadMeshes.Get();
            var parts = VmmGamepadModelData.Parts;
            for (var i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                var pivot = new Vector3(p.px, p.py, p.pz);
                var mesh = meshes[i];
                VmmGlowPart part;
                switch (p.name)
                {
                    case "StickL":
                        _leftStickPivot = Pivot(root, "Stick Pivot L", pivot);
                        AddMeshPart(p.name, _leftStickPivot, mesh, Vector3.zero, SlotStick, out part);
                        _buttonParts[(int)VmmPadButton.L3] = part;
                        break;
                    case "StickR":
                        _rightStickPivot = Pivot(root, "Stick Pivot R", pivot);
                        AddMeshPart(p.name, _rightStickPivot, mesh, Vector3.zero, SlotStick, out part);
                        _buttonParts[(int)VmmPadButton.R3] = part;
                        break;
                    case "DPad":
                        _dpadPivot = Pivot(root, "DPad Pivot", pivot);
                        AddMeshPart(p.name, _dpadPivot, mesh, Vector3.zero, SlotDPad, out part);
                        _buttonParts[(int)VmmPadButton.DPadUp] = part;
                        _buttonParts[(int)VmmPadButton.DPadDown] = part;
                        _buttonParts[(int)VmmPadButton.DPadLeft] = part;
                        _buttonParts[(int)VmmPadButton.DPadRight] = part;
                        break;
                    default:
                        var mr = AddMeshPart(p.name, root, mesh, pivot, SlotFor(p.name), out part);
                        if (TryButtonFor(p.name, out var button))
                        {
                            _buttonParts[(int)button] = part;
                            if (IsPressAnimated(button))
                            {
                                _pressTransforms[(int)button] = mr.transform;
                                _pressBasePositions[(int)button] = pivot;
                            }
                        }

                        break;
                }
            }
        }

        private static int SlotFor(string partName)
        {
            switch (partName)
            {
                case "Accent": return SlotAccent;
                case "StickBaseL":
                case "StickBaseR": return SlotStickBase;
                case "DPadBase": return SlotDPadBase;
                case "Cross": return SlotCross;
                case "Circle": return SlotCircle;
                case "Square": return SlotSquare;
                case "Triangle": return SlotTriangle;
                case "L1":
                case "R1": return SlotShoulder;
                case "L2":
                case "R2": return SlotTrigger;
                case "Share":
                case "Options": return SlotCenter;
                default: return SlotBody;
            }
        }

        private static bool TryButtonFor(string partName, out VmmPadButton button)
        {
            switch (partName)
            {
                case "Cross": button = VmmPadButton.Cross; return true;
                case "Circle": button = VmmPadButton.Circle; return true;
                case "Square": button = VmmPadButton.Square; return true;
                case "Triangle": button = VmmPadButton.Triangle; return true;
                case "L1": button = VmmPadButton.L1; return true;
                case "R1": button = VmmPadButton.R1; return true;
                case "L2": button = VmmPadButton.L2; return true;
                case "R2": button = VmmPadButton.R2; return true;
                case "Share": button = VmmPadButton.Share; return true;
                case "Options": button = VmmPadButton.Options; return true;
                default: button = default; return false;
            }
        }

        private static bool IsPressAnimated(VmmPadButton b) =>
            b == VmmPadButton.Cross || b == VmmPadButton.Circle || b == VmmPadButton.Square || b == VmmPadButton.Triangle ||
            b == VmmPadButton.Share || b == VmmPadButton.Options;

        private void BuildSimpleModel(Transform root)
        {
            // body + grips
            AddPart("Body", root, PrimitiveType.Cube, new Vector3(0f, 0f, 0.004f), Vector3.zero, new Vector3(0.15f, 0.026f, 0.062f), SlotBody);
            AddPart("Grip L", root, PrimitiveType.Capsule, new Vector3(-0.052f, -0.012f, -0.03f), new Vector3(65f, 0f, 10f), new Vector3(0.034f, 0.03f, 0.034f), SlotBody);
            AddPart("Grip R", root, PrimitiveType.Capsule, new Vector3(0.052f, -0.012f, -0.03f), new Vector3(65f, 0f, -10f), new Vector3(0.034f, 0.03f, 0.034f), SlotBody);

            // touch pad bar
            Button(VmmPadButton.TouchPad, root, PrimitiveType.Cube, new Vector3(0f, 0.014f, 0.012f), new Vector3(0.05f, 0.004f, 0.03f), SlotAccent);

            // sticks (pivot + cap so they can tilt)
            _leftStickPivot = Pivot(root, "Stick Pivot L", new Vector3(-0.025f, 0.013f, -0.014f));
            _rightStickPivot = Pivot(root, "Stick Pivot R", new Vector3(0.025f, 0.013f, -0.014f));
            Button(VmmPadButton.L3, _leftStickPivot, PrimitiveType.Cylinder, new Vector3(0f, 0.006f, 0f), new Vector3(0.018f, 0.006f, 0.018f), SlotStick);
            Button(VmmPadButton.R3, _rightStickPivot, PrimitiveType.Cylinder, new Vector3(0f, 0.006f, 0f), new Vector3(0.018f, 0.006f, 0.018f), SlotStick);

            // face buttons
            var face = new Vector3(0.055f, 0.0145f, 0.012f);
            var faceScale = new Vector3(0.009f, 0.0025f, 0.009f);
            Button(VmmPadButton.Triangle, root, PrimitiveType.Cylinder, face + new Vector3(0f, 0f, 0.011f), faceScale, SlotTriangle);
            Button(VmmPadButton.Cross, root, PrimitiveType.Cylinder, face + new Vector3(0f, 0f, -0.011f), faceScale, SlotCross);
            Button(VmmPadButton.Square, root, PrimitiveType.Cylinder, face + new Vector3(-0.011f, 0f, 0f), faceScale, SlotSquare);
            Button(VmmPadButton.Circle, root, PrimitiveType.Cylinder, face + new Vector3(0.011f, 0f, 0f), faceScale, SlotCircle);

            // d-pad
            var dpad = new Vector3(-0.055f, 0.0145f, 0.012f);
            Button(VmmPadButton.DPadUp, root, PrimitiveType.Cube, dpad + new Vector3(0f, 0f, 0.0095f), new Vector3(0.007f, 0.004f, 0.009f), SlotDPad);
            Button(VmmPadButton.DPadDown, root, PrimitiveType.Cube, dpad + new Vector3(0f, 0f, -0.0095f), new Vector3(0.007f, 0.004f, 0.009f), SlotDPad);
            Button(VmmPadButton.DPadLeft, root, PrimitiveType.Cube, dpad + new Vector3(-0.0095f, 0f, 0f), new Vector3(0.009f, 0.004f, 0.007f), SlotDPad);
            Button(VmmPadButton.DPadRight, root, PrimitiveType.Cube, dpad + new Vector3(0.0095f, 0f, 0f), new Vector3(0.009f, 0.004f, 0.007f), SlotDPad);

            // shoulders / triggers
            Button(VmmPadButton.L1, root, PrimitiveType.Cube, new Vector3(-0.05f, 0.007f, 0.036f), new Vector3(0.032f, 0.008f, 0.01f), SlotShoulder);
            Button(VmmPadButton.R1, root, PrimitiveType.Cube, new Vector3(0.05f, 0.007f, 0.036f), new Vector3(0.032f, 0.008f, 0.01f), SlotShoulder);
            Button(VmmPadButton.L2, root, PrimitiveType.Cube, new Vector3(-0.05f, -0.004f, 0.044f), new Vector3(0.03f, 0.012f, 0.01f), SlotTrigger);
            Button(VmmPadButton.R2, root, PrimitiveType.Cube, new Vector3(0.05f, -0.004f, 0.044f), new Vector3(0.03f, 0.012f, 0.01f), SlotTrigger);

            // small buttons
            Button(VmmPadButton.Share, root, PrimitiveType.Cube, new Vector3(-0.034f, 0.0145f, 0.026f), new Vector3(0.005f, 0.003f, 0.009f), SlotCenter);
            Button(VmmPadButton.Options, root, PrimitiveType.Cube, new Vector3(0.034f, 0.0145f, 0.026f), new Vector3(0.005f, 0.003f, 0.009f), SlotCenter);
            Button(VmmPadButton.PS, root, PrimitiveType.Cylinder, new Vector3(0f, 0.0145f, -0.018f), new Vector3(0.008f, 0.002f, 0.008f), SlotCenter);
        }

        private Transform Pivot(Transform parent, string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        private void Button(VmmPadButton button, Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, int slot)
        {
            AddPart(button.ToString(), parent, type, pos, Vector3.zero, scale, slot, out var part);
            _buttonParts[(int)button] = part;
        }

        // ---- per frame -----------------------------------------------------------------------

        protected override void OnDeviceUpdate(float dt)
        {
            if (InputSource == VmmPadInputSource.UnityInputSystem) PollUnityInputSystem();
            else SetInputStatus("入力元: ブループリント経由 (VMM ゲームパッド入力ノード)");

            // Several buttons can share one part (the VMM d-pad), so clear first, then light every pressed one.
            for (var i = 0; i < ButtonCount; i++)
            {
                if (_buttonParts[i] != null) _buttonParts[i].Held = false;
            }

            for (var i = 0; i < ButtonCount; i++)
            {
                if (_buttonParts[i] != null && _pressed[i]) _buttonParts[i].Held = true;
                var t = _pressTransforms[i];
                if (t != null)
                {
                    var target = _pressBasePositions[i] + (_pressed[i] ? Vector3.down * 0.0012f : Vector3.zero);
                    t.localPosition = Vector3.Lerp(t.localPosition, target, VmmMath.Damp(30f, dt));
                }
            }

            if (_leftStickPivot != null) _leftStickPivot.localRotation = Quaternion.Euler(_leftStick.y * StickTiltAngle, 0f, -_leftStick.x * StickTiltAngle);
            if (_rightStickPivot != null) _rightStickPivot.localRotation = Quaternion.Euler(_rightStick.y * StickTiltAngle, 0f, -_rightStick.x * StickTiltAngle);
            if (_dpadPivot != null)
            {
                var target = new Vector2(
                    (_pressed[(int)VmmPadButton.DPadRight] ? 1f : 0f) - (_pressed[(int)VmmPadButton.DPadLeft] ? 1f : 0f),
                    (_pressed[(int)VmmPadButton.DPadUp] ? 1f : 0f) - (_pressed[(int)VmmPadButton.DPadDown] ? 1f : 0f));
                _dpadTilt = Vector2.Lerp(_dpadTilt, target, VmmMath.Damp(30f, dt));
                _dpadPivot.localRotation = Quaternion.Euler(_dpadTilt.y * 8f, 0f, -_dpadTilt.x * 8f);
            }

            if (ModelStyle == VmmGamepadModelStyle.Prop) DrivePropModel();
            else SetModelStatus("");

            // Holding a stick counts as continuous input; so does moving it.
            if (_leftStick.magnitude > StickDeadZone || (_leftStick - _prevLeftStick).magnitude > 0.1f) _leftActivity = true;
            if (_rightStick.magnitude > StickDeadZone || (_rightStick - _prevRightStick).magnitude > 0.1f) _rightActivity = true;
            _prevLeftStick = _leftStick;
            _prevRightStick = _rightStick;
        }

        private void DrivePropModel()
        {
            if (PropModel == null)
            {
                SetModelStatus("⚠ 「使うプロップ」を選んでください。");
                return;
            }

            if (!PropModel.Active || PropModel.Transform == null || Root == null) return;
            var parentPort = PropModel.GetDataInputPort("Parent");
            if (parentPort != null && parentPort.Getter() != null)
            {
                SetModelStatus("⚠ プロップ「" + PropModel.Name + "」の「親 (アタッチ先)」を空にしてください。");
                return;
            }

            SetModelStatus("");
            // Written every frame; the prop applies its Transform data in its own LateUpdate.
            PropModel.Transform.Position = Root.position + Root.rotation * PropPositionOffset;
            PropModel.Transform.Rotation = (Root.rotation * Quaternion.Euler(PropRotationOffset)).eulerAngles;
            PropModel.Transform.Scale = Vector3.one * (PropScale * Root.lossyScale.x);
        }

        private void SetModelStatus(string status)
        {
            if (status == _lastModelStatus) return;
            _lastModelStatus = status;
            ModelStatus = status;
            BroadcastDataInput(nameof(ModelStatus));
        }

        private void PollUnityInputSystem()
        {
            var all = Gamepad.all;
            if (ControllerIndex < 0 || ControllerIndex >= all.Count)
            {
                SetInputStatus("入力元: Unity Input System — コントローラ " + ControllerIndex + " が見つかりません (接続数 " + all.Count + ")");
                return;
            }

            var pad = all[ControllerIndex];
            SetInputStatus("入力元: Unity Input System — `" + pad.displayName + "` (" + pad.layout + ")");
            SetButtonInternal(VmmPadButton.Cross, pad.buttonSouth.isPressed);
            SetButtonInternal(VmmPadButton.Circle, pad.buttonEast.isPressed);
            SetButtonInternal(VmmPadButton.Square, pad.buttonWest.isPressed);
            SetButtonInternal(VmmPadButton.Triangle, pad.buttonNorth.isPressed);
            SetButtonInternal(VmmPadButton.L1, pad.leftShoulder.isPressed);
            SetButtonInternal(VmmPadButton.R1, pad.rightShoulder.isPressed);
            SetButtonInternal(VmmPadButton.L2, pad.leftTrigger.isPressed);
            SetButtonInternal(VmmPadButton.R2, pad.rightTrigger.isPressed);
            SetButtonInternal(VmmPadButton.Share, pad.selectButton.isPressed);
            SetButtonInternal(VmmPadButton.Options, pad.startButton.isPressed);
            SetButtonInternal(VmmPadButton.L3, pad.leftStickButton.isPressed);
            SetButtonInternal(VmmPadButton.R3, pad.rightStickButton.isPressed);
            SetButtonInternal(VmmPadButton.DPadUp, pad.dpad.up.isPressed);
            SetButtonInternal(VmmPadButton.DPadDown, pad.dpad.down.isPressed);
            SetButtonInternal(VmmPadButton.DPadLeft, pad.dpad.left.isPressed);
            SetButtonInternal(VmmPadButton.DPadRight, pad.dpad.right.isPressed);
            _leftStick = pad.leftStick.ReadValue();
            _rightStick = pad.rightStick.ReadValue();
        }

        private void SetInputStatus(string status)
        {
            if (status == _lastInputStatus) return;
            _lastInputStatus = status;
            InputStatus = status;
            BroadcastDataInput(nameof(InputStatus));
        }

        private void SetButtonInternal(VmmPadButton button, bool pressed)
        {
            var i = (int)button;
            if (_pressed[i] == pressed) return;
            _pressed[i] = pressed;
            MarkActivity(button);
            if (pressed && Root != null)
            {
                var part = _buttonParts[i]?.Renderer;
                var pos = part != null ? part.transform.position : Root.position;
                EmitTextEffect(pos, Root.up, ButtonLabel(button));
            }
        }

        private static string ButtonLabel(VmmPadButton b)
        {
            switch (b)
            {
                case VmmPadButton.Cross: return "A";
                case VmmPadButton.Circle: return "B";
                case VmmPadButton.Square: return "X";
                case VmmPadButton.Triangle: return "Y";
                case VmmPadButton.DPadUp: return "^";
                case VmmPadButton.DPadDown: return "v";
                case VmmPadButton.DPadLeft: return "<";
                case VmmPadButton.DPadRight: return ">";
                default: return b.ToString();
            }
        }

        private void MarkActivity(VmmPadButton button)
        {
            switch (Side(button))
            {
                case -1: _leftActivity = true; break;
                case 1: _rightActivity = true; break;
                default:
                    _leftActivity = true;
                    _rightActivity = true;
                    break;
            }
        }

        /// <summary>-1 = left hand, 1 = right hand, 0 = both.</summary>
        public static int Side(VmmPadButton b)
        {
            switch (b)
            {
                case VmmPadButton.L1:
                case VmmPadButton.L2:
                case VmmPadButton.L3:
                case VmmPadButton.Share:
                case VmmPadButton.DPadUp:
                case VmmPadButton.DPadDown:
                case VmmPadButton.DPadLeft:
                case VmmPadButton.DPadRight:
                    return -1;
                case VmmPadButton.PS:
                case VmmPadButton.TouchPad:
                    return 0;
                default:
                    return 1;
            }
        }

        /// <summary>Shoulder/trigger buttons don't make the thumb press down (VMM GamepadProvider.IsSideKey).</summary>
        private static bool IsSideKey(VmmPadButton b) =>
            b == VmmPadButton.L1 || b == VmmPadButton.R1 || b == VmmPadButton.L2 || b == VmmPadButton.R2;

        // ---- API for bridge nodes -------------------------------------------------------------

        public void SetButton(VmmPadButton button, bool pressed)
        {
            if (InputSource != VmmPadInputSource.Bridge) return;
            SetButtonInternal(button, pressed);
        }

        public void SetSticks(Vector2 left, Vector2 right)
        {
            if (InputSource != VmmPadInputSource.Bridge) return;
            _leftStick = Vector2.ClampMagnitude(left, 1f);
            _rightStick = Vector2.ClampMagnitude(right, 1f);
        }

        /// <summary>Generic "something happened on this side" (for sources that don't give per-button info).</summary>
        public void NotifyActivity(bool left, bool right)
        {
            if (left) _leftActivity = true;
            if (right) _rightActivity = true;
        }

        // ---- API for the hub ----------------------------------------------------------------

        public void ConsumeActivity(out bool left, out bool right)
        {
            left = _leftActivity;
            right = _rightActivity;
            _leftActivity = false;
            _rightActivity = false;
        }

        /// <summary>Is any (non-shoulder) button held on that side? Used to dip the thumb slightly.</summary>
        public bool IsThumbButtonHeld(bool left)
        {
            for (var i = 0; i < ButtonCount; i++)
            {
                if (!_pressed[i]) continue;
                var b = (VmmPadButton)i;
                if (IsSideKey(b)) continue;
                var side = Side(b);
                if (side == 0 || (side < 0) == left) return true;
            }

            return false;
        }

        /// <summary>Wrist IK target for holding the grip.</summary>
        public void GetGripPose(bool left, out Vector3 position, out Quaternion rotation)
        {
            var local = left ? GripOffset : new Vector3(-GripOffset.x, GripOffset.y, GripOffset.z);
            var rotOffset = left ? GripRotationOffset : new Vector3(GripRotationOffset.x, -GripRotationOffset.y, -GripRotationOffset.z);
            if (Root == null)
            {
                position = local;
                rotation = Quaternion.identity;
                return;
            }

            position = Root.TransformPoint(local);
            // VRM-normalised hand: identity = T-pose (fingers along -X for left / +X for right, palm down).
            // Turn the fingers forward, roll the palm inward (thumb up), then apply the user offset.
            var baseRot = left
                ? Quaternion.AngleAxis(90f, Vector3.forward) * Quaternion.AngleAxis(90f, Vector3.up)
                : Quaternion.AngleAxis(-90f, Vector3.forward) * Quaternion.AngleAxis(-90f, Vector3.up);
            rotation = Root.rotation * Quaternion.Euler(rotOffset) * baseRot;
        }
    }

    /// <summary>Decodes <see cref="VmmGamepadModelData"/> into one Unity mesh per part (once per load).</summary>
    internal static class VmmGamepadMeshes
    {
        private static Mesh[] _meshes;

        public static Mesh[] Get()
        {
            if (_meshes != null && System.Array.TrueForAll(_meshes, m => m != null)) return _meshes;

            var bytes = System.Convert.FromBase64String(VmmGamepadModelData.Data);
            var parts = VmmGamepadModelData.Parts;
            var q = VmmGamepadModelData.PositionQuantum;
            const float n = 1f / 32767f;
            var o = 0;
            _meshes = new Mesh[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                var vertices = new Vector3[p.vertexCount];
                var normals = new Vector3[p.vertexCount];
                for (var v = 0; v < p.vertexCount; v++)
                {
                    vertices[v] = new Vector3(I16(bytes, o) * q, I16(bytes, o + 2) * q, I16(bytes, o + 4) * q);
                    normals[v] = new Vector3(I16(bytes, o + 6) * n, I16(bytes, o + 8) * n, I16(bytes, o + 10) * n).normalized;
                    o += 12;
                }

                var indices = new int[p.indexCount];
                for (var k = 0; k < p.indexCount; k++)
                {
                    indices[k] = bytes[o] | (bytes[o + 1] << 8);
                    o += 2;
                }

                var mesh = new Mesh { name = "VMM Gamepad " + p.name };
                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.triangles = indices;
                mesh.RecalculateBounds();
                _meshes[i] = mesh;
            }

            return _meshes;
        }

        private static short I16(byte[] b, int o) => (short)(b[o] | (b[o + 1] << 8));
    }
}
