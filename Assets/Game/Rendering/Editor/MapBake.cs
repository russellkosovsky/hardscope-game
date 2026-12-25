using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Bakes a map scene: navigation, lightmaps, probe volumes and reflection probes.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.MapBake.Run -- -hsScene MP_Drydock -hsBake draft|final|nav
    /// </summary>
    public static class MapBake
    {
        public static void Run()
        {
            var path = Shots.Resolve(ScenarioRunner.Arg("-hsScene")); var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single); var mode = ScenarioRunner.Arg("-hsBake", "draft"); MapSceneCheck.Begin(path); Bake(mode);
            EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); MapSceneCheck.Finish(path, mode != "nav");
        }

        public static void Bake(string mode)
        {
            CloseGrain.Apply(false); var t = Stopwatch.StartNew(); var scene = EditorSceneManager.GetActiveScene(); var dir = Path.GetDirectoryName(scene.path)?.Replace('\\', '/');
            foreach (var s in UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Exclude))
            {
                s.BuildNavMesh(); var p = $"{dir}/NavMesh_{s.name}.asset"; var data = s.navMeshData;
                if (AssetDatabase.GetAssetPath(data) != p) { AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(data, p); }
                EditorUtility.SetDirty(s); Debug.Log($"[HS] navmesh {s.name}: {(data ? data.sourceBounds.ToString() : "EMPTY")}");
            }
            if (mode == "nav") return;
            var final = mode == "final"; var asset = $"{dir}/{scene.name}_Lighting.lighting"; var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(asset);
            if (!ls) { ls = new LightingSettings { name = scene.name }; AssetDatabase.CreateAsset(ls, asset); }
            ls.bakedGI = true; ls.realtimeGI = false; ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU; ls.mixedBakeMode = MixedLightingMode.Shadowmask;
            ls.directSampleCount = final ? 64 : 16; ls.indirectSampleCount = final ? 1024 : 128; ls.environmentSampleCount = final ? 512 : 64; ls.maxBounces = final ? 4 : 2; ls.lightmapResolution = final ? 16 : 6; ls.lightmapMaxSize = 2048; ls.lightmapPadding = 4;
            ls.directionalityMode = LightmapsMode.CombinedDirectional; ls.lightmapCompression = LightmapCompression.HighQuality; ls.ao = true; ls.aoMaxDistance = 1.2f; ls.aoExponentIndirect = 1.2f; ls.prioritizeView = false; ls.filteringMode = LightingSettings.FilterMode.Advanced;
            ls.denoiserTypeDirect = ls.denoiserTypeIndirect = ls.denoiserTypeAO = LightingSettings.DenoiserType.OpenImage; ls.filterTypeDirect = ls.filterTypeIndirect = ls.filterTypeAO = LightingSettings.FilterType.Gaussian; ls.filteringGaussianRadiusIndirect = 2;
            EditorUtility.SetDirty(ls); Lightmapping.SetLightingSettingsForScene(scene, ls);
            var ok = Lightmapping.Bake();
            var maps = LightmapSettings.lightmaps.Length; Debug.Log($"[HS] lighting bake {(ok ? "ok" : "FAILED")}: {maps} lightmaps, {UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude).Length} reflection probes, {UnityEngine.Object.FindObjectsByType<ProbeVolume>(FindObjectsInactive.Exclude).Length} probe volumes in {t.Elapsed.TotalSeconds:0}s");
        }
    }
}
