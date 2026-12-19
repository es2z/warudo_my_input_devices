// VMM-style floating gamepad (DS4-like silhouette built from primitives).
// The pad stays where it floats; hands reach for its grips (per user's choice).
using UnityEngine;
using UnityEngine.InputSystem;
using Warudo.Core.Attributes;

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

    [AssetType(Id = "9b81a11b-62ed-4802-bfdb-b50faa6cd5fc", Title = "VMM ゲームパッド", Category = VmmConst.Category)]
    public class VmmGamepadAsset : VmmDeviceAssetBase
    {
        [Markdown(7)]
        public string InputStatus = "";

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

        [DataInput(202)]
        [Label("ボタン色")]
        public Color ButtonColor = new Color(0.95f, 0.95f, 1f, 1f);

        [DataInput(203)]
        [Label("アクセント色 (スティック・タッチパッド)")]
        public Color AccentColor = new Color(0.35f, 0.55f, 1f, 1f);

        [DataInput(204)]
        [Label("スティックの傾き角度")]
        [FloatSlider(0f, 40f, 1f)]
        public float StickTiltAngle = 20f;

        [DataInput(205)]
        [Label("スティックのデッドゾーン")]
        [FloatSlider(0f, 0.9f, 0.01f)]
        public float StickDeadZone = 0.25f;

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

        protected override int CurrentDataVersion => 2;

        protected override void MigrateFrom(int version)
        {
            // v1 defaults held the pad ~5-10 cm too low (wrist below the pad + fingers pitched 30° down).
            if (version >= 2) return;
            if ((GripOffset - new Vector3(-0.085f, -0.02f, -0.065f)).sqrMagnitude < 1e-8f)
                SetDataInput(nameof(GripOffset), DefaultGripOffset, true);
            if ((GripRotationOffset - new Vector3(30f, 0f, 0f)).sqrMagnitude < 1e-6f)
                SetDataInput(nameof(GripRotationOffset), DefaultGripRotationOffset, true);
        }

        private const int ButtonCount = 18;
        private readonly bool[] _pressed = new bool[ButtonCount];
        private readonly VmmGlowPart[] _buttonParts = new VmmGlowPart[ButtonCount];
        private Transform _leftStickPivot;
        private Transform _rightStickPivot;
        private Vector2 _leftStick;
        private Vector2 _rightStick;
        private Vector2 _prevLeftStick;
        private Vector2 _prevRightStick;
        private bool _leftActivity;
        private bool _rightActivity;
        private string _lastInputStatus = "";

        public Vector2 LeftStick => _leftStick;
        public Vector2 RightStick => _rightStick;

        protected bool HideControllerIndex() => InputSource != VmmPadInputSource.UnityInputSystem;

        protected override Vector3 DefaultLocalPosition => new Vector3(0f, 1.0f, 0.24f); // VMM GamepadProvider.basePosition
        protected override Vector3 DefaultLocalEuler => new Vector3(-15f, 0f, 0f);

        protected override Color GetSlotColor(int slot)
        {
            switch (slot)
            {
                case 1: return VmmMath.WithAlpha(ButtonColor, Opacity);
                case 2: return VmmMath.WithAlpha(AccentColor, Opacity);
                default: return VmmMath.WithAlpha(BaseColor, Opacity);
            }
        }

        protected override int ExtraAppearanceHash() => ButtonColor.GetHashCode() * 31 + AccentColor.GetHashCode();

        protected override void BuildModel(Transform root)
        {
            for (var i = 0; i < ButtonCount; i++) _buttonParts[i] = null;

            // body + grips
            AddPart("Body", root, PrimitiveType.Cube, new Vector3(0f, 0f, 0.004f), Vector3.zero, new Vector3(0.15f, 0.026f, 0.062f), 0);
            AddPart("Grip L", root, PrimitiveType.Capsule, new Vector3(-0.052f, -0.012f, -0.03f), new Vector3(65f, 0f, 10f), new Vector3(0.034f, 0.03f, 0.034f), 0);
            AddPart("Grip R", root, PrimitiveType.Capsule, new Vector3(0.052f, -0.012f, -0.03f), new Vector3(65f, 0f, -10f), new Vector3(0.034f, 0.03f, 0.034f), 0);

            // touch pad bar
            Button(VmmPadButton.TouchPad, root, PrimitiveType.Cube, new Vector3(0f, 0.014f, 0.012f), new Vector3(0.05f, 0.004f, 0.03f), 2);

            // sticks (pivot + cap so they can tilt)
            _leftStickPivot = Pivot(root, "Stick Pivot L", new Vector3(-0.025f, 0.013f, -0.014f));
            _rightStickPivot = Pivot(root, "Stick Pivot R", new Vector3(0.025f, 0.013f, -0.014f));
            Button(VmmPadButton.L3, _leftStickPivot, PrimitiveType.Cylinder, new Vector3(0f, 0.006f, 0f), new Vector3(0.018f, 0.006f, 0.018f), 2);
            Button(VmmPadButton.R3, _rightStickPivot, PrimitiveType.Cylinder, new Vector3(0f, 0.006f, 0f), new Vector3(0.018f, 0.006f, 0.018f), 2);

            // face buttons
            var face = new Vector3(0.055f, 0.0145f, 0.012f);
            var faceScale = new Vector3(0.009f, 0.0025f, 0.009f);
            Button(VmmPadButton.Triangle, root, PrimitiveType.Cylinder, face + new Vector3(0f, 0f, 0.011f), faceScale, 1);
            Button(VmmPadButton.Cross, root, PrimitiveType.Cylinder, face + new Vector3(0f, 0f, -0.011f), faceScale, 1);
            Button(VmmPadButton.Square, root, PrimitiveType.Cylinder, face + new Vector3(-0.011f, 0f, 0f), faceScale, 1);
            Button(VmmPadButton.Circle, root, PrimitiveType.Cylinder, face + new Vector3(0.011f, 0f, 0f), faceScale, 1);

            // d-pad
            var dpad = new Vector3(-0.055f, 0.0145f, 0.012f);
            Button(VmmPadButton.DPadUp, root, PrimitiveType.Cube, dpad + new Vector3(0f, 0f, 0.0095f), new Vector3(0.007f, 0.004f, 0.009f), 1);
            Button(VmmPadButton.DPadDown, root, PrimitiveType.Cube, dpad + new Vector3(0f, 0f, -0.0095f), new Vector3(0.007f, 0.004f, 0.009f), 1);
            Button(VmmPadButton.DPadLeft, root, PrimitiveType.Cube, dpad + new Vector3(-0.0095f, 0f, 0f), new Vector3(0.009f, 0.004f, 0.007f), 1);
            Button(VmmPadButton.DPadRight, root, PrimitiveType.Cube, dpad + new Vector3(0.0095f, 0f, 0f), new Vector3(0.009f, 0.004f, 0.007f), 1);

            // shoulders / triggers
            Button(VmmPadButton.L1, root, PrimitiveType.Cube, new Vector3(-0.05f, 0.007f, 0.036f), new Vector3(0.032f, 0.008f, 0.01f), 1);
            Button(VmmPadButton.R1, root, PrimitiveType.Cube, new Vector3(0.05f, 0.007f, 0.036f), new Vector3(0.032f, 0.008f, 0.01f), 1);
            Button(VmmPadButton.L2, root, PrimitiveType.Cube, new Vector3(-0.05f, -0.004f, 0.044f), new Vector3(0.03f, 0.012f, 0.01f), 1);
            Button(VmmPadButton.R2, root, PrimitiveType.Cube, new Vector3(0.05f, -0.004f, 0.044f), new Vector3(0.03f, 0.012f, 0.01f), 1);

            // small buttons
            Button(VmmPadButton.Share, root, PrimitiveType.Cube, new Vector3(-0.034f, 0.0145f, 0.026f), new Vector3(0.005f, 0.003f, 0.009f), 1);
            Button(VmmPadButton.Options, root, PrimitiveType.Cube, new Vector3(0.034f, 0.0145f, 0.026f), new Vector3(0.005f, 0.003f, 0.009f), 1);
            Button(VmmPadButton.PS, root, PrimitiveType.Cylinder, new Vector3(0f, 0.0145f, -0.018f), new Vector3(0.008f, 0.002f, 0.008f), 1);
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

        protected override void OnDeviceUpdate(float dt)
        {
            if (InputSource == VmmPadInputSource.UnityInputSystem) PollUnityInputSystem();
            else SetInputStatus("入力元: ブループリント経由 (VMM ゲームパッド入力ノード)");

            for (var i = 0; i < ButtonCount; i++)
            {
                if (_buttonParts[i] != null) _buttonParts[i].Held = _pressed[i];
            }

            if (_leftStickPivot != null) _leftStickPivot.localRotation = Quaternion.Euler(_leftStick.y * StickTiltAngle, 0f, -_leftStick.x * StickTiltAngle);
            if (_rightStickPivot != null) _rightStickPivot.localRotation = Quaternion.Euler(_rightStick.y * StickTiltAngle, 0f, -_rightStick.x * StickTiltAngle);

            // Holding a stick counts as continuous input; so does moving it.
            if (_leftStick.magnitude > StickDeadZone || (_leftStick - _prevLeftStick).magnitude > 0.1f) _leftActivity = true;
            if (_rightStick.magnitude > StickDeadZone || (_rightStick - _prevRightStick).magnitude > 0.1f) _rightActivity = true;
            _prevLeftStick = _leftStick;
            _prevRightStick = _rightStick;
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
}
