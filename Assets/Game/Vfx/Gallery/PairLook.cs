using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Can one see a cheaper setting? A running match stands still, and every place CostCheck knows is photographed twice at full size: as it is (a) and with one thing changed (b). Prints how far the two are apart.
    ///   HS_SCENARIO=PairLook HS_ARGS="-hsPairs bits,lamps -hsTier 2 -hsPlaces 0,4,9" Tools/perf.sh .swarm/pairs ZM_Blackridge
    /// </summary>
    public class PairLook : CostCheck
    {
        static Dictionary<string, (string what, Action change, Action back)> Pairs(UniversalRenderPipelineAsset urp, Action size, Func<bool, Action> ssr)
        {
            var msaa = urp.msaaSampleCount; var cascades = urp.shadowCascadeCount; var far = urp.shadowDistance; var bits = urp.hdrColorBufferPrecision; var map = urp.mainLightShadowmapResolution; var over = ScriptableObject.CreateInstance<VolumeProfile>(); var v = new GameObject("PairVolume").AddComponent<Volume>(); v.isGlobal = true; v.priority = 1000; v.sharedProfile = over;
            return new()
            {
                ["bits"] = ("64 bit colour", () => { urp.hdrColorBufferPrecision = HDRColorBufferPrecision._64Bits; size(); }, () => { urp.hdrColorBufferPrecision = bits; size(); }),
                ["lamps"] = ("no limit on lamp shadows", () => ShadowBudget.Force = 999, () => ShadowBudget.Force = -1),
                ["lamps2"] = ("live shadows for two point lamps", () => ShadowBudget.Force = 12, () => ShadowBudget.Force = -1),
                ["fog"] = ("fog at 12.5 % and 64 slices", () => { var f = over.Add<FogVolumeComponent>(); f.screenResolutionPercentage.Override(12.5f); f.volumeSliceCount.Override(64); }, () => over.Remove<FogVolumeComponent>()),
                ["map"] = ("2048 shadow map", () => urp.mainLightShadowmapResolution = 2048, () => urp.mainLightShadowmapResolution = map),
                ["ssr"] = ("no screen space reflections (High has none any more)", ssr(false), ssr(true)),
                ["msaa"] = ("4x MSAA", () => urp.msaaSampleCount = 4, () => urp.msaaSampleCount = msaa),
                ["msaa2"] = ("2x MSAA", () => urp.msaaSampleCount = 2, () => urp.msaaSampleCount = msaa), ["msaa1"] = ("no MSAA", () => urp.msaaSampleCount = 1, () => urp.msaaSampleCount = msaa),
                // What Ultra had until 24 December 2026, and what a map of rooms gets less than others (GraphicsApplier.Rooms).
                ["rooms"] = ("all that the tier gives elsewhere", () => { GraphicsApplier.Rooms = false; size(); }, () => { GraphicsApplier.Rooms = true; size(); }),
                ["ao3"] = ("ambient occlusion of Ultra", () => { var o = over.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(); o.quality = ScreenSpaceAmbientOcclusionQuality.High; Forced(o, "m_Quality"); }, () => over.Remove<ScreenSpaceAmbientOcclusionVolumeOverride>()),
                ["fog3"] = ("fog of Ultra", () => { var f = over.Add<FogVolumeComponent>(); f.screenResolutionPercentage.Override(16); f.volumeSliceCount.Override(96); }, () => over.Remove<FogVolumeComponent>()),
                ["ultra"] = ("occlusion, fog and colour as Ultra had them", () => { var o = over.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(); o.quality = ScreenSpaceAmbientOcclusionQuality.High; Forced(o, "m_Quality"); var f = over.Add<FogVolumeComponent>(); f.screenResolutionPercentage.Override(16); f.volumeSliceCount.Override(96); urp.hdrColorBufferPrecision = HDRColorBufferPrecision._64Bits; size(); }, () => { over.Remove<ScreenSpaceAmbientOcclusionVolumeOverride>(); over.Remove<FogVolumeComponent>(); urp.hdrColorBufferPrecision = bits; size(); }),
                ["far"] = ("4 cascades to 110 m", () => { urp.shadowCascadeCount = 4; urp.shadowDistance = 110; }, () => { urp.shadowCascadeCount = cascades; urp.shadowDistance = far; }),
                ["cascades"] = ("2 cascades to 40 m", () => { urp.shadowCascadeCount = 2; urp.shadowDistance = 40; }, () => { urp.shadowCascadeCount = cascades; urp.shadowDistance = far; })
            };
        }

        static void Forced(VolumeComponent c, string field) { if (c.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(c) is VolumeParameter p) p.overrideState = true; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Ready) yield break; yield return Tier(int.Parse(ScenarioRunner.Arg("-hsTier", "2")), 3456, 2234); Time.timeScale = 0;
            var scale = Urp.renderScale; var ssr = Feature<ScreenSpaceReflectionRendererFeature>(); var all = Pairs(Urp, () => Size(W, H, scale), on => () => { if (ssr) ssr.SetActive(on); });
            var places = Places(); var pick = ScenarioRunner.Arg("-hsPlaces")?.Split(',').Select(int.Parse).Where(i => i < places.Count).ToArray() ?? Enumerable.Range(0, places.Count).ToArray();
            Look(places[pick[0]].p, places[pick[0]].r); yield return Settle(); yield return Settle(); // exposure
            foreach (var i in pick)
            {
                Look(places[i].p, places[i].r); yield return Settle(); yield return Settle(); var a = Shoot(t, $"{i:00}_a");
                foreach (var n in ScenarioRunner.Arg("-hsPairs", "lamps").Split(','))
                {
                    var (what, change, back) = all[n]; change(); yield return Settle(); var b = Shoot(t, $"{i:00}_{n}"); back(); yield return Settle(); var c = Shoot(t, null);
                    t.Log($"pair {i:00} {places[i].name,-28} | {what,-36} | differs by {Apart(a, b)}; the same picture again: {Apart(a, c)}");
                }
            }
            Time.timeScale = 1;
        }
        /// <summary>Lamps fade their shadows for a quarter of a second, and pick anew every 0.15 s.</summary>
        IEnumerator Settle() { var end = Time.realtimeSinceStartup + 0.6f; while (Time.realtimeSinceStartup < end) { Draw(); yield return null; } }
        Color32[] Shoot(ScenarioRunner t, string name)
        {
            var x = new Texture2D(W, H, TextureFormat.RGB24, false); RenderTexture.active = Rt; x.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null; if (name != null) File.WriteAllBytes(Path.Combine(t.OutDir, name + ".png"), x.EncodeToPNG()); var p = x.GetPixels32(); Object.Destroy(x); return p;
        }
        static string Apart(Color32[] a, Color32[] b)
        {
            long sum = 0; var far = 0; for (var i = 0; i < a.Length; i++) { var d = Math.Max(Math.Abs(a[i].r - b[i].r), Math.Max(Math.Abs(a[i].g - b[i].g), Math.Abs(a[i].b - b[i].b))); sum += d; if (d > 12) far++; }
            return $"{(double)sum / a.Length:0.00} of 255 on average, {100.0 * far / a.Length:0.0} % of the pixels by more than 12";
        }
    }
}
