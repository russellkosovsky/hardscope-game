using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Help for fingers, never for bots or the mouse: friction over a visible enemy, a short pull while the sights come up, and a little company for a target that strafes.
    /// It only ever works on top of the player's own movement: a still finger gets nothing, and moving away switches it off.
    /// </summary>
    public sealed class AimHelp
    {
        /// <summary>An enemy as an angle: where he is from the crosshair (x right, y up, degrees), how big he looks, and how he moves across the view.</summary>
        public struct Target { public Vector2 Off; public float Radius; public Vector2 Drift; }

        // By level: off, light, standard. Friction and Follow are shares, Pull is per second: 9 leaves a sixth of the error after the window.
        public static readonly float[] Friction = { 0f, 0.28f, 0.45f }, Pull = { 0f, 4.5f, 9f }, Follow = { 0f, 0.2f, 0.35f };
        public const float PullWindow = 0.2f, PullRange = 4f, PullMost = 2.5f, SeeRange = 120f, SeeCone = 14f;

        struct Seen { public Actor Actor; public Vector3 Last; public float NextLook, Stamp; public bool Visible; }
        readonly Seen[] _seen = new Seen[32]; int _count; bool _aiming; float _raised = 9f, _time, _pulled; bool _refused;
        /// <summary>For the diagnostics view and the tests.</summary>
        public float Slowing { get; private set; }
        public Vector2 Added { get; private set; }

        public Vector2 Apply(in LookContext c, Vector2 look, AimEngine aim, int level)
        {
            Slowing = 0; Added = Vector2.zero; _time += c.DeltaTime; level = Mathf.Clamp(level, 0, 2);
            if (level == 0 || !c.Shooter || !Nearest(c, out var t)) { _aiming = aim.AimHeld; return look; }
            return Work(t, look, c.Zoom, aim.MovingSpeed, aim.LastMoved > 0 && aim.NewestTouch - aim.LastMoved < 0.3, aim.AimHeld, c.Ads, c.DeltaTime, level, c.Climb);
        }

        /// <summary>The arithmetic alone, for tests: what the look becomes with this target.</summary>
        public Vector2 Work(in Target t, Vector2 look, float zoom, float fingerSpeed, bool movedLately, bool aimHeld, float ads, float dt, int level, Vector2 climb = default)
        {
            if (aimHeld && !_aiming) { _raised = 0f; _pulled = 0f; _refused = !movedLately; }
            _aiming = aimHeld; _raised += dt; zoom = Mathf.Max(1f, zoom);
            var dist = t.Off.magnitude; var moving = fingerSpeed > 5f && look != Vector2.zero; var own = look;

            // Friction: full on the body, fading over a margin; a flick passes through almost free.
            var margin = t.Radius * 1.2f + 1.6f / zoom; var near = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(t.Radius, t.Radius + margin, dist)); var flick = Mathf.InverseLerp(500f, 150f, fingerSpeed);
            Slowing = Friction[level] * near * Mathf.Lerp(0.25f, 1f, flick); look *= 1f - Slowing; look += new Vector2(Against(own.x, climb.x), Against(own.y, climb.y)) * Slowing;   // pulling a climbing gun back down is staying on the target, not leaving it

            var add = Vector2.zero;
            if (moving && near > 0f) add += t.Drift * (dt * Follow[level] * near); // rotational follow
            if (_raised <= PullWindow && !_refused && dist < PullRange)
            {
                // The flick itself is the player's; what is left over as it ends is where help is due. Steering clearly away refuses it.
                if (fingerSpeed > 60f && Vector2.Dot(own, t.Off) < 0f && dist > t.Radius * 2f && ads > 0.4f) _refused = true;
                var step = t.Off * ((1f - Mathf.Exp(-Pull[level] * dt)) * Mathf.InverseLerp(260f, 90f, fingerSpeed) * Mathf.InverseLerp(PullRange, PullRange * 0.6f, dist));
                step = Vector2.ClampMagnitude(step, PullMost - _pulled); _pulled += step.magnitude; add += step;
            }
            Added = add; return look + add;
        }

        static float Against(float move, float climb) => move * climb < 0f ? Mathf.Sign(move) * Mathf.Min(Mathf.Abs(move), Mathf.Abs(climb)) : 0f;

        /// <summary>The visible enemy closest to the crosshair, as an angle.</summary>
        bool Nearest(in LookContext c, out Target best)
        {
            best = default; var found = false; var bestScore = SeeCone; var inverse = Quaternion.Inverse(c.View);
            foreach (var a in Actor.All)
            {
                if (!a || !a.IsAlive || !c.Shooter.IsHostileTo(a)) continue;
                var chest = Vector3.Lerp(a.BodyCenter, a.EyePosition, 0.45f); var to = chest - c.Eye; var d = to.magnitude; if (d is > SeeRange or < 0.5f) continue;
                var local = inverse * to; if (local.z <= 0f) continue;
                var off = new Vector2(Mathf.Atan2(local.x, local.z), Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude)) * Mathf.Rad2Deg; var size = off.magnitude; if (size > bestScore) continue;
                ref var s = ref Track(a); if (_time >= s.NextLook) { s.NextLook = _time + 0.05f; s.Visible = Visible(c.Eye, chest, a.EyePosition); }
                var world = to / d; var before = _time - s.Stamp < c.DeltaTime * 1.5f ? s.Last : Vector3.zero; s.Last = world; s.Stamp = _time; if (!s.Visible) continue;
                var drift = Vector2.zero; if (before != Vector3.zero && c.DeltaTime > 0f) { var p = inverse * before; drift = new Vector2(off.x - Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, off.y - Mathf.Atan2(p.y, new Vector2(p.x, p.z).magnitude) * Mathf.Rad2Deg) / c.DeltaTime; if (drift.sqrMagnitude > 120f * 120f) drift = Vector2.zero; }
                bestScore = size; found = true; best = new Target { Off = off, Radius = Mathf.Atan2(0.28f, d) * Mathf.Rad2Deg, Drift = drift };
            }
            return found;
        }
        ref Seen Track(Actor a)
        {
            for (var i = 0; i < _count; i++) if (_seen[i].Actor == a) return ref _seen[i];
            var slot = _count < _seen.Length ? _count++ : 0; for (var i = 0; i < _count; i++) if (!_seen[i].Actor || !_seen[i].Actor.IsAlive) { slot = i; break; }
            _seen[slot] = new Seen { Actor = a }; return ref _seen[slot];
        }
        static bool Visible(Vector3 eye, Vector3 chest, Vector3 head) => Clear(eye, chest) || Clear(eye, head);
        static bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, Layers.SightMask, QueryTriggerInteraction.Ignore) && !SmokeVolumes.Blocks(a, b);
    }
}
