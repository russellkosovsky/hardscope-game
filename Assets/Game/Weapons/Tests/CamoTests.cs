using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    public class CamoTests
    {
        static readonly string[] Ids = { "carbine", "ak", "smg45", "smg9", "longbow", "warden", "reaper", "spx", "sawnoff", "lmg", "p9", "r357", "gl6", "inferno", "arc", "knife" };
        static readonly string[] Camos = GunPaint.Camos.ToArray();
        GameObject _g; [TearDown] public void Clean() { if (_g) Object.DestroyImmediate(_g); }
        ViewmodelRig Hands(string id) { if (_g) Object.DestroyImmediate(_g); _g = Object.Instantiate(WeaponCatalog.Get(id).viewmodelPrefab); return _g.GetComponent<ViewmodelRig>(); }
        WorldWeapon World(string id) { if (_g) Object.DestroyImmediate(_g); _g = Object.Instantiate(WeaponCatalog.Get(id).worldPrefab); return _g.GetComponent<WorldWeapon>(); }
        static bool Painted(Renderer r) => r.sharedMaterials.Any(m => m.shader.name == "Hardscope/WeaponCamo");

        [Test] public void EveryCamoOfTheGameHasItsPattern() { CollectionAssert.AreEquivalent(Gear.Camos.Select(c => c.Id), Camos); foreach (var c in Camos) { var t = Resources.Load<Texture2D>("Camos/" + c); Assert.IsNotNull(t, c); Assert.AreEqual(1024, t.width, c); Assert.AreEqual(TextureWrapMode.Repeat, t.wrapMode, c); } }

        [TestCaseSource(nameof(Ids))] public void EveryGunTakesPaint(string id)
        {
            var gun = WeaponCatalog.Get(id); Assert.IsNotNull(Resources.Load<Texture2D>("Camos/Wear/" + id), "wear map");
            var r = Hands(id); GunPaint.Apply(_g, "tiger", gun); foreach (var x in r.weaponRenderers) Assert.AreEqual(x is SkinnedMeshRenderer, Painted(x), x.name); foreach (var x in r.armRenderers) Assert.IsFalse(Painted(x), "arms");
            foreach (var x in r.weaponRenderers.OfType<SkinnedMeshRenderer>()) { var m = x.sharedMesh; var at = new System.Collections.Generic.List<Vector3>(); m.GetUVs(3, at); Assert.AreEqual(m.vertexCount, at.Count, "place of every vertex"); }
            var w = World(id); GunPaint.Apply(_g, "tiger", gun); foreach (var x in w.renderers) Assert.AreEqual(x.name != "Lens", Painted(x), x.name);
        }

        /// <summary>First person and world must see the gun the same way round: Z along the barrel, Y up, in metres.</summary>
        [TestCaseSource(nameof(Ids))] public void ThePatternHasOneScaleAndOneDirection(string id)
        {
            if (id == "knife") return; var gun = WeaponCatalog.Get(id); var r = Hands(id); GunPaint.Apply(_g, "urban", gun); var at = new System.Collections.Generic.List<Vector3>(); r.weaponRenderers.OfType<SkinnedMeshRenderer>().First().sharedMesh.GetUVs(3, at); var b = new Bounds(at[0], Vector3.zero); foreach (var p in at) b.Encapsulate(p);
            var w = World(id); var mesh = w.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0")); Assert.Less(Quaternion.Angle(mesh.transform.localRotation, Quaternion.identity), 0.1f, "world model turned"); Assert.AreEqual(1f, mesh.transform.lossyScale.x, 0.001f); var s = mesh.sharedMesh.bounds.size;
            Assert.Greater(b.size.z, b.size.x * 1.5f, "barrel along Z"); Assert.AreEqual(s.z, b.size.z, 0.12f * s.z + 0.03f, "length"); Assert.AreEqual(s.x, b.size.x, 0.25f * s.x + 0.03f, "width");
        }

        [Test] public void PaintComesOffAgain()
        {
            var gun = WeaponCatalog.Get("ak"); var r = Hands("ak"); var before = r.weaponRenderers.Select(x => x.sharedMaterial).ToArray(); var mesh = r.weaponRenderers.OfType<SkinnedMeshRenderer>().First().sharedMesh;
            GunPaint.Apply(_g, "", gun); Assert.IsNull(_g.GetComponent<GunPaint>()); GunPaint.Apply(_g, "gold", gun); GunPaint.Apply(_g, "rust", gun); StringAssert.EndsWith("_rust", r.weaponRenderers[0].sharedMaterial.name); GunPaint.Apply(_g, null, gun);
            CollectionAssert.AreEqual(before, r.weaponRenderers.Select(x => x.sharedMaterial)); Assert.AreSame(mesh, r.weaponRenderers.OfType<SkinnedMeshRenderer>().First().sharedMesh); GunPaint.Apply(_g, "nonsense", gun); CollectionAssert.AreEqual(before, r.weaponRenderers.Select(x => x.sharedMaterial));
        }

        [Test] public void TheForgeWins()
        {
            var gun = WeaponCatalog.Get("carbine"); var r = Hands("carbine"); bool Forged() => r.weaponRenderers[0].sharedMaterial.shader.name == "Hardscope/WeaponForge"; GunPaint.Apply(_g, "desert", gun); r.SetUpgraded(true); GunPaint.Apply(_g, "desert", gun); Assert.IsTrue(Forged()); GunPaint.Apply(_g, "", gun); Assert.IsTrue(Forged());
            GunPaint.Apply(_g, "desert", gun); r.SetUpgraded(false); GunPaint.Apply(_g, "desert", gun); Assert.IsTrue(Painted(r.weaponRenderers[0]));
        }

        [Test] public void GunsOfOneKindShareTheirPaint()
        {
            var gun = WeaponCatalog.Get("smg9"); var a = Object.Instantiate(gun.worldPrefab); var w = World("smg9"); GunPaint.Apply(a, "digital", gun); GunPaint.Apply(_g, "digital", gun); Assert.AreSame(a.GetComponent<WorldWeapon>().renderers[0].sharedMaterial, w.renderers[0].sharedMaterial); Object.DestroyImmediate(a);
        }
    }
}
