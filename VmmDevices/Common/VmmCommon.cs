// VmmDevices - VMagicMirror-style floating devices for Warudo (Playground scripts)
// Behaviour ported from VMagicMirror (MIT License, (c) 獏星(ばくすたー)). See NOTICE.md.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Warudo.Core.Attributes;

namespace VmmDevices
{
    public static class VmmConst
    {
        public const string Category = "VMM Devices";
    }

    public enum VmmShaderMode
    {
        [Label("自動 (UniUnlit → Sprites → Standard)")] Auto,
        [Label("UniGLTF/UniUnlit")] UniUnlit,
        [Label("Sprites/Default")] Sprites,
        [Label("Standard (Fade)")] Standard,
    }

    public static class VmmMath
    {
        /// <summary>VMM HandIKIntegrator.CubicEase: x in [0,1] -> y in [0,1]</summary>
        public static float CubicEase(float t)
        {
            t = Mathf.Clamp01(t);
            return 2f * t * t * (1.5f - t);
        }

        /// <summary>Frame-rate independent exponential approach factor (for Lerp(a, b, factor)).</summary>
        public static float Damp(float speed, float dt) => 1f - Mathf.Exp(-speed * dt);

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    /// <summary>
    /// Runtime material/mesh helpers. Playground cannot load Unity assets,
    /// so we only use shaders that already exist in Warudo's build and Unity built-in primitive meshes.
    /// </summary>
    public static class VmmMaterials
    {
        public static readonly int ColorId = Shader.PropertyToID("_Color");

        private static readonly Dictionary<PrimitiveType, Mesh> MeshCache = new Dictionary<PrimitiveType, Mesh>();

        public static Material CreateTransparent(VmmShaderMode mode, out string shaderName)
        {
            foreach (var name in Candidates(mode))
            {
                var shader = Shader.Find(name);
                if (shader == null || !shader.isSupported) continue;
                var mat = new Material(shader) { name = "VMM Device (" + name + ")" };
                SetupTransparent(mat, name);
                shaderName = name;
                return mat;
            }

            shaderName = "(見つかりません)";
            return null;
        }

        private static IEnumerable<string> Candidates(VmmShaderMode mode)
        {
            switch (mode)
            {
                case VmmShaderMode.UniUnlit:
                    yield return "UniGLTF/UniUnlit";
                    break;
                case VmmShaderMode.Sprites:
                    yield return "Sprites/Default";
                    break;
                case VmmShaderMode.Standard:
                    yield return "Standard";
                    break;
            }

            // fallback chain
            yield return "UniGLTF/UniUnlit";
            yield return "Sprites/Default";
            yield return "Standard";
            yield return "Unlit/Color"; // opaque last resort
        }

        private static void SetupTransparent(Material m, string shaderName)
        {
            switch (shaderName)
            {
                case "UniGLTF/UniUnlit":
                    // Same as UniGLTF.UniUnlit.UniUnlitUtil.SetRenderMode(Transparent)
                    m.SetInt("_BlendMode", 2);
                    m.SetInt("_CullMode", 2);
                    m.SetInt("_VColBlendMode", 0);
                    m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.EnableKeyword("_ALPHABLEND_ON");
                    m.DisableKeyword("_VERTEXCOL_MUL");
                    m.renderQueue = (int)RenderQueue.Transparent;
                    break;
                case "Standard":
                    m.SetFloat("_Mode", 2f); // Fade
                    m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.EnableKeyword("_ALPHABLEND_ON");
                    m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    m.renderQueue = (int)RenderQueue.Transparent;
                    break;
                case "Sprites/Default":
                    m.renderQueue = (int)RenderQueue.Transparent;
                    break;
            }

            if (m.HasProperty(ColorId)) m.SetColor(ColorId, Color.white);
        }

        public static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            if (MeshCache.TryGetValue(type, out var cached) && cached != null) return cached;
            // CreatePrimitive also adds a collider; we only borrow the built-in mesh and discard the object.
            var tmp = GameObject.CreatePrimitive(type);
            var mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);
            MeshCache[type] = mesh;
            return mesh;
        }

        public static MeshRenderer CreatePart(string name, Transform parent, PrimitiveType type,
            Vector3 localPosition, Vector3 localEuler, Vector3 localScale, Material material)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            t.localRotation = Quaternion.Euler(localEuler);
            t.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = GetPrimitiveMesh(type);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mr;
        }

        public static void SetColor(Renderer r, MaterialPropertyBlock block, Color c)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetColor(ColorId, c);
            r.SetPropertyBlock(block);
        }
    }

    /// <summary>A renderer with a base color and a decaying glow (key flash, button press...).</summary>
    public sealed class VmmGlowPart
    {
        public MeshRenderer Renderer;
        public float Glow;          // 0..1 current glow amount
        public bool Held;           // keep glow at 1 while held (e.g. gamepad button pressed)
        public int ColorSlot;       // which base color to use (device specific)
        private float _lastApplied = -1f;
        private Color _lastBase;

        public VmmGlowPart(MeshRenderer r, int colorSlot)
        {
            Renderer = r;
            ColorSlot = colorSlot;
        }

        public void Tick(float dt, float decaySeconds)
        {
            if (Held) Glow = 1f;
            else if (Glow > 0f) Glow = Mathf.Max(0f, Glow - dt / Mathf.Max(0.01f, decaySeconds));
        }

        public void Apply(MaterialPropertyBlock block, Color baseColor, Color glowColor, bool force)
        {
            if (!force && Mathf.Approximately(_lastApplied, Glow) && _lastBase == baseColor) return;
            _lastApplied = Glow;
            _lastBase = baseColor;
            var c = Color.Lerp(baseColor, glowColor, Glow);
            VmmMaterials.SetColor(Renderer, block, c);
        }
    }
}
