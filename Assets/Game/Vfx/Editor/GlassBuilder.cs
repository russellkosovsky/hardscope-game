using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>The two materials of breaking glass, in Resources, where GlassService looks for them.</summary>
    public static class GlassBuilder
    {
        const string To = "Assets/Game/Vfx/Resources";

        [MenuItem("Hardscope/Effects/Glass")]
        public static void Build() { foreach (var n in new[] { "Piece", "Crack" }) Make(n); AssetDatabase.SaveAssets(); Debug.Log("[HS] glass materials built"); }
        static void Make(string n)
        {
            var path = $"{To}/M_Glass{n}.mat"; var s = Shader.Find("Hardscope/Fx/Glass" + n); if (!s || ShaderUtil.ShaderHasError(s)) { Debug.LogError("[HS] shader does not compile: Glass" + n); if (s) foreach (var m in ShaderUtil.GetShaderMessages(s)) Debug.LogError($"[HS] {m.file}:{m.line} {m.message}"); return; }
            var x = AssetDatabase.LoadAssetAtPath<Material>(path); if (!x) { x = new Material(s); AssetDatabase.CreateAsset(x, path); } x.shader = s; EditorUtility.SetDirty(x);
        }
        /// <summary>Both materials in one file for a finished game that was built without them: Tools/app.py play ... -- -hsGlass file. Goes to -hsOut.</summary>
        public static void Bundle()
        {
            AssetDatabase.ImportAsset("Assets/Game/Vfx/Shaders/HsGlass.hlsl", ImportAssetOptions.ForceUpdate); foreach (var n in new[] { "Piece", "Crack" }) AssetDatabase.ImportAsset($"Assets/Game/Vfx/Shaders/FxGlass{n}.shader", ImportAssetOptions.ForceUpdate); Build();
            var a = System.Environment.GetCommandLineArgs(); var i = System.Array.IndexOf(a, "-hsOut"); var dir = i >= 0 ? a[i + 1] : ".swarm/bundle"; Directory.CreateDirectory(dir);
            var b = new AssetBundleBuild { assetBundleName = "glass", assetNames = new[] { To + "/M_GlassPiece.mat", To + "/M_GlassCrack.mat" }, addressableNames = new[] { "M_GlassPiece", "M_GlassCrack" } }; var made = BuildPipeline.BuildAssetBundles(dir, new[] { b }, BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.StandaloneOSX); Debug.Log(made ? $"[HS] bundle in {dir}" : "[HS] FAIL no bundle");
        }
    }
}
