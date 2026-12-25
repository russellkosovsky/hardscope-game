using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// How a dead man may lie. Keeps the doll in numbers (where each part hangs on its parent, the shapes around them), so that a pose can be looked at, mended and tried out before anybody sees it:
    /// hips and chest within a hand's breadth of what is under them, not steep, not folded; joints inside their limits, no arm or leg in the ground, none that points into the air.
    /// </summary>
    sealed class Repose
    {
        const float Hand = 0.08f, Paw = 0.14f; const int World = StepEdges.Mask, Trunk = 2; const float Lift = 0.25f, Far = 1.5f, Skin = 0.015f; static readonly Collider[] Near = new Collider[24];
        /// <summary>Bone: a hand or a foot. Physics takes it for one piece with the forearm or the calf, but on the ground its joint gives way (Bow).</summary>
        struct Shape { public int Part; public bool Box, Lost; public Vector3 At, Half, Joint; public Quaternion Turn, Bow, Own; public float Radius, Core; public Transform Bone; }
        public struct Limit { public float Lo, Hi, Y, Z; }
        /// <summary>How far hips and chest could still fall (and how far they may: a hound can lie on its legs), how steep the trunk stands on the ground under it (degrees, below 0: head down), how far it is folded over the legs (180 = stretched), and the way it points.</summary>
        public struct Look
        {
            public float Hips, Chest, Steep, Fold, High; public Vector3 Along;
            public bool Right => Hips < High && Chest < High && Mathf.Abs(Steep) < 38f && Fold > 75f;
            /// <summary>So wrong that waiting will not mend it.</summary>
            public bool Gross => Hips > 0.2f || Chest > 0.24f || Mathf.Abs(Steep) > 45f || Fold < 60f;
        }

        readonly Ragdoll _r; readonly int[] _parent; readonly Shape[] _s; readonly Vector3[] _off, _gap, _p, _keptP; readonly Quaternion[] _space, _from, _to, _q, _kept, _keptBow; readonly bool _man; Vector3 _fromAt, _toAt; Quaternion _fromTurn; int _try; bool _found;

        public Repose(Ragdoll r, int[] parent, Quaternion[] space)
        {
            _r = r; _parent = parent; _space = space; var n = r.bodies.Length; _man = n == Ragdoll.ManParts; _p = new Vector3[n]; _q = new Quaternion[n]; _off = new Vector3[n]; _gap = new Vector3[n]; _from = new Quaternion[n]; _to = new Quaternion[n]; _keptP = new Vector3[n]; _kept = new Quaternion[n]; _s = new Shape[r.colliders.Length]; _keptBow = new Quaternion[_s.Length];
            for (var c = 0; c < _s.Length; c++) { ref var s = ref _s[c]; s.Part = System.Array.IndexOf(r.bodies, r.colliders[c].GetComponentInParent<Rigidbody>(true)); s.Box = r.colliders[c] is BoxCollider; var bone = r.colliders[c].transform.parent; s.Bone = bone == r.bodies[s.Part].transform ? null : bone; }
        }

        /// <summary>At the moment of death, while the joints are still whole: the proportions of this body, and which limbs it still has.</summary>
        public void Measure()
        {
            for (var i = 0; i < _p.Length; i++) { _r.bodies[i].transform.GetPositionAndRotation(out _p[i], out _q[i]); if (i > 0) _off[i] = Quaternion.Inverse(_q[_parent[i]]) * (_p[i] - _p[_parent[i]]); }
            for (var c = 0; c < _s.Length; c++)
            {
                ref var s = ref _s[c]; var t = _r.colliders[c].transform; var back = Quaternion.Inverse(_q[s.Part]); var k = t.lossyScale.x; s.Turn = back * t.rotation; s.Bow = Quaternion.identity; s.Lost = _r.Lost(c); if (s.Bone) { s.Joint = back * (s.Bone.position - _p[s.Part]); s.Own = s.Bone.localRotation; }
                if (_r.colliders[c] is BoxCollider b) s.Half = b.size * (0.5f * k); else { var o = (CapsuleCollider)_r.colliders[c]; s.Radius = o.radius * k; s.Core = Mathf.Max(0f, o.height * 0.5f - o.radius) * k; } s.At = back * (t.TransformPoint(Centre(c)) - _p[s.Part]);
            }
        }
        Vector3 Centre(int c) => _s[c].Box ? ((BoxCollider)_r.colliders[c]).center : ((CapsuleCollider)_r.colliders[c]).center;

        /// <summary>The pose physics has now.</summary>
        void Read() { for (var i = 0; i < _p.Length; i++) { _p[i] = _r.bodies[i].position; _q[i] = _r.bodies[i].rotation; } }
        /// <summary>Hangs every part on its parent again, without a gap.</summary>
        void Join() { for (var i = 1; i < _p.Length; i++) _p[i] = _p[_parent[i]] + _q[_parent[i]] * _off[i]; }
        void Move(Vector3 by) { for (var i = 0; i < _p.Length; i++) _p[i] += by; }
        /// <summary>Turns part i and everything that hangs on it.</summary>
        void Turn(int i, Quaternion q) { _q[i] = q * _q[i]; for (var k = i + 1; k < _q.Length; k++) if (Hangs(k, i)) _q[k] = q * _q[k]; Join(); }
        bool Hangs(int k, int on) { while (k > on) k = _parent[k]; return k == on; }
        Vector3 Middle(in Shape s) => _p[s.Part] + _q[s.Part] * (s.Bone ? s.Joint + s.Bow * (s.At - s.Joint) : s.At);
        Quaternion Facing(in Shape s) => _q[s.Part] * s.Bow * s.Turn;
        Vector3 Root(in Shape s) => s.Bone ? _p[s.Part] + _q[s.Part] * s.Joint : _p[s.Part];
        /// <summary>The end of a limb that is farther from its joint.</summary>
        Vector3 End(in Shape s) { var at = Middle(s); if (s.Box) return at; var half = Facing(s) * new Vector3(0, s.Core, 0); return at + (Vector3.Dot(half, at - Root(s)) > 0f ? half : -half); }

        // ------------------------------------------------------------ looking
        /// <summary>How far this shape could fall before something stopped it.</summary>
        float Gap(int c)
        {
            ref var s = ref _s[c]; var q = Facing(s); var at = Middle(s) + Vector3.up * Lift; RaycastHit h; if (s.Box) return Physics.BoxCast(at, s.Half, Vector3.down, out h, q, Lift + Far, World, QueryTriggerInteraction.Ignore) ? h.distance - Lift : Far;
            var half = q * new Vector3(0, s.Core, 0); return Physics.CapsuleCast(at + half, at - half, s.Radius, Vector3.down, out h, Lift + Far, World, QueryTriggerInteraction.Ignore) ? h.distance - Lift : Far;
        }
        /// <summary>Looks at the trunk as it is now: three casts, cheap enough to ask while he still moves.</summary>
        public Look Now() { Read(); return Judge(); }
        Look Judge()
        {
            var hip = Middle(_s[0]); var l = new Look { Hips = Gap(0), Chest = Gap(Trunk), Along = Middle(_s[Trunk]) - hip, Fold = 180f, High = _man ? Hand : Paw }; var n = Physics.Raycast(hip + Vector3.up * 0.1f, Vector3.down, out var h, 1f, World, QueryTriggerInteraction.Ignore) && h.normal.y > 0.6f ? h.normal : Vector3.up;
            l.Steep = 90f - Vector3.Angle(l.Along, n); if (_man) l.Fold = Vector3.Angle(l.Along, _p[Ragdoll.Legs + 1] + _p[Ragdoll.Legs + 3] - _p[Ragdoll.Legs] - _p[Ragdoll.Legs + 2]); return l;
        }
        /// <summary>Where a shape is inside something: which way out and how far. A limb that has gone right through the skin of the ground is found by the line from its joint, or, if that is under it too, from above (unless there is an underside between: he lies under a table).</summary>
        bool Inside(int c, out Vector3 way, out float deep)
        {
            ref var s = ref _s[c]; var q = Facing(s); var at = Middle(s); var half = q * new Vector3(0, s.Core, 0); var n = s.Box ? Physics.OverlapBoxNonAlloc(at, s.Half, Near, q, World, QueryTriggerInteraction.Ignore) : Physics.OverlapCapsuleNonAlloc(at + half, at - half, s.Radius, Near, World, QueryTriggerInteraction.Ignore);
            way = Vector3.up; deep = 0f; var origin = at - q * (Centre(c) * _r.colliders[c].transform.lossyScale.x); for (var i = 0; i < n; i++) if (Physics.ComputePenetration(_r.colliders[c], origin, q, Near[i], Near[i].transform.position, Near[i].transform.rotation, out var w, out var d) && d > deep) { deep = d; way = w; }
            if (s.Box || s.Part <= Trunk) return deep > 0.01f; var end = End(s); if (!Physics.Linecast(_p[s.Part], end, out var h, World, QueryTriggerInteraction.Ignore) && (!Physics.Raycast(end + Vector3.up * 0.4f, Vector3.down, out h, 0.4f, World, QueryTriggerInteraction.Ignore) || h.normal.y < 0.5f || Physics.Raycast(end, Vector3.up, h.point.y - end.y - 0.001f, World, QueryTriggerInteraction.Ignore))) return deep > 0.01f;
            var down = Vector3.Dot(h.point - end, h.normal) + s.Radius; if (down > deep) { deep = down; way = h.normal; } return deep > 0.01f;
        }

        // ------------------------------------------------------------ mending
        /// <summary>Joints inside their limits. The numbers are Unity's: the parent as seen from the bone.</summary>
        void Clamp(Limit[] limits)
        {
            for (var i = 1; i < _q.Length; i++)
            {
                var sp = _space[i - 1]; var l = limits[i - 1]; var q = Quaternion.Inverse(sp) * (Quaternion.Inverse(_q[i]) * _q[_parent[i]]) * sp; if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); var x = 2f * Mathf.Atan2(q.x, q.w) * Mathf.Rad2Deg; var s = q * Quaternion.Inverse(Quaternion.AngleAxis(x, Vector3.right));
                var y = 2f * Mathf.Atan2(s.y, s.w) * Mathf.Rad2Deg; var z = 2f * Mathf.Atan2(s.z, s.w) * Mathf.Rad2Deg; var cx = Mathf.Clamp(x, l.Lo, l.Hi); var cy = Mathf.Clamp(y, -l.Y, l.Y); var cz = Mathf.Clamp(z, -l.Z, l.Z); if (Mathf.Abs(cx - x) + Mathf.Abs(cy - y) + Mathf.Abs(cz - z) < 0.05f) continue;
                s = new Quaternion(0f, Mathf.Tan(cy * 0.5f * Mathf.Deg2Rad), Mathf.Tan(cz * 0.5f * Mathf.Deg2Rad), 1f).normalized; Turn(i, _q[_parent[i]] * Quaternion.Inverse(sp * (s * Quaternion.AngleAxis(cx, Vector3.right)) * Quaternion.Inverse(sp)) * Quaternion.Inverse(_q[i]));
            }
        }

        /// <summary>
        /// Arms, legs and head out of the ground and out of walls. A hand bends at the wrist, everything else turns about its joint, and where that will not do (an elbow only bends one way) about the joint before it. Returns how deep the worst is that is left.
        /// </summary>
        float Free(Limit[] limits)
        {
            var left = 0f; for (var round = 0; round < 7; round++)
            {
                left = 0f; for (var c = 0; c < _s.Length; c++)
                {
                    if (_s[c].Lost || !Inside(c, out var way, out var deep)) continue; left = Mathf.Max(left, deep); if (deep < Skin) continue; ref var s = ref _s[c]; var i = s.Part; if (i <= Trunk) { Move(way * Mathf.Min(deep, 0.1f)); continue; }
                    var end = End(s); var there = end + way * (deep + 0.005f); if (s.Bone && round < 3 && Way(Root(s), end, there, 35f, out var bow)) { s.Bow = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(_q[i]) * bow * _q[i] * s.Bow, 60f); continue; }
                    if (round % 2 == 1 && _parent[i] > Trunk) i = _parent[i]; if (Way(_p[i], end, there, 40f, out var q)) Turn(i, q);
                }
                if (left < Skin) break; Clamp(limits);
            }
            return left;
        }
        /// <summary>The turn about a joint that brings the end of a limb there.</summary>
        static bool Way(Vector3 joint, Vector3 end, Vector3 there, float most, out Quaternion q)
        {
            Quaternion.FromToRotation(end - joint, there - joint).ToAngleAxis(out var a, out var axis); if (a > 180f) { a = 360f - a; axis = -axis; } q = Quaternion.AngleAxis(Mathf.Min(a, most), axis); return a > 0.05f;
        }

        /// <summary>An arm or a leg that points into the air with nothing under it comes down, until some joint of it touches or it can go no farther. What hangs over an edge may hang.</summary>
        void Drop(Limit[] limits)
        {
            if (!_man) return; for (var c = Trunk + 2; c < _s.Length; c++)
            {
                if (_s[c].Lost || _s[c].Bone) continue; var i = _s[c].Part; var arm = End(_s[c]) - _p[i]; var least = 110f; for (var k = c; k < _s.Length && Hangs(_s[k].Part, i); k++)
                {
                    var end = End(_s[k]); var far = end - _p[i]; var gap = Physics.SphereCast(end + Vector3.up * Lift, _s[k].Radius, Vector3.down, out var h, Lift + Far, World, QueryTriggerInteraction.Ignore) ? h.distance - Lift : Far; if (gap > 0.6f) gap = Mathf.Min(gap, far.y); if (gap < 0.06f) { least = 0f; break; }
                    var r = far.magnitude; least = Mathf.Min(least, (Mathf.Asin(Mathf.Clamp(far.y / r, -1f, 1f)) - Mathf.Asin(Mathf.Clamp((far.y - gap) / r, -0.9f, 1f))) * Mathf.Rad2Deg);
                }
                if (least < 6f) continue; var to = new Vector3(arm.x, 0f, arm.z); if (to.magnitude < 0.3f * arm.magnitude) { var outward = _p[i] - _p[_parent[i]]; outward.y = 0f; to += outward.normalized * (0.3f * arm.magnitude); } Turn(i, Quaternion.AngleAxis(least, Vector3.Cross(Vector3.up, to).normalized));
            }
            Clamp(limits);
        }

        // ------------------------------------------------------------ the pose he keeps
        /// <summary>Takes what physics leaves behind and mends it. Returns how long the change should take, in seconds.</summary>
        public float Settle(Limit[] limits) { Start(); Join(); Clamp(limits); Drop(limits); Free(limits); return Aim(); }
        void Start()
        {
            Read(); for (var c = 0; c < _s.Length; c++) _s[c].Bow = Quaternion.identity; _fromAt = _p[0]; _fromTurn = _q[0]; for (var i = 1; i < _p.Length; i++) { _from[i] = Quaternion.Inverse(_q[_parent[i]]) * _q[i]; _gap[i] = _p[i] - (_p[_parent[i]] + _q[_parent[i]] * _off[i]); }
        }
        float Aim()
        {
            var most = Quaternion.Angle(_fromTurn, _q[0]); _toAt = _p[0]; _to[0] = _q[0]; for (var i = 1; i < _p.Length; i++) { _to[i] = Quaternion.Inverse(_q[_parent[i]]) * _q[i]; most = Mathf.Max(most, Quaternion.Angle(_from[i], _to[i])); } return Mathf.Lerp(0.3f, 0.55f, (most - 15f) / 60f);
        }
        /// <summary>Puts the body between what physics left (0) and the pose he keeps (1).</summary>
        public void Blend(float t)
        {
            _p[0] = Vector3.Lerp(_fromAt, _toAt, t); _q[0] = Quaternion.Slerp(_fromTurn, _to[0], t); for (var i = 0; i < _p.Length; i++)
            {
                if (i > 0) { var p = _parent[i]; _q[i] = _q[p] * Quaternion.Slerp(_from[i], _to[i], t); _p[i] = _p[p] + _q[p] * _off[i] + _gap[i] * (1f - t); } _r.bodies[i].transform.SetPositionAndRotation(_p[i], _q[i]);
            }
            foreach (var s in _s) if (s.Bone) s.Bone.localRotation = Quaternion.Slerp(Quaternion.identity, s.Bow, t) * s.Own;
        }

        // ------------------------------------------------------------ the last way out
        static readonly float[] Headings = { 0f, 35f, -35f, 75f, -75f, 115f, -115f, 180f }; static readonly int[] Order = { 0, 1, 4, 5, 2, 3, 2, 3, 5, 4, 0, 1, 4, 0, 2, 1, 3, 5, 5, 0, 2, 1, 3, 4 };      // RestPoses by how he faces now: up, down, on his left, on his right

        public void Seek() { _try = 0; _found = false; }
        /// <summary>
        /// Tries one of the poses that are known to be right: where he is and the way he points first, then turned further, then a step aside. A handful of casts if there is no room for the trunk. Once one fits it is kept.
        /// </summary>
        public bool Try(Limit[] limits)
        {
            if (_found || !_man || _try >= 2 * Headings.Length * 9) return _found; var k = _try++; Read(); var front = (_q[Trunk] * Vector3.forward).y; var face = front > 0.5f ? 0 : front < -0.5f ? 1 : (_q[Trunk] * Vector3.right).y > 0f ? 2 : 3; var pose = RestPoses.All[Order[face * 6 + k % 2]]; k /= 2;
            var way = _p[Trunk] - _p[0]; var mid = _p[0] + way * 0.5f; way.y = 0f; if (way.sqrMagnitude < 0.01f) { way = _q[0] * Vector3.forward; way.y = 0f; } way = Quaternion.Euler(0f, Headings[k % Headings.Length], 0f) * way.normalized; k /= Headings.Length; if (k > 0) mid += Quaternion.Euler(0f, k * 137.5f, 0f) * way * (k < 5 ? 0.4f : 0.75f);
            if (!Physics.Raycast(mid + Vector3.up * 0.4f, Vector3.down, out var h, 2.5f, World, QueryTriggerInteraction.Ignore)) return false; var n = h.normal.y > 0.6f ? h.normal : Vector3.up; for (var c = 0; c < _s.Length; c++) _s[c].Bow = Quaternion.identity;
            _q[0] = Quaternion.LookRotation(Vector3.ProjectOnPlane(way, n), n) * pose[0]; for (var i = 1; i < _q.Length; i++) _q[i] = _q[_parent[i]] * pose[i]; Join(); Move(h.point + n * 0.3f - (_p[0] + _p[Trunk]) * 0.5f); Clamp(limits);
            var drop = Mathf.Min(Gap(0), Gap(Trunk)); if (drop > 0.6f) return false; Move(Vector3.down * drop); if (!Judge().Right) return false; for (var c = 0; c <= Trunk + 1; c++) if (Inside(c, out _, out var deep) && deep > 0.04f) return false;
            Drop(limits); if (Free(limits) > 0.025f || !Judge().Right) return false; for (var i = 0; i < _p.Length; i++) { _keptP[i] = _p[i]; _kept[i] = _q[i]; } for (var c = 0; c < _s.Length; c++) _keptBow[c] = _s[c].Bow; return _found = true;
        }
        /// <summary>Lays him down in the pose that was found.</summary>
        public float LieDown() { Start(); for (var i = 0; i < _p.Length; i++) { _p[i] = _keptP[i]; _q[i] = _kept[i]; } for (var c = 0; c < _s.Length; c++) _s[c].Bow = _keptBow[c]; return Aim(); }
    }
}
