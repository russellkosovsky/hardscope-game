using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Is a saved map scene really playable? Reads the file back from disk, so it sees what a build will see.
    /// While a map is being built a note lies in Logs/building_&lt;Scene&gt;.txt; it goes away only when the finished scene passes. Tools/land.py refuses to land while it is there.
    /// </summary>
    public static class MapSceneCheck
    {
        static string Note(string scenePath) => $"Logs/building_{Path.GetFileNameWithoutExtension(scenePath)}.txt";
        public static void Begin(string scenePath) { Directory.CreateDirectory("Logs"); File.WriteAllText(Note(scenePath), scenePath); }

        /// <summary>Throws when something is missing, which fails the batch run. lit: lighting was baked and must be attached.</summary>
        public static void Finish(string scenePath, bool lit)
        {
            var bad = Problems(scenePath, lit); if (bad.Count > 0) { foreach (var b in bad) Debug.LogError($"[HS] SCENE {scenePath}: {b}"); throw new Exception($"{scenePath} was saved broken: {string.Join("; ", bad)}"); }
            if (Path.GetFileName(scenePath).StartsWith("MP_") && EditorSceneManager.GetActiveScene().path == scenePath) SpawnSight.List(Path.GetFileNameWithoutExtension(scenePath));
            File.Delete(Note(scenePath)); Debug.Log($"[HS] scene file verified: {scenePath}");
        }

        public static List<string> Problems(string scenePath, bool lit)
        {
            var bad = new List<string>(); if (lit) { var m = Regex.Match(File.ReadAllText(scenePath), @"m_LightingDataAsset: \{fileID: \d+, guid: (\w+)"); if (!m.Success || !File.Exists(AssetDatabase.GUIDToAssetPath(m.Groups[1].Value))) bad.Add("lighting data is not attached"); }
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                T[] All<T>() => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray(); var info = All<MapInfo>().FirstOrDefault(); if (!info) { bad.Add("no MapInfo"); return bad; }
                if (!info.minimap) bad.Add("no minimap"); var nav = All<NavMeshSurface>(); if (nav.Length == 0) bad.Add("no NavMeshSurface"); foreach (var n in nav) if (!n.navMeshData || !AssetDatabase.Contains(n.navMeshData)) bad.Add($"navmesh data of {n.name} is missing");
                var broken = All<MeshFilter>().Count(f => !f.sharedMesh); if (broken > 0) bad.Add($"{broken} meshes are missing"); var naked = All<MeshRenderer>().Count(r => r.sharedMaterials.Any(x => !x)); if (naked > 0) Debug.LogWarning($"[HS] SCENE {scenePath}: {naked} renderers lack a material");
                var marks = All<MapMarker>(); int Count(MarkerType t) => marks.Count(m => m.type == t); var name = Path.GetFileNameWithoutExtension(scenePath);
                if (name.StartsWith("MP_")) { if (Count(MarkerType.SpawnAlpha) < 6 || Count(MarkerType.SpawnBravo) < 6) bad.Add("team spawns are missing"); if (Count(MarkerType.Flag) < 3) bad.Add("flags are missing"); } else if (name.StartsWith("ZM_") && Count(MarkerType.ZmPlayerSpawn) < 1) bad.Add("player spawn is missing");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            return bad;
        }
    }
}
