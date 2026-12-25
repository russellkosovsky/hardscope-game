using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// The muzzle flash through the player's own eyes: every class of gun on three maps, in the sun, under a roof and at night, the frame of the shot and the two after it, then a body at arm's length and a wall at the shoulder.
    /// Also measures what the light of the flash does to them: it may warm a gun, a body or a wall, never bleach it. Pictures are named map_place_gun_frame; r is the frame before the shot.
    /// -hsMaps d, o or z for one map, -hsGuns for some guns, -hsPictures 0 for the numbers only.
    /// </summary>
    public class FlashCheck : Scenario
    {
        const int Wide = 1152, High = 745;
        static readonly string[] Guns = ScenarioRunner.Arg("-hsGuns", "p9,smg45,carbine,ak,lmg,longbow,spx").Split(','); static readonly bool Pictures = ScenarioRunner.Arg("-hsPictures", "1") != "0";
        static MatchConfig Mp(string scene) => new() { mode = GameMode.TeamDeathmatch, scene = scene, friendlyBots = 1, enemyBots = 1, difficulty = BotDifficulty.Regular, scoreLimit = 900, timeLimit = 3600 };
        public override MatchConfig Config => ScenarioRunner.Arg("-hsMaps", "doz")[0] switch { 'o' => Mp("MP_Outpost"), 'z' => Night(), _ => Mp("MP_Drydock") };
        static MatchConfig Night() { ZombiesMode.HeroFactory = null; return new MatchConfig { mode = GameMode.Zombies, scene = "ZM_Blackridge" }; }
        static WaitForSeconds W(float s) => new(s);
        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h; GameObject _fx; string _tag;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _fx = GameObject.Find("Vfx"); var maps = ScenarioRunner.Arg("-hsMaps", "doz");
            for (var i = 0; i < maps.Length; i++)
            {
                if (i > 0) yield return Load(() => GameSession.Start(maps[i] == 'z' ? Night() : Mp(maps[i] == 'o' ? "MP_Outpost" : "MP_Drydock")));
                if (maps[i] == 'z') yield return Blackridge(); else yield return Daylight(maps[i] == 'o' ? "out" : "dry");
            }
        }
        static IEnumerator Load(Action go) { var there = false; void On(Scene s, LoadSceneMode m) => there = true; SceneManager.sceneLoaded += On; go(); while (!there) yield return null; SceneManager.sceneLoaded -= On; yield return null; yield return null; }

        IEnumerator Daylight(string tag)
        {
            _tag = tag; yield return _t.Until(() => MultiplayerMatch.Current, 15f, tag + " exists"); yield return W(0.4f); Match.Current.RequestSpawn(new Loadout { primary = "carbine", secondary = "p9" });
            yield return _t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 20f, tag + " plays"); Take(); var bots = BotWorld.Instance.Bots; foreach (var b in bots) b.Frozen = b.Invulnerable = true; GameEvents.Announce("");
            var mid = MapMarker.Find(MarkerType.Flag)[1].transform.position; foreach (var sun in new[] { true, false })
            {
                if (!Spot(mid, sun, out var at)) { _t.Fail($"{tag}: no {(sun ? "sunny" : "roofed")} spot"); continue; }
                foreach (var b in bots) b.Motor.Place(at + Vector3.down * 40f); yield return At(at, Open(at)); var place = sun ? "sun" : "roof"; yield return Shots(place);
                var foe = bots.First(b => b.Team == Team.Bravo); foe.Motor.Place(Ground(at + Open(at) * 1.25f)); yield return null; Physics.SyncTransforms(); yield return W(0.5f); Look(foe.BodyCenter + Vector3.up * 0.2f);
                yield return Near(place + "_body", foe.Body.transform); foe.Motor.Place(at + Vector3.down * 40f);
                foe.Motor.Place(Ground(at + Open(at) * 3f)); yield return At(at, Open(at)); Look(foe.BodyCenter); yield return Theirs($"{tag}_{place}_theirs", foe); foe.Motor.Place(at + Vector3.down * 40f);
                if (Wall(at, out var beside, out var along)) { yield return At(beside, along); yield return Near(place + "_wall", null); }
            }
            if (tag == "dry") yield return Garbage();
        }

        IEnumerator Blackridge()
        {
            _tag = "zm"; yield return _t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && Local.Player != null, 25f, "zombies play"); Take(); var m = ZombiesMode.Current; void Quiet() { m.Undead.ClearAll(); m.Undead.Pending = 0; } Quiet();
            var start = Ground(_p.transform.position); yield return At(start, Open(start)); yield return Shots("ward"); yield return Undead(m, "ward_body"); Quiet(); if (Wall(start, out var beside, out var along)) { yield return At(beside, along); yield return Near("ward_wall", null); }
            foreach (var g in m.Gates.ToList()) g.Open(_p.transform.position); m.TurnPowerOn(); yield return W(3f); Quiet();
            foreach (var (type, place) in new[] { (MarkerType.ZmRiser, "yard"), (MarkerType.ZmForge, "lamps") }) { var s = MapMarker.Find(type)[0].transform; Quiet(); var at = Ground(s.position + s.forward * 2.5f); yield return At(at, Open(at)); Quiet(); yield return Shots(place); }
        }
        IEnumerator Undead(ZombiesMode m, string name)
        {
            var z = m.Undead.Spawn(UndeadKind.Walker, 1e6f, UndeadGait.Sprint); if (!z) { _t.Fail("no undead"); yield break; } z.Invulnerable = true; var end = Time.time + 40f; while (Time.time < end && (z.transform.position - _p.transform.position).magnitude > 1.5f) { m.Undead.Pending = 0; yield return null; }
            Look(z.BodyCenter + Vector3.up * 0.3f); yield return Near(name, z.transform, () => Look(z.BodyCenter + Vector3.up * 0.3f));
        }

        void Take() { _p = (PlayerActor)Local.Actor; _p.Invulnerable = true; _p.Source = _h = new ScriptedInput(); }
        IEnumerator At(Vector3 at, Vector3 way) { _p.Teleport(at + Vector3.up * 0.05f, 0); yield return null; Look(_p.EyePosition + way * 10f + Vector3.down * 0.4f); yield return W(1f); }
        void Look(Vector3 at) { var to = at - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg); }

        IEnumerator Shots(string place) { foreach (var id in Guns) { yield return Hold(id); yield return Fire($"{_tag}_{place}_{id}", null, null); } foreach (var id in new[] { "ak", "spx" }) { yield return Hold(id); _h.Ads = true; yield return W(0.8f); yield return Fire($"{_tag}_{place}_{id}ads", null, null); _h.Ads = false; } }
        IEnumerator Near(string place, Transform body, Action aim = null) { foreach (var id in new[] { "carbine", "spx" }) { yield return Hold(id, aim); yield return Fire($"{_tag}_{place}_{id}", body, aim); } }
        IEnumerator Hold(string id, Action aim = null) { var w = WeaponCatalog.Get(id); _p.GiveWeapon(w); for (var end = Time.time + w.drawTime + 1.1f; Time.time < end;) { aim?.Invoke(); yield return null; } }

        /// <summary>Somebody else's gun goes off.</summary>
        IEnumerator Theirs(string name, BotActor who) { Services.Vfx.MuzzleFlash(who.Body.Muzzle, who.CurrentWeapon, false); for (var i = 0; i < 3; i++) { var n = name + "_" + i; _t.AtFrameEnd(() => Picture(n)); yield return null; } yield return W(0.5f); }
        /// <summary>One shot. The coroutine wakes after the frame's logic, so the pictures are taken when that frame is complete.</summary>
        IEnumerator Fire(string name, Transform body, Action aim)
        {
            var had = _p.Weapons.Current.Mag; _t.AtFrameEnd(() => Picture(name + "_r")); yield return null; aim?.Invoke(); _h.Fire = true; yield return null; _h.Fire = false; if (_p.Weapons.Current.Mag != had - 1) _t.Fail(name + " did not fire at once");
            _t.AtFrameEnd(() => Measure(name + "_0", body)); yield return null; _t.AtFrameEnd(() => Measure(name + "_1", body)); yield return null; _t.AtFrameEnd(() => Picture(name + "_2")); yield return null;
            for (var i = 0; i < 7; i++) yield return null; _t.AtFrameEnd(() => Picture(name + "_9")); yield return W(0.5f);
        }

        // ---- pictures and numbers
        Color32[] Picture(string name) { var keep = name != null && (Pictures || name.Contains("_theirs")); if (name != null && !keep && !name.EndsWith("_0") && !name.EndsWith("_1")) return null; var png = Capture.Render(_p.View.World, Wide, High, false); if (keep) File.WriteAllBytes(Path.Combine(_t.OutDir, name + ".png"), png); var x = new Texture2D(2, 2); x.LoadImage(png); var c = x.GetPixels32(); Object.DestroyImmediate(x); return c; }
        void Effects(bool sprites, bool lights) { foreach (var r in _fx.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !sprites; foreach (var l in _fx.GetComponentsInChildren<Light>(true)) l.gameObject.SetActive(lights); }
        /// <summary>The same frame with the light but not the flash itself, with neither, and without the thing looked at: the last two tell which pixels belong to it.</summary>
        void Measure(string name, Transform body)
        {
            var things = body ? body.GetComponentsInChildren<Renderer>() : null; var full = Picture(name); Effects(false, true); var lit = Picture(null); Effects(false, false); var plain = Picture(null);
            int flame = 0, core = 0; for (var i = 0; i < full.Length; i++) if (Luma(full[i]) > Luma(lit[i]) + 12f || !Same(full[i], lit[i])) { flame++; if (full[i].r > 240 && full[i].g > 235 && full[i].b > 215) core++; } _t.Log($"{name} flash: {flame} pixels, {core} of them white-hot");
            _p.GunView.SetHidden(true); var bare = Picture(null); Judge(name + " gun", lit, plain, bare); _p.GunView.SetHidden(false);
            if (things != null) { foreach (var r in things) r.forceRenderingOff = true; var gone = Picture(null); foreach (var r in things) r.forceRenderingOff = false; Judge(name + " body", lit, plain, gone); } else Judge(name + " room", lit, plain, null, bare);
            Effects(true, true);
        }
        static float Luma(Color32 c) => 0.213f * c.r + 0.715f * c.g + 0.072f * c.b;
        static bool Same(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 30;
        /// <summary>burnt = share of its pixels that the light turns almost white and that were not before.</summary>
        void Judge(string what, Color32[] lit, Color32[] plain, Color32[] without, Color32[] behind = null)
        {
            int n = 0, burnt = 0; float a = 0, b = 0; for (var i = 0; i < lit.Length; i++) { if (without != null ? Same(plain[i], without[i]) : !Same(plain[i], behind[i])) continue; n++; var x = Luma(lit[i]); var y = Luma(plain[i]); a += x; b += y; if (x > 205f && y < 165f) burnt++; }
            if (n < 2000) { _t.Log($"{what}: only {n} pixels"); return; } _t.Expect(burnt <= n * 0.02f, $"{what}: {b / n:0} -> {a / n:0} of 255, burnt {100f * burnt / n:0.0} %, {n} pixels");
        }

        /// <summary>Two runs of frames that draw the view, the second with a flash in every frame: it may not make more garbage.</summary>
        IEnumerator Garbage()
        {
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); var typical = new long[2]; var sizes = new List<long>(64); var rt = Capture.Target(320, 200); var cam = _p.View.World; var w = WeaponCatalog.Get("carbine"); yield return Hold("carbine");
            for (var k = 0; k < 2; k++)
            {
                sizes.Clear(); for (var i = 0; i < 70; i++) { if (k == 1) Services.Vfx.MuzzleFlash(_p.GunView.Rig.muzzle, w, true); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; yield return null; if (i >= 10) sizes.Add(gc.LastValue); } sizes.Sort(); typical[k] = sizes[sizes.Count / 2];
            }
            rt.Release(); _t.Expect(typical[1] <= typical[0], $"a flash makes no garbage: {typical[0]} bytes in a typical frame without, {typical[1]} with one");
        }

        // ---- places
        static Vector3 Ground(Vector3 p) => NavMesh.SamplePosition(p, out var h, 6f, NavMesh.AllAreas) ? h.position : p;
        static bool Hit(Vector3 from, Vector3 way, float far, out RaycastHit h) => Physics.Raycast(from, way, out h, far, 1 << Layers.Default, QueryTriggerInteraction.Ignore);
        /// <summary>The nearest place to a point where the player stands in the sun, or under a roof out of it.</summary>
        static bool Spot(Vector3 near, bool sunny, out Vector3 at)
        {
            var sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type == LightType.Directional).OrderByDescending(l => l.intensity).First().transform.forward;
            for (var r = 0f; r < 40f; r += 1.5f) for (var k = 0; k < 24; k++)
                {
                    at = Ground(near + Quaternion.Euler(0, k * 15f, 0) * Vector3.forward * r); if (Mathf.Abs(at.y - near.y) > 2.5f || (at - near).magnitude > r + 2f) continue; var head = at + Vector3.up * 1.5f; var lit = !Hit(head, -sun, 300f, out _); var roof = Hit(head, Vector3.up, 9f, out _); if (Physics.CheckSphere(head, 0.6f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) continue;
                    if (sunny ? lit : roof && !lit && !Hit(head, Open(at), 7f, out _)) return true;
                }
            at = near; return false;
        }
        /// <summary>Direction with the most free room.</summary>
        static Vector3 Open(Vector3 at)
        {
            var best = Vector3.forward; var most = 0f; for (var i = 0; i < 16; i++) { var d = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward; var free = Physics.SphereCast(at + Vector3.up * 1.2f, 0.3f, d, out var h, 25f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? h.distance : 25f; if (free > most) { most = free; best = d; } } return best;
        }
        /// <summary>Half a metre from the nearest wall, looking along it.</summary>
        static bool Wall(Vector3 from, out Vector3 at, out Vector3 along)
        {
            RaycastHit near = default; near.distance = 99f; for (var i = 0; i < 24; i++) if (Hit(from + Vector3.up * 1.4f, Quaternion.Euler(0, i * 15f, 0) * Vector3.forward, 20f, out var h) && h.distance < near.distance && Mathf.Abs(h.normal.y) < 0.1f) near = h;
            along = Vector3.Cross(Vector3.up, near.normal).normalized; at = near.point + near.normal * 0.5f - along * 0.5f; at.y = from.y; at = Ground(at); return near.distance < 99f;
        }
    }
}
