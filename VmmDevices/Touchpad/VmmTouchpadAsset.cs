// VMM-style translucent touchpad.
// Default placement/size follows VMagicMirror (HidTransformController: pos (0.25, 0.98, 0.25), tilted toward the
// avatar and turned outward 30°, 15 cm square), so the whole hand rests on a slanted pad.
// Movement: "relative" (finger starts where it last touched, moves by mouse deltas) or "absolute"
// (VMM: the cursor position on the whole screen maps onto the pad).
using UnityEngine;
using Warudo.Core.Attributes;

namespace VmmDevices
{
    public enum VmmTouchpadMode
    {
        [Label("相対 (触れた位置からマウスの移動量で動く)")] Relative,
        [Label("絶対 (VMagicMirror と同じ: 画面上のカーソル位置)")] Absolute,
    }

    [AssetType(Id = "d64b7976-6f6e-4efa-b179-7013e5e9d068", Title = "VMM タッチパッド", Category = VmmConst.Category)]
    public class VmmTouchpadAsset : VmmDeviceAssetBase
    {
        [DataInput(200)]
        [Section("タッチパッド")]
        [Label("指の動かし方")]
        public VmmTouchpadMode Mode = VmmTouchpadMode.Relative;

        [DataInput(201)]
        [Label("幅 (m)")]
        [FloatSlider(0.04f, 0.3f, 0.005f)]
        public float PadWidth = 0.15f;

        [DataInput(202)]
        [Label("奥行き (m)")]
        [FloatSlider(0.03f, 0.3f, 0.005f)]
        public float PadDepth = 0.15f;

        [DataInput(203)]
        [Label("感度 (パッドの幅を横切るマウス移動量 px)")]
        [Description("相対モードのみ。小さいほど手がよく動きます。")]
        [HiddenIf(nameof(HideRelativeOptions))]
        [FloatSlider(100f, 4000f, 10f)]
        public float PixelsPerPadWidth = 1600f;

        [DataInput(204)]
        [HiddenIf(nameof(HideRelativeOptions))]
        [Label("指を離したとみなす秒数")]
        [Description("相対モードのみ。この時間マウスが止まると指が浮いた扱いになり、次の動きは新しいタッチとして始まります。")]
        [FloatSlider(0.1f, 3f, 0.05f)]
        public float LiftDelay = 0.6f;

        [DataInput(208)]
        [HiddenIf(nameof(HideRelativeOptions))]
        [Label("手を戻したらパッドの中央から始める")]
        [Description("相対モードのみ。手が一度でもパッドから離れたら(他のデバイスへ移る・手を下ろす・ハンドトラッキング)、次に手を置いた位置をパッドの中央として動き始めます。")]
        public bool ResetToCenterOnReturn = true;

        [DataInput(205)]
        [HiddenIf(nameof(HideRelativeOptions))]
        [Label("端で止まったら中央寄りに置き直す")]
        [Description("相対モードのみ。新しいタッチの開始時に指がパッドの端付近にあれば、中央寄りに置き直します。")]
        public bool RecenterFromEdge = true;

        [DataInput(206)]
        [Label("接地点の色")]
        public Color ContactColor = new Color(1f, 1f, 1f, 1f);

        [DataInput(207)]
        [Label("接地点の不透明度")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float ContactOpacity = 0.8f;

        protected bool HideRelativeOptions() => Mode == VmmTouchpadMode.Absolute;

        private const float PadThickness = 0.003f;
        private const float EdgeRatio = 0.7f;        // |pos| > 70% of half extent counts as "near the edge"
        private const float RecenterFactor = 0.5f;   // where the finger re-lands (fraction of current offset)
        private const float MaxPixelJump = 600f;     // ignore cursor warps
        private const float UsableArea = 0.95f;      // VMM: keep away from the very edge

        private Transform _contact;
        private VmmGlowPart _contactPart;

        private Vector2 _finger;          // local metres on the pad plane (x: right, y: forward)
        private bool _hasLastMouse;
        private int _lastX, _lastY;
        private float _lastMoveTime = -100f;
        private float _contactAlpha;

        /// <summary>Set by the hub every frame: is the right hand currently on this pad?</summary>
        public bool HandOnPad { get; set; }

        public bool IsPressed { get; private set; }

        /// <summary>Set by the hub: the character's rotation (relative mouse movement is interpreted in this frame).</summary>
        public Quaternion? ReferenceRotation { get; set; }

        // VMM refTouchpadPosition / refTouchpadRotation (60,30,0) converted to this pad's axes (surface = XZ, finger = +Z).
        protected override Vector3 DefaultLocalPosition => new Vector3(0.25f, 0.98f, 0.25f);
        protected override Vector3 DefaultLocalEuler => new Vector3(-30f, 30f, 0f);

        protected override int CurrentDataVersion => 2;

        protected override void MigrateFrom(int version)
        {
            if (version >= 2) return;
            if (Mathf.Approximately(PadWidth, 0.13f)) SetDataInput(nameof(PadWidth), 0.15f, true);
            if (Mathf.Approximately(PadDepth, 0.09f)) SetDataInput(nameof(PadDepth), 0.15f, true);
            if (Mathf.Approximately(PixelsPerPadWidth, 900f)) SetDataInput(nameof(PixelsPerPadWidth), 1600f, true);
        }

        protected override int LayoutHash()
        {
            unchecked
            {
                return PadWidth.GetHashCode() * 31 + PadDepth.GetHashCode();
            }
        }

        protected override void BuildModel(Transform root)
        {
            AddPart("Pad", root, PrimitiveType.Cube, Vector3.zero, Vector3.zero,
                new Vector3(PadWidth, PadThickness, PadDepth), 0);
            var mr = AddPart("Contact", root, PrimitiveType.Cylinder,
                new Vector3(0f, PadThickness * 0.5f + 0.0009f, 0f), Vector3.zero,
                new Vector3(0.012f, 0.0008f, 0.012f), 1, out _contactPart);
            _contact = mr.transform;
            ClampFinger();
        }

        protected override Color GetSlotColor(int slot)
        {
            if (slot == 1) return VmmMath.WithAlpha(ContactColor, ContactOpacity * _contactAlpha);
            return base.GetSlotColor(slot);
        }

        protected override int ExtraAppearanceHash() => ContactColor.GetHashCode() * 31 + ContactOpacity.GetHashCode();

        protected override void OnDeviceUpdate(float dt)
        {
            var target = HandOnPad ? 1f : 0f;
            _contactAlpha = Mathf.MoveTowards(_contactAlpha, target, dt / 0.2f);
            if (_contact != null)
            {
                _contact.localPosition = new Vector3(_finger.x, PadThickness * 0.5f + 0.0009f, _finger.y);
            }
        }

        // ---- API for the hub ----------------------------------------------------------------

        /// <summary>
        /// Feed a cursor event (absolute pixels + position normalised over all screens, y down).
        /// Returns true if the finger moved.
        /// </summary>
        public bool OnMouseMoved(int x, int y, Vector2 normalizedPosition)
        {
            var moved = _hasLastMouse && (x != _lastX || y != _lastY);
            var dx = x - _lastX;
            var dy = y - _lastY;
            var first = !_hasLastMouse;
            _hasLastMouse = true;
            _lastX = x;
            _lastY = y;

            if (Mode == VmmTouchpadMode.Absolute)
            {
                // VMM MousePositionProvider/TouchPadProvider: whole virtual screen -> pad, 95% of the area.
                _finger = new Vector2(
                    (normalizedPosition.x - 0.5f) * PadWidth * UsableArea,
                    (0.5f - normalizedPosition.y) * PadDepth * UsableArea);
                ClampFinger();
                return first || moved;
            }

            if (!moved) return false;
            if (Mathf.Abs(dx) + Mathf.Abs(dy) > MaxPixelJump) return false;

            var now = Time.time;
            if (now - _lastMoveTime > LiftDelay) BeginNewTouch();
            _lastMoveTime = now;

            var metresPerPixel = PadWidth / Mathf.Max(1f, PixelsPerPadWidth);
            // Screen Y grows downwards; moving the mouse "up" moves the finger away from the body (+forward).
            var delta = new Vector2(dx * metresPerPixel, -dy * metresPerPixel);
            if (ReferenceRotation.HasValue && Root != null)
            {
                // Express the movement in the character's frame, then project it onto the pad,
                // so rotating the pad does not rotate/invert the finger movement.
                var world = ReferenceRotation.Value * new Vector3(delta.x, 0f, delta.y);
                var local = Quaternion.Inverse(Root.rotation) * world;
                var planar = new Vector2(local.x, local.z);
                if (planar.sqrMagnitude > 1e-12f) delta = planar.normalized * delta.magnitude;
            }

            _finger += delta;
            ClampFinger();
            return true;
        }

        /// <summary>Called by the hub when the hand lands on the pad again after having left it.</summary>
        public void OnHandReturned()
        {
            if (Mode != VmmTouchpadMode.Relative || !ResetToCenterOnReturn) return;
            _finger = Vector2.zero;
            _lastMoveTime = Time.time; // this landing is the start of a new touch
        }

        public void SetPressed(bool pressed)
        {
            IsPressed = pressed;
            if (!pressed) return;
            if (_contactPart != null) _contactPart.Glow = 1f;
            if (Root != null) EmitTextEffect(FingerWorldPosition, Root.up, "Click");
        }

        /// <summary>World position of the fingertip on the pad surface.</summary>
        public Vector3 FingerWorldPosition
        {
            get
            {
                if (Root == null) return Vector3.zero;
                return Root.TransformPoint(new Vector3(_finger.x, PadThickness * 0.5f, _finger.y));
            }
        }

        private void BeginNewTouch()
        {
            if (!RecenterFromEdge) return;
            var hx = PadWidth * 0.5f;
            var hz = PadDepth * 0.5f;
            if (Mathf.Abs(_finger.x) > hx * EdgeRatio || Mathf.Abs(_finger.y) > hz * EdgeRatio)
            {
                _finger *= RecenterFactor;
            }
        }

        private void ClampFinger()
        {
            var hx = PadWidth * 0.5f * UsableArea;
            var hz = PadDepth * 0.5f * UsableArea;
            _finger.x = Mathf.Clamp(_finger.x, -hx, hx);
            _finger.y = Mathf.Clamp(_finger.y, -hz, hz);
        }
    }
}
