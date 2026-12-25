using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One thing in flight. Parabola in closed form and swept against the world, so it bounces the same at any frame rate.</summary>
    public class Projectile : MonoBehaviour
    {
        const float Radius = 0.05f, Gap = 0.002f, Reach = 1.2f, LongestStep = 1f / 90f, ArmDistance = 1.5f; const float Patience = 0.5f; const int Mask = 1 << Layers.Default | 1 << Layers.BulletClip | 1 << Layers.Hitbox; static readonly RaycastHit[] Along = new RaycastHit[64]; static SphereCollider _ball;

        public Stack<Projectile> Pool; ShotFlags _flags; float _damage;
        /// <summary>Its number on every Mac, 0 when nobody else is playing. Echo: somebody else's, and that Mac says when, where and on whom.</summary>
        int _number; bool _echo, _over; Collider _through;
        ThrowKind _kind; WeaponDef _def; Actor _by; Vector3 _velocity, _spinAxis; float _fuse, _spin, _age; bool _resting; Transform _stuckTo; Vector3 _stuckAt; Quaternion _stuckTurn; Renderer _skin; bool _unseen;

        public void Launch(in ThrowEvent t, bool echo, float age)
        {
            var (kind, from, velocity) = (t.Kind, t.From, t.Velocity); _kind = kind; _def = t.Weapon; _by = t.By; _velocity = velocity; _fuse = t.Fuse; _resting = _over = false; _stuckTo = null; _through = null; _age = 0f; _flags = t.Flags; _damage = t.DamageMul; _echo = echo; _number = t.Number; _spinAxis = Random.onUnitSphere; _spin = kind == ThrowKind.Round ? 0f : 540f;
            transform.SetPositionAndRotation(echo ? from : Leaves(from, velocity.normalized), kind == ThrowKind.Round ? Quaternion.LookRotation(velocity) * Quaternion.Euler(90f, 0f, 0f) : Random.rotation); gameObject.SetActive(true);
            if (!_skin) _skin = GetComponentInChildren<Renderer>(true); _unseen = kind == ThrowKind.Round && _skin; if (_unseen) _skin.enabled = false;   // it starts right in front of the eye, where 4 cm fill the picture
            if (kind is ThrowKind.Frag or ThrowKind.Sticky) Throwables.Live.Add(transform);   // so bots can run from it
            if (!echo && Throwables.Link is { } link) { var sent = t; sent.From = transform.position; _number = link.Left(sent); }
            for (var late = Mathf.Min(age, 0.4f); echo && late > 0f && !_resting && !_over; late -= LongestStep) { _fuse -= Mathf.Min(late, LongestStep); _age += Mathf.Min(late, LongestStep); if (!Fly(Mathf.Min(late, LongestStep))) return; }
        }

        void OnDisable() => Throwables.Live.Remove(transform);

        /// <summary>Where it leaves: at the hand, or with something in the way there, straight ahead of the eye as far as there is room. The way is swept like the flight, so nothing close to the eye is jumped over, and what the eye looks past is not in the way.</summary>
        Vector3 Leaves(Vector3 hand, Vector3 ahead)
        {
            if (!_by) return hand; var eye = _by.EyePosition; var way = hand - eye; var length = way.magnitude; if (length < 1e-3f || length > Reach) return hand;   // nobody's arm is that long: it starts where it is told to
            transform.position = eye; if (!Meets(way / length, length, out var hit, out _)) return hand;
            return eye + ahead * (Meets(ahead, length, out hit, out _) ? Mathf.Max(0f, hit.distance - Gap) : length);
        }

        void Update()
        {
            var dt = Time.deltaTime; if (dt <= 0f) return;
            _fuse -= dt; _age += dt; if (_fuse <= (_echo ? -Patience : 0f)) { GoOff(); return; } if (_over) return;
            if (_unseen && _age * _velocity.magnitude > 4f) { _unseen = false; _skin.enabled = true; }
            if (_stuckTo) { if (!_stuckTo.gameObject.activeInHierarchy) { _stuckTo = null; _resting = false; _velocity = Vector3.zero; } else { transform.SetPositionAndRotation(_stuckTo.TransformPoint(_stuckAt), _stuckTo.rotation * _stuckTurn); return; } }
            if (_resting) return;
            var n = Mathf.Max(1, Mathf.CeilToInt(dt / LongestStep)); var h = dt / n; for (var k = 0; k < n && !_resting; k++) if (!Fly(h)) return;
            if (_kind == ThrowKind.Round) { if (_velocity.sqrMagnitude > 1f) transform.rotation = Quaternion.LookRotation(_velocity) * Quaternion.Euler(90f, 0f, 0f); } else if (!_resting) transform.Rotate(_spinAxis, _spin * dt, Space.World);
        }

        /// <summary>False once it has gone off.</summary>
        bool Fly(float h)
        {
            var g = _kind == ThrowKind.Round ? 9.8f : ThrowableService.Gravity; var move = _velocity * h + Vector3.down * (0.5f * g * h * h); _velocity.y -= g * h; var length = move.magnitude; if (length < 1e-6f) return true;
            var dir = move / length; if (!Meets(dir, length, out var hit, out var body)) { transform.position += move; return true; }
            if (hit.distance > 0f) transform.position += dir * Mathf.Max(0f, hit.distance - Gap); else transform.position = hit.point + hit.normal * (Radius + Gap);
            if (!body && Glass.Current != null && Glass.Current.Strike(hit.collider, hit.point, _velocity, 1f, _by)) { _through = hit.collider; _velocity *= 0.8f; return true; }   // a window only slows it
            if (_kind == ThrowKind.Round && _age * _velocity.magnitude > ArmDistance) { if (_echo) { _over = true; _fuse = Mathf.Min(_fuse, 0f); return true; } GoOff(); return false; }
            if (_kind == ThrowKind.Sticky)
            {
                _stuckTo = hit.collider.transform; _stuckAt = _stuckTo.InverseTransformPoint(hit.point + hit.normal * 0.03f); _stuckTurn = Quaternion.Inverse(_stuckTo.rotation) * transform.rotation; _fuse = Mathf.Min(_fuse, 1.6f); _resting = true; if (!_echo) Throwables.Link?.Stuck(_number, hit.collider, hit.point + hit.normal * 0.03f); Services.Audio.PlayAt(Cues.GrenadeBounce, transform.position, 0.8f, 0.8f); return true;
            }
            var into = Vector3.Dot(_velocity, hit.normal); var soft = body ? 0.12f : 0.42f; var speed = -into; _velocity = (_velocity - hit.normal * into) * (body ? 0.35f : 0.72f) - hit.normal * (into * soft); _spin *= 0.6f; _spinAxis = Vector3.Cross(hit.normal, _velocity).normalized;
            if (speed > 1.2f) { Services.Audio.PlayAt(Cues.GrenadeBounce, transform.position, Mathf.Clamp01(speed / 9f), Random.Range(0.93f, 1.07f)); if (speed > 4f) GameEvents.RaiseNoise(new NoiseEvent { Position = transform.position, Radius = 12f, Source = _by }); }
            if (hit.normal.y > 0.6f && _velocity.magnitude < 0.9f) _resting = true;
            return true;
        }

        /// <summary>The nearest thing that stops it. Friends let it pass, but must not hide a wall behind them.</summary>
        bool Meets(Vector3 dir, float length, out RaycastHit hit, out Actor body)
        {
            hit = default; body = null; var n = Physics.SphereCastNonAlloc(transform.position, Radius, dir, Along, length, Mask, QueryTriggerInteraction.Ignore); var near = float.MaxValue;
            for (var k = 0; k < n; k++)
            {
                var h = Along[k]; if (h.distance >= near || _through && h.collider == _through || Friendly(h.collider, out var who) || h.distance <= 0f && !Into(ref h, dir)) continue;
                near = h.distance; hit = h; body = who;
            }
            return near < float.MaxValue;
        }

        /// <summary>What it touches before it has moved comes back from the cast with distance 0 and neither place nor direction. This finds both. False when it is on its way out: only then may it go on.</summary>
        bool Into(ref RaycastHit hit, Vector3 dir)
        {
            // A little larger than the real thing, so that a mere touch counts as well.
            if (!_ball) { _ball = new GameObject("Ball") { layer = Layers.Projectile }.AddComponent<SphereCollider>(); _ball.radius = Radius + 0.005f; _ball.transform.position = Vector3.down * 2000f; }
            var at = transform.position; var t = hit.collider.transform; if (!Physics.ComputePenetration(_ball, at, Quaternion.identity, hit.collider, t.position, t.rotation, out var normal, out var depth)) { normal = -dir; depth = _ball.radius - Radius - Gap; }
            hit.distance = 0f; hit.normal = normal; hit.point = at + normal * (depth - _ball.radius); return Vector3.Dot(dir, normal) < 0f;
        }

        /// <summary>The thrower and their own side do not stop it.</summary>
        bool Friendly(Collider c, out Actor body) { var box = c.GetComponent<Hitbox>(); body = box ? box.Owner : null; if (!box) return false; return !body || !body.IsAlive || body == _by || _by && !_by.IsHostileTo(body); }

        /// <summary>The word of the Mac that threw it.</summary>
        public void GoOffAt(Vector3 at) { transform.position = at; GoOff(); }
        public void StickTo(Transform to, Vector3 at)
        {
            transform.position = at; _velocity = Vector3.zero; _resting = true; _stuckTo = to; if (!to) return; _stuckAt = to.InverseTransformPoint(at); _stuckTurn = Quaternion.Inverse(to.rotation) * transform.rotation; _fuse = Mathf.Min(_fuse, 1.6f);
        }

        void GoOff()
        {
            var (at, kind, by, def, damage, flags) = (transform.position, _kind, _by, _def, _damage, _flags); if (!_echo) Throwables.Link?.WentOff(_number, at); Forget(); gameObject.SetActive(false); Pool.Push(this);
            switch (kind)
            {
                case ThrowKind.Flash: ThrowableService.Flashbang(by, at + Vector3.up * 0.1f); break;
                case ThrowKind.Smoke: ThrowableService.Smoke(by, at); break;
                case ThrowKind.Round: ThrowableService.Boom(by, def, at + Vector3.up * 0.05f, def.blastRadius, def.blastDamage * damage, flags, "explosion/launcher"); break;
                default: ThrowableService.Detonate(by, kind == ThrowKind.Sticky ? LethalType.Sticky : LethalType.Frag, at + Vector3.up * 0.05f); break;
            }
        }

        /// <summary>The pool outlives the match: whoever threw this would stay in memory there, and through him the whole match with its map. So it lets go when it has gone off, and when the scene goes while it still flies.</summary>
        void Forget() { if (_echo) ThrowableService.Over(_number); _echo = false; _by = null; _def = null; _stuckTo = null; _through = null; }
        void OnDestroy() => Forget();
    }
}
