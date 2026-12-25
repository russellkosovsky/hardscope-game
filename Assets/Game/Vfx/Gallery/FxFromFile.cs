using System;
using System.IO;
using UnityEngine;

namespace Hardscope
{
    /// <summary>For looking at new recipes, shaders and textures in the finished game: -hsFx file puts the effects of an FxBundle in the place of the built ones.</summary>
    static class FxFromFile
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Load()
        {
            var file = ScenarioRunner.Arg("-hsFx"); if (file == null) return; var lib = Resources.Load<VfxLibrary>("VfxLibrary"); var bundle = File.Exists(file) ? AssetBundle.LoadFromFile(file) : null; if (!bundle || !lib) { Debug.LogError("[HS] -hsFx: cannot read " + file); return; }
            foreach (var g in bundle.LoadAllAssets<GameObject>())
            {
                if (!g.TryGetComponent<FxEffect>(out var e)) continue; var put = false; foreach (var list in new[] { lib.effects, lib.bursts }) { var i = Array.FindIndex(list, x => x && x.id == e.id); if (i >= 0) { list[i] = e; put = true; } }
                if (!put) { Array.Resize(ref lib.effects, lib.effects.Length + 1); lib.effects[^1] = e; } Debug.Log($"[HS] {e.id} comes from {Path.GetFileName(file)}");
            }
            foreach (var m in bundle.LoadAllAssets<Material>()) if (m.shader) Shaders[m.shader.name] = m.shader;
            if (Shaders.Count > 0) { Application.onBeforeRender += () => { if (Time.frameCount % 30 == 0) Swap(); }; Debug.Log("[HS] shaders from the bundle: " + string.Join(", ", Shaders.Keys)); }
        }
        static readonly System.Collections.Generic.Dictionary<string, Shader> Shaders = new();
        /// <summary>Whatever is drawn with a shader of these names takes the bundle's (FxBundle -hsAlso). Runs again and again, because bodies are made while the game runs.</summary>
        static void Swap() { if (Shaders.Count > 0) foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (m.shader && Shaders.TryGetValue(m.shader.name, out var s) && m.shader != s) m.shader = s; }
    }
}
