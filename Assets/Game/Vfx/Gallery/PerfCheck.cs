using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Milliseconds to render -hsScene from its IntroCamera markers, per tier and output size, then what each screen effect and 200 live marks cost on High.
    /// Meant for a built app: HARDSCOPE -batchmode -scenario PerfCheck -hsScene MP_Drydock -hsOut dir. Compare numbers from the same run only; other work on the Mac adds to them.
    /// </summary>
    public class PerfCheck : Scenario
    {
        public override string Scene => "MP_Drydock";
        Camera _cam; Texture2D _px; ScenarioRunner _t;

        /// <summary>Median of several batches, so a hiccup elsewhere does not decide the result.</summary>
        float Measure(int w, int h, Transform[] views)
        {
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset; var scale = GraphicsApplier.Scale(QualitySettings.GetQualityLevel(), w, h, 1f); urp.renderScale = scale;
            // URP works in the format of its target: with ARGB32 the numbers would be too low.
            var rt = new RenderTexture(w, h, 24, urp.hdrColorBufferPrecision == HDRColorBufferPrecision._64Bits ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.RGB111110Float); _cam.targetTexture = rt; void Sync() { RenderTexture.active = rt; _px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; }
            var worst = 0f;
            foreach (var v in views) { _cam.transform.SetPositionAndRotation(v.position, v.rotation); for (var i = 0; i < 12; i++) _cam.Render(); Sync(); var ms = new float[7]; for (var b = 0; b < 7; b++) { var c = System.Diagnostics.Stopwatch.StartNew(); for (var i = 0; i < 10; i++) _cam.Render(); Sync(); ms[b] = (float)c.Elapsed.TotalMilliseconds / 10; } System.Array.Sort(ms); worst = Mathf.Max(worst, ms[3]); }
            _cam.targetTexture = null; rt.Release(); return worst;
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _px = new Texture2D(1, 1); _cam = new GameObject("PerfCam").AddComponent<Camera>(); _cam.nearClipPlane = 0.05f; _cam.farClipPlane = 1500; _cam.fieldOfView = 60; _cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; _cam.enabled = false; Local.View = _cam;
            var views = MapMarker.Find(MarkerType.IntroCamera).Take(4).Select(m => m.transform).ToArray(); if (views.Length == 0) { var g = new GameObject("View").transform; g.SetPositionAndRotation(new Vector3(0, 1.7f, 0), Quaternion.identity); views = new[] { g }; }
            foreach (var b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude)) if (b is Actor) b.gameObject.SetActive(false);
            yield return new WaitForSeconds(1);
            for (var tier = 0; tier < 4; tier++) { GraphicsApplier.Preview(tier); yield return null; yield return null; t.Log($"perf {QualitySettings.names[tier]}: {Measure(1728, 1117, views):0.0} ms at 1728x1117, {Measure(3456, 2234, views):0.0} ms at 3456x2234 (render scale {GraphicsApplier.Scale(tier, 3456, 2234, 1f):0.00})"); }
            GraphicsApplier.Preview(2); yield return null; yield return null; var p = ScriptableObject.CreateInstance<VolumeProfile>(); var v = new GameObject("PerfVolume").AddComponent<Volume>(); v.isGlobal = true; v.priority = 1000; v.sharedProfile = p; var full = Measure(3456, 2234, views); t.Log($"perf High baseline {full:0.0} ms");
            IEnumerator Without(string name, System.Action<VolumeProfile> off) { off(p); yield return null; yield return null; t.Log($"perf {name} costs {full - Measure(3456, 2234, views):0.0} ms"); foreach (var c in p.components.ToArray()) p.Remove(c.GetType()); }
            yield return Without("reflections", q => q.Add<ScreenSpaceReflectionVolumeSettings>().mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled)); yield return Without("bloom", q => q.Add<Bloom>().intensity.Override(0)); yield return Without("volumetric fog", q => { var f = q.Add<FogVolumeComponent>(); f.volumetricFogEnabled.Override(false); f.analyticFogEnabled.Override(true); });
            yield return Without("ambient occlusion", q => { var a = q.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true); a.intensity = 0; });
            var watch = new System.Diagnostics.Stopwatch(); for (var i = 0; i < 200; i++) { var o = views[0].position + Random.insideUnitSphere * 0.5f; var d = (views[0].forward + Random.insideUnitSphere * 0.5f).normalized; if (Physics.Raycast(o, d, out var h, 80, 1 << Layers.Default)) { watch.Start(); Services.Vfx.Impact(Surface.Of(h.collider), h.point, h.normal, d); watch.Stop(); } }
            t.Log($"perf one impact {watch.Elapsed.TotalMilliseconds * 5:0} microseconds of CPU"); yield return new WaitForSeconds(4); t.Log($"perf 200 marks cost {Measure(3456, 2234, views) - full:0.0} ms"); GraphicsApplier.Preview(-1); t.Shot("perf_view", _cam, 1728, 1117);
        }
    }
}
