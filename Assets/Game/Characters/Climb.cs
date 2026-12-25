using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Up an edge: the left hand and the fist with the gun go on it, the body is pulled up and leans over them, one foot steps on top, he straightens.
    /// The way itself (feet from here to there in so many seconds) belongs to whoever moves the actor; this only bends the man so that it looks like his own work. Order in a frame: Hips, then the back with Pitch, then gun and hands.
    /// </summary>
    public sealed class Climb
    {
        const float End = 1.35f; static readonly Vector3 HingeL = new(0.961f, -0.04f, 0.275f), HingeR = new(0.961f, 0.04f, -0.275f);
        Vector3 _edge, _way, _side, _to, _leftFrom, _rightFrom; Quaternion _face; float _start = -99f, _for = 1f, _shot; Quaternion _leftTurn, _rightTurn;

        /// <summary>0 to 1 on the way, up to 1.35 while he straightens, below 0 when there is no climb.</summary>
        public float T { get; private set; } = -1f;
        public bool Busy => T >= 0f;
        public Quaternion Face => _face; public Vector3 Way => _way;
        /// <summary>How much of the body belongs to the climb; of the back (degrees bent over the edge); of the left hand; of the gun.</summary>
        public float Weight => S(0f, 0.1f) * (1f - S(1f, End));
        public float Pitch => 58f * S(0f, 0.5f) * (1f - S(0.64f, 1.2f));
        public float Left => S(0f, 0.12f) * (1f - S(0.6f, 0.85f));
        public float Gun => S(0f, 0.14f) * (1f - S(0.62f, 1f)) * (1f - _shot);
        float S(float a, float b) => Mathf.SmoothStep(0f, 1f, (T - a) / (b - a));

        public void Begin(Vector3 from, Vector3 to, float seconds, BodyRig rig)
        {
            var flat = to - from; flat.y = 0f; var far = flat.magnitude; if (far < 0.05f || to.y - from.y < 0.3f) return; _way = flat / far; _side = new Vector3(_way.z, 0f, -_way.x); _face = Quaternion.LookRotation(_way); _to = to; _start = Time.time; _for = Mathf.Max(0.2f, seconds); _shot = 0f; T = 0f;
            // Where the wall is and how high its edge: what is seen, not the invisible ramps.
            var near = Mathf.Max(0.2f, far - 0.35f); for (var i = 0; i < 3; i++) if (Physics.Raycast(new Vector3(from.x, to.y - 0.08f - i * 0.14f, from.z) - _way * 0.1f, _way, out var wall, far + 0.2f, Layers.SightMask, QueryTriggerInteraction.Ignore)) near = Mathf.Min(near, wall.distance - 0.1f);
            _edge = from + _way * near; _edge.y = Physics.Raycast(new Vector3(_edge.x, to.y + 0.45f, _edge.z) + _way * 0.08f, Vector3.down, out var top, 0.9f, Layers.SightMask, QueryTriggerInteraction.Ignore) ? top.point.y : to.y;
            var l = rig[Bone.L_Foot]; var r = rig[Bone.R_Foot]; _leftFrom = l.position; _rightFrom = r.position; _leftTurn = l.rotation; _rightTurn = r.rotation;
        }
        public void Clear() { T = -1f; _start = -99f; }
        /// <summary>He fires in the middle of it: the gun comes off the edge.</summary>
        public void Shoot() { if (Busy) _shot = Mathf.Max(_shot, 0.01f); }
        public void Step(float dt) { if (T < 0f) return; T = (Time.time - _start) / _for; if (T >= End) Clear(); else if (_shot > 0f) _shot = Mathf.MoveTowards(_shot, 1f, dt / 0.08f); }

        /// <summary>Hips low enough for the arms to reach the edge, then a deep knee; feet: one pushes off and trails, the other goes up the wall and steps on top.</summary>
        public void Hips(BodyRig rig, float ground)
        {
            var w = Weight; var size = rig.Root.localScale.x; var hips = rig[Bone.Hips]; var lean = Pitch * Mathf.Deg2Rad; var at = hips.position; const float arm = 0.49f;
            var up = at.y + 0.62f * size * Mathf.Cos(lean) - _edge.y - 0.05f; var ahead = Vector3.Dot(_edge - at, _way) - (0.4f * Mathf.Sin(lean) + 0.04f) * size; var reach = arm * size; var low = Mathf.Max(0f, up - Mathf.Sqrt(Mathf.Max(0f, reach * reach - ahead * ahead))) * Left; low = Mathf.Clamp(Mathf.Max(low, 0.34f * size * S(0.45f, 0.7f) * (1f - S(0.85f, End))), 0f, 0.66f * size);
            hips.SetPositionAndRotation(at + (Vector3.down * low - _way * (0.05f * Left)) * w, Quaternion.Slerp(hips.rotation, _face * Quaternion.Euler(Pitch * 0.45f, 0f, 0f), w)); at = hips.position;

            var l = rig[Bone.L_Foot]; var r = rig[Bone.R_Foot]; var ankle = 0.085f * size;
            // Right: off the ground, against the wall, over the edge and on top, where it stays until he stands.
            var face = _edge - _way * 0.13f + _side * 0.13f + Vector3.down * 0.42f; var on = _edge + _way * 0.17f + _side * 0.12f; on.y = Mathf.Max(_edge.y, _to.y) + ankle; if (face.y < _rightFrom.y) face.y = _rightFrom.y + 0.05f;
            var a = S(0.1f, 0.34f); var b = S(0.4f, 0.62f); var p = Vector3.Lerp(_rightFrom, face, a); p = new Vector3(Mathf.Lerp(p.x, on.x, b), Mathf.Lerp(p.y, on.y, S(0.36f, 0.54f)) + 0.1f * Mathf.Sin(b * Mathf.PI), Mathf.Lerp(p.z, on.z, b)); var q = Quaternion.Slerp(Quaternion.Slerp(_rightTurn, _face * Quaternion.Euler(-28f, 0f, 0f), a), _face, b);
            Foot(rig, Bone.R_Thigh, r, p, q, w * (1f - S(0.95f, 1.3f)), HingeR, 0.7f);
            // Left: pushes off, hangs with the toes down, trails behind until the knee is over the edge, and comes after.
            var hang = at + (Vector3.down * 0.78f - _way * 0.16f - _side * 0.1f) * size; if (hang.y < ground + ankle) hang.y = ground + ankle; var stand = _to - _side * 0.13f + _way * 0.02f; stand.y += ankle; a = S(0.12f, 0.32f); b = S(0.7f, 1f); p = Vector3.Lerp(Vector3.Lerp(_leftFrom, hang, a), _edge - _way * 0.4f - _side * 0.12f + Vector3.up * 0.02f, S(0.36f, 0.6f)); p = new Vector3(Mathf.Lerp(p.x, stand.x, b), Mathf.Lerp(p.y, stand.y, b) + 0.12f * Mathf.Sin(b * Mathf.PI), Mathf.Lerp(p.z, stand.z, b)); q = Quaternion.Slerp(Quaternion.Slerp(_leftTurn, _face * Quaternion.Euler(48f, 0f, 0f), a), _face, b);
            Foot(rig, Bone.L_Thigh, l, p, q, w * (1f - S(0.95f, 1.3f)), HingeL, 0.45f);
        }
        void Foot(BodyRig rig, Bone thigh, Transform foot, Vector3 to, Quaternion turn, float w, Vector3 hinge, float ahead)
        {
            var a = rig[thigh]; var was = foot.rotation; Limb.Reach(a, rig[thigh + 1], foot, Vector3.Lerp(foot.position, to, w), a.position + _way * ahead + Vector3.up * 0.1f, hinge); foot.rotation = Quaternion.Slerp(was, turn, w);
        }

        /// <summary>The gun lies on its side on the edge under the right fist.</summary>
        public void Lay(ref Vector3 pos, ref Quaternion rot) { var w = Gun; pos = Vector3.Lerp(pos, _edge + _side * 0.2f + _way * 0.05f + Vector3.up * 0.06f, w); rot = Quaternion.Slerp(rot, _face * Quaternion.Euler(-5f, -20f, 78f), w); }
        /// <summary>The left palm lies flat on it.</summary>
        public void Palm(ref Vector3 p, ref Quaternion q) { var w = Left; p = Vector3.Lerp(p, _edge - _side * 0.21f - _way * 0.015f + Vector3.up * 0.045f, w); q = Quaternion.Slerp(q, _face * Quaternion.LookRotation(new Vector3(-0.12f, -0.1f, 1f), Vector3.up), w); }
        /// <summary>Elbows go out and back when he presses himself up.</summary>
        public Vector3 Elbow(Vector3 pole, float side) => Vector3.Lerp(pole, _face * new Vector3(0.42f * side, -0.1f, -0.45f), Weight * (1f - S(0.7f, 1f)));
    }
}
