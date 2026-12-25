using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Keeps lamps lit. URP 17.7 switches a material's glow off whenever the editor loads it, unless the material carries the flag RealtimeDirectEmission, which EnableKeyword("_EMISSION") alone does not set.
    /// In a script that makes a glowing material, call m.Glow(colour) and nothing else. Tools/land.py refuses materials that have an emission colour but would not glow.
    /// Apply() repairs the files. A build repairs what goes into the app and puts the files back as they were (ForBuild).
    /// </summary>
    public static class MaterialCare
    {
        const string Root = "Assets/Game"; const MaterialGlobalIlluminationFlags Direct = MaterialGlobalIlluminationFlags.RealtimeDirectEmission, Black = MaterialGlobalIlluminationFlags.EmissiveIsBlack; static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Toggle = Shader.PropertyToID("_Emission");

        /// <summary>map = where it glows, null = all over. baked = the lightmapper counts it as a light source too: for big glowing faces only, a small lamp has a Light beside it and would make the bake noisy.</summary>
        public static Material Glow(this Material m, Color color, Texture map = null, bool baked = false)
        {
            m.SetColor(Emission, color); if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", map);
            m.globalIlluminationFlags = baked ? Direct | MaterialGlobalIlluminationFlags.BakedEmission : Direct; Switch(m); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>WorldLit has a tick box for its glow as well, and the editor sets the keyword from that.</summary>
        static void Switch(Material m) { m.EnableKeyword("_EMISSION"); if (m.HasProperty(Toggle)) m.SetFloat(Toggle, 1); }

        [MenuItem("Hardscope/Build/Light the Lamps")]
        public static void Apply()
        {
            var lit = new List<string>();
            foreach (var path in AssetDatabase.FindAssets("t:Material", new[] { Root }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m || !m.shader || !m.HasProperty(Emission) || m.GetColor(Emission).maxColorComponent < 0.001f || !m.shader.keywordSpace.FindKeyword("_EMISSION").isValid) continue;
                var flags = (m.globalIlluminationFlags & ~Black) | Direct; if (m.globalIlluminationFlags == flags && m.IsKeywordEnabled("_EMISSION") && (!m.HasProperty(Toggle) || m.GetFloat(Toggle) > 0.5f)) continue;
                m.globalIlluminationFlags = flags; Switch(m); EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); lit.Add(Path.GetFileNameWithoutExtension(path));
            }
            Debug.Log($"[HS] material care: {lit.Count} materials glow again{(lit.Count > 0 ? ": " + string.Join(", ", lit.Take(12)) + (lit.Count > 12 ? "..." : "") : "")}");
        }

        /// <summary>Repaired materials, equal pictures shared, until it is disposed; then every material file is what it was before, and nothing is left for the editor to save on its way out.</summary>
        public sealed class ForBuild : IDisposable
        {
            readonly Dictionary<string, byte[]> _files = Directory.GetFiles(Root, "*.mat", SearchOption.AllDirectories).ToDictionary(f => f, File.ReadAllBytes);
            public ForBuild() { Apply(); SharedTextures.Apply(); }
            public void Dispose()
            {
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (EditorUtility.IsPersistent(m)) EditorUtility.ClearDirty(m);
                foreach (var (f, bytes) in _files) if (File.Exists(f) && !File.ReadAllBytes(f).AsSpan().SequenceEqual(bytes)) File.WriteAllBytes(f, bytes);
            }
        }
    }
}
