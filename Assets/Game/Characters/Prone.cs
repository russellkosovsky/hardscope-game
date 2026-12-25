using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A body on its belly. The way down: out of any pose, as fast as things fall, trunk and arms forward, into the crawling pose the animation already shows.
    /// And then lying: it leans with the ground and rests on the edges of steps, so that nothing of it is in the floor and nothing hangs in the air.
    /// </summary>
    public sealed class Prone
    {
        /// <summary>Seconds it lies there before the arms begin to pull.</summary>
        public const float Rest = 0.22f;
        const float HipsLying = 0.13f, Bounce = 0.18f, Wide = 0.32f, Over = 1.35f, Stump = 0.2f;
        static readonly Vector3 KneeL = new(0.961f, -0.04f, 0.275f), KneeR = new(0.961f, 0.04f, -0.275f), ElbowL = new(-0.684f, 0.715f, 0.144f), ElbowR = new(-0.684f, -0.715f, -0.144f);
        static readonly float[] Along = { 0.58f, 0.3f, 0f, -0.3f, -0.62f };      // metres from the root: hands, chest, belly, hips, stumps

        readonly Quaternion[] _from = new Quaternion[(int)Bone.L_Thumb1]; readonly float[] _under = new float[5]; Vector3 _hips; float _t, _start, _time, _landed = -9f, _side, _pitch, _roll, _lift; bool _fresh = true;
        public bool Falling { get; private set; }

        /// <summary>How far through the fall it is, 0 to 1.</summary>
        public float Share => Falling ? Mathf.Clamp01(_t) : 1f;

        /// <summary>How long it takes: the hips drop first, the trunk goes over a third longer.</summary>
        public static float TimeFor(BodyRig rig, float ground) => Mathf.Clamp(Mathf.Sqrt(2f * Mathf.Max(0f, rig[Bone.Hips].position.y - ground - HipsLying * rig.Root.localScale.y) / -Physics.gravity.y) * Over, 0.24f, 0.6f);

        /// <summary>Starts from the pose that is on the bones now. side: -1 or 1, the leg that went, it tips that way.</summary>
        public void Begin(BodyRig rig, float ground, float side)
        {
            for (var i = 0; i < _from.Length; i++) _from[i] = rig.bones[i].localRotation; _hips = rig.bones[0].localPosition; _time = TimeFor(rig, ground); _start = Time.time; _t = 0f; _side = side; _fresh = true; Falling = true;
        }
        public void Reset() { Falling = false; _fresh = true; _landed = -9f; }

        /// <summary>Call after the animation has written the crawling pose. Returns true in the picture in which it hits the floor.</summary>
        public bool Apply(BodyRig rig, Transform body, float dt)
        {
            var size = rig.Root.localScale.y; var hit = false; var hips = rig.bones[0]; if (Falling) { _t = (Time.time - _start) / _time; if (_t >= 1f) { Falling = false; _landed = Time.time; hit = true; } }
            var down = Falling ? _t * _t : 1f; if (Falling) Fall(rig);
            var u = (Time.time - _landed) / Bounce; if (u < 1f) hips.position += Vector3.up * (0.035f * size * Mathf.Sin(Mathf.PI * u) * (1f - u));
            Lean(hips, body, size, down, dt); Keep(rig, body, Bone.L_UpperArm, 0.035f * size, -body.right, ElbowL); Keep(rig, body, Bone.R_UpperArm, 0.035f * size, body.right, ElbowR); Keep(rig, body, Bone.L_Thigh, 0.09f * size, Vector3.zero, KneeL); Keep(rig, body, Bone.R_Thigh, 0.09f * size, Vector3.zero, KneeR); return hit;
        }

        void Fall(BodyRig rig)
        {
            var limbs = Mathf.SmoothStep(0f, 1f, _t); for (var i = 1; i < (int)Bone.L_Thumb1; i++) { var b = rig.bones[i]; b.localRotation = Quaternion.Slerp(_from[i], b.localRotation, limbs); }      // no clip moves the fingers
            var h = rig.bones[0]; var p = h.localPosition; h.localRotation = Quaternion.AngleAxis(-_side * 16f * Mathf.Sin(Mathf.PI * _t), Vector3.forward) * Quaternion.Slerp(_from[0], h.localRotation, Mathf.Pow(_t, 1.7f));
            // First onto what is left of the legs, then over them onto the chest.
            var drop = Mathf.Min(1f, _t * Over); var on = Mathf.Min(_hips.y, p.y + Stump * Mathf.Max(0f, (h.localRotation * Vector3.up).y)); h.localPosition = new Vector3(Mathf.Lerp(_hips.x, p.x, _t), Mathf.Max(Mathf.Lerp(_hips.y, p.y, drop * drop), on), Mathf.Lerp(_hips.z, p.z, _t));
        }

        /// <summary>A hand or foot that would go through the floor slides along it.</summary>
        void Keep(BodyRig rig, Transform body, Bone upper, float least, Vector3 outward, Vector3 hinge)
        {
            var a = rig[upper]; var b = rig[upper + 1]; var c = rig[upper + 2]; var p = c.position; var d = p - body.position; var ground = body.position.y + _lift + Mathf.Tan(_pitch * Mathf.Deg2Rad) * Vector3.Dot(d, body.forward) - Mathf.Tan(_roll * Mathf.Deg2Rad) * Vector3.Dot(d, body.right); if (p.y >= ground + least) return; p.y = ground + least; Limb.Reach(a, b, c, p, b.position + (outward == Vector3.zero ? a.forward * 0.6f : outward * 0.5f + Vector3.up * 0.4f), hinge);
        }

        /// <summary>Turns and lifts the whole body onto the ground under it.</summary>
        void Lean(Transform hips, Transform body, float size, float weight, float dt)
        {
            var at = body.position; var f = body.forward; var r = body.right;
            _under[2] = Under(at, Vector3.zero, 0f, 0.25f); for (var i = 1; i >= 0; i--) _under[i] = Under(at, f * (Along[i] * size), _under[i + 1], (Along[i] - Along[i + 1]) * size); for (var i = 3; i < 5; i++) _under[i] = Under(at, f * (Along[i] * size), _under[i - 1], (Along[i - 1] - Along[i]) * size);
            var slope = (_under[0] - _under[4]) / ((Along[0] - Along[4]) * size); var left = Under(at, (f * Along[1] - r * Wide) * size, _under[1], Wide * size); var right = Under(at, (f * Along[1] + r * Wide) * size, _under[1], Wide * size); var tip = (left - right) / (2f * Wide * size);
            var lift = (left + right) * 0.5f - slope * Along[1] * size; for (var i = 0; i < Along.Length; i++) lift = Mathf.Max(lift, _under[i] - slope * Along[i] * size);
            var pitch = Mathf.Atan(slope) * Mathf.Rad2Deg; var roll = Mathf.Atan(tip) * Mathf.Rad2Deg; var k = _fresh ? 0f : 0.05f; _fresh = false; _pitch = Smooth.Damp(_pitch, pitch, k, dt); _roll = Smooth.Damp(_roll, roll, k, dt); _lift = Smooth.Damp(_lift, lift, k, dt);
            if (Mathf.Abs(_pitch) + Mathf.Abs(_roll) < 0.05f && Mathf.Abs(_lift) < 0.001f) return;
            var q = Quaternion.AngleAxis(-_pitch * weight, r) * Quaternion.AngleAxis(-_roll * weight, f); hips.position = at + Vector3.up * (_lift * weight) + q * (hips.position - at); hips.rotation = q * hips.rotation;
        }

        /// <summary>Height of the ground beside the root, relative to it. Where it jumps from the last place by more than a flight of stairs would (a ledge, a table), it counts as going on level.</summary>
        static float Under(Vector3 at, Vector3 off, float last, float far)
        {
            if (!Physics.Raycast(at + off + Vector3.up * 0.8f, Vector3.down, out var h, 1.7f, StepEdges.Mask, QueryTriggerInteraction.Ignore) || h.normal.y < 0.6f) return last; var y = h.point.y - at.y; return Mathf.Abs(y - last) > 0.06f + far * 0.8f ? last : y;
        }
    }
}
