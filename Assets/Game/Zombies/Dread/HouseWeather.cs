using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Snow over the White House, and the Whiteout: for one round the storm runs through the house, one sees twelve metres. Two veils of flakes, both moved by the shader: one round the eye, one far and coarse, so that it also snows outside the windows. A picture of the roofs keeps the rooms dry.
    /// In 1814 it is ash with sparks in it, on the morning after a few flakes. It does not say it rains (RainWeather does), so nothing gets wet and nothing drums.
    /// </summary>
    public sealed class HouseWeather : MonoBehaviour
    {
        public const float In = 3f, Out = 5f, Sight = 12f;
        static readonly int RoofId = Shader.PropertyToID("_HsSnowRoof"), Rect = Shader.PropertyToID("_HsSnowRect"), Height = Shader.PropertyToID("_HsSnowHeight"), Off = Shader.PropertyToID("_HsSnowOff"), Mix = Shader.PropertyToID("_HsSnowMix"), StormId = Shader.PropertyToID("_HsStorm"), Veil = Shader.PropertyToID("_Veil"), Wind = Shader.PropertyToID("_HsSnowWind"), Face = Shader.PropertyToID("_FaceColor");
        /// <summary>0 = an ordinary night, 1 = the storm is in the house.</summary>
        public float Strength { get; private set; }
        Texture2D _roof; Vector3 _off; bool _storm; Volume _look; VolumeProfile _profile; FogVolumeComponent _fog; ColorAdjustments _grey; MaterialPropertyBlock _near, _far; DreadKit _kit; Bounds _everywhere = new(Vector3.zero, Vector3.one * 5000f);

        public void Storm(bool on) => _storm = on;

        void Start()
        {
            _kit = DreadKit.Get(); _near = new MaterialPropertyBlock(); _far = new MaterialPropertyBlock(); _near.SetVector(Veil, new Vector4(15f, 9f, 15f, 1f)); _far.SetVector(Veil, new Vector4(54f, 22f, 54f, 3.1f)); Roofs();
            _profile = ScriptableObject.CreateInstance<VolumeProfile>(); _fog = _profile.Add<FogVolumeComponent>(); _grey = _profile.Add<ColorAdjustments>(); _look = new GameObject("Storm").AddComponent<Volume>(); _look.transform.SetParent(transform, false); _look.isGlobal = true; _look.priority = 30f; _look.sharedProfile = _profile; _look.enabled = false;
            _fog.analyticFogEnabled.Override(true); _fog.analyticFogDensityMode.Override(AnalyticFogDensityMode.Constant); _fog.analyticFogColor.Override(new Color(0.105f, 0.122f, 0.140f)); _fog.analyticFogDensity.Override(0f); _fog.cutoffDistance.Override(64f); _fog.maxFogDistance.Override(400f); _grey.saturation.Override(0f); _grey.contrast.Override(0f);
        }
        void OnDestroy() { QuestArt.Said.Clear(); Shader.SetGlobalFloat(StormId, 0f); if (_profile) Destroy(_profile); if (_roof) Destroy(_roof); }

        /// <summary>Heights of the map from above, once, by rays. Under a roof no flake falls.</summary>
        void Roofs()
        {
            var area = MapInfo.Current.playArea; area.Expand(new Vector3(30f, 0f, 30f)); const int n = 288; var top = area.max.y + 6f; var range = area.size.y + 30f; var ask = new NativeArray<RaycastCommand>(n * n, Allocator.TempJob); var hit = new NativeArray<RaycastHit>(n * n, Allocator.TempJob); var q = new QueryParameters(1 << Layers.Default, false, QueryTriggerInteraction.Ignore);
            for (var z = 0; z < n; z++) for (var x = 0; x < n; x++) ask[z * n + x] = new RaycastCommand(new Vector3(area.min.x + area.size.x * (x + 0.5f) / n, top, area.min.z + area.size.z * (z + 0.5f) / n), Vector3.down, q, range); RaycastCommand.ScheduleBatch(ask, hit, 512).Complete();
            var px = new float[n * n]; for (var i = 0; i < px.Length; i++) px[i] = hit[i].colliderEntityId != default ? hit[i].distance : range; ask.Dispose(); hit.Dispose(); _roof = new Texture2D(n, n, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; _roof.SetPixelData(px, 0); _roof.Apply(false, true);
            Shader.SetGlobalTexture(RoofId, _roof); Shader.SetGlobalVector(Rect, new Vector4(area.min.x, area.min.z, 1f / area.size.x, 1f / area.size.z)); Shader.SetGlobalVector(Height, new Vector4(top, n));
        }

        void Update()
        {
            var dt = Time.deltaTime; /* paused it is 0: nothing moves, but the flakes must be drawn */ Strength = Mathf.MoveTowards(Strength, _storm ? 1f : 0f, dt / (_storm ? In : Out)); var k = Mathf.SmoothStep(0f, 1f, Strength); var t = Time.time; var gust = 0.75f + 0.25f * Mathf.Sin(t * 0.8f) * Mathf.Sin(t * 0.31f + 1f);
            var fire = HouseMood.Now == HouseMood.Kind.Fire1814; var few = HouseMood.Now == HouseMood.Kind.Morning; var wind = Vector3.Lerp(new Vector3(0.75f, -1.15f, 0.35f), new Vector3(8.5f, -2.2f, 3.5f), k) * Mathf.Lerp(1f, gust, k); if (fire) wind = new Vector3(0.5f, -0.65f, 0.3f); _off += wind * dt; for (var i = 0; i < 3; i++) if (Mathf.Abs(_off[i]) > 5400f) _off[i] = 0f;
            Shader.SetGlobalVector(Off, _off); Shader.SetGlobalVector(Wind, wind); Shader.SetGlobalVector(Mix, new Vector4(few ? 0.12f : Mathf.Lerp(0.75f, 1f, k), k, fire ? 1f : 0f, t)); Shader.SetGlobalFloat(StormId, k);
            var tier = QualitySettings.GetQualityLevel(); var under = Local.View && Local.View.transform.position.y < -2.6f; if (_kit && _kit.snow && (!under || k > 0.01f)) { var r = new RenderParams(_kit.snow) { worldBounds = _everywhere, shadowCastingMode = ShadowCastingMode.Off, layer = 0, matProps = _near }; Graphics.RenderMesh(r, _kit.flakes, 0, Matrix4x4.identity); if (tier > 0 && !under) { r.matProps = _far; Graphics.RenderMesh(r, _kit.flakes, 0, Matrix4x4.identity); } }
            var on = k > 0.001f; if (_look.enabled != on) _look.enabled = on; if (!on) { Letters(0f); return; } var inside = under ? 0.5f : 1f;
            // The haze of the map ends near the eye, behind it comes this one, which has a colour of its own and so is grey also where no lamp burns.
            _look.weight = 1f; _fog.cutoffDistance.value = Mathf.Lerp(64f, 2f, Mathf.Clamp01(k * 3f)); _fog.analyticFogDensity.value = Mathf.Clamp01((k - 0.2f) / 0.8f) * 3f / Sight * Mathf.Lerp(0.85f, 1.1f, gust) * inside; _fog.maxFogDistance.value = Mathf.Lerp(12f, 400f, k * k); _grey.saturation.value = -45f * k; _grey.contrast.value = -14f * k; Letters(_fog.analyticFogDensity.value);
        }

        MaterialPropertyBlock _ink; bool _faint;
        /// <summary>What is written on plates and papers fades like the thing it stands on; else black letters hang in the white. The sheet one holds before one's eyes stays as it is.</summary>
        void Letters(float thick)
        {
            if (thick <= 0f && !_faint) return; _faint = thick > 0f; _ink ??= new MaterialPropertyBlock(); var eye = Local.View ? Local.View.transform.position : Vector3.zero;
            foreach (var t in QuestArt.Said) { if (!t) continue; if (!_faint) { t.renderer.SetPropertyBlock(null); continue; } _ink.SetColor(Face, new Color(1f, 1f, 1f, Mathf.Exp(-thick * Mathf.Max(0f, Vector3.Distance(eye, t.transform.position) - _fog.cutoffDistance.value)))); t.renderer.SetPropertyBlock(_ink); }
        }
    }
}
