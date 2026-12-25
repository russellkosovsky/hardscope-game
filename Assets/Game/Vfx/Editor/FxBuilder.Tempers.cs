using UnityEngine;

namespace Hardscope.EditorTools
{
    public static partial class FxBuilder
    {
        /// <summary>What the second forging does to the dead (ZmTempers). Fire is fire/body, lightning is weapon/arc and zm/arc_hit; cold and the violet burst are made here. Short and thin: several a second, in a crowd one still has to aim at.</summary>
        static void Tempers()
        {
            Color ice = C(0.62f, 0.86f, 1f), violet = C(0.72f, 0.12f, 1f);
            E("zm/frost", 1f, f =>
            {
                f.E.lights = new[] { Light(ice, 5, 4, 0.35f) };
                f.Add("Breath", "Puff").Burst(4, 6).Life(0.5f, 0.95f).Speed(0.4f, 1.4f).Size(0.35f, 0.6f).Grow(0.5f, 1.9f).Sphere(0.25f).Drag(3).Gravity(0.08f).Rot().Dust().Color(C(0.70f, 0.88f, 1f, 0.42f)).Fade(0.1f);
                f.Add("Glints", "White").Burst(12, 18).Life(0.3f, 0.8f).Speed(0.6f, 2.6f).Size(0.008f, 0.02f).Sphere(0.3f).Drag(2).Gravity(0.35f).Still(4, 4, 9).Color(ice * 0.5f).Fade(0.3f);
            });
            E("zm/frost_break", 1.8f, f =>
            {
                f.E.lights = new[] { Light(ice, 16, 6, 0.3f) };
                f.Add("Flash", "White").Burst(1).Life(0.09f).Size(1.3f).Still(4, 4, 2).Color(ice * 0.3f);
                f.Add("Shards", "Chip").Burst(26, 38).Life(0.7f, 1.4f).Speed(2f, 6.5f).Size(0.03f, 0.10f).Sphere(0.25f).Gravity(1).Rot().Spin(-700, 700).Still(4, 4).Color(C(1.9f, 2.5f, 2.9f), C(1.3f, 1.9f, 2.3f)).Collide(0.25f, 0.4f);
                f.Add("Splinters", "White").Burst(24, 34).Life(0.3f, 0.9f).Speed(2f, 7f).Size(0.008f, 0.022f).Sphere(0.2f).Gravity(0.8f).Stretch(0.012f).Still(4, 4, 9).Color(ice * 0.6f).Fade(0.4f);
                f.Add("Cold", "Puff").Burst(8, 11).Life(0.6f, 1.3f).Speed(1.2f, 3.6f).Size(0.5f, 0.9f).Grow(0.5f, 2.2f).Sphere(0.2f).Drag(3.5f).Gravity(0.05f).Rot().Dust().Color(C(0.72f, 0.90f, 1f, 0.5f)).Fade(0.1f);
            });
            E("zm/temper_burst", 1.3f, f =>
            {
                f.E.lights = new[] { Light(violet, 34, 8, 0.32f) };
                f.Add("Flash", "White").Burst(1).Life(0.1f).Size(1.5f).Still(4, 4, 2).Color(C(0.5f, 0.2f, 0.6f));
                f.Add("Wave", "White").Burst(1).Life(0.26f).Size(4.6f).Grow(0.15f, 1f, 0.5f).Still(4, 4, 6).Color(violet * 0.32f).Fade(0.05f);
                f.Add("Sparks", "White").Burst(30, 42).Life(0.25f, 0.65f).Speed(4f, 12f).Size(0.010f, 0.024f).Sphere(0.15f).Drag(2.5f).Gravity(0.4f).Stretch(0.02f).Still(4, 4, 1).Color(violet * 0.8f, C(0.6f, 0.4f, 0.7f)).Fade(0.4f);
                f.Add("Smoke", "Smoke").Burst(4, 6).Life(0.5f, 1.1f).Speed(1f, 3f).Size(0.5f, 0.9f).Grow(0.5f, 2.2f).Sphere(0.2f).Drag(3).Rot().Loop(8, 8).Color(C(0.26f, 0.12f, 0.32f, 0.5f)).Alpha((0, 0), (0.1f, 1), (1, 0));
                f.Add("Splash", "BloodBurst").Burst(2, 3).Life(0.35f, 0.55f).Speed(1, 4).Size(0.6f, 1f).Sphere(0.05f).Gravity(0.4f).Rot().Sheet(6, 5).Fade(0.6f);
            });
        }
    }
}
