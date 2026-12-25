using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>An attack helicopter: comes in, circles the map and fires its gun at enemies it can really see, then leaves. Enough bullets bring it down.</summary>
    public class GunshipActor : AirTarget
    {
        const float Seconds = 42f, Speed = 13f, Toughness = 1300f, TurretRate = 75f;
        /// <summary>Shot down, by this actor.</summary>
        public event Action<Actor> Killed;
        Actor _owner; WeaponDef _gun; Vector3[] _loop; float _length, _along, _born, _nextShot, _burstEnd, _nextLook, _crash = -1f, _spin; bool _leaving; Vector3 _pos, _vel, _aim; Quaternion _tilt = Quaternion.identity; Actor _target; float _seenSince;
        Transform _rotor, _tail, _muzzle, _turret; IAudioLoop _sound; GameObject _smoke;

        public override Vector3 EyePosition => transform.position; public override Vector3 AimDirection => _aim; public override Vector3 Velocity => _vel; public override Vector3 BodyCenter => transform.position; public override bool IsGrounded => false; public override WeaponDef CurrentWeapon => _gun; public override SurfaceType Skin => SurfaceType.Metal;

        public static GunshipActor Launch(Actor owner, WeaponDef gun, int slot)
        {
            var prefab = Resources.Load<GameObject>("Gunship"); var go = new GameObject("Gunship") { layer = Layers.Actor }; go.SetActive(false); var s = go.AddComponent<GunshipActor>(); s.Team = owner.Team; s.Master = owner; s.DisplayName = "Gunship"; s._owner = owner; s._gun = gun;
            var body = Instantiate(prefab, go.transform).transform; s._rotor = body.Find("Rotor"); s._tail = body.Find("TailRotor"); s._turret = body.Find("Turret"); s._muzzle = s._turret.Find("Muzzle"); foreach (var h in body.GetComponentsInChildren<Hitbox>(true)) h.Owner = s;
            s.Plan(slot); go.SetActive(true); return s;
        }
        void Plan(int slot)
        {
            var marks = MapMarker.Find(MarkerType.HeliPath); var area = MapInfo.Current.playArea; var up = slot % 2 * 6f;
            if (marks.Count >= 3) { _loop = new Vector3[marks.Count]; var c = Vector3.zero; foreach (var m in marks) c += m.transform.position; c /= marks.Count; marks.Sort((a, b) => Angle(a.transform.position - c).CompareTo(Angle(b.transform.position - c))); for (var i = 0; i < _loop.Length; i++) _loop[i] = marks[i].transform.position + Vector3.up * up; }
            else { _loop = new Vector3[6]; for (var i = 0; i < 6; i++) { var a = i / 6f * Mathf.PI * 2f; _loop[i] = new Vector3(area.center.x + Mathf.Cos(a) * area.extents.x * 0.75f, 27f + up, area.center.z + Mathf.Sin(a) * area.extents.z * 0.75f); } }
            _length = 0; for (var i = 0; i < _loop.Length; i++) _length += Vector3.Distance(_loop[i], _loop[(i + 1) % _loop.Length]); _along = Random.value; var start = At(_along); var outward = start - area.center; outward.y = 0; _pos = start + outward.normalized * 110f + Vector3.up * 14f; transform.position = _pos; _aim = -outward.normalized; transform.rotation = Quaternion.LookRotation(_aim);
        }
        static float Angle(Vector3 d) => Mathf.Atan2(d.z, d.x);
        Vector3 At(float t)
        {
            var n = _loop.Length; var f = Mathf.Repeat(t, 1f) * n; var i = (int)f; f -= i; Vector3 a = _loop[(i + n - 1) % n], b = _loop[i % n], c = _loop[(i + 1) % n], d = _loop[(i + 2) % n];
            return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * (f * f) + (3f * b - 3f * c + d - a) * (f * f * f));
        }

        // ---------------------------------------------------------------- on a guest: where the host says it is
        /// <summary>It is firing in this moment.</summary>
        public bool Firing => _crash < 0f && Time.time < _nextShot + 0.05f && Time.time <= _burstEnd;
        bool _mirror, _fires; double _clock; float _heard; Vector3 _at; Quaternion _turn;
        public void Mirrored(Vector3 at, Quaternion turn) { _mirror = true; _pos = _at = at; _turn = turn; _heard = Time.time; transform.SetPositionAndRotation(at, turn); }
        public void Heard(double clock, Vector3 at, Quaternion turn, Vector3 velocity, Vector3 aim, bool fires) { if (!_mirror || clock <= _clock) return; _clock = clock; _heard = Time.time; _at = at; _turn = turn; _vel = velocity; _toAim = aim; _fires = fires; }
        Vector3 _toAim = Vector3.forward;
        void Show(float dt)
        {
            var since = Time.time - _heard; if (since > 2f) { Destroy(gameObject); return; }   // it has flown home
            _pos = Smooth.Damp(_pos, _at + _vel * Mathf.Min(since, 0.3f), 0.06f, dt); transform.SetPositionAndRotation(_pos, Smooth.Damp(transform.rotation, _turn, 0.06f, dt)); _aim = Vector3.Slerp(_aim, _toAim, 1f - Mathf.Exp(-14f * dt)); _turret.rotation = Quaternion.LookRotation(_aim);
            if (_fires && since < 0.25f && Time.time >= _nextShot) Shoot(Time.time, true);
        }

        void Start() { ResetHealth(Toughness); _born = Time.time; _sound = Services.Audio.PlayLoop(Cues.StreakHeliLoop, transform.position, transform); }
        protected override void OnDisable() { base.OnDisable(); _sound?.Stop(0.3f); if (_smoke) _smoke.SetActive(false); }
        public void Leave() => _leaving = true;

        void Update()
        {
            var dt = Time.deltaTime; if (dt <= 0f) return; _spin += dt * 1500f; if (_rotor) _rotor.localRotation = Quaternion.Euler(0, _spin, 0); if (_tail) _tail.localRotation = Quaternion.Euler(_spin * 1.4f, 0, 0);
            if (_crash >= 0f) { Fall(dt); return; }
            if (_mirror && !_leaving) { Show(dt); return; }
            if (Time.time - _born > Seconds || !_owner) _leaving = true;
            Fly(dt); if (!_leaving) Hunt(Time.time, dt);
        }
        void Fly(float dt)
        {
            Vector3 goal; if (_leaving) { var away = _pos - MapInfo.Current.playArea.center; away.y = 0; goal = _pos + away.normalized * 60f + Vector3.up * 12f; if (away.sqrMagnitude > 190f * 190f) { Destroy(gameObject); return; } }
            else { goal = At(_along); if ((goal - _pos).sqrMagnitude < 144f) _along += dt * Speed / _length; }
            var old = _vel; var want = Vector3.ClampMagnitude(goal - _pos, 1f) * (_leaving || (goal - _pos).sqrMagnitude > 900f ? Speed * 2.4f : Speed); _vel = Vector3.MoveTowards(_vel, want, 9f * dt); _pos += _vel * dt;
            // Helicopters lean into what they do: nose down to go faster, bank to turn, nose toward the target.
            var acc = (_vel - old) / dt; var face = _target && !_leaving ? _target.BodyCenter - _pos : _vel; face.y = 0; if (face.sqrMagnitude < 0.1f) face = transform.forward;
            var lean = Vector3.up + (_vel * 0.016f + acc * 0.028f); lean.y = 1f; _tilt = Smooth.Damp(_tilt, Quaternion.FromToRotation(Vector3.up, lean.normalized), 0.35f, dt);
            var heading = Quaternion.RotateTowards(Quaternion.LookRotation(new Vector3(transform.forward.x, 0, transform.forward.z)), Quaternion.LookRotation(face), 42f * dt); transform.SetPositionAndRotation(_pos + Vector3.up * (Mathf.Sin(Time.time * 1.1f) * 0.25f), _tilt * heading);
        }

        void Hunt(float now, float dt)
        {
            if (now >= _nextLook)
            {
                _nextLook = now + 0.25f; Actor best = null; var top = 90f; var from = _muzzle.position;
                foreach (var a in All) { if (!a.IsAlive || a is AirTarget || !_owner.IsHostileTo(a) || a == _owner) continue; var d = Vector3.Distance(from, a.BodyCenter) - (a == _target ? 12f : 0f); if (d < top && !SmokeVolumes.Blocks(from, a.BodyCenter) && BotSenses.Clear(from, a.BodyCenter)) { top = d; best = a; } }
                if (best != _target) { _target = best; _seenSince = now; }
            }
            if (!_target || !_target.IsAlive) { _target = null; return; }
            var to = (_target.BodyCenter + _target.Velocity * 0.05f - _muzzle.position).normalized; _aim = Vector3.RotateTowards(_aim, to, TurretRate * Mathf.Deg2Rad * dt, 0f); _turret.rotation = Quaternion.LookRotation(_aim);
            // Bursts with gaps long enough to run through, and never the instant somebody steps outside.
            if (now - _seenSince < 0.9f || Vector3.Angle(_aim, to) > 2.5f) return; if (now > _burstEnd + 1.3f) { _burstEnd = now + 1.1f; } if (now > _burstEnd || now < _nextShot) return;
            Shoot(now, false);
        }
        /// <summary>show: the host has fired it, here it is only seen and heard.</summary>
        void Shoot(float now, bool show)
        {
            _nextShot = now + _gun.ShotInterval; var line = Ballistics.Spread(_aim, 1.5f); Ballistics.Fire(new Shot { Shooter = _owner, Weapon = _gun, Origin = _muzzle.position, Direction = line, VisualOrigin = _muzzle.position, ShowTracer = true, DamageMul = 1f, Dust = 2.4f, Echo = show, ShotId = Ballistics.NextShotId() });
            Services.Vfx.MuzzleFlash(_muzzle, _gun, false); Services.Audio.PlayAt(Cues.StreakHeliGun, _muzzle.position, 1f, 1f, transform);
        }

        protected override void OnDamaged(in DamageInfo info, bool killed) { if (!killed && !_smoke && Health < Toughness * 0.4f) _smoke = Services.Vfx.Play("mp/heli_smoke", transform.position, Quaternion.identity, transform); }
        protected override void OnDeath(in KillInfo kill)
        {
            _crash = 0f; if (!_smoke) _smoke = Services.Vfx.Play("mp/heli_smoke", transform.position, Quaternion.identity, transform); if (!kill.Killer || _mirror) return; var s = kill.Killer.Stats; s.Kills--; s.Streak--; if (kill.Headshot) s.Headshots--; Killed?.Invoke(kill.Killer);
        }
        void Fall(float dt)
        {
            _crash += dt; _vel += Vector3.down * (12f * dt); _vel = Vector3.Lerp(_vel, new Vector3(_vel.x * 0.6f, _vel.y, _vel.z * 0.6f), dt); _pos += _vel * dt; transform.rotation = Quaternion.AngleAxis(170f * Mathf.Min(1f, _crash) * dt, Vector3.up) * transform.rotation * Quaternion.Euler(9f * dt, 0, 14f * dt); transform.position = _pos;
            if (_crash < 8f && _pos.y > 0.5f && !Physics.CheckSphere(_pos, 2f, Layers.SightMask, QueryTriggerInteraction.Ignore)) return;
            Ballistics.Explode(_pos, 9f, 120f, null, _gun, 0, "explosion/heli"); Services.Audio.PlayAt(Cues.ExplosionNear, _pos); Services.Vfx.Shake(_pos, 1.6f, 60f); Destroy(gameObject);
        }
    }
}
