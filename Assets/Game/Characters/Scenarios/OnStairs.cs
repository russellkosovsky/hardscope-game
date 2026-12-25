using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Feet on the stairs of the maps, soldiers and the dead, filmed from the side, from below and from the front, and measured picture by picture against the steps one sees: a foot in a step, a foot that stands above it, a foot that slides,
    /// how straight the legs get, how evenly the hips rise. One film per line of Cast; only some of them: -hsReelOnly S01,S04. -hsMeasure 1 leaves the films out.
    /// </summary>
    public class OnStairs : Scenario
    {
        public override string Scene => "MP_Drydock";
        const string Dock = "MP_Drydock", Sand = "MP_Outpost", House = "ZM_Blackridge", High = "MP_Highline";
        /// <summary>Who, on which map, from where (feet) and which way, how fast; where the camera is, seen from him: right, up, ahead.</summary>
        sealed class Part { public string Number, Title, Map, Who; public Vector3 From, Eye; public float Yaw, Speed, Seconds, Turn; public int Seed; public bool Sprint; public UndeadGait Gait; public float Jump = -1f, Stop = 99f, Block; }
        static readonly Vector3 Path = new(35.1f, 0.22f, -30.9f), Side = new(3.6f, 1.0f, 0.6f), Other = new(-3.6f, 1.0f, 0.6f), Front = new(0.9f, 2.4f, 3.6f), Below = new(1.1f, -0.2f, -3.2f);
        static Part P(string n, string title, string map, string who, float x, float y, float z, float yaw, float speed, float seconds, Vector3 eye, int seed = 2, bool sprint = false, UndeadGait gait = UndeadGait.Walk) => new() { Number = n, Title = title, Map = map, Who = who, From = new Vector3(x, y, z), Yaw = yaw, Speed = speed, Seconds = seconds, Eye = eye, Seed = seed, Sprint = sprint, Gait = gait };
        static readonly Part[] Cast =
        {
            P("S01", "Soldier runs up, from the side", Dock, "Soldier", -17.4f, 0.2f, -17.9f, 90, 5.3f, 2.2f, Other),
            P("S02", "Soldier runs up, from behind and below", Dock, "Soldier", -17.4f, 0.2f, -17.9f, 90, 5.3f, 2.0f, Below),
            P("S03", "Soldier runs up, from the front", Dock, "Soldier", -17.4f, 0.2f, -17.9f, 90, 5.3f, 2.0f, Front),
            P("S04", "Soldier walks up", Dock, "Soldier", -16.6f, 0.2f, -17.9f, 90, 2.9f, 2.6f, Other),
            P("S05", "Soldier walks down", Dock, "Soldier", -9.3f, 4f, -17.9f, 270, 2.9f, 2.4f, Side),
            P("S06", "Soldier runs down", Dock, "Soldier", -9.3f, 4f, -17.9f, 270, 5.3f, 1.6f, Side),
            P("S07", "Soldier sprints up", Dock, "Soldier", -18.4f, 0.2f, -17.9f, 90, 7.4f, 1.8f, Other, 2, true),
            P("S11", "Soldier runs up to the roof", Sand, "Soldier", -28.25f, 0.6f, 6.4f, 0, 5.3f, 2.0f, Other),
            P("S12", "Soldier runs up the tower", Sand, "Soldier", -26.4f, 0.2f, -10.45f, 270, 5.3f, 1.4f, Other),
            P("S21", "The dead walk up", Dock, "Undead_Walker", -16.2f, 0.2f, -17.9f, 90, 0f, 3.4f, Other, 7),
            P("S22", "The dead shuffle up", House, "Undead_Walker", -19.2f, 0f, -5.4f, 180, 0f, 4.5f, Other, 11, false, UndeadGait.Shamble),
            P("S23", "The dead run up", House, "Undead_Walker", -19.2f, 0f, -4.3f, 180, 0f, 1.3f, Other, 12, false, UndeadGait.Sprint),
            P("S24", "The dead walk down", Dock, "Undead_Walker", -9.3f, 4f, -17.9f, 270, 0f, 3.2f, Side, 9),
            new() { Number = "S31", Title = "Running jump", Map = Sand, Who = "Soldier", From = Path, Speed = 5.3f, Seconds = 2.2f, Eye = new Vector3(4.0f, 1.3f, 1.4f), Seed = 2, Jump = 0.7f },
            new() { Number = "S32", Title = "Jump from a walk", Map = Sand, Who = "Soldier", From = Path, Speed = 2.9f, Seconds = 2.2f, Eye = new Vector3(4.0f, 1.3f, 1.4f), Seed = 3, Jump = 0.75f },
            new() { Number = "S33", Title = "Jump on the spot", Map = Sand, Who = "Soldier", From = Path, Speed = 0f, Seconds = 1.8f, Eye = new Vector3(3.2f, 1.3f, 2.4f), Seed = 4, Jump = 0.5f },
            new() { Number = "S34", Title = "Sprint and jump, from the front", Map = Sand, Who = "Soldier", From = Path, Speed = 7.4f, Seconds = 1.8f, Eye = new Vector3(1.4f, 1.0f, 4.6f), Seed = 5, Jump = 0.6f, Sprint = true },
            new() { Number = "S35", Title = "Runs off an edge, 1.4 m down", Map = Sand, Who = "Soldier", From = Path, Speed = 5.3f, Seconds = 2.2f, Eye = new Vector3(4.2f, 0.9f, 1.6f), Seed = 1, Block = 1.4f },
            new() { Number = "S37", Title = "Falls 3.2 m", Map = Sand, Who = "Soldier", From = Path, Speed = 3.5f, Seconds = 2.4f, Eye = new Vector3(5.2f, 0.2f, 1.6f), Seed = 1, Block = 3.2f },
            new() { Number = "S36", Title = "Walks up and stops", Map = Dock, Who = "Soldier", From = new Vector3(-16.6f, 0.2f, -17.9f), Yaw = 90, Speed = 2.9f, Seconds = 3f, Eye = Other, Seed = 6, Stop = 1.5f },
        };


        ScenarioRunner _t; Camera _cam;
        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; var measure = ScenarioRunner.Arg("-hsMeasure") == "1";
            foreach (var p in Cast)
            {
                if (!t.Wants(p.Number) || p.From == Vector3.zero) continue; if (!Application.CanStreamedLevelBeLoaded(p.Map)) { t.Log("no " + p.Map); continue; }
                if (SceneManager.GetActiveScene().name != p.Map) { yield return SceneManager.LoadSceneAsync(p.Map); yield return null; _cam = null; } if (!_cam) _cam = Reel.Eye(Vector3.up * 2, Vector3.forward, 40);
                GameObject block = null; if (p.Block > 0) { block = GameObject.CreatePrimitive(PrimitiveType.Cube); block.transform.SetPositionAndRotation(p.From + Quaternion.Euler(0, p.Yaw, 0) * new Vector3(0, p.Block * 0.5f, 1.5f), Quaternion.Euler(0, p.Yaw, 0)); block.transform.localScale = new Vector3(1.6f, p.Block, 5f); Physics.SyncTransforms(); }
                Random.InitState(p.Seed); var a = DummyActor.Make(p.Who, p.From + Vector3.up * p.Block, p.Yaw, p.Seed, p.Who == "Soldier" ? Team.Alpha : Team.Undead); a.Ground = Feet; a.Sprint = p.Sprint; a.AimWeight = 0.25f; if (a.Soldier) a.Soldier.SetWeapon(WeaponCatalog.Get("carbine")); else a.Undead.SetGait(p.Gait);
                var speed = a.Soldier ? p.Speed : a.Undead.GaitSpeed(p.Gait); var gauge = new Gauge(a, _t); a.gameObject.AddComponent<AfterPose>().Do = gauge.Look; Aim(); yield return new WaitForSeconds(0.4f); a.Move = Vector3.forward * speed; gauge.On = true;
                var began = Time.time; var film = measure ? null : t.Film(p.Number, p.Title, p.Seconds, _cam);
                while (measure ? Time.time < began + p.Seconds : !film.Done) { Act(Time.time - began); Aim(); yield return null; }
                gauge.Report(p.Number + " " + p.Title); Object.Destroy(a.gameObject); if (block) Object.Destroy(block); yield return null;
                void Act(float now)
                {
                    if (now > p.Stop) a.Move = Vector3.zero; if (p.Jump >= 0 && now >= p.Jump) { p.Jump = -1; a.Lift = true; a.Rise = 6.64f; return; }
                    if (p.Block > 0 && !a.Lift && !Physics.Raycast(a.transform.position + Vector3.up * 0.5f, Vector3.down, 0.9f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) { a.Lift = true; a.Rise = 0; } if (!a.Lift) return; a.Rise -= 21f * Time.deltaTime;
                    if (a.Rise < 0 && Physics.Raycast(a.transform.position + Vector3.up * 0.9f, Vector3.down, out var h, 0.9f - a.Rise * Time.deltaTime, Layers.MoveMask, QueryTriggerInteraction.Ignore)) { a.transform.position = h.point; a.Lift = false; a.Rise = 0; }
                }
                void Aim() { var at = a.transform.position; _cam.Aim(at + a.transform.rotation * p.Eye, at + Vector3.up * 0.8f, 40); }
            }
        }
        static float Feet(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.9f, Vector3.down, out var h, 1.9f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? Smooth.Damp(p.y, h.point.y, 0.025f, Time.deltaTime) : p.y;

        /// <summary>Measures one body picture by picture, once its pose is final.</summary>
        sealed class Gauge
        {
            readonly DummyActor _a; readonly BodyRig _rig; readonly ScenarioRunner _t; readonly Vector3[] _was = new Vector3[2]; readonly List<float> _in = new(), _over = new(), _leg = new(), _push = new(), _slide = new(); readonly List<(float ground, float hips)> _hips = new(); public bool On; int _still, _when; float _worst; string _which = "";
            public Gauge(DummyActor a, ScenarioRunner t) { _a = a; _t = t; _rig = a.GetComponentInChildren<BodyRig>(); }
            /// <summary>The height of what is drawn: the treads of a flight, else what a ray finds. Within a finger's breadth, so that an edge is not a wall.</summary>
            static float Drawn(Vector3 p) { var y = 99f; for (var i = -1; i < 2; i++) for (var k = -1; k < 2; k += 2) { var q = p + new Vector3(i * 0.015f, 0, i * 0.015f * k); if (Physics.Raycast(q + Vector3.up * 0.6f, Vector3.down, out var h, 3f, Layers.SightMask, QueryTriggerInteraction.Ignore)) y = Mathf.Min(y, Treads.At(h, q, out var t) ? t.Y : h.point.y); } return y; }
            public void Look()
            {
                if (!On) return; var size = _rig.Root.localScale.x; var j = _rig.Body.joints; var o = _a.transform.position; _hips.Add((!_a.Lift && Physics.Raycast(o + Vector3.up * 0.9f, Vector3.down, out var ramp, 1.9f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? ramp.point.y : o.y, _rig[Bone.Hips].position.y));
                for (var i = 0; i < 2; i++)
                {
                    var foot = i == 0 ? Bone.L_Foot : Bone.R_Foot; var f = _rig[foot]; var toe = _rig[foot + 1]; var heel = f.position + f.rotation * new Vector3(0, -j[(int)foot].y, -0.06f) * size; var ball = toe.position + f.rotation * new Vector3(0, -j[(int)foot + 1].y, 0) * size; var tip = toe.position + toe.rotation * new Vector3(0, -j[(int)foot + 1].y, 0.07f) * size;
                    var under = Drawn(ball); var back = Drawn(heel); var front = Drawn(tip); if (under > 90f || back > 90f || front > 90f) continue; var deep = Mathf.Min(ball.y - under, Mathf.Min(heel.y - back, tip.y - front)); _in.Add(deep); if (deep < _worst) { _worst = deep; _when = _hips.Count; _which = $"{"LR"[i]} {(ball.y - under <= deep ? "ball" : heel.y - back <= deep ? "heel" : "toe")}"; } var v = (ball - _was[i]) / Time.deltaTime; _was[i] = ball; if (_still++ < 2) continue; var stands = v.magnitude < 0.25f; if (stands) _over.Add(ball.y - under); else if (new Vector2(v.x, v.z).magnitude < 1.5f && ball.y - under < 0.02f) _slide.Add(new Vector2(v.x, v.z).magnitude);
                    var a = _rig[foot - 2].position; var b = _rig[foot - 1].position; (stands ? _push : _leg).Add((f.position - a).magnitude / ((b - a).magnitude + (f.position - b).magnitude));
                }
            }
            public void Report(string name)
            {
                static float Q(List<float> l, float q) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); return s[Mathf.Clamp((int)(q * s.Count), 0, s.Count - 1)]; } var jerk = new List<float>(); for (var i = 2; i < _hips.Count; i++) jerk.Add(Mathf.Abs(_hips[i].hips - 2 * _hips[i - 1].hips + _hips[i - 2].hips) * 3600f); var bob = _hips.Select(h => h.hips - h.ground).ToList();
                _t.Log($"{name}: inside a step by over 3 cm {_in.Count(x => x < -0.03f) * 100f / Mathf.Max(1, _in.Count):0.0} % of the time, deepest {-Q(_in, 0) * 100:0.0} cm (picture {_when}, {_which}); standing {Q(_over, 0.5f) * 100:0.0} cm above it, worst tenth {Q(_over, 0.9f) * 100:0.0} ({_over.Count}); legs: standing {Q(_push, 1):0.00} straight at most, swinging {Q(_leg, 1):0.00}, straighter than 0.985 {(_push.Count(x => x > 0.985f) + _leg.Count(x => x > 0.985f)) * 100f / Mathf.Max(1, _push.Count + _leg.Count):0} %; hips {(Q(bob, 0.95f) - Q(bob, 0.05f)) * 100:0.0} cm up and down against the ramp, {Q(jerk, 0.95f):0} m/s2");
            }
        }
    }
}
