// Port of VMagicMirror's "Text" typing effect (Prefabs/Particle/TypingEffectParticle/TypingParticleText.prefab).
// VMM: on each key press, 5 particles (bursts 2+2+1) leave a 20° cone, 0.4 s lifetime, speed 0.5-1, size 0.5-1x,
// spin ±1080°/s, size curve 0 -> 1 (13%) -> 1 (83%) -> 0, cyan with alpha 0.62, each showing a random glyph
// from an 11x8 glyph sheet. Playground has no ParticleSystem/texture assets, so this is a small TextMesh pool
// using Unity's built-in font.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Warudo.Core.Attributes;

namespace VmmDevices
{
    public enum VmmTextGlyphMode
    {
        [Label("ランダムな文字 (VMagicMirror と同じ)")] Random,
        [Label("押したキー・ボタンの名前")] Pressed,
    }

    public struct VmmTextEffectSettings
    {
        public Color Color;
        public float Size;      // max glyph height (m)
        public float Speed;     // max speed (m/s); each particle gets 50-100%
        public float Lifetime;  // seconds
        public int Count;
        public float Spread;    // cone half-angle (deg)
    }

    public sealed class VmmTextEffect
    {
        private const string RandomGlyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!?#$%&@*+=<>";
        private const int MaxParticles = 96;
        private const int FontSize = 64;

        private sealed class Particle
        {
            public GameObject Go;
            public Transform T;
            public TextMesh Text;
            public bool Alive;
            public float Age;
            public float Life;
            public Vector3 Velocity;
            public float Roll;
            public float Spin;
            public float Size;
        }

        private static Font _font;
        private readonly List<Particle> _particles = new List<Particle>();
        private readonly Transform _root;
        private Material _material;
        private bool _failed;

        public VmmTextEffect(string name)
        {
            _root = new GameObject(name).transform; // world space: not affected by the device's scale
        }

        public static string RandomGlyph() => RandomGlyphs[Random.Range(0, RandomGlyphs.Length)].ToString();

        public void Emit(Vector3 position, Vector3 up, string glyph, VmmTextEffectSettings s)
        {
            if (_failed || !EnsureResources()) return;
            if (up.sqrMagnitude < 1e-6f) up = Vector3.up;
            up.Normalize();
            for (var i = 0; i < Mathf.Max(1, s.Count); i++)
            {
                var p = Acquire();
                if (p == null) return;
                var axis = Vector3.Cross(up, Random.onUnitSphere);
                if (axis.sqrMagnitude < 1e-6f) axis = Vector3.Cross(up, Vector3.right);
                var dir = Quaternion.AngleAxis(Random.Range(0f, s.Spread), axis.normalized) * up;
                p.Alive = true;
                p.Age = -0.01f * (i / 2); // VMM bursts: 2 at 0 s, 2 at 0.01 s, 1 at 0.02 s
                p.Life = Mathf.Max(0.05f, s.Lifetime);
                p.Velocity = dir * (Random.Range(0.5f, 1f) * s.Speed);
                p.Roll = Random.Range(0f, 360f);
                p.Spin = Random.Range(-1080f, 1080f);
                p.Size = Random.Range(0.5f, 1f) * s.Size;
                p.T.position = position;
                p.T.localScale = Vector3.zero;
                p.Text.text = string.IsNullOrEmpty(glyph) ? RandomGlyph() : glyph;
                p.Text.color = s.Color;
                p.Go.SetActive(true);
            }
        }

        public void Update(float dt)
        {
            if (_particles.Count == 0) return;
            var cam = FindCamera();
            var camRot = cam != null ? cam.transform.rotation : Quaternion.identity;
            foreach (var p in _particles)
            {
                if (!p.Alive) continue;
                p.Age += dt;
                if (p.Age < 0f) continue;
                var t = p.Age / p.Life;
                if (t >= 1f)
                {
                    p.Alive = false;
                    p.Go.SetActive(false);
                    continue;
                }

                p.T.position += p.Velocity * dt;
                // billboard toward the camera, spinning around the view axis
                p.T.rotation = camRot * Quaternion.Euler(0f, 0f, p.Roll + p.Spin * p.Age);
                p.T.localScale = Vector3.one * (SizeCurve(t) * p.Size / (FontSize * 0.1f));
            }
        }

        public void Clear()
        {
            foreach (var p in _particles)
            {
                p.Alive = false;
                if (p.Go != null) p.Go.SetActive(false);
            }
        }

        public void Dispose()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
            if (_material != null) Object.Destroy(_material);
            _particles.Clear();
        }

        /// <summary>VMM size-over-lifetime curve: 0 → 1 by 13 %, hold, → 0 from 83 %.</summary>
        private static float SizeCurve(float t)
        {
            if (t < 0.127f) return Mathf.SmoothStep(0f, 1f, t / 0.127f);
            if (t < 0.833f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (t - 0.833f) / 0.167f);
        }

        private Particle Acquire()
        {
            foreach (var p in _particles)
            {
                if (!p.Alive) return p;
            }

            if (_particles.Count >= MaxParticles)
            {
                // reuse the oldest one
                Particle oldest = null;
                foreach (var p in _particles)
                {
                    if (oldest == null || p.Age / p.Life > oldest.Age / oldest.Life) oldest = p;
                }

                return oldest;
            }

            var go = new GameObject("Glyph");
            go.transform.SetParent(_root, false);
            var text = go.AddComponent<TextMesh>();
            text.font = _font;
            text.fontSize = FontSize;
            text.characterSize = 1f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontStyle = FontStyle.Bold;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            var particle = new Particle { Go = go, T = go.transform, Text = text };
            _particles.Add(particle);
            return particle;
        }

        private bool EnsureResources()
        {
            if (_font == null)
            {
                foreach (var name in new[] { "Arial.ttf", "LegacyRuntime.ttf" })
                {
                    try
                    {
                        _font = Resources.GetBuiltinResource<Font>(name);
                    }
                    catch
                    {
                        _font = null;
                    }

                    if (_font != null) break;
                }
            }

            if (_font == null)
            {
                _failed = true;
                return false;
            }

            if (_material == null)
            {
                _material = new Material(_font.material) { name = "VMM Text Effect" };
                // The default font shader draws on top of everything; ask for normal depth testing.
                _material.SetInt("unity_GUIZTestMode", (int)CompareFunction.LessEqual);
                _material.renderQueue = (int)RenderQueue.Transparent + 10;
            }

            return true;
        }

        private static Camera FindCamera()
        {
            var cam = Camera.main;
            if (cam != null && cam.isActiveAndEnabled) return cam;
            foreach (var c in Camera.allCameras)
            {
                if (c.isActiveAndEnabled && c.targetTexture == null) return c;
            }

            return Camera.allCameras.Length > 0 ? Camera.allCameras[0] : null;
        }
    }
}
