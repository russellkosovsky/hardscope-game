using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Finds somewhere to come back in: never in view of an enemy or within twelve metres of one, near friends, away from where people have just died.
    /// Uses the map's spawn markers first and falls back on any hidden bit of walkable ground.
    /// Where everybody is an enemy (no sides) twelve metres around eleven people are the whole map. There the match knows a place in every corner of every floor, asks how dangerous each one is, and takes the least dangerous.
    /// </summary>
    public class SpawnDirector
    {
        public const float MinDistance = 12f; const float SightRange = 110f, View = 30f, Never = 8f, Patience = 1.5f, PatienceAlone = 0.5f;
        sealed class Point { public Vector3 At; public float Yaw, Used = -99f, Rank, Danger, Tested = -99f; public Team Side; public bool Marked; }
        readonly List<Point> _points = new(); readonly List<Point> _order = new(); readonly System.Comparison<Point> _byRank = (a, b) => b.Rank.CompareTo(a.Rank);
        /// <summary>Spawns that had to break the rules because nowhere was safe.</summary>
        public int Forced { get; private set; }
        /// <summary>Milliseconds the slowest choice of a place has taken, for the checks: it happens in the middle of a fight.</summary>
        public double Slowest { get; private set; }
        readonly bool _alone; readonly Dictionary<Actor, List<Vector3>> _last = new();

        /// <summary>alone: a mode without sides.</summary>
        public SpawnDirector(bool alone = false)
        {
            _alone = alone; Add(MarkerType.SpawnAlpha, Team.Alpha); Add(MarkerType.SpawnBravo, Team.Bravo); Add(MarkerType.SpawnAny, Team.None); var marked = _points.Count;
            var area = MapInfo.Current ? MapInfo.Current.playArea : new Bounds(Vector3.zero, Vector3.one * 60f); var from = marked > 0 ? _points[0].At : area.center; var path = new NavMeshPath();
            var world = Physics.defaultPhysicsScene; if (alone) { Everywhere(world, area, from, path); return; }
            for (var n = 0; n < 1500 && _points.Count < marked + 70; n++)
            {
                var p = new Vector3(Random.Range(area.min.x, area.max.x), Random.Range(Mathf.Max(area.min.y, -5f), Mathf.Min(area.max.y, 4f)), Random.Range(area.min.z, area.max.z)); if (!NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas) || Taken(h.position)) continue;
                var yaw = 0f; if (!SpawnView.Clear(world, h.position) || !SpawnView.Best(world, h.position, ref yaw, area.center - h.position)) continue;
                if (!NavMesh.CalculatePath(from, h.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete || Physics.CheckCapsule(h.position + Vector3.up * 0.5f, h.position + Vector3.up * 1.6f, 0.35f, Layers.MoveMask)) continue;
                _points.Add(new Point { At = h.position, Yaw = yaw });
            }
        }
        /// <summary>Points drawn evenly from all the ground people can walk on, whatever its height, two metres apart: somebody can stand there, see six metres ahead, and walk away.</summary>
        void Everywhere(PhysicsScene world, Bounds area, Vector3 from, NavMeshPath path)
        {
            var t = NavMesh.CalculateTriangulation(); var v = t.vertices; var idx = t.indices; if (idx.Length == 0) return; var upTo = new float[idx.Length / 3]; var sum = 0f;
            for (var i = 0; i < upTo.Length; i++) { Vector3 a = v[idx[i * 3]], b = v[idx[i * 3 + 1]], c = v[idx[i * 3 + 2]]; upTo[i] = sum += Vector3.Cross(b - a, c - a).magnitude; }
            for (var n = 0; n < 8000 && _points.Count < 500; n++)
            {
                var i = System.Array.BinarySearch(upTo, Random.value * sum); i = Mathf.Min(i < 0 ? ~i : i, upTo.Length - 1); Vector3 a = v[idx[i * 3]], b = v[idx[i * 3 + 1]], c = v[idx[i * 3 + 2]]; float x = Random.value, y = Random.value; if (x + y > 1f) (x, y) = (1f - x, 1f - y);
                if (!NavMesh.SamplePosition(a + (b - a) * x + (c - a) * y, out var h, 0.5f, NavMesh.AllAreas) || Taken(h.position, 4f)) continue; var at = h.position; var yaw = 0f;
                if (Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.6f, 0.35f, Layers.MoveMask) || !SpawnView.Clear(world, at) || !SpawnView.Best(world, at, ref yaw, area.center - at) || !NavMesh.CalculatePath(at, from, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                _points.Add(new Point { At = at, Yaw = yaw });
            }
        }
        bool Taken(Vector3 p, float gap = 20f) { foreach (var o in _points) if ((o.At - p).sqrMagnitude < gap) return true; return false; }
        void Add(MarkerType t, Team side)
        {
            foreach (var m in MapMarker.Find(t)) if (NavMesh.SamplePosition(m.transform.position, out var h, 2f, NavMesh.AllAreas)) { var (at, yaw) = (h.position, m.transform.eulerAngles.y); if (!SpawnView.Mend(Physics.defaultPhysicsScene, ref at, ref yaw) && side == Team.None) continue; _points.Add(new Point { At = at, Yaw = yaw, Side = side, Marked = true }); }
        }
        /// <summary>Every place this match can bring somebody back in, for the checks.</summary>
        public IEnumerable<(Vector3 at, float yaw, Team side, bool marked)> Places { get { foreach (var p in _points) yield return (p.At, p.Yaw, p.Side, p.Marked); } }
        /// <summary>First spawn of the match: each team on its own side, everyone spread out.</summary>
        public void Opening(Actor a, out Vector3 at, out float yaw)
        {
            if (_alone) { Alone(a, 1f, out at, out yaw); return; }
            Point best = null; var top = float.MinValue; var now = Time.time;
            foreach (var p in _points)
            {
                var s = p.Marked ? 10f : 0f; if (a.Team != Team.None) s += p.Side == a.Team ? 20f : p.Side == Team.None ? 0f : -40f; var near = 60f; foreach (var o in Actor.All) if (o != a && o.IsAlive) near = Mathf.Min(near, Vector3.Distance(o.transform.position, p.At));
                s += Mathf.Min(near, a.Team == Team.None ? 60f : 5f) + (now - p.Used < 3f ? -30f : 0f); if (s > top) { top = s; best = p; }
            }
            Use(best, a, out at, out yaw);
        }

        /// <summary>A safe place right now, or false when there is none: ask again in a moment, people move. Whoever has waited long enough gets the least bad one.</summary>
        public bool Pick(Actor a, float waited, out Vector3 at, out float yaw)
        {
            if (_alone) { var clock = System.Diagnostics.Stopwatch.GetTimestamp(); var found = Alone(a, waited, out at, out yaw); Slowest = System.Math.Max(Slowest, (System.Diagnostics.Stopwatch.GetTimestamp() - clock) * 1000.0 / System.Diagnostics.Stopwatch.Frequency); return found; }
            var force = waited > Patience; var now = Time.time; _order.Clear();
            foreach (var p in _points) { p.Rank = Rate(p, a, now); if (p.Rank > -50f) _order.Add(p); }
            _order.Sort(_byRank);
            // A spot that somebody is about to look into is only for those who have waited long enough.
            if (Hidden(a, 0.5f, out at, out yaw) || Hidden(a, 0.15f, out at, out yaw) || force && Hidden(a, 0f, out at, out yaw)) return true; if (!force) return false;
            // Nowhere is hidden (an open test range): then the least dangerous place will do, as for somebody who is alone.
            var n = Forced; Alone(a, waited, out at, out yaw); Forced = n + 1; return true;
        }
        /// <summary>The best rated spot that stays out of every enemy's sight for this many seconds.</summary>
        bool Hidden(Actor a, float ahead, out Vector3 at, out float yaw) { foreach (var p in _order) if (!InSight(p.At, a, ahead)) { Use(p, a, out at, out yaw); return true; } at = default; yaw = 0; return false; }
        void Use(Point p, Actor a, out Vector3 at, out float yaw)
        {
            if (p == null) { at = a.transform.position; yaw = 0; Debug.LogError("No walkable ground to spawn on. Does the map have a NavMesh and spawn markers?"); return; }
            p.Used = Time.time; yaw = p.Yaw; at = p.At; if (!_last.TryGetValue(a, out var l)) _last[a] = l = new List<Vector3>(4); l.Insert(0, at); if (l.Count > 3) l.RemoveAt(3);
        }
        /// <summary>1 = exactly where this person came back last time, less for the times before and for places up to twelve metres away.</summary>
        float Again(Actor a, Vector3 at) { if (!_last.TryGetValue(a, out var l)) return 0f; var s = 0f; for (var i = 0; i < l.Count; i++) s = Mathf.Max(s, (1f - 0.25f * i) * (1f - Vector3.Distance(l[i], at) / 12f)); return s; }

        // ---------------------------------------------------------------- without sides
        /// <summary>
        /// The least dangerous place for somebody whom everybody hunts. Being far from all others counts more than being behind somebody's back: a clear line is a clear line, people turn round.
        /// At once only a place that nobody sees now or is about to, thirteen metres from everybody; the longer the wait, the less it takes, after half a second whatever is in nobody's face, and a tenth later the best there is.
        /// </summary>
        bool Alone(Actor a, float waited, out Vector3 at, out float yaw)
        {
            // What was seen a moment ago, for this person or another, says where to look first and fades within half a second, so that every try asks about new places and none takes longer than a small part of a picture.
            var now = Time.time; _order.Clear(); foreach (var p in _points) { p.Rank = -Taste(p, a, now) - Nearness(p.At, a) - p.Danger * Mathf.Clamp01(1f - (now - p.Tested) * 2f); _order.Add(p); } _order.Sort(_byRank);
            Point best = null; float least = float.MaxValue, danger = 0f; _rays = 0;
            foreach (var p in _order)
            {
                if (-p.Rank >= least || _rays > MostRays) break; var rest = -p.Rank - p.Danger * Mathf.Clamp01(1f - (now - p.Tested) * 2f); p.Danger = Seen(p.At, a, least - rest); p.Tested = now;
                if (rest + p.Danger < least) { least = rest + p.Danger; best = p; danger = p.Danger + Nearness(p.At, a); }
            }
            at = default; yaw = 0f; if (best != null && waited < PatienceAlone + 0.1f && danger >= (waited < PatienceAlone ? 0.5f + waited : Breach)) return false; if (danger >= Breach) Forced++; Use(best, a, out at, out yaw); return true;
        }
        const int MostRays = 900; static int _rays;
        /// <summary>What an enemy with a clear line within thirty metres costs, or one nearer than eight: more than all the rest together.</summary>
        const float Breach = 3f;
        /// <summary>Nobody within twenty metres costs nothing, somebody within eight more than any clear line. A step of the enemy in the same picture is allowed for.</summary>
        static float Nearness(Vector3 at, Actor a)
        {
            var near = 400f; foreach (var e in Actor.All) if (e.IsAlive && e is not AirTarget && a.IsHostileTo(e)) near = Mathf.Min(near, (e.transform.position - at).sqrMagnitude); near = Mathf.Sqrt(near);
            return near < Never + 0.4f ? Breach * 20f - near : (20f - near) * 0.07f;
        }
        /// <summary>What does not kill but matters: people have been dying here, somebody has just come back here, or this person did last time.</summary>
        float Taste(Point p, Actor a, float now) => BotWorld.Instance.HeatAt(p.At, 9f) * 0.2f + (now - p.Used < 5f ? 0.4f : 0f) + Again(a, p.At) * 0.6f + Random.Range(0f, 0.25f);
        /// <summary>The clear lines of all enemies to somebody standing here, now and within a second. Stops counting at 'enough'.</summary>
        static float Seen(Vector3 at, Actor a, float enough)
        {
            var sum = 0f; Vector3 head = at + Vector3.up * 1.62f, chest = at + Vector3.up * 0.9f;
            foreach (var e in Actor.All)
            {
                if (!e.IsAlive || e is AirTarget || !a.IsHostileTo(e)) continue; var eye = e.EyePosition; var way = chest - eye; var d = way.magnitude; if (d > SightRange) continue; var side = Vector3.Cross(Vector3.up, way).normalized;
                // Head, chest and both shoulders: a pole or a rail hides nobody. A step to either side, or where they are running, must not reveal the place either.
                bool Free(Vector3 from, Vector3 to) { _rays++; return BotSenses.Clear(from, to); }
                bool Open(Vector3 from) => Free(from, head) || Free(from, chest); bool Soon(Vector3 step) => Free(eye, eye + step) && Open(eye + step);
                if (Open(eye) || d < 45f && (Free(eye, (head + chest) * 0.5f + side * 0.28f) || Free(eye, (head + chest) * 0.5f - side * 0.28f))) sum += (d < View + 1f ? Breach + 1f - d / View : 1.3f - d / SightRange) * (Vector3.Dot(way, e.AimDirection) > 0.5f * d ? 1.25f : 1f);
                else if (d < 40f) { var run = e.Velocity; if (Soon(side * 0.8f) || Soon(side * -0.8f) || run.sqrMagnitude > 1f && (Soon(run * 0.5f) || Soon(run))) sum += d < View ? 1f : 0.4f; }
                if (sum >= enough || sum >= Breach) break;
            }
            return sum;
        }

        float Rate(Point p, Actor a, float now)
        {
            var near = 200f; var friends = 0f; foreach (var o in Actor.All) { if (o == a || !o.IsAlive || o is AirTarget) continue; var d = Vector3.Distance(o.transform.position, p.At); if (a.IsHostileTo(o)) near = Mathf.Min(near, d); else { if (d < 2f) return -99f; if (d < 20f) friends += 0.3f; } }
            if (near < MinDistance + 1f) return -99f;
            var s = (p.Marked ? 0.6f : 0f) - Mathf.Abs(near - 30f) / 30f + Mathf.Min(0.6f, friends) - BotWorld.Instance.HeatAt(p.At, 9f) * 0.6f + Random.Range(0f, 0.25f); if (now - p.Used < 5f) s -= 1.5f; s -= Again(a, p.At) * 0.5f;
            if (a.Team != Team.None && p.Side != Team.None) s += p.Side == a.Team ? 0.4f : -0.4f; return s + 0.8f * MultiplayerMatch.Current.Rules.Favour(a.Team, p.At);
        }
        /// <summary>True when any living enemy has a clear line to a person standing here, whichever way they are looking, or will have within 'ahead' seconds.</summary>
        public static bool InSight(Vector3 at, Actor a, float ahead = 0f)
        {
            foreach (var e in Actor.All)
            {
                if (!e.IsAlive || e is AirTarget || !a.IsHostileTo(e)) continue; var eye = e.EyePosition; if ((eye - at).sqrMagnitude > SightRange * SightRange) continue;
                if (BotSenses.Clear(eye, at + Vector3.up * 1.62f) || BotSenses.Clear(eye, at + Vector3.up * 0.9f)) return true;
                // Corners: a step to either side, or where they are running, must not reveal the spot either.
                if (ahead > 0f) { var side = Vector3.Cross(Vector3.up, at - eye).normalized * (1.6f * ahead); if (BotSenses.Clear(eye, eye + side) && BotSenses.Clear(eye + side, at + Vector3.up * 1.5f) || BotSenses.Clear(eye, eye - side) && BotSenses.Clear(eye - side, at + Vector3.up * 1.5f)) return true; }
                if (ahead > 0f && e.Velocity.sqrMagnitude > 1f && BotSenses.Clear(eye, eye + e.Velocity * ahead) && BotSenses.Clear(eye + e.Velocity * ahead, at + Vector3.up * 1.5f)) return true;
            }
            return false;
        }
    }
}
