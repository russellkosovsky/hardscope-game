using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>Pictures of the real prefabs for checking by eye.  python3 -I Tools/u.py method Hardscope.EditorTools.CharacterShots.Run -- -hsOut dir -hsSets aim,moves,undead</summary>
    public static class CharacterShots
    {
        static Camera _cam; static string _out; static readonly List<GameObject> Made = new();

        public static void Run()
        {
            _out = ScenarioRunner.Arg("-hsOut", ".swarm/shots"); Directory.CreateDirectory(_out); EditorSceneManager.OpenScene(Shots.Resolve("Dev_Range"), OpenSceneMode.Single);
            var go = new GameObject("Cam"); _cam = go.AddComponent<Camera>(); _cam.nearClipPlane = 0.05f; _cam.farClipPlane = 300; var d = _cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true;
            foreach (var s in ScenarioRunner.Arg("-hsSets", "aim").Split(',')) { var m = typeof(CharacterShots).GetMethod(s, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.IgnoreCase); if (m == null) { Debug.LogError("no set " + s); continue; } m.Invoke(null, null); Clear(); }
        }
        /// <summary>Rebuilds first, in the same editor session.</summary>
        public static void BuildAndRun() { CharacterBuild.All(); Run(); }
        public static void HouseAndRun() { CharacterBuild.House(); Run(); }
        static void Clear() { foreach (var g in Made) if (g) UnityEngine.Object.DestroyImmediate(g); Made.Clear(); foreach (var g in UnityEngine.Object.FindObjectsByType<Gib>(FindObjectsInactive.Exclude)) UnityEngine.Object.DestroyImmediate(g.gameObject); }

        static void Snap(string name, Vector3 from, Vector3 to, float fov = 30, int w = 1600, int h = 900)
        {
            _cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); _cam.fieldOfView = fov; for (var i = 0; i < 4; i++) Capture.Render(_cam, 320, 180, false);
            File.WriteAllBytes($"{_out}/{name}.png", Capture.Render(_cam, w, h, false)); Debug.Log($"[HS] shot {_out}/{name}.png");
        }

        // ---- stand-in guns until the real ones are here
        static WeaponDef Gun(WeaponClass c)
        {
            var id = c switch { WeaponClass.Pistol => "p9", WeaponClass.Sniper => "longbow", WeaponClass.Shotgun => "spx", WeaponClass.Smg => "smg9", WeaponClass.Lmg => "lmg", _ => "carbine" }; var real = WeaponCatalog.Get(id); if (real && real.worldPrefab) return real;
            var def = ScriptableObject.CreateInstance<WeaponDef>(); def.weaponClass = c; var g = new GameObject("StandIn_" + c); Made.Add(g); var w = g.AddComponent<WorldWeapon>(); var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Rendering/Dev/M_Steel.mat");
            void Box(Vector3 p, Vector3 s, float pitch = 0) { var b = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.DestroyImmediate(b.GetComponent<Collider>()); b.transform.SetParent(g.transform, false); b.transform.localPosition = p; b.transform.localScale = s; b.transform.localRotation = Quaternion.Euler(pitch, 0, 0); b.GetComponent<Renderer>().sharedMaterial = mat; }
            Transform At(string n, Vector3 p) { var t = new GameObject(n).transform; t.SetParent(g.transform, false); t.localPosition = p; return t; }
            if (c == WeaponClass.Pistol) { Box(new(0, 0, 0), new(0.028f, 0.11f, 0.045f), 14); Box(new(0, 0.065f, 0.05f), new(0.03f, 0.036f, 0.19f)); w.muzzle = At("Muzzle", new(0, 0.07f, 0.15f)); w.leftHandGrip = At("Left", new(-0.05f, -0.045f, -0.055f)); w.leftHandGrip.localRotation = Quaternion.LookRotation(new(0.55f, 0.1f, 0.83f), new(-0.8f, 0.2f, 0.45f)); }
            else
            {
                var len = c == WeaponClass.Sniper ? 0.72f : c == WeaponClass.Smg ? 0.34f : 0.52f; Box(new(0, 0, 0), new(0.03f, 0.11f, 0.045f), 14); Box(new(0, 0.075f, 0.08f), new(0.045f, 0.075f, 0.30f)); Box(new(0, 0.08f, 0.22f + len / 2), new(0.022f, 0.022f, len)); Box(new(0, 0.075f, 0.36f), new(0.045f, 0.055f, 0.26f)); Box(new(0, 0.055f, -0.18f), new(0.035f, 0.10f, 0.24f)); Box(new(0, -0.03f, 0.12f), new(0.026f, 0.17f, 0.06f), -10); Box(new(0, 0.135f, 0.08f), new(0.03f, 0.035f, 0.12f));
                w.muzzle = At("Muzzle", new(0, 0.08f, 0.22f + len));
            }
            w.renderers = g.GetComponentsInChildren<Renderer>(); g.transform.position = new Vector3(0, -50, 0); def.worldPrefab = g; return def;
        }

        static SoldierBody Soldier(Vector3 at, float yaw, Team team = Team.Alpha, int skin = 0, WeaponClass gun = WeaponClass.AssaultRifle, float aim = 1f, float pitch = 0, float aimYaw = 0, Vector3 vel = default, Stance stance = Stance.Stand, bool sprint = false, bool slide = false, bool air = false, float phase = 0.1f, WeaponDef weapon = null)
        {
            var s = UnityEngine.Object.Instantiate(Resources.Load<SoldierBody>("Soldier"), at, Quaternion.Euler(0, yaw, 0)); Made.Add(s.gameObject); s.SetSkin(team, skin); s.SetWeapon(weapon ? weapon : Gun(gun));
            s.SetAim(Quaternion.Euler(pitch, yaw + aimYaw, 0) * Vector3.forward, aim); s.SetLocomotion(Quaternion.Euler(0, yaw, 0) * vel, !air, stance, sprint, slide); s.Settle(phase); return s;
        }
        static readonly Vector3 O = new(0, 0, -14);

        static void Aim()
        {
            Soldier(O, 180); Snap("aim_front", O + new Vector3(0.5f, 1.5f, -2.6f), O + Vector3.up * 1.35f, 34); Snap("aim_right", O + new Vector3(-2.4f, 1.5f, -0.4f), O + Vector3.up * 1.3f, 34); Snap("aim_left", O + new Vector3(2.4f, 1.5f, -0.4f), O + Vector3.up * 1.3f, 34); Snap("aim_hands", O + new Vector3(0.9f, 1.55f, -1.1f), O + new Vector3(0, 1.45f, -0.4f), 34);
        }
        static void Moves()
        {
            var i = 0; void Put(Action<Vector3> f) { f(O + new Vector3(-4.2f + i++ * 1.2f, 0, 0)); }
            Put(p => Soldier(p, 200, aim: 0)); Put(p => Soldier(p, 200, vel: new(0, 0, 5.3f), aim: 0.3f)); Put(p => Soldier(p, 200, vel: new(4.9f, 0, 0), phase: 0.3f)); Put(p => Soldier(p, 200, vel: new(0, 0, 7.4f), sprint: true, phase: 0.2f)); Put(p => Soldier(p, 200, stance: Stance.Crouch)); Put(p => Soldier(p, 200, stance: Stance.Crouch, vel: new(0, 0, 2.9f), phase: 0.6f)); Put(p => Soldier(p, 200, slide: true, vel: new(0, 0, 8))); Put(p => Soldier(p, 200, air: true, vel: new(0, 2, 5)));
            Snap("moves", O + new Vector3(0, 1.4f, -8.4f), O + Vector3.up * 0.85f, 26, 1800, 640); Snap("moves_side", O + new Vector3(-7.5f, 2.2f, -5.5f), O + Vector3.up * 0.8f, 30, 1800, 760);
        }
        static void Guns()
        {
            var k = new[] { WeaponClass.AssaultRifle, WeaponClass.Smg, WeaponClass.Sniper, WeaponClass.Shotgun, WeaponClass.Lmg, WeaponClass.Pistol }; for (var i = 0; i < k.Length; i++) { Soldier(O + new Vector3(-3.4f + i * 1.35f, 0, 0), 205, gun: k[i]); Soldier(O + new Vector3(-3.4f + i * 1.35f, 0, 3), 205, gun: k[i], aim: 0); }
            Snap("guns", O + new Vector3(0, 1.5f, -8), O + Vector3.up * 1f, 26, 1800, 760); Snap("guns_ready", O + new Vector3(0, 1.5f, 1.2f), O + new Vector3(0, 1f, 3), 95, 1800, 760);
            Clear(); for (var i = 0; i < 5; i++) Soldier(O + new Vector3(-3f + i * 1.5f, 0, 0), 180 + 60, pitch: -50 + i * 25); Snap("pitch", O + new Vector3(0, 1.4f, -8), O + Vector3.up * 1f, 24, 1800, 760);
            Clear(); Soldier(O, 90, stance: Stance.Prone); Soldier(O + new Vector3(0, 0, -1.6f), 90, stance: Stance.Prone, gun: WeaponClass.Sniper, vel: new(0, 0, 1.1f)); Snap("prone", O + new Vector3(1.4f, 1.1f, -5.2f), O + new Vector3(0, 0.2f, -0.7f), 26);
        }
        static UndeadBody Undead(string prefab, Vector3 at, float yaw, int seed) { var z = UnityEngine.Object.Instantiate(Resources.Load<UndeadBody>(prefab), at, Quaternion.Euler(0, yaw, 0)); Made.Add(z.gameObject); z.Randomize(seed); return z; }
        static void Walkers()
        {
            for (var i = 0; i < 7; i++) Undead("Undead_Walker", O + new Vector3(-3.9f + i * 1.3f, 0, i % 2 * 0.4f), 180 + (i * 37 % 30 - 15), i * 7 + 1).Settle((UndeadGait)(i % 4), i * 0.17f);
            Snap("walkers", O + new Vector3(0, 1.5f, -7.6f), O + Vector3.up * 0.95f, 28, 1800, 720); Snap("walkers_near", O + new Vector3(-0.2f, 1.6f, -1.9f), O + new Vector3(-0.1f, 1.45f, 0), 48);
        }
        static void Gore()
        {
            var hit = new DamageInfo { Direction = Vector3.forward }; for (var i = 0; i < 5; i++) { var z = Undead("Undead_Walker", O + new Vector3(-3f + i * 1.5f, 0, 0), 180, 3); z.Settle(UndeadGait.Walk, 0.3f); if (i > 0) z.Dismember(i == 1 ? HitZone.Head : i == 2 ? HitZone.Arm : i == 3 ? HitZone.Arm : HitZone.Leg, hit); if (i == 3) z.Dismember(HitZone.Arm, hit); if (i == 4) z.Dismember(HitZone.Leg, hit); }
            foreach (var g in UnityEngine.Object.FindObjectsByType<Gib>(FindObjectsInactive.Exclude)) { Made.Add(g.gameObject); g.transform.position += new Vector3(0.35f, -0.15f, -0.5f); }
            Snap("gore", O + new Vector3(0, 1.5f, -6.4f), O + Vector3.up * 0.95f, 28, 1800, 760); Snap("gore_near", O + new Vector3(-1.5f, 1.75f, -1.7f), O + new Vector3(-0.9f, 1.4f, 0), 40);
        }
        static void Teams()
        {
            for (var i = 0; i < 5; i++) Soldier(O + new Vector3(-3.6f + i * 1.0f, 0, 0), 185 + i * 6, Team.Alpha, i, aim: i % 2, phase: i * 0.2f); for (var i = 0; i < 4; i++) Soldier(O + new Vector3(1.6f + i * 1.0f, 0, 0), 172 + i * 6, Team.Bravo, i, aim: (i + 1) % 2, phase: i * 0.2f);
            Snap("teams", O + new Vector3(0.4f, 1.5f, -8.4f), O + new Vector3(0.4f, 0.95f, 0), 26, 1800, 700); Snap("alpha_near", O + new Vector3(-1.7f, 1.6f, -2.9f), O + new Vector3(-1.6f, 1.3f, 0), 58, 1800, 800); Snap("bravo_near", O + new Vector3(3.2f, 1.6f, -2.6f), O + new Vector3(3.1f, 1.3f, 0), 56, 1800, 800);
        }
        static void Horde()
        {
            var bodies = Resources.Load<UndeadBody>("Undead_Walker").BodyCount; var seen = new HashSet<string>(); var k = 0; for (var seed = 0; seed < 400 && seen.Count < bodies; seed++) { var z = Undead("Undead_Walker", O + new Vector3(-4.4f + k * 1.1f, 0, k % 2 * 0.3f), 180, seed); if (!seen.Add(z.Rig.Body.name)) { UnityEngine.Object.DestroyImmediate(z.gameObject); continue; } z.Settle((UndeadGait)(k % 4), k * 0.21f); k++; }
            Snap("horde", O + new Vector3(0, 1.5f, -8.6f), O + Vector3.up * 0.95f, 28, 1900, 680); for (var i = 0; i < 3; i++) Snap("horde_near" + i, O + new Vector3(-3.3f + i * 3.3f, 1.6f, -2.5f), O + new Vector3(-3.3f + i * 3.3f, 1.35f, 0), 62, 1700, 850);
        }
        static void Beasts()
        {
            HoundBody H(Vector3 p, float yaw, int seed) { var h = UnityEngine.Object.Instantiate(Resources.Load<HoundBody>("Undead_Hound"), p, Quaternion.Euler(0, yaw, 0)); Made.Add(h.gameObject); h.Randomize(seed); return h; }
            H(O + new Vector3(-3.6f, 0, 0), 215, 1).Settle(UndeadGait.Sprint, 0.45f); H(O + new Vector3(-2.2f, 0, -0.3f), 200, 2).Settle(UndeadGait.Sprint, 0.9f); H(O + new Vector3(-0.9f, 0, 0), 190, 3).Hold("Attack_0", 0.42f); var a = Undead("Undead_Brute", O + new Vector3(1.0f, 0, 0), 185, 1); a.Settle(UndeadGait.Walk, 0.2f); var b = Undead("Undead_Brute", O + new Vector3(3.4f, 0, 0), 200, 2); b.Hold("Attack_0", 0.55f); Undead("Undead_Walker", O + new Vector3(2.2f, 0, 0.6f), 180, 5).Settle(UndeadGait.Walk, 0.5f);
            Snap("beasts", O + new Vector3(0, 1.4f, -7.4f), O + Vector3.up * 1.05f, 34, 1900, 820); Snap("hound_near", O + new Vector3(-2.9f, 0.9f, -2.6f), O + new Vector3(-2.6f, 0.6f, 0), 50); Snap("brute_near", O + new Vector3(0.7f, 1.7f, -2.3f), O + new Vector3(1.0f, 1.75f, 0), 50); a.Dismember(HitZone.Head, default); Snap("brute_bare", O + new Vector3(0.7f, 1.8f, -2.0f), O + new Vector3(1.0f, 1.8f, 0), 44);
        }
        /// <summary>The special ones and the bosses in a row, a walker beside them for the size; their faces; the clothes of the zones.</summary>
        static void House()
        {
            var k = new[] { "Walker", "Detail", "Burster", "Wailer", "Butler", "Gardener", "General" }; var heads = new List<Transform>();
            for (var i = 0; i < k.Length; i++) { var z = Undead("Undead_" + k[i], O + new Vector3(-5.4f + i * 1.8f, 0, 0), 180, 1); if (z is SpecialBody s) s.Show("Idle_0", 0.5f, k[i] == "General" ? "fire" : ""); else z.Settle(UndeadGait.Walk, 0.2f); heads.Add(z.Head); Debug.Log($"[HS] {k[i]}: {z.Rig.Body.name}, head at {z.Head.position.y - O.y:0.00} m, {string.Join("/", z.Rig.Body.lods.Select(l => l.triangles.Length / 3))} triangles, walk {z.GaitSpeed(UndeadGait.Walk):0.00} jog {z.GaitSpeed(UndeadGait.Jog):0.00}"); }
            Snap("house", O + new Vector3(0, 1.8f, -11f), O + Vector3.up * 1.25f, 34, 1900, 700); for (var i = 1; i < k.Length; i++) { Snap("house_" + k[i], heads[i].position + new Vector3(0.9f, -0.25f, -2.6f), heads[i].position + new Vector3(0, -0.45f, 0), 44, 900, 1000); Snap("face_" + k[i], heads[i].position + new Vector3(0.28f, 0.0f, -0.95f), heads[i].position + new Vector3(0, 0.05f, 0), 36, 700, 700); }
        }
        /// <summary>The Wailer's face when she breathes in and screams; the Detail with half of his vest and none; limbs lost under long cloth.</summary>
        static void HouseClose()
        {
            foreach (var (clip, time) in new[] { ("Idle_0", 0.5f), ("breathe", 1.5f), ("scream", 0.5f), ("choke", 0.4f) }) { var z = (SpecialBody)Undead("Undead_Wailer", O, 180, 1); z.Show(clip, time); Snap("close_" + clip, z.Head.position + new Vector3(0.45f, 0.0f, -1.25f), z.Head.position + new Vector3(0, 0f, 0), 40, 700, 700); Clear(); }
            for (var i = 0; i < 3; i++) { var d = (SpecialBody)Undead("Undead_Detail", O + new Vector3(i * 1.5f - 1.5f, 0, 0), 200, 1); d.Show("Idle_0", 0.5f); if (i == 1) d.ArmourLeft(0.4f); if (i == 2) d.Act(UndeadAct.ArmourBreaks, 0f); }
            foreach (var g in UnityEngine.Object.FindObjectsByType<Gib>(FindObjectsInactive.Exclude)) UnityEngine.Object.DestroyImmediate(g.gameObject); Snap("close_vest", O + new Vector3(0, 1.6f, -4.2f), O + Vector3.up * 1.2f, 46, 1400, 800); Clear(); var hit = new DamageInfo { Direction = Vector3.forward }; var n = 0;
            foreach (var (set, name, zone) in new[] { ("gala", "Dead_Lady_1", HitZone.Leg), ("night", "Dead_Night_2", HitZone.Leg), ("gala", "Dead_Lady_2", HitZone.Arm), ("gala", "Dead_Musician", HitZone.Leg), ("hazmat", "Dead_Suit_1", HitZone.Head) })
                for (var seed = 0; seed < 300; seed++) { var z = Undead("Undead_Walker", O + new Vector3(-3f + n * 1.5f, 0, 0), 190, 0); z.Randomize(seed, set); if (z.Rig.Body.name != name) { UnityEngine.Object.DestroyImmediate(z.gameObject); continue; } z.Settle(UndeadGait.Walk, 0.3f); z.Dismember(zone, hit); n++; break; }
            foreach (var g in UnityEngine.Object.FindObjectsByType<Gib>(FindObjectsInactive.Exclude)) { Made.Add(g.gameObject); g.transform.position += new Vector3(0.45f, -0.1f, -0.6f); } Snap("close_gore", O + new Vector3(0, 1.5f, -6.4f), O + Vector3.up * 0.95f, 32, 1800, 800);
        }
        /// <summary>Good Boy standing, running, sitting, lying and digging.</summary>
        static void Dog()
        {
            var i = 0; foreach (var clip in new[] { "", "run", "sit", "lie", "dig" }) { var h = UnityEngine.Object.Instantiate(Resources.Load<HoundBody>("Undead_GoodBoy"), O + new Vector3(-3f + i++ * 1.5f, 0, 0), Quaternion.Euler(0, 215, 0)); Made.Add(h.gameObject); h.Randomize(1); if (clip == "") h.Settle(UndeadGait.Walk, 0.2f, false); else if (clip == "run") h.Settle(UndeadGait.Sprint, 0.4f); else h.Hold(clip, 0.2f); }
            Snap("dog", O + new Vector3(0, 1.1f, -5.6f), O + Vector3.up * 0.45f, 34, 1800, 700); Snap("dog_face", O + new Vector3(-3.4f, 0.9f, -1.7f), O + new Vector3(-3.25f, 0.72f, -0.4f), 34, 800, 700);
        }
        static void Dresses()
        {
            foreach (var set in new[] { "gala", "garden", "staff", "hazmat", "night" })
            {
                var seen = new HashSet<string>(); var n = 0; var faces = new List<Transform>(); for (var seed = 0; seed < 200 && n < 6; seed++) { var z = Undead("Undead_Walker", O + new Vector3(-3f + n * 1.2f, 0, 0), 180, 0); z.Randomize(seed, set); if (!seen.Add(z.Rig.Body.name)) { UnityEngine.Object.DestroyImmediate(z.gameObject); continue; } z.Settle((UndeadGait)(n % 3), 0.15f + n * 0.21f); faces.Add(z.Head); n++; }
                Snap("dress_" + set, O + new Vector3(0, 1.5f, -6.4f), O + Vector3.up * 0.92f, 30, 1700, 800); for (var i = 0; i < faces.Count; i++) Snap($"dress_{set}_face{i}", faces[i].position + new Vector3(0.22f, 0.04f, -0.85f), faces[i].position + new Vector3(0, 0.03f, 0), 36, 500, 500); Clear();
            }
        }
        /// <summary>Every act of the special ones and the bosses in ten steps, with what is in their hands.</summary>
        static void HouseActs()
        {
            foreach (var (who, acts) in new[] { ("Detail", "Walk_0 Attack_0 Attack_1 break"), ("Burster", "Walk_0 Attack_0 swell"), ("Wailer", "Walk_0 Jog_0 breathe scream choke"), ("Butler", "Walk_0 swipe slam throw catch bell reel bow enter"), ("Gardener", "Walk_0 shears roots furrow reel enter"), ("General", "Walk_0 Sprint_0 slash lunge brand plant douse slam burnout enter") })
                foreach (var act in acts.Split(' '))
                {
                    var set = AssetDatabase.LoadAssetAtPath<ClipSet>($"Assets/Game/Characters/Clips/{who}Clips.asset"); var length = set.entries[set.IndexOf(act)].clip.length;
                    for (var i = 0; i < 9; i++) ((SpecialBody)Undead("Undead_" + who, O + new Vector3(-8f + i * 2f, 0, 0), 215, 1)).Show(act, length * i / 8f, who == "Butler" && act == "Walk_0" && i > 4 ? "guard" : who == "General" ? act is "burnout" ? i > 5 ? "burnt" : "fire" : act == "douse" ? "wet" : "fire" : ""); Snap($"act_{who}_{act}", O + new Vector3(0, 2.0f, -16f), O + Vector3.up * 1.2f, 21, 2000, 400); Clear();
                }
        }
        /// <summary>Every weapon in the armoury, aimed, ready and sprinting, plus a close look at both hands from each side.</summary>
        static void Arsenal()
        {
            var all = WeaponCatalog.Instance.weapons.Where(w => w && w.worldPrefab).ToArray(); Debug.Log("[HS] weapons with a world model: " + string.Join(" ", all.Select(w => w.id)));
            for (var page = 0; page * 8 < all.Length; page++)
            {
                for (var i = 0; i < 8 && page * 8 + i < all.Length; i++) { var w = all[page * 8 + i]; var x = -4.2f + i * 1.2f; Soldier(O + new Vector3(x, 0, 0), 215, weapon: w); Soldier(O + new Vector3(x, 0, -30), 215, weapon: w, aim: 0); Soldier(O + new Vector3(x, 0, 30), 200, weapon: w, aim: 0, sprint: true, vel: new Vector3(0, 0, 7.4f), phase: 0.2f); }
                Snap($"arsenal{page}_aim", O + new Vector3(0, 1.6f, -7f), O + Vector3.up * 1.15f, 24, 1900, 620); Snap($"arsenal{page}_ready", O + new Vector3(0, 1.6f, -37f), O + new Vector3(0, 1.15f, -30), 24, 1900, 620); Snap($"arsenal{page}_run", O + new Vector3(0, 1.6f, 23f), O + new Vector3(0, 1.15f, 30), 24, 1900, 620); Clear();
            }
            foreach (var w in all) { Soldier(O, 180, weapon: w); Snap("hands_" + w.id + "_l", O + new Vector3(1.25f, 1.5f, -0.75f), O + new Vector3(0.02f, 1.48f, -0.32f), 36, 640, 480); Snap("hands_" + w.id + "_r", O + new Vector3(-1.25f, 1.5f, -0.75f), O + new Vector3(0.02f, 1.48f, -0.32f), 36, 640, 480); Clear(); }
        }
        /// <summary>Reload, melee and throw in steps.</summary>
        static void Actions()
        {
            foreach (var (n, t) in new[] { ("Reload", new[] { 0.05f, 0.2f, 0.35f, 0.45f, 0.6f, 0.75f, 0.9f }), ("Melee", new[] { 0.05f, 0.2f, 0.32f, 0.45f, 0.6f, 0.75f, 0.92f }), ("Throw", new[] { 0.05f, 0.2f, 0.32f, 0.45f, 0.56f, 0.7f, 0.9f }) })
            {
                for (var i = 0; i < t.Length; i++) { var s = Soldier(O + new Vector3(-3.9f + i * 1.3f, 0, 0), 205); s.ShowAction(n, t[i]); } Snap("act_" + n, O + new Vector3(0, 1.6f, -6.6f), O + Vector3.up * 1.15f, 26, 1900, 640); Clear();
            }
        }
        /// <summary>The same melee-range close-ups with full-size and half-size normal maps. Every pose is held still, so any difference is the map.</summary>
        static void Normals()
        {
            foreach (var (tag, size) in new[] { ("full", 4096), ("half", 2048) })
            {
                CharacterBuild.NormalSize = size; CharacterBuild.Textures(); var n = 0; var seen = new HashSet<string>();
                void Close(Transform head) { Snap($"normals_{n}_{tag}", head.position + new Vector3(0.25f, 0.06f, -0.85f), head.position + new Vector3(0, -0.02f, 0), 42, 1000, 900); n++; }
                foreach (var skin in new[] { 0, 3 }) { var s = Soldier(O, 185, Team.Alpha, skin, aim: 0); Close(s.Head); Clear(); }
                for (var seed = 0; seed < 200 && n < 6; seed++) { var z = Undead("Undead_Walker", O, 185, seed); if (z.Rig.Body.name is "Undead_Orderly" or "Undead_Nurse" or "Undead_Soldier" or "Undead_Worker" && seen.Add(z.Rig.Body.name)) { z.Hold("Idle_1", 0.5f); Close(z.Head); } Clear(); }
            }
        }
    }
}
