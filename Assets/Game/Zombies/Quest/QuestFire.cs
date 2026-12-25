using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>A fire of the house: a few tongues of flame in any colour and any size, with their light. Very cheap (one small mesh, the shader moves it). Lantern, hearths, braziers and standards all burn with it.</summary>
    public class QuestFire : MonoBehaviour
    {
        static readonly int Colour_ = Shader.PropertyToID("_Colour"), Size_ = Shader.PropertyToID("_Size"), Seed_ = Shader.PropertyToID("_Seed"); static MaterialPropertyBlock _block;
        MeshRenderer _flame; Light _light; float _height, _shown, _bright, _seed; Color _colour, _to; GameObject _plain;
        /// <summary>1 = as large as it was made, 0 = out. It grows and sinks towards this.</summary>
        public float Size { get; set; } public float Now => _shown; public Light Light => _light;
        /// <summary>Changes over in half a second.</summary>
        public Color Colour { get => _to; set => _to = value; }

        /// <summary>height in metres; tongues: 1 for a candle, 5 to 7 for a hearth; spread: how far they stand from each other; light 0 = none.</summary>
        public static QuestFire Make(Transform parent, Vector3 at, float height, int tongues, float spread, Color c, float light, float range)
        {
            var g = new GameObject("Fire"); g.transform.SetParent(parent, false); g.transform.localPosition = at; var f = g.AddComponent<QuestFire>(); f._height = height; f._colour = f._to = c; f._seed = Random.value * 50f; f._bright = light;
            var look = ZmArt.Material("QuestFlame"); if (look) { g.AddComponent<MeshFilter>().sharedMesh = Tongues(height, tongues, spread); f._flame = g.AddComponent<MeshRenderer>(); f._flame.sharedMaterial = look; f._flame.shadowCastingMode = ShadowCastingMode.Off; f._flame.receiveShadows = false; f._flame.lightProbeUsage = LightProbeUsage.Off; f._flame.reflectionProbeUsage = ReflectionProbeUsage.Off; }
            else { f._plain = QuestArt.Block(g.transform, "Flame", PrimitiveType.Capsule, Vector3.up * (height * 0.5f), new Vector3(height * 0.4f, height * 0.5f, height * 0.4f), c).gameObject; }
            if (light > 0f) f._light = QuestArt.Lamp(g.transform, Vector3.up * (height * 0.6f), c, light, range); f.Apply(); return f;
        }

        /// <summary>Every tongue is one card. The shader turns it to the eye: where it stands is in uv2, how large it is in uv3.</summary>
        static Mesh Tongues(float height, int n, float spread)
        {
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var at = new Vector4[n * 4]; var t = new int[n * 6]; var r = new System.Random(n * 31 + (int)(spread * 100f));
            for (var i = 0; i < n; i++)
            {
                var a = i * 2.4f; var d = n == 1 ? 0f : spread * Mathf.Sqrt((i + 0.3f) / n); var foot = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d * 0.6f); var tall = height * (n == 1 ? 1f : Mathf.Lerp(1f, 0.5f, d / Mathf.Max(0.001f, spread)) * (0.8f + 0.4f * (float)r.NextDouble()));
                for (var k = 0; k < 4; k++) { v[i * 4 + k] = foot; uv[i * 4 + k] = new Vector2(k is 1 or 2 ? 1 : 0, k > 1 ? 1 : 0); at[i * 4 + k] = new Vector4(tall * (0.62f + (n == 1 ? 0f : spread * 0.7f)), tall, i * 7.3f, 0f); }
                t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 2; t[i * 6 + 2] = i * 4 + 1; t[i * 6 + 3] = i * 4; t[i * 6 + 4] = i * 4 + 3; t[i * 6 + 5] = i * 4 + 2;
            }
            var m = new Mesh { name = "Tongues", vertices = v, uv = uv, triangles = t }; m.SetUVs(1, at); m.bounds = new Bounds(Vector3.up * height * 0.5f, new Vector3(spread * 2f + height, height * 1.4f, spread * 2f + height)); return m;
        }

        public void Set(float size, bool atOnce = false) { Size = size; if (!atOnce) return; _shown = size; _colour = _to; Apply(); }

        void Update()
        {
            var dt = Time.deltaTime; if (dt <= 0f) return; if (_shown <= 0f && Size <= 0f) return;
            _shown = Mathf.MoveTowards(_shown, Size, dt * (Size > _shown ? 1.6f : 1.1f)); _colour = Color.Lerp(_to, _colour, Mathf.Pow(0.5f, dt / 0.12f)); Apply();
        }
        void Apply()
        {
            var on = _shown > 0.005f; if (_flame && _flame.enabled != on) _flame.enabled = on; if (_plain && _plain.activeSelf != on) _plain.SetActive(on); if (_plain) { _plain.transform.localScale = new Vector3(0.4f, 0.5f, 0.4f) * (_height * _shown); QuestArt.Glow(_plain.GetComponent<Renderer>(), _colour * 2f, _colour); }
            if (_flame && on) { _block ??= new MaterialPropertyBlock(); _block.SetColor(Colour_, _colour); _block.SetFloat(Size_, _shown); _block.SetFloat(Seed_, _seed); _flame.SetPropertyBlock(_block); }
            if (!_light) return; if (_light.enabled != on) _light.enabled = on; if (!on) return; var t = Time.time; _light.color = _colour; _light.intensity = _bright * _shown * (0.86f + 0.24f * Mathf.PerlinNoise(t * 5.1f, _seed) - 0.1f * Mathf.PerlinNoise(t * 13f, _seed + 9f));
        }
        void OnDestroy() { if (_flame && TryGetComponent<MeshFilter>(out var f)) Destroy(f.sharedMesh); }
    }
}
