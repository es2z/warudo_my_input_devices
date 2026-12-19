// Blueprint nodes that bridge external inputs (e.g. FlameStream FS Input Receiver) into VMM devices.
using UnityEngine;
using Warudo.Core.Attributes;
using Warudo.Core.Graphs;

namespace VmmDevices
{
    [NodeType(Id = "9f916a7d-a44f-4459-8693-fd838f3f9e5a", Title = "VMM ゲームパッド: ボタン", Category = VmmConst.Category)]
    public class VmmGamepadButtonNode : Node
    {
        [DataInput]
        [Label("ゲームパッド")]
        public VmmGamepadAsset Gamepad;

        [DataInput]
        [Label("ボタン")]
        public VmmPadButton Button;

        [FlowInput]
        [Label("押した")]
        public Continuation Pressed()
        {
            if (Gamepad != null) Gamepad.SetButton(Button, true);
            return Exit;
        }

        [FlowInput]
        [Label("離した")]
        public Continuation Released()
        {
            if (Gamepad != null) Gamepad.SetButton(Button, false);
            return Exit;
        }

        [FlowOutput]
        public Continuation Exit;
    }

    [NodeType(Id = "5fd9bce5-bf41-413c-9bb6-24bdebe26378", Title = "VMM ゲームパッド: 全ボタンの状態 (PS配置)", Category = VmmConst.Category)]
    public class VmmGamepadStateNode : Node
    {
        [DataInput] [Label("ゲームパッド")] public VmmGamepadAsset Gamepad;
        [DataInput] [Label("×")] public bool Cross;
        [DataInput] [Label("○")] public bool Circle;
        [DataInput] [Label("□")] public bool Square;
        [DataInput] [Label("△")] public bool Triangle;
        [DataInput] [Label("L1")] public bool L1;
        [DataInput] [Label("R1")] public bool R1;
        [DataInput] [Label("L2")] public bool L2;
        [DataInput] [Label("R2")] public bool R2;
        [DataInput] [Label("Share / Create")] public bool Share;
        [DataInput] [Label("Options")] public bool Options;
        [DataInput] [Label("L3")] public bool L3;
        [DataInput] [Label("R3")] public bool R3;
        [DataInput] [Label("PS")] public bool PS;
        [DataInput] [Label("タッチパッド")] public bool TouchPad;
        [DataInput] [Label("十字キー上")] public bool DPadUp;
        [DataInput] [Label("十字キー下")] public bool DPadDown;
        [DataInput] [Label("十字キー左")] public bool DPadLeft;
        [DataInput] [Label("十字キー右")] public bool DPadRight;
        [DataInput] [Label("左スティック")] public Vector2 LeftStick;
        [DataInput] [Label("右スティック")] public Vector2 RightStick;

        [DataInput]
        [Label("スティックの上下を反転")]
        public bool InvertStickY = false;

        [FlowInput]
        [Description("「更新時」ノードなどから毎フレーム呼んでください。")]
        public Continuation Enter()
        {
            if (Gamepad == null) return Exit;
            Gamepad.SetButton(VmmPadButton.Cross, Cross);
            Gamepad.SetButton(VmmPadButton.Circle, Circle);
            Gamepad.SetButton(VmmPadButton.Square, Square);
            Gamepad.SetButton(VmmPadButton.Triangle, Triangle);
            Gamepad.SetButton(VmmPadButton.L1, L1);
            Gamepad.SetButton(VmmPadButton.R1, R1);
            Gamepad.SetButton(VmmPadButton.L2, L2);
            Gamepad.SetButton(VmmPadButton.R2, R2);
            Gamepad.SetButton(VmmPadButton.Share, Share);
            Gamepad.SetButton(VmmPadButton.Options, Options);
            Gamepad.SetButton(VmmPadButton.L3, L3);
            Gamepad.SetButton(VmmPadButton.R3, R3);
            Gamepad.SetButton(VmmPadButton.PS, PS);
            Gamepad.SetButton(VmmPadButton.TouchPad, TouchPad);
            Gamepad.SetButton(VmmPadButton.DPadUp, DPadUp);
            Gamepad.SetButton(VmmPadButton.DPadDown, DPadDown);
            Gamepad.SetButton(VmmPadButton.DPadLeft, DPadLeft);
            Gamepad.SetButton(VmmPadButton.DPadRight, DPadRight);
            var ys = InvertStickY ? -1f : 1f;
            Gamepad.SetSticks(new Vector2(LeftStick.x, LeftStick.y * ys), new Vector2(RightStick.x, RightStick.y * ys));
            return Exit;
        }

        [FlowOutput]
        public Continuation Exit;
    }

    [NodeType(Id = "e4710be9-6527-4bcd-976c-0d2738bf782c", Title = "VMM ゲームパッド: スティック", Category = VmmConst.Category)]
    public class VmmGamepadSticksNode : Node
    {
        [DataInput] [Label("ゲームパッド")] public VmmGamepadAsset Gamepad;
        [DataInput] [Label("左スティック X")] public float LeftX;
        [DataInput] [Label("左スティック Y")] public float LeftY;
        [DataInput] [Label("右スティック X")] public float RightX;
        [DataInput] [Label("右スティック Y")] public float RightY;

        [DataInput]
        [Label("スティックの上下を反転")]
        public bool InvertStickY = false;

        [FlowInput]
        [Description("「更新時」ノードなどから毎フレーム呼んでください。")]
        public Continuation Enter()
        {
            if (Gamepad == null) return Exit;
            var ys = InvertStickY ? -1f : 1f;
            Gamepad.SetSticks(new Vector2(LeftX, LeftY * ys), new Vector2(RightX, RightY * ys));
            return Exit;
        }

        [FlowOutput]
        public Continuation Exit;
    }

    [NodeType(Id = "65934424-71c4-4e6c-ae0c-40ff53cdc54e", Title = "VMM ゲームパッド: 操作があった", Category = VmmConst.Category)]
    public class VmmGamepadActivityNode : Node
    {
        [DataInput]
        [Label("ゲームパッド")]
        public VmmGamepadAsset Gamepad;

        [FlowInput]
        [Label("左手側")]
        public Continuation Left()
        {
            if (Gamepad != null) Gamepad.NotifyActivity(true, false);
            return Exit;
        }

        [FlowInput]
        [Label("右手側")]
        public Continuation Right()
        {
            if (Gamepad != null) Gamepad.NotifyActivity(false, true);
            return Exit;
        }

        [FlowInput]
        [Label("両手")]
        public Continuation Both()
        {
            if (Gamepad != null) Gamepad.NotifyActivity(true, true);
            return Exit;
        }

        [FlowOutput]
        public Continuation Exit;
    }

    [NodeType(Id = "212eba78-8ee6-4ba4-ad99-9edee4edf025", Title = "VMM: 手のトラッキング状態を通知", Category = VmmConst.Category)]
    public class VmmReportHandTrackingNode : Node
    {
        [DataInput]
        [Label("Hub")]
        public VmmDeviceHubAsset Hub;

        [DataInput]
        [Label("左手を検出中")]
        public bool LeftTracked;

        [DataInput]
        [Label("右手を検出中")]
        public bool RightTracked;

        [FlowInput]
        [Description("MediaPipe 以外のトラッカーを使う場合に、毎フレーム呼んでください。")]
        public Continuation Enter()
        {
            if (Hub != null) Hub.ReportHandTracked(LeftTracked, RightTracked);
            return Exit;
        }

        [FlowOutput]
        public Continuation Exit;
    }
}
