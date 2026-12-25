using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Turns GameSettings into pipeline settings, live. Works on a private copy of the tier's URP asset, so nothing in the project changes while playing.
    /// On the first launch it picks a tier for this Mac, and as long as the first match runs below 60 pictures a second it steps down, one tier after the other. A tier the player chose is never touched.
    /// </summary>
    public class GraphicsApplier : MonoBehaviour
    {
        /// <summary>Millions of pixels rendered before upscaling at "render scale 100 %". The screen may be anything; this is what the GPU pays for.</summary>
        static readonly float[] Budget = { 1.0f, 1.5f, 2.3f, 4.2f };
        const float SlowFrame = 1f / 57f; const int Samples = 900;
        static readonly int NoOpaque = Shader.PropertyToID("_HsNoOpaque");
        static GraphicsApplier _me; UniversalRenderPipelineAsset _copy; Volume _volume; VolumeProfile _profile; int _tier = -1; Vector2Int _screen; readonly List<float> _frames = new(Samples);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install() { if (_me) return; var g = new GameObject("Graphics"); DontDestroyOnLoad(g); _me = g.AddComponent<GraphicsApplier>(); g.AddComponent<ScreenState>(); g.AddComponent<ShadowBudget>(); }

        void Awake()
        {
            var d = GameSettings.Data;
            if (d.autoQuality < 0) { d.quality = d.autoQuality = Detect(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize, SystemInfo.systemMemorySize); GameSettings.Save(); Debug.Log($"Graphics: {SystemInfo.graphicsDeviceName}, {SystemInfo.systemMemorySize / 1024} GB, tier {d.quality}"); }
            _profile = ScriptableObject.CreateInstance<VolumeProfile>(); _volume = gameObject.AddComponent<Volume>(); _volume.isGlobal = true; _volume.priority = 100; _volume.sharedProfile = _profile;
            GameSettings.Changed += Apply; Apply();
        }
        void OnDestroy() { GameSettings.Changed -= Apply; if (_copy) { QualitySettings.renderPipeline = Resolve(_tier); Destroy(_copy); } }
        static readonly UniversalRenderPipelineAsset[] Originals = new UniversalRenderPipelineAsset[4];
        static UniversalRenderPipelineAsset Resolve(int tier) => Originals[Mathf.Clamp(tier, 0, 3)];

        /// <summary>Milliseconds of the slowest one per cent of the pictures on the dearest map, tier by tier, on the Mac all of this is measured on (M3 Pro; docs/PERF.md).</summary>
        static readonly float[] Worst = { 7.2f, 11f, 15.5f, 20.6f };
        const float Smooth = 1000f / 60;
        /// <summary>
        /// Tier 0-3 for a machine: the best one that stays at 60 pictures a second even in the dearest places of the dearest map. The numbers of our own Mac, divided by how much graphics power the other one has: an estimate, so the first match checks it (After).
        /// Public and pure so it can be tested against Macs we do not have.
        /// </summary>
        public static int Detect(string gpu, int videoMb, int memoryMb) { var power = Power(gpu, videoMb); var tier = 0; for (var t = 1; t < 4; t++) if (Worst[t] / power <= Smooth) tier = t; return memoryMb < 9000 ? Mathf.Min(tier, 1) : tier; }
        /// <summary>Graphics power, an M3 Pro = 1. From public benchmarks; of Macs that came later, a careful guess.</summary>
        static float Power(string gpu, int videoMb)
        {
            gpu ??= ""; var i = gpu.IndexOf("Apple M", System.StringComparison.OrdinalIgnoreCase);
            if (i >= 0)
            {
                var gen = 0; for (var k = i + 7; k < gpu.Length && char.IsDigit(gpu[k]); k++) gen = gen * 10 + gpu[k] - '0'; gen = Mathf.Clamp(gen, 1, 6); bool Is(string kind) => gpu.Contains(kind);
                return (Is("Ultra") ? new[] { 2.6f, 3.4f, 4f } : Is("Max") ? new[] { 1.4f, 1.8f, 2.1f, 2.5f } : Is("Pro") ? new[] { 0.8f, 0.95f, 1f, 1.3f } : new[] { 0.4f, 0.55f, 0.6f, 0.7f, 0.9f }) is var row && gen <= row.Length ? row[gen - 1] : row[^1];
            }
            if (gpu.Contains("AMD") || gpu.Contains("Radeon")) return videoMb >= 15000 ? 1f : videoMb >= 7500 ? 0.7f : 0.45f; return gpu.Contains("Intel") ? 0.12f : 0.67f;
        }
        /// <summary>What a match teaches: its typical frame time in seconds in, the tier and scale to go on with out.</summary>
        public static (int tier, float scale) After(float typical, int tier, float scale) => typical <= SlowFrame ? (tier, scale) : tier > 0 ? (tier - 1, scale) : (0, Mathf.Min(scale, 0.75f));
        /// <summary>Share of the screen's own resolution to render at.</summary>
        public static float Scale(int tier, int width, int height, float user) => Mathf.Clamp(Mathf.Sqrt(Budget[Mathf.Clamp(tier, 0, 3)] * 1e6f / Mathf.Max(1f, (float)width * height)) * Mathf.Clamp(user, 0.5f, 1.5f), 0.4f, 1f);

        /// <summary>Shows a tier without saving it, for measuring and for previews in the settings menu. -1 = back to the player's choice.</summary>
        public static void Preview(int tier) { if (!_me) return; _me._preview = tier; _me.Apply(); }
        int _preview = -1;

        void Apply()
        {
            var d = GameSettings.Data; var tier = Mathf.Clamp(_preview >= 0 ? _preview : d.quality, 0, 3);
            if (tier != _tier)
            {
                QualitySettings.SetQualityLevel(tier, true); var own = QualitySettings.renderPipeline as UniversalRenderPipelineAsset; if (!own || own == _copy) own = Resolve(tier); Originals[tier] = own; if (!own) return;
                var old = _copy; _copy = Instantiate(own); _copy.name = own.name + " (live)"; QualitySettings.renderPipeline = _copy; if (old) Destroy(old); _tier = tier; Tier(tier); Fit();
            }
            Shader.SetGlobalFloat(NoOpaque, _copy && _copy.supportsCameraOpaqueTexture ? 0 : 1);
            QualitySettings.vSyncCount = d.vsync ? 1 : 0; Application.targetFrameRate = d.vsync ? -1 : d.fpsCap > 0 ? d.fpsCap : -1;
            // Settings that are the player's taste, laid over whatever look the map has.
            var grain = Get<FilmGrain>(); grain.active = !d.filmGrain; grain.intensity.Override(0); var blur = Get<MotionBlur>(); blur.active = d.motionBlur; blur.intensity.Override(0.35f); blur.quality.Override(MotionBlurQuality.Low); blur.clamp.Override(0.03f);
            var gamma = Get<LiftGammaGain>(); gamma.active = Mathf.Abs(d.brightness) > 0.01f; gamma.gamma.Override(new Vector4(1, 1, 1, Mathf.Clamp(d.brightness, -1f, 1f) * 0.35f));
            Rescale();
        }

        /// <summary>
        /// A map of many rooms (ShadowSight says so) gets less than its tier gives elsewhere, where nobody can see it: the moon's shadow maps end at 40 m, in three steps instead of four (the first two stay as sharp, and further off the baked shadows hold).
        /// </summary>
        public static bool Rooms { get => _rooms; set { if (_rooms == value) return; _rooms = value; if (_me && _me._copy) { _me.Fit(); _me.Rescale(); } } }
        static bool _rooms; const float Indoors = 40f;
        void Fit()
        {
            var own = Resolve(_tier); if (!own) return; _copy.shadowDistance = _rooms ? Mathf.Min(own.shadowDistance, Indoors) : own.shadowDistance; _copy.shadowCascadeCount = _rooms ? Mathf.Min(own.shadowCascadeCount, 3) : own.shadowCascadeCount;
            if (_rooms && own.shadowCascadeCount > 3) _copy.cascade3Split = (Vector2)own.cascade4Split * (own.shadowDistance / Indoors); else _copy.cascade3Split = own.cascade3Split; _copy.hdrColorBufferPrecision = HDRColorBufferPrecision._32Bits;
        }

        /// <summary>What a tier may change besides the URP asset: resolution and sample counts of the screen effects, never whether fog, occlusion or decals exist (ShaderStripper relies on that).</summary>
        void Tier(int t)
        {
            // Ultra has the occlusion, fog and colour of High. Finer ones cost it 19 of 27 ms on an M3 Pro, occlusion at full size alone 10, and side by side nobody can tell them apart (docs/PERF.md); its pixels, edges, lamps and distances are what one sees.
            var ao = Get<ScreenSpaceAmbientOcclusionVolumeOverride>(); ao.active = true; ao.SetAllOverridesTo(false); ao.quality = t == 0 ? ScreenSpaceAmbientOcclusionQuality.Low : ScreenSpaceAmbientOcclusionQuality.Medium; Override(ao, "m_Quality");
            var fog = Get<FogVolumeComponent>(); fog.SetAllOverridesTo(false); fog.active = true; fog.screenResolutionPercentage.Override(t == 0 ? 6.25f : 8f); fog.volumeSliceCount.Override(t == 0 ? 32 : 48); if (t == 0) fog.lightFilter.Override(VolumetricFogLightFilter.DirectionalOnly);
        }
        static void Override(VolumeComponent c, string field) { if (c.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(c) is VolumeParameter p) p.overrideState = true; }
        T Get<T>() where T : VolumeComponent => _profile.TryGet<T>(out var c) ? c : _profile.Add<T>();

        void Rescale() { _screen = new Vector2Int(Screen.width, Screen.height); if (_copy) _copy.renderScale = Scale(_tier, _screen.x, _screen.y, GameSettings.Data.renderScale); }

        void Update()
        {
            if (Screen.width != _screen.x || Screen.height != _screen.y) Rescale();
            var d = GameSettings.Data; if (Application.isBatchMode || _preview >= 0 || d.autoStepped || d.quality != d.autoQuality || d.quality == 0 && d.renderScale < 0.8f || Match.Current is not { Phase: MatchPhase.Playing } || !Application.isFocused || Time.timeScale < 0.5f || Time.captureDeltaTime > 0) return;
            _frames.Add(Time.unscaledDeltaTime); if (_frames.Count < Samples) return;
            _frames.Sort(); var typical = _frames[Samples * 7 / 10]; _frames.Clear();
            // Until it is fast enough or nothing is left to give: then it is never looked at again.
            var (tier, scale) = After(typical, d.quality, d.renderScale); d.autoStepped = tier == d.quality && scale == d.renderScale; if (!d.autoStepped) { d.quality = d.autoQuality = tier; d.renderScale = scale; Debug.Log($"Graphics: {typical * 1000:0.0} ms per frame, stepping down to tier {d.quality}, scale {d.renderScale:0.00}"); }
            GameSettings.Save();
        }
    }
}
