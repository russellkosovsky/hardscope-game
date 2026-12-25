using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Puts the parts of a fitted gun on a model of it: in the hands, on soldiers, in the kill cam, on the bench in the menu. Call it once, right after the model is made. A part without a model does not show and changes nothing.
    /// The gun prefabs carry empty mounts, set by the armoury (Weapons/Editor/GearMounts.cs): Mount_Sight on the rail, Mount_Muzzle at the end of the barrel, Mount_Magazine on the floor plate, moving with the magazine.
    /// Models come from Resources/Gear: {part}_{gun} if there is one, else {part}. Origin on the mount, +Z toward the muzzle, +Y up. Meshes end in _LOD0, _LOD1, _LOD2: the hands use the first, in the world each goes with that level of the gun. Glass is called "Glass".
    /// A magazine model is the whole magazine: the gun's own disappears, bone and bullets stay.
    /// </summary>
    public static class GearModels
    {
        public static string Mount(GearSlot s) => "Mount_" + s;
        /// <summary>What the gun loses when a part takes its place: a bone in first person ("gun_scope"), and in the world the same mesh without it ("carbine_noSight_LOD0").</summary>
        static string Own(GearSlot s) => s switch { GearSlot.Sight => "gun_scope", GearSlot.Muzzle => "gun_muzzlebreak", _ => null };

        static readonly Dictionary<string, GameObject> Loaded = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Loaded.Clear();
        /// <summary>The model of a part on this gun, or null while nobody has made it.</summary>
        public static GameObject Of(GearDef part, WeaponDef gun) => Find(part.Model + "_" + gun.id) is { } own && own ? own : Find(part.Model);
        static GameObject Find(string path) { if (!Loaded.TryGetValue(path, out var g)) Loaded[path] = g = Resources.Load<GameObject>(path); return g; }

        /// <summary>First person. Also moves the point the eye lines up with, and the end of the barrel. models: for tests, instead of Resources.</summary>
        public static void Dress(ViewmodelRig rig, WeaponDef gun, Func<GearDef, WeaponDef, GameObject> models = null)
        {
            if (!rig || !gun || gun.parts == null) return; var added = new List<Renderer>();
            foreach (GearSlot s in Enum.GetValues(typeof(GearSlot)))
            {
                if (!Hang(rig.transform, gun, s, models, out var part, out var it)) continue;
                foreach (var r in it.GetComponentsInChildren<Renderer>(true)) if (Level(r) > 0) r.gameObject.SetActive(false); else added.Add(r);
                var bone = s == GearSlot.Magazine ? it.parent.parent : Own(s) is { } own ? Deep(rig.transform, own) : null; if (bone) Fold(rig, bone); if (s == GearSlot.Sight && Deep(rig.transform, "Lens") is { } glass) glass.gameObject.SetActive(false);
                if (s == GearSlot.Muzzle && rig.muzzle) rig.muzzle = End(it, part); if (s == GearSlot.Sight && rig.sight) Aim(rig, it, part);
            }
            if (added.Count > 0) rig.weaponRenderers = Joined(rig.weaponRenderers, added);
        }

        /// <summary>Soldiers, the ground, the menu.</summary>
        public static void Dress(WorldWeapon model, WeaponDef gun, Func<GearDef, WeaponDef, GameObject> models = null)
        {
            if (!model || !gun || gun.parts == null) return; var added = new List<Renderer>(); var without = ""; var meshes = model.GetComponentsInChildren<MeshFilter>(true);
            foreach (GearSlot s in Enum.GetValues(typeof(GearSlot)))
            {
                if (!Hang(model.transform, gun, s, models, out var part, out var it)) continue; if (s == GearSlot.Muzzle && model.muzzle) model.muzzle = End(it, part); if (Array.Exists(meshes, f => f.name.Contains("_no" + s))) without += "_no" + s;
                foreach (var r in it.GetComponentsInChildren<Renderer>(true)) { added.Add(r); if (r.name == "Glass") r.sharedMaterials = new[] { r.sharedMaterials[0] }; }   // the window behind it is for the eye at the gun
                if (s == GearSlot.Sight && Deep(model.transform, "Lens") is { } glass) glass.gameObject.SetActive(false);
            }
            if (without != "") foreach (var f in meshes) { var at = f.name.IndexOf("_no", StringComparison.Ordinal); if (at > 0 && f.name.IndexOf(without + "_LOD", StringComparison.Ordinal) == at && Array.Find(meshes, m => m.name == f.name.Remove(at, without.Length)) is { } shown) shown.sharedMesh = f.sharedMesh; }
            if (added.Count == 0) return; model.renderers = Joined(model.renderers, added);
            if (!model.TryGetComponent<LODGroup>(out var group)) return; var lods = group.GetLODs();
            for (var i = 0; i < lods.Length; i++) lods[i].renderers = Joined(lods[i].renderers, added.FindAll(r => Level(r) == i || Level(r) < 0 && i < 2)); group.SetLODs(lods);
        }

        /// <summary>The level of detail a mesh is for, by its name; -1 = none.</summary>
        static int Level(Renderer r) { var n = r.name; return n.Length > 5 && n.IndexOf("_LOD", StringComparison.Ordinal) == n.Length - 5 ? n[^1] - '0' : -1; }

        static bool Hang(Transform root, WeaponDef gun, GearSlot s, Func<GearDef, WeaponDef, GameObject> models, out GearDef part, out Transform it)
        {
            it = null; part = Gear.On(gun, gun.parts, s); if (part == null || Deep(root, Mount(s)) is not { } mount) return false; var model = models != null ? models(part, gun) : Of(part, gun); if (!model) return false;
            it = UnityEngine.Object.Instantiate(model, mount, false).transform; it.name = model.name; it.localPosition = Vector3.zero; it.localRotation = Quaternion.identity;
            foreach (var t in it.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.gameObject.layer; foreach (var c in it.GetComponentsInChildren<Collider>(true)) c.enabled = false; return true;
        }

        static Transform End(Transform it, GearDef part) => Deep(it, "Muzzle") is { } own ? own : Point(it, "Muzzle", new Vector3(0f, 0f, part.Length));
        static Transform Point(Transform on, string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(on, false); t.localPosition = at; return t; }

        /// <summary>The pose that puts the glass on the middle of the view, worked out like the armoury does for the gun's own sight. The model must still stand as it came: idle, first picture.</summary>
        static void Aim(ViewmodelRig rig, Transform it, GearDef part)
        {
            var glass = Deep(it, "Sight") is { } own ? own : Point(it, "Sight", new Vector3(0f, part.Eye, 0f)); var root = rig.transform; var turn = Quaternion.Inverse(Quaternion.Inverse(root.rotation) * glass.rotation);
            rig.sight = glass; rig.adsEuler = turn.eulerAngles; rig.adsPosition = new Vector3(0f, 0f, part.Relief) - turn * root.InverseTransformPoint(glass.position);
        }

        /// <summary>Folds what hangs on a bone into a point: the skin follows a stand-in that no clip moves.</summary>
        static void Fold(ViewmodelRig rig, Transform bone)
        {
            var nowhere = Point(bone.parent, bone.name + "_folded", bone.localPosition); nowhere.localScale = Vector3.zero;
            foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var bones = skin.bones; var i = Array.IndexOf(bones, bone); if (i < 0) continue; bones[i] = nowhere; skin.bones = bones; }
        }

        static Renderer[] Joined(Renderer[] a, List<Renderer> b) { var all = new List<Renderer>(a ?? Array.Empty<Renderer>()); all.AddRange(b); return all.ToArray(); }
        static Transform Deep(Transform t, string name) { if (t.name == name) return t; foreach (Transform c in t) if (Deep(c, name) is { } hit) return hit; return null; }
    }
}
