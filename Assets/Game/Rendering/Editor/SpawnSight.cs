using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope.EditorTools
{
    /// <summary>Which spawn markers of a map look at a wall or stand at one, and which way they should look instead. Every map build lists them (MapSceneCheck); all maps at once: Tools/u.py method Hardscope.EditorTools.SpawnSight.All
    /// A match mends them by itself in the same way (SpawnView), so a line here is advice; only a place where nothing helps is an error.</summary>
    public static class SpawnSight
    {
        public static void All() { foreach (var p in Directory.GetFiles("Assets/Game/Maps", "MP_*.unity", SearchOption.AllDirectories)) { EditorSceneManager.OpenScene(p); List(Path.GetFileNameWithoutExtension(p)); } }

        /// <summary>The map that is open now.</summary>
        public static void List(string map)
        {
            Physics.SyncTransforms(); int n = 0, bad = 0; foreach (var t in new[] { MarkerType.SpawnAlpha, MarkerType.SpawnBravo, MarkerType.SpawnAny }) foreach (var m in MapMarker.Find(t))
                {
                    n++; if (!NavMesh.SamplePosition(m.transform.position, out var h, 2f, NavMesh.AllAreas) || SpawnView.Advice(Physics.defaultPhysicsScene, h.position, m.transform.eulerAngles.y, out var ok, out _, out _) is not { } s) continue;
                    bad++; if (ok) Debug.Log($"[HS] SPAWN {map} {t} {s}"); else Debug.LogError($"[HS] SPAWN {map} {t} {s}");
                }
            Debug.Log($"[HS] SPAWN {map}: {bad} of {n} markers look at a wall or stand at one; a match turns them by itself");
        }
    }
}
