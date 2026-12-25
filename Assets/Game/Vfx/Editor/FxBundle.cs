using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Effects with their materials, textures and shaders for the finished game, without a build: one short editor run, then as many quick ones as you like (FxFromFile).
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.FxBundle.Build -- -hsOnly explosion/nuke -hsOut .swarm/fx.bundle
    ///   python3 -I Tools/app.py play NukeShow .swarm/look --seconds 300 -- -hsFx $PWD/.swarm/fx.bundle
    /// -hsAlso takes further assets with it, by path and parted by commas: a material of a body brings its shader, which then replaces the built one of the same name.
    /// </summary>
    public static class FxBundle
    {
        /// <summary>The mode's models and pictures in the same way (ZmArt, -hsArt): u.py method Hardscope.EditorTools.FxBundle.Art -- -hsTake "Sign_*.prefab,M_Figures.mat" -hsArtOut .swarm/art.bundle. Names below Zombies/Resources/Zm.</summary>
        public static void Art()
        {
            var paths = ScenarioRunner.Arg("-hsTake", "").Split(',').Where(p => p.Length > 0).SelectMany(p => Directory.GetFiles("Assets/Game/Zombies/Resources/Zm", p)).ToArray(); const string dir = "Library/FxBundle"; Directory.CreateDirectory(dir); var to = ScenarioRunner.Arg("-hsArtOut", ".swarm/art.bundle");
            var pipes = Directory.GetFiles("Assets/Game/Rendering/Pipeline", "URP_*.asset").ToDictionary(f => f, File.ReadAllBytes); var done = paths.Length > 0 && BuildPipeline.BuildAssetBundles(dir, new[] { new AssetBundleBuild { assetBundleName = "art", assetNames = paths } }, BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneOSX); foreach (var (f, b) in pipes) File.WriteAllBytes(f, b);
            if (!done) throw new Exception("the bundle failed"); Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(to))); File.Copy(dir + "/art", to, true); Debug.Log($"[HS] {paths.Length} pieces in {to}, {new FileInfo(to).Length / 1e6:0.0} MB");
        }

        public static void Build()
        {
            FxBuilder.Build(); var only = ScenarioRunner.Arg("-hsOnly", "").Split(','); var lib = AssetDatabase.LoadAssetAtPath<VfxLibrary>("Assets/Game/Vfx/Resources/VfxLibrary.asset"); var paths = lib.effects.Concat(lib.bursts).Where(e => only.Any(o => o.Length > 0 && e.id.StartsWith(o))).Select(AssetDatabase.GetAssetPath).ToArray();
            if (paths.Length == 0) throw new Exception("-hsOnly names no effect"); paths = paths.Concat(ScenarioRunner.Arg("-hsAlso", "").Split(',').Where(a => a.Length > 0)).ToArray(); const string dir = "Library/FxBundle"; Directory.CreateDirectory(dir); var to = ScenarioRunner.Arg("-hsOut", ".swarm/fx.bundle");
            var pipes = Directory.GetFiles("Assets/Game/Rendering/Pipeline", "URP_*.asset").ToDictionary(f => f, File.ReadAllBytes); // every build notes in them what it left out; that must not land
            var done = BuildPipeline.BuildAssetBundles(dir, new[] { new AssetBundleBuild { assetBundleName = "fx", assetNames = paths } }, BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneOSX); foreach (var (f, b) in pipes) File.WriteAllBytes(f, b); if (!done) throw new Exception("the bundle failed");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(to))); File.Copy(dir + "/fx", to, true); Debug.Log($"[HS] {string.Join(", ", paths.Select(Path.GetFileNameWithoutExtension))} in {to}, {new FileInfo(to).Length / 1e6:0.0} MB");
        }
    }
}
