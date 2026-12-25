using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// DRYDOCK through the player's eyes, in one editor start: both team spawns with the gun in hand, the lamps, and soldiers of both teams at the end of every long line, with the sun and into it, who must stand out from what is behind them.
    ///   python3 -I Tools/u.py play DrydockLook .swarm/look --seconds 180 -- -hsTier 2
    /// </summary>
    public class DrydockLook : Scenario
    {
        const int W = 1728, H = 1117;
        /// <summary>Smallest strength of a soldier's outline, in steps of brightness out of 255. Below 10 you find him only when he moves. Poses differ from run to run and move it by about 1.</summary>
        const float Enough = 10f;
        public override MatchConfig Config => new() { scene = "MP_Drydock", friendlyBots = 0, enemyBots = 0 };

        /// <summary>Where the player stands, where the soldiers stand, and the gap between them: 40 m, and 60 m, the longest lines on this map that show a row of people. The map is symmetric, so the mirrored line looks the other way.</summary>
        static readonly (string n, Vector3 from, Vector3 to, float gap)[] Lines =
        {
            ("quay", new(-32f, 0, -23.4f), new(8f, 0, -23.4f), 1.1f), ("road", new(-24.8f, 0, 7f), new(15.2f, 0, 7f), 1.1f), ("shed", new(-19.2f, 0, 19.85f), new(19.4f, 0, 19.85f), 0.6f), ("yard", new(-35.2f, 0, -18.5f), new(-35.6f, 0, 21f), 0.9f),
            ("quay_far", new(-36.5f, 0, -24.5f), new(23.5f, 0, -23f), 0.9f), ("road_far", new(-36.5f, 0, 10f), new(24.8f, 0, 4f), 0.9f),
        };
        static readonly (string n, Vector3 at, float yaw, float pitch)[] Lamps = { ("lamps_crane", new(-8.2f, 1.68f, -9.4f), 60, -8), ("lamps_road", new(-24.8f, 1.68f, 7.6f), 95, 0), ("lamps_mast", new(-35.8f, 1.68f, 20f), 145, 0), ("lamps_shed", new(-18.6f, 1.68f, 11.6f), 68, -3) };

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => Match.Current != null, 10f, "a match"); yield return new WaitForSeconds(0.5f); Match.Current.RequestSpawn(new Loadout());
            yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 20f, "with the player in it"); yield return new WaitForSeconds(6f); // the announcements are gone by then
            foreach (var type in new[] { MarkerType.SpawnAlpha, MarkerType.SpawnBravo }) { var all = MapMarker.Find(type); for (var i = 0; i < all.Count; i += 4) { Local.Player.Teleport(all[i].transform.position, all[i].transform.eulerAngles.y); yield return Frames(45); t.Shot($"{type}_{i}", null, W, H); } }
            yield return Soldiers(t);
            var cam = new GameObject("LampCam").AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.fieldOfView = 60; cam.cullingMask = ~(1 << 5 | 1 << Layers.Viewmodel); cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            foreach (var (n, at, yaw, pitch) in Lamps) { cam.transform.SetPositionAndRotation(at, Quaternion.Euler(pitch, yaw, 0)); for (var i = 0; i < 6; i++) { Capture.Render(cam, 320, 206, false); yield return null; } File.WriteAllBytes($"{t.OutDir}/{n}.png", Capture.Render(cam, W, H, false)); }
        }
        static IEnumerator Frames(int n) { while (n-- > 0) yield return null; }

        /// <summary>Bravo, Alpha, Bravo, Alpha side by side at the end of each line. Two more pictures tell exactly where they are: in one flat colour per team and without them, both in clear air, because thick haze would hide even those colours.</summary>
        static IEnumerator Soldiers(ScenarioRunner t)
        {
            var prefab = Resources.Load<SoldierVisual>("Soldier"); var flat = new[] { new Color(1.1f, 0, 1.1f), new Color(0, 1.1f, 1.1f) }.Select(c => { var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", c); return m; }).ToArray(); var body = 0;
            var air = new GameObject("ClearAir").AddComponent<Volume>(); air.isGlobal = true; air.priority = 1000; air.enabled = false; air.profile.Add<FogVolumeComponent>().volumetricFogDensity.Override(0.00001f); air.profile.Add<Bloom>().intensity.Override(0);
            foreach (var (n, from, to, gap) in Lines) foreach (var s in new[] { 1, -1 })
                {
                    Vector3 a = new(from.x * s, 0, from.z), b = new(to.x * s, 0, to.z), way = (b - a).normalized, side = Vector3.Cross(Vector3.up, way); var name = n + (s > 0 ? "_e" : "_w"); var metres = Vector3.Distance(a, b);
                    var men = Enumerable.Range(0, 4).Select(i => { var m = Object.Instantiate(prefab, b + side * ((i - 1.5f) * gap), Quaternion.LookRotation(-way)); m.SetSkin(i % 2 == 0 ? Team.Bravo : Team.Alpha, body + i / 2); m.SetWeapon(WeaponCatalog.Get("carbine")); return m; }).ToArray(); body += 2;
                    Local.Player.Teleport(a, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); for (var i = 0; i < 60; i++) { foreach (var m in men) { m.SetLocomotion(Vector3.zero, true, Stance.Stand, false, false); m.SetAim(-way, 1f); } yield return null; }
                    var png = Capture.Render(Local.View, W, H, false); File.WriteAllBytes($"{t.OutDir}/{name}.png", png);
                    air.enabled = true; for (var i = 0; i < 4; i++) foreach (var r in men[i].GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => flat[i % 2]).ToArray(); yield return Frames(2); var marked = Pixels(Capture.Render(Local.View, W, H, false));
                    foreach (var m in men) m.SetVisible(false); yield return Frames(2); var empty = Pixels(Capture.Render(Local.View, W, H, false)); foreach (var m in men) Object.Destroy(m.gameObject); air.enabled = false;
                    var picture = Pixels(png); var who = Who(marked, empty); foreach (var team in new[] { Team.Bravo, Team.Alpha }) { var (edge, pixels) = Outline(picture, who, team == Team.Bravo ? 1 : 2); t.Expect(pixels > 60 && edge >= Enough, $"{name}: {team} stands out {metres:0} m away, outline {edge:0.0} ({pixels} pixels)"); }
                }
            Object.Destroy(air.gameObject); foreach (var m in flat) Object.Destroy(m);
        }

        static Color32[] Pixels(byte[] png) { var x = new Texture2D(2, 2); x.LoadImage(png); var c = x.GetPixels32(); Object.Destroy(x); return c; }
        static float Light(Color32 c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        /// <summary>Per pixel: 0 nobody, 1 Bravo (magenta), 2 Alpha (cyan). Looks only at the middle of the picture, where people 40 m and more away stand: the gun moves a little between the pictures.</summary>
        static byte[] Who(Color32[] marked, Color32[] empty)
        {
            var who = new byte[W * H]; for (var y = H / 2 - 66; y < H / 2 + 14; y++) for (var x = W / 2 - 86; x < W / 2 + 86; x++) { var i = y * W + x; Color32 p = empty[i], q = marked[i]; if (Mathf.Max(Mathf.Abs(p.r - q.r), Mathf.Max(Mathf.Abs(p.g - q.g), Mathf.Abs(p.b - q.b))) > 40) who[i] = (byte)(q.r > q.g ? 1 : 2); }
            return who;
        }
        /// <summary>The difference in brightness between just inside and just outside of a team's outline, averaged along all of it that is in sight. A plain average of body against background would call somebody invisible who stands half before a bright wall and half before a dark one.</summary>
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
