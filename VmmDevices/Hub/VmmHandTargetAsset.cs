// Invisible IK target driven by VmmDeviceHubAsset. Assign it to Character > Body IK > Left/Right Hand > IK Target
// (the hub's Setup button does this automatically).
using UnityEngine;
using Warudo.Core.Attributes;
using Warudo.Plugins.Core.Assets;

namespace VmmDevices
{
    [AssetType(Id = "1136c438-86cd-4141-8e7e-c4dfab7cd599", Title = "VMM 手のIKターゲット", Category = VmmConst.Category)]
    public class VmmHandTargetAsset : GameObjectAsset
    {
        [Markdown(2)]
        public string Info = "VMM デバイス制御 (Hub) が毎フレーム位置を動かします。手動で動かす必要はありません。";

        [DataInput(10)]
        [Label("位置を表示 (デバッグ用)")]
        public bool Visualize = false;

        private GameObject _visual;
        private Material _visualMaterial;

        protected override bool HideTransform() => true;

        protected override GameObject CreateGameObject()
        {
            var go = new GameObject("VMM Hand Target");
            _visualMaterial = VmmMaterials.CreateTransparent(VmmShaderType.Auto, out _);
            if (_visualMaterial != null && _visualMaterial.HasProperty(VmmMaterials.ColorId))
            {
                _visualMaterial.SetColor(VmmMaterials.ColorId, new Color(1f, 0.3f, 0.6f, 0.8f));
            }

            var sphere = VmmMaterials.CreatePart("Visual", go.transform, PrimitiveType.Sphere,
                Vector3.zero, Vector3.zero, Vector3.one * 0.03f, _visualMaterial);
            _visual = sphere.gameObject;
            _visual.SetActive(false);
            return go;
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            if (_visual != null) _visual.SetActive(Visualize);
        }

        // The hub drives the transform directly; do not apply the (hidden) Transform data input.
        public override void OnLateUpdate()
        {
        }

        protected override void OnDestroy()
        {
            if (_visualMaterial != null) Object.Destroy(_visualMaterial);
            base.OnDestroy();
        }

        public void SetPose(Vector3 position, Quaternion rotation)
        {
            if (GameObject != null) GameObject.transform.SetPositionAndRotation(position, rotation);
        }
    }
}
