using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Many props bring their own copy of the same picture: four pallets one normal map, three colours of an armchair one mask, the dead on the floor the maps of the living. In the app all of them wear the first one, so it is there once: about 110 MB less, and not one pixel changes.
    /// Runs inside MaterialCare.ForBuild, which puts every material file back afterwards. Nothing in the project changes, and because the first one is the first by name, two builds of the same commit are the same.
    /// </summary>
    public static class SharedTextures
    {
        const string Root = "Assets/Game";

        public static void Apply()
        {
            var first = new Dictionary<string, string>(); var bytes = 0L; static string Id(Texture2D t) => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(t));
            var files = AssetDatabase.FindAssets("t:Texture2D", new[] { Root }).Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(p => p.EndsWith(".png") || p.EndsWith(".jpg")).OrderBy(p => p, StringComparer.Ordinal);
            foreach (var same in files.GroupBy(p => new FileInfo(p).Length).Where(g => g.Count() > 1).SelectMany(g => g.GroupBy(Sum)).Where(g => g.Count() > 1))
                foreach (var alike in same.Select(AssetDatabase.LoadAssetAtPath<Texture2D>).Where(t => t).GroupBy(Look).Where(g => g.Count() > 1)) foreach (var t in alike.Skip(1)) { first[Id(t)] = Id(alike.First()); bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); }
            // In the text of the files. Through the editor (SetTexture, save) other things would change as well: it wrote another blending into a clock's glass.
            var changed = new List<string>(); foreach (var path in Directory.GetFiles(Root, "*.mat", SearchOption.AllDirectories))
            {
                var was = File.ReadAllText(path); var now = Regex.Replace(was, "(?<=m_Texture: {fileID: 2800000, guid: )[0-9a-f]{32}", m => first.TryGetValue(m.Value, out var f) ? f : m.Value);
                if (now != was) { File.WriteAllText(path, now); changed.Add(path); }
            }
            AssetDatabase.StartAssetEditing(); try { foreach (var path in changed) AssetDatabase.ImportAsset(path); } finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[HS] shared textures: {first.Count} are copies of others ({bytes >> 20} MB), {changed.Count} materials wear the first of each");
        }

        static string Sum(string path) { using var md5 = MD5.Create(); using var f = File.OpenRead(path); return BitConverter.ToString(md5.ComputeHash(f)); }
        /// <summary>The same file can be imported in different ways: only what comes out equal in everything may stand in for each other.</summary>
        static (Hash128, int, int, TextureFormat, int, TextureWrapMode, TextureWrapMode, FilterMode, int, bool) Look(Texture2D t) => (t.imageContentsHash, t.width, t.height, t.format, t.mipmapCount, t.wrapModeU, t.wrapModeV, t.filterMode, t.anisoLevel, t.isDataSRGB);
    }
}
