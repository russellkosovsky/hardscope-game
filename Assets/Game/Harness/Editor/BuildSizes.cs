using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>What the app is made of. Every build writes Build/sizes.tsv (bytes, type, asset, file). Again for the last build:  python3 -I Tools/u.py method Hardscope.EditorTools.BuildSizes.Last</summary>
    public static class BuildSizes
    {
        public static void Last()
        {
            const string copy = "Assets/_last.buildreport"; File.Copy("Library/LastBuild.buildreport", copy, true); AssetDatabase.ImportAsset(copy);
            try { Write(AssetDatabase.LoadAssetAtPath<BuildReport>(copy)); } finally { AssetDatabase.DeleteAsset(copy); }
        }

        public static void Write(BuildReport report)
        {
            var parts = report.packedAssets.SelectMany(f => f.contents.Select(c => (bytes: c.packedSize, type: c.type.Name, path: c.sourceAssetPath, file: f.shortPath))).GroupBy(c => (c.type, c.path, c.file)).Select(g => (g.Key.type, g.Key.path, g.Key.file, bytes: g.Sum(c => (long)c.bytes))).OrderByDescending(c => c.bytes).ToList();
            Directory.CreateDirectory("Build"); File.WriteAllLines("Build/sizes.tsv", parts.Select(p => $"{p.bytes}\t{p.type}\t{p.path}\t{p.file}"));
            Debug.Log("[HS] in the build: " + string.Join(", ", parts.GroupBy(p => p.type).Select(g => (g.Key, mb: g.Sum(p => p.bytes) / 1048576)).Where(g => g.mb > 4).OrderByDescending(g => g.mb).Select(g => $"{g.Key} {g.mb} MB")));
        }
    }
}
