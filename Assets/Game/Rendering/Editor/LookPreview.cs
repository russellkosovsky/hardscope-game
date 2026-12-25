using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Renders a map with a look profile laid on in memory; the scene is not saved. For judging a look before the map uses it.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.LookPreview.Run -- -hsScene MP_Outpost -hsLook Look_Outpost -hsOut dir
    /// </summary>
    public static class LookPreview
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene(Shots.Resolve(ScenarioRunner.Arg("-hsScene")), OpenSceneMode.Single); var dir = ScenarioRunner.Arg("-hsOut"); Directory.CreateDirectory(dir);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"Assets/Game/Rendering/Looks/{ScenarioRunner.Arg("-hsLook")}.asset"); foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Exclude)) if (v.isGlobal) v.sharedProfile = profile;
            var cam = new GameObject("PreviewCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.fieldOfView = 60; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; UniversalRenderPipeline.asset.renderScale = 1f;
            foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).Where(m => m.type == MarkerType.IntroCamera).OrderBy(m => m.name).Take(4).Select((m, i) => (m, i))) { cam.transform.SetPositionAndRotation(m.m.transform.position, m.m.transform.rotation); for (var i = 0; i < 40; i++) Capture.Render(cam, 640, 360, false); File.WriteAllBytes($"{dir}/v{m.i}.png", Capture.Render(cam, 1280, 720, false)); }
            Debug.Log("[HS] look preview done");
        }
    }
}
