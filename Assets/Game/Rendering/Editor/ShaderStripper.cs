using System.Collections.Generic;
using System.Linq;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Keeps player builds short. URP's lit shaders multiply into thousands of variants; this game only ever runs a handful of lighting set-ups, so everything else is thrown away.
    /// If you add a renderer feature or change a pipeline setting that flips one of these keywords, change the table here too, or the built game will fall back to a wrong variant
    /// (the editor is not affected, so check in a build).
    /// </summary>
    class ShaderStripper : IPreprocessShaders, IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;
        /// <summary>Always on in this game (when the pass knows the keyword). On a Mac URP sets plain _SHADOWS_SOFT and passes the quality as a number; the _LOW/_MEDIUM/_HIGH keywords are for headsets.</summary>
        static readonly string[] AlwaysOn = { "_MAIN_LIGHT_SHADOWS_CASCADE", "_ADDITIONAL_LIGHT_SHADOWS", "_SHADOWS_SOFT", "REFLECTION_PROBE_ROTATION", "_CLUSTER_LIGHT_LOOP", "_REFLECTION_PROBE_BLENDING", "_REFLECTION_PROBE_BOX_PROJECTION", "_REFLECTION_PROBE_ATLAS", "PROBE_VOLUMES_L1" };
        static readonly string[] AlwaysOff =
        {
            "_MAIN_LIGHT_SHADOWS", "_MAIN_LIGHT_SHADOWS_SCREEN", "_ADDITIONAL_LIGHTS_VERTEX", "_SHADOWS_SOFT_LOW", "_SHADOWS_SOFT_MEDIUM", "_SHADOWS_SOFT_HIGH", "PROBE_VOLUMES_L2", "EVALUATE_SH_MIXED", "EVALUATE_SH_VERTEX", "_LIGHT_COOKIES", "_LIGHT_LAYERS",
            "_SCREEN_SPACE_IRRADIANCE", "_DBUFFER_MRT1", "_DBUFFER_MRT2", "LIGHTMAP_SHADOW_MIXING", "DYNAMICLIGHTMAP_ON", "LIGHTMAP_BICUBIC_SAMPLING", "LOD_FADE_CROSSFADE", "FOG_LINEAR", "FOG_EXP", "FOG_EXP2",
            "META_QUEST_LIGHTUNROLL", "META_QUEST_ORTHO_PROJ", "META_QUEST_NO_SPOTLIGHTS_LIGHT_LOOP", "_FOVEATED_RENDERING_NON_UNIFORM_RASTER", "DOTS_INSTANCING_ON", "_WRITE_RENDERING_LAYERS", "INSTANCING_ON", "PROCEDURAL_INSTANCING_ON"
        };
        static readonly string[] NeverUsed = { "Hidden/TerrainEngine", "Universal Render Pipeline/Terrain", "Hidden/Universal Render Pipeline/Terrain", "Universal Render Pipeline/2D", "Hidden/Light2D", "Hidden/Shadow2D", "Universal Render Pipeline/Nature", "Universal Render Pipeline/VR", "Hidden/Universal Render Pipeline/XR" };
        static readonly Dictionary<string, (int before, int after)> Tally = new(); static readonly HashSet<string> Skipped = new();

        public void OnPreprocessBuild(BuildReport report) { Tally.Clear(); Skipped.Clear(); }
        public void OnPostprocessBuild(BuildReport report)
        {
            foreach (var t in Tally.OrderByDescending(t => t.Value.after).Take(12)) Debug.Log($"[HS] shader variants {t.Key}: {t.Value.after} kept of {t.Value.before}");
            Debug.Log($"[HS] shader variants total: {Tally.Sum(t => t.Value.after)} kept of {Tally.Sum(t => t.Value.before)}");
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (data.Count == 0) return; var before = data.Count;
            if (NeverUsed.Any(n => shader.name.StartsWith(n))) data.Clear();
            else if (data[0].shaderKeywordSet.GetShaderKeywords() is not null)
            {
                bool Knows(string k) => shader.keywordSpace.FindKeyword(k) is { isValid: true } lk && UnityEditor.ShaderUtil.PassHasKeyword(shader, snippet.pass, lk, snippet.shaderType, data[0].shaderCompilerPlatform);
                var lit = Knows("_MAIN_LIGHT_SHADOWS_CASCADE") || Knows("LIGHTMAP_ON"); if (!lit) return;
                var on = AlwaysOn.Where(Knows).ToArray(); var off = AlwaysOff.Where(Knows).ToArray(); var screen = new[] { "_SCREEN_SPACE_OCCLUSION", "_DBUFFER_MRT3", "_VOLUMETRIC_FOG" }.Where(Knows).ToArray(); var ssr = Knows("_SCREEN_SPACE_REFLECTION"); var maps = Knows("LIGHTMAP_ON") && Knows("DIRLIGHTMAP_COMBINED"); var mask = Knows("SHADOWS_SHADOWMASK");
                var sets = data.Select(d => new HashSet<string>(d.shaderKeywordSet.GetShaderKeywords().Select(k => k.name))).ToList(); var live = Enumerable.Range(0, data.Count).ToList();
                // Each rule only narrows what is left. A rule nothing satisfies is skipped and reported, so a pass can never lose all its variants and vanish from the game.
                void Rule(string what, System.Func<HashSet<string>, bool> ok)
                {
                    var pass = live.Where(i => ok(sets[i])).ToList();
                    if (pass.Count > 0) live = pass; else if (Skipped.Add(shader.name + what)) Debug.Log($"[HS] stripper: no variant of {shader.name}/{snippet.passName} ({snippet.shaderType}) satisfies \"{what}\", rule skipped");
                }
                foreach (var k in on) Rule("+" + k, v => v.Contains(k));
                foreach (var k in off) Rule("-" + k, v => !v.Contains(k));
                // The world renders with all screen-space features, the gun camera with none; nothing in between exists.
                Rule("screen features", v => { var n = screen.Count(v.Contains); return (n == 0 || n == screen.Length) && !(ssr && screen.Length > 0 && n == 0 && v.Contains("_SCREEN_SPACE_REFLECTION")); });
                // Lightmapped surfaces always have directional maps and a shadowmask.
                if (maps) Rule("lightmaps", v => v.Contains("LIGHTMAP_ON") == v.Contains("DIRLIGHTMAP_COMBINED") && !(mask && v.Contains("LIGHTMAP_ON") && !v.Contains("SHADOWS_SHADOWMASK")));
                for (var i = data.Count - 1; i >= 0; i--) if (!live.Contains(i)) data.RemoveAt(i);
            }
            Tally.TryGetValue(shader.name, out var t); Tally[shader.name] = (t.before + before, t.after + data.Count);
        }
    }
}
