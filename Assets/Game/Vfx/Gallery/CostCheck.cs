using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Where the time goes: in a running match (see MatchPerf, whose numbers come first) time nearly stops, the places a player can stand in are measured, and in the dearest and in a typical one
    /// each feature is switched off once. The same picture with everything on is measured right before and after, so slow drift cancels out. Run it with Tools/perf.sh; -hsPictures 1 also saves what each step looked like, -hsRows "fog,shadow" takes only the rows with these words and no live match, -hsRepeat 30 compares thirty times in turn and takes the median, for a Mac that is not quiet.
    /// </summary>
    public class CostCheck : MatchPerf
    {
        protected struct Cost { public float Gpu, Submit, Render; public long Draws, Triangles, Casters; }
        protected Cost _now, _full; protected ScenarioRunner _t; protected string _place; protected bool _pictures; int _row;

        /// <summary>The view as it is: medians of some pictures, and what one of them contains. One picture per frame, or graphics jobs hand the work of several to the GPU in one go and nobody can tell them apart.</summary>
        protected IEnumerator Take(int pictures = 24)
        {
            Drawn.Reset(); var ids = new List<int>(); var submit = new List<float>(); for (var i = -4; i < pictures; i++) { var c = Cpu; var id = Draw(); if (i >= 0) { ids.Add(id); submit.Add((float)(Cpu - c)); } yield return null; if (i == 3) Drawn.Take(); }
            GpuClock.Begin(); _t.Expect(GpuClock.Wait(ids[^1]) && ids.All(i => GpuClock.Read(i).buffers > 0), "every picture finished and timed by itself");
            _now = new Cost { Gpu = Q(ids.Select(i => GpuClock.Read(i).gpu).ToList(), .5f), Submit = Q(submit, .5f), Render = Q(ids.Select(i => GpuClock.Read(i).render).ToList(), .5f), Draws = Drawn.Most[0], Triangles = Drawn.Most[2], Casters = Drawn.Most[3] };
        }
        /// <summary>What one thing costs: it is switched off, or, if the match has not got it, added. The lamps need half a second to fade their shadows in and out.</summary>
        protected IEnumerator Row(string name, Action off, Action on, float settle = 0.03f, bool added = false)
        {
            if (ScenarioRunner.Arg("-hsRows") is { } rows && !rows.Split(',').Any(name.Contains)) yield break;
            if (ScenarioRunner.Arg("-hsRepeat") is { } times)
            {
                var gain = new List<float>(); for (var i = 0; i < int.Parse(times); i++) { yield return new WaitForSecondsRealtime(settle); yield return Take(6); var with = _now.Gpu; off(); yield return new WaitForSecondsRealtime(settle); yield return Take(6); on(); gain.Add(added ? _now.Gpu - with : with - _now.Gpu); }
                _t.Log($"cost {_place} | {name,-44} | gpu {Q(gain, .5f):0.00}, middle half {Q(gain, .25f):0.00} to {Q(gain, .75f):0.00}, {gain.Count} pairs"); yield break;
            }
            off(); yield return new WaitForSecondsRealtime(settle); yield return Take(); var b = _now; if (_pictures) Picture(_t, $"{_place}_{_row:00}", 576, false); _row++;
            on(); yield return new WaitForSecondsRealtime(settle); yield return Take(); var a = _full; _full = _now; var sign = added ? -1 : 1; float D(Func<Cost, float> v) => sign * ((v(a) + v(_now)) / 2 - v(b));
            _t.Log($"cost {_place} | {name,-44} | {D(c => c.Gpu),6:0.00} | {D(c => c.Submit),6:0.00} | {D(c => c.Render),6:0.00} | {sign * (a.Draws - b.Draws),5} | {sign * (a.Triangles - b.Triangles) / 1000,6}k | {sign * (a.Casters - b.Casters),5} | {b.Gpu:0.0} / {b.Submit:0.0} / {b.Render:0.0} | {_now.Gpu - a.Gpu:0.0}");
        }
        IEnumerator Without<T>(string name) where T : ScriptableRendererFeature { var f = Feature<T>(); return Row(name, () => f.SetActive(false), () => f.SetActive(true)); }
        protected static ScriptableRendererFeature Feature<T>() where T : ScriptableRendererFeature { foreach (var f in Urp.rendererDataList[0].rendererFeatures) if (f is T) return f; return null; }

        /// <summary>Where a player can stand and look from, the same in every run: spawns and sniper spots, or machines and wall guns, and the middle of the horde.</summary>
        protected static List<(string name, Vector3 p, Quaternion r)> Places()
        {
            var types = Zombies ? new[] { MarkerType.ZmPlayerSpawn, MarkerType.ZmPerk, MarkerType.ZmWallBuy, MarkerType.ZmBox, MarkerType.ZmPower } : new[] { MarkerType.SpawnAlpha, MarkerType.SpawnBravo, MarkerType.SpawnAny, MarkerType.Snipe }; var all = new List<(string, Vector3, Quaternion)>();
            foreach (var m in types.SelectMany(x => MapMarker.Find(x)))
            {
                var p = m.transform.position + (Zombies ? m.transform.forward * 1.2f : Vector3.zero); if (Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 4f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) p = h.point;
                all.Add(($"{m.type} {p.x:0},{p.y:0},{p.z:0}", p + Vector3.up * 1.65f, Quaternion.Euler(0, m.transform.eulerAngles.y, 0)));
            }
            var some = Enumerable.Range(0, 14).Select(i => all[i * all.Count / 14]).Distinct().ToList(); if (Zombies) for (var i = 0; i < 4; i++) some.Add(($"horde {i * 90}", Local.Actor.EyePosition, Quaternion.Euler(0, i * 90, 0))); return some;
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _pictures = ScenarioRunner.Arg("-hsPictures") == "1"; if (ScenarioRunner.Arg("-hsRows") == null) yield return base.Run(t); else yield return Begin(t); if (!Ready) yield break; yield return Tier(2, 3456, 2234); Time.timeScale = 0.02f;
            var seen = new List<(Cost c, string name, Vector3 p, Quaternion r)>(); foreach (var (n, p, r) in Places()) { Look(p, r); yield return new WaitForSecondsRealtime(0.45f); yield return Take(8); seen.Add((_now, n, p, r)); }
            seen = seen.OrderBy(x => x.c.Gpu).ToList(); foreach (var x in seen) t.Log($"place {x.name,-28} | {x.c.Gpu:0.0} | {x.c.Submit:0.0} | {x.c.Render:0.0} | {x.c.Draws} | {x.c.Triangles / 1000}k | {x.c.Casters}");
            foreach (var (at, name) in new[] { (seen[^1], "dearest"), (seen[seen.Count / 2], "typical") }) { Look(at.p, at.r); _place = name; _row = 0; yield return new WaitForSecondsRealtime(0.5f); yield return Take(); _full = _now; t.Log($"cost {name} is {at.name}: gpu {_now.Gpu:0.0}, submit {_now.Submit:0.0}, render thread {_now.Render:0.0} ms, {_now.Draws} draws, {_now.Triangles / 1000}k triangles, {_now.Casters} shadow casters; load average {Load:0}, heat {GpuClock.Thermal}"); Picture(t, "cost_" + name); yield return Table(); }
            Time.timeScale = 1; GraphicsApplier.Preview(-1);
        }

        // Not here because the built app has no shader variants for it, so the picture is wrong: decals alone, and baked instead of live sun shadows.
        IEnumerator Table()
        {
            var urp = Urp; var data = View.GetUniversalAdditionalCameraData(); var stack = data.cameraStack; var vp = ScriptableObject.CreateInstance<VolumeProfile>(); var v = new GameObject("CostVolume").AddComponent<Volume>(); v.isGlobal = true; v.priority = 1000; v.sharedProfile = vp; var sun = RenderSettings.sun; var mask = View.cullingMask; var scale = urp.renderScale; float Mp(float m) => Mathf.Sqrt(m * 1e6f / ((float)W * H));
            IEnumerator Post<T>(string name, Action<T> off) where T : VolumeComponent => Row(name, () => off(vp.Add<T>()), () => vp.Remove<T>());
            void Lamps(int faces) => ShadowBudget.Force = faces; ScriptableRendererFeature ao = Feature<ScreenSpaceAmbientOcclusion>(), decals = Feature<DecalRendererFeature>();
            yield return Row("nothing (error of the method)", () => { }, () => { });
            yield return Row("limit on lamp shadows (off = as on main)", () => Lamps(999), () => Lamps(-1), 0.5f); yield return Row("lamp shadows, all", () => Lamps(0), () => Lamps(-1), 0.5f); yield return Row("lamp shadows beyond one point lamp", () => Lamps(6), () => Lamps(-1), 0.5f); yield return Row("the third point lamp's shadow", () => Lamps(12), () => Lamps(-1), 0.5f);
            if (sun) { var kind = sun.shadows; yield return Row("sun or moon shadows", () => sun.shadows = LightShadows.None, () => sun.shadows = kind); }
            var far = urp.shadowDistance; yield return Row("sun shadows beyond 40 m", () => urp.shadowDistance = 40, () => urp.shadowDistance = far); var cascades = urp.shadowCascadeCount; yield return Row("4 instead of 2 cascades", () => urp.shadowCascadeCount = 2, () => urp.shadowCascadeCount = cascades);
            var size = urp.mainLightShadowmapResolution; yield return Row("4096 instead of 2048 shadow map", () => urp.mainLightShadowmapResolution = 2048, () => urp.mainLightShadowmapResolution = size);
            var lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type != LightType.Directional && l.enabled).ToArray(); yield return Row($"{lamps.Length} live lamps with their shadows", () => { foreach (var l in lamps) l.enabled = false; }, () => { foreach (var l in lamps) if (l) l.enabled = true; }, 0.5f);
            yield return Without<ScreenSpaceAmbientOcclusion>("ambient occlusion (SSAO)");
            yield return Row("both, with their depth and normals pass", () => { ao.SetActive(false); decals.SetActive(false); }, () => { ao.SetActive(true); decals.SetActive(true); }); yield return Without<VolumetricFogRendererFeature>("volumetric fog"); yield return Row("fog finer: 12.5 % and 64 slices", () => { var f = vp.Add<FogVolumeComponent>(); f.screenResolutionPercentage.Override(12.5f); f.volumeSliceCount.Override(64); }, () => vp.Remove<FogVolumeComponent>(), 0.03f, true);
            yield return Row("4x instead of 2x MSAA", () => urp.msaaSampleCount = 2, () => urp.msaaSampleCount = 4); yield return Row("4x instead of no MSAA", () => urp.msaaSampleCount = 1, () => urp.msaaSampleCount = 4);
            yield return Row("2.3 instead of 1.5 million pixels", () => urp.renderScale = Mp(1.5f), () => urp.renderScale = scale); yield return Row("2.3 instead of 1.0 million pixels", () => urp.renderScale = Mp(1f), () => urp.renderScale = scale); yield return Row("scaling up to the screen", () => Size((int)(W * scale), (int)(H * scale), 1), () => Size(W, H, scale));
            yield return Row("64 instead of 32 bit colour", () => { urp.hdrColorBufferPrecision = HDRColorBufferPrecision._64Bits; Size(W, H, scale); }, () => { urp.hdrColorBufferPrecision = HDRColorBufferPrecision._32Bits; Size(W, H, scale); }, 0.03f, true); yield return Row("finished picture 8 bit, not 16 as in other tools", () => Size(W, H, scale, true), () => Size(W, H, scale)); yield return Row("picture copy for haze and glass", () => urp.supportsCameraOpaqueTexture = false, () => urp.supportsCameraOpaqueTexture = true);
            var post = stack.Prepend(View).Select(c => c.GetUniversalAdditionalCameraData()).Where(c => c.renderPostProcessing).ToArray(); yield return Row("post-processing, all", () => { foreach (var c in post) c.renderPostProcessing = false; }, () => { foreach (var c in post) c.renderPostProcessing = true; }); yield return Post<Bloom>("bloom", x => x.intensity.Override(0));
            var gun = Local.Gun; yield return Row("gun and hands", () => Local.Gun = null, () => Local.Gun = gun);
            var hud = Ui.cullingMask; yield return Row("HUD, with a camera of its own", () => WithHud = true, () => WithHud = false, 0.03f, true); yield return Row("that camera alone (the real game has none)", () => { WithHud = true; Ui.cullingMask = 0; }, () => { WithHud = false; Ui.cullingMask = hud; }, 0.03f, true);
            var bodies = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && r.gameObject.layer != Layers.Viewmodel).ToArray(); yield return Row($"{bodies.Length} body meshes", () => { foreach (var b in bodies) b.enabled = false; }, () => { foreach (var b in bodies) if (b) b.enabled = true; });
            var smoke = Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled).ToArray(); yield return Row($"{smoke.Length} particle layers", () => { foreach (var b in smoke) b.enabled = false; }, () => { foreach (var b in smoke) if (b) b.enabled = true; });
            var lod = QualitySettings.lodBias; yield return Row("detail levels: lodBias 2 instead of 1", () => QualitySettings.lodBias = 1, () => QualitySettings.lodBias = lod); yield return Row("the whole world", () => View.cullingMask = 0, () => View.cullingMask = mask);
            yield return Row("together: SSR, 4x MSAA, 4 cascades, 80 m", () => { urp.msaaSampleCount = 2; urp.shadowCascadeCount = 2; urp.shadowDistance = 40; },
                () => { urp.msaaSampleCount = 4; urp.shadowCascadeCount = cascades; urp.shadowDistance = far; });
            Object.Destroy(v.gameObject);
        }
    }
}
