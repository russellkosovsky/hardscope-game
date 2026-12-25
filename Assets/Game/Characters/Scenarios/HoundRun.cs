using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// How a hound runs, measured on its bones in every picture: how far a standing paw slips, how often a second it strides, in which order the paws land, how long nothing touches the ground, how calm the head is, how far the back bends, and whether anything jumps when it starts, brakes, turns or takes a flight of steps.
    /// One body is moved by hand over a bare floor high above the map, and up and down the first flight of Blackridge. -hsStrip 1 takes pictures of it, -hsCases "gallop;curve" picks cases.
    /// </summary>
    public class HoundRun : Scenario
    {
        public override string Scene => "ZM_Blackridge";
        const float Rate = 60f, High = 150f; static readonly string[] Paws = { "L_Toe", "R_Toe", "R_Paw", "L_Paw" }, Names = { "LH", "RH", "RF", "LF" };
        ScenarioRunner _t; Camera _cam; HoundBody _dog; Transform[] _paw; Transform _head, _hips, _chest; float _size;

        /// <summary>Speed (metres a second) and turn (degrees a second) at a time; Steps: up or down the flight.</summary>
        class Case { public string Name; public float Seconds, From, Slip = 2f, Jump = 2.2f; public System.Func<float, float> Speed, Turn = _ => 0f; public int Steps; public bool Steady; }
        static readonly Case[] Cases =
        {
            new() { Name = "gallop", Seconds = 3f, From = 1f, Speed = _ => 7.7f, Steady = true }, new() { Name = "gallop slow", Seconds = 3f, From = 1f, Speed = _ => 6.6f, Steady = true }, new() { Name = "gallop fast", Seconds = 3f, From = 1f, Speed = _ => 9f, Steady = true },
            new() { Name = "trot", Seconds = 3f, From = 1f, Speed = _ => 3.4f, Steady = true }, new() { Name = "curve", Seconds = 3f, From = 0.4f, Speed = _ => 7.7f, Turn = t => t < 1.7f ? 115f : -115f },
            new() { Name = "start and brake", Seconds = 2.4f, Speed = t => Mathf.Clamp(22f * (t - 0.4f), 0f, Mathf.Clamp(22f * (1.75f - t), 0f, 7.7f)) }, new() { Name = "trot to gallop", Seconds = 3f, From = 0.6f, Speed = t => Mathf.Clamp(3.4f + 5f * (t - 1f), 3.4f, 7.7f) },
            new() { Name = "steps up", Seconds = 1.1f, From = 0.36f, Jump = 3.5f, Speed = _ => 7f, Steps = 1 }, new() { Name = "steps down", Seconds = 1.1f, From = 0.36f, Jump = 3.5f, Speed = _ => 7f, Steps = -1 },
        };

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return null; var strip = ScenarioRunner.Arg("-hsStrip", "0") != "0"; var only = ScenarioRunner.Arg("-hsCases")?.Split(';');
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.SetPositionAndRotation(new Vector3(0, High - 0.5f, 0), Quaternion.identity); floor.transform.localScale = new Vector3(300, 1, 300); floor.GetComponent<Renderer>().sharedMaterial = new Material(Resources.Load<Material>("Zm/M_Plain")) { color = new Color(0.3f, 0.3f, 0.32f) };
            _cam = new GameObject("RunCam").AddComponent<Camera>(); _cam.enabled = false; _cam.nearClipPlane = 0.05f; _cam.fieldOfView = 17; var sun = new GameObject("RunSun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = strip ? 1.6f : 0f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(38, 60, 0);
            foreach (var c in Cases.Where(x => only == null || only.Contains(x.Name))) yield return Go(c, strip);
            Object.Destroy(floor);
        }

        IEnumerator Go(Case c, bool strip)
        {
            Random.InitState(5); _dog = Object.Instantiate(Resources.Load<HoundBody>("Undead_Hound")); _dog.Randomize(5); _dog.SetGait(UndeadGait.Sprint); var root = _dog.transform; var bones = _dog.Rig.bones; Transform B(string n) => bones.First(b => b.name == n); _paw = Paws.Select(B).ToArray(); _head = B("Head"); _hips = B("Hips"); _chest = B("Spine2"); _size = _dog.Rig.Root.lossyScale.x;
            var foot = new Vector3(-19.2f, 0, -6f); var at = c.Steps == 0 ? new Vector3(0, High, 0) : c.Steps > 0 ? foot + Vector3.forward * 3.5f : foot + Vector3.back * 6.7f + Vector3.up * 2; var yaw = c.Steps > 0 ? 180f : 0f; root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); _dog.Revive(); _dog.Randomize(5); var log = new Log(this); var next = c.Steady ? c.From : 0f; var shots = 0;
            for (var i = 0; i < c.Seconds * Rate; i++)
            {
                yield return null; var time = i / Rate; var dt = 1f / Rate; yaw += c.Turn(time) * dt; var way = Quaternion.Euler(0, yaw, 0); at += way * Vector3.forward * (c.Speed(time) * dt); if (c.Steps != 0) at.y = Mathf.Clamp01((foot.z - at.z) / 3.2f) * 2f; root.SetPositionAndRotation(at, way);
                var now = time >= c.From; _t.AtFrameEnd(() => { if (now) log.Add(); });
                if (!strip || time < next || shots >= (c.Steady ? 12 : 24)) continue;
                next += c.Steady ? 1f / 36f : c.Seconds / 24f; var name = $"{c.Name.Replace(' ', '_')}_{shots++:00}"; _t.AtFrameEnd(() =>
                {
                    var p = root.position; var r = root.rotation; var turns = c.Name == "curve"; _cam.transform.position = p + (turns ? r * new Vector3(0.6f, 1.5f, 6f) : c.Steps != 0 ? r * new Vector3(-0.5f * c.Steps, 1.5f, 2.7f) : r * new Vector3(6.2f, 0.75f, 0.12f)); _cam.fieldOfView = c.Steps != 0 ? 42 : 17; _cam.transform.rotation = Quaternion.LookRotation(p + r * new Vector3(0, 0.5f, turns ? 0 : 0.12f) - _cam.transform.position); _t.Shot(name, _cam, 640, 360);
                });
            }
            yield return null; var x = log.Sum(c.Steps != 0); _t.Log($"{c.Name}: slip {x.Slip:0.0} cm a step (worst {x.Worst:0.0}), {x.Strides:0.00} strides a second, all paws off the ground {x.Air * 100:0} % of the time in {x.Flights:0.0} times a stride, order {x.Order}, a paw stands {x.Stand * 1000:0} ms; head up and down {x.HeadUp:0.0} cm, to the side {x.HeadSide:0.0}, nods {x.Nod:0} deg; back bends {x.Bend:0} deg; steepest jerk {x.Jump:0.0} cm ({x.Where}); standing paws at worst {x.Deep:0.0} cm in the ground, {x.Over:0.0} above it");
            _t.Expect(x.Slip < c.Slip, $"{c.Name}: a standing paw slips less than {c.Slip:0} cm a step"); _t.Expect(x.Jump < c.Jump, $"{c.Name}: nothing jumps"); if (c.Name.StartsWith("gallop")) _t.Expect(x.Strides is > 2.6f and < 3.4f && x.Flights is > 1.7f and < 2.3f && x.HeadUp < 6f, $"{c.Name}: about three strides a second, twice in the air in each, head calm"); if (c.Steps != 0) _t.Expect(x.Deep < 4f && x.Over < 4f, $"{c.Name}: the paws find the steps");
            Object.Destroy(_dog.gameObject); yield return null;
        }

        /// <summary>What was seen of one run.</summary>
        class Log
        {
            readonly HoundRun _o; readonly List<Vector3>[] _pads = new List<Vector3>[4], _tips = new List<Vector3>[4]; readonly List<float>[] _over = new List<float>[4]; readonly List<Vector3>[] _body = { new(), new(), new() }; readonly List<float> _nod = new(), _bend = new();
            public Log(HoundRun o) { _o = o; for (var i = 0; i < 4; i++) { _pads[i] = new(); _tips[i] = new(); _over[i] = new(); } }
            static float Floor(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 1.6f, Layers.SightMask, QueryTriggerInteraction.Ignore) ? Treads.At(h, p, out var t) ? t.Y : h.point.y - ((p.x - h.point.x) * h.normal.x + (p.z - h.point.z) * h.normal.z) / h.normal.y : p.y - 1f;
            public void Add()
            {
                var root = _o._dog.transform; for (var i = 0; i < 4; i++) { var high = i < 2 ? 0.058f : 0.047f; var tip = i < 2 ? 0.085f : 0.09f; var b = _o._paw[i]; var p = b.TransformPoint(0, -high, 0); var q = b.TransformPoint(0, -high, tip); _pads[i].Add(p); _tips[i].Add(q); _over[i].Add(Mathf.Min(p.y - Floor(p), q.y - Floor(q))); }
                var k = 0; foreach (var b in new[] { _o._hips, _o._chest, _o._head }) _body[k++].Add(root.InverseTransformPoint(b.position)); _nod.Add(Mathf.Asin(-_o._head.forward.y) * Mathf.Rad2Deg); _bend.Add(Vector3.SignedAngle(_o._hips.forward, _o._chest.forward, root.right));
            }
            public (float Slip, float Worst, float Strides, float Air, float Flights, string Order, float Stand, float HeadUp, float HeadSide, float Nod, float Bend, float Jump, string Where, float Deep, float Over) Sum(bool steps)
            {
                var n = _nod.Count; var slips = new List<float>(); var times = new List<int>(); var land = new List<(int, int)>(); var on = new bool[4, n]; var over = 0f; var deep = 0f;
                for (var i = 0; i < 4; i++)
                {
                    for (var f = 0; f < n; f++) { var low = _pads[i][f].y < _tips[i][f].y + 0.002f ? _pads[i] : _tips[i]; var go = f + 1 < n ? low[f + 1] - low[f] : Vector3.zero; go.y = 0; var stands = go.magnitude * Rate; on[i, f] = _over[i][f] < 0.018f && (!steps || stands < 3f); if (stands < 1f) deep = Mathf.Max(deep, -_over[i][f]); }
                    for (var f = 1; f < n; f++)
                    {
                        if (!on[i, f] || on[i, f - 1]) continue; land.Add((f, i)); var slip = 0f; var e = f;
                        while (e + 1 < n && on[i, e + 1]) { var a = _pads[i][e].y < _tips[i][e].y + 0.002f ? _pads[i][e + 1] - _pads[i][e] : _tips[i][e + 1] - _tips[i][e]; a.y = 0; slip += a.magnitude; e++; }
                        if (e + 1 < n) { slips.Add(slip * 100f); times.Add(e - f + 1); if (ScenarioRunner.Arg("-hsFrames") != null) _o._t.Log($"   {Names[i]} from {f} to {e} slip {slip * 100f:0.0}: " + string.Join(" ", Enumerable.Range(f, e - f + 1).Select(q => $"{_over[i][q] * 100f:0.0}/{(q < e ? new Vector2(_tips[i][q + 1].x - _tips[i][q].x, _tips[i][q + 1].z - _tips[i][q].z).magnitude * 100f : 0f):0.0}"))); }
                    }
                    // How near a paw comes to the ground at the lowest point of every half second.
                    for (var f = 0; f + 30 <= n; f += 15) over = Mathf.Max(over, _over[i].GetRange(f, 30).Min());
                }
                var air = Enumerable.Range(0, n).Select(f => !on[0, f] && !on[1, f] && !on[2, f] && !on[3, f]).ToArray(); var flights = Enumerable.Range(1, n - 1).Count(f => air[f] && !air[f - 1]); var hind = land.Where(l => l.Item2 == 0).Select(l => l.Item1).OrderBy(x => x).ToList(); var strides = hind.Count > 1 ? (hind.Count - 1) * Rate / (hind[^1] - hind[0]) : 0f;
                var order = string.Join(" ", land.OrderBy(l => l.Item1).SkipWhile(l => l.Item2 != 0).Take(4).Select(l => Names[l.Item2])); float Span(IEnumerable<float> x) => x.Max() - x.Min(); var jump = 0f; var s = _o._size * 100f; var where = ""; for (var b = 0; b < 3; b++) for (var f = 2; f < n; f++) { var j = (_body[b][f] - 2 * _body[b][f - 1] + _body[b][f - 2]).magnitude * s; if (j > jump) { jump = j; where = $"{(b == 0 ? "hips" : b == 1 ? "chest" : "head")} at {f / Rate:0.00} s"; } }
                return (slips.Count > 0 ? slips.Average() : 99f, slips.Count > 0 ? slips.Max() : 99f, strides, air.Count(x => x) / (float)n, strides > 0f ? flights / (strides * n / Rate) : 0f, order, times.Count > 0 ? (float)times.Average() / Rate : 0f, Span(_body[2].Select(b => b.y)) * s, Span(_body[2].Select(b => b.x)) * s, Span(_nod), Span(_bend), jump, where, deep * 100f, over * 100f);
            }
        }
    }
}
