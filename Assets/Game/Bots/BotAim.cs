using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// One hand on the mouse. A damped spring drags the crosshair to where the bot believes the target is; it overshoots and settles like a person's does.
    /// On top come a slow wander (nobody holds still) and recoil. Angles in degrees, x = yaw to the right, y = pitch up. Same result at any frame rate.
    /// </summary>
    public class BotAim
    {
        const float WanderTime = 0.32f;
        /// <summary>Crosshair without recoil.</summary>
        public Vector2 Angles;
        public Vector2 Recoil;
        /// <summary>Degrees between the crosshair and where the bot is trying to put it. The bot cannot feel its own wander, only this.</summary>
        public float Offset { get; private set; }
        public Vector2 Wander { get; private set; }
        Vector2 _vel, _rate, _lastWant; bool _fresh = true;

        public Vector3 Direction => ToDirection(Angles + Recoil);
        public static Vector3 ToDirection(Vector2 a) => Quaternion.Euler(-a.y, a.x, 0) * Vector3.forward;
        public static Vector2 ToAngles(Vector3 d) => new(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        public static Vector2 Delta(Vector2 from, Vector2 to) => new(Mathf.DeltaAngle(from.x, to.x), to.y - from.y);

        /// <summary>What a sight that magnifies (3x and scopes) leaves of the hand's error beyond 25 m, once it is up. It pays for the slower way up to the eye.</summary>
        public const float Magnified = 0.9f;
        public static float Sight(WeaponDef gun, float ads, float metres) => gun && gun.adsZoom >= 2.5f && ads >= gun.accurateAt && metres > 25f ? Magnified : 1f;

        public void Reset(float yaw) { Angles = new Vector2(yaw, 0); Recoil = Wander = _vel = _rate = Vector2.zero; Offset = 0; _fresh = true; }
        /// <summary>Call when switching to something else to look at, so the jump is not mistaken for a fast target.</summary>
        public void NewTarget() => _fresh = true;
        public void Kick(Vector2 degrees) => Recoil += degrees;
        /// <summary>A shove on the mouse from being hit.</summary>
        public void Flinch(Vector2 degrees) => _vel += degrees * 14f;

        public void Step(Vector2 want, float frequency, float damping, float maxRate, float wander, float recoilRecovery, float dt)
        {
            if (dt <= 0) return;
            if (wander > 0) { var k = Mathf.Exp(-dt / WanderTime); Wander = Wander * k + Gauss() * (wander * Mathf.Sqrt(1 - k * k)); }
            else Wander *= Mathf.Pow(2f, -dt / 0.15f);
            if (_fresh) { _rate = Vector2.zero; _fresh = false; }
            else _rate = Vector2.Lerp(Vector2.ClampMagnitude(Delta(_lastWant, want) / dt, 240f), _rate, Mathf.Pow(2f, -dt / 0.05f));
            _lastWant = want;

            var target = want + Wander; var w = frequency * 2f * Mathf.PI; var steps = Mathf.Clamp(Mathf.CeilToInt(dt * w * 3f), 1, 8); var h = dt / steps;
            for (var i = 0; i < steps; i++)
            {
                var acc = w * w * Delta(Angles, target) + 2f * damping * w * (_rate - _vel);
                _vel = Vector2.ClampMagnitude(_vel + Vector2.ClampMagnitude(acc, maxRate * 16f) * h, maxRate); Angles += _vel * h;
            }
            Angles = new Vector2(Mathf.Repeat(Angles.x + 180f, 360f) - 180f, Mathf.Clamp(Angles.y, -80f, 80f));
            Recoil = Vector2.MoveTowards(Recoil, Vector2.zero, recoilRecovery * dt);
            Offset = Delta(Angles, target).magnitude;
        }

        static Vector2 Gauss()
        {
            var r = Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(1e-6f, Random.value))); var a = Random.value * Mathf.PI * 2f;
            return new Vector2(r * Mathf.Cos(a), r * Mathf.Sin(a));
        }
    }
}
