using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What a boss leaves where he fell. A thing with a blade is driven into the ground, he holds on to it for a breath, and it stands there when he lies beside it. A tray falls out of his hand, rolls away on its edge, runs out in ever smaller circles and rings until it lies flat.
    /// It stays, long after the body has gone, until he comes again.
    /// </summary>
    public sealed class Keepsake : MonoBehaviour
    {
        /// <summary>The tray: seconds from the first touch of the floor until it lies, as long as its sound (WhCues.TrayKnocked).</summary>
        const float Rings = 2.35f, Rolls = 0.52f, Fast = 1.9f, Steep = 58f;
        /// <summary>Seconds until the blade is in the ground, and how deep.</summary>
        const float Drives = 0.24f, Deep = 0.22f;
        enum Does { Lies, Drives, Falls, Rolls }

        Transform _turn; Does _does; float _t, _radius, _long, _size, _heading, _tilt, _roll, _drop, _quiver, _speed; Vector3 _from, _to, _drift; Quaternion _was, _stands; bool _loud;

        /// <summary>A copy of the thing for its life on the ground.</summary>
        public static Keepsake Of(Transform thing, Transform parent)
        {
            var k = new GameObject("Left_" + thing.name).AddComponent<Keepsake>(); k.transform.SetParent(parent, false); k._turn = new GameObject("Turn").transform; k._turn.SetParent(k.transform, false); var back = thing.worldToLocalMatrix; k._size = thing.lossyScale.y;
            foreach (var f in thing.GetComponentsInChildren<MeshFilter>(true))
            {
                var g = new GameObject(f.name) { layer = f.gameObject.layer }; g.transform.SetParent(k._turn, false); var m = back * f.transform.localToWorldMatrix; g.transform.SetLocalPositionAndRotation(m.GetPosition(), m.rotation); g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterial = f.GetComponent<MeshRenderer>().sharedMaterial;
                var b = f.sharedMesh.bounds; k._radius = Mathf.Max(k._radius, b.max.x * k._size); for (var c = 0; c < 8; c++) k._long = Mathf.Max(k._long, m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) * 2 - 1, (c & 2) - 1, (c & 4) / 2 - 1))).z * k._size);
            }
            k._turn.localScale = Vector3.one * k._size; k.gameObject.SetActive(false); return k;
        }
        public void Hide() => gameObject.SetActive(false);
        /// <summary>A place on the shaft of what stands in the ground, so many metres above it; while it is still on its way: its grip.</summary>
        public Vector3 Shaft(float up) { var axis = _stands * Vector3.back; var there = _to + axis * (Mathf.Min(up / Mathf.Max(0.3f, axis.y), _long - Deep)); return _does == Does.Drives ? Vector3.Lerp(transform.position, there, _t / Drives) : there; }

        void Take(Transform thing) { transform.SetPositionAndRotation(thing.position, thing.rotation); _turn.localRotation = Quaternion.identity; _turn.localPosition = Vector3.zero; _from = thing.position; _was = thing.rotation; _t = _quiver = 0f; _stands = default; _loud = false; gameObject.SetActive(true); }

        // ---- a blade: its grip at the origin, it points along z
        /// <summary>From where it is now into the ground there, the grip leaning a little that way.</summary>
        public void Drive(Transform thing, Vector3 ground, Vector3 lean)
        {
            Take(thing); _does = Does.Drives; _to = ground; var axis = (Vector3.down - lean.normalized * 0.14f).normalized; _stands = Quaternion.LookRotation(axis, Vector3.Cross(Vector3.Cross(axis, thing.up).sqrMagnitude > 0.01f ? Vector3.Cross(axis, thing.up) : thing.right, axis)); _drift = ground - axis * (_long - Deep);
        }
        /// <summary>Somebody lets go of it.</summary>
        public void Shudder() => _quiver = 1f;

        // ---- the tray: its face along z
        public void Drop(Transform thing, Vector3 push)
        {
            Take(thing); _does = Does.Falls; _drop = 0f; push.y = 0f; _drift = Vector3.ClampMagnitude(push, 0.9f); if (_drift.sqrMagnitude < 0.09f) _drift = thing.forward * 0.4f; _drift.y = 0f; _heading = Mathf.Atan2(_drift.x, _drift.z); _tilt = 84f; _roll = 0f;
        }

        void Update()
        {
            var dt = Time.deltaTime; if (dt <= 0f) return; _t += dt;
            switch (_does)
            {
                case Does.Drives:
                    var u = Mathf.Clamp01(_t / Drives); var k = u * u; transform.SetPositionAndRotation(Vector3.Lerp(_from, _drift, k) + Vector3.up * (0.16f * Mathf.Sin(Mathf.PI * u) * (1f - u)), Quaternion.Slerp(_was, _stands, Mathf.SmoothStep(0f, 1f, u * 1.25f))); if (u < 1f) return;
                    _does = Does.Lies; _quiver = 1f; _t = 0f; Services.Audio.PlayAt(WhCues.GardenerGround, _to); Services.Vfx.Dust(Floor(_to, out var f) ? Surface.Of(f.collider) : SurfaceType.Dirt, _to, Vector3.up, 1.5f); Services.Vfx.Shake(_to, 0.3f, 12f); return;
                case Does.Lies: if (_quiver <= 0f || _stands == default) return; _quiver = Mathf.Max(0f, _quiver - dt / 0.7f); var q = Quaternion.AngleAxis(2.2f * _quiver * _quiver * Mathf.Sin(_t * 58f), _stands * Vector3.right); transform.SetPositionAndRotation(_to + q * (_drift - _to), q * _stands); return;
                case Does.Falls: Fall(dt); return;
                case Does.Rolls: Roll(dt); return;
            }
        }
        static bool Floor(Vector3 p, out RaycastHit h) => Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out h, 6f, StepEdges.Mask, QueryTriggerInteraction.Ignore);

        /// <summary>Out of his hand, over onto its edge.</summary>
        void Fall(float dt)
        {
            _drop += 9.81f * dt; var p = transform.position + _drift * dt + Vector3.down * (_drop * dt); if (Hits(transform.position, _drift.normalized, _drift.magnitude * dt, out _)) { p.x = transform.position.x; p.z = transform.position.z; _drift = Vector3.zero; }
            var (up, turn) = Edge(); var y = Floor(p, out var h) ? h.point.y : p.y - 1f; transform.SetPositionAndRotation(p, Quaternion.Slerp(_was, turn, Mathf.SmoothStep(0f, 1f, _t / 0.3f))); if (p.y > y + up) return;
            p.y = y + up; transform.position = p; _was = turn; if (_drop > 1.2f && !_loud) { _loud = true; Services.Audio.PlayAt(WhCues.TrayKnocked, p, 1f, 1f, transform); Services.Vfx.Impact(SurfaceType.Metal, new Vector3(p.x, y, p.z), Vector3.up, _drift, 0.7f); } if (_does == Does.Falls) { _does = Does.Rolls; _t = 0f; _speed = Fast; _drop = 0f; }
        }
        /// <summary>How high its middle is over the floor, and how it stands, from heading, tilt (90: on its edge, 0: flat, face up) and what it has rolled.</summary>
        (float up, Quaternion turn) Edge()
        {
            var way = new Vector3(Mathf.Sin(_heading), 0f, Mathf.Cos(_heading)); var side = Vector3.Cross(Vector3.up, way); var a = _tilt * Mathf.Deg2Rad; var face = Vector3.up * Mathf.Cos(a) - side * Mathf.Sin(a); var high = Vector3.up * Mathf.Sin(a) + side * Mathf.Cos(a); return (_radius * Mathf.Sin(a), Quaternion.LookRotation(face, high) * Quaternion.AngleAxis(_roll, Vector3.forward));
        }

        /// <summary>Slower and more and more aslant, so its circles close; then it only wobbles round its rim, faster the flatter it lies, as a coin does.</summary>
        void Roll(float dt)
        {
            var s = Mathf.Clamp01(_t / Rings); var rolls = Mathf.Clamp01(s / Rolls); _tilt = s < Rolls ? Mathf.Lerp(84f, Steep, rolls * rolls) : Steep * Mathf.Pow(Mathf.Max(0f, 1f - (s - Rolls) / (1f - Rolls)), 0.55f); var sin = Mathf.Max(0.012f, Mathf.Sin(_tilt * Mathf.Deg2Rad)); var wobble = Mathf.Sqrt(4f * 9.81f / (_radius * sin));
            var v = _speed * (1f - rolls); var turns = Mathf.Lerp(0.7f, wobble, rolls * rolls * rolls); _heading += turns * dt; _roll -= (v / _radius + turns * Mathf.Cos(_tilt * Mathf.Deg2Rad)) * dt * Mathf.Rad2Deg; var way = new Vector3(Mathf.Sin(_heading), 0f, Mathf.Cos(_heading)); var p = transform.position;
            if (v > 0.05f) { if (Hits(p, way, v * dt + _radius * 0.9f, out var wall)) { var back = Vector3.Reflect(way, new Vector3(wall.normal.x, 0f, wall.normal.z).normalized); _heading = Mathf.Atan2(back.x, back.z); _speed *= 0.6f; Services.Audio.PlayAt(WhCues.TrayBlock, p, 0.5f, 0.85f); } else p += way * (v * dt); }
            // Over the edge of a step it falls, and rolls on below.
            var (up, turn) = Edge(); var y = Floor(p, out var h) ? h.point.y + up : p.y; if (p.y > y + 0.02f) { _drop += 9.81f * dt; p.y = Mathf.Max(y, p.y - _drop * dt); } else { _drop = 0f; p.y = y; } transform.SetPositionAndRotation(p, turn); if (s >= 1f && _drop <= 0f) { _does = Does.Lies; transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.up, turn * Vector3.up)); }
        }
        static bool Hits(Vector3 p, Vector3 way, float far, out RaycastHit h) => Physics.SphereCast(p, 0.08f, way, out h, far, Layers.SightMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.6f;
    }
}
