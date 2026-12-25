using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The player's eyes. The view is a stack of separate layers: aim (the hand), recoil, scope sway, then small visual motion (dip, lean, shake).
    /// Nothing but the hand ever writes the aim, and shots leave along the final view, so they always go exactly where the crosshair is.
    /// </summary>
    public class PlayerView : MonoBehaviour
    {
        public Camera World, Gun;

        public float AimYaw { get; private set; }
        public float AimPitch { get; private set; }
        /// <summary>What the camera shows compared with the hip view. 1 = no zoom.</summary>
        public float Zoom { get; private set; } = 1f;
        public Vector3 EyePosition => transform.position;
        public Vector3 Forward => transform.forward;
        /// <summary>What shots do to the view.</summary>
        public readonly GunClimb Climb = new();
        public Vector2 Sway { get; private set; }
        /// <summary>Degrees the eyes go somewhere by themselves for a moment, right and up. Eased, and never part of the aim: it comes back by itself.</summary>
        public Vector2 Glance { get; set; }

        PlayerActor _p;
        Eased _eye = new(1.64f), _roll, _wide, _hurtRoll; float _step, _bob, _trauma, _seed, _vertical = 50f, _power = 1f; Spring3 _dip, _nudge; Vector2 _glance;
        bool _aiming, _dead; float _deadFor, _deadFloor; Vector3 _deadFrom; Quaternion _deadLook, _deadStart; Actor _killer;

        public void Init(PlayerActor p) { _p = p; _seed = Random.value * 100f; }

        void OnEnable() => CameraShake.Requested += OnShake;
        void OnDisable() => CameraShake.Requested -= OnShake;

        void OnShake(Vector3 source, float strength, float radius)
        {
            var near = 1f - Mathf.Clamp01(Vector3.Distance(source, transform.position) / Mathf.Max(0.1f, radius));
            _trauma = Mathf.Clamp01(_trauma + strength * near * near);
        }

        public void SetAim(float yaw, float pitch) { AimYaw = Mathf.Repeat(yaw, 360f); AimPitch = Mathf.Clamp(pitch, -88f, 88f); }

        public void ResetView(float yaw)
        {
            SetAim(yaw, 0f); Climb.Clear(); Sway = Vector2.zero; _trauma = 0f; _step = 0f; _dip = _nudge = default; Glance = _glance = Vector2.zero; _roll = _wide = _hurtRoll = default; _dead = false; Zoom = 1f;
            _eye = new Eased(_p.Motor.Eye); World.nearClipPlane = 0.03f; Pose(0f); Lens(0f);
        }

        /// <summary>Turns the view. Pulling against recoil spends the recoil first, so controlling a spray does not leave you aiming at the floor.</summary>
        public void Look(Vector2 degrees) { degrees = Climb.Pull(degrees); SetAim(AimYaw + degrees.x, AimPitch + degrees.y); }

        /// <summary>One shot's climb. It starts settling once the next shot is overdue.</summary>
        public void Kick(Vector2 degrees, float recovery, float hold) => Climb.Kick(degrees, recovery, hold);
        /// <summary>One round of an automatic, for a finger on the trackpad.</summary>
        public void Kick(Vector2 degrees, float recovery, float interval, int round, in GunClimb.Help help) => SetAim(AimYaw, AimPitch + Climb.Kick(degrees, recovery, interval, round, help));

        /// <summary>Visual jolt that decays by itself: degrees pitch, yaw, roll.</summary>
        public void Jolt(Vector3 degrees) => _nudge.Kick(degrees * 40f);

        public void OnLand(float impact) => _dip.Kick(new Vector3(0f, -Mathf.Clamp(impact * 0.17f, 0.25f, 3.2f), 0f));
        public void OnStep(float debt) => _step += debt;

        public void Tick(float dt, Vector2 sway)
        {
            Sway = sway;
            Climb.Tick(dt);
            _trauma = Mathf.Max(0f, _trauma - dt * 1.5f);
            Pose(dt);
        }

        void Pose(float dt)
        {
            var m = _p.Motor; var side = Quaternion.Euler(0f, AimYaw, 0f); var ads = _p.Weapons?.Ads ?? 0f;
            if (m.StepDebt != 0f) { _step += m.StepDebt; m.StepDebt = 0f; }
            _step = Smooth.Damp(_step, 0f, 0.035f, dt);
            var eye = _eye.Step(m.Eye, m.Sliding ? 0.13f : m.Stance == Stance.Prone ? 0.3f : 0.17f, dt);
            _dip.Step(Vector3.zero, 3.4f, 0.72f, dt); _nudge.Step(Vector3.zero, 6f, 0.5f, dt); _glance = Vector2.Lerp(Glance, _glance, Mathf.Pow(2f, -dt / 0.06f));

            // A little life while moving. Only position, so the crosshair stays put.
            var speed = m.Grounded && !m.Sliding ? m.Speed : 0f; _bob = Smooth.Damp(_bob, Mathf.Clamp01(speed / m.T.sprint), 0.06f, dt);
            var stride = m.Strides * Mathf.PI; var bob = _bob * (1f - 0.8f * ads);
            var sideways = Mathf.Sin(stride) * 0.014f * bob; var up = -Mathf.Abs(Mathf.Cos(stride)) * 0.026f * bob;

            var local = Quaternion.Inverse(side) * m.Velocity; var lean = -local.x / m.T.strafe * 1.1f;
            if (m.Sliding) lean = 4f + lean * 0.3f; if (m.Mantling && !m.Vaulting) lean = -3f; if (m.Sprinting) lean += Mathf.Sin(stride) * 0.45f;
            var roll = _roll.Step(lean * (1f - 0.75f * ads), 0.16f, dt); var hurt = _hurtRoll.Step(0f, 0.25f, dt);

            var t = Time.time * 23f; var shake = _trauma * _trauma;
            var shakeTurn = new Vector3(Noise(t, 0f) * 0.8f, Noise(t, 7f) * 0.8f, Noise(t, 13f) * 3.2f) * shake; var shakeMove = new Vector3(Noise(t, 21f), Noise(t, 29f), 0f) * (0.035f * shake);

            var nod = m.Mantling && !m.Vaulting ? Mathf.Sin(m.MantleT * Mathf.PI) * 5f : 0f;
            var view = Quaternion.Euler(-(AimPitch + Climb.Now.y + Sway.y + _glance.y) + _nudge.Value.x + shakeTurn.x + nod, AimYaw + Climb.Now.x + Sway.x + _glance.x + _nudge.Value.y + shakeTurn.y, roll + hurt + _nudge.Value.z + shakeTurn.z);
            var head = m.Position + Vector3.up * Mathf.Max(0.12f, eye + _step + _dip.Value.y + up) + side * Vector3.right * sideways + view * shakeMove;
            transform.SetPositionAndRotation(head, view);
        }

        float Noise(float t, float row) => Mathf.PerlinNoise(t, _seed + row) * 2f - 1f;

        /// <summary>Field of view, after the weapon has moved its sights this frame.</summary>
        public void Lens(float dt)
        {
            var m = _p.Motor; var w = _p.Weapons; var ads = w?.Ads ?? 0f;
            var wide = _wide.Step(m.Sliding ? 5f : m.TacSprinting ? 6f : m.Sprinting ? 3f : 0f, 0.22f, dt) * (1f - ads);
            var hip = Fov.Vertical(GameSettings.Data.fov); var from = Fov.Vertical(Mathf.Clamp(GameSettings.Data.fov + wide, 50f, 130f)); var to = from; var t = 0f;
            var first = !_aiming; _aiming = w != null && ads > 0f && w.Def;
            if (_aiming)
            {
                var d = w.Def; _power = first ? w.Magnification : Mathf.Lerp(w.Magnification, _power, Mathf.Pow(2f, -dt / 0.022f));   // the second magnification glides in
                // A scope shows the same picture whatever the player's own field of view; plain sights zoom relative to it.
                to = Fov.Zoomed(d.scopeOverlay ? Fov.Vertical(80f) : hip, _power);
                t = d.scopeOverlay ? Curve.Window(ads, d.scopeInAt - 0.22f, d.scopeInAt + 0.06f) : Curve.InOut(ads);
            }
            // Blend in magnification, not degrees, so the zoom feels even all the way.
            var tan = Mathf.Exp(Mathf.Lerp(Mathf.Log(Mathf.Tan(from * 0.5f * Mathf.Deg2Rad)), Mathf.Log(Mathf.Tan(to * 0.5f * Mathf.Deg2Rad)), t));
            _vertical = 2f * Mathf.Atan(tan) * Mathf.Rad2Deg; World.fieldOfView = _vertical; Zoom = Mathf.Max(1f, Fov.Magnification(hip, _vertical));
        }

        public void OnHurt(in DamageInfo info)
        {
            if (info.Type == DamageType.Fall) { Jolt(new Vector3(3f, 0f, 2f)); return; }
            // Enough to feel where it came from, never enough to spoil a scoped shot.
            var side = Vector3.Dot(info.Direction, transform.right); _hurtRoll.Velocity += side * Mathf.Clamp(info.Amount * 1.2f, 12f, 55f);
        }

        // ---------------------------------------------------------------- death

        public void Die(in KillInfo kill)
        {
            _dead = true; _deadFor = 0f; _killer = kill.Killer; _deadFrom = transform.position; _deadStart = _deadLook = transform.rotation;
            _deadFloor = Physics.Raycast(_deadFrom, Vector3.down, out var hit, 6f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? hit.point.y : _p.Motor.Position.y;
        }

        /// <summary>
        /// With a body to watch, the camera slides out behind it and up, then turns toward whoever did it.
        /// Without one, the head itself drops and settles on its side.
        /// </summary>
        public void DeathTick(float dt)
        {
            if (!_dead) return;
            _deadFor += dt; World.fieldOfView = Fov.Vertical(GameSettings.Data.fov); Zoom = 1f; var watch = _p.Figure.Watch;
            if (watch)
            {
                var body = watch.position + Vector3.up * 0.25f; var back = Quaternion.Euler(0f, _deadStart.eulerAngles.y, 0f) * new Vector3(0.7f, 1.35f, -2.7f); var reach = back.magnitude;
                if (Physics.SphereCast(body, 0.2f, back / reach, out var hit, reach, Layers.MoveMask, QueryTriggerInteraction.Ignore)) reach = Mathf.Max(0.3f, hit.distance);
                var away = Curve.InOut(_deadFor / 0.7f); var at = Vector3.Lerp(_deadFrom, body + back.normalized * reach, away); var to = body - at;
                if (_killer && _killer.IsAlive && _killer != _p) to = Vector3.Slerp(to.normalized, (_killer.BodyCenter - at).normalized, 0.55f * Curve.InOut((_deadFor - 0.9f) / 0.8f));
                if (to.sqrMagnitude > 1e-4f) _deadLook = Smooth.Damp(_deadLook, Quaternion.LookRotation(to), 0.07f, dt);
                transform.SetPositionAndRotation(at, _deadLook); return;
            }
            var fall = Mathf.Clamp01(_deadFor / 0.55f); var y = Mathf.Lerp(_deadFrom.y, _deadFloor + 0.24f, fall * fall);
            if (_deadFor > 0.55f) y += Mathf.Abs(Mathf.Sin((_deadFor - 0.55f) * 13f)) * 0.05f * Mathf.Exp(-(_deadFor - 0.55f) * 7f);
            if (_killer && _killer.IsAlive && _killer != _p)
            {
                var to = _killer.BodyCenter - transform.position; if (to.sqrMagnitude > 0.5f) _deadLook = Smooth.Damp(_deadLook, Quaternion.LookRotation(to), 0.28f, dt);
            }
            var turn = Quaternion.Slerp(_deadStart, _deadLook, Curve.InOut((_deadFor - 0.25f) / 0.9f)) * Quaternion.Euler(0f, 0f, 38f * Curve.OutCubic(_deadFor / 0.8f));
            transform.SetPositionAndRotation(new Vector3(_deadFrom.x, y, _deadFrom.z), turn);
        }
    }
}
