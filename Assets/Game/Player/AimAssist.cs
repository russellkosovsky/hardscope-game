using UnityEngine;

namespace Hardscope
{
    /// <summary>Light help for sticks only: the view slows over an enemy and drifts with one that crosses it. The trackpad has its own.</summary>
    public sealed class AimAssist
    {
        const float Range = 45f, Reach = 4.5f;
        Actor _target; Vector2 _last; float _scan;

        public Vector2 Apply(Vector2 look, Vector2 move, PlayerActor p, float dt)
        {
            if ((_scan -= dt) <= 0f || _target && !_target.IsAlive) { _scan = 0.05f; var was = _target; _target = Pick(p); if (_target != was && _target) _last = Angles(p, _target); }
            if (!_target) return look;
            var at = Angles(p, _target); var moved = new Vector2(Mathf.DeltaAngle(_last.x, at.x), at.y - _last.y); _last = at;
            var off = new Vector2(Mathf.DeltaAngle(p.View.AimYaw, at.x), at.y - p.View.AimPitch).magnitude; var near = 1f - Mathf.Clamp01(off * p.View.Zoom / (Reach * p.View.Zoom)); if (near <= 0f) return look;
            look *= Mathf.Lerp(1f, 0.55f, near);
            if (look != Vector2.zero || move.sqrMagnitude > 0.05f) look += Vector2.ClampMagnitude(moved, 60f * dt) * (0.35f * near);
            return look;
        }

        static Vector2 Angles(PlayerActor p, Actor a) { var d = a.BodyCenter + Vector3.up * 0.2f - p.EyePosition; return new Vector2(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(d.y, Curve.Flat(d).magnitude) * Mathf.Rad2Deg); }

        static Actor Pick(PlayerActor p)
        {
            Actor best = null; var angle = Reach;
            foreach (var a in Actor.All)
            {
                if (!a.IsAlive || !p.IsHostileTo(a)) continue;
                var to = a.BodyCenter - p.EyePosition; if (to.sqrMagnitude > Range * Range) continue; var off = Vector3.Angle(to, p.AimDirection);
                if (off < angle && !Physics.Linecast(p.EyePosition, a.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore) && !SmokeVolumes.Blocks(p.EyePosition, a.BodyCenter)) { angle = off; best = a; }
            }
            return best;
        }
    }
}
