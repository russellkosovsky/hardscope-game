using UnityEngine;

namespace Hardscope
{
    /// <summary>One board of a barricade. Nailed: stops the eye and splinters under fire. Worked on: bends to the hands that pull at it, until one end breaks loose and then the other. Torn off: a loose board that stays on the floor until it is nailed back.</summary>
    public class ZmPlank : MonoBehaviour
    {
        public const float ModelLength = 1.7f;
        public bool Nailed { get; private set; } = true;
        /// <summary>Whoever outside has his hands on it.</summary>
        [System.NonSerialized] public ZombieActor By;
        const float Reach = 0.3f, Carry = 0.27f; Mesh _mesh; Vector3[] _flat, _bent; float[] _along; Matrix4x4 _root; float _pull, _at, _low; bool _outward, _popped;
        Vector3 _home, _from; Quaternion _homeTurn, _fromTurn; Rigidbody _rb; Collider _box; float _start = -1f, _settle; float _floor;

        public static ZmPlank Create(ZmBarrier window, int index, Vector3 opening, float floor, System.Random rng)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var go = ZmArt.Spawn("Plank_" + (index * 7 + rng.Next(4)) % 4, window.transform, new Vector3(ModelLength, 0.16f, 0.028f)); var p = go.AddComponent<ZmPlank>();
            // Order is the order they come off: last nailed, first torn. Spread so the hole opens evenly.
            var slot = new[] { 0, 4, 2, 5, 1, 3 }[index]; var y = opening.y * (slot + 0.5f) / 6f + R(-0.02f, 0.02f);
            p._home = new Vector3(R(-0.04f, 0.04f), y, opening.z / 2f + 0.022f + (index % 2) * 0.03f); p._homeTurn = Quaternion.Euler(0, 0, R(-7f, 7f) + (index == 3 ? 11f : 0f)) * Quaternion.Euler(0, rng.Next(2) * 180f, 0);
            go.transform.localScale = new Vector3((opening.x + R(0.22f, 0.36f)) / ModelLength, R(0.92f, 1.12f), 1f); go.transform.SetLocalPositionAndRotation(p._home, p._homeTurn); p._floor = floor;
            p._box = go.GetComponentInChildren<Collider>(); if (!p._box) p._box = go.AddComponent<BoxCollider>(); p._rb = go.AddComponent<Rigidbody>(); p._rb.isKinematic = true; p._rb.mass = 4f; p.Layer(Layers.BulletClip); p.enabled = false; p._outward = index % 2 == 1; p._low = opening.y * (slot + 0.5f) / 6f; return p;
        }

        void Layer(int l) { gameObject.layer = l; _box.gameObject.layer = l; }

        // ---- under the hands of the dead. Everything here is in the space of the window: x along it, y up, z into the room.

        /// <summary>
        /// Somebody outside works on it: t seconds since he reached for it, off when it comes away, x where he stands, chest how high his shoulders are above the sill. Moves the board and says where his wrists are, which way the fingers point and where the backs of the hands look. Returns how firmly he holds it.
        /// </summary>
        public float Work(float t, float off, float x, float chest, out Vector3 left, out Vector3 right, out Vector3 fingers, out Vector3 back)
        {
            var room = transform.parent; var pop = off - 0.08f; var near = x > 0.01f ? 1f : -1f; var s = Mathf.Clamp01((t - off) / Carry); var pull = t < Reach ? 0f : t < 0.52f ? 0.05f * Up(Reach, 0.5f, t) : t < pop ? Mathf.Lerp(0.05f, 0.012f, Up(0.5f, 0.6f, t)) + 0.1f * Up(0.6f, pop, t) : 0.112f * (1f - 0.8f * Up(pop, off + 0.06f, t)); if (t > Reach && t < pop) pull += Mathf.Sin(t * 70f) * 0.004f;
            if (Nailed || _outward && s < 1f && By)
            {
                // One end first: the board swings round the nails of the other. Then it is free and comes out to him past the frame, or he throws himself at it and it goes into the room.
                var turn = t < pop ? 0f : t < off ? 13f * Up(pop, off, t) : Mathf.Lerp(13f, 62f, s * (2f - s)); if (!_outward) { turn = -1.3f * turn; pull *= 1f - 1.4f * Up(pop, off, t); } Bend(pull, x); Pose(turn * near, near, _outward ? s : 0f); if (t >= pop && !_popped) { _popped = true; Splinter(-near, 0.8f, 1.12f); }
            }
            // Over the upper edge, or round the lower one if it hangs too high for him.
            var high = _low > chest + 0.32f; var y = (high ? -0.075f : 0.075f) * transform.localScale.y; left = Held(Mathf.Clamp(x - 0.17f, -0.66f, 0.66f), y); right = Held(Mathf.Clamp(x + 0.17f, -0.66f, 0.66f), y); var lift = high ? -1f : 1f; var hold = Mathf.SmoothStep(0f, 1f, t / Reach) * (1f - Mathf.SmoothStep(0f, 1f, (t - off - (_outward ? Carry - 0.03f : 0.06f)) / 0.2f));
            var away = room.TransformVector(new Vector3(0f, lift * (0.027f + 0.14f * (1f - hold)), -0.08f - 0.16f * (1f - hold))); left = room.TransformPoint(left) + away; right = room.TransformPoint(right) + away; fingers = room.TransformDirection(new Vector3(0f, 0.05f * lift, 1f)); back = room.TransformDirection(new Vector3(0f, lift, -0.05f)); return hold;
        }
        static float Up(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        Vector3 _pivot, _shift; Quaternion _swing = Quaternion.identity;
        void Pose(float turn, float near, float s)
        {
            _swing = Quaternion.Euler(0f, 0f, near * -30f * s) * Quaternion.AngleAxis(turn, Vector3.up); _pivot = _home + _homeTurn * new Vector3((_homeTurn * Vector3.right).x > 0f ? -near : near, 0f, 0f) * (ModelLength * 0.48f * transform.localScale.x); _shift = new Vector3(near * -0.1f * s, -0.16f * s, -0.42f * s); transform.SetLocalPositionAndRotation(_pivot + _swing * (_home - _pivot) + _shift, _swing * _homeTurn);
        }
        /// <summary>A point of the board, given by where it was while it hung there quietly.</summary>
        Vector3 Held(float x, float edge) { var along = _homeTurn * Vector3.right; if (along.x < 0f) along = -along; var up = Vector3.Cross(Vector3.forward, along); var p = _home + along * ((x - _home.x) / Mathf.Max(0.5f, along.x)) + up * edge; p.z -= Bow(p.x); return _pivot + _swing * (p - _pivot) + _shift; }

        /// <summary>How far it stands out to him there: most at his hands, nothing at the nails.</summary>
        float Bow(float x) { var end = ModelLength * 0.47f * transform.localScale.x; var u = Mathf.Clamp01(x > _at ? (x - _at) / Mathf.Max(0.05f, end - _at) : (_at - x) / Mathf.Max(0.05f, end + _at)); return _pull * (1f - u * u * (3f - 2f * u)); }
        void Bend(float pull, float at)
        {
            if (Mathf.Abs(pull - _pull) < 0.0004f && Mathf.Abs(at - _at) < 0.01f) return; _pull = pull; _at = at;
            if (_flat == null) { var f = GetComponentInChildren<MeshFilter>(); if (!f || !f.sharedMesh.isReadable) return; _mesh = Instantiate(f.sharedMesh); _flat = _mesh.vertices; _bent = new Vector3[_flat.Length]; _along = new float[_flat.Length]; var own = transform.worldToLocalMatrix * f.transform.localToWorldMatrix; _root = own.inverse; for (var i = 0; i < _flat.Length; i++) _along[i] = own.MultiplyPoint3x4(_flat[i]).x; f.sharedMesh = _mesh; }
            var q = _homeTurn; var back = Quaternion.Inverse(q) * Vector3.back; var k = transform.localScale; var by = _root.MultiplyVector(new Vector3(back.x / k.x, back.y / k.y, back.z / k.z)); var right = (q * Vector3.right).x * k.x; for (var i = 0; i < _flat.Length; i++) _bent[i] = _flat[i] + by * Bow(_home.x + right * _along[i]); _mesh.SetVertices(_bent);
        }
        void Splinter(float side, float size, float pitch) { var at = transform.parent.TransformPoint(_home + _homeTurn * Vector3.right * ((_homeTurn * Vector3.right).x > 0f ? 1f : -1f) * (side * ModelLength * 0.45f * transform.localScale.x)); Services.Vfx.Dust(SurfaceType.Wood, at, transform.parent.forward, size * 0.75f); Services.Audio.PlayAt(Cues.ZmBoardBreak, at, 0.6f * size, pitch); }

        /// <summary>He was stopped: it springs back.</summary>
        public void LetGo() { By = null; if (!Nailed) return; Bend(0f, 0f); _popped = false; _swing = Quaternion.identity; _shift = Vector3.zero; transform.SetLocalPositionAndRotation(_home, _homeTurn); }
        void OnDestroy() { if (_mesh) Destroy(_mesh); }

        public void TearOff()
        {
            Nailed = false; _start = -1f; if (By && _outward) { Layer(Layers.Debris); _box.enabled = false; return; }      // he has it in his hands: Drop
            By = null; Fall(transform.parent.forward);
        }
        /// <summary>Whoever climbs in sweeps off the sill what still lies on it.</summary>
        public void Sweep() { var p = transform.localPosition; if (Nailed || By || p.y < -0.12f || Mathf.Abs(p.z) > 0.75f) return; Fall(transform.parent.forward); }
        /// <summary>Out of his hands, outside.</summary>
        public void Drop() { By = null; if (!Nailed) Fall(-transform.parent.forward); }
        void Fall(Vector3 inward)
        {
            Bend(0f, 0f); Layer(Layers.Debris); _rb.isKinematic = false; _settle = Time.time + 3.5f; enabled = true;
            _box.enabled = true; _rb.linearVelocity = inward * Random.Range(1.2f, 2.4f) + Vector3.up * Random.Range(0.6f, 1.6f) + transform.parent.right * Random.Range(-0.7f, 0.7f); _rb.angularVelocity = Random.insideUnitSphere * 5f;
        }

        public void NailUp(float delay = 0f)
        {
            Nailed = true; By = null; _popped = false; _swing = Quaternion.identity; _shift = Vector3.zero; Bend(0f, 0f); _rb.isKinematic = true; _box.enabled = true; Layer(Layers.BulletClip); _from = transform.localPosition; _fromTurn = transform.localRotation;
            // A board that ended up outside or far away comes from the floor in front of the window instead.
            if (_from.z < 0.2f || _from.sqrMagnitude > 9f) { _from = new Vector3(Random.Range(-0.5f, 0.5f), _floor + 0.05f, 1f); _fromTurn = Quaternion.Euler(90, Random.Range(0, 360), 0); }
            _start = Time.time + delay; enabled = true;
        }

        void Update()
        {
            var now = Time.time;
            if (!Nailed) { if (now > _settle) { _rb.isKinematic = true; _box.enabled = false; enabled = false; } return; }
            var t = Mathf.Clamp01((now - _start) / 0.24f); var e = t * t * (3f - 2f * t);
            var p = Vector3.Lerp(_from, _home, e); p.z += Mathf.Sin(e * Mathf.PI) * 0.25f; transform.SetLocalPositionAndRotation(p, Quaternion.Slerp(_fromTurn, _homeTurn, e));
            if (t < 1f) return;
            transform.SetLocalPositionAndRotation(_home, _homeTurn); enabled = false; Services.Audio.PlayAt(Cues.ZmBoardFix, transform.position, 1f, Random.Range(0.92f, 1.08f)); Services.Vfx.Dust(SurfaceType.Wood, transform.position, transform.parent.forward, 0.5f);
        }
    }
}
