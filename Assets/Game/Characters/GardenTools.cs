using UnityEngine;

namespace Hardscope
{
    /// <summary>The Gardener's two things. The shears open as far as his hands are apart. The sack hangs in his left fist and drags over the ground behind him; when he needs both hands it lies there until he takes it up again.</summary>
    public sealed class GardenTools
    {
        const float Joint = 0.72f, Closed = 9f, Long = 0.72f, Belly = 0.24f;
        readonly Transform _shears, _half, _sack; Vector3 _end, _neck; float _angle = Closed, _both, _held = 1f; bool _known;
        public GardenTools(Transform shears, Transform half, Transform sack) { _shears = shears; _half = half; _sack = sack; }
        public void Reset() => _known = false;

        public void Apply(BodyRig rig, Transform body, bool both, float dt)
        {
            _both = Mathf.MoveTowards(_both, both ? 1f : 0f, dt / 0.16f); var left = rig[Bone.L_Hand]; var fist = left.TransformPoint(Fist(rig, true)); var size = rig.Root.lossyScale.y;
            if (_shears && _shears.gameObject.activeInHierarchy)
            {
                var want = Closed;
                if (_both > 0f)
                {
                    // Both fists lie in the plane in which the shears open.
                    var z = _shears.parent.rotation * Along(rig); var to = fist - _shears.position; var y = Vector3.Cross(z, -to); if (Vector3.Dot(y, body.up) < 0f) y = -y; if (y.sqrMagnitude > 1e-4f) _shears.rotation = Quaternion.Slerp(_shears.parent.rotation * Rest(rig), Quaternion.LookRotation(z, y), Mathf.SmoothStep(0f, 1f, _both));
                    var v = _half.parent.InverseTransformPoint(fist) - Vector3.forward * Joint; want = Mathf.Clamp(Mathf.Atan2(-v.x, -v.z) * Mathf.Rad2Deg, Closed, 100f);
                }
                else _shears.localRotation = Rest(rig);
                _angle = Mathf.Lerp(Closed, want, Mathf.SmoothStep(0f, 1f, _both)); _half.localRotation = Quaternion.Euler(0f, _angle, 0f);
            }
            if (!_sack || !_sack.gameObject.activeInHierarchy) return; var ground = body.position.y + Belly * size * 0.8f; var length = Long * size;
            if (!_known || (_end - body.position).sqrMagnitude > 16f) { _known = true; _end = fist - body.forward * length; _neck = fist; _held = 1f; }
            _held = Mathf.MoveTowards(_held, both ? 0f : 1f, dt / (both ? 0.18f : 0.35f)); var on = Mathf.SmoothStep(0f, 1f, _held); var lies = _neck; lies.y = body.position.y + 0.10f * size; if (!both) lies = Vector3.Lerp(lies, fist, on); else _neck = Vector3.Lerp(_neck, lies, 1f - Mathf.Exp(-dt * 14f)); var neck = both ? _neck : lies; if (!both && on >= 1f) _neck = neck = fist; else if (!both) _neck = Vector3.Lerp(_neck, neck, on);
            var d = _end - neck; d.y = 0f; var drop = Mathf.Clamp(neck.y - ground, -length * 0.9f, length * 0.95f); var flat = Mathf.Sqrt(length * length - drop * drop); if (d.sqrMagnitude < 1e-6f) d = -body.forward; d = d.normalized * Mathf.Min(flat, Mathf.Max(d.magnitude, flat * 0.35f)); _end = new Vector3(neck.x + d.x, neck.y - Mathf.Min(drop, Mathf.Sqrt(Mathf.Max(0f, length * length - d.sqrMagnitude))), neck.z + d.z);
            var way = (_end - neck).normalized; _sack.SetPositionAndRotation(neck, Quaternion.LookRotation(Vector3.Cross(Vector3.Cross(way, body.right).sqrMagnitude > 1e-4f ? body.right : body.forward, way), -way));
        }

        // ---- how things lie in a fist, in the hand's own space (all bones are unturned in the reference pose)
        static void Frame(BodyRig rig, bool left, out Vector3 finger, out Vector3 palm, out Vector3 along) => Frame(rig.Body.joints, left, out finger, out palm, out along);
        /// <summary>finger: where the fingers point; palm: where the palm looks; along: out of the fist on the side of the thumb.</summary>
        public static void Frame(Vector3[] j, bool left, out Vector3 finger, out Vector3 palm, out Vector3 along)
        {
            var s = left ? -1f : 1f; finger = (j[(int)(left ? Bone.L_Middle1 : Bone.R_Middle1)] - j[(int)(left ? Bone.L_Hand : Bone.R_Hand)]).normalized; var back = new Vector3(0.774f * s, 0.63f, -0.066f); back = (back - finger * Vector3.Dot(back, finger)).normalized; palm = -back; along = left ? Vector3.Cross(finger, palm) : Vector3.Cross(palm, finger);
        }
        public static Vector3 Fist(Vector3[] j, bool left) { Frame(j, left, out var f, out var p, out _); return f * 0.085f + p * 0.030f; }
        static Vector3 Fist(BodyRig rig, bool left) => Fist(rig.Body.joints, left);
        static Vector3 Along(BodyRig rig) { Frame(rig, false, out _, out _, out var a); return a; }
        static Quaternion Rest(BodyRig rig) { Frame(rig, false, out var f, out _, out var a); return Quaternion.LookRotation(a, f); }
    }
}
