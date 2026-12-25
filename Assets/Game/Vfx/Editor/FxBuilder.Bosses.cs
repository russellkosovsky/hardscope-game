using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>What belongs to the Butler, the Gardener and the General (Zombies/Boss). On the floor unless it says otherwise; +Z ahead of him.</summary>
    public static partial class FxBuilder
    {
        static void Bosses()
        {
            Color glow = C(1f, 0.52f, 0.20f), silver = C(0.85f, 0.92f, 1f), earth = C(0.30f, 0.24f, 0.18f), soot = C(0.045f, 0.042f, 0.04f, 0.8f), soot2 = C(0.10f, 0.095f, 0.09f, 0.7f), steam = C(0.85f, 0.87f, 0.88f, 0.5f);
            // ---- they come and go
            E("boss/soot", 3.2f, f =>
            {
                f.E.lights = new[] { Light(glow, 7, 6, 1.6f, 0, Vector3.up * 0.8f) }; f.Add("Column", "Smoke").Rate(26, 1.3f).Life(0.9f, 1.7f).Speed(0.9f, 2.2f).Size(0.6f, 1f).Grow(0.5f, 1.9f).Cone(8, 0.35f).Drag(1f).Rot().Spin(-40, 40).Loop(8, 8).Color(soot, soot2).Alpha((0, 0), (0.15f, 1), (0.6f, 0.8f), (1, 0)).At(Vector3.up * 0.1f, Up).Max(60);
                f.Add("Foot", "Smoke").Burst(9, 12).Life(1.1f, 2f).Speed(1.4f, 3f).Size(0.5f, 0.8f).Grow(0.5f, 2f).Circle(0.3f).Drag(3).Rot().Loop(8, 8).Color(soot, soot2).Fade(0.15f).At(Vector3.up * 0.25f, Up); f.Add("Embers", "Spark").Rate(60, 1.4f).Life(0.7f, 1.8f).Speed(0.6f, 2.4f).Size(0.005f, 0.012f).Cone(20, 0.4f).Gravity(-0.05f).Noise(1f, 0.8f).Still(4, 4, 9).Fade(0.4f).At(Vector3.up * 0.1f, Up);
            });
            E("boss/earth", 3.4f, f =>
            {
                f.E.shake = 0.4f; f.E.shakeRadius = 18; f.Add("Heave", "Puff").Rate(18, 1.8f).Life(0.8f, 1.6f).Speed(0.9f, 2.6f).Size(0.4f, 0.75f).Grow(0.5f, 2.2f).Cone(38, 0.6f).Drag(3).Gravity(0.15f).Rot().Dust().Color(earth * 1.1f, C(0.42f, 0.35f, 0.27f, 0.75f)).Fade(0.1f).At(Vector3.zero, Up);
                f.Add("Clods", "Chip").Rate(60, 1.8f).Life(0.6f, 1.2f).Speed(2f, 5.5f).Size(0.03f, 0.10f).Cone(38, 0.5f).Gravity(1.1f).Rot().Spin(-500, 500).Still(4, 4).Color(earth * 0.5f, earth * 1.1f).Collide(0.15f, 0.5f).At(Vector3.zero, Up);
            });
            E("boss/embers_in", 2.6f, f =>
            {
                f.E.lights = new[] { Light(glow, 14, 9, 1.4f, 0, Vector3.up * 1.2f) }; f.Add("Drawn", "Spark").Rate(130, 0.9f).Life(0.5f, 0.8f).Speed(-5f, -3f).Size(0.007f, 0.016f).Sphere(2.8f).Stretch(0.03f).Still(4, 4, 9).Alpha((0, 0), (0.4f, 1), (1, 1)).At(Vector3.up * 1.2f).Max(140);
                f.Add("Rise", "FlameLick").Rate(30, 1f).Delay(0.35f).Life(0.45f, 0.85f).Speed(0.6f, 1.6f).Size(0.7f, 1.3f).Box(new Vector3(0.7f, 0.7f, 0.05f)).Gravity(-0.2f).Loop(16, 5).Rot(-15, 15).Alpha((0, 0), (0.2f, 1), (1, 0)).At(Vector3.up * 0.4f, Up); f.Add("Smoke", "Smoke").Burst(6, 8, 0.6f).Life(1.1f, 1.9f).Speed(0.6f, 1.6f).Size(0.6f, 1f).Grow(0.5f, 2.2f).Circle(0.4f).Rot().Loop(8, 8).Color(soot2).Alpha((0, 0), (0.2f, 1), (1, 0)).At(Vector3.up * 0.6f, Up);
            });
            E("boss/vanish", 2.6f, f =>
            {
                f.Add("Fall", "Smoke").Burst(16, 20).Life(0.9f, 1.8f).Speed(0.3f, 1.4f).Size(0.6f, 1.1f).Grow(0.6f, 1.7f).Box(new Vector3(0.6f, 0.6f, 2f)).Gravity(0.10f).Drag(1.4f).Rot().Loop(8, 8).Color(soot, soot2).Alpha((0, 0), (0.1f, 1), (0.6f, 0.7f), (1, 0)).At(Vector3.up * 1.1f, Up);
                f.Add("Flakes", "Chip").Burst(70, 90).Life(0.8f, 2f).Speed(0.4f, 2f).Size(0.010f, 0.035f).Box(new Vector3(0.6f, 0.6f, 2f)).Gravity(0.12f).Drag(1f).Noise(1.2f, 0.8f).Rot().Spin(-400, 400).Still(4, 4).Color(C(0.03f, 0.028f, 0.025f), C(0.14f, 0.13f, 0.12f)).Fade(0.6f).At(Vector3.up * 1.1f, Up); f.Add("Embers", "Spark").Burst(40, 55).Life(0.4f, 1.3f).Speed(0.5f, 2.6f).Size(0.005f, 0.012f).Box(new Vector3(0.6f, 0.6f, 2f)).Drag(1f).Noise(1.6f, 0.9f).Still(4, 4, 9).Fade(0.3f).At(Vector3.up * 1.1f, Up);
            });
            E("boss/fall", 4f, f =>
            {
                f.E.lights = new[] { Light(glow, 22, 12, 0.9f, 0, Vector3.up * 1.2f) }; f.Add("Front", "Skirt").Burst(14).Life(0.8f, 1.4f).Speed(6, 9).Size(0.7f, 1.2f).Grow(0.5f, 2f).Circle(0.4f).Drag(3f).Rot().Dust().Color(C(0.35f, 0.32f, 0.30f, 0.45f)).Fade(0.1f).At(Vector3.up * 0.3f, Up);
                f.Add("Ash", "Chip").Burst(90, 110).Life(1.8f, 3.6f).Speed(1f, 5f).Size(0.010f, 0.035f).Hemi(0.5f).Gravity(0.05f).Drag(2f).Noise(1f, 0.6f).Rot().Spin(-300, 300).Still(4, 4).Color(C(0.03f, 0.028f, 0.025f), C(0.16f, 0.15f, 0.14f)).Alpha((0, 1), (0.7f, 1), (1, 0)).At(Vector3.up * 0.8f, Up).Max(120); f.Add("Embers", "Spark").Burst(80, 100).Life(0.8f, 2.6f).Speed(1f, 6f).Size(0.006f, 0.015f).Hemi(0.4f).Gravity(-0.02f).Drag(2f).Noise(1.6f, 0.8f).Still(4, 4, 9).Fade(0.3f).At(Vector3.up * 0.8f, Up).Max(110);
            });
            // ---- the Butler. glint: light runs over the tray, throw or blow is coming
            E("boss/glint", 0.7f, f => { f.E.lights = new[] { Light(silver, 2.2f, 3.5f, 0.35f, 0, Vector3.up * 0.4f) }; f.Add("Star", "White").Burst(1).Life(0.55f).Size(1.5f).Grow(0.2f, 1f, 0.5f).Still(4, 4, 3).Spin(60, 60).Color(silver * 0.5f).Alpha((0, 0), (0.35f, 1), (1, 0)).Nearer(1f); f.Add("Core", "White").Burst(1).Life(0.45f).Size(0.7f).Still(4, 4, 2).Color(silver * 0.35f).Alpha((0, 0), (0.4f, 1), (1, 0)).Nearer(1f); });
            E("boss/tray_hit", 0.7f, f => { f.E.lights = new[] { Light(C(1f, 0.85f, 0.6f), 5, 3.5f, 0.08f) }; f.Add("Sparks", "Spark").Burst(10, 16).Life(0.12f, 0.45f).Speed(3, 9).Size(0.005f, 0.010f).Cone(48).Gravity(1).Stretch(0.02f).Still(4, 4, 1).Color(C(1, 1, 1), C(0.7f, 0.7f, 0.8f)).Fade(0.4f); f.Add("Flash", "White").Burst(1).Life(0.07f).Size(0.35f, 0.5f).Still(4, 4, 3).Rot().Color(C(0.35f, 0.33f, 0.28f)); });
            E("boss/bell", 1.6f, f => { f.Add("Ring", "Amber").Burst(3, 3).Life(1.1f).Size(5.5f).Grow(0.05f, 1f, 0.5f).Still(4, 4, 6).Color(C(0.20f, 0.18f, 0.14f)).Alpha((0, 0), (0.1f, 1), (1, 0)); f.Add("Motes", "Amber").Burst(20, 28).Life(0.6f, 1.3f).Speed(1f, 3f).Size(0.006f, 0.014f).Sphere(0.1f).Drag(2f).Still(4, 4, 9).Fade(0.3f); });
            // the waiter's glass, and the Butler drinks
            E("boss/wine", 0, f => { f.E.lights = new[] { Light(C(1f, 0.08f, 0.06f), 3.5f, 4, 1, 0, Vector3.zero, true) }; f.Add("Glow", "Glow").Rate(5).Life(0.5f).Size(0.55f, 0.7f).Still(4, 4, 2).Color(C(0.35f, 0.02f, 0.015f)).Alpha((0, 0), (0.5f, 1), (1, 0)).Stick().Prewarm(); f.Add("Drops", "Glow").Rate(14).Life(0.5f, 1f).Speed(0.1f, 0.5f).Size(0.012f, 0.024f).Sphere(0.15f).Gravity(0.35f).Still(4, 4, 0).Color(C(0.6f, 0.03f, 0.02f)).Fade(0.4f); });
            E("boss/drinks", 1.6f, f => { f.E.lights = new[] { Light(C(1f, 0.08f, 0.06f), 9, 6, 0.8f) }; f.Add("Rise", "Glow").Burst(40, 50).Life(0.6f, 1.2f).Speed(0.6f, 1.8f).Size(0.012f, 0.028f).Box(new Vector3(0.8f, 0.8f, 1.8f)).Gravity(-0.15f).Noise(0.6f, 0.8f).Still(4, 4, 0).Color(C(0.8f, 0.04f, 0.03f)).Fade(0.4f).At(Vector3.zero, Up); });
            E("boss/slam", 2.2f, f => { f.Add("Front", "Skirt").Burst(12).Life(0.5f, 0.9f).Speed(7, 10).Size(0.5f, 0.9f).Grow(0.5f, 1.9f).Circle(0.3f).Drag(3f).Rot().Dust().Color(C(0.62f, 0.58f, 0.52f, 0.5f)).Fade(0.1f).At(Vector3.up * 0.2f, Up); f.Add("Chips", "Chip").Burst(26, 34).Life(0.5f, 1.1f).Speed(2f, 6f).Size(0.010f, 0.045f).Hemi(0.25f).Gravity(1.1f).Rot().Spin(-500, 500).Still(4, 4).Color(C(0.35f, 0.32f, 0.28f), C(0.6f, 0.56f, 0.5f)).Collide(0.2f, 0.5f).At(Vector3.up * 0.05f, Up); });
            // ---- the Gardener. stirs: here they will come, as wide as they will be
            E("boss/root_stirs", 1.5f, f =>
            {
                f.Add("Rim", "Puff").Rate(26, 0.9f).Life(0.35f, 0.7f).Speed(0.3f, 0.9f).Size(0.16f, 0.30f).Grow(0.6f, 1.8f).Circle(0.95f, 0.15f).Gravity(0.05f).Drag(2).Rot().Dust().Color(earth * 1.2f, C(0.44f, 0.36f, 0.28f, 0.8f)).Fade(0.1f).At(Vector3.up * 0.04f, Up); f.Add("Crumbs", "Chip").Rate(75, 0.9f).Life(0.25f, 0.5f).Speed(0.8f, 2.2f).Size(0.012f, 0.045f).Circle(0.9f, 1).Gravity(1f).Rot().Spin(-400, 400).Still(4, 4).Color(earth * 0.4f, earth).At(Vector3.up * 0.03f, Up).Max(80);
                f.Add("Dark", "Smoke").Burst(3).Life(1.1f).Size(2.2f, 2.5f).Flat().Rot().Loop(8, 8).Color(C(0.03f, 0.024f, 0.018f, 0.8f)).Alpha((0, 0), (0.25f, 1), (0.85f, 1), (1, 0)).At(Vector3.up * 0.05f);
            });
            E("boss/root_breaks", 2f, f => { f.Add("Burst", "Puff").Burst(6, 8).Life(0.6f, 1.2f).Speed(1.5f, 4f).Size(0.35f, 0.6f).Grow(0.5f, 2f).Cone(35, 0.5f).Drag(3.5f).Gravity(0.2f).Rot().Dust().Color(earth * 1.1f, C(0.42f, 0.35f, 0.27f, 0.75f)).Fade(0.1f).At(Vector3.zero, Up); f.Add("Clods", "Chip").Burst(24, 34).Life(0.5f, 1.1f).Speed(3f, 7.5f).Size(0.02f, 0.08f).Cone(32, 0.6f).Gravity(1.2f).Rot().Spin(-600, 600).Still(4, 4).Color(earth * 0.5f, earth * 1.1f).Collide(0.15f, 0.5f).At(Vector3.zero, Up); });
            // ---- the General. coat: on his body, at the height of his chest, until it is put out
            E("boss/coat", 0, f =>
            {
                f.E.lights = new[] { Light(glow, 9, 7, 1, 0, Vector3.zero, true) }; var tall = new Vector3(0.75f, 0.55f, 1.7f); f.Add("Flames", "FlameLick").Rate(38).Life(0.35f, 0.75f).Speed(0.1f, 0.6f).Size(0.45f, 0.85f).Box(tall).Gravity(-0.35f).Loop(16, 5).Rot(-18, 18).Alpha((0, 0), (0.2f, 1), (1, 0)).At(Vector3.up * -0.1f, Up).Max(40); f.Add("Glow", "FireWisp").Rate(14).Life(0.3f, 0.55f).Size(0.6f, 1f).Box(tall).Gravity(-0.2f).Rot().Loop(8, 8).Alpha((0, 0), (0.3f, 0.6f), (1, 0)).At(Vector3.zero, Up);
                f.Add("Smoke", "Smoke").Rate(5).Life(1f, 2f).Speed(0.4f, 0.9f).Size(0.4f, 0.7f).Grow(0.5f, 2.2f).Sphere(0.3f).Gravity(-0.08f).Rot().Loop(8, 8).Color(C(0.10f, 0.095f, 0.09f, 0.4f)).Alpha((0, 0), (0.2f, 1), (1, 0)).At(Vector3.up * 0.9f); f.Add("Embers", "Spark").Rate(26).Life(0.6f, 1.6f).Speed(0.4f, 1.6f).Size(0.005f, 0.012f).Box(tall).Gravity(-0.08f).Noise(1f, 0.9f).Still(4, 4, 9).Fade(0.3f).At(Vector3.zero, Up);
            });
            E("boss/coat_hit", 0.8f, f => { f.Add("Lick", "FireWisp").Burst(2, 3).Life(0.18f, 0.32f).Speed(0.5f, 1.6f).Size(0.3f, 0.5f).Sphere(0.05f).Rot().Loop(8, 8).Alpha((0, 1), (1, 0)); f.Add("Embers", "Spark").Burst(9, 14).Life(0.25f, 0.8f).Speed(1.5f, 5f).Size(0.005f, 0.011f).Cone(55).Drag(2f).Gravity(0.1f).Still(4, 4, 9).Fade(0.3f); });
            E("boss/steam", 1.8f, f => f.Add("Steam", "Steam").Rate(12, 1f).Life(0.9f, 1.6f).Speed(0.9f, 1.8f).Size(0.6f, 1f).Grow(0.4f, 2f).Cone(14, 0.35f).Gravity(-0.03f).Rot(-15, 15).Loop(16, 4).Color(steam).Alpha((0, 0), (0.15f, 1), (1, 0)).At(Vector3.up * 0.3f, Up));
            E("boss/douse", 3f, f =>
            {
                f.Add("Water", "WaterBurst").Burst(5, 7).Life(0.35f, 0.6f).Speed(0.8f, 2.5f).Size(1.1f, 1.8f).Sphere(0.3f).Gravity(0.6f).Rot().Sheet(6, 5).Fade(0.5f); f.Add("Drops", "Drop").Burst(50, 70).Life(0.5f, 1f).Speed(2, 6).Size(0.010f, 0.03f).Sphere(0.4f).Gravity(1).Still(4, 4).Color(C(0.8f, 0.86f, 0.9f, 0.8f));
                f.Add("Steam", "Steam").Rate(22, 1.4f).Life(1f, 1.9f).Speed(0.9f, 2.6f).Size(0.8f, 1.4f).Grow(0.4f, 2.1f).Cone(28, 0.45f).Drag(0.8f).Gravity(-0.03f).Rot(-20, 20).Loop(16, 4).Color(steam).Alpha((0, 0), (0.12f, 1), (1, 0)).At(Vector3.zero, Up);
            });
            E("boss/slash", 0.6f, f => { f.Add("Arc", "Spark").Burst(46, 60).Life(0.12f, 0.35f).Speed(7, 13).Size(0.006f, 0.014f).Box(new Vector3(1.6f, 0.25f, 0.5f)).Drag(3f).Stretch(0.03f).Still(4, 4, 1).Fade(0.3f).At(Vector3.forward * 0.8f); f.Add("Fire", "FireWisp").Burst(6, 8).Life(0.15f, 0.3f).Speed(4, 7).Size(0.4f, 0.7f).Box(new Vector3(1.8f, 0.2f, 0.4f)).Drag(4f).Rot().Loop(8, 8).Alpha((0, 0.8f), (1, 0)).At(Vector3.forward * 0.9f); });
            E("boss/brand", 0, f => { f.E.lights = new[] { Light(glow, 9, 7, 1, 0, Vector3.zero, true) }; f.Add("Ball", "FireWisp").Rate(40).Life(0.15f, 0.32f).Size(0.4f, 0.65f).Sphere(0.06f).Rot().Loop(8, 8).Alpha((0, 0.3f), (0.3f, 1), (1, 0)); f.Add("Tail", "Spark").Rate(70).Life(0.3f, 0.8f).Speed(0.2f, 1f).Size(0.006f, 0.014f).Sphere(0.12f).Gravity(0.15f).Still(4, 4, 9).Fade(0.3f); f.Add("Smoke", "Smoke").Rate(16).Life(0.5f, 0.9f).Size(0.25f, 0.4f).Grow(0.6f, 2f).Rot().Loop(8, 8).Color(C(0.10f, 0.095f, 0.09f, 0.45f)).Fade(0.1f); });
            E("boss/brand_mark", 1.1f, f => { f.Add("Ring", "Glow").Burst(1).Life(1f).Size(3.3f).Grow(1.25f, 1f, 0.9f).Flat().Still(4, 4, 6).Color(C(0.5f, 0.42f, 0.35f)).Alpha((0, 0), (0.25f, 1), (0.9f, 1), (1, 0)).At(Vector3.up * 0.03f); f.Add("Heat", "Spark").Rate(40, 0.9f).Life(0.3f, 0.7f).Speed(0.3f, 1f).Size(0.004f, 0.009f).Circle(1.4f, 1).Still(4, 4, 9).Fade(0.3f).At(Vector3.up * 0.05f, Up); });
            E("boss/brand_ground", 0, f =>
            {
                f.E.lights = new[] { Light(glow, 9, 7, 1, 0, Vector3.up * 0.6f, true) }; f.Add("Splash", "FireWisp").Burst(12, 15).Life(0.25f, 0.5f).Speed(2, 5).Size(0.5f, 0.9f).Circle(0.2f).Drag(3).Rot().Loop(8, 8).Alpha((0, 1), (1, 0)).At(Vector3.up * 0.2f, Up); f.Add("Flames", "FlameLick").Rate(30).Life(0.45f, 0.85f).Speed(0.2f, 0.7f).Size(0.45f, 0.85f).Circle(1.25f, 1).Gravity(-0.06f).Loop(16, 5).Rot(-10, 10).Alpha((0, 0), (0.2f, 1), (0.7f, 0.8f), (1, 0)).At(Vector3.up * 0.2f, Up).Max(36);
                f.Add("Embers", "Spark").Rate(18).Life(0.6f, 1.5f).Speed(0.5f, 1.6f).Size(0.005f, 0.011f).Circle(1.2f, 1).Gravity(-0.06f).Noise(0.7f, 0.8f).Still(4, 4, 9).Fade(0.4f).At(Vector3.up * 0.1f, Up);
            });
            E("boss/ember_wave", 2.4f, f => { f.E.lights = new[] { Light(glow, 26, 12, 0.5f, 0, Vector3.up * 0.7f) }; f.Add("Front", "FlameLick").Burst(26).Life(0.35f, 0.55f).Speed(8, 10).Size(0.7f, 1.1f).Circle(0.4f).Drag(1.4f).Loop(16, 5).Rot(-12, 12).Alpha((0, 0.8f), (0.6f, 1), (1, 0)).At(Vector3.up * 0.35f, Up); f.Add("Dust", "Skirt").Burst(14).Life(0.7f, 1.2f).Speed(7, 10).Size(0.6f, 1f).Grow(0.5f, 2f).Circle(0.3f).Drag(2.5f).Rot().Dust().Color(C(0.30f, 0.27f, 0.25f, 0.5f)).Fade(0.1f).At(Vector3.up * 0.3f, Up); f.Add("Embers", "Spark").Burst(80, 100).Life(0.5f, 1.4f).Speed(4, 11).Size(0.006f, 0.014f).Circle(0.4f).Drag(2f).Noise(0.8f, 0.8f).Still(4, 4, 9).Fade(0.3f).At(Vector3.up * 0.3f, Up).Max(110); });
        }
    }
}
