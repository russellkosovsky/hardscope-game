using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// What each live lamp costs on High, by name, at the places where the lamps together cost most: light and shadow apart, and their share of the fog. For whoever owns the map: which lamp to bake, which one can do without its shadow.
    ///   HS_SCENARIO=LampCost HS_ARGS="-hsTop 3" Tools/perf.sh .swarm/lamps ZM_Blackridge
    /// </summary>
    public class LampCost : CostCheck
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return Begin(t); if (!Ready) yield break; yield return Tier(2, 3456, 2234); Time.timeScale = 0.02f;
            var lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type != LightType.Directional && l.enabled && l.bakingOutput.lightmapBakeType != LightmapBakeType.Baked).ToArray(); void All(bool on) { foreach (var l in lamps) if (l) l.enabled = on; }
            var seen = new List<(float ms, string name, Vector3 p, Quaternion r)>();
            foreach (var (n, p, r) in Places()) { Look(p, r); yield return new WaitForSecondsRealtime(0.5f); yield return Take(10); var with = _now.Gpu; All(false); yield return new WaitForSecondsRealtime(0.05f); yield return Take(10); All(true); seen.Add((with - _now.Gpu, n, p, r)); }
            seen = seen.OrderByDescending(x => x.ms).ToList(); foreach (var x in seen) t.Log($"cost lamps at {x.name,-28} | {x.ms:0.0}");
            var fog = ScriptableObject.CreateInstance<VolumeProfile>(); var v = new GameObject("LampVolume").AddComponent<Volume>(); v.isGlobal = true; v.priority = 1000; v.sharedProfile = fog;
            foreach (var x in seen.Take(int.Parse(ScenarioRunner.Arg("-hsTop", "3"))))
            {
                Look(x.p, x.r); _place = x.name; yield return new WaitForSecondsRealtime(0.6f); yield return Take(); _full = _now; var view = GeometryUtility.CalculateFrustumPlanes(Eye); var near = lamps.Where(l => l && l.isActiveAndEnabled && GeometryUtility.TestPlanesAABB(view, new Bounds(l.transform.position, Vector3.one * l.range * 1.4f))).ToArray();
                yield return Row("all lamps", () => All(false), () => All(true), 0.05f); yield return Row("all lamp shadows", () => ShadowBudget.Force = 0, () => ShadowBudget.Force = -1, 0.5f);
                yield return Row("lamps in the fog", () => fog.Add<FogVolumeComponent>().lightFilter.Override(VolumetricFogLightFilter.DirectionalOnly), () => fog.Remove<FogVolumeComponent>(), 0.05f);
                foreach (var l in near)
                {
                    var p = l.transform.position; var kind = l.shadows; var name = $"{Path(l.transform)} ({p.x:0.0}, {p.y:0.0}, {p.z:0.0})"; t.Log($"lamp {name}: {l.type}, {l.bakingOutput.lightmapBakeType}, strength {l.intensity:0.#}, range {l.range:0.#}, {(kind == LightShadows.None ? "no shadow" : "shadow")}, {Vector3.Distance(p, x.p):0.0} m away");
                    yield return Row(name, () => l.enabled = false, () => l.enabled = true, 0.05f); if (kind != LightShadows.None) yield return Row("its shadow", () => l.shadows = LightShadows.None, () => l.shadows = kind, 0.05f);
                }
            }
            Object.Destroy(v.gameObject); Time.timeScale = 1; GraphicsApplier.Preview(-1);
        }
        static string Path(Transform t) => t.parent && t.parent.parent ? Path(t.parent) + "/" + t.name : t.name;
    }
}
