using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Kill cams out of real matches, filmed from the death to the next life and measured picture by picture: how far the camera jumps, how fast it turns, how hard it is jerked, how long it lasts, what is in the way, how long the slowest picture took.
    ///   python3 -I Tools/app.py play KillCams .swarm/kc --seconds 120 -- -hsCase 3            one of the ten cases, with a film K03.mp4
    ///   ... -- -hsCase 3 -hsDeaths 8 -hsFilms 0                                               eight deaths, no film: numbers and real times
    ///   ... -- -hsCase 3 -hsSkip 1                                                            somebody who does not want to see it
    /// </summary>
    public class KillCams : Scenario
    {
        static readonly (string map, string gun, string how)[] Cases =
        {
            ("MP_Drydock", "carbine", ""), ("MP_Outpost", "longbow", ""), ("MP_Highline", "smg9", ""), ("MP_Drydock", "spx", ""), ("MP_Outpost", "ak", "knife"),
            ("MP_Highline", "ak", "grenade"), ("MP_Drydock", "ak", "late grenade"), ("MP_Outpost", "lmg", "trade"), ("MP_Highline", "warden", "still"), ("MP_Drydock", "", "")
        };
        static int Case => Mathf.Clamp(int.Parse(ScenarioRunner.Arg("-hsCase", "1")), 1, Cases.Length) - 1;
        public override MatchConfig Config => new() { mode = GameMode.TeamDeathmatch, scene = Cases[Case].map, friendlyBots = 5, enemyBots = 6, difficulty = BotDifficulty.Hardened, scoreLimit = 0, timeLimit = 0, seed = 11 + Case };

        /// <summary>One picture of a kill cam.</summary>
        struct Seen { public float Time, Real, Yaw, Pitch, Fov; public Vector3 At; public bool Shot, Blocked, Inside; }
        ScenarioRunner _t; PlayerActor _me; Replay _replay; KillInfo _kill; bool _died; readonly List<float> _jumps = new(), _jerks = new(), _hitches = new(), _shakes = new(), _lengths = new();

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; var (map, gun, how) = Cases[Case]; yield return t.Until(() => MultiplayerMatch.Current, 20f, "a match"); var m = MultiplayerMatch.Current; if (gun != "") foreach (var a in m.Everyone) if (a.Team != m.LocalTeam && m.ClassOf(a) is { } kit) { kit.primary = gun; kit.primaryGear = new GunSetup(); kit.lethal = LethalType.Frag; }
            yield return new WaitForSeconds(0.4f); m.RequestSpawn(new Loadout()); yield return t.Until(() => m.Phase == MatchPhase.Playing && Local.Player != null, 20f, "play"); _me = (PlayerActor)Local.Player; _replay = m.GetComponent<Replay>(); var hands = new AutoHands(); _me.Source = hands; hands.Forget(); hands.Walk = how is "" or "trade";
            void Heard(KillInfo k) { if (k.Victim == _me) { _kill = k; _died = true; } } GameEvents.ActorKilled += Heard; var films = ScenarioRunner.Arg("-hsFilms", "1") == "1"; var skip = ScenarioRunner.Arg("-hsSkip", "0") == "1"; var deaths = int.Parse(ScenarioRunner.Arg("-hsDeaths", "1"));
            for (var n = 0; n < deaths; n++)
            {
                _died = false; hands.Forget(); if (how == "knife") yield return Knife(); else if (how.Contains("grenade")) yield return Grenade(how == "late grenade"); for (var end = Time.time + 300f; !_died && Time.time < end;) yield return null; if (!_died) { t.Fail("nobody killed the player in 300 s"); break; }
                if (how == "trade") StartCoroutine(Trade()); FilmClip film = null; if (films) film = t.Film($"K{Case + 1:00}" + (n > 0 ? (char)('a' + n) : ""), $"{map} {gun} {how}", hud: true); yield return Watch(n, skip); film?.Cut(); if (!m || m.Phase != MatchPhase.Playing) break;
            }
            GameEvents.ActorKilled -= Heard; if (_lengths.Count == 0) yield break; string Most(List<float> l) => l.Count == 0 ? "-" : $"{l.Max():0.00}";
            t.Log($"SUM case {Case + 1} {map} {gun} {how}: {_lengths.Count} kill cams, {_lengths.Average():0.0} s long, largest jump {Most(_jumps)} m, largest jerk {Most(_jerks)} degrees, trembling {_shakes.Average():0.00} a second, slowest picture {Most(_hitches)} ms");
            // A man who sprints covers 0.13 m from one picture to the next, one who drops 0.2. Above two and a half degrees the change of turn from picture to picture is seen as a jerk; the old kill cams had 5, and 142 when the killer fell.
            t.Expect(_jumps.Max() < 0.3f, "the camera never jumps"); t.Expect(_jerks.Max() < 2.5f, "and turns like a hand");
        }
        static MonoBehaviour Host => MultiplayerMatch.Current; static void StartCoroutine(IEnumerator e) => Host.StartCoroutine(e);

        IEnumerator Trade() { yield return new WaitForSeconds(0.15f); var k = _kill.Killer; if (k && k.IsAlive) { k.Invulnerable = false; k.ApplyDamage(new DamageInfo { Amount = 1e5f, Type = DamageType.Bullet, Attacker = _kill.Killer is BotActor ? MultiplayerMatch.Current.Everyone.First(a => a is BotActor && a.Team == _me.Team) : null, Weapon = WeaponCatalog.Get("carbine"), Point = k.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back, Zone = HitZone.Chest }); } }
        BotActor Foe(float near, float far, bool sees) => BotWorld.Instance.Bots.Where(b => b.IsAlive && b.IsHostileTo(_me)).Where(b => { var d = Vector3.Distance(b.transform.position, _me.transform.position); return d >= near && d <= far && (!sees || !Physics.Linecast(b.EyePosition, _me.EyePosition, Layers.SightMask)); }).OrderBy(b => Vector3.Distance(b.transform.position, _me.transform.position)).FirstOrDefault();
        IEnumerator Knife()
        {
            yield return new WaitForSeconds(2f); _me.Invulnerable = true; var foe = Foe(0, 999, false); if (!foe) yield break; foreach (var b in BotWorld.Instance.Bots) if (b.IsHostileTo(_me)) b.Frozen = true; var back = -Vector3.ProjectOnPlane(_me.AimDirection, Vector3.up).normalized;
            if (NavMesh.SamplePosition(_me.transform.position + back * 1.7f, out var h, 1.5f, NavMesh.AllAreas)) foe.Motor.Place(h.position); var to = _me.transform.position - foe.transform.position; foe.Aim.Reset(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); yield return new WaitForSeconds(5f); foreach (var b in BotWorld.Instance.Bots) b.Frozen = false; _me.Invulnerable = false; _me.ResetHealth(40f); foe.Gun.Melee(Time.time);
        }
        IEnumerator Grenade(bool late)
        {
            for (var tries = 0; tries < 12 && !_died; tries++)
            {
                BotActor foe = null; _me.Invulnerable = true; for (var end = Time.time + 30f; !foe && Time.time < end;) { yield return null; foe = Foe(8f, 24f, true); if (foe && Time.time < 14f) foe = null; } if (!foe) continue;
                foe.Gun.Lethals = 2; foe.Gun.Lethal = LethalType.Frag; for (var end = Time.time + 1f; !foe.Gun.Throw(true, _me.transform.position, false) && Time.time < end;) yield return null; if (late) { yield return new WaitForSeconds(0.9f); if (_died) break; _me.ResetHealth(20f); if (foe.IsAlive) { foe.Invulnerable = false; foe.ApplyDamage(new DamageInfo { Amount = 1e5f, Type = DamageType.Bullet, Attacker = _me, Weapon = WeaponCatalog.Get("carbine"), Point = foe.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back, Zone = HitZone.Chest }); } }
                // Only the grenade may do it.
                for (var end = Time.time + 6f; Time.time < end && !_died;) { yield return null; if (_died) break; var near = GameObject.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Any(r => r.gameObject.activeInHierarchy && !r.isKinematic && r.GetComponent<SoldierVisual>() == null && r.GetComponentInParent<SoldierVisual>() == null && Vector3.Distance(r.position, _me.transform.position) < 3.5f); _me.ResetHealth(20f); _me.Invulnerable = !near; }
            }
            _me.Invulnerable = false;
        }

        /// <summary>From the death to the next life.</summary>
        IEnumerator Watch(int n, bool skip)
        {
            var died = Time.time; var seen = new List<Seen>(); var clock = System.Diagnostics.Stopwatch.StartNew(); var began = -1f; var slowest = 0f; var after = 0f; var hands = _me.Source; var pressed = -1f; var own = new ScriptedInput();
            var shots = 0; void Fired(ShotEvent e) { } GameEvents.ShotFired += Fired;
            for (var end = Time.time + 14f; !_me.IsAlive && Time.time < end;)
            {
                yield return null; var ms = (float)clock.Elapsed.TotalMilliseconds; clock.Restart(); if (_replay.Playing != began >= 0f && began < 0f) { began = Time.time; slowest = ms; }
                if (began >= 0f && Time.time - began < 0.25f) slowest = Mathf.Max(slowest, ms); if (!_replay.Playing) { if (seen.Count > 0 && after == 0f) after = Time.time; continue; }
                if (skip && pressed < 0f && Time.time - began > 0.5f) { pressed = Time.time; _me.Source = own; own.Fire = true; }
                var c = Local.View.transform; var e = c.eulerAngles; seen.Add(new Seen { Time = Time.time, Real = ms, At = c.position, Yaw = e.y, Pitch = -Mathf.DeltaAngle(0, e.x), Fov = Local.View.fieldOfView, Inside = Physics.CheckSphere(c.position, 0.03f, Layers.SightMask, QueryTriggerInteraction.Ignore) });
            }
            GameEvents.ShotFired -= Fired; own.Rest(); _me.Source = hands; if (seen.Count < 3) { _t.Fail($"death {n + 1}: no kill cam, by {(_kill.Killer ? _kill.Killer.DisplayName : "nobody")}, {_kill.Final.Type}"); yield break; }
            var csv = new StringBuilder("t,x,y,z,yaw,pitch,fov,ms\n"); foreach (var s in seen) csv.Append($"{s.Time - died:0.000},{s.At.x:0.0000},{s.At.y:0.0000},{s.At.z:0.0000},{s.Yaw:0.000},{s.Pitch:0.000},{s.Fov:0.00},{s.Real:0.0}\n"); File.WriteAllText(Path.Combine(_t.OutDir, $"K{Case + 1:00}_{n + 1}.csv"), csv.ToString());
            float jump = 0, jerk = 0, turn = 0, jumpAt = 0, jerkAt = 0; var shakes = 0; Vector2 last = default; var lastStep = Vector3.zero;
            for (var i = 1; i < seen.Count; i++)
            {
                var a = seen[i - 1]; var b = seen[i]; var dt = Mathf.Max(1e-4f, b.Time - a.Time) * 60f; var step = (b.At - a.At) / dt; var w = new Vector2(Mathf.DeltaAngle(a.Yaw, b.Yaw) * Mathf.Cos(b.Pitch * Mathf.Deg2Rad), b.Pitch - a.Pitch) / dt; if (step.magnitude > jump) { jump = step.magnitude; jumpAt = b.Time - died; } turn = Mathf.Max(turn, w.magnitude);
                if (i > 1) { if ((w - last).magnitude > jerk) { jerk = (w - last).magnitude; jerkAt = b.Time - died; } if (Vector2.Dot(w, last) < 0f && Mathf.Min(w.magnitude, last.magnitude) > 0.03f) shakes++; } last = w; lastStep = step;
            }
            var length = seen[^1].Time - seen[0].Time; _jumps.Add(jump); _jerks.Add(jerk); _hitches.Add(slowest); _lengths.Add(length); _shakes.Add(shakes / Mathf.Max(0.1f, length)); var inside = seen.Count(s => s.Inside);
            _t.Log($"KILLCAM {n + 1}: {_kill.Killer.DisplayName}, {(_kill.Final.Weapon ? _kill.Final.Weapon.id : _kill.Final.Type.ToString())}, {_kill.Final.Distance:0} m; begins {began - died:0.00} s after the death, lasts {length:0.00} s, alive again after {Time.time - died:0.00} s; jump {jump:0.000} m at {jumpAt:0.00}, turn {turn:0.00} and jerk {jerk:0.00} degrees a picture at {jerkAt:0.00}, {shakes} trembles, {inside} pictures inside something; slowest picture at the start {slowest:0} ms" + (pressed > 0 ? $"; pressed at {pressed - died:0.00}, alive {Time.time - pressed:0.00} s later" : ""));
        }
    }
}
