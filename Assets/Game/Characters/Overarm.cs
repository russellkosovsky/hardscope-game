using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A grenade thrown with everything a man has: out of the pouch, arm and shoulder far back, hips first, then the back uncoils, the arm whips over the shoulder and follows through across the body.
    /// It leaves the hand after half a second, as in the hands of bots and player. Keys by the clock, a smooth curve through them.
    /// </summary>
    static class Overarm
    {
        public const float Seconds = 0.95f, Release = 0.5f, Grab = 0.13f; const int Size = 10;
        /// <summary>Second; hand from the left shoulder (right, up, ahead; metres); wrist (degrees up from straight ahead); back: turned right, bent forward, leaning left (degrees); hips ahead and down (metres).</summary>
        static readonly float[] Keys =
        {
            0.00f, -0.02f, -0.20f, 0.36f, 10, 0, 0, 0, 0, 0,
            0.10f, 0.06f, -0.27f, 0.17f, -65, -6, 4, 0, 0, 0.005f,
            0.16f, 0.03f, -0.27f, 0.17f, -60, -14, 3, 0, -0.01f, 0.01f,
            0.24f, -0.30f, -0.10f, 0.02f, 20, -38, -3, 3, -0.035f, 0.02f,
            0.34f, -0.24f, 0.17f, -0.30f, 118, -60, -11, 6, -0.06f, 0.03f,
            0.41f, -0.19f, 0.24f, -0.33f, 124, -58, -11, 4, -0.02f, 0.04f,
            0.46f, -0.12f, 0.40f, -0.17f, 108, -30, -3, -5, 0.03f, 0.045f,
            0.50f, 0.04f, 0.43f, 0.08f, 74, -2, 8, -12, 0.065f, 0.05f,
            0.54f, 0.16f, 0.27f, 0.36f, 30, 16, 17, -14, 0.085f, 0.055f,
            0.60f, 0.25f, -0.03f, 0.42f, -25, 28, 25, -12, 0.10f, 0.065f,
            0.70f, 0.30f, -0.34f, 0.24f, -62, 30, 20, -5, 0.08f, 0.05f,
            0.82f, 0.16f, -0.30f, 0.28f, -30, 12, 8, 0, 0.03f, 0.02f,
            0.95f, -0.02f, -0.20f, 0.36f, 10, 0, 0, 0, 0, 0
        };
        public struct Moment { public Vector3 Hand, Back, Hips; public float Wrist, Arm; }

        public static Moment At(float t)
        {
            var n = Keys.Length / Size; var i = 0; while (i < n - 2 && t >= Keys[(i + 1) * Size]) i++; var a = Keys[i * Size]; var b = Keys[(i + 1) * Size]; var u = Mathf.Clamp01((t - a) / (b - a)); Moment m;
            m.Hand = new Vector3(K(1), K(2), K(3)); m.Wrist = K(4); m.Back = new Vector3(K(6), K(5), K(7)); m.Hips = new Vector3(0f, -K(9), K(8)); m.Arm = Mathf.SmoothStep(0, 1, t / 0.09f) * (1f - Mathf.SmoothStep(0, 1, (t - 0.76f) / 0.19f)); return m;
            float K(int c)
            {
                float P(int k) => Keys[Mathf.Clamp(k, 0, n - 1) * Size + c]; float S(int k) => k <= 0 || k >= n - 1 ? 0f : (P(k + 1) - P(k - 1)) / (Keys[(k + 1) * Size] - Keys[(k - 1) * Size]); var h = b - a; var uu = u * u; var uuu = uu * u;
                return P(i) * (2 * uuu - 3 * uu + 1) + S(i) * h * (uuu - 2 * uu + u) + P(i + 1) * (3 * uu - 2 * uuu) + S(i + 1) * h * (uuu - uu);
            }
        }
    }
}
