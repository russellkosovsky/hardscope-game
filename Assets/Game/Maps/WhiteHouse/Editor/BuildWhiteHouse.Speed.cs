using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// What makes the finished house quick. Runs by itself after everybody's things and lamps are in, before the bake; nobody has to think of it while dressing.
    /// 1. Who throws shadows: only what the moon or a lamp with shadows really reaches. A thing that stands in the shadow of the walls all over cannot throw one of its own, but the graphics chip would draw it into every shadow map: 1,300 to 2,400 draws in every view of the bare house.
    /// 2. What can be seen from where (occlusion): behind a wall nothing is drawn. Solid, still things of some size hide others, never glass, doors, or what the secret moves.
    /// 3. Which lamps work: those whose light falls on something one can see (LampSight).
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        /// <summary>One thing with all its levels of detail.</summary>
        class Thing { public MeshRenderer[] R; public Bounds B; public Vector3[] Spots; public bool Shell; public Collider[] Own; }
        static bool See(Material m) => m && m.renderQueue >= 2450; // glass, nets, leaves: one sees through
        static bool Moves(Transform t) => t.GetComponentInParent<MapMarker>() || t.GetComponentInParent<LampFlicker>() || t.GetComponentInParent<Animator>() || t.GetComponentInParent<Rigidbody>() || Dread(t);

        static bool Dread(Transform t) { for (; t; t = t.parent) if (t.name.StartsWith("P_Dread")) return true; return false; } // living things of the ruin

        static void Speed(Transform root)
        {
            Physics.SyncTransforms(); var era = Object.FindAnyObjectByType<ZmEra>(FindObjectsInactive.Include); var later = era ? era.then.show.Concat(era.dawn.show).Concat(era.now.show).Where(g => g).Select(g => g.transform).ToArray() : new Transform[0]; bool Later(Transform t) => later.Any(l => t == l || t.IsChildOf(l));
            var things = new List<Thing>(); var taken = new HashSet<MeshRenderer>(); var random = new System.Random(7);
            void Add(MeshRenderer[] r) { r = r.Where(x => x && taken.Add(x)).ToArray(); if (r.Length == 0) return; var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds); things.Add(new Thing { R = r, B = b }); }
            foreach (var g in root.GetComponentsInChildren<LODGroup>()) Add(g.GetLODs().SelectMany(l => l.renderers).OfType<MeshRenderer>().ToArray()); foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) if (r.enabled) Add(new[] { r });
            var byCollider = new Dictionary<Collider, Thing>(); foreach (var t in things)
            {
                var r = t.R[0]; t.Own = t.R.SelectMany(x => x.GetComponents<Collider>()).Where(c => c.enabled && !c.isTrigger).ToArray(); foreach (var c in t.Own) byCollider[c] = t;
                t.Shell = t.Own.Any(c => c.gameObject.layer == Layers.Default) && t.B.size.magnitude > 2.5f && !See(r.sharedMaterial) && !Moves(r.transform) && !Later(r.transform);
            }

            // ---- who hides whom
            foreach (var t in things) foreach (var r in t.R)
            {
                var f = GameObjectUtility.GetStaticEditorFlags(r.gameObject); var still = !Moves(r.transform) && !Later(r.transform); var hides = still && !r.sharedMaterials.Any(See) && r.bounds.size.magnitude > 2 && (f & StaticEditorFlags.BatchingStatic) != 0;
                f = hides ? f | StaticEditorFlags.OccluderStatic : f & ~StaticEditorFlags.OccluderStatic; f = still ? f | StaticEditorFlags.OccludeeStatic : f & ~StaticEditorFlags.OccludeeStatic; GameObjectUtility.SetStaticEditorFlags(r.gameObject, f);
            }

            // ---- who throws shadows
            // The moon of this night, and the light of 1814 and of the morning after, which come from elsewhere.
            var suns = new List<Vector3> { -RenderSettings.sun.transform.forward }; if (era) foreach (var l in new[] { era.then, era.dawn }) if (l.sunEuler != Vector3.zero) suns.Add(Quaternion.Euler(l.sunEuler) * Vector3.back); var lamps = root.GetComponentsInChildren<Light>(true).Where(l => l.type != LightType.Directional && l.type != LightType.Rectangle && l.shadows != LightShadows.None && l.lightmapBakeType != LightmapBakeType.Baked).ToArray(); var hits = new RaycastHit[64];
            bool Blocked(Vector3 from, Vector3 dir, float far, Thing self) { var n = Physics.RaycastNonAlloc(from, dir, hits, far, 1 << Layers.Default, QueryTriggerInteraction.Ignore); for (var i = 0; i < n; i++) if (byCollider.TryGetValue(hits[i].collider, out var by) && by != self && by.Shell && by.R[0].shadowCastingMode != ShadowCastingMode.Off) return true; return false; }
            int all = 0, moonless = 0, dark = 0;
            foreach (var t in things.OrderByDescending(t => t.Shell).ThenBy(t => t.B.size.magnitude))
            {
                var cast = t.R.Where(r => r.shadowCastingMode == ShadowCastingMode.On || r.shadowCastingMode == ShadowCastingMode.TwoSided).ToArray(); if (cast.Length == 0 || Later(t.R[0].transform)) continue; all++;
                // Papers, crumbs, shards and frames of one room in one mesh, flat on their wall or floor: nobody sees their shadow, but all their triangles would be drawn for it.
                var own = t.R[0].name; if (own.Contains("_Small") || own.Contains("_Joinery") || own.Contains("Crumbs") || own.Contains("_Coal_") || own.StartsWith("Oath_Stones")) { dark++; foreach (var r in cast) r.shadowCastingMode = ShadowCastingMode.Off; continue; } var spots = Spots(t.R[0], random); var s = t.B.size; var least = Mathf.Min(s.x, Mathf.Min(s.y, s.z)); var most = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
                // Paper, cartridge cases, flat rubble: their shadow is smaller than a texel of the shadow map.
                var tiny = most < 0.22f || least < 0.035f && most < 1.2f; var moonlit = !tiny && suns.Any(up => spots.Any(p => !Blocked(p + up * 0.03f, up, 90, t))); if (moonlit) continue; moonless++;
                var lamplit = !tiny && (Moves(t.R[0].transform) ? lamps.Any(l => t.B.SqrDistance(l.transform.position) < l.range * l.range) : lamps.Any(l => t.B.SqrDistance(l.transform.position) < l.range * l.range && spots.Any(p => { var d = l.transform.position - p; var far = d.magnitude; return far < l.range && !Blocked(p + d / far * 0.03f, d / far, far - 0.06f, t); })));
                // Mouldings lie flat on their wall: what shadow they throw is in the wall's own bake and in the ambient occlusion.
                var trim = t.R[0].name.Contains("_Mouldings") || t.R[0].name.Contains("_Joinery") || t.R[0].name.StartsWith("Rib"); if (lamplit && !trim) continue; dark++; foreach (var r in cast) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Twins(root, Later);
            // ---- where the light of each lamp falls
            var old = root.GetComponentInChildren<LampSight>(true); if (old) Object.DestroyImmediate(old.gameObject); var sight = new GameObject("LampSight").AddComponent<LampSight>(); sight.transform.SetParent(root, false); var lit = new List<LampSight.Lamp>();
            foreach (var l in root.GetComponentsInChildren<Light>(true)) if (l.type is LightType.Point or LightType.Spot && l.lightmapBakeType != LightmapBakeType.Baked && !Later(l.transform)) lit.Add(new LampSight.Lamp { light = l, balls = Balls(l) });
            Vector4[] Balls(Light l)
            {
                var at = l.transform.position; var cells = new Dictionary<Vector3Int, List<Vector3>>(); void Put(Vector3 p) { var c = Vector3Int.FloorToInt(p / 2.5f); if (!cells.TryGetValue(c, out var x)) cells[c] = x = new(); x.Add(p); } Put(at);
                for (var i = 0; i < 400; i++)
                {
                    var y = 1 - (i + 0.5f) / 200; var a = i * 2.399963f; var q = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); if (l.type == LightType.Spot && Vector3.Angle(d, l.transform.forward) > l.spotAngle / 2 + 4) continue; var far = l.range * 0.95f;
                    var n = Physics.RaycastNonAlloc(at, d, hits, far, 1 << Layers.Default, QueryTriggerInteraction.Ignore); for (var h = 0; h < n; h++) if (byCollider.TryGetValue(hits[h].collider, out var by) && by.Shell) far = Mathf.Min(far, hits[h].distance); for (var f = far - 0.25f; f > 0.3f; f -= 2.5f) Put(at + d * f);
                }
                return cells.Values.Select(c => { var m = c.Aggregate(Vector3.zero, (s, p) => s + p) / c.Count; return new Vector4(m.x, m.y, m.z, c.Max(p => Vector3.Distance(p, m)) + 0.2f); }).ToArray();
            }
            sight.lamps = lit.ToArray();
            // ---- decals: a drop of blood is not looked for on the far side of the lawn
            var decals = root.GetComponentsInChildren<DecalProjector>(true); foreach (var d in decals) d.drawDistance = Mathf.Min(d.drawDistance, Mathf.Clamp(Mathf.Max(d.size.x, d.size.y) * 24, 12, 45));
            Debug.Log($"[HS] SPEED {things.Count} things; {all} threw shadows, {moonless} of them out of the moon's reach, {dark} throw none any more ({lamps.Length} lamps with shadows); {decals.Length} decals; {lit.Count} lamps in {lit.Sum(l => l.balls.Length)} balls; {things.Count(t => (GameObjectUtility.GetStaticEditorFlags(t.R[0].gameObject) & StaticEditorFlags.OccluderStatic) != 0)} hide others");
        }
        /// <summary>Trees, the fountain: whatever is more than 7 m long is drawn into all four shadow maps in every picture, and always with its finest level, the second one only comes a hundred metres away. A lighter level throws for all of them, unseen: the middle one where one walks past (the lightest has lost its twigs, and their shadow on the snow is worth seeing), the lightest outside the walls.</summary>
        internal static void Twins(Transform root, System.Func<Transform, bool> later)
        {
            int twins = 0, saved = 0; var area = Object.FindFirstObjectByType<MapInfo>().playArea; foreach (var g in root.GetComponentsInChildren<LODGroup>())
            {
                var levels = g.GetLODs(); if (levels.Length < 2 || later(g.transform) || Moves(g.transform)) continue; var all_ = levels.SelectMany(l => l.renderers).OfType<MeshRenderer>().ToArray(); int Tris(IEnumerable<Renderer> r) => r.OfType<MeshRenderer>().Sum(x => x.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3); if (all_.Length == 0 || all_.All(r => r.shadowCastingMode == ShadowCastingMode.Off)) continue;
                var box = all_[0].bounds; foreach (var r in all_) box.Encapsulate(r.bounds); var thrower = levels[box.Intersects(area) ? 1 : levels.Length - 1].renderers; int fine = Tris(levels[0].renderers), plain = Tris(thrower); if (box.size.magnitude < 7 || fine - plain < 2000) continue; twins++; saved += fine - plain;
                foreach (var r in thrower.OfType<MeshRenderer>()) { var o = new GameObject(r.name + "_Shade"); o.transform.SetParent(r.transform.parent, false); o.transform.SetLocalPositionAndRotation(r.transform.localPosition, r.transform.localRotation); o.transform.localScale = r.transform.localScale; o.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; var q = o.AddComponent<MeshRenderer>(); q.sharedMaterials = r.sharedMaterials; q.shadowCastingMode = ShadowCastingMode.ShadowsOnly; q.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(o, GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.ContributeGI); }
                foreach (var r in all_) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Debug.Log($"[HS] {twins} large things let a lighter level throw their shadow: {saved} triangles less in every shadow map");
        }

        /// <summary>Points on its surface, more on large faces.</summary>
        static Vector3[] Spots(MeshRenderer r, System.Random random)
        {
            var mesh = r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null; if (!mesh) return new[] { r.bounds.center }; var v = mesh.vertices; var t = mesh.triangles; if (t.Length == 0) return new[] { r.bounds.center }; var sums = new double[t.Length / 3]; var sum = 0.0; for (var i = 0; i < sums.Length; i++) sums[i] = sum += Vector3.Cross(v[t[i * 3 + 1]] - v[t[i * 3]], v[t[i * 3 + 2]] - v[t[i * 3]]).magnitude;
            var n = Mathf.Clamp((int)(r.bounds.size.sqrMagnitude * 12), 40, 500); var p = new Vector3[n]; for (var i = 0; i < n; i++) { var at = System.Array.BinarySearch(sums, random.NextDouble() * sum); if (at < 0) at = ~at; at = Mathf.Min(at, sums.Length - 1); float a = (float)random.NextDouble(), b = (float)random.NextDouble(); if (a + b > 1) { a = 1 - a; b = 1 - b; } var o = v[t[at * 3]]; p[i] = r.transform.TransformPoint(o + (v[t[at * 3 + 1]] - o) * a + (v[t[at * 3 + 2]] - o) * b); } return p;
        }

        /// <summary>
        /// Speed and Sight on the scene as it is saved (-hsBuild 1 -hsSpeed 0: builds it first, without them), with the same pictures before, after the shadows, and after the occlusion: they must be the same to the eye.
        ///   u.py method Hardscope.EditorTools.BuildWhiteHouse.SpeedLook -- -hsOut dir -hsViews "name:x,y,z,yaw,pitch,fov;..."   (P_ in front: power on)
        /// </summary>
        public static void SpeedLook()
        {
            if (ScenarioRunner.Arg("-hsBuild", "0") == "1") Build(); EditorSceneManager.OpenScene("Assets/Game/Maps/WhiteHouse/ZM_WhiteHouse.unity"); var dir = ScenarioRunner.Arg("-hsOut"); void Look(string what) { System.IO.Directory.CreateDirectory($"{dir}/{what}"); WhiteHouseCheck.Shoot($"{dir}/{what}"); }
            Weigh(); Look("a_before"); Look("a_again"); Speed(Object.FindAnyObjectByType<MapInfo>().transform.root); Look("b_shadows"); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); Sight(); Look("c_sight");
        }

        /// <summary>What is heavy in the open scene: triangles by kind of thing, textures by size.</summary>
        static void Weigh()
        {
            var tris = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude).Where(f => f.sharedMesh && f.TryGetComponent<MeshRenderer>(out var r) && r.enabled && (!f.name.Contains("_LOD") || f.name.EndsWith("_LOD0"))).GroupBy(f => f.sharedMesh).Select(g => (g.Key.name, n: g.Count(), t: Enumerable.Range(0, g.Key.subMeshCount).Sum(i => (long)g.Key.GetIndexCount(i)) / 3)).ToArray();
            Debug.Log($"[HS] WEIGH {tris.Sum(x => x.n * x.t) / 1000}k triangles in {tris.Sum(x => x.n)} meshes: " + string.Join(", ", tris.OrderByDescending(x => x.n * x.t).Take(40).Select(x => $"{x.name} {x.n} x {x.t / 1000f:0.0}k")));
            var tex = EditorUtility.CollectDependencies(new Object[] { Object.FindAnyObjectByType<MapInfo>().transform.root.gameObject }).OfType<Texture>().Select(x => (x.name, x.width, mb: UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x) / 1048576f)).ToArray(); Debug.Log($"[HS] WEIGH {tex.Length} textures {tex.Sum(x => x.mb):0} MB: " + string.Join(", ", tex.OrderByDescending(x => x.mb).Take(40).Select(x => $"{x.name} {x.width} {x.mb:0.0}")));
        }

        /// <summary>What can be seen from where, for the saved scene. Without it everything is drawn, nothing breaks. About a minute, 2 MB.</summary>
        public static void Sight()
        {
            var t = System.Diagnostics.Stopwatch.StartNew(); StaticOcclusionCulling.Clear(); StaticOcclusionCulling.smallestOccluder = 1.2f; StaticOcclusionCulling.smallestHole = 0.15f; StaticOcclusionCulling.backfaceThreshold = 100; var ok = StaticOcclusionCulling.Compute();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); Debug.Log($"[HS] SIGHT {(ok ? "ok" : "FAILED")}: {t.Elapsed.TotalSeconds:0} s");
        }
    }
}
