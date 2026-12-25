using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Photographs every prop prefab under a folder, front (+Z) turned a little to the right, so you can check materials, size and which way it faces.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.PropSheet.Run -- -hsDir Assets/Game/Environment/Props -hsOut /abs/out
    /// </summary>
    public static class PropSheet
    {
        public static void Run()
        {
            var dir = ScenarioRunner.Arg("-hsDir", "Assets/Game/Environment/Props"); var outDir = ScenarioRunner.Arg("-hsOut"); Directory.CreateDirectory(outDir); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.5f); var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2.2f; sun.transform.rotation = Quaternion.Euler(42, 215, 0); sun.shadows = LightShadows.Soft;
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.22f, 0.23f, 0.25f); cam.fieldOfView = 35; cam.nearClipPlane = 0.02f;
            foreach (var p in AssetDatabase.FindAssets("t:Prefab", new[] { dir }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p))
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p)); foreach (var l in g.GetComponentsInChildren<LODGroup>()) l.ForceLOD(0); var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.DestroyImmediate(g); continue; }
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); var d = new Vector3(0.45f, 0.4f, 1).normalized; cam.transform.position = b.center + d * (b.extents.magnitude * 3.4f + 0.05f); cam.transform.LookAt(b.center);
                for (var i = 0; i < 2; i++) Capture.Render(cam, 64, 48, false); File.WriteAllBytes($"{outDir}/{Path.GetFileNameWithoutExtension(p)[2..]}.png", Capture.Render(cam, 480, 400, false)); Object.DestroyImmediate(g);
            }
            Debug.Log("[HS] prop sheet in " + outDir);
        }
    }
}
