using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>Proves the harness itself: loads the range, sees the map, takes a picture.</summary>
    public class SelfTest : Scenario
    {
        public override string Scene => "Dev_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            t.Expect(MapInfo.Current, "map info present"); t.Expect(MapMarker.Find(MarkerType.SpawnAlpha).Count > 0, "spawn markers found");
            var cam = new GameObject("TestCam").AddComponent<Camera>(); cam.transform.SetPositionAndRotation(new Vector3(0, 1.7f, -8), Quaternion.Euler(4, 0, 0)); cam.fieldOfView = 55; Local.View = cam;
            t.Expect(Physics.Raycast(new Vector3(0, 5, 0), Vector3.down, out var h, 20, Layers.BulletMask) && Surface.Of(h.collider) == SurfaceType.Concrete, "ground is concrete");
            yield return new WaitForSeconds(1f); t.Shot("selftest");
            foreach (var ui in new[] { false, true }) { var v = Bright(cam, ui); t.Expect(v > 0.97f, $"light above 1 survives until the exposure is applied, {(ui ? "with" : "without")} HUD: a surface of 4 seen two stops darker is white ({v:0.00}; cut off it would be 0.54)"); }
        }

        /// <summary>How bright a surface of brightness 4 comes out in our pictures at an exposure of a quarter. On the screen: exactly white.</summary>
        static float Bright(Camera cam, bool ui)
        {
            var far = new Vector3(0, 3000, 0); var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.transform.position = far + Vector3.forward; quad.transform.localScale = Vector3.one * 20; var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", new Color(4, 4, 4, 1)); quad.GetComponent<Renderer>().sharedMaterial = m;
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.Add<ColorAdjustments>(true).postExposure.value = -2f; p.Add<Tonemapping>(true).mode.value = TonemappingMode.None; p.Add<Bloom>(true).intensity.value = 0f; p.Add<Vignette>(true).intensity.value = 0f; p.Add<FilmGrain>(true).intensity.value = 0f; p.Add<LiftGammaGain>(true); p.Add<ShadowsMidtonesHighlights>(true); p.Add<WhiteBalance>(true); p.Add<SplitToning>(true); p.Add<ColorCurves>(true); p.Add<ChannelMixer>(true);
            var vol = new GameObject("Known light").AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 1e6f; vol.sharedProfile = p; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var (at, turn) = (cam.transform.position, cam.transform.rotation); cam.transform.SetPositionAndRotation(far, Quaternion.identity);
            var pic = new Texture2D(2, 2); pic.LoadImage(Capture.Render(cam, 64, 64, ui)); var c = pic.GetPixel(32, 8); cam.transform.SetPositionAndRotation(at, turn); Object.DestroyImmediate(pic); Object.DestroyImmediate(vol.gameObject); Object.DestroyImmediate(p); Object.DestroyImmediate(quad); Object.DestroyImmediate(m); return Mathf.Min(c.r, c.g, c.b);
        }
    }
}
