using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>Fires every effect through the real service in Dev_Range and photographs it at several moments. -hsOnly picks one group: guns, hits, blood, blasts, smoke, fire, zombies, bosses, mp.</summary>
    public class FxGallery : Scenario
    {
        public override string Scene => "Dev_Range";
        Camera _cam; ScenarioRunner _t;
        void Look(Vector3 p, Vector3 at, float fov = 55) { _cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(at - p)); _cam.fieldOfView = fov; }
        IEnumerator Shots(string name, params float[] at) { var t0 = Time.time; foreach (var a in at) { while (Time.time - t0 < a - 0.001f) yield return null; _t.Shot($"{name}_{a * 1000:0000}", _cam, 1280, 720); } }
        static WeaponDef Gun(string id, WeaponClass c) { var w = ScriptableObject.CreateInstance<WeaponDef>(); w.id = id; w.weaponClass = c; if (c == WeaponClass.Shotgun) w.pellets = 8; if (c == WeaponClass.Sniper) w.tracerFx = "tracer/sniper"; w.muzzleFx = c switch { WeaponClass.Pistol => "muzzle/pistol", WeaponClass.Sniper => "muzzle/sniper", WeaponClass.Shotgun => "muzzle/shotgun", _ => "muzzle/rifle" }; return w; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; var only = ScenarioRunner.Arg("-hsOnly"); bool Do(string g) => only == null || only.Contains(g);
            _cam = new GameObject("GalleryCam").AddComponent<Camera>(); _cam.nearClipPlane = 0.03f; _cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; Local.View = _cam; Look(new Vector3(0, 1.6f, 30), new Vector3(0, 1, 40)); t.Expect(Services.Vfx is VfxService, "effects service installed"); yield return new WaitForSeconds(0.5f);
            var rifle = Gun("carbine", WeaponClass.AssaultRifle); var sniper = Gun("longbow", WeaponClass.Sniper); var fx = Services.Vfx;
            // Every effect a weapon names has to exist.
            var lib = Resources.Load<VfxLibrary>("VfxLibrary"); bool Has(string id) => System.Array.Exists(lib.bursts, b => b && b.id == id) || System.Array.Exists(lib.effects, e => e && e.id == id);
            if (WeaponCatalog.Instance) foreach (var w in WeaponCatalog.Instance.weapons) if (w && w.weaponClass != WeaponClass.Melee) { t.Expect(Has(w.muzzleFx) && (!w.muzzleFx.StartsWith("muzzle/") || Has(w.muzzleFx.Replace("muzzle/", "muzzle/fp_"))), $"{w.id} flash {w.muzzleFx}"); t.Expect(string.IsNullOrEmpty(w.shellFx) || System.Array.Exists(lib.shells, k => k.id == w.shellFx), $"{w.id} casing {w.shellFx}"); t.Expect(w.tracerFx is null or "" or "tracer/default" or "tracer/sniper" or "tracer/arc", $"{w.id} tracer {w.tracerFx}"); }
            if (Do("guns"))
            {
                var kinds = new[] { Gun("p9", WeaponClass.Pistol), rifle, sniper, Gun("spx", WeaponClass.Shotgun) }; var m = new Transform[4];
                for (var i = 0; i < 4; i++) { m[i] = new GameObject("Muzzle" + i).transform; m[i].SetPositionAndRotation(new Vector3(-2.4f + i * 1.5f, 1.4f, 40), Quaternion.Euler(0, 78, 0)); }
                Look(new Vector3(0, 1.5f, 36.6f), new Vector3(0, 1.4f, 40)); yield return null; for (var i = 0; i < 4; i++) fx.MuzzleFlash(m[i], kinds[i], false); yield return Shots("gun_side", 0.0167f, 0.034f, 0.15f, 0.5f);
                yield return new WaitForSeconds(1.5f); Look(new Vector3(0, 1.5f, 38), new Vector3(0, 1.4f, 60)); fx.Tracer(new Vector3(0.25f, 1.3f, 38.7f), new Vector3(1.5f, 1.6f, 69), rifle); fx.Tracer(new Vector3(-9, 1.5f, 66), new Vector3(8, 1.2f, 45), rifle); yield return Shots("tracer", 0.0167f, 0.034f, 0.05f);
                fx.Tracer(new Vector3(0.2f, 1.35f, 38.6f), new Vector3(-3f, 1.6f, 69), sniper); fx.Tracer(new Vector3(-12, 1.8f, 60), new Vector3(12, 1.4f, 50), sniper); yield return Shots("sniper_trail", 0.034f, 0.12f, 0.3f);
                var port = new GameObject("Port").transform; port.SetPositionAndRotation(new Vector3(0, 1.3f, 39.2f), Quaternion.Euler(0, 90, 0)); for (var i = 0; i < 14; i++) { fx.Shell(port, rifle, Vector3.zero, false); yield return null; yield return null; yield return null; } Look(new Vector3(0.4f, 0.55f, 38.4f), new Vector3(0.8f, 0, 39.4f), 45); yield return Shots("shells", 0.05f, 1.2f);
            }
            if (Do("hits"))
            {
                // One of each on the brick wall, and the ground types in front.
                var types = new[] { SurfaceType.Concrete, SurfaceType.Metal, SurfaceType.Wood, SurfaceType.Plaster, SurfaceType.Brick, SurfaceType.Tile, SurfaceType.Glass, SurfaceType.Fabric }; Look(new Vector3(0, 1.5f, 66.4f), new Vector3(0, 1.4f, 69.5f)); yield return null;
                for (var i = 0; i < types.Length; i++) fx.Impact(types[i], new Vector3(-1.75f + i % 4 * 1.15f, 1.95f - i / 4 * 1.0f, 69.5f), Vector3.back, new Vector3(0.1f, -0.05f, 1).normalized); yield return Shots("hits_wall", 0.034f, 0.1f, 0.3f, 1.8f);
                Look(new Vector3(-1.2f, 1.9f, 68.9f), new Vector3(-1.2f, 1.9f, 69.5f), 70); yield return null; yield return Shots("marks", 0.02f);
                var floor = new[] { SurfaceType.Dirt, SurfaceType.Sand, SurfaceType.Gravel, SurfaceType.Grass, SurfaceType.Water }; Look(new Vector3(0, 1.3f, 41), new Vector3(0, 0.3f, 44)); yield return null; for (var i = 0; i < floor.Length; i++) fx.Impact(floor[i], new Vector3(-2 + i, 0, 44), Vector3.up, new Vector3(0, -0.5f, 0.8f).normalized); yield return Shots("hits_floor", 0.034f, 0.1f, 0.3f, 2f);
            }
            if (Do("blood"))
            {
                Look(new Vector3(-3.4f, 1.6f, 67.2f), new Vector3(0, 1.1f, 68.8f)); yield return null; fx.Blood(new Vector3(-0.4f, 1.2f, 68.2f), Vector3.back, Vector3.forward, HitZone.Chest, false); yield return Shots("blood_hit", 0.034f, 0.1f, 0.25f);
                fx.Blood(new Vector3(0.9f, 1.6f, 68.2f), Vector3.back, Vector3.forward, HitZone.Head, true); yield return Shots("blood_head", 0.034f, 0.1f, 0.25f, 1.2f); Look(new Vector3(0.2f, 1.7f, 66.6f), new Vector3(0.3f, 0.9f, 69.4f)); yield return Shots("blood_marks", 0.1f);
            }
            if (Do("blasts")) foreach (var id in new[] { "explosion/frag", "explosion/sticky", "explosion/mortar" }) { Look(new Vector3(0, 1.7f, 36), new Vector3(0, 2f, 48)); yield return null; fx.Explosion(new Vector3(0, 0.1f, 48), id.EndsWith("mortar") ? 9 : 6, id); yield return Shots(id.Replace("explosion/", "blast_"), 0.017f, 0.067f, 0.167f, 0.4f, 0.9f, 2.2f); yield return new WaitForSeconds(3); }
            if (Do("smoke")) { Look(new Vector3(0, 1.7f, 36), new Vector3(0, 1.5f, 46)); yield return null; fx.Play("grenade/smoke", new Vector3(0, 0.05f, 46), Quaternion.identity); yield return Shots("smoke", 0.5f, 1.5f, 4f, 7.5f); t.Expect(SmokeVolumes.Blocks(new Vector3(0, 1.5f, 38), new Vector3(0, 1.5f, 54)), "smoke blocks sight through it"); t.Expect(!SmokeVolumes.Blocks(new Vector3(8, 1.5f, 38), new Vector3(8, 1.5f, 54)), "smoke does not block sight beside it"); yield return new WaitForSeconds(6); t.Expect(!SmokeVolumes.Blocks(new Vector3(0, 1.5f, 38), new Vector3(0, 1.5f, 54)), "sight returns when it clears"); fx.Play("grenade/flash", new Vector3(0, 0.6f, 46), Quaternion.identity); yield return Shots("flash", 0.034f, 0.1f, 0.4f); }
            if (Do("fire")) yield return Row(fx, "fire", new Vector3(0, 0, 43), 2.4f, 2.2f, "fire/small", "fire/barrel", "fire/large", "fire/body", "weapon/flame", "env/steam", "env/sparks");
            if (Do("zombies")) { yield return Row(fx, "zmA", new Vector3(0, 0, 43), 2.2f, 1.2f, "zm/box_light", "zm/trap", "zm/eyes", "zm/rise"); yield return Row(fx, "zmB", new Vector3(0, 0, 43), 2.2f, 0.1f, "zm/box_ready", "zm/perk_buy", "zm/power_on", "zm/powerup_grab", "zm/gib", "zm/arc_hit"); yield return Row(fx, "zmC", new Vector3(0, 0, 46), 4f, 0.07f, "zm/hound_spawn", "zm/forge", "zm/board"); Look(new Vector3(0, 1.7f, 36), new Vector3(0, 1.5f, 48)); fx.Play("zm/nuke", new Vector3(0, 0, 50), Quaternion.identity); yield return Shots("zm_nuke", 0.05f, 0.3f, 1f); }
            if (Do("bosses")) foreach (var (id, y, at) in new[] { ("boss/soot", 0f, new[] { 0.4f, 1.2f, 2.2f }), ("boss/earth", 0f, new[] { 0.4f, 1.2f }), ("boss/embers_in", 0f, new[] { 0.3f, 0.8f, 1.4f }), ("boss/vanish", 0f, new[] { 0.1f, 0.6f }), ("boss/fall", 0f, new[] { 0.1f, 0.6f, 1.5f }), ("boss/glint", 1.4f, new[] { 0.2f }), ("boss/tray_hit", 1.4f, new[] { 0.034f }), ("boss/bell", 1.8f, new[] { 0.3f }), ("boss/wine", 1.7f, new[] { 0.8f }), ("boss/drinks", 1.4f, new[] { 0.3f }), ("boss/slam", 0f, new[] { 0.1f, 0.35f }), ("boss/root_stirs", 0f, new[] { 0.3f, 0.8f }), ("boss/root_breaks", 0f, new[] { 0.1f, 0.4f }), ("boss/coat", 1.4f, new[] { 1f }), ("boss/coat_hit", 1.4f, new[] { 0.067f }), ("boss/steam", 1.4f, new[] { 0.9f }), ("boss/douse", 1.4f, new[] { 0.15f, 0.9f }), ("boss/slash", 1.3f, new[] { 0.067f, 0.15f }), ("boss/brand", 1.4f, new[] { 0.5f }), ("boss/brand_mark", 0f, new[] { 0.5f }), ("boss/brand_ground", 0f, new[] { 0.15f, 1.5f }), ("boss/ember_wave", 0f, new[] { 0.1f, 0.3f, 0.6f }) })
            { Look(new Vector3(0, 1.7f, 37), new Vector3(0, 1f, 43)); yield return null; var g = fx.Play(id, new Vector3(0, y + 0.02f, 43), Quaternion.Euler(0, 180, 0)); t.Expect(g, id + " exists"); yield return Shots(id.Replace('/', '_'), at); if (g) g.SetActive(false); yield return new WaitForSeconds(0.3f); }
            if (Do("mp")) { yield return Row(fx, "mp", new Vector3(0, 0, 50), 7f, 3f, "mp/mortar_marker", "mp/heli_smoke", "mp/flag"); }
        }
        IEnumerator Row(IVfxService fx, string name, Vector3 mid, float gap, float wait, params string[] ids)
        {
            var w = gap * (ids.Length - 1); Look(mid + new Vector3(0, 1.8f, -Mathf.Max(4.5f, w * 0.85f)), mid + Vector3.up * 1.2f); yield return null; var live = new GameObject[ids.Length];
            for (var i = 0; i < ids.Length; i++) { var low = ids[i] is "zm/rise" or "zm/box_light" or "zm/trap" or "zm/perk_buy" or "zm/hound_spawn" or "mp/flag" or "mp/mortar_marker" || ids[i].StartsWith("fire/") && !ids[i].EndsWith("body"); live[i] = fx.Play(ids[i], mid + new Vector3(i * gap - w / 2, low ? 0.02f : 1.2f, 0), ids[i] is "weapon/flame" ? Quaternion.Euler(0, 160, 0) : Quaternion.Euler(0, 180, 0)); _t.Expect(live[i], ids[i] + " exists"); }
            yield return Shots(name, wait, wait + 0.25f); foreach (var g in live) if (g) g.SetActive(false); yield return new WaitForSeconds(0.5f);
        }
    }
}
