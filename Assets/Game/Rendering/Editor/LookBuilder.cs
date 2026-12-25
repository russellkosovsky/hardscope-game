using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Writes the look profiles in Assets/Game/Rendering/Looks. One film base (AgX, restrained bloom, grain, vignette, ambient occlusion, reflections, fog), then each place bends it.
    /// Every look keeps fog and ambient occlusion on: ShaderStripper only ships lighting variants with both. Brightness from the settings menu uses LiftGammaGain, so looks leave that one alone.
    /// </summary>
    public static class LookBuilder
    {
        const string Dir = "Assets/Game/Rendering/Looks";

        class Film
        {
            public VolumeProfile P; public Tonemapping Tone; public ColorAdjustments Color; public WhiteBalance White; public ShadowsMidtonesHighlights Smh; public SplitToning Split; public Bloom Bloom; public Vignette Vignette; public FilmGrain Grain; public ColorCurves Curves;
            public ScreenSpaceAmbientOcclusionVolumeOverride Ao; public ScreenSpaceReflectionVolumeSettings Ssr; public FogVolumeComponent Fog;
        }

        [MenuItem("Hardscope/Rendering/Build Looks")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Dir);
            // Gold, steel, wet. Low sun after rain: its light is deep orange, so the camera is set for it (temperature) and only the paint stays strong (SatSat): concrete is grey, guns are black, the shade is blue. The gold comes back where it is brightest (highlights): sun, sky around it, lit edges.
            // A sniper map: the air on it is nearly clear, the mist begins behind its walls at 75 m.
            Make("Look_Drydock", f =>
            {
                f.Color.postExposure.value = 0.55f; f.Tone.agxContrast.value = 1.7f; f.Color.saturation.value = 6; f.White.temperature.value = -26; f.Smh.shadows.value = new Vector4(0.94f, 1f, 1.07f, 0f); f.Smh.highlights.value = new Vector4(1.10f, 1f, 0.84f, 0f); f.Smh.highlightsStart.value = 0.45f; f.Smh.highlightsEnd.value = 1.6f;
                SatSat(f, (0, 0.40f), (0.55f, 0.36f), (0.85f, 0.50f), (1, 0.53f)); HueSat(f, (0.04f, 0.5f), (0.33f, 0.5f), (0.58f, 0.46f), (0.72f, 0.5f));
                Fog(f, new Color(0.80f, 0.78f, 0.76f), 0.0010f, 0f, 22f, 0.90f, 75f, new Color(0.80f, 0.68f, 0.50f), 0.007f); f.Ssr.reflectionStrength.value = 1f;
            });
            // Hard, dry, wide. Late-morning sun: the beige that lies on everything is taken off (temperature) and what is left of each colour is strengthened, so sand, canvas, plywood and steel part from each other under a blue sky.
            // A sniper map: targets at 50 m must stay crisp, so the haze belongs to the hills, and it is cool.
            Make("Look_Outpost", f =>
            {
                f.Color.postExposure.value = 0.4f; f.Tone.agxContrast.value = 1.8f; f.Color.saturation.value = 34; f.White.temperature.value = -10; f.Smh.shadows.value = new Vector4(0.98f, 1f, 1.02f, 0f);
                HueSat(f, (0.02f, 0.5f), (0.08f, 0.44f), (0.17f, 0.5f), (0.33f, 0.46f), (0.58f, 0.62f), (0.70f, 0.5f)); LumSat(f, (0, 0.24f), (0.10f, 0.30f), (0.45f, 0.5f), (1, 0.5f)); // smoke stays black, faces under canvas stay faces
                Fog(f, new Color(0.86f, 0.84f, 0.82f), 0.0004f, 1f, 16f, 0.55f, 80f, new Color(0.60f, 0.70f, 0.84f), 0.0038f); f.Bloom.intensity.value = 0.22f; f.Ssr.mode.value = ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled;
            });
            // Cold, wet, sodium. Moonlight against lamps. Deep blacks that still show a shape in them.
            Make("Look_Blackridge", f =>
            {
                f.Color.postExposure.value = 0.9f; f.Tone.agxContrast.value = 1.5f; f.Color.saturation.value = -4; f.White.temperature.value = -6; f.Smh.shadows.value = new Vector4(0.93f, 1f, 1.08f, 0.02f); f.Smh.highlights.value = new Vector4(1.02f, 1f, 0.96f, 0f);
                Fog(f, new Color(0.62f, 0.68f, 0.74f), 0.020f, 0.5f, 9f, 0.45f, 55f, new Color(0.035f, 0.045f, 0.058f), 0.010f); f.Bloom.intensity.value = 0.36f; f.Bloom.scatter.value = 0.72f; f.Vignette.intensity.value = 0.30f; f.Grain.intensity.value = 0.30f;
            });
            Highline(); WhiteHouse();
            Make("Look_Menu", f =>
            {
                f.Color.postExposure.value = 0.4f; f.Color.saturation.value = -4; f.Color.contrast.value = 10; f.Vignette.intensity.value = 0.36f; f.Split.shadows.value = new Color(0.44f, 0.50f, 0.55f); f.Split.highlights.value = new Color(0.55f, 0.51f, 0.45f);
                Fog(f, new Color(0.75f, 0.77f, 0.80f), 0.010f, 0f, 8f, 0.6f, 40f, new Color(0.10f, 0.11f, 0.12f), 0.002f);
            });
            // Laid over the map's look by ScreenState, weight 0-1.
            Overlay("Look_LowHealth", p => { var c = p.Add<ColorAdjustments>(); c.saturation.Override(-62); c.contrast.Override(5); c.postExposure.Override(0.4f); var v = p.Add<Vignette>(); v.color.Override(new Color(0.10f, 0.004f, 0.002f)); v.intensity.Override(0.42f); v.smoothness.Override(0.55f); p.Add<ChromaticAberration>().intensity.Override(0.22f); });
            Overlay("Look_Flash", p => { var c = p.Add<ColorAdjustments>(); c.postExposure.Override(5.5f); c.saturation.Override(-70); var b = p.Add<Bloom>(); b.intensity.Override(1.6f); b.threshold.Override(0.4f); b.scatter.Override(0.9f); p.Add<ChromaticAberration>().intensity.Override(0.8f); });
            System.IO.Directory.CreateDirectory("Assets/Game/Rendering/Resources"); var lp = "Assets/Game/Rendering/Resources/ScreenLooks.asset"; var sl = AssetDatabase.LoadAssetAtPath<ScreenLooks>(lp); if (!sl) { sl = ScriptableObject.CreateInstance<ScreenLooks>(); AssetDatabase.CreateAsset(sl, lp); }
            sl.lowHealth = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Dir + "/Look_LowHealth.asset"); sl.flash = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Dir + "/Look_Flash.asset"); EditorUtility.SetDirty(sl);
            // Scenes without a look still need fog on, or a build would ask for a lighting variant that was stripped.
            var fallback = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/DefaultVolumeProfile.asset");
            if (fallback) { if (!fallback.TryGet<FogVolumeComponent>(out var g)) { g = fallback.Add<FogVolumeComponent>(); g.name = nameof(FogVolumeComponent); AssetDatabase.AddObjectToAsset(g, fallback); } g.volumetricFogEnabled.Override(true); g.volumetricFogDensity.Override(0.0002f); EditorUtility.SetDirty(g); EditorUtility.SetDirty(fallback); }
            AssetDatabase.SaveAssets(); Debug.Log("[HS] looks built");
        }

        /// <summary>Dusk, lamps, height. Blue hour, high over a city after rain: cold air and wet concrete, warmth only from lamps, windows and the last strip of sunset. The city brings its own air (Highline/Shaders/Far.hlsl), so this fog stays thin: more of it is grey milk on every look down. Can be built on its own.</summary>
        public static void Highline() => Make("Look_Highline", f =>
        {
            f.Color.postExposure.value = 1.0f; f.Tone.agxContrast.value = 1.6f; f.Color.saturation.value = 6; HueSat(f, (0.02f, 0.5f), (0.10f, 0.42f), (0.17f, 0.45f), (0.33f, 0.5f), (0.58f, 0.54f), (0.70f, 0.5f)); // lamplight on block walls is warm, not mustard
            f.White.temperature.value = -6; f.Smh.shadows.value = new Vector4(0.93f, 1f, 1.08f, 0f); f.Smh.highlights.value = new Vector4(1.02f, 1f, 0.97f, 0f);
            Fog(f, new Color(0.55f, 0.66f, 0.84f), 0.0009f, -20f, 40f, 0.55f, 80f, new Color(0.035f, 0.055f, 0.095f), 0.0004f); f.Fog.maxFogDistance.value = 1600; f.Bloom.intensity.value = 0.34f; f.Bloom.scatter.value = 0.68f; f.Vignette.intensity.value = 0.26f; f.Ssr.reflectionStrength.value = 1f;
        });

        /// <summary>How strong a colour is, by hue (0 red, 0.08 orange, 0.17 yellow, 0.33 green, 0.58 sky, 0.67 blue) by how bright (linear, after exposure) or by how strong it was (0 grey, 1 pure). 0.5 leaves it alone, 0.4 takes a fifth away. Flat between equal keys.</summary>
        static void HueSat(Film f, params (float x, float y)[] keys) => f.Curves.hueVsSat.Override(Curve(true, keys));
        static void LumSat(Film f, params (float x, float y)[] keys) => f.Curves.lumVsSat.Override(Curve(false, keys));
        static void SatSat(Film f, params (float x, float y)[] keys) => f.Curves.satVsSat.Override(Curve(false, keys));
        static TextureCurve Curve(bool loop, (float x, float y)[] keys) => new(keys.Select(k => new Keyframe(k.x, k.y, 0, 0)).ToArray(), 0.5f, loop, new Vector2(0, 1));

        static void Fog(Film f, Color albedo, float density, float baseHeight, float topHeight, float forward, float reach, Color far, float farDensity)
        {
            var g = f.Fog; g.volumetricFogEnabled.value = true; g.volumetricFogDensityMode.value = VolumetricFogDensityMode.Height; g.volumetricFogAlbedo.value = albedo; g.volumetricFogDensity.value = density; g.volumetricFogBaseHeight.value = baseHeight; g.volumetricFogMaximumHeight.value = topHeight; g.anisotropy.value = forward; g.cutoffDistance.value = reach;
            g.analyticFogEnabled.value = true; g.analyticFogDensityMode.value = AnalyticFogDensityMode.Height; g.analyticFogBaseHeight.value = baseHeight; g.analyticFogMaximumHeight.value = topHeight * 2.5f; g.analyticFogColor.value = far; g.analyticFogDensity.value = farDensity; g.maxFogDistance.value = 600;
        }

        /// <summary>The White House three weeks after the end: a cold winter night, dirty and drained of colour, black where no fire burns. Can be built alone.</summary>
        [MenuItem("Hardscope/Rendering/Build Look White House")]
        public static void WhiteHouse()
        {
            Make("Look_WhiteHouse", f =>
            {
                f.Color.postExposure.value = 1.25f; f.Tone.agxContrast.value = 1.62f; f.Color.saturation.value = -14; f.White.temperature.value = -9; f.Smh.shadows.value = new Vector4(0.93f, 1f, 1.06f, 0.012f); f.Smh.highlights.value = new Vector4(1.03f, 1f, 0.94f, 0f);
                Fog(f, new Color(0.72f, 0.74f, 0.78f), 0.014f, 0f, 12f, 0.5f, 60f, new Color(0.075f, 0.052f, 0.042f), 0.008f); f.Bloom.intensity.value = 0.32f; f.Bloom.scatter.value = 0.68f; f.Vignette.intensity.value = 0.32f; f.Grain.intensity.value = 0.32f;
            });
            // 1814: laid over the look when the sky burns (ZmEra)
            Overlay("Look_WhiteHouse1814", p => { var c = p.Add<ColorAdjustments>(); c.postExposure.Override(0.85f); c.saturation.Override(14); c.colorFilter.Override(new Color(1f, 0.86f, 0.74f)); var w = p.Add<WhiteBalance>(); w.temperature.Override(18); var v = p.Add<Vignette>(); v.intensity.Override(0.34f); var b = p.Add<Bloom>(); b.intensity.Override(0.5f); var g = p.Add<FogVolumeComponent>(); g.volumetricFogAlbedo.Override(new Color(0.95f, 0.62f, 0.42f)); g.analyticFogColor.Override(new Color(0.26f, 0.075f, 0.025f)); g.analyticFogDensity.Override(0.011f); });
            Overlay("Look_WhiteHouseDawn", p => { var c = p.Add<ColorAdjustments>(); c.postExposure.Override(0.8f); c.saturation.Override(6); var w = p.Add<WhiteBalance>(); w.temperature.Override(6); var g = p.Add<FogVolumeComponent>(); g.volumetricFogAlbedo.Override(new Color(0.95f, 0.88f, 0.82f)); g.analyticFogColor.Override(new Color(0.55f, 0.44f, 0.38f)); g.analyticFogDensity.Override(0.007f); });
            AssetDatabase.SaveAssets();
        }

        static void Make(string name, Action<Film> bend)
        {
            var p = Fresh(name); T Add<T>() where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }
            var f = new Film { P = p, Tone = Add<Tonemapping>(), Color = Add<ColorAdjustments>(), White = Add<WhiteBalance>(), Smh = Add<ShadowsMidtonesHighlights>(), Split = Add<SplitToning>(), Bloom = Add<Bloom>(), Vignette = Add<Vignette>(), Grain = Add<FilmGrain>(), Curves = Add<ColorCurves>(), Ao = Add<ScreenSpaceAmbientOcclusionVolumeOverride>(), Ssr = Add<ScreenSpaceReflectionVolumeSettings>(), Fog = Add<FogVolumeComponent>() };
            f.Tone.mode.value = TonemappingMode.AgX; f.Tone.agxContrast.value = 1.45f;
            f.Bloom.threshold.value = 1.15f; f.Bloom.intensity.value = 0.28f; f.Bloom.scatter.value = 0.62f; f.Bloom.clamp.value = 60; f.Bloom.highQualityFiltering.value = false;
            f.Vignette.intensity.value = 0.22f; f.Vignette.smoothness.value = 0.45f; f.Grain.type.value = FilmGrainLookup.Thin1; f.Grain.intensity.value = 0.22f; f.Grain.response.value = 0.75f; f.Split.balance.value = 0;
            f.Ao.mode = ScreenSpaceAmbientOcclusionMode.GTAO; f.Ao.quality = ScreenSpaceAmbientOcclusionQuality.Medium; f.Ao.intensity = 0.9f; f.Ao.radius = 0.55f; f.Ao.directLightingStrength = 0.20f; f.Ao.falloffDistance = 70;
            var s = f.Ssr; s.mode.value = ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly; s.resolution.value = ScreenSpaceReflectionVolumeSettings.Resolution.Half; s.upscalingMethod.value = ScreenSpaceReflectionVolumeSettings.UpscalingMethod.Bilateral; s.marchingMethod.value = ScreenSpaceReflectionVolumeSettings.MarchingMethod.Hierarchical; s.maxRaySteps.value = 48; s.minimumSmoothness.value = 0.55f; s.smoothnessFadeStart.value = 0.75f; s.clampReflectedColor.value = true; s.maxColorValue.value = 12; s.screenEdgeFadeDistance.value = 0.15f;
            var g = f.Fog; g.screenResolutionPercentage.value = 12.5f; g.volumeSliceCount.value = 64; g.sliceDistributionUniformity.value = 0.6f; g.denoisingMode.value = VolumetricFogDenoisingMode.Gaussian; g.multipleScatteringIntensity.value = 0;
            bend(f); foreach (var c in p.components) EditorUtility.SetDirty(c); EditorUtility.SetDirty(p);
        }

        static void Overlay(string name, Action<VolumeProfile> fill) { var p = Fresh(name); fill(p); foreach (var c in p.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, p); } EditorUtility.SetDirty(p); }

        /// <summary>Empties an existing profile instead of replacing it, so scenes keep their reference.</summary>
        static VolumeProfile Fresh(string name)
        {
            var path = $"{Dir}/{name}.asset"; var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            foreach (var c in p.components.ToArray()) if (c) UnityEngine.Object.DestroyImmediate(c, true); p.components.Clear(); return p;
        }
    }
}
