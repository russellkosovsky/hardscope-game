using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// The melee key, measured and in pictures. First how often a blow finds whoever stands in the middle of the picture (near and far, high and low, walking past, running away, from a sprint, a slide, a jump), that it never goes through a wall,
    /// and how long the gun is away. Then strips of every second picture. -hsStrips 0: numbers only. -hsCases "far;slide": only these strips. -hsRate 0: strips only.
    /// </summary>
    public class KnifeLab : Scenario
    {
        public override string Scene => "MP_Outpost";
        static readonly Vector3 Home = new(-9.9f, 0.33f, 6.7f), Sky = new(0, 200, 0);
        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h;
        static WaitForSeconds W(float s) => new(s);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; var auto = GameSettings.Data.autoSprint; GameSettings.Data.autoSprint = false; var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.layer = Layers.Default; floor.transform.localScale = new Vector3(60, 1, 60); floor.transform.position = Sky + Vector3.down * 0.5f; floor.GetComponent<Renderer>().enabled = false;
            _p = ScriptedInput.Enter(out _h, Home, 0); _p.Invulnerable = true; yield return W(0.5f);
            if (ScenarioRunner.Arg("-hsRate", "1") != "0") yield return Numbers();
            if (ScenarioRunner.Arg("-hsStrips", "1") != "0") yield return Strips();
            GameSettings.Data.autoSprint = auto;
        }

        IEnumerator Take(Vector3 at, string gun, float yaw = 0f, float pitch = 0f)
        {
            _h.Rest(); _p.Spawn(at, yaw, new Loadout { primary = gun, secondary = gun == "p9" ? "carbine" : "p9", lethal = LethalType.Frag, tactical = TacticalType.None }); _p.View.SetAim(yaw, pitch); yield return W((_p.CurrentWeapon ? _p.CurrentWeapon.drawTime : 0.5f) + 0.5f);
        }
        IEnumerator Ready() { _h.Rest(); for (var i = 0; i < 120 && _p.Weapons.State != PlayerWeapons.Hand.Ready; i++) yield return null; yield return null; }

        // ------------------------------------------------------------ numbers
        IEnumerator Numbers()
        {
            yield return Take(Sky, "carbine"); ScriptedInput.Blind(_p); yield return Rate(); yield return Walls();
            foreach (var gun in new[] { "carbine", "longbow", "lmg", "p9", "knife" })
            {
                yield return Take(Sky, gun); var shot = -1f; void Fired(ShotEvent e) { if (e.Shooter == _p && shot < 0f) shot = Time.time; } GameEvents.ShotFired += Fired; var t0 = Time.time; _h.Melee = true; yield return null; yield return null; _h.Melee = false;
                for (var i = 0; i < 120 && _p.Weapons.State == PlayerWeapons.Hand.Melee; i++) yield return null; var free = Time.time - t0; for (var i = 0; i < 90 && shot < 0f && gun != "knife"; i++) { _h.Fire = i % 4 < 2; yield return null; } _h.Fire = false; GameEvents.ShotFired -= Fired;
                _t.Log($"{gun}: hands free again after {free:0.00} s, next shot {(shot < 0f ? "-" : $"{shot - t0:0.00} s")}");
            }
        }

        /// <summary>Every blow at somebody who covers the crosshair and is no further than a lunge must arrive.</summary>
        IEnumerator Rate()
        {
            var all = 0; var good = 0; var stop = new List<float>();
            foreach (var way in new[] { "standing", "low", "jumping", "crossing", "leaving", "sprint", "slide", "crouched", "up", "down" })
            {
                var n = 0; var hit = 0; var missed = new List<string>(); var into = 99f; var late = 0f; var slowest = 99f;
                for (var far = 0.7f; far <= 3.01f; far += 0.23f) for (var side = -0.24f; side <= 0.25f; side += 0.12f)
                {
                    yield return Ready(); _p.Teleport(Sky, 0f); _p.View.SetAim(0f, way switch { "up" => 14f, "down" => -22f, "low" => -Mathf.Atan2(0.85f, far) * Mathf.Rad2Deg, _ => -3f }); yield return W(0.12f);
                    var runs = way is "sprint" or "slide"; if (runs) { _h.Move = Vector2.up; _h.Sprint = true; yield return W(0.4f); if (way == "slide") { _h.Crouch = true; yield return W(0.12f); } } if (way == "crouched") { _h.Crouch = true; yield return W(0.05f); _h.Crouch = false; yield return W(0.35f); } if (way == "jumping") { _h.Jump = true; yield return W(0.15f); }
                    var foe = Dummy.Place(Flat(_p.transform.position) + new Vector3(side, 0, far), 1000f); if (way == "low") foe.transform.localScale = new Vector3(1, 0.6f, 1); var speed = way == "crossing" ? Vector3.right * (side > 0 ? -3.5f : 3.5f) : way == "leaving" ? Vector3.forward * 3f : Vector3.zero; Physics.SyncTransforms();
                    var health = foe.Health; var t0 = Time.time; _h.Melee = true; var when = -1f; for (var i = 0; i < 40; i++) { yield return null; if (i == 1) _h.Melee = false; if (i > 14) { _h.Sprint = false; _h.Move = Vector2.zero; } foe.transform.position += speed * Time.deltaTime; if (when < 0f && foe.Health < health) when = Time.time - t0; if (when < 0f || Time.time - t0 < when + 0.1f) into = Mathf.Min(into, Curve.Flat(foe.transform.position - _p.transform.position).magnitude); if (runs && Time.time - t0 is > 0.1f and < 0.3f) slowest = Mathf.Min(slowest, _p.Motor.Speed); }
                    n++; if (when >= 0f) { hit++; late = Mathf.Max(late, when); } else missed.Add($"{far:0.00}/{side:0.00}"); Object.Destroy(foe.gameObject);
                }
                all += n; good += hit; _t.Log($"{way,-9} {hit,3} of {n}, latest {late:0.000} s, closest {into:0.00} m{(slowest < 90f ? $", slowest {slowest:0.0} m/s" : "")}{(missed.Count > 0 ? "  missed far/side: " + string.Join(" ", missed.Take(14)) : "")}");
            }
            _t.Expect(good == all, $"a blow finds who is in the middle and within a lunge ({good} of {all})");
        }
        static Vector3 Flat(Vector3 v) => new(v.x, Sky.y, v.z);

        /// <summary>Nobody is hurt behind a wall, round a corner, or at more than arm's length once the lunge is over.</summary>
        IEnumerator Walls()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = Layers.Default; wall.transform.localScale = new Vector3(4, 4, 0.1f); var n = 0; var through = 0;
            for (var d = 0.5f; d < 1.6f; d += 0.15f) for (var edge = -2f; edge <= 0.01f; edge += 0.4f)
            {
                yield return Ready(); _p.Teleport(Sky, 0f); _p.View.SetAim(0f, -3f); wall.transform.position = Sky + new Vector3(edge, 2, d); Physics.SyncTransforms(); yield return W(0.1f); var foe = Dummy.Place(Sky + new Vector3(Mathf.Min(0f, edge + 1.55f), 0, d + 0.45f), 1000f); yield return Blow(); n++; if (foe.Health < 1000f) through++; Object.Destroy(foe.gameObject);
            }
            Object.Destroy(wall); _t.Expect(through == 0, $"no blow goes through a wall ({through} of {n})"); var beyond = 0; n = 0;
            for (var d = 3.6f; d < 5f; d += 0.2f) { yield return Ready(); _p.Teleport(Sky, 0f); _p.View.SetAim(0f, -3f); yield return W(0.1f); var foe = Dummy.Place(Sky + new Vector3(0, 0, d), 1000f); yield return Blow(); n++; if (foe.Health < 1000f) beyond++; Object.Destroy(foe.gameObject); }
            _t.Expect(beyond == 0, $"nor reaches further than a lunge ({beyond} of {n})");
        }
        IEnumerator Blow() { _h.Melee = true; yield return null; yield return null; _h.Melee = false; yield return W(0.35f); }

        // ------------------------------------------------------------ pictures
        IEnumerator Strips()
        {
            var cases = new (string name, string gun, float far, float side, string how)[]
            {
                ("air", "carbine", 0, 0, ""), ("near", "carbine", 1, 0, ""), ("mid", "carbine", 2, 0, ""), ("far", "carbine", 3, 0, ""), ("past", "ak", 1.9f, -0.9f, "cross"), ("sprint", "smg9", 6f, 0, "sprint"), ("slide", "carbine", 7f, 0, "slide"), ("jump", "carbine", 2.4f, 0, "jump"), ("wall", "ak", 0, 0, "wall"),
                ("sniper", "longbow", 1.6f, 0, ""), ("lmg", "lmg", 1.6f, 0, ""), ("shotgun", "spx", 1.6f, 0, ""), ("pistol", "p9", 1.6f, 0, ""), ("knife", "knife", 1.6f, 0, ""), ("knife2", "knife", 1.6f, 0, "twice"), ("ads", "carbine", 1.6f, 0, "ads"), ("tough", "carbine", 1.6f, 0, "tough")
            };
            var pick = ScenarioRunner.Arg("-hsCases", "").Split(';').Where(x => x.Length > 0).ToArray(); var every = int.Parse(ScenarioRunner.Arg("-hsEvery", "2"));
            foreach (var c in cases)
            {
                if (pick.Length > 0 && !pick.Contains(c.name)) continue; yield return Take(Home, c.gun); _p.View.World.enabled = true; HudState.Visible = true; var ahead = Vector3.forward; GameObject wall = null; Dummy foe = null;
                if (c.how == "wall") { wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = Layers.Default; wall.transform.localScale = new Vector3(4, 4, 0.3f); wall.transform.position = Home + new Vector3(0, 1.5f, 1.35f); }
                if (c.far > 0) { foe = Dummy.Soldier(Home + new Vector3(c.side, 0, c.far), 180, 1, "ak"); if (c.how == "tough") foe.ResetHealth(1000f); yield return W(0.4f); }
                if (c.how == "ads") { _h.Ads = true; yield return W(0.4f); } if (c.how is "sprint" or "slide") { _h.Move = Vector2.up; _h.Sprint = true; while (c.far - _p.transform.position.z + Home.z > (c.how == "slide" ? 4.4f : 2.6f)) yield return null; if (c.how == "slide") { _h.Crouch = true; while (c.far - _p.transform.position.z + Home.z > 2.6f) yield return null; } }
                if (c.how == "jump") { _h.Jump = true; yield return W(0.16f); } if (c.how == "twice") { _h.Melee = true; yield return null; yield return null; _h.Melee = false; yield return Ready(); }
                var health = foe ? foe.Health : 0f; var when = -1f; var t0 = Time.time; var from = _p.transform.position; var shot = 0; var log = "";
                for (var i = 0; i < 38; i++)
                {
                    _h.Melee = i is 1 or 2; if (foe && foe.IsAlive && c.how == "cross") foe.transform.position += Vector3.right * (3f * Time.deltaTime); yield return null; if (i == 1) t0 = Time.time - Time.deltaTime;
                    if (foe && when < 0f && foe.Health < health) when = Time.time - t0; if (i % every == 0) _t.Shot($"{c.name}_{shot++:00}", null, 640, 400);
                    if (i % 4 == 0) log += $" {(foe ? Curve.Flat(foe.transform.position - _p.transform.position).magnitude : 0f):0.00}";
                }
                _t.Log($"strip {c.name}: blow lands at {when:0.000} s, moved {Curve.Flat(_p.transform.position - from).magnitude:0.00} m, gap every 4th picture{log}, state {_p.Weapons.State}"); _h.Rest(); if (foe) Object.Destroy(foe.gameObject); if (wall) Object.Destroy(wall); yield return W(0.3f);
            }
        }
    }
}
