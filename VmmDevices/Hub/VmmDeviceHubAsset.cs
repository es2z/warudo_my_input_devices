// VmmDevices hub: per-hand state machine (port of VMagicMirror HandIKIntegrator behaviour).
//
//  Rest      : IK weight 0 -> the character's idle animation (standing pose) shows.
//  Keyboard  : wrist goes to the typed key (VMM TypingHandIKGenerator-like key down/up motion).
//  Touchpad  : right wrist follows the virtual finger on the pad (relative mouse movement).
//  Gamepad   : both wrists go to the floating gamepad's grips (the pad itself does not move).
//  Tracked   : MediaPipe sees the hand -> release the device, tracking has priority.
//
// IK is applied through Character > Body IK > Left/Right Hand (IkTarget = VmmHandTargetAsset, weights driven here).
// The stock "Pose Tracking - MediaPipe" blueprint multiplies those weights by (1 - handTracked), so tracking
// always wins without any blueprint change.
using System.Linq;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Warudo.Core;
using Warudo.Core.Attributes;
using Warudo.Core.Scenes;
using Warudo.Core.Server;
using Warudo.Core.Utils;
using Warudo.Plugins.Core.Assets.Character;
using Warudo.Plugins.Core.Events;
using Warudo.Plugins.Core.Nodes;
using Warudo.Plugins.MediaPipe.Assets;

namespace VmmDevices
{
    public enum VmmHandMode
    {
        Rest,
        Keyboard,
        Touchpad,
        Gamepad,
        Tracked,
    }

    [AssetType(Id = "8de5afa5-e776-4a7f-b9d8-a47b6c380350", Title = "VMM デバイス制御 (Hub)", Category = VmmConst.Category)]
    public class VmmDeviceHubAsset : Asset
    {
        private const string HandPoseRoot = "character-animation://resources/Animations/Handy Poses/";

        [Markdown(0)]
        public string Status = "「セットアップ」を押してください。";

        // ---- connections ---------------------------------------------------------------------

        [DataInput(10)]
        [Section("接続")]
        [Label("キャラクター")]
        public CharacterAsset Character;

        [DataInput(11)]
        [Label("MediaPipe トラッカー")]
        [Description("カメラに手が映ったら、デバイスから手を離してハンドトラッキングを優先します。")]
        public MediaPipeTrackerAsset Tracker;

        [DataInput(12)]
        [Label("キーボード")]
        public VmmKeyboardAsset Keyboard;

        [DataInput(13)]
        [Label("タッチパッド")]
        public VmmTouchpadAsset Touchpad;

        [DataInput(14)]
        [Label("ゲームパッド")]
        public VmmGamepadAsset Gamepad;

        [DataInput(15)]
        [Label("左手IKターゲット")]
        public VmmHandTargetAsset LeftHandTarget;

        [DataInput(16)]
        [Label("右手IKターゲット")]
        public VmmHandTargetAsset RightHandTarget;

        [Trigger(17)]
        [Label("セットアップ (自動設定)")]
        [Description("足りないデバイスと手のIKターゲットを作り、キャラクターの手IKのターゲットを VMM に切り替えます(他のターゲットが設定されていても上書きします)。")]
        public void Setup()
        {
            if (Scene == null) return;
            var errors = new StringBuilder();

            // Hand targets + character IK first: they are what makes the hands move.
            Step(errors, "参照の自動設定", () => AutoBindReferences(createMissingTargets: true, immediate: true));
            Step(errors, "キーボード", () => { if (Keyboard == null) SetRef(nameof(Keyboard), FindOrCreateDevice<VmmKeyboardAsset>("VMM キーボード")); });
            Step(errors, "タッチパッド", () => { if (Touchpad == null) SetRef(nameof(Touchpad), FindOrCreateDevice<VmmTouchpadAsset>("VMM タッチパッド")); });
            Step(errors, "ゲームパッド", () => { if (Gamepad == null) SetRef(nameof(Gamepad), FindOrCreateDevice<VmmGamepadAsset>("VMM ゲームパッド")); });
            Step(errors, "キャラクターの手IK", () =>
            {
                if (Character == null) throw new System.Exception("キャラクターが見つかりません。");
                ClaimLimb(Character.LeftHandIK, LeftHandTarget, force: true);
                ClaimLimb(Character.RightHandIK, RightHandTarget, force: true);
            });

            Context.Service?.BroadcastOpenedScene();
            if (errors.Length == 0)
            {
                Context.Service?.Toast(ToastSeverity.Success, "VMM Devices", "セットアップしました。");
            }
            else
            {
                Context.Service?.Toast(ToastSeverity.Error, "VMM Devices", "セットアップの一部に失敗しました。", errors.ToString());
            }
        }

        private static void Step(StringBuilder errors, string name, System.Action action)
        {
            try
            {
                action();
            }
            catch (System.Exception e)
            {
                errors.Append(name).Append(": ").Append(e.Message).Append('\n');
                Log.UserError("VMM Devices: Setup step failed: " + name, e);
            }
        }

        // ---- timing --------------------------------------------------------------------------

        [DataInput(30)]
        [Section("タイミング")]
        [Label("無操作で手を下ろすまでの秒数")]
        [FloatSlider(1f, 60f, 0.5f)]
        public float IdleTimeout = 10.5f;

        [DataInput(31)]
        [Label("手を下ろすのにかける秒数")]
        [FloatSlider(0.1f, 5f, 0.05f)]
        public float HandDownDuration = 2f;

        [DataInput(32)]
        [Label("手を伸ばすのにかける秒数")]
        [FloatSlider(0.05f, 2f, 0.05f)]
        public float HandUpDuration = 0.4f;

        [DataInput(33)]
        [Label("デバイス間の移動にかける秒数")]
        [FloatSlider(0.05f, 1f, 0.01f)]
        public float SwitchBlendDuration = 0.25f;

        [DataInput(34)]
        [Label("デバイス切り替えのクールダウン (秒)")]
        [FloatSlider(0f, 1f, 0.05f)]
        public float SwitchCooldown = 0.3f;

        [DataInput(35)]
        [Label("ハンドトラッキングを優先する")]
        public bool PrioritizeHandTracking = true;

        // ---- hand tracking noise ---------------------------------------------------------------

        [DataInput(36)]
        [Section("ハンドトラッキングの誤検出対策")]
        [Label("手を検出してから切り替えるまでの秒数")]
        [Description("この秒数続けて手が検出されたときだけ、ハンドトラッキングに切り替えます。デバイスを操作していないときも含めて、一瞬の誤検出を無視します (そのぶん反応が遅れます)。MediaPipe トラッカーは手を 1 フレーム見つけただけでも 0.2 秒間「検出中」にするので、0.2 以下では一瞬の誤検出を防げません。0.3〜0.5 がおすすめです。ポーズトラッキングのブループリントの「Floatの切り替え」ノードにも自動で反映します。")]
        [FloatSlider(0f, 1.5f, 0.01f)]
        public float HandTrackingConfirmTime = 0.35f;

        [DataInput(37)]
        [Label("短い検出のあとはデバイスに戻す (秒)")]
        [Description("ハンドトラッキングがこの秒数より短く終わったら、誤検出とみなして元のデバイスに手を戻します。0 にすると、VMagicMirror と同じく手を下ろします。")]
        [FloatSlider(0f, 5f, 0.1f)]
        public float ShortTrackingReturn = 1.5f;

        [DataInput(38)]
        [Label("トラッキング中の腕のなめらかさ (スムーズ時間)")]
        [Description("ポーズトラッキングのブループリントにある「スムーズ回転リスト」ノードの値です (Warudo の標準は 0.4)。大きくすると手の位置の一瞬のブレが減り、動きは遅れます。ブループリントに自動で反映します。")]
        [FloatSlider(0f, 3f, 0.05f)]
        public float TrackingSmoothTime = 1f;

        [Trigger(39)]
        [Label("ポーズトラッキングのブループリントに反映する")]
        [Description("上の 2 つの値は変更時とシーン読み込み時に自動で反映されます。反映先を確認したいときや、ブループリントを作り直したときに押してください。「手を検出してから切り替えるまでの秒数」は「Floatの切り替え」ノードの「Trueへの移行遅延」に、「腕のなめらかさ」は「スムーズ回転リスト」の「スムーズ時間」に書き込まれます。")]
        public void ApplyTrackingNoiseSettings()
        {
            try
            {
                var (switches, smoothers) = WriteTrackingNoiseSettings();
                if (switches + smoothers > 0)
                    Context.Service?.Toast(ToastSeverity.Success, "VMM Devices",
                        $"ポーズトラッキングに反映しました (検出の遅延 {switches} か所、スムーズ時間 {smoothers} か所)。シーンを保存してください。");
                else
                    Context.Service?.Toast(ToastSeverity.Warning, "VMM Devices",
                        "反映先が見つかりませんでした。ブループリント「ポーズトラッキング - MediaPipe」が必要です。");
            }
            catch (System.Exception e)
            {
                Log.Error("VMM Devices: could not apply tracking noise settings", e);
                Context.Service?.Toast(ToastSeverity.Error, "VMM Devices", "ブループリントへの反映に失敗しました。", e.Message);
            }
        }

        // ---- IK ------------------------------------------------------------------------------

        [DataInput(50)]
        [Section("IK")]
        [Label("位置ウェイト")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float MaxPositionWeight = 1f;

        [DataInput(51)]
        [Label("回転ウェイト")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float MaxRotationWeight = 1f;

        // ---- finger poses --------------------------------------------------------------------

        [DataInput(60)]
        [Section("指のポーズ")]
        [Label("デバイスに合わせて指のポーズを切り替える")]
        public bool ApplyHandPoses = true;

        [DataInput(61)]
        [Label("キーボード")]
        [AutoCompleteResource("CharacterHandPose")]
        public string KeyboardHandPose = HandPoseRoot + "Idle";

        [DataInput(62)]
        [Label("タッチパッド")]
        [AutoCompleteResource("CharacterHandPose")]
        public string TouchpadHandPose = HandPoseRoot + "Idle";

        [DataInput(63)]
        [Label("ゲームパッド")]
        [AutoCompleteResource("CharacterHandPose")]
        public string GamepadHandPose = HandPoseRoot + "Hold 1";

        // ---- typing / touchpad / gamepad tuning ----------------------------------------------

        [DataInput(70)]
        [Section("手の位置の調整")]
        [Label("手首から指先までの長さ (m)")]
        [FloatSlider(0f, 0.3f, 0.005f)]
        public float HandToTipLength = 0.12f;

        [DataInput(71)]
        [Label("キーボード上の手の高さ (m)")]
        [FloatSlider(0f, 0.15f, 0.005f)]
        public float KeyboardHandHeight = 0.03f;

        [DataInput(72)]
        [Label("打鍵後に手を浮かせる高さ (m)")]
        [FloatSlider(0f, 0.1f, 0.005f)]
        public float KeyUpLift = 0.02f;

        [DataInput(73)]
        [Label("打鍵モーションの秒数")]
        [FloatSlider(0.03f, 0.5f, 0.01f)]
        public float KeyMotionDuration = 0.12f;

        [DataInput(74)]
        [Label("キーボード: 左手の回転補正")]
        public Vector3 KeyboardLeftRotationOffset = Vector3.zero;

        [DataInput(75)]
        [Label("キーボード: 右手の回転補正")]
        public Vector3 KeyboardRightRotationOffset = Vector3.zero;

        [DataInput(76)]
        [Label("タッチパッド上の手の高さ (m)")]
        [FloatSlider(0f, 0.15f, 0.005f)]
        public float TouchpadHandHeight = 0.03f;

        [DataInput(77)]
        [Label("クリック時に手を下げる量 (m)")]
        [FloatSlider(0f, 0.03f, 0.001f)]
        public float ClickDip = 0.006f;

        [DataInput(78)]
        [Label("タッチパッド: 右手の回転補正")]
        public Vector3 TouchpadRotationOffset = Vector3.zero;

        [DataInput(79)]
        [Label("タッチパッドの指への追従速度")]
        [FloatSlider(1f, 40f, 0.5f)]
        public float TouchpadFollowSpeed = 12f;

        [DataInput(80)]
        [Label("ボタンを押したときに手を下げる量 (m)")]
        [FloatSlider(0f, 0.03f, 0.001f)]
        public float GamepadButtonDip = 0.01f;

        [DataInput(81)]
        [Label("タッチパッド: 手首を腕の向きに合わせる (0=パッドの向き / 1=腕の向き)")]
        [Description("0 は VMagicMirror と同じで、手のひら全体がパッドの面に沿います。パッドを大きく回して腕がねじれるときは値を上げてください。")]
        [FloatSlider(0f, 1f, 0.05f)]
        public float TouchpadWristFollowArm = 0f;

        [DataInput(82)]
        [Label("キーボード: 手首を腕の向きに合わせる (0=キーの向き / 1=腕の向き)")]
        [Description("0 は VMagicMirror と同じ (キーの向きに指を揃える)。")]
        [FloatSlider(0f, 1f, 0.05f)]
        public float KeyboardWristFollowArm = 0f;

        // ---- elbows (VMagicMirror ElbowMotionModifier) ---------------------------------------

        [DataInput(84)]
        [Section("肘 (VMagicMirror の肘の寄せ)")]
        [Label("肘を寄せる強さ")]
        [Description("腰の横に置いた目標へ肘を引き寄せます。肩や肘が上がりすぎるときは強くしてください (VMM の既定は 0.3)。")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float ElbowHintWeight = 0.3f;

        [DataInput(85)]
        [Label("腰の幅 (m)")]
        [FloatSlider(0.05f, 0.6f, 0.01f)]
        public float WaistWidth = 0.3f;

        [DataInput(86)]
        [Label("肘の目標の前後位置 (m, マイナスで後ろ)")]
        [FloatSlider(-0.3f, 0.3f, 0.005f)]
        public float ElbowHintForward = -0.02f;

        [DataInput(87)]
        [Label("ゲームパッドを持つときの肘の開き (倍)")]
        [FloatSlider(1f, 3f, 0.05f)]
        public float GamepadElbowWidthFactor = 2f;

        [Trigger(88)]
        [Label("デバイスを VMagicMirror の基準位置に並べ直す")]
        [Description("キーボード・タッチパッド・ゲームパッドを、キャラクターの体格に合わせた VMM と同じ位置・角度に置き直します。")]
        public void ArrangeDevices()
        {
            Keyboard?.PlaceInFrontOfCharacter();
            Touchpad?.PlaceInFrontOfCharacter();
            Gamepad?.PlaceInFrontOfCharacter();
        }

        // ---- body steadiness (VMagicMirror sets the FBBIK arm pull to 0.1) ------------------------

        [DataInput(89)]
        [Section("体の揺れ")]
        [Label("デバイス操作中の体の安定度 (0=Warudo 標準 / 1=手の動きで体が動かない)")]
        [Description("手の IK が体を引っ張る強さ (FBBIK の腕の Pull・Reach・体の引っ張り) を弱め、背骨を硬くします。デバイスを操作している手にだけ効きます。手がデバイスに届かなくなったら下げてください。VMagicMirror は 0.9 くらいに相当します。")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float BodyStability = 0.8f;

        // Bumped when defaults change, so values saved with old defaults can be upgraded.
        [DataInput(998)]
        [Hidden]
        public int DataVersion;

        // Persisted so a hand pose we enabled is turned off again after a scene reload / hot reload.
        [DataInput(90)]
        [Hidden]
        public bool LeftHandPoseOwned;

        [DataInput(91)]
        [Hidden]
        public bool RightHandPoseOwned;

        // ---- runtime state -------------------------------------------------------------------

        private sealed class HandState
        {
            public bool IsLeft;
            public VmmHandMode Mode = VmmHandMode.Rest;
            public float SwitchTime = -100f;
            public float LastInputTime = -100f;
            public bool Lowering;

            // hand tracking debounce
            public float TrackedSince = -1f;
            public float TrackingStart = -100f;
            public VmmHandMode ModeBeforeTracking = VmmHandMode.Rest;
            public float RawWeight;
            public bool BlendFromPrev;
            public Vector3 PrevPos;
            public Quaternion PrevRot = Quaternion.identity;
            public Vector3 OutPos;
            public Quaternion OutRot = Quaternion.identity;

            // keyboard
            public string CurrentKey;
            public VmmKeyboardAsset.KeyInfo RestKey; // last key the hand went to (pose is refreshed from it)
            public bool RestKeyDown;
            public Vector3 TypeFrom, TypeTo, TypePos;
            public Quaternion TypeFromRot = Quaternion.identity, TypeToRot = Quaternion.identity, TypeRot = Quaternion.identity;
            public float TypeStart = -100f;
            public bool TypeIsDown;
            public bool TypeHop;

            // touchpad
            public Vector3 PadPos;
            public Quaternion PadRot = Quaternion.identity;

            // gamepad
            public float ThumbDip;

            // elbow shape (smoothed keyboard sliders)
            public float ElbowHeight;
            public float ShoulderOpen;

            // finger pose bookkeeping
            public string AppliedPose;
            public bool AppliedPoseEnabled;
            public bool PoseStateLoaded;
        }

        private readonly HandState _left = new HandState { IsLeft = true };
        private readonly HandState _right = new HandState { IsLeft = false };
        private float _externalLeftTrackedUntil = -1f;
        private float _externalRightTrackedUntil = -1f;
        private float _statusTimer;
        private float _autoBindTimer;
        private bool _autoCreatedTargets;
        private string _lastStatus;
        private int _keyEvents;
        private int _mouseEvents;

        private bool IsKeyboardUsable => Keyboard != null && Keyboard.IsUsable;
        private bool IsTouchpadUsable => Touchpad != null && Touchpad.IsUsable;
        private bool IsGamepadUsable => Gamepad != null && Gamepad.IsUsable;

        private static bool IsDevice(VmmHandMode m) =>
            m == VmmHandMode.Keyboard || m == VmmHandMode.Touchpad || m == VmmHandMode.Gamepad;

        // ---- lifecycle -----------------------------------------------------------------------

        protected override void OnCreate()
        {
            base.OnCreate();
            Subscribe<KeystrokePressedEvent>(OnKeyPressed);
            Subscribe<KeystrokeReleasedEvent>(OnKeyReleased);
            Subscribe<MouseMovedEvent>(OnMouseMoved);
            Subscribe<MousePressedEvent>(_ => OnMouseButton(true));
            Subscribe<MouseReleasedEvent>(_ => OnMouseButton(false));
            WatchAll(new[] { nameof(HandTrackingConfirmTime), nameof(TrackingSmoothTime) }, SyncTrackingNoiseSettings);
            SetActive(true);
        }

        protected override void OnDestroy()
        {
            ReleaseCharacter();
            RestoreBodyStability();
            DestroyBendGoals();
            base.OnDestroy();
        }

        public override void OnPreUpdate()
        {
            base.OnPreUpdate();
            if (!Active) return;

            var now = Time.time;
            var dt = Time.deltaTime;

            if (DataVersion < 2) MigrateFrom(DataVersion);

            _autoBindTimer -= dt;
            if (_autoBindTimer <= 0f)
            {
                _autoBindTimer = 1f;
                try
                {
                    AutoBindReferences(createMissingTargets: !_autoCreatedTargets, immediate: false);
                    _autoCreatedTargets = true;
                }
                catch (System.Exception e)
                {
                    Log.Error("VMM Devices: auto-bind failed", e);
                }
            }

            if (!_trackingSynced)
            {
                _trackingSyncTimer -= dt;
                if (_trackingSyncTimer <= 0f)
                {
                    _trackingSynced = true;
                    SyncTrackingNoiseSettings();
                }
            }

            UpdateTracking(_left, now);
            UpdateTracking(_right, now);
            PollGamepad(now);

            UpdateHand(_left, now, dt);
            UpdateHand(_right, now, dt);

            ApplyToCharacter(_left);
            ApplyToCharacter(_right);

            if (Touchpad != null)
            {
                Touchpad.HandOnPad = _right.Mode == VmmHandMode.Touchpad && _right.RawWeight > 0.05f;
                // Mouse right/up = the character's right/forward, whatever way the pad is rotated.
                Touchpad.ReferenceRotation = Character != null && Character.Active && Character.GameObject != null
                    ? Character.GameObject.transform.rotation
                    : (Quaternion?)null;
            }

            UpdateStatus(dt);
        }

        /// <summary>Upgrade values that were saved with older defaults (only if the user never changed them).</summary>
        private void MigrateFrom(int version)
        {
            if (version < 2)
            {
                // v1 -> v2: VMagicMirror-like touchpad/keyboard hands (open hand, wrist along the device).
                if (TouchpadHandPose == HandPoseRoot + "Point 1") SetDataInput(nameof(TouchpadHandPose), HandPoseRoot + "Idle", true);
                if (Mathf.Approximately(TouchpadWristFollowArm, 1f)) SetDataInput(nameof(TouchpadWristFollowArm), 0f, true);
                if (Mathf.Approximately(KeyboardWristFollowArm, 0.5f)) SetDataInput(nameof(KeyboardWristFollowArm), 0f, true);
            }

            SetDataInput(nameof(DataVersion), 2, true);
        }

        public override void OnUserAddToScene()
        {
            base.OnUserAddToScene();
            DataVersion = 2;
        }

        public override void OnPostUpdate()
        {
            base.OnPostUpdate();
            if (!Active) return;
            // After every Update (incl. CharacterAsset.UpdateLimbIK and the tracking blueprints), before the IK solve.
            ApplyElbowHints(Time.deltaTime);
            ApplyBodyStability();
        }

        // ---- body steadiness: keep the hand IK from dragging the torso around ------------------

        // Warudo never writes these FBBIK settings after creating the solver, so we scale them while a hand
        // is on a device and put the captured originals back otherwise.
        private RootMotion.FinalIK.FullBodyBipedIK _stabilityIk;
        private float _origLeftPull, _origRightPull, _origLeftReach, _origRightReach;
        private float _origPullBodyVertical, _origPullBodyHorizontal, _origSpineStiffness;

        private float DeviceIkWeight(HandState hand) =>
            IsDevice(hand.Mode) && OwnedLimb(hand) != null ? Mathf.SmoothStep(0f, 1f, hand.RawWeight) : 0f;

        private void ApplyBodyStability()
        {
            var ik = Character != null && Character.Active ? Character.FullBodyBipedIK : null;
            if (ik != _stabilityIk)
            {
                RestoreBodyStability();
                _stabilityIk = ik;
                if (ik == null) return;
                var s = ik.solver;
                _origLeftPull = s.leftArmChain.pull;
                _origRightPull = s.rightArmChain.pull;
                _origLeftReach = s.leftArmChain.reach;
                _origRightReach = s.rightArmChain.reach;
                _origPullBodyVertical = s.pullBodyVertical;
                _origPullBodyHorizontal = s.pullBodyHorizontal;
                _origSpineStiffness = s.spineStiffness;
            }

            if (ik == null) return;
            var solver = ik.solver;
            var amount = Mathf.Clamp01(BodyStability);
            var l = amount * DeviceIkWeight(_left);
            var r = amount * DeviceIkWeight(_right);
            var both = Mathf.Max(l, r);

            solver.leftArmChain.pull = _origLeftPull * (1f - l);
            solver.leftArmChain.reach = _origLeftReach * (1f - l);
            solver.rightArmChain.pull = _origRightPull * (1f - r);
            solver.rightArmChain.reach = _origRightReach * (1f - r);
            solver.pullBodyVertical = _origPullBodyVertical * (1f - both);
            solver.pullBodyHorizontal = _origPullBodyHorizontal * (1f - both);
            solver.spineStiffness = Mathf.Lerp(_origSpineStiffness, Mathf.Max(_origSpineStiffness, 1f), both);
        }

        private void RestoreBodyStability()
        {
            var ik = _stabilityIk;
            _stabilityIk = null;
            if (ik == null) return; // also covers a destroyed component (Unity null)
            try
            {
                var s = ik.solver;
                s.leftArmChain.pull = _origLeftPull;
                s.rightArmChain.pull = _origRightPull;
                s.leftArmChain.reach = _origLeftReach;
                s.rightArmChain.reach = _origRightReach;
                s.pullBodyVertical = _origPullBodyVertical;
                s.pullBodyHorizontal = _origPullBodyHorizontal;
                s.spineStiffness = _origSpineStiffness;
            }
            catch (System.Exception e)
            {
                Log.Error("VMM Devices: could not restore FBBIK settings", e);
            }
        }

        // ---- elbows: port of VMagicMirror ElbowMotionModifier ---------------------------------

        private const float ElbowHeightRange = 0.3f; // metres of elbow-goal travel for slider ±1

        private Transform _leftBendGoal;
        private Transform _rightBendGoal;
        private float _leftElbowWidthFactor = 1f;
        private float _rightElbowWidthFactor = 1f;

        private void ApplyElbowHints(float dt)
        {
            if (Character == null || !Character.Active) return;
            var ik = Character.FullBodyBipedIK;
            var animator = Character.Animator;
            if (ik == null || animator == null) return;
            var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            if (spine == null) return;

            _leftBendGoal = EnsureBendGoal(_leftBendGoal, spine, "VMM Left Elbow Goal");
            _rightBendGoal = EnsureBendGoal(_rightBendGoal, spine, "VMM Right Elbow Goal");
            ApplyElbowHint(_left, Character.LeftHandIK, ik.solver.leftArmChain, _leftBendGoal, ref _leftElbowWidthFactor, dt);
            ApplyElbowHint(_right, Character.RightHandIK, ik.solver.rightArmChain, _rightBendGoal, ref _rightElbowWidthFactor, dt);
        }

        private static Transform EnsureBendGoal(Transform goal, Transform spine, string name)
        {
            if (goal == null) goal = new GameObject(name).transform;
            if (goal.parent != spine)
            {
                goal.SetParent(spine, false);
                goal.localRotation = Quaternion.identity;
            }

            return goal;
        }

        private void ApplyElbowHint(HandState hand, CharacterAsset.LimbIKData limb, RootMotion.FinalIK.FBIKChain chain,
            Transform goal, ref float widthFactor, float dt)
        {
            if (limb == null || chain == null || OwnedLimb(hand) == null) return;
            if (limb.BendGoalTarget.IsNonNullAndActive()) return; // an elbow target set on the character wins

            // VMM: elbows open wider while holding the gamepad.
            var targetFactor = hand.Mode == VmmHandMode.Gamepad ? GamepadElbowWidthFactor : 1f;
            widthFactor = Mathf.Lerp(widthFactor, targetFactor, VmmMath.Damp(6f, dt));

            // Keyboard-specific arm shape (VMM キーボード > 打つときの手と腕): move the elbow goal up/down and in/out.
            var onKeyboard = hand.Mode == VmmHandMode.Keyboard && Keyboard != null;
            var k = VmmMath.Damp(6f, dt);
            hand.ElbowHeight = Mathf.Lerp(hand.ElbowHeight, onKeyboard ? Keyboard.ElbowHeight : 0f, k);
            hand.ShoulderOpen = Mathf.Lerp(hand.ShoulderOpen, onKeyboard ? Keyboard.ShoulderOpen : 0f, k);

            // Spine-local, i.e. beside the waist and slightly behind it (VMM bendGoalZOffset).
            var side = hand.IsLeft ? -1f : 1f;
            var width = WaistWidth * 0.5f * widthFactor * Mathf.Max(0.1f, 1f + hand.ShoulderOpen * 0.8f);
            goal.localPosition = new Vector3(side * width, hand.ElbowHeight * ElbowHeightRange, ElbowHintForward);
            chain.bendConstraint.bendGoal = goal;

            // The further the sliders are from 0, the more the elbow follows the goal (0 = unchanged behaviour).
            var adjust = Mathf.Clamp01(Mathf.Max(Mathf.Abs(hand.ElbowHeight), Mathf.Abs(hand.ShoulderOpen)));
            var weight = ElbowHintWeight + (1f - ElbowHintWeight) * 0.6f * adjust;
            chain.bendConstraint.weight = weight * Mathf.SmoothStep(0f, 1f, hand.RawWeight);
        }

        private void DestroyBendGoals()
        {
            if (_leftBendGoal != null) Object.Destroy(_leftBendGoal.gameObject);
            if (_rightBendGoal != null) Object.Destroy(_rightBendGoal.gameObject);
            _leftBendGoal = null;
            _rightBendGoal = null;
        }

        // ---- public API (nodes) --------------------------------------------------------------

        /// <summary>Report hand tracking from another tracker (keeps the flag for 0.3 s).</summary>
        public void ReportHandTracked(bool left, bool right)
        {
            var until = Time.time + 0.3f;
            if (left) _externalLeftTrackedUntil = until;
            if (right) _externalRightTrackedUntil = until;
        }

        // ---- input events --------------------------------------------------------------------

        private void OnKeyPressed(KeystrokePressedEvent e)
        {
            _keyEvents++;
            if (!IsKeyboardUsable) return;
            var name = Keyboard.ResolveKeyDown(e.Keystroke);
            if (!Keyboard.TryGetKey(name, out var key)) return;

            Keyboard.Flash(key);
            var hand = key.IsLeftHand ? _left : _right;
            var wasKeyboard = hand.Mode == VmmHandMode.Keyboard;
            if (!Request(hand, VmmHandMode.Keyboard, Time.time)) return;
            StartKeyMotion(hand, key, true, !wasKeyboard);
        }

        private void OnKeyReleased(KeystrokeReleasedEvent e)
        {
            if (!IsKeyboardUsable) return;
            var name = Keyboard.ResolveKeyUp(e.Keystroke);
            if (!Keyboard.TryGetKey(name, out var key)) return;

            var hand = key.IsLeftHand ? _left : _right;
            if (hand.Mode != VmmHandMode.Keyboard || hand.CurrentKey != name) return;
            Request(hand, VmmHandMode.Keyboard, Time.time); // refresh idle timer
            StartKeyMotion(hand, key, false, false);
        }

        private void OnMouseMoved(MouseMovedEvent e)
        {
            _mouseEvents++;
            if (!IsTouchpadUsable) return;
            if (!Touchpad.OnMouseMoved(e.X, e.Y, e.RelativePosition)) return;
            EngageTouchpad();
        }

        private void OnMouseButton(bool pressed)
        {
            if (!IsTouchpadUsable) return;
            Touchpad.SetPressed(pressed);
            EngageTouchpad();
        }

        private void EngageTouchpad()
        {
            // "Left the pad" = was on another device / resting / tracked, or already lowering after the idle timeout.
            var wasOnPad = _right.Mode == VmmHandMode.Touchpad && !_right.Lowering;
            if (Request(_right, VmmHandMode.Touchpad, Time.time) && !wasOnPad)
            {
                Touchpad.OnHandReturned(); // relative mode: the landing point becomes the pad centre
                ComputePadPose(out _right.PadPos, out _right.PadRot);
            }
        }

        private void PollGamepad(float now)
        {
            if (!IsGamepadUsable) return;
            Gamepad.ConsumeActivity(out var l, out var r);
            if (!l && !r) return;
            // Holding a controller is a two-handed action: any input brings both hands to the pad.
            Request(_left, VmmHandMode.Gamepad, now);
            Request(_right, VmmHandMode.Gamepad, now);
        }

        // ---- state machine -------------------------------------------------------------------

        /// <summary>
        /// Writes the confirm time into the "is hand tracked" Switch Float nodes as their to-true delay (a delayed
        /// tween is cancelled when the condition flips back, so blips shorter than the delay never move the arm),
        /// and the smoothing into the rotation smoothing of the same blueprints.
        /// </summary>
        private (int switches, int smoothers) WriteTrackingNoiseSettings()
        {
            var scene = Scene ?? Context.OpenedScene;
            if (scene == null) return (0, 0);
            int switches = 0, smoothers = 0;
            foreach (var graph in scene.GetGraphs().Values.ToList())
            {
                var touched = false;
                foreach (var node in graph.GetNodes().Values.OfType<SwitchFloatNode>().ToList())
                {
                    var inputs = graph.GetInputDataConnections(node);
                    if (inputs == null || !inputs.TryGetValue(nameof(SwitchFloatNode.Condition), out var list) || list.Count == 0) continue;
                    var port = list[0].OutputPort.Key;
                    if (port != "IsLeftHandTracked" && port != "IsRightHandTracked") continue;
                    var delay = Mathf.Max(0f, HandTrackingConfirmTime);
                    if (!Mathf.Approximately(node.ToTrueTransitionDelay, delay))
                        node.SetDataInput(nameof(SwitchFloatNode.ToTrueTransitionDelay), delay, true);
                    switches++;
                    touched = true;
                }

                if (!touched) continue;
                foreach (var node in graph.GetNodes().Values.OfType<SmoothRotationListNode>().ToList())
                {
                    var smooth = Mathf.Max(0f, TrackingSmoothTime);
                    if (!Mathf.Approximately(node.SmoothTime, smooth))
                        node.SetDataInput(nameof(SmoothRotationListNode.SmoothTime), smooth, true);
                    smoothers++;
                }
            }

            return (switches, smoothers);
        }

        /// <summary>Keep the pose-tracking blueprint in step with the hub (on change and once after loading).</summary>
        private void SyncTrackingNoiseSettings()
        {
            try
            {
                WriteTrackingNoiseSettings();
            }
            catch (System.Exception e)
            {
                Log.Error("VMM Devices: could not sync tracking noise settings", e);
            }
        }

        private float _trackingSyncTimer = 2f;
        private bool _trackingSynced;

        private bool IsHandTracked(bool left, float now)
        {
            if (!PrioritizeHandTracking) return false;
            var external = left ? _externalLeftTrackedUntil : _externalRightTrackedUntil;
            if (external > now) return true;
            if (Tracker == null || !Tracker.Active) return false;
            return left ? Tracker.IsLeftHandTracked : Tracker.IsRightHandTracked;
        }

        private void UpdateTracking(HandState hand, float now)
        {
            // Debounce: the hand must be seen continuously for HandTrackingConfirmTime before we let go of a device.
            var raw = IsHandTracked(hand.IsLeft, now);
            if (!raw) hand.TrackedSince = -1f;
            else if (hand.TrackedSince < 0f) hand.TrackedSince = now;
            var confirmed = raw && now - hand.TrackedSince >= Mathf.Max(0f, HandTrackingConfirmTime);

            if (confirmed && hand.Mode != VmmHandMode.Tracked)
            {
                hand.ModeBeforeTracking = IsDevice(hand.Mode) && !hand.Lowering ? hand.Mode : VmmHandMode.Rest;
                hand.TrackingStart = now;
                SetMode(hand, VmmHandMode.Tracked, now);
            }
            else if (!raw && hand.Mode == VmmHandMode.Tracked)
            {
                // A short burst of tracking was most likely a false detection: put the hand back on its device.
                var back = hand.ModeBeforeTracking;
                var shortBurst = ShortTrackingReturn > 0f && now - hand.TrackingStart < ShortTrackingReturn;
                SetMode(hand, shortBurst && IsDevice(back) ? back : VmmHandMode.Rest, now);
            }
        }

        /// <summary>A device wants this hand. Mirrors VMM CanChangeState/CheckCoolDown.</summary>
        private bool Request(HandState hand, VmmHandMode mode, float now)
        {
            if (hand.Mode == VmmHandMode.Tracked) return false; // tracking has priority
            if (hand.Mode == mode)
            {
                hand.LastInputTime = now;
                hand.Lowering = false;
                return true;
            }

            if (IsDevice(hand.Mode) && hand.RawWeight > 0.01f && now - hand.SwitchTime < SwitchCooldown) return false;

            SetMode(hand, mode, now);
            hand.LastInputTime = now;
            return true;
        }

        private void SetMode(HandState hand, VmmHandMode mode, float now)
        {
            hand.BlendFromPrev = IsDevice(hand.Mode) && IsDevice(mode) && hand.RawWeight > 0.01f;
            hand.PrevPos = hand.OutPos;
            hand.PrevRot = hand.OutRot;
            hand.Mode = mode;
            hand.SwitchTime = now;
            hand.Lowering = false;
            if (mode != VmmHandMode.Keyboard) hand.CurrentKey = null;
        }

        private void UpdateHand(HandState hand, float now, float dt)
        {
            if (IsDevice(hand.Mode) && !hand.Lowering && IdleTimeout > 0f && now - hand.LastInputTime > IdleTimeout)
            {
                hand.Lowering = true;
            }

            var pos = hand.OutPos;
            var rot = hand.OutRot;
            switch (hand.Mode)
            {
                case VmmHandMode.Keyboard:
                    if (IsKeyboardUsable)
                    {
                        EvaluateTyping(hand, now);
                        pos = hand.TypePos;
                        rot = hand.TypeRot;
                    }
                    else hand.Lowering = true;

                    break;
                case VmmHandMode.Touchpad:
                    if (IsTouchpadUsable)
                    {
                        ComputePadPose(out var padTarget, out var padRot);
                        var k = VmmMath.Damp(TouchpadFollowSpeed, dt);
                        hand.PadPos = Vector3.Lerp(hand.PadPos, padTarget, k);
                        hand.PadRot = Quaternion.Slerp(hand.PadRot, padRot, k);
                        pos = hand.PadPos;
                        rot = hand.PadRot;
                    }
                    else hand.Lowering = true;

                    break;
                case VmmHandMode.Gamepad:
                    if (IsGamepadUsable)
                    {
                        Gamepad.GetGripPose(hand.IsLeft, out pos, out rot);
                        var held = Gamepad.IsThumbButtonHeld(hand.IsLeft) ? 1f : 0f;
                        hand.ThumbDip = Mathf.Lerp(hand.ThumbDip, held, VmmMath.Damp(8f, dt));
                        pos -= Gamepad.Up * (GamepadButtonDip * hand.ThumbDip);
                    }
                    else hand.Lowering = true;

                    break;
            }

            if (hand.BlendFromPrev && now - hand.SwitchTime < SwitchBlendDuration)
            {
                var t = VmmMath.CubicEase((now - hand.SwitchTime) / Mathf.Max(0.01f, SwitchBlendDuration));
                pos = Vector3.Lerp(hand.PrevPos, pos, t);
                rot = Quaternion.Slerp(hand.PrevRot, rot, t);
            }

            hand.OutPos = pos;
            hand.OutRot = rot;

            var target = IsDevice(hand.Mode) && !hand.Lowering ? 1f : 0f;
            var duration = target > hand.RawWeight
                ? HandUpDuration
                : hand.Lowering ? HandDownDuration : SwitchBlendDuration;
            hand.RawWeight = Mathf.MoveTowards(hand.RawWeight, target, dt / Mathf.Max(0.01f, duration));

            if (hand.Lowering && hand.RawWeight <= 0f) SetMode(hand, VmmHandMode.Rest, now);
        }

        // ---- keyboard motion -----------------------------------------------------------------

        /// <summary>Hand pose for a key: the key's own pose pulled toward the home position by the keyboard's stability.</summary>
        private void ComputeKeyPose(HandState hand, VmmKeyboardAsset.KeyInfo key, out Vector3 pos, out Quaternion rot)
        {
            ComputeRawKeyPose(hand, key, out pos, out rot);
            var stay = Mathf.Clamp01(Keyboard.HomeStability);
            if (stay <= 0f || !ComputeHomePose(hand, out var homePos, out var homeRot)) return;
            pos = Vector3.Lerp(pos, homePos, stay);
            rot = Quaternion.Slerp(rot, homeRot, stay);
        }

        /// <summary>Average of the hand poses for the home-row keys (ASDF / JKL;) that exist on this keyboard.</summary>
        private bool ComputeHomePose(HandState hand, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero;
            rot = Quaternion.identity;
            var n = 0;
            foreach (var name in hand.IsLeft ? VmmKeyboardAsset.LeftHomeKeys : VmmKeyboardAsset.RightHomeKeys)
            {
                if (!Keyboard.TryGetKey(name, out var key) || key.IsLeftHand != hand.IsLeft) continue;
                ComputeRawKeyPose(hand, key, out var p, out var r);
                n++;
                pos += p;
                rot = n == 1 ? r : Quaternion.Slerp(rot, r, 1f / n);
            }

            if (n == 0) return false;
            pos /= n;
            return true;
        }

        /// <summary>Height the hand rises after a stroke (Hub setting × keyboard bounce).</summary>
        private float KeyLift => KeyUpLift * (Keyboard != null ? Mathf.Max(0f, Keyboard.KeyBounce) : 1f);

        private void ComputeRawKeyPose(HandState hand, VmmKeyboardAsset.KeyInfo key, out Vector3 pos, out Quaternion rot)
        {
            var keyRot = key.Transform.rotation;
            var up = keyRot * Vector3.up;
            var tip = Keyboard.GetFingerTarget(key);
            var dir = FingerDirection(hand.IsLeft, tip, up, keyRot * Vector3.forward, KeyboardWristFollowArm);
            // Per-keyboard tuning: height above the keys and how far forward (along the fingers) the hand sits.
            var height = KeyboardHandHeight + Keyboard.HandHeightOffset;
            pos = tip + up * height - dir * (HandToTipLength - Keyboard.HandForwardOffset);
            var offset = hand.IsLeft ? KeyboardLeftRotationOffset : KeyboardRightRotationOffset;
            rot = HandRotationOnSurface(hand.IsLeft, dir, up, offset);
        }

        // ---- wrist orientation helpers -------------------------------------------------------

        private Vector3 ShoulderPosition(bool left, Vector3 fallback)
        {
            var animator = Character != null && Character.Active ? Character.Animator : null;
            if (animator == null) return fallback;
            var t = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            return t != null ? t.position : fallback;
        }

        /// <summary>
        /// Finger direction on a surface: a blend of the device's forward and the shoulder→fingertip direction
        /// (= roughly the forearm), both projected onto the surface. Following the arm keeps the wrist straight
        /// however the device is rotated, so the IK never has to twist the arm.
        /// </summary>
        private Vector3 FingerDirection(bool left, Vector3 tip, Vector3 surfaceUp, Vector3 deviceForward, float followArm)
        {
            var dev = Vector3.ProjectOnPlane(deviceForward, surfaceUp);
            var arm = Vector3.ProjectOnPlane(tip - ShoulderPosition(left, tip - dev.normalized * 0.4f), surfaceUp);
            if (arm.sqrMagnitude < 1e-8f) arm = dev;
            if (dev.sqrMagnitude < 1e-8f) dev = arm;
            if (arm.sqrMagnitude < 1e-8f) return Vector3.forward;
            dev.Normalize();
            arm.Normalize();
            // A device turned more than 90° away from the arm would demand an impossible wrist: follow the arm.
            if (Vector3.Dot(dev, arm) < 0f) return arm;
            return Vector3.Slerp(dev, arm, Mathf.Clamp01(followArm)).normalized;
        }

        /// <summary>VRM-normalised hand (identity = T-pose): fingers along <paramref name="fingerDir"/>, palm facing -<paramref name="up"/>.</summary>
        private static Quaternion HandRotationOnSurface(bool left, Vector3 fingerDir, Vector3 up, Vector3 offsetEuler) =>
            Quaternion.LookRotation(fingerDir, up) * Quaternion.Euler(offsetEuler) * Quaternion.AngleAxis(left ? 90f : -90f, Vector3.up);

        private void StartKeyMotion(HandState hand, VmmKeyboardAsset.KeyInfo key, bool down, bool snap)
        {
            ComputeKeyPose(hand, key, out var pressPos, out var rot);
            var to = down ? pressPos : pressPos + (key.Transform.rotation * Vector3.up) * KeyLift;
            hand.CurrentKey = down ? key.Name : null;
            hand.RestKey = key;
            hand.RestKeyDown = down;

            if (snap)
            {
                hand.TypeFrom = hand.TypeTo = hand.TypePos = to;
                hand.TypeFromRot = hand.TypeToRot = hand.TypeRot = rot;
                hand.TypeStart = -100f;
                return;
            }

            hand.TypeFrom = hand.TypePos;
            hand.TypeFromRot = hand.TypeRot;
            hand.TypeTo = to;
            hand.TypeToRot = rot;
            hand.TypeStart = Time.time;
            hand.TypeIsDown = down;
            hand.TypeHop = down && Vector3.Distance(hand.TypeFrom, to) > 0.015f;
        }

        private void EvaluateTyping(HandState hand, float now)
        {
            var t = Mathf.Clamp01((now - hand.TypeStart) / Mathf.Max(0.01f, KeyMotionDuration));
            if (t >= 1f)
            {
                // Resting on the last key: recompute every frame so slider tweaks and keyboard moves apply live.
                var key = hand.RestKey;
                if (key != null && key.Transform != null)
                {
                    ComputeKeyPose(hand, key, out var pressPos, out var rot);
                    hand.TypeTo = hand.RestKeyDown ? pressPos : pressPos + (key.Transform.rotation * Vector3.up) * KeyLift;
                    hand.TypeToRot = rot;
                }

                hand.TypePos = hand.TypeTo;
                hand.TypeRot = hand.TypeToRot;
                return;
            }

            var e = hand.TypeIsDown ? Mathf.SmoothStep(0f, 1f, t) : 1f - (1f - t) * (1f - t);
            var pos = Vector3.LerpUnclamped(hand.TypeFrom, hand.TypeTo, e);
            if (hand.TypeHop) pos += Keyboard.Up * (Mathf.Sin(Mathf.PI * t) * KeyLift);
            hand.TypePos = pos;
            hand.TypeRot = Quaternion.Slerp(hand.TypeFromRot, hand.TypeToRot, e);
        }

        // ---- touchpad pose -------------------------------------------------------------------

        private void ComputePadPose(out Vector3 pos, out Quaternion rot)
        {
            var tip = Touchpad.FingerWorldPosition;
            var r = Touchpad.WorldRotation;
            var up = r * Vector3.up;
            var dir = FingerDirection(false, tip, up, r * Vector3.forward, TouchpadWristFollowArm);
            var height = TouchpadHandHeight - (Touchpad.IsPressed ? ClickDip : 0f);
            pos = tip + up * height - dir * HandToTipLength;
            rot = HandRotationOnSurface(false, dir, up, TouchpadRotationOffset);
        }

        // ---- character binding ---------------------------------------------------------------

        private T FindOrCreateDevice<T>(string name) where T : VmmDeviceAssetBase
        {
            var existing = Scene.GetAssets<T>().FirstOrDefault();
            if (existing != null) return existing;
            var asset = Scene.AddAsset<T>();
            asset.Name = name;
            Scene.UpdateNewAssetName(asset);
            asset.PlaceInFrontOfCharacter();
            asset.Broadcast();
            return asset;
        }

        private VmmHandTargetAsset CreateHandTarget(string name)
        {
            var asset = Scene.AddAsset<VmmHandTargetAsset>();
            asset.Name = name;
            Scene.UpdateNewAssetName(asset);
            asset.Broadcast();
            return asset;
        }

        private void SetRef(string key, object value)
        {
            if (value == null) return;
            SetDataInput(key, value, true);
        }

        /// <summary>
        /// Fill missing references from the scene, create missing hand targets (optional), and claim the
        /// character's hand IK when its target is empty / deleted / already ours. Never steals an active foreign target.
        /// </summary>
        private void AutoBindReferences(bool createMissingTargets, bool immediate)
        {
            if (Scene == null) return;
            // One target cannot serve both hands.
            if (LeftHandTarget != null && LeftHandTarget == RightHandTarget) SetDataInput(nameof(RightHandTarget), null, true);

            if (Character == null) SetRef(nameof(Character), Scene.GetAssets<CharacterAsset>().FirstOrDefault(c => c.Active));
            if (Tracker == null) SetRef(nameof(Tracker), Scene.GetAssets<MediaPipeTrackerAsset>().FirstOrDefault());
            if (Keyboard == null) SetRef(nameof(Keyboard), Scene.GetAssets<VmmKeyboardAsset>().FirstOrDefault());
            if (Touchpad == null) SetRef(nameof(Touchpad), Scene.GetAssets<VmmTouchpadAsset>().FirstOrDefault());
            if (Gamepad == null) SetRef(nameof(Gamepad), Scene.GetAssets<VmmGamepadAsset>().FirstOrDefault());

            if (LeftHandTarget == null || RightHandTarget == null)
            {
                var free = Scene.GetAssets<VmmHandTargetAsset>()
                    .Where(t => t != LeftHandTarget && t != RightHandTarget)
                    .ToList();
                if (LeftHandTarget == null)
                {
                    var pick = free.FirstOrDefault(t => t.Name != null && t.Name.Contains("左")) ??
                               free.FirstOrDefault(t => t.Name == null || !t.Name.Contains("右"));
                    if (pick != null)
                    {
                        free.Remove(pick);
                        SetRef(nameof(LeftHandTarget), pick);
                    }
                }

                if (RightHandTarget == null)
                {
                    var pick = free.FirstOrDefault(t => t.Name != null && t.Name.Contains("右")) ?? free.FirstOrDefault();
                    if (pick != null) SetRef(nameof(RightHandTarget), pick);
                }

                if (createMissingTargets && (LeftHandTarget == null || RightHandTarget == null))
                {
                    if (immediate) CreateMissingTargets();
                    else CreateMissingTargetsLater();
                }
            }

            if (Character != null && Character.Active)
            {
                ClaimLimb(Character.LeftHandIK, LeftHandTarget, force: false);
                ClaimLimb(Character.RightHandIK, RightHandTarget, force: false);
            }
        }

        private void CreateMissingTargets()
        {
            if (LeftHandTarget == null) SetRef(nameof(LeftHandTarget), CreateHandTarget("VMM 左手IKターゲット"));
            if (RightHandTarget == null) SetRef(nameof(RightHandTarget), CreateHandTarget("VMM 右手IKターゲット"));
        }

        private bool _creatingTargets;

        /// <summary>
        /// Adding assets while Warudo iterates the scene's asset list (OnPreUpdate) would break that loop,
        /// so wait for the next player-loop step first.
        /// </summary>
        private async void CreateMissingTargetsLater()
        {
            if (_creatingTargets) return;
            _creatingTargets = true;
            try
            {
                await UniTask.Yield();
                if (Scene == null || !Active) return;
                CreateMissingTargets();
                if (Character != null && Character.Active)
                {
                    ClaimLimb(Character.LeftHandIK, LeftHandTarget, force: false);
                    ClaimLimb(Character.RightHandIK, RightHandTarget, force: false);
                }

                Context.Service?.BroadcastOpenedScene();
            }
            catch (System.Exception e)
            {
                Log.UserError("VMM Devices: could not create hand IK targets", e);
            }
            finally
            {
                _creatingTargets = false;
            }
        }

        private static void ClaimLimb(CharacterAsset.LimbIKData ik, VmmHandTargetAsset target, bool force)
        {
            if (ik == null || target == null) return;
            if (ik.IkTarget == target)
            {
                if (force && !ik.Enabled) ik.SetDataInput(nameof(ik.Enabled), true, true);
                return;
            }

            // Empty or deleted target (e.g. removed FlameStream anchors) -> safe to take over.
            if (!force && ik.IkTarget.IsNonNullAndActive()) return;

            ik.SetDataInput(nameof(ik.IkTarget), target, true);
            ik.SetDataInput(nameof(ik.Enabled), true, true);
            ik.SetDataInput(nameof(ik.PositionWeight), 0f, true);
            ik.SetDataInput(nameof(ik.RotationWeight), 0f, true);
        }

        private CharacterAsset.LimbIKData OwnedLimb(HandState hand)
        {
            if (Character == null || !Character.Active) return null;
            var ik = hand.IsLeft ? Character.LeftHandIK : Character.RightHandIK;
            var target = hand.IsLeft ? LeftHandTarget : RightHandTarget;
            if (ik == null || target == null || ik.IkTarget != target) return null;
            return ik;
        }

        private void ApplyToCharacter(HandState hand)
        {
            var target = hand.IsLeft ? LeftHandTarget : RightHandTarget;
            if (target == null || !target.Active) return;
            target.SetPose(hand.OutPos, hand.OutRot);

            var ik = OwnedLimb(hand);
            if (ik == null) return;

            var w = Mathf.SmoothStep(0f, 1f, hand.RawWeight);
            // Direct field writes: CharacterAsset.UpdateLimbIK reads these every frame.
            ik.PositionWeight = w * MaxPositionWeight;
            ik.RotationWeight = w * MaxRotationWeight;

            ApplyHandPose(hand);
        }

        private bool IsPoseOwned(HandState hand) => hand.IsLeft ? LeftHandPoseOwned : RightHandPoseOwned;

        private void SetPoseOwned(HandState hand, bool owned)
        {
            if (IsPoseOwned(hand) == owned) return;
            if (hand.IsLeft) LeftHandPoseOwned = owned;
            else RightHandPoseOwned = owned;
        }

        private void ApplyHandPose(HandState hand)
        {
            if (!hand.PoseStateLoaded)
            {
                // After (re)load: if we owned the pose last session, treat it as "enabled by us" so it gets cleaned up.
                hand.PoseStateLoaded = true;
                hand.AppliedPoseEnabled = IsPoseOwned(hand);
                hand.AppliedPose = null;
            }

            string pose = null;
            var enabled = false;
            if (ApplyHandPoses)
            {
                switch (hand.Mode)
                {
                    case VmmHandMode.Keyboard:
                        pose = KeyboardHandPose;
                        break;
                    case VmmHandMode.Touchpad:
                        pose = hand.IsLeft ? KeyboardHandPose : TouchpadHandPose;
                        break;
                    case VmmHandMode.Gamepad:
                        pose = GamepadHandPose;
                        break;
                }

                enabled = !string.IsNullOrEmpty(pose);
            }

            if (enabled == hand.AppliedPoseEnabled && (!enabled || pose == hand.AppliedPose)) return;
            if (!enabled && !IsPoseOwned(hand))
            {
                hand.AppliedPose = null;
                hand.AppliedPoseEnabled = false;
                return; // never touch a hand pose we did not set
            }

            SetHandPose(hand, enabled, pose);
        }

        private void SetHandPose(HandState hand, bool enabled, string pose)
        {
            if (Character == null) return;
            CharacterAsset.OverrideHandPosesData.HandPoseData data = hand.IsLeft
                ? (CharacterAsset.OverrideHandPosesData.HandPoseData)Character.OverrideHandPoses.LeftHand
                : Character.OverrideHandPoses.RightHand;
            if (data == null) return;

            if (enabled)
            {
                data.SetDataInput(nameof(data.Pose), pose, true);
                data.SetDataInput(nameof(data.Weight), 1f, true);
            }

            data.SetDataInput(nameof(data.Enabled), enabled, true);
            hand.AppliedPose = pose;
            hand.AppliedPoseEnabled = enabled;
            SetPoseOwned(hand, enabled);
        }

        private void ReleaseCharacter()
        {
            // When a scene is closed the character may already be destroyed (its data ports cleared): nothing to undo.
            if (Character == null || !Character.Active) return;
            foreach (var hand in new[] { _left, _right })
            {
                var ik = OwnedLimb(hand);
                if (ik != null)
                {
                    ik.PositionWeight = 0f;
                    ik.RotationWeight = 0f;
                }

                // Turn our pose off so a deleted hub doesn't leave the fingers posed.
                // (On hot reload the scene is serialized before this runs, so the new hub still sees "owned".)
                if (IsPoseOwned(hand) && hand.AppliedPoseEnabled)
                {
                    try
                    {
                        SetHandPose(hand, false, hand.AppliedPose);
                    }
                    catch (System.Exception e)
                    {
                        Log.Error("VMM Devices: could not reset hand pose on release", e);
                    }
                }
            }
        }

        // ---- status --------------------------------------------------------------------------

        private static string ModeLabel(VmmHandMode m)
        {
            switch (m)
            {
                case VmmHandMode.Keyboard: return "キーボード";
                case VmmHandMode.Touchpad: return "タッチパッド";
                case VmmHandMode.Gamepad: return "ゲームパッド";
                case VmmHandMode.Tracked: return "ハンドトラッキング";
                default: return "待機 (棒立ち)";
            }
        }

        private void UpdateStatus(float dt)
        {
            _statusTimer -= dt;
            if (_statusTimer > 0f) return;
            _statusTimer = 0.25f;

            var sb = new StringBuilder();
            if (Character == null) sb.Append("⚠ キャラクターが見つかりません。\n\n");
            else
            {
                if (LeftHandTarget == null || RightHandTarget == null)
                    sb.Append("⚠ 手のIKターゲットが足りません。「セットアップ (自動設定)」を押してください。\n\n");
                else if (OwnedLimb(_left) == null || OwnedLimb(_right) == null)
                    sb.Append("⚠ キャラクターの手IKに別のターゲット (")
                        .Append(Character.LeftHandIK.IkTarget?.Name ?? "なし").Append(" / ")
                        .Append(Character.RightHandIK.IkTarget?.Name ?? "なし")
                        .Append(") が設定されています。「セットアップ (自動設定)」を押すと VMM に切り替えます。\n\n");
                if (!Character.LeftHandIK.Enabled || !Character.RightHandIK.Enabled)
                    sb.Append("⚠ キャラクターの手IKが無効です。「セットアップ (自動設定)」を押すと有効にします。\n\n");
            }

            if (Keyboard == null || Touchpad == null || Gamepad == null)
                sb.Append("⚠ 未設定のデバイスがあります (キーボード/タッチパッド/ゲームパッド)。\n\n");

            sb.Append("**左手**: ").Append(ModeLabel(_left.Mode)).Append(_left.Lowering ? " (下ろし中)" : "")
                .Append(" / 重み ").Append(_left.RawWeight.ToString("0.00")).Append("  \n");
            sb.Append("**右手**: ").Append(ModeLabel(_right.Mode)).Append(_right.Lowering ? " (下ろし中)" : "")
                .Append(" / 重み ").Append(_right.RawWeight.ToString("0.00")).Append("  \n");
            sb.Append("トラッカー: ").Append(Tracker == null ? "未設定" : Tracker.Active ? "有効" : "無効")
                .Append(" / 手の検出 左 ").Append(IsHandTracked(true, Time.time) ? "○" : "×")
                .Append(" 右 ").Append(IsHandTracked(false, Time.time) ? "○" : "×").Append("  \n");
            sb.Append("受信イベント: キー ").Append(_keyEvents).Append(" / マウス ").Append(_mouseEvents);

            var s = sb.ToString();
            if (s == _lastStatus) return;
            _lastStatus = s;
            Status = s;
            BroadcastDataInput(nameof(Status));
        }
    }
}
