using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>Rain in Dev_Range: outside, looking out of the roofed room (dry inside), and splashes close up.</summary>
    public class RainCheck : Scenario
    {
        public override string Scene => "Dev_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.fieldOfView = 60; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; Local.View = cam; RenderSettings.sun.intensity = 0.25f;
            var rain = Object.FindAnyObjectByType<VfxService>(); t.Expect(rain, "effects service"); var p = ScenarioRain.Prefab; t.Expect(p, "rain prefab in the library"); if (!p) yield break; Object.Instantiate(p);
            void Look(Vector3 a, Vector3 b) => cam.transform.SetPositionAndRotation(a, Quaternion.LookRotation(b - a));
            Look(new Vector3(-6, 1.7f, -4), new Vector3(-16, 1.4f, 8)); yield return new WaitForSeconds(1); t.Shot("rain_outside", cam, 1600, 900); Look(new Vector3(-21, 1.6f, 11), new Vector3(-10, 1.5f, 6)); yield return new WaitForSeconds(0.5f); t.Shot("rain_inside", cam, 1600, 900); Look(new Vector3(0, 0.7f, 30), new Vector3(0, 0, 33)); yield return new WaitForSeconds(0.5f); t.Shot("rain_ground", cam, 1600, 900);
        }
    }
    static class ScenarioRain { public static GameObject Prefab => Resources.Load<VfxLibrary>("VfxLibrary") is { } l && l ? l.rain : null; }
}
