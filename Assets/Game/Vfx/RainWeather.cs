using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Rain for a map: put one in the scene (or let MapKit add it), set the amount and wind. At load it photographs the map's heights from above once, so rain stops at roofs.
    /// It also drives the ripples in WorldLit puddles and HarbourWater, and optional lightning. Drops: about 0.1 ms on the GPU, nothing on the CPU.
    /// </summary>
    public class RainWeather : MonoBehaviour
    {
        [Range(0, 1)] public float amount = 0.8f;
        public Vector2 wind = new(1.6f, 0.6f);
        [Tooltip("Seconds between flashes, 0 = no lightning")] public Vector2 lightning = new(14, 38);
        [Tooltip("Set by the effects builder")] public Material drops, splashes; public Mesh quads;
        static readonly int Roof = Shader.PropertyToID("_HsRoof"), Rect = Shader.PropertyToID("_HsRoofRect"), Height = Shader.PropertyToID("_HsRoofHeight"), Wind = Shader.PropertyToID("_HsRainWind"), Rain = Shader.PropertyToID("_HsRain");
        /// <summary>For the Nuke of Zombies: 1 = the drops hang still in the air, and what share of them its wave has blown away. Whoever sets them puts them back.</summary>
        public static float Hold, Swept;
        /// <summary>How much rain this map has, 0 = dry.</summary>
        public static float Falling { get; private set; }
        float _clock;

        Texture2D _roof; float _next, _bolt = -9f; Light _flash; Bounds _everywhere;

        void Start()
        {
            var area = MapInfo.Current ? MapInfo.Current.playArea : new Bounds(Vector3.zero, new Vector3(80, 40, 80)); area.Expand(new Vector3(16, 0, 16)); const int N = 384; var top = area.max.y + 5f; var range = area.size.y + 20f; var px = new float[N * N];
            // Rays instead of a depth camera: works the same on every GPU, and only happens once.
            for (var z = 0; z < N; z++) for (var x = 0; x < N; x++) { var p = new Vector3(area.min.x + area.size.x * (x + 0.5f) / N, top, area.min.z + area.size.z * (z + 0.5f) / N); px[z * N + x] = Physics.Raycast(p, Vector3.down, out var h, range, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? h.distance / range : 1f; }
            _roof = new Texture2D(N, N, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; _roof.SetPixelData(px, 0); _roof.Apply(false, true);
            Shader.SetGlobalTexture(Roof, _roof); Shader.SetGlobalVector(Rect, new Vector4(area.min.x, area.min.z, 1f / area.size.x, 1f / area.size.z)); Shader.SetGlobalVector(Height, new Vector4(top, range)); _everywhere = new Bounds(Vector3.zero, Vector3.one * 5000); _next = Time.time + 6f;
            if (lightning.y > 0) { _flash = new GameObject("Lightning").AddComponent<Light>(); _flash.transform.SetParent(transform, false); _flash.type = LightType.Directional; _flash.color = new Color(0.72f, 0.82f, 1f); _flash.shadows = LightShadows.None; _flash.intensity = 0; _flash.enabled = false; }
        }
        void OnDisable() { Falling = 0f; Shader.SetGlobalVector(Rain, Vector4.zero); if (_flash) _flash.enabled = false; }
        void OnDestroy() { if (_roof) Destroy(_roof); }

        void Update()
        {
            _clock = _clock <= 0f ? Time.time : _clock + Time.deltaTime * (1f - Hold); Falling = amount; Shader.SetGlobalVector(Wind, new Vector4(wind.x, wind.y, amount * (1f - Swept), _clock)); Shader.SetGlobalVector(Rain, new Vector4(amount, _clock));
            if (amount > 0.01f && quads) { var r = new RenderParams(drops) { worldBounds = _everywhere, shadowCastingMode = ShadowCastingMode.Off, layer = 0 }; Graphics.RenderMesh(r, quads, 0, Matrix4x4.identity); r.material = splashes; Graphics.RenderMesh(r, quads, 0, Matrix4x4.identity); }
            if (!_flash) return;
            if (Time.time >= _next) { _bolt = Time.time; _next = Time.time + Random.Range(lightning.x, lightning.y); _flash.transform.rotation = Quaternion.Euler(Random.Range(35f, 65f), Random.Range(0f, 360f), 0); Weather.RaiseThunder(Random.Range(0.6f, 3.2f)); }
            var t = Time.time - _bolt; var v = t < 0.07f ? 1f : t < 0.16f ? 0.15f : t < 0.24f ? 0.8f : t < 0.7f ? 0.35f * (0.7f - t) : 0f; _flash.enabled = v > 0f; _flash.intensity = v * 2.6f;
        }
    }
}
