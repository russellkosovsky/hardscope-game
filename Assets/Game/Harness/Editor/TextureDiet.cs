using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The one place that decides how much room a texture may take in the app, whatever its source or its module's importer asks for. Runs before every build and can be run again at any time; only textures that break the rule are imported again.
    /// The rule was judged on close-ups of every gun, prop and wall (CloseUps.Diet): what it changes cannot be seen in play.
    /// Characters set their own sizes (CharacterBuild.Textures).
    /// </summary>
    public static class TextureDiet
    {
        const string Root = "Assets/Game/";

        /// <summary>Largest side in the app. Colour and normal maps carry what the eye sees and keep their size; roughness, metal and occlusion do not need the same detail.</summary>
        public static int Limit(string path, int size) => Math.Min(Rule(path, size), List.TryGetValue(path, out var l) ? l.size : int.MaxValue);
        static int Rule(string path, int size)
        {
            if (!Path.GetFileNameWithoutExtension(path).EndsWith("_MAS")) return 2048;
            // Half the colour map's size. Tiling surfaces cover big walls and floors, so they stay at 1K.
            return path.Contains("/Surfaces/") || path.Contains("/Textures/") ? 1024 : Mathf.Clamp(size / 2, 512, 1024);
        }

        /// <summary>Measured, not guessed: what is worn by things so small, so far or so stretched that nobody sees its largest step. Written by Tools/assets/diet.py; "solid" = stored with transparency, but it has none.</summary>
        static Dictionary<string, (int size, bool solid)> List => _list ??= File.Exists("Tools/assets/diet.tsv") ? File.ReadAllLines("Tools/assets/diet.tsv").Select(l => l.Split('\t')).Where(l => l.Length > 1).ToDictionary(l => l[1], l => (int.Parse(l[0]), l.Length > 2)) : new();
        static Dictionary<string, (int size, bool solid)> _list;

        /// <summary>Colour maps of the world without transparency go into the format with half the bytes. Guns, hands, machines and people keep the finer one.</summary>
        public static bool Small(string path) => List.TryGetValue(path, out var l) && l.solid || path.EndsWith("_BC.jpg") && (path.StartsWith(Root + "Environment/") || path.StartsWith(Root + "Maps/"));

        [MenuItem("Hardscope/Build/Texture Diet")]
        public static void Apply()
        {
            var changed = 0; AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var path in AssetDatabase.FindAssets("t:Texture", new[] { "Assets/Game" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
                {
                    if (path.StartsWith(Root + "Characters/") || path.Contains("/Dev/") || path.Contains("Lightmap-") || path.Contains("ReflectionProbe-") || AssetImporter.GetAtPath(path) is not TextureImporter t || t.textureShape != TextureImporterShape.Texture2D) continue;
                    t.GetSourceTextureWidthAndHeight(out var w, out var h); var limit = Limit(path, Mathf.Max(w, h)); var mac = t.GetPlatformTextureSettings("Standalone"); var now = mac.overridden ? mac.maxTextureSize : t.maxTextureSize; var big = Mathf.Min(Mathf.Max(w, h), now) > limit; var rich = Small(path) && !(mac.overridden && mac.format == TextureImporterFormat.DXT1); if (!big && !rich) continue;
                    if (big) mac.maxTextureSize = limit; else if (!mac.overridden) mac.maxTextureSize = now; if (rich) mac.format = TextureImporterFormat.DXT1; else if (!mac.overridden) mac.format = TextureImporterFormat.Automatic; mac.overridden = true; t.SetPlatformTextureSettings(mac); AssetDatabase.WriteImportSettingsIfDirty(path); AssetDatabase.ImportAsset(path); changed++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[HS] texture diet: {changed} textures made smaller");
        }
    }
}
