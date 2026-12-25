using System;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Makes materials for the map shaders from existing surfaces, with the noise maps and keywords filled in. Read the comment on top of WorldLit.shader for what the settings do.</summary>
    public static class WorldMaterials
    {
        const string Tex = "Assets/Game/Rendering/Textures/";
        public enum Mapping { UV, Planar, Triplanar }
        static Texture2D Noise => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_WorldNoise.png");

        /// <summary>A WorldLit copy of a URP/Lit surface material. second = blended material (see _LAYER2). Call Wet and Worn on the result as needed.</summary>
        public static Material Make(string path, Material surface, Mapping mapping = Mapping.UV, float metersPerTile = 2f, Material second = null, Action<Material> tune = null)
        {
            var m = Asset(path, "Hardscope/WorldLit"); Copy(surface, m, ""); m.SetTexture("_WorldNoise", Noise); m.SetFloat("_Mapping", (int)mapping); m.SetFloat("_MetersPerTile", metersPerTile);
            foreach (Mapping k in Enum.GetValues(typeof(Mapping))) Key(m, "_MAPPING_" + k.ToString().ToUpperInvariant(), k == mapping);
            Key(m, "_LAYER2", second); m.SetFloat("_Layer2", second ? 1 : 0); if (second) { Copy(second, m, "2"); m.SetFloat("_MetersPerTile2", mapping == Mapping.UV ? surface.GetTextureScale("_BaseMap").x : metersPerTile); }
            tune?.Invoke(m); EditorUtility.SetDirty(m); return m;
        }
        public static Material Wet(this Material m, float wetness = 0.6f, float puddles = 0.35f, float puddleMeters = 7f) { m.SetFloat("_WetnessOn", 1); Key(m, "_WETNESS", true); m.SetFloat("_Wetness", wetness); m.SetFloat("_PuddleAmount", puddles); m.SetFloat("_PuddleMeters", puddleMeters); EditorUtility.SetDirty(m); return m; }
        public static Material Worn(this Material m, Color bare, float metallic = 1f, float smoothness = 0.55f) { m.SetFloat("_EdgeWear", 1); Key(m, "_EDGEWEAR", true); m.SetColor("_WearColor", bare); m.SetFloat("_WearMetallic", metallic); m.SetFloat("_WearSmoothness", smoothness); EditorUtility.SetDirty(m); return m; }
        public static Material Water(string path) { var m = Asset(path, "Hardscope/HarbourWater"); m.SetTexture("_WaveMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_WaterWaves_N.png")); m.SetTexture("_WorldNoise", Noise); EditorUtility.SetDirty(m); return m; }
        public static Material Cutout(string path, Texture2D colour, Texture2D normal = null, float wind = 0, float translucency = 0) { var m = Asset(path, "Hardscope/Cutout"); m.SetTexture("_BaseMap", colour); if (normal) m.SetTexture("_BumpMap", normal); m.SetFloat("_Wind", wind); m.SetFloat("_Translucency", translucency); m.doubleSidedGI = true; EditorUtility.SetDirty(m); return m; }
        public static Material Haze(string path, float strength = 0.008f) { var m = Asset(path, "Hardscope/HeatHaze"); m.SetTexture("_WorldNoise", Noise); m.SetFloat("_Strength", strength); EditorUtility.SetDirty(m); return m; }

        static void Copy(Material from, Material to, string n)
        {
            foreach (var t in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" }) { var x = from.GetTexture(t); to.SetTexture(t + n, x); if (n == "") { to.SetTextureScale(t, from.GetTextureScale("_BaseMap")); to.SetTextureOffset(t, from.GetTextureOffset("_BaseMap")); } }
            to.SetColor("_BaseColor" + n, from.GetColor("_BaseColor")); if (n != "") return;
            var packed = from.GetTexture("_MetallicGlossMap"); to.SetFloat("_Metallic", packed ? 1 : from.GetFloat("_Metallic")); to.SetFloat("_Smoothness", from.GetFloat("_Smoothness")); to.SetFloat("_BumpScale", from.GetFloat("_BumpScale")); to.SetFloat("_OcclusionStrength", from.GetFloat("_OcclusionStrength")); to.globalIlluminationFlags = from.globalIlluminationFlags;
        }
        static void Key(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }
        static Material Asset(string path, string shader) { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)); var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); } else m.shader = Shader.Find(shader); return m; }
    }
}
