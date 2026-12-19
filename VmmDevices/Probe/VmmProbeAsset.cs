// Phase 0 diagnostics: shows what this Warudo build supports for VmmDevices.
// Add "VMM 動作確認 (Probe)" to the scene and read the report. Safe to delete afterwards.
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Warudo.Core.Attributes;
using Warudo.Core.Scenes;
using Warudo.Plugins.Core.Assets.Character;
using Warudo.Plugins.Core.Events;
using Warudo.Plugins.MediaPipe.Assets;

namespace VmmDevices
{
    [AssetType(Id = "27d09d6f-545d-4771-a6f1-2e2ace98af41", Title = "VMM 動作確認 (Probe)", Category = VmmConst.Category)]
    public class VmmProbeAsset : Asset
    {
        [Markdown(0)]
        public string Report = "集計中…";

        private static readonly string[] ShaderNames =
        {
            "UniGLTF/UniUnlit", "Sprites/Default", "Standard", "VRM/MToon", "VRM10/MToon10", "UI/Default",
            "Unlit/Color", "Unlit/Transparent", "Legacy Shaders/Transparent/Diffuse", "Particles/Standard Unlit",
        };

        private int _keyDown, _keyDownUnfocused, _mouseMove, _mouseMoveUnfocused, _mouseClick;
        private string _lastKey = "-";
        private int _gamepadEdgesUnfocused;
        private bool _prevAnyPadButton;
        private float _timer;

        // Hand detection is momentary; remember it so it can be read after lowering the hand.
        private int _leftTrackedFrames, _rightTrackedFrames, _anyTrackedFrames;
        private float _lastLeftTrackedTime = -1f, _lastRightTrackedTime = -1f;

        protected override void OnCreate()
        {
            base.OnCreate();
            Subscribe<KeystrokePressedEvent>(e =>
            {
                _keyDown++;
                if (!Application.isFocused) _keyDownUnfocused++;
                _lastKey = e.Keystroke + " → " + (KeyboardLayout.FromKeystroke(e.Keystroke) ?? "(未対応)");
            });
            Subscribe<MouseMovedEvent>(e =>
            {
                _mouseMove++;
                if (!Application.isFocused) _mouseMoveUnfocused++;
            });
            Subscribe<MousePressedEvent>(e => _mouseClick++);
            SetActive(true);
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            var anyPad = Gamepad.all.Any(AnyButton);
            if (anyPad != _prevAnyPadButton && !Application.isFocused) _gamepadEdgesUnfocused++;
            _prevAnyPadButton = anyPad;

            var trackers = Scene?.GetAssets<MediaPipeTrackerAsset>();
            if (trackers != null)
                foreach (var t in trackers)
                {
                    if (!t.Active) continue;
                    if (t.IsTracked) _anyTrackedFrames++;
                    if (t.IsLeftHandTracked)
                    {
                        _leftTrackedFrames++;
                        _lastLeftTrackedTime = Time.time;
                    }

                    if (t.IsRightHandTracked)
                    {
                        _rightTrackedFrames++;
                        _lastRightTrackedTime = Time.time;
                    }
                }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.5f;
            Report = BuildReport();
            BroadcastDataInput(nameof(Report));
        }

        private static bool AnyButton(Gamepad p) =>
            p.buttonSouth.isPressed || p.buttonEast.isPressed || p.buttonWest.isPressed || p.buttonNorth.isPressed ||
            p.leftShoulder.isPressed || p.rightShoulder.isPressed || p.startButton.isPressed || p.selectButton.isPressed ||
            p.leftStick.ReadValue().magnitude > 0.5f || p.rightStick.ReadValue().magnitude > 0.5f;

        private string BuildReport()
        {
            var sb = new StringBuilder();
            sb.Append("### シェーダー\n");
            foreach (var n in ShaderNames)
            {
                var s = Shader.Find(n);
                sb.Append("- `").Append(n).Append("`: ").Append(s == null ? "×" : s.isSupported ? "○" : "△ (非対応)").Append('\n');
            }

            sb.Append("\n### Warudo のフォーカス\n");
            sb.Append("- 現在: ").Append(Application.isFocused ? "フォーカスあり" : "フォーカスなし")
                .Append(" / runInBackground: ").Append(Application.runInBackground).Append('\n');

            sb.Append("\n### キーボード・マウス (グローバルフック)\n");
            sb.Append("- キー押下: ").Append(_keyDown).Append(" 回 (うち非フォーカス時 ").Append(_keyDownUnfocused).Append(")\n");
            sb.Append("- 最後のキー: ").Append(_lastKey).Append('\n');
            sb.Append("- マウス移動: ").Append(_mouseMove).Append(" 回 (うち非フォーカス時 ").Append(_mouseMoveUnfocused).Append(") / クリック ")
                .Append(_mouseClick).Append('\n');

            sb.Append("\n### ゲームパッド (Unity Input System)\n");
            var pads = Gamepad.all;
            if (pads.Count == 0) sb.Append("- 検出なし\n");
            for (var i = 0; i < pads.Count; i++)
            {
                var p = pads[i];
                sb.Append("- [").Append(i).Append("] `").Append(p.displayName).Append("` (").Append(p.layout).Append(") ")
                    .Append(AnyButton(p) ? "入力中" : "").Append('\n');
            }

            sb.Append("- 非フォーカス時に検出したボタン変化: ").Append(_gamepadEdgesUnfocused).Append(" 回\n");

            sb.Append("\n### MediaPipe トラッカー\n");
            var trackers = Scene?.GetAssets<MediaPipeTrackerAsset>();
            if (trackers == null || trackers.Count == 0) sb.Append("- なし\n");
            else
            {
                foreach (var t in trackers)
                {
                    sb.Append("- ").Append(t.Name).Append(": ").Append(t.Active ? "有効" : "無効")
                        .Append(" / トラッキング中 ").Append(t.IsTracked ? "○" : "×")
                        .Append(" / 今 左手 ").Append(t.IsLeftHandTracked ? "○" : "×")
                        .Append(" 右手 ").Append(t.IsRightHandTracked ? "○" : "×").Append('\n');
                }

                sb.Append("- これまでに手を検出したフレーム数: 左手 ").Append(_leftTrackedFrames)
                    .Append(Ago(_lastLeftTrackedTime)).Append(" / 右手 ").Append(_rightTrackedFrames)
                    .Append(Ago(_lastRightTrackedTime)).Append('\n');
                sb.Append("- トラッキング中だったフレーム数: ").Append(_anyTrackedFrames).Append('\n');
            }

            sb.Append("\n### キャラクターの手IK\n");
            var characters = Scene?.GetAssets<CharacterAsset>();
            if (characters != null)
                foreach (var c in characters)
                {
                    sb.Append("- ").Append(c.Name).Append(": 左 ").Append(Describe(c.LeftHandIK))
                        .Append(" / 右 ").Append(Describe(c.RightHandIK)).Append('\n');
                }

            return sb.ToString();
        }

        private static string Ago(float time) =>
            time < 0f ? "" : " (最後は " + (Time.time - time).ToString("0") + " 秒前)";

        private static string Describe(CharacterAsset.LimbIKData ik)
        {
            if (ik == null) return "-";
            return (ik.Enabled ? "有効" : "無効") + " target=" + (ik.IkTarget == null ? "なし" : ik.IkTarget.Name)
                   + " w=" + ik.PositionWeight.ToString("0.00") + "/" + ik.RotationWeight.ToString("0.00");
        }
    }
}
