using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Does the build put a living, armed person in a match, and does it draw? Run before any preview or DMG goes out.</summary>
    public class PreviewCheck : Scenario
    {
        public override MatchConfig Config { get; } = Make();
        static MatchConfig Make()
        {
            GameSession.Loadout = new Loadout { primary = "longbow", secondary = "p9" }; var s = ScenarioRunner.Arg("-hsScene", "MP_Drydock");
            return new MatchConfig { mode = s.StartsWith("ZM_") ? GameMode.Zombies : GameMode.TeamDeathmatch, scene = s, friendlyBots = 5, enemyBots = 6, difficulty = BotDifficulty.Recruit };
        }
        /// <summary>
        /// Do bullet holes show? A build can lose the shader variant that draws marks on the world while the editor still has it (Outpost, 23 December 2026: no holes, no stains, no contact shadows).
        /// Shoots nine times at up to six flat walls around the spawn and compares pictures from before and after: something must have changed at the nine spots, and little beside them.
        /// </summary>
        static IEnumerator Marks(ScenarioRunner t)
        {
            var walls = new System.Collections.Generic.List<RaycastHit>(); var eye = Local.Actor.EyePosition; Vector3 Spot(RaycastHit w, int i) => w.point + Vector3.Cross(w.normal, Vector3.up).normalized * (i % 3 - 1) * 0.16f + Vector3.up * (i / 3 - 1) * 0.16f;
            bool Flat(RaycastHit w) { for (var i = 0; i < 9; i++) if (!Physics.Raycast(Spot(w, i) + w.normal, -w.normal, out var h, 1.03f, Layers.BulletMask) || h.collider != w.collider || h.distance < 0.97f) return false; return true; }
            for (var i = 0; i < 72 && walls.Count < 6; i++) if (Physics.Raycast(eye, Quaternion.Euler(0, i * 5f, 0) * Vector3.forward, out var w, 60f, Layers.BulletMask) && w.distance > 1.5f && Mathf.Abs(w.normal.y) < 0.05f && !w.rigidbody && Flat(w) && !walls.Exists(o => o.collider == w.collider)) walls.Add(w);
            if (walls.Count == 0) { t.Log("no flat wall around the spawn: marks not checked"); yield break; }
            var cam = new GameObject("MarksEye").AddComponent<Camera>(); cam.CopyFrom(Local.View); cam.targetTexture = null; cam.cullingMask = ~(1 << 5 | 1 << Layers.Viewmodel); cam.fieldOfView = 30; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true; cam.enabled = false; const int Size = 256;
            Color32[] Look(RaycastHit w, string name) { cam.transform.SetPositionAndRotation(w.point + w.normal * 1.2f, Quaternion.LookRotation(-w.normal)); for (var i = 0; i < 2; i++) Capture.Render(cam, Size, Size, false); var png = Capture.Render(cam, Size, Size, false); System.IO.File.WriteAllBytes(System.IO.Path.Combine(t.OutDir, name + ".png"), png); var p = new Texture2D(2, 2); p.LoadImage(png); var c = p.GetPixels32(); Object.Destroy(p); return c; }
            var before = new System.Collections.Generic.List<Color32[]>(); for (var k = 0; k < walls.Count; k++) before.Add(Look(walls[k], $"marks{k}_a")); foreach (var w in walls) for (var i = 0; i < 9; i++) Services.Vfx.Impact(Surface.Of(w.collider), Spot(w, i), w.normal, -w.normal);
            yield return new WaitForSeconds(6f); var good = 0; var said = "";
            for (var k = 0; k < walls.Count; k++)
            {
                var after = Look(walls[k], $"marks{k}_b"); var perMetre = Size / (2f * 1.2f * Mathf.Tan(15f * Mathf.Deg2Rad)); int hit = 0, near = 0, other = 0, far = 0;
                for (var y = 0; y < Size; y++) for (var x = 0; x < Size; x++)
                {
                    var u = (x - Size / 2f) / perMetre; var v = (y - Size / 2f) / perMetre; var du = Mathf.Abs(u) > 0.24f || Mathf.Abs(v) > 0.24f ? 1f : new Vector2(Mathf.Abs(u - Mathf.Round(u / 0.16f) * 0.16f), Mathf.Abs(v - Mathf.Round(v / 0.16f) * 0.16f)).magnitude; var i = y * Size + x; var changed = Mathf.Abs(before[k][i].g - after[i].g) > 16;
                    if (du < 0.02f) { near++; if (changed) hit++; } else if (du > 0.07f) { far++; if (changed) other++; }
                }
                float inside = hit * 100f / Mathf.Max(1, near), outside = other * 100f / Mathf.Max(1, far); var ok = inside > 25f && inside > outside * 3f; if (ok) good++; said += $"{walls[k].collider.name} {inside:0}/{outside:0} % {(ok ? "yes" : "no")}, ";
            }
            t.Expect(good > 0, $"bullet holes show on {good} of {walls.Count} walls ({said}changed at the holes / beside them)"); Object.Destroy(cam.gameObject);
        }
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => Local.Actor && Local.Actor.IsAlive, 40, "player spawned"); yield return new WaitForSeconds(1.5f); if (!Local.Actor) yield break;
            t.Expect(Local.Player.CurrentWeapon, "player holds " + (Local.Player.CurrentWeapon ? Local.Player.CurrentWeapon.id : "nothing")); t.Expect(Local.View, "camera ready"); t.Expect(Resources.Load<TextAsset>("HouseSettings"), "the settings of a new player are in the build"); t.Log("trackpad service " + (Trackpad.Current != null ? "running, available " + Trackpad.Current.Available : "missing"));
            yield return Marks(t); t.Shot("a_spawn"); yield return new WaitForSeconds(7); t.Shot("b_later"); t.Log($"position {Local.Actor.transform.position}, health {Local.Actor.Health:0}, actors {Actor.All.Count}");
        }
    }
}
