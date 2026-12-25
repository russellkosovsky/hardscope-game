using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Do people stand out on HIGHLINE? Finds the longest lines of sight on all three floors, for every direction one with open city and sky behind, puts Bravo, Alpha, Bravo, Alpha at the end of each and measures how strong their outline is against the city, the sky or the site behind them.
    ///   python3 -I Tools/u.py play HighlineLook .swarm/look --seconds 120
    /// </summary>
    public class HighlineLook : Scenario
    {
        const int W = 1728, H = 1117; const float Gap = 0.8f;
        /// <summary>Steps of brightness out of 255. Below 10 you find somebody only when they move (measured for DrydockLook).</summary>
        const float Enough = 10f;
        public override MatchConfig Config => new() { scene = "MP_Highline", friendlyBots = 0, enemyBots = 0 };

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => Match.Current != null, 10f, "a match"); yield return new WaitForSeconds(1f);
            var cam = new GameObject("LookCam").AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000; cam.fieldOfView = 55; cam.cullingMask = ~(1 << 5 | 1 << Layers.Viewmodel); cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var prefab = Resources.Load<SoldierVisual>("Soldier"); var flat = new[] { new Color(1.1f, 0, 1.1f), new Color(0, 1.1f, 1.1f) }.Select(c => { var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", c); return m; }).ToArray(); var body = 0; var sums = new List<float>();
            var air = new GameObject("ClearAir").AddComponent<Volume>(); air.isGlobal = true; air.priority = 1000; air.enabled = false; air.profile.Add<FogVolumeComponent>().volumetricFogDensity.Override(0.00001f); air.profile.Add<Bloom>().intensity.Override(0);
            foreach (var (from, to) in Lines())
            {
                Vector3 way = to - from, level = new Vector3(way.x, 0, way.z).normalized, side = Vector3.Cross(Vector3.up, level); var name = $"{sums.Count / 2:00}_{Mathf.Repeat(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 360):000}";
                var men = Enumerable.Range(0, 4).Select(i => { var m = Object.Instantiate(prefab, to + side * ((i - 1.5f) * Gap), Quaternion.LookRotation(-level)); m.SetSkin(i % 2 == 0 ? Team.Bravo : Team.Alpha, body + i / 2); m.SetWeapon(WeaponCatalog.Get("carbine")); return m; }).ToArray(); body += 2;
                cam.transform.SetPositionAndRotation(from + Vector3.up * 1.68f, Quaternion.LookRotation(way + Vector3.down * 0.6f)); for (var i = 0; i < 40; i++) { foreach (var m in men) { m.SetLocomotion(Vector3.zero, true, Stance.Stand, false, false); m.SetAim(-level, 1f); } Capture.Render(cam, 324, 210, false); yield return null; }
                var png = Capture.Render(cam, W, H, false); File.WriteAllBytes($"{t.OutDir}/{name}.png", png);
                air.enabled = true; for (var i = 0; i < 4; i++) foreach (var r in men[i].GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => flat[i % 2]).ToArray(); yield return null; yield return null; var marked = Pixels(Capture.Render(cam, W, H, false));
                foreach (var m in men) m.SetVisible(false); yield return null; yield return null; var empty = Pixels(Capture.Render(cam, W, H, false)); foreach (var m in men) Object.Destroy(m.gameObject); air.enabled = false;
                var picture = Pixels(png); var who = Who(marked, empty); foreach (var team in new[] { Team.Bravo, Team.Alpha }) { var (edge, pixels) = Outline(picture, who, team == Team.Bravo ? 1 : 2); sums.Add(edge); t.Expect(pixels > 60 && edge >= Enough, $"{name} {from:0} to {to:0}: {team} stands out {way.magnitude:0} m away, outline {edge:0.0} ({pixels} pixels)"); }
            }
            if (sums.Count > 0) t.Log($"outline, weakest {sums.Min():0.0}, average {sums.Average():0.0} over {sums.Count / 2} lines"); Object.Destroy(air.gameObject); Object.Destroy(cam.gameObject); foreach (var m in flat) Object.Destroy(m);
        }

        /// <summary>For every eighth of the compass the longest line with nothing but city and sky behind the people, and the longest of all: 24 to 46 m, all four in full sight. Always the same ones.</summary>
        static IEnumerable<(Vector3, Vector3)> Lines()
        {
            var spots = new List<Vector3>(); foreach (var y in new[] { 0f, 4f, -4f }) for (var x = -33f; x <= 33f; x += 2f) for (var z = -15f; z <= 15f; z += 2f) if (NavMesh.SamplePosition(new(x, y, z), out var h, 0.5f, NavMesh.AllAreas)) spots.Add(h.position);
            var got = new (Vector3 a, Vector3 b)?[16]; bool Free(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, Layers.SightMask, QueryTriggerInteraction.Ignore);
            foreach (var (a, b) in spots.SelectMany(a => spots.Select(b => (a, b))).Where(l => (l.b - l.a).magnitude is > 24f and < 46f).OrderByDescending(l => (l.b - l.a).sqrMagnitude))
            {
                var way = b - a; var k = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + 22.5f, 360) / 45f) % 8; if (got[k].HasValue && got[k + 8].HasValue) continue;
                var men = Enumerable.Range(0, 4).Select(i => b + Vector3.Cross(Vector3.up, way).normalized * ((i - 1.5f) * Gap)).ToArray(); if (!men.All(p => NavMesh.SamplePosition(p, out _, 0.3f, NavMesh.AllAreas) && new[] { 0.5f, 1.2f, 1.7f }.All(h => Free(a + Vector3.up * 1.68f, p + Vector3.up * h)))) continue;
                got[k] ??= (a, b); if (men.All(p => Free(p + Vector3.up * 1.2f + way.normalized * 0.5f, p + Vector3.up * 1.2f + way.normalized * 90))) got[k + 8] ??= (a, b);
            }
            return got.Where(l => l.HasValue).Select(l => l.Value).Distinct();
        }

        static Color32[] Pixels(byte[] png) { var x = new Texture2D(2, 2); x.LoadImage(png); var c = x.GetPixels32(); Object.Destroy(x); return c; }
        static float Light(Color32 c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        /// <summary>Per pixel: 0 nobody, 1 Bravo (magenta), 2 Alpha (cyan), round the middle of the picture where they stand.</summary>
        static byte[] Who(Color32[] marked, Color32[] empty)
        {
            var who = new byte[W * H]; for (var y = H / 2 - 60; y < H / 2 + 60; y++) for (var x = W / 2 - 100; x < W / 2 + 100; x++) { var i = y * W + x; Color32 p = empty[i], q = marked[i]; if (Mathf.Max(Mathf.Abs(p.r - q.r), Mathf.Max(Mathf.Abs(p.g - q.g), Mathf.Abs(p.b - q.b))) > 40) who[i] = (byte)(q.r > q.g ? 1 : 2); }
            return who;
        }
        /// <summary>The difference in brightness between just inside and just outside of a team's outline, averaged along all of it that is in sight.</summary>
        static (float edge, int pixels) Outline(Color32[] picture, byte[] who, int team)
        {
            const int R = 4; float sum = 0; int n = 0, pixels = 0;
            for (var i = W * R; i < W * (H - R); i++)
            {
                if (who[i] != team) continue; pixels++; if (who[i - 1] == team && who[i + 1] == team && who[i - W] == team && who[i + W] == team) continue;
                float inside = 0, outside = 0; int a = 0, b = 0; for (var y = -R; y <= R; y++) for (var x = -R; x <= R; x++) { var j = i + y * W + x; if (who[j] == team) { inside += Light(picture[j]); a++; } else if (who[j] == 0) { outside += Light(picture[j]); b++; } }
                if (b > 8) { sum += Mathf.Abs(inside / a - outside / b); n++; }
            }
            return (sum / Mathf.Max(1, n), pixels);
        }
    }
}
