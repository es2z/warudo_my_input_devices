// VmmDevices - shared base for the floating translucent devices.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Warudo.Core.Attributes;
using Warudo.Plugins.Core.Assets;
using Warudo.Plugins.Core.Assets.Character;

namespace VmmDevices
{
    public abstract class VmmDeviceAssetBase : GameObjectAsset
    {
        [Markdown(5)]
        public string ShaderStatus = "";

        [DataInput(100)]
        [Section("見た目")]
        [Label("基本色")]
        public Color BaseColor = new Color(0.55f, 0.82f, 1f, 1f);

        [DataInput(101)]
        [Label("不透明度")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float Opacity = 0.35f;

        [DataInput(105)]
        [Label("シェーダー")]
        [Description("半透明表示に使うシェーダー。表示がおかしい場合は切り替えてください。")]
        public VmmShaderType ShaderMode = VmmShaderType.Auto;

        [DataInput(106)]
        [Label("陰影の強さ (VRM/MToon のとき)")]
        [Description("0 で指定した色そのまま、上げるほど影になる面が暗くなります。")]
        [FloatSlider(0f, 1f, 0.01f)]
        public float ShadeStrength = 0.3f;

        // ---- press effects: glow and VMM "Text" effect, independently switchable ----------------

        [DataInput(120)]
        [Section("押したときのエフェクト")]
        [Label("押したところを光らせる")]
        public bool GlowOnPress = true;

        [DataInput(121)]
        [Label("発光色")]
        [HiddenIf(nameof(GlowOnPress), Is.False)]
        public Color GlowColor = new Color(1f, 0.9f, 0.45f, 1f);

        [DataInput(122)]
        [Label("発光の不透明度")]
        [HiddenIf(nameof(GlowOnPress), Is.False)]
        [FloatSlider(0f, 1f, 0.01f)]
        public float GlowOpacity = 0.9f;

        [DataInput(123)]
        [Label("発光が消えるまでの秒数")]
        [HiddenIf(nameof(GlowOnPress), Is.False)]
        [FloatSlider(0.05f, 2f, 0.01f)]
        public float GlowDecay = 0.3f;

        [DataInput(130)]
        [Label("Text エフェクト (VMagicMirror)")]
        [Description("押した場所から文字が飛び出します。発光と同時に使えます。")]
        public bool TextEffectEnabled = false;

        [DataInput(131)]
        [Label("表示する文字")]
        [HiddenIf(nameof(TextEffectEnabled), Is.False)]
        public VmmTextGlyphMode TextEffectGlyphs = VmmTextGlyphMode.Random;

        [DataInput(132)]
        [Label("文字の色")]
        [HiddenIf(nameof(TextEffectEnabled), Is.False)]
        public Color TextEffectColor = new Color(0f, 1f, 1f, 1f);

        [DataInput(133)]
        [Label("文字の不透明度")]
        [HiddenIf(nameof(TextEffectEnabled), Is.False)]
        [FloatSlider(0f, 1f, 0.01f)]
        public float TextEffectOpacity = 0.62f;

        [DataInput(134)]
        [Label("文字の大きさ (m)")]
        [HiddenIf(nameof(TextEffectEnabled), Is.False)]
        [FloatSlider(0.005f, 0.15f, 0.001f)]
        public float TextEffectSize = 0.03f;

        [DataInput(135)]
        [Label("飛ぶ速さ (m/秒)")]
        [HiddenIf(nameof(TextEffectEnabled), Is.False)]
        [FloatSlider(0f, 3f, 0.01f)]
        public float TextEffectSpeed = 0.5f;

        [DataInput(136)]
        [Label("表示時間 (秒)")]
        [HiddenIf(nameof(TextEffectEnabled), Is.False)]
        [FloatSlider(0.1f, 3f, 0.05f)]
        public float TextEffectLifetime = 0.4f;

        [DataInput(137)]
        [Label("1回に出す文字数")]
        [HiddenIf(nameof(TextEffectEnabled), Is.False)]
        [IntegerSlider(1, 20)]
        public int TextEffectCount = 5;

        [DataInput(138)]
        [Label("広がる角度 (度)")]
        [HiddenIf(nameof(TextEffectEnabled), Is.False)]
        [FloatSlider(0f, 90f, 1f)]
        public float TextEffectSpread = 20f;

        private VmmTextEffect _textEffect;

        /// <summary>Emit the VMM "Text" effect (if enabled). <paramref name="pressedLabel"/> is shown in "Pressed" glyph mode.</summary>
        protected void EmitTextEffect(Vector3 worldPosition, Vector3 up, string pressedLabel)
        {
            if (!TextEffectEnabled || !IsUsable) return;
            if (_textEffect == null) _textEffect = new VmmTextEffect("VMM Text Effect (" + Name + ")");
            var glyph = TextEffectGlyphs == VmmTextGlyphMode.Pressed && !string.IsNullOrEmpty(pressedLabel)
                ? pressedLabel
                : VmmTextEffect.RandomGlyph();
            var s = WorldScale;
            _textEffect.Emit(worldPosition, up, glyph, new VmmTextEffectSettings
            {
                Color = VmmMath.WithAlpha(TextEffectColor, TextEffectOpacity),
                Size = TextEffectSize * s,
                Speed = TextEffectSpeed * s,
                Lifetime = TextEffectLifetime,
                Count = TextEffectCount,
                Spread = TextEffectSpread,
            });
        }

        // Bumped when default values change, so settings saved with old defaults can be upgraded (see MigrateFrom).
        [DataInput(999)]
        [Hidden]
        public int DataVersion;

        protected virtual int CurrentDataVersion => 1;

        /// <summary>Upgrade values saved by an older version. Only change values that still equal the old default.</summary>
        protected virtual void MigrateFrom(int version)
        {
        }

        protected Material SharedMaterial;
        protected readonly List<VmmGlowPart> Parts = new List<VmmGlowPart>();
        protected readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        protected Transform ModelRoot;

        private int _builtShaderKey = int.MinValue;

        /// <summary>Shaders to try first when ShaderMode is Auto (null = UniUnlit → Sprites → Standard). Return a cached array.</summary>
        protected virtual string[] AutoShaderPreference => null;

        private int ShaderKey()
        {
            var pref = AutoShaderPreference;
            unchecked
            {
                return (int)ShaderMode * 397 ^ (pref != null && pref.Length > 0 ? pref[0].GetHashCode() : 0);
            }
        }
        private int _appearanceHash;
        private int _layoutHash;

        /// <summary>Default pose relative to the character root when the user adds the asset.</summary>
        protected abstract Vector3 DefaultLocalPosition { get; }
        protected virtual Vector3 DefaultLocalEuler => Vector3.zero;
        protected virtual float DefaultScale => 1f;

        /// <summary>Build renderers under <paramref name="root"/> (local space). Use AddPart().</summary>
        protected abstract void BuildModel(Transform root);

        /// <summary>Base color (alpha already applied) for a color slot.</summary>
        protected virtual Color GetSlotColor(int slot) => VmmMath.WithAlpha(BaseColor, Opacity);

        /// <summary>Hash of extra appearance inputs (subclass colors etc.).</summary>
        protected virtual int ExtraAppearanceHash() => 0;

        /// <summary>Hash of inputs that require rebuilding the model.</summary>
        protected virtual int LayoutHash() => 0;

        protected virtual void OnDeviceUpdate(float dt)
        {
        }

        protected override GameObject CreateGameObject()
        {
            var root = new GameObject("VMM " + GetType().Name);
            CreateMaterial();
            ModelRoot = new GameObject("Model").transform;
            ModelRoot.SetParent(root.transform, false);
            BuildModel(ModelRoot);
            _layoutHash = LayoutHash();
            _appearanceHash = 0;
            return root;
        }

        protected MeshRenderer AddPart(string name, Transform parent, PrimitiveType type,
            Vector3 localPosition, Vector3 localEuler, Vector3 localScale, int colorSlot, out VmmGlowPart part)
        {
            var mr = VmmMaterials.CreatePart(name, parent, type, localPosition, localEuler, localScale, SharedMaterial);
            part = new VmmGlowPart(mr, colorSlot);
            Parts.Add(part);
            return mr;
        }

        protected MeshRenderer AddPart(string name, Transform parent, PrimitiveType type,
            Vector3 localPosition, Vector3 localEuler, Vector3 localScale, int colorSlot = 0)
            => AddPart(name, parent, type, localPosition, localEuler, localScale, colorSlot, out _);

        protected MeshRenderer AddMeshPart(string name, Transform parent, Mesh mesh, Vector3 localPosition, int colorSlot,
            out VmmGlowPart part)
        {
            var mr = VmmMaterials.CreateMeshPart(name, parent, mesh, localPosition, SharedMaterial);
            part = new VmmGlowPart(mr, colorSlot);
            Parts.Add(part);
            return mr;
        }

        private void CreateMaterial()
        {
            if (SharedMaterial != null) Object.Destroy(SharedMaterial);
            SharedMaterial = VmmMaterials.CreateTransparent(ShaderMode, AutoShaderPreference, out var shaderName);
            _builtShaderKey = ShaderKey();
            ShaderStatus = "使用中のシェーダー: `" + shaderName + "`";
            foreach (var p in Parts)
            {
                if (p.Renderer != null) p.Renderer.sharedMaterial = SharedMaterial;
            }
        }

        private void RebuildModel()
        {
            Parts.Clear();
            if (ModelRoot != null) Object.Destroy(ModelRoot.gameObject);
            ModelRoot = new GameObject("Model").transform;
            ModelRoot.SetParent(GameObject.transform, false);
            BuildModel(ModelRoot);
            _appearanceHash = 0;
        }

        private int AppearanceHash()
        {
            unchecked
            {
                var h = 17;
                h = h * 31 + BaseColor.GetHashCode();
                h = h * 31 + Opacity.GetHashCode();
                h = h * 31 + GlowColor.GetHashCode();
                h = h * 31 + GlowOpacity.GetHashCode();
                h = h * 31 + ShadeStrength.GetHashCode();
                h = h * 31 + ExtraAppearanceHash();
                return h;
            }
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            if (!Active || GameObject == null) return;

            if (DataVersion < CurrentDataVersion)
            {
                MigrateFrom(DataVersion);
                SetDataInput(nameof(DataVersion), CurrentDataVersion, true);
            }

            if (_builtShaderKey != ShaderKey())
            {
                CreateMaterial();
                BroadcastDataInput(nameof(ShaderStatus));
                _appearanceHash = 0;
            }

            var layout = LayoutHash();
            if (layout != _layoutHash)
            {
                _layoutHash = layout;
                RebuildModel();
            }

            var appearance = AppearanceHash();
            var force = appearance != _appearanceHash;
            _appearanceHash = appearance;

            var dt = Time.deltaTime;
            var glow = VmmMath.WithAlpha(GlowColor, GlowOpacity);
            var shadeFactor = 1f - Mathf.Clamp01(ShadeStrength) * 0.6f;
            foreach (var p in Parts)
            {
                p.Tick(dt, GlowDecay);
                if (!GlowOnPress) p.Glow = 0f;
                p.Apply(Block, GetSlotColor(p.ColorSlot), glow, force, shadeFactor);
            }

            _textEffect?.Update(dt);
            if (!TextEffectEnabled) _textEffect?.Clear();

            OnDeviceUpdate(dt);
        }

        protected override void OnDestroy()
        {
            _textEffect?.Dispose();
            _textEffect = null;
            Parts.Clear();
            if (SharedMaterial != null) Object.Destroy(SharedMaterial);
            SharedMaterial = null;
            base.OnDestroy();
        }

        public override void OnUserAddToScene()
        {
            base.OnUserAddToScene();
            DataVersion = CurrentDataVersion; // new asset: already uses current defaults
            PlaceInFrontOfCharacter();
        }

        [Trigger(6)]
        [Label("キャラクターの前の初期位置に戻す")]
        [Description("VMagicMirror と同じ基準位置に、キャラクターの体格(胸の高さ・腕の長さ)に合わせて置き直します。")]
        public void PlaceInFrontOfCharacter()
        {
            var character = Scene?.GetAssets<CharacterAsset>().FirstOrDefault(c => c.Active && c.GameObject != null);
            var basePos = Vector3.zero;
            var baseRot = Quaternion.identity;
            var heightFactor = 1f;
            var armFactor = 1f;
            if (character != null)
            {
                basePos = character.GameObject.transform.position;
                baseRot = character.GameObject.transform.rotation;
                GetBodyFactors(character, out heightFactor, out armFactor);
            }

            if (Transform == null) return;
            var p = DefaultLocalPosition;
            var scaled = new Vector3(p.x * armFactor, p.y * heightFactor, p.z * armFactor);
            Transform.Position = basePos + baseRot * scaled;
            Transform.Rotation = (baseRot * Quaternion.Euler(DefaultLocalEuler)).eulerAngles;
            Transform.Scale = Vector3.one * (DefaultScale * armFactor);
            if (GameObject != null) Transform.ApplyAsLocalTransform(GameObject.transform);
            BroadcastDataInput(nameof(Transform));
        }

        /// <summary>
        /// VMagicMirror SettingAutoAdjuster: device layout is scaled by chest height (y) and arm length (x/z)
        /// relative to VMM's reference avatar (chest 0.89 m, upper+lower arm 0.378 m).
        /// </summary>
        public static void GetBodyFactors(CharacterAsset character, out float heightFactor, out float armFactor)
        {
            heightFactor = 1f;
            armFactor = 1f;
            var animator = character?.Animator;
            if (animator == null || character.GameObject == null) return;
            var rootY = character.GameObject.transform.position.y;

            var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            if (chest != null) heightFactor = (chest.position.y - rootY) / 0.89008f;
            else if (spine != null) heightFactor = (spine.position.y - rootY) / 0.78448f;

            var upper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var lower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (upper != null && lower != null && hand != null)
            {
                var armLength = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position);
                armFactor = armLength / 0.378f;
            }

            heightFactor = Mathf.Clamp(heightFactor, 0.3f, 3f);
            armFactor = Mathf.Clamp(armFactor, 0.3f, 3f);
        }

        // ---- helpers for the hub -------------------------------------------------------------

        public Transform Root => GameObject != null ? GameObject.transform : null;
        public bool IsUsable => Active && Enabled && GameObject != null;
        public Quaternion WorldRotation => Root != null ? Root.rotation : Quaternion.identity;
        public Vector3 Up => Root != null ? Root.up : Vector3.up;
        public Vector3 Forward => Root != null ? Root.forward : Vector3.forward;
        public Vector3 Right => Root != null ? Root.right : Vector3.right;
        public float WorldScale => Root != null ? Root.lossyScale.x : 1f;
    }
}
