// VMM 表情の補正: makes the smile easier to trigger and fixes stacked mouth shapes (the "▽" mouth) between
// the face-tracking/lip-sync nodes and "Set Character Tracking BlendShapes". The asset holds the settings;
// VmmFaceCorrectionNode sits in the face tracking blueprint and runs every blend shape list through it.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Warudo.Core;
using Warudo.Core.Attributes;
using Warudo.Core.Data;
using Warudo.Core.Graphs;
using Warudo.Core.Scenes;
using Warudo.Core.Server;
using Warudo.Core.Utils;
using Warudo.Plugins.Core.Nodes;

namespace VmmDevices
{
    [AssetType(Id = "bfee28cf-d35c-49a0-bb5b-c4749528bd4e", Title = "VMM 表情の補正 (笑顔・口の形)", Category = VmmConst.Category)]
    public class VmmFaceCorrectionAsset : Asset
    {
        [Markdown(0)]
        public string Status = "「フェイストラッキングのブループリントに組み込む」を押してください。";

        [Trigger(1)]
        [Label("フェイストラッキングのブループリントに組み込む")]
        [Description("「キャラクターのフェイストラッキングBlendShapeリストをセットする」ノードの直前に「VMM 表情の補正」ノードを挟みます。組み込んだらシーンを保存してください。")]
        public void Install() => RunGraphEdit(InstallInto, "組み込みました", "組み込む場所が見つかりませんでした");

        [Trigger(2)]
        [Label("ブループリントから外す")]
        public void Uninstall() => RunGraphEdit(UninstallFrom, "外しました", "組み込まれた「VMM 表情の補正」ノードはありませんでした");

        [DataInput(10)]
        [Label("補正を有効にする")]
        public bool CorrectionEnabled = true;

        // ---- smile -----------------------------------------------------------------------------

        [DataInput(20)]
        [Section("笑顔")]
        [Label("笑顔と判定し始める値")]
        [Description("カメラの笑顔 (mouthSmile) がこの値を超えると口角が上がり始めます。真顔でも少し笑ってしまうときは上げてください。")]
        [FloatSlider(0f, 0.5f, 0.01f)]
        public float SmileStart = 0.05f;

        [DataInput(21)]
        [Label("満開の笑顔になる値")]
        [Description("カメラの笑顔がこの値に届くと、笑顔が最大になります。下げるほど笑顔が出やすくなります (始める値 0・この値 1 で補正なし)。")]
        [FloatSlider(0.1f, 1f, 0.01f)]
        public float SmileFull = 0.5f;

        [DataInput(22)]
        [Label("左右の笑顔をそろえる")]
        [Description("片側の口角しか検出されないときも、両側を上げます。0 で補正なし。")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float SmileSymmetry = 0.5f;

        [DataInput(23)]
        [Label("笑顔のときに頬も上げる")]
        [Description("笑顔の強さに合わせて頬 (cheekSquint) を上げます。モデルに頬のブレンドシェイプがあるときだけ効きます。")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float SmileCheek = 0f;

        // ---- mouth shape -----------------------------------------------------------------------

        [DataInput(30)]
        [Section("口の形 (▽ になるときの補正)")]
        [Label("口パク中はカメラの口の動きを弱める")]
        [Description("マイクの口パク (A/I/U/E/O) が出ている間だけ、カメラの口の開き (jawOpen など) を弱めて、2 つの口の形が重なるのを防ぎます。1 で口パク中はカメラの口の開きを使いません。話していないときはカメラの口のままです。")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float CameraMouthWhileTalking = 0.7f;

        [DataInput(31)]
        [Label("口を開けているときは口角を弱める")]
        [Description("口を開けたまま口角が上がると ▽ に見えやすいので、口の開き (jawOpen と口パクの大きい方) に合わせて笑顔の口角を弱めます。")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float SmileWhileOpen = 0.5f;

        [DataInput(32)]
        [Label("カメラの口の開きを口パクの「あ」の形で出す")]
        [Description("カメラで検出した口の開き (jawOpen と、口の輪郭を変える mouthUpperUp / mouthLowerDown / mouthStretch / mouthClose) を、口パクの「あ」の形に置き換えます。口パクの形はきれいなのに、カメラの口だけ ▽ になるときに使います。1 で完全に置き換え、0 で補正なしです。")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float CameraOpenToViseme = 1f;

        [DataInput(33)]
        [Label("置き換えた「あ」の大きさ (倍)")]
        [Description("カメラの口の開き 1 に対する「あ」の強さです。口が開きすぎるときは下げ、開き足りないときは上げます。")]
        [FloatSlider(0f, 2f, 0.01f)]
        public float CameraOpenVisemeGain = 1f;

        [DataInput(35)]
        [Label("ブレンドシェイプごとの調整")]
        [Description("特定のブレンドシェイプの倍率と上限を変えます。下のモニターで、▽ になったときに大きい値を探して追加してください。")]
        public VmmBlendShapeLimit[] Limits = new VmmBlendShapeLimit[0];

        // ---- monitor ---------------------------------------------------------------------------

        [DataInput(40)]
        [Section("モニター")]
        [Label("口まわりの値を表示する")]
        [Description("▽ の原因を探すときにオンにします。補正前と補正後の値を 0.25 秒ごとに表示します。")]
        public bool ShowMonitor = false;

        [Markdown(41)]
        public string Monitor = "";

        // ---- blend shape names -----------------------------------------------------------------

        // Lip sync outputs (VRM visemes and common aliases).
        private static readonly string[] PhonemeKeys =
            { "A", "I", "U", "E", "O", "aa", "ih", "ou", "ee", "oh", "あ", "い", "う", "え", "お" };

        // Camera (ARKit) shapes that open or deform the lips; weakened while lip sync is talking.
        private static readonly string[] CameraMouthKeys =
        {
            "jawOpen", "mouthClose", "mouthFunnel", "mouthPucker",
            "mouthStretchLeft", "mouthStretchRight", "mouthLowerDownLeft", "mouthLowerDownRight",
            "mouthUpperUpLeft", "mouthUpperUpRight", "mouthRollLower", "mouthRollUpper",
            "mouthShrugLower", "mouthShrugUpper", "mouthFrownLeft", "mouthFrownRight",
        };

        // Camera shapes that make up the open-mouth outline; replaced by the "A" viseme.
        private static readonly string[] CameraOpenKeys =
        {
            "jawOpen", "mouthClose", "mouthUpperUpLeft", "mouthUpperUpRight",
            "mouthLowerDownLeft", "mouthLowerDownRight", "mouthStretchLeft", "mouthStretchRight",
        };

        // Name of the lip-sync "A" in VRM 0 / VRM 1 / Japanese models (first one present wins, else "A").
        private static readonly string[] VisemeAKeys = { "A", "aa", "あ" };

        private static readonly string[] MonitorExtraKeys =
            { "mouthSmileLeft", "mouthSmileRight", "cheekSquintLeft", "cheekSquintRight", "mouthDimpleLeft", "mouthDimpleRight", "mouthPressLeft", "mouthPressRight", "mouthLeft", "mouthRight" };

        private readonly Dictionary<string, float> _out = new Dictionary<string, float>(128);
        private readonly Dictionary<string, string> _keyByLower = new Dictionary<string, string>(128);
        private readonly Dictionary<string, float> _inSnapshot = new Dictionary<string, float>(128);
        private float _talkEnvelope;
        private int _lastFrame = -1;
        private float _lastTime;
        private float _monitorTimer;
        private float _lastProcessTime = -100f;

        /// <summary>Input blend shapes seen last frame (for the name auto-complete).</summary>
        public Dictionary<string, float> LastInput => _inSnapshot;

        protected override void OnCreate()
        {
            base.OnCreate();
            SetActive(true);
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            _monitorTimer -= Time.deltaTime;
            if (_monitorTimer > 0f) return;
            _monitorTimer = 0.25f;

            var status = Time.time - _lastProcessTime < 1f
                ? "動作中: フェイストラッキングの表情を補正しています。"
                : "ノードからの入力がありません。「フェイストラッキングのブループリントに組み込む」を押してください (組み込み済みならフェイストラッキングが止まっています)。";
            if (status != Status)
            {
                Status = status;
                BroadcastDataInput(nameof(Status));
            }

            var monitor = ShowMonitor ? BuildMonitor() : "";
            if (monitor != Monitor)
            {
                Monitor = monitor;
                BroadcastDataInput(nameof(Monitor));
            }
        }

        // ---- processing ------------------------------------------------------------------------

        /// <summary>Returns the corrected blend shapes (a buffer owned by this asset) or the input untouched.</summary>
        public Dictionary<string, float> Process(Dictionary<string, float> input)
        {
            if (input == null) return null;
            _lastProcessTime = Time.time;
            _inSnapshot.Clear();
            foreach (var kv in input) _inSnapshot[kv.Key] = kv.Value;
            if (!Active || !CorrectionEnabled) return input;

            _out.Clear();
            _keyByLower.Clear();
            foreach (var kv in input)
            {
                _out[kv.Key] = kv.Value;
                _keyByLower[kv.Key.ToLowerInvariant()] = kv.Key;
            }

            // How much the lip sync is talking: fast attack, ~0.25 s release so syllable gaps don't flicker.
            var talk = 0f;
            foreach (var p in PhonemeKeys) talk = Mathf.Max(talk, Get(p));
            if (Time.frameCount != _lastFrame)
            {
                var dt = _lastFrame < 0 ? 0f : Mathf.Max(0f, Time.time - _lastTime);
                _talkEnvelope = Mathf.Max(talk, _talkEnvelope - dt / 0.25f);
                _lastFrame = Time.frameCount;
                _lastTime = Time.time;
            }
            else _talkEnvelope = Mathf.Max(_talkEnvelope, talk);

            var talking = Mathf.Clamp01(_talkEnvelope / 0.3f);

            // 1. Don't stack the camera's mouth opening on top of the lip-sync mouth.
            if (CameraMouthWhileTalking > 0f && talking > 0f)
            {
                var keep = 1f - Mathf.Clamp01(CameraMouthWhileTalking) * talking;
                foreach (var k in CameraMouthKeys) Scale(k, keep);
            }

            // 2. Smile: symmetry, then the detection curve.
            if (TryGet("mouthSmileLeft", out var l) | TryGet("mouthSmileRight", out var r))
            {
                var m = Mathf.Max(l, r);
                var sym = Mathf.Clamp01(SmileSymmetry);
                l = SmileCurve(Mathf.Lerp(l, m, sym));
                r = SmileCurve(Mathf.Lerp(r, m, sym));

                // 3. An open mouth with raised corners reads as "▽": relax the corners while the mouth is open.
                var open = Mathf.Clamp01(Mathf.Max(Get("jawOpen"), talk));
                var corners = 1f - Mathf.Clamp01(SmileWhileOpen) * open;
                l *= corners;
                r *= corners;
                Set("mouthSmileLeft", l);
                Set("mouthSmileRight", r);

                if (SmileCheek > 0f)
                {
                    RaiseTo("cheekSquintLeft", l * SmileCheek);
                    RaiseTo("cheekSquintRight", r * SmileCheek);
                }
            }

            // 4. Draw the camera's open mouth with the lip-sync "A" instead of the model's own ARKit shapes
            //    (some generated perfect-sync jawOpen shapes look like "▽" while the visemes look fine).
            var toViseme = Mathf.Clamp01(CameraOpenToViseme);
            if (toViseme > 0f && TryGet("jawOpen", out var jaw))
            {
                string aKey = null;
                foreach (var n in VisemeAKeys)
                    if (_keyByLower.TryGetValue(n.ToLowerInvariant(), out aKey)) break;
                if (aKey == null)
                {
                    aKey = "A";
                    _keyByLower["a"] = aKey;
                }

                foreach (var k in CameraOpenKeys) Scale(k, 1f - toViseme);
                var a = Mathf.Clamp01(jaw * Mathf.Max(0f, CameraOpenVisemeGain) * toViseme);
                _out[aKey] = Mathf.Max(_out.TryGetValue(aKey, out var cur) ? cur : 0f, a);
            }

            // 5. Per-blend-shape gain and cap.
            if (Limits != null)
                foreach (var lim in Limits)
                {
                    if (lim == null || string.IsNullOrEmpty(lim.BlendShape)) continue;
                    if (!_keyByLower.TryGetValue(lim.BlendShape.ToLowerInvariant(), out var key)) continue;
                    _out[key] = Mathf.Min(_out[key] * lim.Gain, lim.Max);
                }

            return _out;
        }

        private float SmileCurve(float x)
        {
            var start = Mathf.Clamp(SmileStart, 0f, 0.95f);
            var full = Mathf.Max(start + 0.01f, SmileFull);
            return Mathf.Clamp01((x - start) / (full - start));
        }

        private bool TryGet(string name, out float value)
        {
            value = 0f;
            if (!_keyByLower.TryGetValue(name.ToLowerInvariant(), out var key)) return false;
            value = _out[key];
            return true;
        }

        private float Get(string name) => TryGet(name, out var v) ? v : 0f;

        private void Set(string name, float value)
        {
            if (_keyByLower.TryGetValue(name.ToLowerInvariant(), out var key)) _out[key] = value;
        }

        private void Scale(string name, float factor)
        {
            if (_keyByLower.TryGetValue(name.ToLowerInvariant(), out var key)) _out[key] *= factor;
        }

        private void RaiseTo(string name, float value)
        {
            if (_keyByLower.TryGetValue(name.ToLowerInvariant(), out var key)) _out[key] = Mathf.Max(_out[key], value);
        }

        // ---- monitor ---------------------------------------------------------------------------

        private string BuildMonitor()
        {
            if (Time.time - _lastProcessTime > 1f) return "(入力がありません)";
            var rows = new List<(string name, float before, float after)>();
            foreach (var name in PhonemeKeys.Concat(CameraMouthKeys).Concat(MonitorExtraKeys))
            {
                var key = _inSnapshot.Keys.FirstOrDefault(k => string.Equals(k, name, StringComparison.OrdinalIgnoreCase));
                if (key == null) continue;
                var before = _inSnapshot[key];
                var after = CorrectionEnabled && _out.TryGetValue(key, out var a) ? a : before;
                if (Mathf.Max(before, after) < 0.02f) continue;
                rows.Add((key, before, after));
            }

            if (rows.Count == 0) return "口まわりで動いているブレンドシェイプはありません。";
            var sb = new StringBuilder();
            sb.AppendLine("| ブレンドシェイプ | 補正前 | 補正後 |");
            sb.AppendLine("|---|---:|---:|");
            foreach (var row in rows.OrderByDescending(x => x.after).Take(14))
                sb.AppendLine($"| {row.name} | {row.before:0.00} | {row.after:0.00} |");
            return sb.ToString();
        }

        // ---- blueprint wiring ------------------------------------------------------------------

        private void RunGraphEdit(Func<Scene, int> edit, string done, string none)
        {
            try
            {
                var scene = Scene ?? Context.OpenedScene;
                var count = scene != null ? edit(scene) : 0;
                if (count > 0)
                {
                    Context.Service?.BroadcastOpenedScene();
                    Context.Service?.Toast(ToastSeverity.Success, "VMM 表情の補正", $"{done} ({count} か所)。シーンを保存してください。");
                }
                else Context.Service?.Toast(ToastSeverity.Info, "VMM 表情の補正", none + "。");
            }
            catch (Exception e)
            {
                Log.Error("VMM 表情の補正: blueprint edit failed", e);
                Context.Service?.Toast(ToastSeverity.Error, "VMM 表情の補正", "ブループリントの変更に失敗しました。", e.Message);
            }
        }

        /// <summary>Insert a correction node in front of every "Set Character Tracking BlendShapes" that has an input.</summary>
        private static int InstallInto(Scene scene)
        {
            var count = 0;
            foreach (var graph in scene.GetGraphs().Values.ToList())
            foreach (var node in graph.GetNodes().Values.ToList())
            {
                if (!(node is SetCharacterTrackingBlendShapesNode setNode)) continue;
                var inputs = graph.GetInputDataConnections(setNode);
                if (inputs == null || !inputs.TryGetValue("BlendShapes", out var list) || list.Count == 0) continue;
                var upstream = list[0];
                if (upstream.OutputNode is VmmFaceCorrectionNode) continue; // already installed

                var fix = graph.AddNode<VmmFaceCorrectionNode>();
                fix.GraphPosition = Vector2.Lerp(upstream.OutputNode.GraphPosition, setNode.GraphPosition, 0.5f) + new Vector2(0f, 220f);
                fix.OnUserAddToScene();
                graph.AddDataConnection(upstream.OutputNode, upstream.OutputPort.Key, fix, nameof(VmmFaceCorrectionNode.BlendShapes));
                graph.AddDataConnection(fix, nameof(VmmFaceCorrectionNode.OutputBlendShapes), setNode, "BlendShapes");
                count++;
            }

            return count;
        }

        /// <summary>Remove every correction node and reconnect its input straight to whatever it fed.</summary>
        private static int UninstallFrom(Scene scene)
        {
            var count = 0;
            foreach (var graph in scene.GetGraphs().Values.ToList())
            foreach (var fix in graph.GetNodes().Values.OfType<VmmFaceCorrectionNode>().ToList())
            {
                var inputs = graph.GetInputDataConnections(fix);
                DataConnection upstream = null;
                if (inputs != null && inputs.TryGetValue(nameof(VmmFaceCorrectionNode.BlendShapes), out var list) && list.Count > 0)
                    upstream = list[0];

                var targets = graph.GetInputDataConnections().Values
                    .SelectMany(ports => ports.Values)
                    .SelectMany(conns => conns)
                    .Where(c => c.OutputNode == fix)
                    .Select(c => (node: c.InputNode, port: c.InputPort.Key))
                    .ToList();

                graph.RemoveNode(fix.Id);
                if (upstream != null)
                    foreach (var t in targets)
                        graph.AddDataConnection(upstream.OutputNode, upstream.OutputPort.Key, t.node, t.port);
                count++;
            }

            return count;
        }
    }

    /// <summary>One "ブレンドシェイプごとの調整" entry.</summary>
    public class VmmBlendShapeLimit : StructuredData<VmmFaceCorrectionAsset>, ICollapsibleStructuredData
    {
        [DataInput(0)]
        [Label("ブレンドシェイプ")]
        [AutoComplete(nameof(AutoCompleteBlendShapes), false, "")]
        public string BlendShape;

        [DataInput(1)]
        [Label("倍率")]
        [FloatSlider(0f, 2f, 0.01f)]
        public float Gain = 1f;

        [DataInput(2)]
        [Label("上限")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float Max = 1f;

        public string GetHeader() =>
            string.IsNullOrEmpty(BlendShape) ? "(未設定)" : $"{BlendShape}: ×{Gain:0.##} / 上限 {Max:0.##}";

        public async UniTask<AutoCompleteList> AutoCompleteBlendShapes()
        {
            await UniTask.CompletedTask;
            return Warudo.Plugins.Core.Utils.BlendShapes.AutoCompleteInputBlendShapes(Parent?.LastInput);
        }
    }

    [NodeType(Id = "8fe3dd1d-b0b4-451b-a141-87a10e114d5c", Title = "VMM 表情の補正 (笑顔・口の形)", Category = VmmConst.Category)]
    public class VmmFaceCorrectionNode : Node
    {
        [DataInput]
        [Label("BlendShape")]
        public Dictionary<string, float> BlendShapes;

        [DataInput]
        [Label("補正の設定 (空ならシーン内の「VMM 表情の補正」)")]
        public VmmFaceCorrectionAsset Settings;

        private VmmFaceCorrectionAsset _found;

        [DataOutput]
        [Label("補正後の BlendShape")]
        public Dictionary<string, float> OutputBlendShapes()
        {
            var settings = Settings != null && Settings.Active ? Settings : FindSettings();
            return settings != null ? settings.Process(BlendShapes) : BlendShapes;
        }

        private VmmFaceCorrectionAsset FindSettings()
        {
            if (_found != null && _found.Active) return _found;
            _found = Context.OpenedScene?.GetAssets<VmmFaceCorrectionAsset>().FirstOrDefault(a => a.Active);
            return _found;
        }
    }
}
