using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>
    /// What bodies cost in the finished game: 24 undead and 11 soldiers with guns, walking on the spot in front of the player, close together at 3 to 7 m and spread out at 14 to 24 m, on High at the owner's screen size.
    /// With and without them in turn, so slow drift and other work on the Mac fall on both alike. python3 -I Tools/app.py make; HS_APP=.swarm/app/HARDSCOPE.app HS_SCENARIO=CrowdCost Tools/perf.sh .swarm/crowd ZM_Blackridge MP_Drydock
    /// </summary>
    public class CrowdCost : MatchPerf
    {
        struct Cost { public float Gpu, Game, Submit, Render, Main; public long Draws, Triangles, Casters; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Ready) yield break; Time.captureDeltaTime = 1f / 120f;
            if (Match.Current is MonoBehaviour mode) mode.gameObject.SetActive(false); foreach (var a in Actor.All.ToArray()) if (!a.IsLocalPlayer) a.gameObject.SetActive(false);
            var (o, face, clear) = BodiesInMap.Longest(); Look(o + Vector3.up * 1.65f, face); var eye = Local.View; var afar = new GameObject("Afar").AddComponent<Camera>(); afar.enabled = false; afar.transform.SetPositionAndRotation(eye.transform.position - face * Vector3.forward * 25f, face); t.Log($"crowd at {o}, {clear:0} m clear"); yield return new WaitForSecondsRealtime(1f);
            foreach (var (prefab, n, name) in new[] { ("Undead_Walker", 24, "24 undead"), ("Soldier", 11, "11 soldiers") }) foreach (var near in new[] { true, false })
            {
                var from = near ? 3f : Mathf.Min(14f, clear * 0.5f); var to = near ? 7f : Mathf.Min(24f, clear - 1f); var rows = near ? 4 : 3; var crowd = new GameObject("Crowd"); var bodies = new List<DummyActor>();
                for (var i = 0; i < n; i++)
                {
                    var row = i % rows; var place = i / rows; var ahead = Mathf.Lerp(from, to, row / (rows - 1f)); var half = near ? Mathf.Min(0.42f * ahead, 2.2f) : 3f; var side = Mathf.Lerp(-half, half, (place + 0.5f) / Mathf.Ceil(n / (float)rows)) + (row % 2 - 0.5f) * 0.3f; var p = o + face * new Vector3(side, 0, ahead);
                    if (Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 3f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) p = h.point; var a = DummyActor.Make(prefab, p, face.eulerAngles.y + 180 + (i * 13 % 40 - 20), i, n > 11 ? Team.Undead : i < 5 ? Team.Alpha : Team.Bravo); a.transform.SetParent(crowd.transform, true); if (a.Soldier) a.Soldier.SetWeapon(WeaponCatalog.Get(i % 2 == 0 ? "carbine" : "ak")); else a.Undead.SetGait(UndeadGait.Walk); a.gameObject.AddComponent<Treadmill>(); bodies.Add(a);
                }
                yield return null; var skins = crowd.GetComponentsInChildren<Renderer>(true); var lod = QualitySettings.lodBias; var place_ = $"{name} {(near ? "near" : "far")}"; void Shadows(ShadowCastingMode m) { foreach (var r in skins) r.shadowCastingMode = m; }
                var rigs = crowd.GetComponentsInChildren<BodyRig>(true); var middle = rigs.Select(r => Caster(r, 1)).ToArray(); var coarse = rigs.Select(r => Caster(r, 2)).ToArray();
                void Cast(SkinnedMeshRenderer[] by) { foreach (var r in rigs) foreach (var l in r.lods) l.shadowCastingMode = by == null ? ShadowCastingMode.On : ShadowCastingMode.Off; foreach (var r in middle) r.enabled = by == middle; foreach (var r in coarse) r.enabled = by == coarse; }
                var steps = new (string name, Action off, Action on)[] {
                    ("all of it", () => crowd.SetActive(false), () => crowd.SetActive(true)),
                    ("their shadows", () => Shadows(ShadowCastingMode.Off), () => Shadows(ShadowCastingMode.On)),
                    ("shadow of own detail, not of the middle one", () => Cast(middle), () => Cast(null)),
                    ("shadow of own detail, not of the coarsest", () => Cast(coarse), () => Cast(null)),
                    ("next coarser detail", () => QualitySettings.lodBias = lod * 0.5f, () => QualitySettings.lodBias = lod),
                    ("feet on steps", () => Local.View = afar, () => Local.View = eye),
                    ("skinning and drawing", () => { foreach (var r in skins) r.enabled = false; }, () => { foreach (var r in skins) r.enabled = true; }) };
                yield return Take(30); foreach (var s in steps)
                {
                    var with = new List<Cost>(); var without = new List<Cost>(); for (var round = 0; round < 4; round++) { s.off(); yield return Take(40); without.Add(_now); if (round == 0 && s.name.StartsWith("shadow")) Picture(t, $"crowd_{place_}_{s.name.Split(' ')[^1]}".Replace(' ', '_')); s.on(); yield return Take(40); with.Add(_now); if (round == 0 && s.name == "all of it") Picture(t, "crowd_" + place_.Replace(' ', '_')); }
                    float D(Func<Cost, float> v) => Enumerable.Range(0, 4).Select(i => v(with[i]) - v(without[i])).OrderBy(x => x).Skip(1).Take(2).Average(); var w = with[3]; var x_ = without[3];
                    t.Log($"cost {place_,-18} | {s.name,-43} | gpu {D(c => c.Gpu),5:0.00} | main {D(c => c.Main),5:0.00} | game {D(c => c.Game),5:0.00} | submit {D(c => c.Submit),5:0.00} | render thread {D(c => c.Render),5:0.00} | draws {w.Draws - x_.Draws} | {(w.Triangles - x_.Triangles) / 1000}k triangles | casters {w.Casters - x_.Casters} | without: gpu {x_.Gpu:0.0}, main {x_.Main:0.0} | gpu each round {string.Join(" ", Enumerable.Range(0, 4).Select(i => (with[i].Gpu - without[i].Gpu).ToString("0.0")))} | load {Load:0}");
                }
                UnityEngine.Object.Destroy(crowd); yield return null;
            }
        }

        /// <summary>A second skin that is only there to throw the shadow.</summary>
        static SkinnedMeshRenderer Caster(BodyRig rig, int lod)
        {
            var like = rig.lods[lod]; var r = new GameObject("Caster" + lod).AddComponent<SkinnedMeshRenderer>(); r.transform.SetParent(like.transform.parent, false); r.bones = rig.bones; r.rootBone = like.rootBone; r.sharedMesh = like.sharedMesh; r.sharedMaterial = rig.Material; r.localBounds = like.localBounds; r.quality = like.quality; r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; r.enabled = false; return r;
        }

        Cost _now;
        /// <summary>Medians over some pictures of the view as it is; the first ones do not count. One picture per frame.</summary>
        IEnumerator Take(int pictures)
        {
            Drawn.Reset(); var ids = new List<int>(); List<float> game = new(), submit = new(), main = new(); var before = Cpu; var last = Time.realtimeSinceStartupAsDouble; var waited = GpuClock.Waited;
            for (var i = -8; i < pictures; i++)
            {
                yield return null; var t0 = Cpu; if (i >= 0) game.Add((float)(t0 - before)); if (i % 10 == 9) Drawn.Take(); var id = Draw(); before = Cpu; var now = Time.realtimeSinceStartupAsDouble;
                if (i >= 0) { ids.Add(id); submit.Add((float)(before - t0)); main.Add((float)(now - last - GpuClock.Waited + waited) * 1000f); } last = now; waited = GpuClock.Waited;
            }
            GpuClock.Begin(); GpuClock.Wait(ids[^1]);
            _now = new Cost { Gpu = Q(ids.Select(i => GpuClock.Read(i).gpu).ToList(), .5f), Render = Q(ids.Select(i => GpuClock.Read(i).render).ToList(), .5f), Game = Q(game, .5f), Submit = Q(submit, .5f), Main = Q(main, .5f), Draws = Drawn.Most[0], Triangles = Drawn.Most[2], Casters = Drawn.Most[3] };
        }
    }
}
