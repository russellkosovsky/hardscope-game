using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Attachments: the rules of docs/GEAR.md, the mounts on the prefabs, and what a part does to a model.</summary>
    public class GearTests
    {
        static IEnumerable<WeaponDef> Guns => WeaponCatalog.Instance.weapons; static GunSetup With(GearDef p) => new() { [p.Slot] = p.Id };
        static IEnumerable<(WeaponDef gun, GearDef part)> Pairs => Guns.SelectMany(g => Gear.Parts.Where(p => p.Fits(g)).Select(p => (g, p)));
        static IEnumerable<WeaponDef> Every(WeaponDef g)
        {
            IEnumerable<string> In(GearSlot s) => Gear.For(g, s).Select(p => p.Id).Prepend("");
            foreach (var a in In(GearSlot.Sight)) foreach (var b in In(GearSlot.Muzzle)) foreach (var c in In(GearSlot.Magazine)) yield return Gear.Fit(g, new GunSetup { sight = a, muzzle = b, magazine = c });
        }
        static Transform Deep(Transform t, string n) => t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == n);

        [Test] public void EveryPartFitsEveryGunThatClaimsIt()
        {
            Assert.GreaterOrEqual(Pairs.Count(), 30);
            foreach (var (g, p) in Pairs)
            {
                var d = Gear.Fit(g, With(p)); var what = $"{g.id} + {p.Id}"; Assert.AreNotSame(g, d, what); Assert.AreEqual(g.id, d.id, what); Assert.AreSame(g, d.plain, what); Assert.AreEqual(p.Id, d.parts[p.Slot], what); Assert.AreSame(d, Gear.Fit(g, With(p)), what + ": a second copy"); Assert.AreSame(g, Gear.Fit(d, null), what + ": off again");
                Assert.AreEqual(p.Quiet, d.quiet, what); Assert.IsTrue(d.icon == g.icon && d.viewmodelPrefab == g.viewmodelPrefab && d.worldPrefab == g.worldPrefab, what);
                foreach (var prefab in new[] { g.viewmodelPrefab, g.worldPrefab }) Assert.IsNotNull(Deep(prefab.transform, GearModels.Mount(p.Slot)), $"{prefab.name} has no {GearModels.Mount(p.Slot)}");
            }
        }

        [Test] public void TheGunsThemselvesNeverChange()
        {
            var before = Guns.Select(JsonUtility.ToJson).ToArray(); foreach (var g in Guns) foreach (var d in Every(g)) { d.recoilPattern[0] += Vector2.one * 0f; Assert.AreNotEqual(0, d.magSize); }
            Assert.AreEqual(before, Guns.Select(JsonUtility.ToJson).ToArray()); foreach (var (g, p) in Pairs) { var d = Gear.Fit(g, With(p)); Assert.AreNotSame(g.recoilPattern, d.recoilPattern); Assert.AreNotSame(g.damageByRange, d.damageByRange); }
        }

        [Test] public void OldAndBrokenClassesLoad()
        {
            var old = JsonUtility.FromJson<SettingsData>("{\"classes\":[{\"name\":\"Mine\",\"primary\":\"ak\",\"secondary\":\"p9\",\"lethal\":1,\"tactical\":1,\"perks\":[\"swift\"]}],\"selectedClass\":0}").classes[0];
            Assert.AreEqual("ak", old.primary); Assert.IsNotNull(old.primaryGear); Assert.IsTrue(old.primaryGear.Bare && old.secondaryGear.Bare); var ak = WeaponCatalog.Get("ak"); Assert.AreSame(ak, Gear.Fit(ak, old.primaryGear)); Assert.AreSame(ak, Gear.Fit(ak, null));
            old.primaryGear.sight = "holo"; old.secondaryGear.muzzle = "suppressor"; var again = old.Clone(); Assert.AreEqual("holo", again.primaryGear.sight); Assert.AreEqual("suppressor", again.secondaryGear.muzzle);
            Assert.AreSame(ak, Gear.Fit(ak, new GunSetup { sight = "gone", muzzle = "extended" }), "unknown part, part in the wrong slot"); var bow = WeaponCatalog.Get("longbow"); Assert.AreSame(bow, Gear.Fit(bow, new GunSetup { sight = "3x" }), "a sight no sniper rifle takes");
            var painted = Gear.Fit(ak, new GunSetup { camo = "tiger" }); Assert.AreNotSame(ak, painted, "paint alone counts"); Assert.AreEqual("tiger", painted.parts.camo); Assert.AreEqual(ak.magSize, painted.magSize); Assert.AreNotSame(painted, Gear.Fit(ak, new GunSetup { camo = "gold" })); Assert.AreSame(ak, Gear.Fit(ak, new GunSetup { camo = "gone" }));
        }

        [Test] public void NoPartIsWorthMoreThanOneHit()
        {
            foreach (var g in Guns) foreach (var d in Every(g)) if (d != g)
                foreach (var z in new[] { HitZone.Chest, HitZone.Head, HitZone.Neck, HitZone.Stomach, HitZone.Arm, HitZone.Leg }) for (var r = 0f; r <= 200f; r += 0.5f) { var more = GunMath.Hits(d, r, z) - GunMath.Hits(g, r, z); Assert.IsTrue(more is >= 0 and <= 1, $"{g.id} with {d.parts.muzzle}: {more:+0;-0} hits at {r} m, {z}"); }
        }

        [Test] public void EveryPartGivesAndCosts()
        {
            foreach (var p in Gear.Parts)
            {
                var good = new[] { p.Zoom > 0f, p.Quiet, p.Climb < 1f, p.Rounds > 1f, p.AdsTime < 1f, p.Reload < 1f, p.Hip < 1f }.Count(x => x); var bad = new[] { p.AdsTime > 1f, p.Reload > 1f, p.Hip > 1f, p.Range < 1f || p.Reach > 0f, p.Move < 1f, p.Climb > 1f }.Count(x => x);
                Assert.IsTrue(good == 1 && bad == 1, $"{p.Id}: {good} good, {bad} bad"); Assert.IsFalse(string.IsNullOrEmpty(p.Line), p.Id);
            }
            foreach (var g in Guns.Where(g => Gear.Part("suppressor").Fits(g))) { var d = Gear.Fit(g, new GunSetup { muzzle = "suppressor" }); Assert.Less(GunMath.FullPower(d), GunMath.FullPower(g) * 0.85f, g.id + ": silence is free"); Assert.LessOrEqual(GunMath.FullPower(d), 46f, g.id); Assert.Less(d.hapticKick, g.hapticKick); Assert.Less(d.hapticTail, g.hapticTail); }
        }

        [Test] public void TheLongbowStaysAQuickscopeRifle() { foreach (var d in Every(WeaponCatalog.Get("longbow"))) Assert.LessOrEqual(GunMath.TimeToAim(d), 0.2f); }

        [Test] public void EveryPartHasAModelForEveryGun() { foreach (var (g, p) in Pairs) Assert.IsNotNull(GearModels.Of(p, g), $"{p.Id} for {g.id}"); }
        static readonly List<GameObject> _made = new(); [TearDown] public void Clean() { foreach (var g in _made) if (g) Object.DestroyImmediate(g); _made.Clear(); }
        static T Make<T>(GameObject prefab) where T : Component { var g = Object.Instantiate(prefab); _made.Add(g); return g.GetComponent<T>(); }

        [Test] public void MountedSightsLookWhereTheShotGoes()
        {
            foreach (var (g, p) in Pairs.Where(x => x.part.Slot == GearSlot.Sight))
            {
                var rig = Make<ViewmodelRig>(g.viewmodelPrefab); var own = Deep(rig.transform, "gun_scope"); GearModels.Dress(rig, Gear.Fit(g, With(p))); rig.transform.SetPositionAndRotation(rig.adsPosition, Quaternion.Euler(rig.adsEuler)); var at = rig.sight.position; var far = at + rig.sight.forward * (30f - at.z);
                var what = $"{g.id} + {p.Id}"; Assert.AreEqual("Sight", rig.sight.name, what); Assert.Less(new Vector2(at.x, at.y).magnitude * 30f / at.z, 0.02f, what + ": eye through the glass, 30 m"); Assert.Less(new Vector2(far.x, far.y).magnitude, 0.03f, what + ": along the glass, 30 m"); Assert.Greater(at.z, 0.105f, what + ": in the eye");
                var glass = Deep(rig.transform, "Lens"); Assert.IsTrue(!glass || !glass.gameObject.activeSelf, what + ": its own glass is still there"); if (own) Assert.IsFalse(rig.GetComponentsInChildren<SkinnedMeshRenderer>().Any(s => s.bones.Contains(own)), what + ": its own sight is still there"); Clean();
            }
        }

        static Bounds Size(Transform t) { var r = t.GetComponentsInChildren<MeshRenderer>(); var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds); return b; }

        /// <summary>The flash starts where the part ends, on the line of the barrel, and nothing of the old muzzle sticks out in front.</summary>
        [Test] public void MuzzlePartsMoveTheFlashAndKeepTheRest()
        {
            foreach (var (g, p) in Pairs.Where(x => x.part.Slot == GearSlot.Muzzle))
            {
                var what = $"{g.id} + {p.Id}"; var rig = Make<ViewmodelRig>(g.viewmodelPrefab); var world = Make<WorldWeapon>(g.worldPrefab); var b = world.muzzle.position; var aim = rig.adsPosition; var own = g.id == "p9" ? 0.07f : 0f;   // the P9's own compensator goes
                var a = rig.muzzle.position; var fwd = rig.sight.forward; var d = Gear.Fit(g, With(p)); GearModels.Dress(rig, d); GearModels.Dress(world, d); var on = world.muzzle.position - b; var part = Size(world.transform.Cast<Transform>().First(t => t.name == "Mount_Muzzle"));
                Assert.Less(new Vector2(on.x, on.y).magnitude, 0.004f, what + ": off the barrel"); Assert.Greater(on.z + own, p.Quiet ? 0.06f : 0.002f, what + ": shorter than the barrel"); Assert.Less(on.z, 0.26f, what); Assert.AreEqual(part.max.z, world.muzzle.position.z, 0.003f, what + ": flash not at its end"); Assert.AreEqual(on.z, Vector3.Dot(rig.muzzle.position - a, fwd), 0.003f, what + ": hands and world differ");
                Assert.AreEqual(aim, rig.adsPosition, what); if (g.id is "carbine" or "smg9") Assert.IsTrue(Deep(rig.transform, "Lens").gameObject.activeSelf, what + ": took the sight along"); Clean();
            }
        }

        /// <summary>Every level of the gun shows each part once, and only the hands see through the window of a sight.</summary>
        [Test] public void EachLevelOfTheGunHasItsOwnMesh()
        {
            foreach (var (g, p) in Pairs)
            {
                var what = $"{g.id} + {p.Id}"; var w = Make<WorldWeapon>(g.worldPrefab); GearModels.Dress(w, Gear.Fit(g, With(p))); var lods = w.GetComponent<LODGroup>().GetLODs(); var mount = w.transform.Cast<Transform>().First(t => t.name == GearModels.Mount(p.Slot)); var from = p.Slot == GearSlot.Magazine ? 2 : 3;
                for (var i = 0; i < 3; i++) { var on = lods[i].renderers.Where(r => r.transform.IsChildOf(mount) && r.name != "Glass").ToArray(); Assert.AreEqual(i < from ? 1 : 0, on.Length, $"{what} level {i}"); if (i < from) StringAssert.EndsWith("_LOD" + i, on[0].name, what); foreach (var r in lods[i].renderers.Where(r => r.name == "Glass")) Assert.AreEqual(1, r.sharedMaterials.Length, what); }
                var rig = Make<ViewmodelRig>(g.viewmodelPrefab); var before = rig.weaponRenderers.Length; GearModels.Dress(rig, Gear.Fit(g, With(p))); Assert.AreEqual(before + (p.Slot == GearSlot.Sight ? 2 : 1), rig.weaponRenderers.Length, what); Assert.IsFalse(rig.GetComponentsInChildren<Renderer>().Any(r => r.name.EndsWith("_LOD1") || r.name.EndsWith("_LOD2")), what + ": low meshes in the hand"); Clean();
            }
        }

        /// <summary>The long magazine takes the place of the old one, hangs on the same bone and reaches at least 3 cm farther down.</summary>
        [Test] public void LongMagazinesReplaceTheOldOne()
        {
            foreach (var (g, p) in Pairs.Where(x => x.part.Slot == GearSlot.Magazine))
            {
                var rig = Make<ViewmodelRig>(g.viewmodelPrefab); var mount = Deep(rig.transform, "Mount_Magazine"); var bone = mount.parent; GearModels.Dress(rig, Gear.Fit(g, With(p))); Assert.IsFalse(rig.GetComponentsInChildren<SkinnedMeshRenderer>().Any(s => s.bones.Contains(bone)), g.id + ": the old magazine is still there");
                var w = Make<WorldWeapon>(g.worldPrefab); var low = Lowest(w); GearModels.Dress(w, Gear.Fit(g, With(p))); Assert.Greater(low - Lowest(w), 0.018f, g.id + ": not longer"); Clean();
            }
        }
        static float Lowest(WorldWeapon w) { var at = Deep(w.transform, "Mount_Magazine"); var low = float.MaxValue; foreach (var f in w.GetComponentsInChildren<MeshFilter>()) if (f.name.EndsWith("_LOD0")) foreach (var v in f.sharedMesh.vertices) { var q = f.transform.TransformPoint(v); if (Mathf.Abs(q.z - at.position.z) < 0.055f) low = Mathf.Min(low, q.y); } return low; }

        [Test] public void OwnPartsMakeRoomOnTheWorldModel()
        {
            foreach (var (id, setup) in new[] { ("carbine", new GunSetup { sight = "holo" }), ("smg9", new GunSetup { sight = "3x" }), ("p9", new GunSetup { muzzle = "suppressor" }), ("carbine", new GunSetup { sight = "3x", magazine = "extended" }), ("p9", new GunSetup { muzzle = "brake", magazine = "extended" }) })
            {
                var g = WeaponCatalog.Get(id); var plain = Make<WorldWeapon>(g.worldPrefab); var w = Make<WorldWeapon>(g.worldPrefab); GearModels.Dress(w, Gear.Fit(g, setup));
                for (var i = 0; i < 3; i++) { Mesh Of(WorldWeapon x) => x.GetComponent<LODGroup>().GetLODs()[i].renderers[0].GetComponent<MeshFilter>().sharedMesh; Mesh full = Of(plain), less = Of(w); Assert.AreNotSame(full, less, $"{id} LOD{i}"); Assert.IsTrue(id == "p9" ? less.bounds.max.z < full.bounds.max.z - 0.03f : less.bounds.max.y < full.bounds.max.y - 0.015f, $"{id} LOD{i}: still there"); }
                Assert.IsFalse(plain.GetComponentsInChildren<MeshRenderer>().Any(r => r.name.Contains("_no")), id + ": both meshes at once"); Clean();
            }
        }
    }
}
