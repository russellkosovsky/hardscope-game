using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Whom the Butler rings for: in the moment of the bell a door slams on the left and one on the right, and out of each doorway steps a waiter, white jacket, cloth over his arm, his eyes flaring. They come where the hero sees them come: from just behind the edge of what is in sight, never nearer than five metres.
    /// Where there is no such place (the open lawn, a room with one door) he comes from wherever the dead come from, dressed the same.
    /// </summary>
    public sealed class ZmWaiters
    {
        public const string Clothes = "gala/Dead_Waiter"; const float Near = 5f, FarOff = 15f, Slams = 0.10f, Enters = 0.30f; const int Rays = 65;
        struct Order { public Vector3 At, To; public bool Placed, Slammed, Wine; public float From; }
        struct Door { public Vector3 At, Seen; public float Score; public bool Found; }
        Door _left, _right, _sideL, _sideR; ZmSpawnPoint _in; Vector3 _look, _ground, _goal, _he; float _far = 99f, _shade; int _tried; bool _ready, _wide, _odd;
        readonly ZombiesMode _mode; readonly List<Order> _orders = new(4); readonly NavMeshPath _path = new(); readonly bool[] _open = new bool[Rays], _had = new bool[Rays], _was = new bool[Rays]; readonly Vector3[] _floor = new Vector3[Rays], _corners = new Vector3[32];
        /// <summary>For each one who has come: he, and whether he was sent for with wine.</summary>
        public System.Action<ZombieActor, bool> Came;
        /// <summary>For tests: how many stepped out of a doorway, and how many had to come another way.</summary>
        public int ByDoor { get; private set; } public int Else { get; private set; }
        /// <summary>For tests: doors that were heard. On the lawn he steps out from behind something, and there no door slams.</summary>
        public int Heard { get; private set; }
        /// <summary>For tests: the doorways of those who are still to come.</summary>
        public IEnumerable<Vector3> Doors { get { foreach (var o in _orders) if (o.Placed) yield return o.At; } }
        /// <summary>For tests: places looked at, hidden ones, those at an edge, without a way, too far from being seen.</summary>
        public string Found => $"{_n[0]} places, {_n[1]} hidden, {_n[2]} at an edge, {_n[3]} without a way, {_n[4]} too long unseen"; readonly int[] _n = new int[5];
        public ZmWaiters(ZombiesMode mode) => _mode = mode;

        /// <summary>The bell, rung here. The first two come from the two sides of him, further ones after them.</summary>
        public void Ring(Vector3 here, int count, bool wine, float now)
        {
            if (!_ready) Prepare(here); while (Search()) { } _ready = false; var left = _left.Found ? _left : _sideL; var right = _right.Found ? _right : _sideR; if (!left.Found) left = right; var two = right.Found && left.Found && (left.At - right.At).sqrMagnitude > 4f;
            for (var i = 0; i < count; i++) { var d = i % 2 == 0 || !two ? left : right; _orders.Add(new Order { At = d.At, To = d.Seen, Placed = d.Found, Wine = wine, From = now + (two ? i / 2 : i) * 1.1f + (i % 2) * 0.16f }); }
            foreach (var z in _mode.Undead.Alive) z.Visual.Flare(0.9f);
        }
        public void Clear() { _orders.Clear(); _far = 99f; _ready = false; }

        public void Tick(float now)
        {
            Search();
            for (var i = _orders.Count - 1; i >= 0; i--)
            {
                var o = _orders[i]; if (now < o.From + Slams) continue;
                if (!o.Slammed) { o.Slammed = true; _orders[i] = o; if (o.Placed && MapInfo.Current && MapInfo.Current.IsIndoor(o.At + Vector3.up)) { Heard++; var at = o.At + Vector3.up * 1.2f; Services.Audio.PlayAt(WhCues.ScareDoor, at, 1f, Random.Range(1.02f, 1.12f)); Services.Vfx.Dust(SurfaceType.Plaster, Vector3.Lerp(o.At, o.To, 0.5f) + Vector3.up * 2.1f, Vector3.down, 1.6f); Services.Vfx.Shake(o.At, 0.25f, 16f); } }
                if (now < o.From + Enters) continue; _orders.RemoveAt(i); Send(o);
            }
        }

        /// <summary>The hero has moved since the bell: whoever has run to that very door does not get one put beside him.</summary>
        bool Away(Vector3 at) => (_mode.Hero.transform.position - at).sqrMagnitude > (Near - 0.8f) * (Near - 0.8f);
        void Send(in Order o)
        {
            // Who brings wine walks, in every round: that is the time one has to shoot him. In a full house the others wait like everybody who is called; wine is not brought then.
            var u = _mode.Undead; var gait = o.Wine ? UndeadGait.Walk : _mode.GaitOf(UndeadKind.Walker); var health = _mode.HealthOf(UndeadKind.Walker); ZombieActor z = null;
            if (!u.Full && o.Placed && Away(o.At) && !Seen(o.At))
            {
                if (_in == null || !_in.At) { var t = new GameObject("Waiters' door").transform; t.SetParent(_mode.WorldRoot, false); _in = new ZmSpawnPoint { At = t, Only = 1 << (int)UndeadKind.Walker }; }
                var to = o.To - o.At; to.y = 0f; _in.At.SetPositionAndRotation(o.At, Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : _look)); z = u.Enter(_in, UndeadKind.Walker, health, gait); ByDoor++;
            }
            else { if (!u.Full) z = u.Spawn(UndeadKind.Walker, health, gait); Else++; if (!z) { if (!o.Wine) u.Call(UndeadKind.Walker, 1); return; } }
            z.Extra = true; z.Visual.Randomize(Random.Range(0, 1 << 20), Clothes); z.Visual.Serve(); z.Visual.Flare(1.6f); Came?.Invoke(z, o.Wine);
        }

        // ---- where: the edge between what the hero sees and what he does not
        /// <summary>In the picture, not only in front of him: so far off the middle, degrees, is always inside it. For a side where nothing is found there: a door a little beyond its edge, but farther off, and never one behind them; they hear it slam and have time to turn.</summary>
        const float InPicture = 33f, Fan = 46f, Wide = 75f, Beyond = 7.5f, Soon = 3.2f;
        Vector3 Eye => Local.View ? Local.View.transform.position : _mode.Hero.EyePosition;
        /// <summary>Is anything of somebody who stands here in sight? Head, shoulders, chest and knees.</summary>
        bool Seen(Vector3 at)
        {
            var eye = Eye; var to = at - eye; var side = Vector3.Cross(Vector3.up, to).normalized * 0.32f; bool Free(Vector3 p) => !Physics.Linecast(eye, p, Layers.SightMask, QueryTriggerInteraction.Ignore);
            return Free(at + Vector3.up * 1.68f) || Free(at + Vector3.up * 1.55f + side * 0.7f) || Free(at + Vector3.up * 1.55f - side * 0.7f) || Free(at + Vector3.up * 1.15f + side) || Free(at + Vector3.up * 1.15f - side) || Free(at + Vector3.up * 0.7f);
        }

        /// <summary>The floor the hero is on. The mode's own mark may still lie where they last stood on the ground; and on something high (a table) no way leads to them: then the way to the Butler will do.</summary>
        Vector3 Ground() { var last = _mode.HeroGround; var at = _mode.Hero.transform.position; return (last - at).sqrMagnitude > 9f && NavMesh.SamplePosition(at, out var h, 4f, NavMesh.AllAreas) ? h.position : last; }
        /// <summary>He lifts his hand to ring, here: a second is time enough to look for doorways, a little in every picture.</summary>
        public void Prepare(Vector3 here)
        {
            _look = Local.View ? Local.View.transform.forward : _mode.Hero.AimDirection; _look.y = 0f; _look = _look.sqrMagnitude > 0.01f ? _look.normalized : Vector3.forward; _ground = Ground(); _goal = NavMesh.CalculatePath(here, _ground, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete ? _ground : here; _he = here - Eye; _he.y = 0f; _shade = Mathf.Atan2(0.85f, Mathf.Max(1f, _he.magnitude)) * Mathf.Rad2Deg; _he = _he.sqrMagnitude > 1f ? _he.normalized : _look; _left = _right = _sideL = _sideR = default; _wide = _odd = false; _far = Near; _tried = 0; _ready = true; System.Array.Clear(_n, 0, 5); System.Array.Clear(_had, 0, Rays);
        }
        /// <summary>
        /// One step of it, half an arc: from left to right at one distance, floor that is hidden (behind a door frame, a column) and has floor in sight beside it. Of these the one from where his own way to the hero brings him into sight soonest, one left and one right of the Butler, not in his shadow: whoever steps out behind him is seen by nobody. False: it is done.
        /// </summary>
        bool Search()
        {
            if (_far > FarOff) return false; var fan = _wide ? Wide : Fan; float Angle(int i) => Mathf.Lerp(-fan, fan, i / (Rays - 1f)); var eye = Eye;
            for (var i = _odd ? 1 : 0; i < Rays; i += 2) { var p = _ground + Quaternion.AngleAxis(Angle(i), Vector3.up) * _look * _far; _open[i] = NavMesh.SamplePosition(p, out var h, 0.6f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - _goal.y) < 1.2f; _floor[i] = h.position; _was[i] = _open[i] && Seen(h.position); if (_open[i]) _n[0]++; if (_open[i] && !_was[i]) _n[1]++; }
            _odd = !_odd; if (_odd) return true;      // the other half in the next picture
            for (var i = 0; i < Rays; i++)
            {
                if (!_open[i] || _was[i] || !Edge(i) || _tried > 150) continue; _tried++; _n[2]++; var soon = Soonest(_floor[i], out var seen); if (soon > 90f) _n[_path.status == NavMeshPathStatus.PathComplete ? 4 : 3]++; if (soon > Soon || Seen(Vector3.MoveTowards(_floor[i], seen, 0.4f))) continue; /* he leans forward: his head is that far ahead of his feet */ var to = seen - eye; to.y = 0f; var off = Vector3.SignedAngle(_he, to, Vector3.up); if (Mathf.Abs(off) < _shade) continue;
                ref var best = ref (_wide ? ref (off < 0f ? ref _sideL : ref _sideR) : ref (off < 0f ? ref _left : ref _right)); var score = 10f - soon * 1.6f - Mathf.Abs(_far - 8f) * 0.25f + (_wide ? -Mathf.Abs(off) * 0.04f : Mathf.Min(Mathf.Abs(off), 28f) * 0.12f); if (!best.Found || score > best.Score) best = new Door { At = _floor[i], Seen = seen, Score = score, Found = true };
            }
            for (var i = 0; i < Rays; i++) _had[i] = _was[i];
            _far += 1f; if (_far <= FarOff) return true; if (_wide || _left.Found && _right.Found) return false; _wide = true; _far = Beyond; _tried = 0; System.Array.Clear(_had, 0, Rays); return true;
            bool Edge(int i) { for (var k = Mathf.Max(0, i - 4); k <= Mathf.Min(Rays - 1, i + 4); k++) if (_open[k] && _was[k]) return true; return _had[i]; }
        }
        /// <summary>Metres he has to walk from there until he can be seen (first in the picture, then at all); more than Soon: too far, or no way at all.</summary>
        float Soonest(Vector3 from, out Vector3 seen)
        {
            seen = from; if (!NavMesh.CalculatePath(from, _goal, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete) return 99f; var n = _path.GetCornersNonAlloc(_corners); var gone = 0f; var eye = Eye;
            for (var k = 1; k < n; k++)
            {
                var way = _corners[k] - _corners[k - 1]; var long_ = way.magnitude; if (long_ < 0.01f) continue;
                for (var s = 0.4f; s < long_ + 0.4f; s += 0.4f) { var at = _corners[k - 1] + way * Mathf.Min(1f, s / long_); var walked = gone + Mathf.Min(s, long_); if (walked > Soon) return 99f; var to = at - eye; to.y = 0f; if ((_wide || Vector3.Angle(to, _look) < InPicture) && Seen(at)) { seen = at; return walked; } }
                gone += long_;
            }
            return 99f;
        }
    }
}
