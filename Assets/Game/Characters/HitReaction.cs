using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A bullet hits a man and he stays on his feet: what was hit gives way along the bullet, the rest follows, and he catches himself within half a second.
    /// The chest is thrown back and turns, the belly folds, a knee gives in, a hand is knocked off the gun. All of it is a push on top of the pose: legs, aim and gun go on underneath,
    /// and the head stays close to its place, so he is as easy to hit as before. Numbers are the size of a rifle bullet's blow at its height, in degrees and metres.
    /// </summary>
    public sealed class HitReaction
    {
        /// <summary>Quick in, slow out: what a hit asks for fades by itself, the body runs after it.</summary>
        struct Blow
        {
            Vector3 _want; Spring3 _is; public readonly Vector3 Value => _is.Value;
            public void Add(Vector3 v, float most) => _want = Vector3.ClampMagnitude(_want + v * 1.3f, most * 1.3f);
            public void Step(float frequency, float half, float dt) { _want *= Mathf.Pow(2f, -dt / half); _is.Step(_want, frequency, 0.6f, dt); }
            public readonly bool Rests(float small) => _want.sqrMagnitude + _is.Value.sqrMagnitude < small * small && _is.Velocity.sqrMagnitude < small * small * 100f;
        }
        Blow _low, _high, _head, _hips, _tilt, _left, _right; float _turned = 1f;

        /// <summary>Nothing to do: nobody has hit him for a while.</summary>
        public bool Still { get; private set; } = true;
        /// <summary>Metres, in the frame of the body: where the hips go while the feet stay.</summary>
        public Vector3 Hips => _hips.Value;
        /// <summary>Degrees at the hips: down on the side of the leg that gives in.</summary>
        public Vector3 Tilt => _tilt.Value;
        /// <summary>Metres, in the frame of the body: how far the left hand is off the gun; the right one keeps its grip and takes the gun along.</summary>
        public Vector3 Left => _left.Value;
        public Vector3 Right => _right.Value;
        /// <summary>Degrees the muzzle is thrown off: down, right, roll.</summary>
        public Vector3 Gun => new(_low.Value.x * 0.45f - _right.Value.y * 130f, _high.Value.y * 0.4f, _high.Value.y * 0.25f - _low.Value.z * 0.3f);

        public void Clear() { _low = _high = _head = _hips = _tilt = _left = _right = default; Still = true; }

        /// <summary>from = turns the world into the frame of the body (z where he aims, x to his right).</summary>
        public void Take(in DamageInfo hit, BodyRig rig, Quaternion from)
        {
            Still = false; var f = from * hit.Direction; f.y *= 0.3f; f = f.normalized; var size = rig.Root.localScale.x; var p = from * (hit.Point - rig[Bone.Spine1].position) / size;
            var force = Mathf.Clamp(hit.Amount / 30f, 0.25f, 1.5f); var lean = new Vector3(f.z, 0f, -f.x);
            // Beside the spine it turns him: the side that was hit goes back. Dead centre one shoulder still goes first, each time the other one.
            var turn = Mathf.Clamp((p.z * f.x - p.x * f.z) / 0.11f, -1f, 1f); if (Mathf.Abs(turn) < 0.6f) { _turned = -_turned; turn = 0.6f * _turned; }
            switch (hit.Zone)
            {
                case HitZone.Head: case HitZone.Neck: Push(lean * 3f, lean * 3f + Vector3.up * (turn * 16f), lean * 30f + Vector3.up * (turn * 18f), f * 0.02f); break;
                case HitZone.Stomach: Push(lean * -17f, lean * -3f + Vector3.up * (turn * 14f), lean * 8f, f * 0.12f + Vector3.down * 0.045f); break;
                case HitZone.Arm:
                    var right = Near(hit.Point, rig[Bone.R_UpperArm].position, rig[Bone.R_Forearm].position, rig[Bone.R_Hand].position) < Near(hit.Point, rig[Bone.L_UpperArm].position, rig[Bone.L_Forearm].position, rig[Bone.L_Hand].position); 
                    Push(lean * 3f, lean * 2f + Vector3.up * (Mathf.Sign(turn) * 40f), lean * -6f, f * 0.03f); if (right) _right.Add((f * 0.08f + Vector3.down * 0.06f) * force, 0.12f); else _left.Add((f * 0.19f + new Vector3(-0.04f, -0.11f, 0f)) * force, 0.25f); break;
                case HitZone.Leg:
                    var leg = Near(hit.Point, rig[Bone.R_Thigh].position, rig[Bone.R_Calf].position, rig[Bone.R_Foot].position) < Near(hit.Point, rig[Bone.L_Thigh].position, rig[Bone.L_Calf].position, rig[Bone.L_Foot].position) ? 1f : -1f;
                    Push(new Vector3(5f, 0f, leg * 4f), new Vector3(-3f, leg * 18f, 0f), new Vector3(-4f, 0f, leg * 5f), f * 0.05f + new Vector3(leg * 0.035f, -0.08f, 0f)); _tilt.Add(new Vector3(0f, 0f, leg * -14f * force), 16f); break;
                default: Push(lean * 13f, lean * -17f + Vector3.up * (turn * 34f), lean * -12f, f * 0.025f + Vector3.down * 0.03f); break;
            }
            void Push(Vector3 low, Vector3 high, Vector3 head, Vector3 hips) { _low.Add(low * force, 17f); _high.Add(high * force, 42f); _head.Add(head * force, 36f); _hips.Add(hips * force, 0.12f); }
        }
        static float Near(Vector3 p, Vector3 a, Vector3 b, Vector3 c) => Mathf.Min((p - (a + b) * 0.5f).sqrMagnitude, (p - (b + c) * 0.5f).sqrMagnitude);

        public void Step(float dt)
        {
            if (Still) return; _low.Step(5.5f, 0.16f, dt); _high.Step(6f, 0.15f, dt); _head.Step(6.5f, 0.12f, dt); _hips.Step(5f, 0.17f, dt); _tilt.Step(5f, 0.17f, dt); _left.Step(6f, 0.16f, dt); _right.Step(6f, 0.13f, dt);
            if (_low.Rests(0.05f) && _high.Rests(0.05f) && _head.Rests(0.05f) && _tilt.Rests(0.05f) && _hips.Rests(0.0005f) && _left.Rests(0.0005f) && _right.Rests(0.0005f)) Clear();
        }

        /// <summary>The back, after it was turned to the aim.</summary>
        public void Back(BodyRig rig, Quaternion body)
        {
            Turn(rig[Bone.Spine], body, _low.Value); Turn(rig[Bone.Spine1], body, _high.Value * 0.4f); Turn(rig[Bone.Spine2], body, _high.Value * 0.6f);
        }
        /// <summary>The head, after gun and eyes have found their place.</summary>
        public void Head(BodyRig rig, Quaternion body) { Turn(rig[Bone.Neck], body, _head.Value * 0.4f); Turn(rig[Bone.Head], body, _head.Value * 0.6f); }
        static void Turn(Transform bone, Quaternion body, Vector3 degrees) => bone.rotation = body * Quaternion.Euler(degrees) * Quaternion.Inverse(body) * bone.rotation;
    }
}
