using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>One-time (re-runnable) project configuration: defines, layers, physics, player, quality and the URP assets.</summary>
    public static class ProjectSetup
    {
        const string Dir = "Assets/Game/Rendering/Pipeline";
        static readonly string[] Levels = { "Performance", "Balanced", "High", "Ultra" };

        /// <summary>Run first: turns on URP's volumetric fog code, which recompiles the pipeline.</summary>
        public static void Defines() { PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, new[] { "VOLUMETRIC_FOG" }); AssetDatabase.SaveAssets(); }

        [MenuItem("Hardscope/Project/Apply Setup")]
        public static void Apply() { LayersAndPhysics(); Player(); Pipeline(); AssetDatabase.SaveAssets(); Debug.Log("[HS] project setup applied"); }

        static void LayersAndPhysics()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var layers = tm.FindProperty("layers");
            foreach (var (i, n) in Layers.Names) layers.GetArrayElementAtIndex(i).stringValue = n;
            tm.ApplyModifiedPropertiesWithoutUndo();
            var allow = new (int, int)[]
            {
                (Layers.Player, Layers.Default), (Layers.Player, Layers.PlayerClip), (Layers.Player, Layers.Actor), (Layers.Actor, Layers.Default), (Layers.Actor, Layers.PlayerClip), (Layers.Actor, Layers.Actor),
                (Layers.Ragdoll, Layers.Default), (Layers.Ragdoll, Layers.Ragdoll), (Layers.Debris, Layers.Default), (Layers.Projectile, Layers.Default), (Layers.Projectile, Layers.BulletClip), (Layers.Projectile, Layers.Actor)
            };
            for (var a = Layers.Player; a <= Layers.Interact; a++)
                for (var b = 0; b <= Layers.Interact; b++)
                    Physics.IgnoreLayerCollision(a, b, !allow.Any(p => p == (a, b) || p == (b, a)));
            Physics.gravity = new Vector3(0, -14f, 0); Physics.defaultSolverIterations = 8; Physics.queriesHitBackfaces = false; Physics.autoSyncTransforms = false; Physics.reuseCollisionCallbacks = true;
            var time = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]); time.FindProperty("Maximum Allowed Timestep").floatValue = 0.1f; time.ApplyModifiedPropertiesWithoutUndo(); // Time.maximumDeltaTime = 0.1f would not be saved. The physics step stays at 50 Hz, everything is tuned on it
        }

        static void Player()
        {
            PlayerSettings.companyName = "Hardscope"; PlayerSettings.productName = "HARDSCOPE"; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.hardscope.game"); PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.macRetinaSupport = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true;
            PlayerSettings.gcIncremental = true; PlayerSettings.graphicsJobs = true; PlayerSettings.SplashScreen.show = false;
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var input = ps.FindProperty("activeInputHandler"); if (input != null) input.intValue = 1; var stats = ps.FindProperty("submitAnalytics"); if (stats != null) stats.boolValue = false; /* the game sends nothing, Unity's hardware statistics included */ ps.ApplyModifiedPropertiesWithoutUndo();
            EditorSettings.serializationMode = SerializationMode.ForceText;
        }

        static void Pipeline()
        {
            Directory.CreateDirectory(Dir);
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Dir + "/Renderer.asset");
            if (!rd)
            {
                rd = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd, Dir + "/Renderer.asset"); ResourceReloader.ReloadAllNullIn(rd, "Packages/com.unity.render-pipelines.universal");
                rd.renderingMode = RenderingMode.ForwardPlus; rd.depthPrimingMode = DepthPrimingMode.Disabled;
                Feature(rd, typeof(ScreenSpaceAmbientOcclusion)); Feature(rd, typeof(DecalRendererFeature)); // No screen space reflections: they never showed in the finished game, and with them in the renderer URP throws away every shader variant without them (then decals, occlusion and fog vanish where they are switched off). Wet ground mirrors baked probes.
                var fog = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.VolumetricFogRendererFeature");
                if (fog != null) Feature(rd, fog); else Debug.LogError("Volumetric fog is not compiled in: run ProjectSetup.Defines first");
                EditorUtility.SetDirty(rd);
            }
            // Index 1: first-person gun and arms, drawn by an overlay camera. No screen-space features, so nothing from the world bleeds onto the gun.
            var vm = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Dir + "/Renderer_Viewmodel.asset");
            if (!vm) { vm = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(vm, Dir + "/Renderer_Viewmodel.asset"); ResourceReloader.ReloadAllNullIn(vm, "Packages/com.unity.render-pipelines.universal"); vm.renderingMode = RenderingMode.ForwardPlus; EditorUtility.SetDirty(vm); }
            // Without this asset URP silently skips all post-processing.
            rd.postProcessData = vm.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            // The gun camera also culls the world so that it still casts shadows onto the gun, but only the gun is drawn.
            vm.prepassLayerMask = vm.opaqueLayerMask = vm.transparentLayerMask = 1 << Layers.Viewmodel; EditorUtility.SetDirty(rd); EditorUtility.SetDirty(vm);
            var rps = Levels.Select((n, i) => Asset(rd, vm, n, i)).ToArray();
            GraphicsSettings.defaultRenderPipeline = rps[2];
            var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var list = q.FindProperty("m_QualitySettings"); list.arraySize = 4;
            for (var i = 0; i < 4; i++)
            {
                var e = list.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = Levels[i]; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = rps[i];
                e.FindPropertyRelative("vSyncCount").intValue = 1; e.FindPropertyRelative("anisotropicTextures").intValue = 2; e.FindPropertyRelative("lodBias").floatValue = new[] { 1f, 1.4f, 2f, 3f }[i];
                e.FindPropertyRelative("skinWeights").intValue = 4; e.FindPropertyRelative("globalTextureMipmapLimit").intValue = 0; e.FindPropertyRelative("shadowmaskMode").intValue = 1;
                var x = e.FindPropertyRelative("excludedTargetPlatforms"); if (x != null) x.arraySize = 0;
            }
            q.FindProperty("m_CurrentQuality").intValue = 2; q.ApplyModifiedPropertiesWithoutUndo(); QualitySettings.SetQualityLevel(2, true);
        }

        static UniversalRenderPipelineAsset Asset(UniversalRendererData rd, UniversalRendererData vm, string name, int i)
        {
            var path = $"{Dir}/URP_{name}.asset"; var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!a) { a = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(a, path); }
            var s = new SerializedObject(a); var list = s.FindProperty("m_RendererDataList"); list.arraySize = 2; list.GetArrayElementAtIndex(0).objectReferenceValue = rd; list.GetArrayElementAtIndex(1).objectReferenceValue = vm;
            void Set(string p, object v)
            {
                var sp = s.FindProperty(p); if (sp == null) { Debug.LogError("URP asset has no " + p); return; }
                switch (v) { case bool b: sp.boolValue = b; break; case int n: sp.intValue = n; break; case float f: sp.floatValue = f; break; case Vector3 v3: sp.vector3Value = v3; break; }
            }
            Set("m_RequireDepthTexture", true); Set("m_RequireOpaqueTexture", i > 0); Set("m_SupportsHDR", true); Set("m_HDRColorBufferPrecision", i >= 3 ? 1 : 0);
            Set("m_MSAA", new[] { 1, 2, 2, 4 }[i]); Set("m_RenderScale", new[] { 0.5f, 0.6f, 0.7f, 1f }[i]);
            Set("m_LightProbeSystem", 1); Set("m_ProbeVolumeSHBands", 1);
            Set("m_MainLightShadowmapResolution", new[] { 1024, 2048, 4096, 4096 }[i]); Set("m_AdditionalLightShadowsSupported", true); Set("m_AdditionalLightsShadowmapResolution", new[] { 1024, 2048, 2048, 4096 }[i]);
            Set("m_ReflectionProbeBlending", true); Set("m_ReflectionProbeBoxProjection", true);
            Set("m_ShadowDistance", new[] { 40f, 60f, 80f, 110f }[i]); Set("m_ShadowCascadeCount", new[] { 2, 3, 4, 4 }[i]); Set("m_Cascade4Split", new Vector3(0.08f, 0.22f, 0.5f)); Set("m_SoftShadowsSupported", true); Set("m_SoftShadowQuality", 2);
            Set("m_SupportsLightLayers", false); Set("m_SupportsLightCookies", false); Set("m_EnableLODCrossFade", false); Set("m_ShEvalMode", 3); // same on every tier: see ShaderStripper
            Set("m_ColorGradingMode", 1); Set("m_ColorGradingLutSize", 32); Set("m_UseAdaptivePerformance", false);
            // Spatial upscaling only: temporal ones smear at this speed and switch MSAA off. The first one the Mac supports is used, so Intel Macs fall through to FSR 1.
            var up = s.FindProperty("m_UpscalerPriority"); var ids = new[] { ("apple.metalfx-spatial", "MetalFX Spatial"), ("amd.fsr1", "FidelityFX Super Resolution 1.0"), ("unity.auto", "Auto (Bilinear or Nearest-Neighbor)") }; up.arraySize = ids.Length;
            for (var k = 0; k < ids.Length; k++) { var e = up.GetArrayElementAtIndex(k); e.FindPropertyRelative("upscalerId").stringValue = ids[k].Item1; e.FindPropertyRelative("upscalerName").stringValue = ids[k].Item2; }
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); return a;
        }

        public static ScriptableRendererFeature Feature(UniversalRendererData rd, Type t)
        {
            var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t); f.name = t.Name; AssetDatabase.AddObjectToAsset(f, rd); rd.rendererFeatures.Add(f);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
            var so = new SerializedObject(rd); so.Update(); var map = so.FindProperty("m_RendererFeatureMap"); map.arraySize = rd.rendererFeatures.Count; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id; so.ApplyModifiedPropertiesWithoutUndo();
            return f;
        }
    }
}
