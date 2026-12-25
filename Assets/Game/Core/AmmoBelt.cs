using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The belt of a machine gun in the player's hands. Every shot draws it on by exactly one round, out of the box, over the edge of the feed tray and into the gun. Between the two it hangs by its own weight:
    /// tight while it runs, slack when the trigger is let go, thrown about when the gun is. Its line is wherever the playing clip holds the rounds, so a reload still lifts it out and lays a new one in.
    /// Call Shot when the gun fires, and Tick after the clips, once the gun stands where it will be drawn. Places along the belt are counted in rounds: 0 deep in the box, 8 under the cover, 9 gone. No allocation after construction.
    /// </summary>
    public sealed class AmmoBelt
    {
        const int Line = 9, Nodes = 24; const float Rim = 1.7f, Lip = 7.1f, Apart = (Lip + 1f) / (Nodes - 1);   // rounds the clips know; free between the mouth of the box and the edge of the tray
        struct Node { public Vector3 At, Across, Way; public float Was, Now, Tilt; }

        readonly Transform[] _rounds; readonly Transform _box, _lid; readonly Vector3 _out, _along, _hinge; readonly float _unit, _side, _pitch;
        readonly Vector3[] _p = new Vector3[Line + 2]; readonly Quaternion[] _q = new Quaternion[Line + 2]; readonly Node[] _n = new Node[Nodes];
        float _want, _late, _given, _giving, _now, _start = -9f, _last = -9f, _takes = 0.1f, _pulse = 0.55f, _free = 1f, _rattle; bool _fresh; Vector3 _at, _speed; Spring3 _sway, _shake, _cover;

        /// <summary>How many rounds have gone through since the belt was laid in, the one on its way in parts.</summary>
        public float Fed { get; private set; }

        /// <summary>The belt of this gun, or null if it has none. The gun must stand in its idle pose.</summary>
        public static AmmoBelt Of(ViewmodelRig rig)
        {
            var all = rig.GetComponentsInChildren<Transform>(true); Transform Part(string n) { foreach (var t in all) if (t.name == n) return t; return null; }
            var n = 0; while (Part("gun_bullet" + n)) n++; if (n < Line || Part("gun_bullet0").parent is not { name: "gun_mag" }) return null;
            var rounds = new Transform[n]; for (var k = 0; k < n; k++) rounds[k] = Part("gun_bullet" + k); return new AmmoBelt(rig.transform, rounds, Part("gun_lid"));
        }

        AmmoBelt(Transform gun, Transform[] rounds, Transform lid)
        {
            _rounds = rounds; _box = rounds[0].parent; _lid = lid; _unit = 1f / _box.lossyScale.x; _out = _box.InverseTransformDirection(-gun.right); _along = _box.InverseTransformDirection(gun.forward); if (lid) _hinge = lid.InverseTransformDirection(gun.right);
            Read(); _pitch = (_p[6] - _p[4]).magnitude * 0.5f; _side = Mathf.Sign(Vector3.Dot(Vector3.Cross(_p[6] - _p[4], _along), _out)); _at = _box.position;
        }

        /// <summary>The gun has fired. interval: seconds to the next shot if the trigger is held.</summary>
        public void Shot(float interval)
        {
            if (_want >= 900f) { _want -= 900f; _given -= 900f; }
            _late += _want - Run(); _want++; _start = _now; _takes = 1.15f * Mathf.Clamp(Mathf.Min(interval, _now - _last), 0.05f, 0.12f); _last = _now; float a = Noise(1), b = Noise(2), c = Noise(3);
            _shake.Kick(new Vector3(0.3f * a + 0.1f * Mathf.Sign(a), 0.22f * b, 0f)); _rattle = Mathf.Min(1.2f, _rattle + 0.55f); _cover.Kick(new Vector3(150f + 45f * c, 0f, 0f));
        }
        /// <summary>A new box is in the hand. Until the reload is over the belt shows what it will hold.</summary>
        public void Renew() { _fresh = true; _want = _late = _given = _giving = 0f; _start = -9f; }

        float Noise(int n) { var x = Mathf.Sin((_want + n * 37f) * 12.9898f) * 43758.547f; return (x - Mathf.Floor(x)) * 2f - 1f; }
        /// <summary>One round per shot, a little slower than the gun so that it is never at rest while the trigger is held, and never more than half a round from one picture to the next, or it would seem to stand still or run backwards.</summary>
        float Run() { var x = Mathf.Min(1f, (_now - _start) / _takes); return _want - 1f + x - _pulse * Mathf.Sin(2f * Mathf.PI * x) / (2f * Mathf.PI) - _late; }

        /// <summary>left: rounds in the gun. loaded: rounds in it once the running reload is done. handled: hands are at the belt, only the clip moves it.</summary>
        public void Tick(float dt, int left, int loaded, bool handled)
        {
            if (!handled) _fresh = false; if (_fresh) left = loaded;
            _now += dt; _late *= Mathf.Pow(0.5f, dt / 0.025f); _pulse = 0.55f * Mathf.Clamp01(1.67f - 4f * dt / _takes); var fed = Fed = Run(); _free = Smooth.Damp(_free, handled ? 0f : 1f, 0.045f, dt); _rattle *= Mathf.Pow(0.5f, dt / 0.06f);

            // The box gives the belt out a little late, so it is pulled tight, and goes on giving when the gun stops, so it falls slack.
            const float w = 2f * Mathf.PI * 4.4f; for (var i = 0; i < 4; i++) { var h = Mathf.Min(dt, 0.1f) / 4f; _giving += (w * w * (fed - _given) - 0.6f * w * _giving) * h; _given += _giving * h; }
            if (_given < fed - 0.38f) { _given = fed - 0.38f; _giving = Mathf.Max(0f, _giving); } else if (_given > fed + 0.6f) { _given = fed + 0.6f; _giving = Mathf.Min(0f, _giving); }

            // What the gun does the belt does later, and it hangs to the side the gun is leaned to.
            var at = _box.position; if (dt > 0f && (at - _at).sqrMagnitude < 1f) { var speed = (at - _at) / dt; var push = _box.InverseTransformDirection(Vector3.ClampMagnitude(_speed - speed, 6f)); _speed = speed; _sway.Kick(new Vector3(Vector3.Dot(push, _out) * 0.22f, Vector3.Dot(push, _along) * 0.1f, 0f)); } _at = at;
            _sway.Step(new Vector3(-0.012f * _box.TransformDirection(_out).y, 0f, 0f), 3.8f, 0.2f, dt); _shake.Step(Vector3.zero, 12.5f, 0.2f, dt);
            if (_lid) { _cover.Step(Vector3.zero, 21f, 0.16f, dt); _lid.localRotation *= Quaternion.AngleAxis(Mathf.Max(-0.12f, _cover.Value.x) * _free, _hinge); }

            Read(); Bend(8f - (left - 1) - (_want - fed)); var n = _rounds.Length;
            for (var j = 0; j < n; j++)
            {
                // Each body is one round after another: gone into the gun, it comes back as a new one at the bottom of the box.
                var first = Line - 1 - j; var round = first + n * (Mathf.Floor((fed - 0.999f - first) / n) + 1f); var u = Line - 1 - (round - fed); Vector3 p; Quaternion q; Vector3 turn;
                if (u >= Lip) { p = At(u, out q); turn = Vector3.zero; }
                else
                {
                    // The belt keeps its length: what the slack takes comes out of the box.
                    var x = (Lip - u) / Apart; var i = Mathf.Min((int)x, Nodes - 2); var along = Mathf.Lerp(_n[i].Was, _n[i + 1].Was, x - i); i = 0; while (i < Nodes - 2 && _n[i + 1].Now < along) i++;
                    ref var a = ref _n[i]; ref var b = ref _n[i + 1]; var t = Mathf.Clamp01((along - a.Now) / Mathf.Max(1e-6f, b.Now - a.Now)); p = Vector3.LerpUnclamped(a.At, b.At, t); At(Lip - (i + t) * Apart, out q);
                    var loose = _rattle * _free * Mathf.Clamp01(u - 0.6f); turn = _along * Mathf.Lerp(a.Tilt, b.Tilt, t) + a.Across * (3.2f * loose * Mathf.Sin(_now * 82f + round * 2.4f)) + a.Way * (2.4f * loose * Mathf.Sin(_now * 100f + round * 4.1f));
                }
                var angle = turn.magnitude; if (angle > 1e-4f) q = Quaternion.AngleAxis(angle, turn / angle) * q; var body = _rounds[j]; body.SetLocalPositionAndRotation(p, q); body.localScale = round < _want + left ? Vector3.one : Vector3.zero;
            }
        }

        /// <summary>Where the clip holds the rounds now, with one more place below them and one further into the gun.</summary>
        void Read()
        {
            for (var k = 0; k < Line; k++) { _p[k + 1] = _rounds[k].localPosition; _q[k + 1] = _rounds[k].localRotation; }
            _p[0] = 2f * _p[1] - _p[2]; _q[0] = _q[1]; var over = _q[Line] * Quaternion.Inverse(_q[Line - 1]); _p[Line + 1] = _p[Line] + over * (_p[Line] - _p[Line - 1]); _q[Line + 1] = over * _q[Line];
        }

        Vector3 At(float u, out Quaternion q)
        {
            var x = Mathf.Clamp(u + 1f, 0f, Line + 0.9999f); var i = (int)x; var t = x - i; Vector3 b = _p[i], c = _p[i + 1], a = i > 0 ? _p[i - 1] : 2f * b - c, d = i < Line ? _p[i + 2] : 2f * c - b; q = Quaternion.LerpUnclamped(_q[i], _q[i + 1], t);
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        /// <summary>Lays the free part from the tray down into the box: out by its slack, its swing and its shaking. Once the last round (at place end) has left the box, the tail hangs from the tray and whips.</summary>
        void Bend(float end)
        {
            var tail = Mathf.SmoothStep(0f, 1f, (end - Rim + 0.6f) / 1.2f); var slack = Mathf.Clamp(_given - Fed, -0.38f, 0.6f); var belly = Mathf.Sqrt(Mathf.Max(0f, 144f + 430f * slack)) - 12f; var mm = 0.001f * _unit * _free;
            float swing = Soft(_sway.Value.x * 1000f, 11f), back = Soft(_sway.Value.y * 1000f, 4f), shake = Soft(_shake.Value.x * 1000f, 5f), jerk = Soft(_shake.Value.y * 1000f, 4f);
            for (var i = 0; i < Nodes; i++) { ref var n = ref _n[i]; n.At = At(Lip - i * Apart, out _); }
            for (var i = 0; i < Nodes; i++)
            {
                ref var n = ref _n[i]; var way = (i > 0 ? _n[i - 1].Way : n.At) - (i < Nodes - 1 ? _n[i + 1].At : n.At); n.Way = n.At;   // Way keeps the unbent place until everybody has read it
                n.Was = i == 0 ? 0f : _n[i - 1].Was + (n.At - _n[i - 1].Way).magnitude; way = way.normalized; n.Across = Vector3.Cross(way, _along) * _side;
                var u = Lip - i * Apart; var x = Mathf.Clamp01((Lip - u) / (Lip - Rim)); var arch = Mathf.Sin(Mathf.PI * x); var pinned = arch * Mathf.Sqrt(Mathf.Max(0f, arch)); var wave = Mathf.Sin(2f * Mathf.PI * x) * arch; var hang = Mathf.Max(0f, Lip - u) / Mathf.Max(0.5f, Lip - Mathf.Max(end, Rim));
                var outward = Mathf.Lerp((belly + swing) * pinned + shake * wave, (swing * 1.4f + shake) * hang, tail); n.At += n.Across * (outward * mm) + _along * (Mathf.Lerp((back + jerk) * pinned, (back * 1.5f + jerk) * hang, tail) * mm);
            }
            for (var i = 0; i < Nodes; i++)
            {
                ref var n = ref _n[i]; var from = i > 0 ? i - 1 : i; var to = i < Nodes - 1 ? i + 1 : i; n.Now = i == 0 ? 0f : _n[i - 1].Now + (n.At - _n[i - 1].At).magnitude;
                n.Tilt = Mathf.Asin(Mathf.Clamp(Vector3.Dot(_along, Vector3.Cross((_n[from].Way - _n[to].Way).normalized, (_n[from].At - _n[to].At).normalized)), -1f, 1f)) * Mathf.Rad2Deg;
            }
            for (var i = 0; i < Nodes; i++) { ref var n = ref _n[i]; n.Way = Vector3.Cross(_along, n.Across) * _side; }
        }
        static float Soft(float x, float most) => x / (1f + Mathf.Abs(x) / most);
    }
}
