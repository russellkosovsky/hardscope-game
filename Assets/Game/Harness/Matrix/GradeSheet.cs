using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Material for a colourist: the fixed views of Tools/look/views.txt on every map, some with colour cards (white, grey, black, skin, blood, cloth, blue) and people in the sun and in the shade.
    /// Each view is saved as the player sees it (.png) and as the light before the grade (.half, half floats, haze and bloom included). Tools/look/grade.py tries other LookBuilder numbers on that light in seconds, without the engine.
    ///   python3 -I Tools/u.py play GradeSheet .swarm/look --seconds 1200 -- -hsMaps dozh [-hsOnly quay,sun] [-hsTry file]
    /// -hsTry: what lies before the grade needs the engine (haze, bloom). One candidate per line, photographed at every view of that map: o name Bloom.intensity=0.2 FogVolumeComponent.volumetricFogDensity=0.001 ...
    /// </summary>
    public class GradeSheet : Scenario
    {
        const int W = 1296, H = 838;
        static readonly string Maps = ScenarioRunner.Arg("-hsMaps", "dozh"); static readonly string[] Only = ScenarioRunner.Arg("-hsOnly")?.Split(',');
        public override MatchConfig Config => For(Maps[0]);
        static MatchConfig For(char map) { if (map == 'z') ZombiesMode.HeroFactory = null; return map == 'z' ? new() { mode = GameMode.Zombies, scene = "ZM_Blackridge" } : new() { scene = map switch { 'o' => "MP_Outpost", 'h' => "MP_Highline", _ => "MP_Drydock" }, friendlyBots = 0, enemyBots = 0, scoreLimit = 900, timeLimit = 3600 }; }
        static readonly (string n, Color c)[] Cards = { ("white", new(0.80f, 0.80f, 0.80f)), ("grey", new(0.18f, 0.18f, 0.18f)), ("black", new(0.04f, 0.04f, 0.04f)), ("blue", new(0.05f, 0.11f, 0.30f)), ("skin", new(0.45f, 0.27f, 0.19f)), ("dark", new(0.15f, 0.08f, 0.055f)), ("blood", new(0.16f, 0.008f, 0.008f)), ("cloth", new(0.10f, 0.105f, 0.06f)) };

        ScenarioRunner _t; PlayerActor _p; Camera _cam; Volume _flat; readonly List<Volume> _tries = new(); readonly List<string> _marks = new(); char _map;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; var views = File.ReadAllLines(ScenarioRunner.Arg("-hsViews", "Tools/look/views.txt")).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split(' ')).Where(v => Only == null || Only.Contains(v[2])).ToArray();
            for (var i = 0; i < Maps.Length; i++) { _map = Maps[i]; if (i > 0) yield return Load(() => GameSession.Start(For(_map))); yield return Map(views); }
            File.WriteAllLines($"{t.OutDir}/marks.txt", _marks);
        }
        static IEnumerator Load(Action go) { var there = false; void On(Scene s, LoadSceneMode m) => there = true; SceneManager.sceneLoaded += On; go(); while (!there) yield return null; SceneManager.sceneLoaded -= On; yield return null; yield return null; }

        IEnumerator Map(string[][] views)
        {
            if (_map == 'z') yield return _t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && Local.Player != null, 25f, "Blackridge plays");
            else { yield return _t.Until(() => Match.Current != null, 15f, "a match"); yield return new WaitForSeconds(0.5f); Match.Current.RequestSpawn(new Loadout { primary = "carbine", secondary = "p9" }); yield return _t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 20f, _map + " plays"); }
            _p = (PlayerActor)Local.Actor; _p.Invulnerable = true; _p.Source = new ScriptedInput(); if (_map == 'z') Quiet(); yield return new WaitForSeconds(2f);
            _cam = new GameObject("SheetCam").AddComponent<Camera>(); _cam.enabled = false; _cam.nearClipPlane = 0.05f; _cam.farClipPlane = 3000; _cam.cullingMask = ~(1 << 5 | 1 << Layers.Viewmodel); _cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            _flat = Laid("Ungraded", 1001); foreach (var c in new[] { typeof(Tonemapping), typeof(ColorAdjustments), typeof(WhiteBalance), typeof(ShadowsMidtonesHighlights), typeof(SplitToning), typeof(LiftGammaGain), typeof(ColorCurves), typeof(FilmGrain) }) _flat.profile.Add(c, true);
            _tries.Clear(); var file = ScenarioRunner.Arg("-hsTry"); if (file != null) foreach (var l in File.ReadAllLines(file)) if (l.Length > 2 && l[0] == _map) _tries.Add(Candidate(l[2..].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)));
            var power = false; foreach (var v in views.Where(v => char.ToLower(v[0][0]) == _map))
            {
                if (v[0] == "Z" && !power) { power = true; ZombiesMode.Current.TurnPowerOn(); yield return new WaitForSeconds(4f); }
                var name = $"{_map}_{v[2]}"; if (_map == 'z') Quiet();
                switch (v[1])
                {
                    case "free": { var f = Numbers(v[3]); yield return Free(name, new(f[0], f[1], f[2]), Quaternion.Euler(f[4], f[3], 0), f[5]); break; }
                    case "intro": { var m = Ordered(MarkerType.IntroCamera); if (m.Count == 0) { _t.Fail(name + ": no such camera"); break; } var at = m[int.Parse(v[3]) % m.Count].transform; yield return Free(name, at.position, at.rotation, 55); break; }
                    case "spawn": { var m = Ordered(v[3] == "Alpha" ? MarkerType.SpawnAlpha : MarkerType.SpawnBravo)[0].transform; yield return Hand(name, m.position, m.forward, 0); break; }
                    case "hand": { var p = v[3].Split(','); var flag = !p[0].Any(char.IsDigit); var at = flag ? Ordered(MarkerType.Flag)[p[0][0] - 'A'].transform.position : new Vector3(N(p[0]), N(p[1]), N(p[2])); at = Ground(at); var yaw = p[flag ? 1 : 3]; yield return Hand(name, at, yaw == "open" ? Open(at) : Quaternion.Euler(0, N(yaw), 0) * Vector3.forward, N(p[^1])); break; }
                    case "cards": yield return Table(name, v[3]); break;
                }
            }
            Object.Destroy(_cam.gameObject);
        }
        /// <summary>Always the same marker first, whatever order the scene loads them in.</summary>
        static List<MapMarker> Ordered(MarkerType type) => MapMarker.Find(type).OrderBy(m => m.transform.position.x).ThenBy(m => m.transform.position.z).ToList();
        static void Quiet() { var m = ZombiesMode.Current; m.Undead.ClearAll(); m.Undead.Pending = 0; }
        static float N(string s) => float.Parse(s, CultureInfo.InvariantCulture); static float[] Numbers(string s) => s.Split(',').Select(N).ToArray();

        IEnumerator Free(string name, Vector3 at, Quaternion look, float fov) { _cam.transform.SetPositionAndRotation(at, look); _cam.fieldOfView = fov; for (var i = 0; i < 24; i++) { Capture.Render(_cam, 324, 210, false); yield return null; } yield return Picture(name, _cam); }
        IEnumerator Hand(string name, Vector3 at, Vector3 way, float pitch) { yield return Stand(at, way, pitch); yield return Picture(name, Local.View); }
        IEnumerator Stand(Vector3 at, Vector3 way, float pitch) { var yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; _p.Teleport(at + Vector3.up * 0.05f, yaw); yield return null; _p.View.SetAim(yaw, -pitch); yield return new WaitForSeconds(1.2f); }

        IEnumerator Picture(string name, Camera cam)
        {
            Save(name, cam); foreach (var c in _tries) { c.enabled = true; for (var i = 0; i < 12; i++) { if (cam == _cam) Capture.Render(cam, 324, 210, false); yield return null; } Save($"{name}-{c.name}", cam); c.enabled = false; }
            yield return null;
        }
        void Save(string name, Camera cam) { File.WriteAllBytes($"{_t.OutDir}/{name}.png", Capture.Render(cam, W, H, false)); _flat.enabled = true; File.WriteAllBytes($"{_t.OutDir}/{name}.half", Light(cam)); _flat.enabled = false; }

        /// <summary>The picture before the grade. 64 bit colour for the moment: with 32 bits the shadows would show steps as soon as a grade lifts them. Drawn four times, because puddles reflect the picture before and that one is lost when the format changes.</summary>
        static byte[] Light(Camera cam)
        {
            var urp = UniversalRenderPipeline.asset; var depth = urp.hdrColorBufferPrecision; urp.hdrColorBufferPrecision = HDRColorBufferPrecision._64Bits; var rt = Capture.Target(W, H); var old = cam.targetTexture; var on = cam.enabled; var active = RenderTexture.active; cam.targetTexture = rt; for (var i = 0; i < 4; i++) cam.Render(); cam.targetTexture = old; cam.enabled = on; urp.hdrColorBufferPrecision = depth;
            var flat = new RenderTexture(W, H, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); Graphics.Blit(rt, flat); RenderTexture.active = flat; var tex = new Texture2D(W, H, TextureFormat.RGBAHalf, false, true); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = active; var bytes = tex.GetRawTextureData();
            Object.Destroy(tex); rt.Release(); flat.Release(); Object.Destroy(rt); Object.Destroy(flat); return bytes;
        }

        static Volume Laid(string name, float priority) { var v = new GameObject(name).AddComponent<Volume>(); v.isGlobal = true; v.priority = priority; v.enabled = false; return v; }
        static Volume Candidate(string[] words)
        {
            var v = Laid(words[0], 900); foreach (var word in words.Skip(1))
            {
                var dot = word.IndexOf('.'); var type = VolumeManager.instance.baseComponentTypeArray.First(x => x.Name == word[..dot]); var rest = word[(dot + 1)..].Split('='); if (!v.profile.TryGet(type, out VolumeComponent c)) c = v.profile.Add(type);
                var p = (VolumeParameter)type.GetField(rest[0]).GetValue(c); p.overrideState = true; switch (p) { case VolumeParameter<float> f: f.value = N(rest[1]); break; case VolumeParameter<bool> b: b.value = rest[1] == "1"; break; case VolumeParameter<int> n: n.value = int.Parse(rest[1]); break; case VolumeParameter<Color> k: { var q = Numbers(rest[1]); k.value = new Color(q[0], q[1], q[2]); break; } case VolumeParameter<Vector4> k: { var q = Numbers(rest[1]); k.value = new Vector4(q[0], q[1], q[2], q[3]); break; } default: throw new ArgumentException(word); }
            }
            return v;
        }

        /// <summary>Cards to the left at 2 m, turned half to the viewer and half to the light, people at 8 m, then their heads.</summary>
        IEnumerator Table(string name, string where)
        {
            var sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type == LightType.Directional).OrderByDescending(l => l.intensity).First().transform.forward; Vector3 at, way;
            if (where is "sun" or "shade") { var mid = Ordered(MarkerType.Flag).Select(m => m.transform.position).DefaultIfEmpty(Ground(_p.transform.position)).ToArray(); if (!Spot(mid[mid.Length / 2], sun, where == "sun", out at, out way)) { _t.Fail(name + ": no such spot"); yield break; } }
            else { var f = Numbers(where); at = Ground(new(f[0], f[1], f[2])); way = Quaternion.Euler(0, f[3], 0) * Vector3.forward; }
            var far = Physics.Raycast(at + Vector3.up * 1.2f, way, out var h, 9f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? Mathf.Max(3f, h.distance - 1f) : 8f; var side = Vector3.Cross(Vector3.up, way); var made = new List<GameObject>(); var men = new List<SoldierVisual>();
            for (var i = 0; i < 2; i++) { var p = Ground(at + way * far + side * (0.1f + i * 1.1f)); if (_map == 'z') { var u = Object.Instantiate(Resources.Load<UndeadVisual>("Undead_Walker"), p, Quaternion.LookRotation(-way)); u.Randomize(i + 3); made.Add(u.gameObject); } else { var m = Object.Instantiate(Resources.Load<SoldierVisual>("Soldier"), p, Quaternion.LookRotation(-way)); m.SetSkin(i == 0 ? Team.Bravo : Team.Alpha, i); m.SetWeapon(WeaponCatalog.Get("carbine")); men.Add(m); made.Add(m.gameObject); } }
            IEnumerator Pose(int n) { while (n-- > 0) { foreach (var m in men) { m.SetLocomotion(Vector3.zero, true, Stance.Stand, false, false); m.SetAim(-way, 0.4f); } yield return null; } }
            yield return Stand(at, way, 1); var eye = Local.View.transform; var middle = eye.position + eye.forward * 2f - eye.right * 1.05f + eye.up * 0.1f; var toward = (-sun + (eye.position - middle).normalized).normalized; if (Vector3.Dot(toward, eye.forward) > -0.5f) toward = -eye.forward; var spots = new List<(string, Vector3)>(); var quads = new List<GameObject>();
            for (var i = 0; i < Cards.Length; i++) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(q.GetComponent<Collider>()); var up = Vector3.ProjectOnPlane(Vector3.up, toward).normalized; var right = Vector3.Cross(up, -toward); q.transform.SetPositionAndRotation(middle + right * ((i % 4 - 1.5f) * 0.23f) + up * (i < 4 ? 0.115f : -0.115f), Quaternion.LookRotation(-toward, up)); q.transform.localScale = Vector3.one * 0.22f; var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", Cards[i].c.gamma); m.SetFloat("_Smoothness", 0.1f); q.GetComponent<Renderer>().sharedMaterial = m; quads.Add(q); spots.Add((Cards[i].n, q.transform.position)); }
            yield return Pose(50); foreach (var (n, p) in spots) { var s = Local.View.WorldToViewportPoint(p); _marks.Add(FormattableString.Invariant($"{name} {n} {0.5f + (s.x - 0.5f) * Local.View.aspect * H / W:0.0000} {s.y:0.0000}")); } yield return Picture(name, Local.View); foreach (var q in quads) Object.Destroy(q);
            var head = made[0].transform.position + side * 0.55f + Vector3.up * 1.52f; _cam.transform.SetPositionAndRotation(head - way * 2.1f, Quaternion.LookRotation(way)); _cam.fieldOfView = 34; for (var i = 0; i < 24; i++) { Capture.Render(_cam, 324, 210, false); yield return Pose(1); } yield return Picture(name + "_faces", _cam); foreach (var g in made) Object.Destroy(g);
        }

        static Vector3 Ground(Vector3 p) => NavMesh.SamplePosition(p, out var h, 4f, NavMesh.AllAreas) ? h.position : p;
        static bool Hit(Vector3 from, Vector3 way, float far) => Physics.Raycast(from, way, far, 1 << Layers.Default, QueryTriggerInteraction.Ignore);
        /// <summary>A place where the viewer, the cards and the people are all in the sun or all in the shade, with the light from behind the viewer.</summary>
        static bool Spot(Vector3 near, Vector3 sun, bool sunny, out Vector3 at, out Vector3 way)
        {
            var flat = Vector3.ProjectOnPlane(sun, Vector3.up).normalized; for (var r = 0f; r < 45f; r += 1.5f) for (var k = 0; k < 24; k++)
                {
                    at = Ground(near + Quaternion.Euler(0, k * 15f, 0) * Vector3.forward * r); if (Mathf.Abs(at.y - near.y) > 2.5f || (at - near).magnitude > r + 2f || Physics.CheckSphere(at + Vector3.up * 1.4f, 0.6f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) continue;
                    for (var j = 0; j < 16; j++)
                    {
                        way = Quaternion.Euler(0, j * 22.5f, 0) * Vector3.forward; if (Vector3.Dot(way, flat) < 0.6f) continue; Vector3 far = at + way * 8f, p = Ground(far), side = Vector3.Cross(Vector3.up, way); if ((p - far).magnitude > 0.5f || Physics.SphereCast(at + Vector3.up * 1.2f, 0.3f, way, out _, 9f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) continue;
                        var eye = at + Vector3.up * 1.65f; var cards = eye + way * 2f - side * 1.05f; if (Physics.CheckCapsule(eye, cards + side * 0.55f, 0.12f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) || Physics.CheckCapsule(eye, cards - side * 0.6f, 0.12f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) continue;
                        if (new[] { at + Vector3.up * 1.5f, at + way * 2f - side * 1.05f + Vector3.up * 1.7f, p + Vector3.up * 0.4f, p + side * 1.1f + Vector3.up * 0.4f, p + Vector3.up * 1.6f }.All(x => Hit(x, -sun, 300f) != sunny)) return true;
                    }
                }
            at = near; way = Vector3.forward; return false;
        }
        static Vector3 Open(Vector3 at)
        {
            var best = Vector3.forward; var most = 0f; for (var i = 0; i < 16; i++) { var d = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward; var free = Physics.SphereCast(at + Vector3.up * 1.2f, 0.3f, d, out var h, 25f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? h.distance : 25f; if (free > most) { most = free; best = d; } } return best;
        }
    }
}
