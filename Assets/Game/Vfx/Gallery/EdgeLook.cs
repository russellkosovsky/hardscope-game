using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Do edges crawl when the player moves? A match stands still, the camera walks past sideways and turns a little, 120 pictures a second, and every setting draws exactly the same path, once also far finer than any tier ("best").
    /// Saves a small window around the spot where smooth edges matter most as raw pixels; Tools/edges.py compares them as an eye 60 cm from the screen would.
    ///   python3 -I Tools/app.py play EdgeLook .swarm/edges/dry --scene MP_Drydock -- -force-gfx-jobs native -hsGpuClock LIB -hsPlaces 0,4,9 [-hsAim carbine = through the sights of this gun]
    /// </summary>
    public class EdgeLook : CostCheck
    {
        const int Side = 448, Steps = 16;
        static readonly (string name, int samples, float mp)[] Kinds = { ("best", 4, 99f), ("m4", 4, 2.3f), ("m2", 2, 2.3f), ("m1", 1, 2.3f), ("m4s", 4, 1.9f), ("m2b", 2, 2.7f) };

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Ready) yield break; yield return Tier(2, 3456, 2234); var gun = ScenarioRunner.Arg("-hsAim"); var aim = gun != null; if (aim) { Local.Player.GiveWeapon(WeaponCatalog.Get(gun)); yield return new WaitForSeconds(2f); Aim(); }
            yield return new WaitForSeconds(1.5f); Time.timeScale = 0; var places = Places(); var fov = Eye.fieldOfView;
            foreach (var i in ScenarioRunner.Arg("-hsPlaces", "0").Split(',').Select(int.Parse).Where(i => i < places.Count))
            {
                var (name, p, r) = places[i]; Set(4, 2.3f); yield return Settle(p, r); var a = Read(0, 0, W, H); Set(1, 2.3f); yield return Settle(p, r); var b = Read(0, 0, W, H); var (x, y) = aim ? ((W - Side) / 2, (H - Side) / 2) : Spot(a, b);
                File.WriteAllBytes(Path.Combine(t.OutDir, $"{i:00}_whole.jpg"), Image(a, W, H).EncodeToJPG(80)); t.Log($"edges {i:00} {name}: window at {x},{y} of {W}x{H}, zoom {Eye.fieldOfView:0}, {(aim ? "aiming" : "from the hip")}");
                foreach (var (kind, samples, mp) in Kinds)
                {
                    Set(samples, mp); yield return Settle(p, r); using var file = File.Create(Path.Combine(t.OutDir, $"{i:00}_{kind}.raw"));
                    for (var k = 0; k < Steps; k++) { Look(p + r * Vector3.right * (1.5f * k / 120), r * Quaternion.Euler(0, 4f * k / 120, 0)); Draw(); yield return null; var c = Read(x, y, Side, Side); file.Write(c, 0, c.Length); }
                }
            }
            Time.timeScale = 1; GraphicsApplier.Preview(-1);
        }
        /// <summary>Takes the controls and holds the sights up. By name, because this module does not know the player's.</summary>
        static void Aim()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Hardscope.ScriptedInput")).First(x => x != null); var hands = Activator.CreateInstance(type); type.GetField("Ads").SetValue(hands, true);
            var player = Local.Player.GetType(); if (player.GetField("Source") is { } f) f.SetValue(Local.Player, hands); else player.GetProperty("Source")!.SetValue(Local.Player, hands);
        }
        void Set(int samples, float mp) { Urp.msaaSampleCount = samples; Size(W, H, Mathf.Min(1, Mathf.Sqrt(mp * 1e6f / ((float)W * H)))); }
        IEnumerator Settle(Vector3 p, Quaternion r) { Look(p, r); var end = Time.realtimeSinceStartup + 0.6f; while (Time.realtimeSinceStartup < end) { Draw(); yield return null; } }
        byte[] Read(int x, int y, int w, int h) { var n = new Texture2D(w, h, TextureFormat.RGB24, false); RenderTexture.active = Rt; n.ReadPixels(new Rect(x, y, w, h), 0, 0); RenderTexture.active = null; var all = n.GetRawTextureData(); UnityEngine.Object.Destroy(n); return all; }
        static Texture2D Image(byte[] raw, int w, int h) { var n = new Texture2D(w, h, TextureFormat.RGB24, false); n.LoadRawTextureData(raw); return n; }
        /// <summary>The window where 4 samples and 1 differ most. The lower third is left out: that is the gun.</summary>
        (int, int) Spot(byte[] a, byte[] b)
        {
            var best = (0, H / 2); var most = -1L; for (var y = H / 3; y + Side <= H; y += Side / 4) for (var x = 0; x + Side <= W; x += Side / 4) { var sum = 0L; for (var v = 0; v < Side; v += 2) for (var u = 0; u < Side; u += 2) { var o = ((y + v) * W + x + u) * 3 + 1; var d = a[o] - b[o]; sum += d * d; } if (sum > most) { most = sum; best = (x, y); } }
            return best;
        }
    }
}
