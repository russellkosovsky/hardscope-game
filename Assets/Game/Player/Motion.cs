using UnityEngine;

namespace Hardscope
{
    /// <summary>A value that moves to its target fast and without overshoot. Exact at any frame rate.</summary>
    public struct Eased
    {
        public float Value, Velocity;
        public Eased(float v) { Value = v; Velocity = 0f; }
        /// <summary>settle = seconds to cover about 95 % of the way.</summary>
        public float Step(float target, float settle, float dt)
        {
            if (settle <= 1e-4f) { Value = target; Velocity = 0f; return Value; }
            var w = 4.74f / settle; var x = Value - target; var k = Velocity + w * x; var e = Mathf.Exp(-w * dt);
            Value = target + (x + k * dt) * e; Velocity = (Velocity - w * k * dt) * e;
            return Value;
        }
    }

    public static class Fov
    {
        /// <summary>The setting is horizontal at 16:9, so wider screens see more, not less height.</summary>
        public static float Vertical(float horizontal169) => 2f * Mathf.Atan(Mathf.Tan(horizontal169 * 0.5f * Mathf.Deg2Rad) * 9f / 16f) * Mathf.Rad2Deg;
        public static float Zoomed(float vertical, float zoom) => 2f * Mathf.Atan(Mathf.Tan(vertical * 0.5f * Mathf.Deg2Rad) / Mathf.Max(0.1f, zoom)) * Mathf.Rad2Deg;
        /// <summary>How many times bigger things look at one vertical field of view than at another.</summary>
        public static float Magnification(float from, float to) => Mathf.Tan(from * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(to * 0.5f * Mathf.Deg2Rad);
    }

    public static class Curve
    {
        public static float OutQuad(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }
        public static float OutCubic(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }
        public static float InOut(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        public static float Window(float t, float from, float to) => InOut(Mathf.InverseLerp(from, to, t));
        public static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }
}
