using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Regressions found by reading the player code: each expectation is one defect that was there once.</summary>
    public class ReviewRange : Scenario
    {
        /// <summary>The finished game has no dev scenes. Any map without a match does too: the floor of these checks hangs high above it.</summary>
        public static string Ground => Application.CanStreamedLevelBeLoaded("Dev_Range") ? "Dev_Range" : "MP_Drydock";
        public override string Scene => Ground;
        static WaitForSeconds W(float s) => new(s);
        static readonly Vector3 Home = new(-6, 150, 0);
        static void Floor() { var f = GameObject.CreatePrimitive(PrimitiveType.Cube); f.name = "Review floor"; f.layer = Layers.Default; f.transform.localScale = new Vector3(60, 1, 60); f.transform.position = Home + new Vector3(0, -0.5f, 10); Physics.SyncTransforms(); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            GameSettings.Data.autoSprint = false; Floor(); var p = ScriptedInput.Enter(out var h, Home, 0); yield return W(1f); var shots = new List<float>(); GameEvents.ShotFired += e => { if (e.Shooter == p) shots.Add(Time.time); };
            IEnumerator Take(string id) { h.Rest(); p.Spawn(Home, 0, new Loadout { primary = id, secondary = "p9", lethal = LethalType.Frag, tactical = TacticalType.None }); shots.Clear(); yield return W(1.3f); }

            // Crosshair: the player's own invisible body must not stand between the eye and the target, nor when it has died once and stood up again.
            p.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.World }); yield return W(0.8f); var foe = Dummy.Place(Home + Vector3.forward * 12f, 1e6f); yield return Take("carbine");
            foreach (var (name, ads, crouch) in new[] { ("standing", false, false), ("aiming", true, false), ("crouched", false, true) }) { h.Rest(); p.View.SetAim(0, crouch ? 1.5f : -1.5f); h.Ads = ads; h.Crouch = crouch; yield return W(0.6f); var red = 0; for (var i = 0; i < 20; i++) { yield return null; if (HudState.TargetIsEnemy) red++; } t.Expect(red >= 18, $"crosshair knows an enemy while {name} ({red} of 20 frames)"); }
            Object.Destroy(foe.gameObject); yield return null;

            // Walls: whatever is thrown stays on this side, also with somebody in the way. These distances went through once; ReviewThrows tries every centimetre.
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = Layers.Default; wall.transform.localScale = new Vector3(6, 6, 0.3f); var through = 0; var tried = 0;
            foreach (var (gun, d) in new[] { ("carbine", 0.42f), ("carbine", 0.68f), ("carbine", 1.2f), ("gl6", 0.52f) })
            {
                wall.transform.position = Home + new Vector3(0, 2, d + 0.15f); yield return Take(gun); var past = false; if (gun == "gl6") { h.Fire = true; yield return W(0.05f); } else { h.Lethal = true; yield return W(0.4f); } h.Rest();
                for (var i = 0; i < 60; i++) { yield return null; foreach (var g in Object.FindObjectsByType<Projectile>(FindObjectsInactive.Exclude)) past |= g.transform.position.z > Home.z + d + 0.35f; }
                t.Expect(!past, $"{(gun == "gl6" ? "a launcher round" : "a grenade")} stays on this side of a wall {d:0.00} m ahead"); foreach (var g in Object.FindObjectsByType<Projectile>(FindObjectsInactive.Exclude)) g.gameObject.SetActive(false);
            }
            wall.transform.position = Home + new Vector3(0, 2, 8.15f);
            for (var gap = 0.3f; gap < 0.7f; gap += 0.04f)
            {
                var friend = Dummy.Place(Home + new Vector3(0, 0, 8f - gap)); friend.Team = Team.Alpha; yield return W(0.05f); tried++; Throwables.Current.Throw(p, LethalType.Frag, Home + new Vector3(0, 1.25f, 3f), new Vector3(0, 2f, 21f)); var past = false; for (var i = 0; i < 40; i++) { yield return null; foreach (var g in Throwables.Live) past |= g && g.position.z > Home.z + 8.35f; } if (past) through++;
                foreach (var g in Object.FindObjectsByType<Projectile>(FindObjectsInactive.Exclude)) g.gameObject.SetActive(false); Object.Destroy(friend.gameObject);
            }
            t.Expect(through == 0, $"and past a friend who stands at the wall it does too ({through} of {tried} went through)"); Object.Destroy(wall); yield return null;

            // Hands.
            yield return Take("carbine"); h.Lethal = true; yield return W(0.6f); p.GiveWeapon(WeaponCatalog.Get("ak")); yield return W(1.2f); h.Rest(); yield return W(0.8f);
            var held = p.GunView.Rig; var shown = 0; foreach (var r in p.GunView.GetComponentsInChildren<Renderer>()) if (r.enabled && !r.forceRenderingOff) shown++; t.Expect(p.CurrentWeapon.id == "ak" && held && held.name.Contains("ak", System.StringComparison.OrdinalIgnoreCase) && shown > 0, $"a gun bought with a grenade in the hand is the one you see ({(held ? held.name : "nothing")}, {shown} renderers)");

            foreach (var id in new[] { "longbow", "spx" })
            {
                yield return Take(id); var bolt = WeaponCatalog.Get(id).rechamberTime; if (id == "longbow") { h.Ads = true; yield return W(0.6f); } h.Fire = true; yield return null; yield return null; h.Fire = false; yield return W(0.05f); h.Reload = true; yield return null; yield return null; h.Reload = false; for (var i = 0; i < 300 && shots.Count < 2; i++) { h.Fire = i % 6 < 3; yield return null; } h.Fire = false;
                t.Expect(shots.Count > 1 && shots[1] - shots[0] > bolt * 0.85f, $"{id}: tapping reload does not skip the bolt ({(shots.Count < 2 ? "no second shot in 5 s" : $"next shot after {shots[1] - shots[0]:0.00} s")}, the bolt takes {bolt:0.00})");
            }
            yield return Take("longbow"); h.Fire = true; yield return null; yield return null; h.Fire = false; yield return W(2f); shots.Clear(); h.Ads = true; yield return W(0.1f); h.Fire = true; yield return null; h.Fire = false; yield return null; h.Reload = true; h.Ads = false; yield return null; yield return null; h.Rest(); var early = shots.Count; yield return W(5f);
            t.Expect(p.Weapons.Ads <= 0f, $"a reload forgets the shot that waited for the scope (ads {p.Weapons.Ads:0.00}, shots {early} then {shots.Count})");

            // Legs.
            yield return Take("p9"); p.SetDowned(true); yield return W(1f); p.SetDowned(false); yield return W(0.6f); t.Expect(p.Stance == Stance.Stand, $"back on your feet after being down ({p.Stance})");
            foe = Dummy.Place(Home + Vector3.forward * 2.3f, 5f); yield return Take("carbine"); h.Jump = true; yield return W(0.12f); h.Melee = true; yield return W(0.16f); h.Rest(); var fastest = 0f; for (var i = 0; i < 12; i++) { yield return null; fastest = Mathf.Max(fastest, p.Motor.Speed); } t.Expect(!foe.IsAlive && fastest < 6f, $"a knife lunge in the air does not become flight ({fastest:0.0} m/s after the blow, dead {!foe.IsAlive})"); Object.Destroy(foe.gameObject);

            // A pause must not kill what was sounding.
            var box = GameObject.Find("Audio"); int Loops() => box ? box.GetComponentsInChildren<AudioSource>().Count(x => x.loop && x.isPlaying && x.clip && x.name.StartsWith("Voice")) : 0;
            var heli = Services.Audio.PlayLoop(Cues.StreakHeliLoop, p.EyePosition + Vector3.forward * 5f); yield return W(0.6f); var sounding = Loops(); Time.timeScale = 0f; yield return new WaitForSecondsRealtime(0.6f); Time.timeScale = 1f; yield return W(0.6f); var after = Loops(); heli.Stop();
            t.Expect(sounding > 0 && after == sounding, $"loops go on after a pause ({sounding} before, {after} after)");

            // The flamethrower and what is left of it after death and a new scene.
            yield return Take("inferno"); h.Fire = true; yield return W(0.5f); p.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.World }); yield return W(1f);
            var roar = typeof(SpecialFire).GetField("_roar", BindingFlags.NonPublic | BindingFlags.Static); t.Expect(roar.GetValue(null) == null, "the flame goes out when its owner dies");
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Ground); yield return null; Floor(); p = ScriptedInput.Enter(out h, Home, 0); var threw = 0; void Count(string m, string s, LogType k) { if (k == LogType.Exception) threw++; } Application.logMessageReceived += Count; HudState.Mag = -7; yield return W(0.5f); Application.logMessageReceived -= Count;
            t.Expect(threw == 0 && HudState.Mag >= 0, $"the next match works after dying with the flamethrower ({threw} exceptions, magazine {HudState.Mag})"); GameSettings.Data.autoSprint = true;
        }
    }
}
