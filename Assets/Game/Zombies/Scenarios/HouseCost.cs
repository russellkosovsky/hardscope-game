using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// What a map costs room by room, on High (-hsTier 3: Ultra, which the owner plays), at the owner's screen size: every door open, power on, 24 dead alive around the real player. In each place eight views are counted with time nearly stopped, then the player turns round once in real time.
    /// Counts (draws, set-pass, triangles, shadow casters, lamps that reach a pixel, decals) hold at any load; milliseconds only beside another map measured in the same hour.
    ///   python3 -I Tools/app.py make; HS_APP=.swarm/app/HARDSCOPE.app HS_SCENARIO=HouseCost HS_ARGS="-hsParts hall,lawn" Tools/perf.sh .swarm/house ZM_WhiteHouse ZM_Blackridge
    /// -hsZones a,b: only these. -hsRooms 0: with all that the tier gives on other maps (GraphicsApplier.Rooms). -hsPlaces 1: only the first place of each zone (a whole house in five minutes). -hsParts a,b (or all): in the dearest view of these zones each kind of thing is switched off in turn. -hsLamps 1: there every live lamp in view by itself too. -hsClear 1: the same for glass, smoke and beams that fill most of the picture, and a photograph. -hsLive 0: counts only. -hsBoth 1: counts every place a second time without ShadowSight. -hsAllRooms 1: as if one could see through walls (no occlusion, every shadow), for a before and after. -hsPictures 1: two views of each place, each with and without ShadowSight, to lay side by side (SightWalk does it all the way through the house, and compares by itself).
    /// </summary>
    public class HouseCost : CostCheck
    {
        static readonly (string zone, float x, float y, float z)[] House =
        {
            ("hall", 0, 0, 7), ("hall", -11, 0, 0.5f), ("hall", 0, 0, -7), ("dining", -19, 0, -9), ("dining", -10, 0, -6), ("dining", -19, 0, 6), ("east_room", 19, 0, 8), ("east_room", 17, 0, -4), ("east_room", 10, 0, -6), ("lawn", 0, 0, -14), ("lawn", 0, -1.2f, -26), ("lawn", -20, -1.2f, -44), ("rose", -32, -1.2f, -5), ("rose", -38, -1.2f, 4.75f),
            ("west_wing", -45, -1.2f, 4.5f), ("west_wing", -52.4f, -1.2f, -2), ("west_wing", -58, -1.2f, 5), ("oval_office", -45, -1.2f, -7), ("east_wing", 32, -1.2f, 4.75f), ("east_wing", 34, -1.2f, 9), ("east_wing", 44, -1.2f, 5), ("east_wing", 50, -1.2f, -4), ("bunker", 45, -5.6f, 2), ("bunker", 53, -5.6f, -3), ("situation", -55, -5.6f, -4), ("tunnel", 25, -5.6f, -4), ("tunnel", 0, -5.6f, 5), ("tunnel", -30, -5.6f, -6),
            ("vault", 0, -5.6f, -1), ("oath", 0, -5.6f, -15), ("upstairs", 9, 5.4f, 1), ("upstairs", -16, 5.4f, 0.5f), ("upstairs", 0, 5.4f, -7), ("upstairs", 17, 5.4f, -5), ("balcony", 0, 5.4f, -13.5f)
        };
        protected static List<(string zone, Vector3 at)> Spots()
        {
            var all = ScenarioRunner.Arg("-hsScene") == ZmKit.WhiteHouse ? House.Select(h => (h.zone, new Vector3(h.x, h.y, h.z))).ToList() : MapMarker.Find(MarkerType.ZmPlayerSpawn).Take(1).Concat(MapMarker.Find(MarkerType.ZmPerk)).Concat(MapMarker.Find(MarkerType.ZmBox)).Concat(MapMarker.Find(MarkerType.ZmRiser)).GroupBy(m => m.zone).SelectMany(g => g.Take(2)).Select(m => (m.zone, m.transform.position + (m.type is MarkerType.ZmPerk or MarkerType.ZmBox ? m.transform.forward * 1.5f : Vector3.zero))).ToList();
            var only = ScenarioRunner.Arg("-hsZones")?.Split(','); var most = int.Parse(ScenarioRunner.Arg("-hsPlaces", "9")); all = all.GroupBy(x => x.zone).SelectMany(g => g.Take(most)).ToList(); var good = new List<(string, Vector3)>(); foreach (var (z, p) in all) if ((only == null || only.Contains(z)) && NavMesh.SamplePosition(p, out var h, 2.5f, NavMesh.AllAreas)) good.Add((z, h.position)); return good;
        }

        /// <summary>The whole horde into this room, 2.5 to 9 m from the player, nobody behind a wall he would have to walk round.</summary>
        static void Gather(ZombiesMode m, Vector3 at)
        {
            var way = new NavMeshPath(); var r = new System.Random(5); foreach (var z in m.Undead.Alive.ToArray()) for (var i = 0; i < 60; i++)
            {
                var d = 2.5f + (float)r.NextDouble() * 6.5f; var a = Quaternion.Euler(0, (float)r.NextDouble() * 360, 0) * Vector3.forward * d; if (!NavMesh.SamplePosition(at + a, out var h, 0.8f, NavMesh.AllAreas) || !NavMesh.CalculatePath(h.position, at, NavMesh.AllAreas, way) || way.status != NavMeshPathStatus.PathComplete) continue;
                var l = 0f; for (var k = 1; k < way.corners.Length; k++) l += Vector3.Distance(way.corners[k - 1], way.corners[k]); if (i < 45 && l > d * 1.4f + 1) continue; z.HuntFrom(h.position); break;
            }
        }

        Light[] _lights; DecalProjector[] _decals;
        /// <summary>How many live lamps reach the surfaces one sees, on average and at most, over 40 x 26 spots of the view; and how many decals stand in it.</summary>
        (float mean, int most, int decals) Reach()
        {
            var sum = 0; var hits = 0; var most = 0; var sun = RenderSettings.sun; for (var i = 0; i < 40; i++) for (var j = 0; j < 26; j++)
            {
                if (!Physics.Raycast(Eye.ViewportPointToRay(new Vector3((i + 0.5f) / 40, (j + 0.5f) / 26)), out var h, 90, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) continue; var n = 0;
                foreach (var l in _lights) if (l && l != sun && l.isActiveAndEnabled && l.intensity > 0.001f) { var d = h.point - l.transform.position; if (l.range > 0.1f && d.sqrMagnitude < l.range * l.range && (l.type != LightType.Spot || Vector3.Angle(l.transform.forward, d) < l.spotAngle / 2)) n++; } sum += n; hits++; most = Mathf.Max(most, n);
            }
            var view = GeometryUtility.CalculateFrustumPlanes(Eye); var p = Eye.transform.position; return (sum / Mathf.Max(1f, hits), most, _decals.Count(d => d && d.isActiveAndEnabled && (d.transform.position - p).magnitude < d.drawDistance && GeometryUtility.TestPlanesAABB(view, new Bounds(d.transform.position, d.size))));
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Bosses, 40, "a night begins"); ZmBosses.Quiet = true; ZombiesMode.Current.Undead.Specials = false; yield return Begin(t); if (!Ready) yield break; ShadowSight.Eye = View; ShadowSight.Off = false; if (ScenarioRunner.Arg("-hsAllRooms") == "1") { View.useOcclusionCulling = false; ShadowSight.Off = true; } var m = ZombiesMode.Current; var live = float.Parse(ScenarioRunner.Arg("-hsLive", "6")); var parts = ScenarioRunner.Arg("-hsParts", "").Split(','); var tier = int.Parse(ScenarioRunner.Arg("-hsTier", "2")); if (ScenarioRunner.Arg("-hsRooms") == "0") GraphicsApplier.Rooms = false; yield return Tier(tier, W, H); m.StopAllCoroutines(); ZmKit.OpenEverything(m); yield return new WaitForSeconds(15); // the wave of light has run through the house
            _lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Where(l => l.type is LightType.Point or LightType.Spot && l.bakingOutput.lightmapBakeType != LightmapBakeType.Baked).ToArray(); _decals = Object.FindObjectsByType<DecalProjector>(FindObjectsInactive.Exclude); t.Log($"scene: {Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Length} mesh renderers, {_lights.Length} live lamps, {_decals.Length} decals, {Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude).Length} particle systems; {Memory()}");
            // What always goes into the shadow maps: things of more than 7 m, and whatever moves. The heaviest by name.
            var always = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && r.shadowCastingMode is UnityEngine.Rendering.ShadowCastingMode.On or UnityEngine.Rendering.ShadowCastingMode.TwoSided && r.GetComponent<MeshFilter>() is { sharedMesh: not null } && (!r.name.Contains("_LOD") || r.name.EndsWith("_LOD0"))).Select(r => { var x = r.GetComponent<MeshFilter>().sharedMesh; return (r, large: r.bounds.size.magnitude > 7, tris: Enumerable.Range(0, x.subMeshCount).Sum(i => (long)x.GetIndexCount(i)) / 3); }).ToArray();
            t.Log($"shadows: {always.Count(x => x.large)} large things with {always.Where(x => x.large).Sum(x => x.tris) / 1000}k triangles, {always.Count(x => !x.large)} small ones with {always.Where(x => !x.large).Sum(x => x.tris) / 1000}k; the heaviest large ones: " + string.Join(", ", always.Where(x => x.large).OrderByDescending(x => x.tris).Take(24).Select(x => $"{x.r.name} {x.tris / 1000f:0.0}k")));
            t.Log("room | place | draws worst, middle | set-pass | triangles k | shadow casters | lamps on a pixel mean, most | decals | gpu worst, middle | submit | render thread");
            foreach (var (zone, at) in Spots())
            {
                m.Player.Teleport(at + Vector3.up * 0.05f, 0); while (m.Undead.Alive.Count < ZmRules.MaxAlive && m.Undead.Spawn(UndeadKind.Walker, 1e6f, UndeadGait.Jog)) { } Gather(m, at); yield return new WaitForSeconds(0.7f); Time.timeScale = 0.02f; var eye = Local.Actor.EyePosition; var seen = new List<(Cost c, long pass, (float mean, int most, int decals) r, float yaw)>();
                for (var i = 0; i < 8; i++) { Look(eye, Quaternion.Euler(4, i * 45, 0)); yield return Settle(); yield return Take(6); seen.Add((_now, Drawn.Most[1], Reach(), i * 45)); }
                string Two(System.Func<(Cost c, long pass, (float mean, int most, int decals) r, float yaw), float> v, string f = "0") { var s = seen.Select(v).OrderByDescending(x => x).ToArray(); return $"{s[0].ToString(f)}, {s[4].ToString(f)}"; }
                if (ScenarioRunner.Arg("-hsBoth") == "1")
                {
                    var with = seen; seen = new(); ShadowSight.Off = true; for (var i = 0; i < 8; i++) { Look(eye, Quaternion.Euler(4, i * 45, 0)); yield return Settle(); yield return Take(6); seen.Add((_now, Drawn.Most[1], Reach(), i * 45)); }
                    t.Log($"room {zone,-11} | {at.x:0},{at.y:0},{at.z:0} | without them: {Two(s => s.c.Draws)} | {Two(s => s.pass)} | {Two(s => s.c.Triangles / 1000)} | {Two(s => s.c.Casters)} | {seen.Max(s => s.r.mean):0.0}, {seen.Max(s => s.r.most)} | {Two(s => s.r.decals)} | {Two(s => s.c.Gpu, "0.0")} | {Two(s => s.c.Submit, "0.0")} | {Two(s => s.c.Render, "0.0")}"); seen = with; ShadowSight.Off = false;
                }
                var worst = seen.OrderByDescending(s => s.c.Gpu).First(); t.Log($"room {zone,-11} | {at.x:0},{at.y:0},{at.z:0} | {Two(s => s.c.Draws)} | {Two(s => s.pass)} | {Two(s => s.c.Triangles / 1000)} | {Two(s => s.c.Casters)} | {seen.Max(s => s.r.mean):0.0}, {seen.Max(s => s.r.most)} | {Two(s => s.r.decals)} | {Two(s => s.c.Gpu, "0.0")} | {Two(s => s.c.Submit, "0.0")} | {Two(s => s.c.Render, "0.0")} | dearest towards {worst.yaw}, {m.Undead.Alive.Count} dead, load {Load:0}");
                Look(eye, Quaternion.Euler(4, worst.yaw, 0)); if (ScenarioRunner.Arg("-hsPictures") == "1") foreach (var turn in new[] { 0, 135 })
                {
                    // The same moment twice, with everything on and with what cannot be seen at rest: they must not differ.
                    Look(eye, Quaternion.Euler(4, worst.yaw + turn, 0)); yield return Settle(); yield return Take(4); Picture(t, $"{zone}_{at.x:0}_{at.z:0}_{turn}_sight", 1152, false); ShadowSight.Off = true; yield return Settle(); yield return Take(4); Picture(t, $"{zone}_{at.x:0}_{at.z:0}_{turn}_all", 1152, false); ShadowSight.Off = false;
                }
                Look(eye, Quaternion.Euler(4, worst.yaw, 0)); yield return Settle();
                if (parts.Contains("all") || parts.Contains(zone)) { yield return Take(); _full = _now; _place = $"{zone} {at.x:0},{at.z:0}"; yield return Parts(); }
                Time.timeScale = 1; if (live > 0) { Gather(m, at); yield return Live(t, tier, 3456, 2234, live, $"{zone} {at.x:0},{at.z:0}"); }
            }
            GraphicsApplier.Preview(-1);
        }

        /// <summary>Until what cannot be seen from here has gone to rest: they look only while pictures are drawn.</summary>
        IEnumerator Settle() { for (var end = Time.realtimeSinceStartup + 0.55f; Time.realtimeSinceStartup < end;) { Draw(); yield return null; } }
        void t_(string s) => _t.Log(s);
        IEnumerator Parts()
        {
            IEnumerator Group<T>(string name, IEnumerable<T> which) where T : Renderer { var l = which.Where(r => r.enabled && r.gameObject.layer != Layers.Viewmodel).ToArray(); return Row($"{l.Length} {name}", () => { foreach (var r in l) r.enabled = false; }, () => { foreach (var r in l) if (r) r.enabled = true; }); }
            var mesh = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude); bool Clear(Renderer r) => r.sharedMaterial && r.sharedMaterial.renderQueue >= 2900; bool Small(Renderer r) => r.bounds.size.magnitude < 0.8f; var lamps = _lights.Where(l => l && l.enabled).ToArray(); var decals = Feature<DecalRendererFeature>();
            yield return Row("nothing (error of the method)", () => { }, () => { });
            yield return Row($"{lamps.Length} live lamps", () => { foreach (var l in lamps) l.enabled = false; }, () => { foreach (var l in lamps) if (l) l.enabled = true; }, 0.5f); if (Object.FindAnyObjectByType<ShadowSight>() is { } shade) { t_($"{shade.Throwing} of {shade.Count} things throw shadows here"); yield return Row("without ShadowSight", () => ShadowSight.Off = true, () => ShadowSight.Off = false, 0.8f, true); } yield return Row("lamp shadows", () => ShadowBudget.Force = 0, () => ShadowBudget.Force = -1, 0.5f);
            yield return Row("live shadows: five lamps instead of three", () => ShadowBudget.Force = 30, () => ShadowBudget.Force = -1, 0.5f, true);
            var sun = RenderSettings.sun; if (sun) { var kind = sun.shadows; yield return Row("moon shadows", () => sun.shadows = LightShadows.None, () => sun.shadows = kind); }
            var urp = Urp; var far0 = urp.shadowDistance; var casc = urp.shadowCascadeCount; foreach (var (n, m) in new[] { (3, 40f), (2, 25f) }) yield return Row($"moon shadows: {n} maps to {m} m instead of {casc} to {far0:0}", () => { urp.shadowDistance = m; urp.shadowCascadeCount = n; }, () => { urp.shadowDistance = far0; urp.shadowCascadeCount = casc; });
            IEnumerator Shadows(string name, IEnumerable<Renderer> which) { var l = which.Where(r => r.enabled && r.gameObject.layer != Layers.Viewmodel && r.shadowCastingMode is UnityEngine.Rendering.ShadowCastingMode.On or UnityEngine.Rendering.ShadowCastingMode.TwoSided).ToArray(); var was = l.Select(r => r.shadowCastingMode).ToArray(); return Row($"shadows of {l.Length} {name}", () => { foreach (var r in l) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }, () => { for (var i = 0; i < l.Length; i++) if (l[i]) l[i].shadowCastingMode = was[i]; }); }
            bool Large(Renderer r) { var g = r.GetComponentInParent<LODGroup>(); var b = r.bounds; if (g) foreach (var x in g.GetLODs()[0].renderers) if (x) b.Encapsulate(x.bounds); return b.size.magnitude > 7; } yield return Shadows("things over 7 m (walls, floors)", mesh.Where(Large)); yield return Shadows("things under 7 m", mesh.Where(r => !Large(r))); yield return Shadows("bodies", Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude));
            var fog = Feature<VolumetricFogRendererFeature>(); yield return Row("fog", () => fog.SetActive(false), () => fog.SetActive(true)); var msaa = urp.msaaSampleCount; if (msaa > 2) yield return Row($"{msaa}x instead of 2x MSAA", () => urp.msaaSampleCount = 2, () => urp.msaaSampleCount = msaa); var scale = urp.renderScale; if (scale > 0.7f) yield return Row($"{W * H * scale * scale / 1e6f:0.0} instead of 2.8 million pixels", () => urp.renderScale = Mathf.Sqrt(2.8e6f / (W * H)), () => urp.renderScale = scale); if (urp.hdrColorBufferPrecision == HDRColorBufferPrecision._64Bits) yield return Row("64 instead of 32 bit colour", () => { urp.hdrColorBufferPrecision = HDRColorBufferPrecision._32Bits; Size(W, H, scale); }, () => { urp.hdrColorBufferPrecision = HDRColorBufferPrecision._64Bits; Size(W, H, scale); });
            var ao = Feature<ScreenSpaceAmbientOcclusion>(); if (ao) yield return Row("ambient occlusion", () => ao.SetActive(false), () => ao.SetActive(true)); var more = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); var v = new GameObject("CostVolume").AddComponent<UnityEngine.Rendering.Volume>(); v.isGlobal = true; v.priority = 1000; v.sharedProfile = more; void Thin() { var f = more.Add<FogVolumeComponent>(); f.screenResolutionPercentage.Override(8); f.volumeSliceCount.Override(48); }
            if (GraphicsApplier.Rooms && QualitySettings.GetQualityLevel() > 2) yield return Row("all that Ultra gives on other maps", () => { GraphicsApplier.Rooms = false; Size(W, H, scale); }, () => { GraphicsApplier.Rooms = true; Size(W, H, scale); }, 0.5f, true); var lod = QualitySettings.lodBias; if (lod > 1.5f) yield return Row($"detail levels: {lod:0.0} instead of 1.4", () => QualitySettings.lodBias = 1.4f, () => QualitySettings.lodBias = lod);
 Object.Destroy(v.gameObject);
            var some = _decals.Where(d => d && d.enabled).ToArray(); yield return Row($"{some.Length} decals", () => { foreach (var d in some) d.enabled = false; }, () => { foreach (var d in some) if (d) d.enabled = true; });
            yield return Group("bodies", Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)); yield return Group("particle layers", Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Exclude)); yield return Group("clear things (glass, beams, nets)", mesh.Where(Clear)); yield return Group("small things under 0.8 m", mesh.Where(r => !Clear(r) && Small(r)));
            var cast = mesh.Where(r => r.enabled && Small(r) && r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On).ToArray(); yield return Row($"shadows of {cast.Length} small things", () => { foreach (var r in cast) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }, () => { foreach (var r in cast) if (r) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; });
            if (ScenarioRunner.Arg("-hsClear") == "1")
            {
                Picture(_t, $"parts_{_place}".Replace(' ', '_').Replace(',', '_'), 1728, false); var planes = GeometryUtility.CalculateFrustumPlanes(Eye); float Share(Renderer r) { var b = r.bounds; if (b.Contains(Eye.transform.position)) return 1; Vector2 lo = Vector2.one, hi = Vector2.zero; for (var i = 0; i < 8; i++) { var v = Eye.WorldToViewportPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); if (v.z < 0.02f) { lo = Vector2.zero; hi = Vector2.one; break; } lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); } lo = Vector2.Max(lo, Vector2.zero); hi = Vector2.Min(hi, Vector2.one); return Mathf.Max(0, hi.x - lo.x) * Mathf.Max(0, hi.y - lo.y); }
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && r is not SkinnedMeshRenderer && r.gameObject.layer != Layers.Viewmodel && r.sharedMaterials.Any(x => x && x.renderQueue > 2500) && GeometryUtility.TestPlanesAABB(planes, r.bounds)).OrderByDescending(Share).Take(30).ToArray()) yield return Row($"clear: {(r.transform.parent ? r.transform.parent.name + "/" : "")}{r.name} [{string.Join(", ", r.sharedMaterials.Where(x => x).Select(x => $"{x.name} {x.shader.name.Split('/').Last()}"))}] {Share(r) * 100:0} % of the picture, {Vector3.Distance(r.bounds.center, Eye.transform.position):0.0} m off", () => r.enabled = false, () => { if (r) r.enabled = true; });
            }
            if (ScenarioRunner.Arg("-hsLamps") == "1") foreach (var l in _lights.Where(l => l && l.isActiveAndEnabled && GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(Eye), new Bounds(l.transform.position, Vector3.one * l.range * 1.4f))).OrderBy(l => Vector3.Distance(l.transform.position, Eye.transform.position)).Take(24).ToArray())
            { var at = l.transform.position; var kind = l.shadows; yield return Row($"{l.transform.parent.name}/{l.name} {l.type} {at:F1} range {l.range:0} x{l.intensity:0}{(kind != LightShadows.None ? " with shadow" : "")}, {Vector3.Distance(at, Eye.transform.position):0.0} m off", () => l.enabled = false, () => l.enabled = true, 0.05f); }
            // What stands in rooms that cannot be seen from here: the most that switching off room by room could bring.
            var p = Eye.transform.position; var far = mesh.Where(r => r.enabled && !Clear(r) && r.bounds.size.magnitude < 6 && Hidden(p, r.bounds)).ToArray(); yield return Row($"{far.Length} things behind walls", () => { foreach (var r in far) r.enabled = false; }, () => { foreach (var r in far) if (r) r.enabled = true; });
        }
        static bool Hidden(Vector3 eye, Bounds b) { foreach (var x in new[] { -0.9f, 0, 0.9f }) foreach (var y in new[] { -0.9f, 0, 0.9f }) foreach (var z in new[] { -0.9f, 0, 0.9f }) { var q = b.center + Vector3.Scale(b.extents, new Vector3(x, y, z)); if (!Physics.Linecast(eye, q, out var h, 1 << Layers.Default, QueryTriggerInteraction.Ignore) || (h.point - q).magnitude < 0.6f) return false; } return true; }
        internal static string Memory() { long M(string n) { using var r = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, n); return r.LastValue >> 20; } return $"memory MB: textures {Texture.currentTextureMemory >> 20} (wanted {Texture.desiredTextureMemory >> 20}, all of them in full {Texture.totalTextureMemory >> 20}), graphics {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20}, engine {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20}, scripts {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() >> 20}, whole game {M("App Resident Memory")}"; }
    }
}
