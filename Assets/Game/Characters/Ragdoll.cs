using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Hands a body to physics. The first tenth of a second is staged: the zone that was hit decides how he goes down, the weapon how hard. From then on he only falls: the legs are pulled together for a moment so that nobody stays standing,
    /// everything else goes limp. Once still, the corpse freezes and costs nothing. The same hit always gives the same fall, so the kill cam shows what happened.
    /// </summary>
    public class Ragdoll : MonoBehaviour
    {
        public Rigidbody[] bodies;
        public Collider[] colliders;
        [Tooltip("One per body except the hips")] public ConfigurableJoint[] joints;
        [Tooltip("Muscle strength at the moment of death (260 = a man), fading over muscleTime")] public float muscle = 260f;
        public float muscleTime = 0.45f;

        // The parts of a man or an undead, as BodyColliders orders them. A hound has others and simply rolls over.
        internal const int Hips = 0, Belly = 1, Chest = 2, Head = 3, Arms = 4, Legs = 8, ManParts = 12;
        const float Lead = 0.022f;      // the picture of the shot already shows the body this far into its fall
        const float MaxPush = 5f, MaxSpin = 14f;


        Vector3[] _last, _vel, _ang, _turn, _speed, _home; Quaternion[] _lastRot, _space; Repose.Limit[] _range, _limit; int[] _parent; Vector3[] _bend; float _knit, _knitFor, _time, _still, _down, _legTime, _size, _help, _calm, _look, _slow; bool _on, _frozen, _limpNeck, _blown; int _sampled; Repose _pose; Repose.Look _seen;
        static PhysicsMaterial _slip;
        /// <summary>The dead are carried away by a shotgun from close by more than soldiers are: off their feet and a good metre back.</summary>
        [System.NonSerialized] public bool Light;
        /// <summary>He is let go out of a pose made by hand, on his knees (Collapse): nothing is added to the speed he has, and what is a little inside the floor is pushed out slowly, or it would throw him up.</summary>
        [System.NonSerialized] public bool Soft;
        /// <summary>He dies stiff-legged (those of the White House walk upright): the soles of these shapes reach some centimetres into the floor, and pushed out at once through straight legs they lift the whole man. A walker's bent knees swallow it.</summary>
        [System.NonSerialized] public bool Stiff; const float SoftFor = 0.3f, Hard = 3.5f, Slowly = 0.35f; bool _slowly;
        public bool Active => _on;
        public bool Frozen => _frozen;
        /// <summary>For how many seconds he had to be helped to lie right, below 0: not at all. More than Patience: he was laid into a known pose.</summary>
        public float Helped => _help; public const float Patience = 1.25f;
        /// <summary>Limbs that are gone, one bit each: 1 head, 2 and 3 left and right arm, 4 and 5 left and right leg. They touch nothing and hold nothing up.</summary>
        [System.NonSerialized] public int Gone;
        static readonly int[] LimbOf = { 0, 0, 0, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5 };
        void Touch(bool all) { if (Gone != 0) for (var i = 0; i < colliders.Length; i++) if (Lost(i)) { colliders[i].excludeLayers = all ? 0 : ~0; colliders[i].GetComponentInParent<Rigidbody>(true).useGravity = all; } }      // not switched off: the part would lose its shape for physics, and turn like a millstone
        internal bool Lost(int shape) => Man && (Gone >> LimbOf[shape] & 1) != 0 && LimbOf[shape] > 0;
        bool Man => bodies.Length == ManParts;

        void Awake() { StepEdges.Ready(); Prepare(); }
        void Prepare()
        {
            if (_last != null) return;
            var n = bodies.Length; _last = new Vector3[n]; _lastRot = new Quaternion[n]; _vel = new Vector3[n]; _ang = new Vector3[n]; _turn = new Vector3[n]; _speed = new Vector3[n]; _home = new Vector3[n]; _parent = new int[n]; _space = new Quaternion[joints.Length]; _range = new Repose.Limit[joints.Length]; _limit = new Repose.Limit[joints.Length]; _bend = new Vector3[joints.Length];
            for (var i = 0; i < joints.Length; i++)
            {
                var j = joints[i]; _parent[i + 1] = System.Array.IndexOf(bodies, j.connectedBody); var forward = Vector3.Cross(j.axis, j.secondaryAxis).normalized; _space[i] = Quaternion.LookRotation(forward, Vector3.Cross(forward, j.axis).normalized); _bend[i] = j.axis.normalized;
                _range[i] = new Repose.Limit { Lo = j.lowAngularXLimit.limit, Hi = j.highAngularXLimit.limit, Y = j.angularYLimit.limit, Z = j.angularZLimit.limit }; if (Man && i + 1 is >= Arms and < Legs) { _range[i].Y = 50f; _range[i].Z = Mathf.Max(_range[i].Z, 12f); }   // forearms and shoulders roll far more than they bend sideways
            }
            _pose = new Repose(this, _parent, _space); SetKinematic(true);
        }

        void SetKinematic(bool on)
        {
            // Head, hands and feet of a falling man do 20 cm in one step of physics and would be through the skin of the ground before anything noticed.
            for (var i = 0; i < bodies.Length; i++) { var b = bodies[i]; b.isKinematic = on; b.interpolation = on ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate; b.collisionDetectionMode = on || !Man || i < Head || i > Head && (i - Arms) % 2 == 0 ? CollisionDetectionMode.Discrete : CollisionDetectionMode.ContinuousSpeculative; }
            foreach (var c in colliders) c.enabled = !on;
        }

        /// <summary>Remembers how fast every limb is moving. Call each frame after the pose is final.</summary>
        public void Track(float dt)
        {
            Prepare(); if (dt <= 0f) return; var fresh = _sampled == 0; _sampled++;
            for (var i = 0; i < bodies.Length; i++)
            {
                var t = bodies[i].transform; t.GetPositionAndRotation(out var p, out var r);
                if (!fresh)
                {
                    _vel[i] = Vector3.ClampMagnitude((p - _last[i]) / dt, 14f); (r * Quaternion.Inverse(_lastRot[i])).ToAngleAxis(out var a, out var ax);
                    _ang[i] = float.IsInfinity(ax.x) ? Vector3.zero : Vector3.ClampMagnitude(ax * (Mathf.DeltaAngle(0, a) * Mathf.Deg2Rad / dt), 12f);
                }
                _last[i] = p; _lastRot[i] = r;
            }
        }

        static bool Blast(in DamageInfo h) => h.Type == DamageType.Explosion || (h.Flags & ShotFlags.Ash) != 0;
        /// <summary>Push (metres a second for the whole body), lift, and turn about the long axis (radians a second).</summary>
        static (float push, float lift, float turn) Weight(in DamageInfo h)
        {
            if ((h.Flags & ShotFlags.Ash) != 0) return (h.Force * 0.045f, 3.7f, 5f); if (h.Type == DamageType.Explosion) return (2.7f, 3.8f, 4f); if (h.Type == DamageType.Melee) return (2.4f, 0f, 0.7f); if (h.Type != DamageType.Bullet) return (0.3f, 0f, 1f);
            var w = h.Weapon; if (!w) return (1.4f, 0f, 1.5f);
            switch (w.weaponClass)
            {
                case WeaponClass.Pistol: return (0.7f, 0f, 1.2f);
                case WeaponClass.Smg: return (0.9f, 0f, 1.5f);
                case WeaponClass.Lmg: return (2.3f, 0.3f, 1.8f);
                case WeaponClass.Shotgun: var near = 1f - Mathf.InverseLerp(4f, 13f, h.Distance); return (Mathf.Lerp(1.1f, 3.1f, near), 1.1f * near, 1.8f);
                case WeaponClass.Sniper: return w.fireMode == FireMode.Bolt ? (2.2f, 0.4f, 8.5f) : (3.3f, 1.1f, 4f);
                default: return (2f, 0.2f, 1.8f);
            }
        }

        /// <param name="grounded">False in the air: the legs do not give way under him, he keeps his flight.</param>
        /// <param name="lame">-1 or 1: the leg on that side is gone, he goes down that way.</param>
        public void Enter(in DamageInfo hit, bool grounded = true, int lame = 0)
        {
            Prepare(); if (_on) return; _on = true; _frozen = false; _time = _still = _down = _calm = _look = _slow = 0f; _help = -1f; _seen = default; _slowly = Soft || Stiff; _size = bodies[Hips].transform.lossyScale.y; var seed = hit.Point.x * 3.1f + hit.Point.z * 7.7f + hit.ShotId;
            float Luck(int k) => Mathf.Repeat(Mathf.Sin(seed + k * 12.9898f) * 43758.55f, 1f) * 2f - 1f;

            // Everything he was doing goes on: his speed (a sprinter's a little less, or he slides like on ice), and most of the swing of his limbs.
            var move = Vector3.ClampMagnitude((_vel[Hips] + _vel[Mathf.Min(Chest, bodies.Length - 1)]) * 0.5f, 10f); if (move.magnitude > 5f) move *= (5f + (move.magnitude - 5f) * 0.4f) / move.magnitude; for (var i = 0; i < bodies.Length; i++) _turn[i] = Vector3.ClampMagnitude(_ang[i] * (Soft ? 1f : 0.6f), 7f); if (Blast(hit)) move *= 0.6f;
            var (push, lift, turn) = Weight(hit); _blown = false; if (Light && hit.Type == DamageType.Bullet && hit.Weapon && hit.Weapon.weaponClass == WeaponClass.Shotgun) { var near = 1f - Mathf.InverseLerp(4f, 9f, hit.Distance); push *= 1f + 0.25f * near; lift += near; _blown = near > 0.3f; } var d = hit.Direction; d.y = 0; d = d.sqrMagnitude > 1e-4f ? d.normalized : -transform.forward; if (_blown) move -= d * (0.85f * Mathf.Min(0f, Vector3.Dot(move, d))); var over = Vector3.Cross(Vector3.up, d);      // a turn about "over" throws the top of the body along the shot
            var heavy = Mathf.Clamp(muscle / 260f, 1f, 4f); push /= heavy; lift /= heavy; var height = bodies[Hips].transform.position.y - transform.position.y; var standing = grounded && height > 0.62f * _size; var run = new Vector3(move.x, 0, move.z); var fast = Mathf.Clamp01(run.magnitude / 4f);
            var lever = Vector3.Dot(Vector3.Cross(hit.Point - bodies[Mathf.Min(Chest, bodies.Length - 1)].worldCenterOfMass, d), Vector3.up); var spin = turn * (Mathf.Abs(lever) > 0.015f && hit.Type == DamageType.Bullet ? Mathf.Sign(lever) * Mathf.Lerp(0.5f, 1f, Mathf.Abs(lever) / 0.1f) : Luck(1)); _limpNeck = false; _legTime = 0f;
            if (Soft) push = lift = 0f; else if (Man) Stage(hit, d, over, ref push, lift, spin, standing, fast, height, run, lame, Luck); else { for (var i = 0; i < bodies.Length; i++) _turn[i] += over * push + transform.forward * ((i < 5 ? 5f : 3f) * (Luck(2) < 0 ? -1f : 1f)); lift += grounded ? 0.8f : 0f; }
            move += d * Mathf.Min(push, (hit.Flags & ShotFlags.Ash) != 0 ? 9f : MaxPush) + Vector3.up * lift; if (standing && lift < 0.1f) move.y = Mathf.Min(move.y, _limpNeck ? -1.2f : -0.6f);

            // The picture of the shot itself already shows it: the pose runs ahead by one frame.
            var low = Lowest(); for (var i = 0; i < bodies.Length; i++) { _turn[i] = Vector3.ClampMagnitude(_turn[i], MaxSpin); _lastRot[i] = bodies[i].transform.rotation; }
            for (var i = 0; i < bodies.Length; i++) { var w = _turn[i].magnitude; bodies[i].transform.rotation = Quaternion.AngleAxis(w * Lead * Mathf.Rad2Deg, _turn[i]) * _lastRot[i]; } bodies[Hips].transform.position += new Vector3(move.x, Mathf.Max(0, move.y), move.z) * Lead + Vector3.up * Mathf.Clamp(low - Lowest(), 0f, 0.12f);
            for (var i = 0; i < bodies.Length; i++) _home[i] = bodies[i].transform.localPosition; _pose.Measure(); for (var i = 0; i < joints.Length; i++) Fit(i);
            Touch(false); Physics.SyncTransforms(); SetKinematic(false);

            // Speeds that agree with each other along the chain, so that no joint is torn at the start.
            for (var i = 0; i < bodies.Length; i++)
            {
                var b = bodies[i]; var at = b.transform.position; if (i == 0) _speed[0] = move; else { var p = _parent[i]; _speed[i] = _speed[p] + Vector3.Cross(_turn[p], at - bodies[p].transform.position); }
                if (_blown) b.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; b.maxAngularVelocity = MaxSpin + 4f; b.maxLinearVelocity = move.magnitude + 7f; b.maxDepenetrationVelocity = _slowly ? Slowly : Hard; b.solverIterations = 12; b.solverVelocityIterations = 4; b.linearDamping = 0.05f; b.angularDamping = 0.35f; b.angularVelocity = _turn[i]; b.linearVelocity = _speed[i] + Vector3.Cross(_turn[i], b.worldCenterOfMass - at);
            }
            Muscles();
        }

        /// <summary>What the bullet does to a man: which parts it throws, which way he folds, how his legs give way.</summary>
        void Stage(in DamageInfo hit, Vector3 d, Vector3 over, ref float push, float lift, float spin, bool standing, float fast, float height, Vector3 run, int lame, System.Func<int, float> luck)
        {
            float trunk, head, kick = 0f, buckle; var zone = hit.Zone;
            switch (zone)
            {
                case HitZone.Head: case HitZone.Neck: head = 15f; trunk = 1.6f + push * 0.5f; push *= 0.45f; buckle = 5.5f; _limpNeck = true; break;                                // switched off: the head snaps back, he drops where he stands
                case HitZone.Stomach: trunk = -(2.6f + push * 0.5f); head = trunk * 1.3f; push *= 1.1f; buckle = 4f; break;                                                         // folds over the wound
                case HitZone.Leg: trunk = -(3f + push * 0.6f); head = trunk * 0.6f; kick = 3.4f + push; push *= 0.3f; buckle = 2f; break;                                            // legs swept away, he pitches over them
                case HitZone.Arm: trunk = 1f + push * 0.8f; head = 0f; spin *= 1.6f; buckle = 4f; break;
                default: trunk = 2f + push * 1.15f; head = trunk - 6f; buckle = 4f; break;                                                                                            // shoulders thrown back, the head stays behind
            }
            if (hit.Type == DamageType.Melee && !_limpNeck) { trunk = -5.5f; head = -7f; buckle = 1.6f; for (var i = Arms; i < Legs; i++) _turn[i] += over * -3f; for (var i = Hips; i <= Head; i++) _turn[i] += d * (luck(3) < 0f ? -1.6f : 1.6f); }      // doubled up around the blade, driven back on his heels before the knees go
            if (_blown && zone != HitZone.Head) { trunk *= 0.5f; head = trunk - 5f; }      // he flies longer: with all of the turn he would land on his head
            if (Blast(hit)) { trunk = 3.5f * Mathf.Sign(luck(2)); head = trunk; buckle = 0f; for (var i = Arms; i < ManParts; i++) _turn[i] += new Vector3(luck(i), luck(i + 20), luck(i + 40)) * 6f; }
            if (height < 0.25f * _size) { trunk *= 0.35f; head *= 0.6f; push *= 0.4f; kick *= 0.3f; }      // lying already: he only jerks
            var right = bodies[Hips].transform.right; var topple = Vector3.Cross(Vector3.up, right) * (lame != 0 ? lame * 2.8f : luck(3) * (_limpNeck ? 1.8f : 0.8f)); var trip = Vector3.Cross(Vector3.up, run) * (standing ? 0.55f : 0.15f);
            for (var i = Hips; i <= Chest; i++) _turn[i] += (over * trunk + topple) * (0.75f + 0.2f * i) + Vector3.up * spin + trip;
            _turn[Head] += over * head + topple + Vector3.up * (spin * 0.6f) + trip;
            for (var i = Arms; i < Legs; i++) { var own = i < Arms + 2 ? -1f : 1f; _turn[i] += over * (trunk * 0.35f) + trip * 0.5f + Vector3.up * (spin * 1.1f + (_limpNeck ? 0f : own * (1f + push))) + right * (_limpNeck ? 4.5f : -1.5f - 2f * luck(6 + i / 2)); }      // limp, or flung open
            // Planted feet: the legs lean with the hips. Then the knees go, one a little before the other.
            var lean = standing ? Vector3.Cross(Vector3.up, d) * (push / Mathf.Max(0.4f, height)) : Vector3.zero; if (!standing) buckle *= 0.35f; var hitRight = Vector3.Dot(hit.Point - bodies[Hips].transform.position, right) > 0f;
            for (var s = 0; s < 2; s++)
            {
                var own = kick * (s == 1 == hitRight ? 1.7f : 1.1f) * (standing ? 1f : -0.4f); var give = buckle * (1f + 0.35f * luck(4 + s)) * (lame == s * 2 - 1 ? 1.6f : 1f); var thigh = Legs + s * 2;
                _turn[thigh] += lean - over * own - right * give + Vector3.up * (spin * 0.5f); _turn[thigh + 1] += lean - over * (own * 1.3f) + right * give + Vector3.up * (spin * 0.4f);
            }
            _legTime = lift > 2f ? 0f : standing ? 0.38f : 0f;
        }

        bool LimbUp() { var y = Lowest() + 0.36f * _size; for (var i = Arms; i < ManParts; i++) if (bodies[i].useGravity && bodies[i].worldCenterOfMass.y > y) return true; return false; }
        float Lowest() { var y = float.MaxValue; for (var i = 0; i < colliders.Length; i++) if (!Lost(i)) y = Mathf.Min(y, colliders[i].transform.position.y); return y; }

        /// <summary>Sets a joint's limits. The pose he dies in is always allowed, or the joint would snap; Unity measures the parent as seen from the bone, so bends count the other way round than in BodyColliders.</summary>
        void Fit(int i)
        {
            var j = joints[i]; var r = _range[i]; var q = Quaternion.Inverse(_space[i]) * Quaternion.Inverse(Now(j)) * _space[i]; if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); var x = 2f * Mathf.Atan2(q.x, q.w) * Mathf.Rad2Deg; var s = q * Quaternion.Inverse(Quaternion.AngleAxis(x, Vector3.right));
            var y = Mathf.Abs(2f * Mathf.Atan2(s.y, s.w) * Mathf.Rad2Deg); var z = Mathf.Abs(2f * Mathf.Atan2(s.z, s.w) * Mathf.Rad2Deg);
            var l = _limit[i] = new Repose.Limit { Lo = Mathf.Min(-r.Hi, x - 1f), Hi = Mathf.Max(-r.Lo, x + 1f), Y = Mathf.Min(170f, Mathf.Max(r.Y, y + 1f)), Z = Mathf.Min(170f, Mathf.Max(r.Z, z + 1f)) }; j.lowAngularXLimit = new SoftJointLimit { limit = l.Lo }; j.highAngularXLimit = new SoftJointLimit { limit = l.Hi }; j.angularYLimit = new SoftJointLimit { limit = l.Y }; j.angularZLimit = new SoftJointLimit { limit = l.Z };
            j.autoConfigureConnectedAnchor = false; j.connectedAnchor = j.connectedBody.transform.InverseTransformPoint(j.transform.TransformPoint(j.anchor));      // the prefab only knows the proportions of its first body
            var part = i + 1; Aim(i, _legTime > 0f && part >= Legs ? Quaternion.AngleAxis((part - Legs) % 2 == 0 ? -48f : 95f, _bend[i]) : Now(j));
        }

        /// <summary>The turn relative to the parent body. In the reference pose every bone's rotation is identity, so this is all a joint knows.</summary>
        static Quaternion Now(ConfigurableJoint j) => Quaternion.Inverse(j.connectedBody.transform.rotation) * j.transform.rotation;
        void Aim(int i, Quaternion want) => joints[i].targetRotation = Quaternion.Inverse(_space[i]) * Quaternion.Inverse(want) * _space[i];

        /// <summary>A later hit on a body that is still falling.</summary>
        public void Push(in DamageInfo hit)
        {
            if (!_on || _frozen || hit.Direction == Vector3.zero) return; var dir = hit.Direction.normalized; var (push, lift, _) = Weight(hit); if (hit.Type == DamageType.Explosion) { foreach (var b in bodies) b.AddForce(dir * (push * 0.6f) + Vector3.up * (lift * 0.6f), ForceMode.VelocityChange); return; }
            var best = 0; var d = float.MaxValue; for (var i = 0; i < bodies.Length; i++) { var s = (bodies[i].worldCenterOfMass - hit.Point).sqrMagnitude; if (s < d) { d = s; best = i; } }
            bodies[best].AddForce(dir * Mathf.Min(push * 0.8f, 2.5f), ForceMode.VelocityChange);
        }

        /// <summary>How fast his right hand moves, for the gun that falls from it.</summary>
        public Vector3 HandSpeed(Vector3 at) => Man ? Vector3.ClampMagnitude(bodies[Arms + 3].GetPointVelocity(at), 7f) : Vector3.zero;

        void FixedUpdate()
        {
            if (!_on || _frozen) return; var dt = Time.fixedDeltaTime; _time += dt; if (_slowly && _time > SoftFor) { _slowly = false; foreach (var b in bodies) b.maxDepenetrationVelocity = Hard; } if (_help >= 0f) { Help(dt); return; } var hips = bodies[Hips]; var v = hips.linearVelocity;
            // Still upright on his knees or against a wall: he is helped over, the way he already leans. After a second a slump against the wall will do.
            var lying = true; if (Man && _time > 0.38f) { var chest = bodies[Chest]; var foot = Lowest(); lying = Mathf.Max(chest.position.y, bodies[Head].position.y - 0.1f * _size) - foot < (0.42f + 0.22f * Mathf.Clamp01((_time - 0.8f) / 0.3f)) * _size || _time > 0.95f && _seen.Right; if (!lying) { var lean = chest.worldCenterOfMass - hips.worldCenterOfMass; lean.y = 0; if (lean.sqrMagnitude < 0.0025f) lean = -chest.transform.forward; lean.y = 0; chest.AddForce(lean.normalized * 9f, ForceMode.Acceleration); bodies[Head].AddForce(lean.normalized * 9f, ForceMode.Acceleration); } }
            // Down and no longer falling: joints and skin take up what is left of the movement, so he comes to rest instead of rolling on.
            if (_blown && _time < 2.2f && _down > 0.1f && LimbUp()) _down = 0.1f;      // arms and legs come down last
            if (_time > 0.3f && lying && Mathf.Abs(v.y) < 1.1f) _down += dt; else _down = Mathf.Max(0f, _down - 2f * dt);
            var k = Mathf.Clamp01(_down / 0.45f); var late = Mathf.Clamp01((_time - 0.95f) / 0.3f) * Mathf.Clamp01((_down - 0.1f) / 0.2f); late *= late; foreach (var b in bodies) { b.linearDamping = 0.05f + 1.6f * k * k + 22f * late; b.angularDamping = 0.35f + 4f * k + 30f * late; }
            Muscles(); var fast = 0f; foreach (var b in bodies) if (b.useGravity) fast = Mathf.Max(fast, b.linearVelocity.sqrMagnitude); _still = fast < 0.02f ? _still + dt : 0f;
            // Where he will not lie the way the dead lie, he is not left like that: at once if it is plain to see, otherwise when he would come to rest.
            var rest = _time > 0.7f && _still > (lying ? 0.2f : 0.6f) || late > 0.98f && _down > 0.6f; _slow = Mathf.Abs(v.y) < 1.1f ? _slow + dt : 0f; if (rest || _time > 0.95f && _slow > 0.17f && _time > _look) { _look = _time + 0.08f; _seen = _pose.Now(); if (!_seen.Right && (rest || _slow > 0.7f || _seen.Gross)) { Loosen(); return; } }
            if (rest || _time > 6f) Freeze();
        }

        /// <summary>He kneels, sits, hangs over something or stands on his head. What held him there is taken away: nothing under him grips any more, his legs stretch, the arm he leans on gives way.</summary>
        void Loosen()
        {
            _help = _calm = _look = 0f; _pose.Seek(); Slip(true); if (Man) for (var i = 0; i < joints.Length; i++) { var part = i + 1; if (part >= Legs) Aim(i, Quaternion.AngleAxis(part switch { Legs => -8f, Legs + 1 => 16f, Legs + 2 => -26f, _ => 44f }, _bend[i])); else if (part is Arms + 1 or Arms + 3) Aim(i, Quaternion.AngleAxis(part == Arms + 1 ? 60f : -60f, _bend[i])); else if (part <= Chest) Aim(i, Quaternion.identity); }
        }
        void Slip(bool on) { if (!_slip) _slip = new PhysicsMaterial("Slip") { dynamicFriction = 0.04f, staticFriction = 0.04f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum }; foreach (var c in colliders) c.sharedMaterial = on ? _slip : null; }

        /// <summary>He goes the way he leans already, by his own weight and a little more. As soon as he lies he is let to rest.</summary>
        void Help(float dt)
        {
            if (bodies[Hips].linearVelocity.y < -2.5f) { Slip(false); _help = -1f; _down = _slow = 0f; return; }      // over the edge: he falls again
            _help += dt; if (_time > _look) { _look = _time + 0.05f; _seen = _pose.Now(); _calm = _seen.Right ? Mathf.Max(_calm, 0.001f) : 0f; } if (_calm > 0f) _calm += dt; var late = Mathf.Clamp01(_calm / 0.25f); late *= late; foreach (var b in bodies) { b.linearDamping = 0.15f + 22f * late; b.angularDamping = 0.8f + 30f * late; }
            Muscles(); if (_calm > 0f) { if (_calm > 0.28f) Freeze(); return; }
            var hips = bodies[Hips]; var chest = bodies[Chest]; var flat = _seen.Along; flat.y = 0f; var far = flat.magnitude; var ahead = far > 0.08f ? flat / far : Vector3.ProjectOnPlane(-chest.transform.forward, Vector3.up).normalized; var right = hips.transform.right; var side = Vector3.Cross(Vector3.up, ahead); if (Vector3.Dot(side, right) * right.y > 0f) side = -side;      // the side that is lower already
            if (_seen.Hips > _seen.High) { var way = _seen.Steep < -38f && far > 0.08f ? (side - ahead).normalized : side; hips.AddForce(way * 6f + Vector3.down * 7f, ForceMode.Acceleration); bodies[Belly].AddForce(way * 3f + Vector3.down * 5f, ForceMode.Acceleration); }
            if (_seen.Chest > _seen.High) { chest.AddForce(ahead * 6f + Vector3.down * 7f, ForceMode.Acceleration); bodies[Head].AddForce(ahead * 6f + Vector3.down * 4f, ForceMode.Acceleration); }
            if (_help > 0.6f) _pose.Try(_limit); if (_help > Patience) Freeze();
        }

        void Muscles()
        {
            var m = muscle / 260f; var hold = Mathf.Pow(1f - Mathf.Clamp01(_time / muscleTime), 2f); var legs = _legTime > 0f ? Mathf.Clamp01((_legTime - _time) / 0.12f) : 0f; var rest = _help >= 0f ? 0.6f : 2.5f * Mathf.Clamp01(_down / 0.4f); var loose = _help >= 0f && _calm <= 0f;
            for (var i = 0; i < joints.Length; i++)
            {
                var part = i + 1; var (spring, damper) = !Man ? (40f * hold, 0.8f) : part <= Chest ? (150f * hold, 3.5f) : part == Head ? (_limpNeck ? 0f : 22f * hold, 0.7f) : part < Legs ? (loose && (part - Arms) % 2 == 1 ? 14f : 10f * hold, 0.45f) : (loose ? 70f : 190f * legs, 2.2f);
                joints[i].slerpDrive = new JointDrive { positionSpring = spring * m, positionDamper = (damper + rest) * m, maximumForce = 1000f * m };
            }
        }

        /// <summary>
        /// Physics is over. What it leaves behind is mended while nobody can notice: joints that stand up to two centimetres open or are bent too far, arms and legs that are in the ground or point into the air. Whoever still does not lie right goes over into a pose that is known to be right.
        /// </summary>
        public void Freeze()
        {
            if (!_on || _frozen) return; if (_help >= 0f) Slip(false); _knit = _knitFor = _help > Patience && _pose.Try(_limit) ? _pose.LieDown() : _pose.Settle(_limit); _frozen = true; SetKinematic(true);
        }

        void LateUpdate() { if (_knit <= 0f || !_frozen) return; _knit = Mathf.Max(0f, _knit - Time.deltaTime); var t = 1f - _knit / _knitFor; _pose.Blend(t * t * (3f - 2f * t)); }

        /// <summary>Back to being animated.</summary>
        public void Leave()
        {
            // Taken back in the middle of the fall (a kill cam that is over, a crowd of dead): joints still stand open there, and the next death would take that for the skeleton.
            Prepare(); if (_on && !_frozen && _help >= 0f) Slip(false); SetKinematic(true); if (_on) for (var i = 1; i < bodies.Length; i++) bodies[i].transform.localPosition = _home[i]; Touch(true); _on = _frozen = Soft = _slowly = false; _sampled = Gone = 0; _knit = 0f; System.Array.Clear(_vel, 0, _vel.Length); System.Array.Clear(_ang, 0, _ang.Length);
        }
    }
}
