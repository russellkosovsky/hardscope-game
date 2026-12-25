using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Light on the glass of an enemy sniper's scope: whoever is being aimed at from afar can see where from, before the shot. Shines only toward where the scope points, so a scope sweeping past winks. The picture and the material are made in code.
    /// </summary>
    public static class ScopeGlint
    {
        /// <summary>Degrees off the line of the scope within which it shines fully, and beyond which not at all.</summary>
        public const float Full = 6f, None = 13f;
        const float Nearest = 9f;
        static Material _mat; static Mesh _quad; static MaterialPropertyBlock _look; static readonly int Tint = Shader.PropertyToID("_Color");

        /// <summary>0-1: how brightly this one's scope shines at a point.</summary>
        public static float At(Actor b, Vector3 eye)
        {
            var d = b.CurrentWeapon; if (!b.IsAlive || !d || !d.scopeOverlay || b.Aimed < 0.55f) return 0f; var to = eye - b.EyePosition; var dist = to.magnitude; if (dist < Nearest) return 0f;
            return Mathf.InverseLerp(None, Full, Vector3.Angle(b.AimDirection, to)) * Mathf.InverseLerp(0.55f, 0.9f, b.Aimed) * Mathf.InverseLerp(Nearest, Nearest + 6f, dist);
        }

        /// <summary>Puts a light on the scope of every enemy sniper that points at this camera. Call once a frame.</summary>
        public static void Show(System.Collections.Generic.List<Actor> all, Actor viewer, Camera cam, Transform parent, float now)
        {
            var n = 0; var eye = cam.transform.position;
            for (var i = 0; i < all.Count && n < Lights.Length; i++)
            {
                var b = all[i]; if (!b.IsAlive || !b.IsHostileTo(viewer)) continue; var k = At(b, eye); if (k <= 0.01f) continue; if (!_mat) Make(); var r = Lights[n]; if (!r) Lights[n] = r = New(parent);
                var at = b.EyePosition + b.AimDirection * 0.45f + Vector3.up * 0.04f; var twinkle = 0.72f + 0.28f * Mathf.PerlinNoise(now * 9f, b.Id * 3.7f);
                // About the same size on the screen at any distance, through a scope as well.
                var size = Mathf.Clamp(Vector3.Distance(at, eye) * 0.03f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / 0.577f, 0.3f, 3.2f) * Mathf.Lerp(0.6f, 1f, k * twinkle);
                r.transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - eye, cam.transform.up)); r.transform.localScale = Vector3.one * size; _look.SetColor(Tint, new Color(6f * k * twinkle, 5.8f * k * twinkle, 5.4f * k * twinkle, 1f)); r.SetPropertyBlock(_look); r.enabled = true; n++;
            }
            for (; n < Lights.Length; n++) if (Lights[n]) Lights[n].enabled = false;
        }
        static readonly MeshRenderer[] Lights = new MeshRenderer[6];
        static MeshRenderer New(Transform parent)
        {
            var go = new GameObject("Glint"); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = _quad; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = _mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }

        static void Make()
        {
            const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; var px = new Color[n * n];
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
            {
                var u = (x + 0.5f) / n * 2 - 1; var v = (y + 0.5f) / n * 2 - 1; var r = Mathf.Sqrt(u * u + v * v); float Ray(float along, float across) => Mathf.Exp(-across * across * 900f) * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(along)), 2.2f);
                var a = Mathf.Exp(-r * r * 70f) + 0.75f * Ray(u, v) + 0.45f * Ray(v, u) + 0.12f * Mathf.Exp(-r * r * 9f); px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(a) * Mathf.Clamp01((1 - r) * 5));
            }
            t.SetPixels(px); t.Apply(true, true); _mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = t, renderQueue = 3100, hideFlags = HideFlags.HideAndDontSave }; _look = new MaterialPropertyBlock();
            _quad = new Mesh { vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 2, 3, 1 }, hideFlags = HideFlags.HideAndDontSave };
        }
    }
}
