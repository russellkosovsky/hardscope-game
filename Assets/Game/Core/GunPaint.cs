using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// The coat of paint on one gun model. Apply is the only call: first-person and world models, soldiers, the kill cam, the menu; again after ViewmodelRig/WorldWeapon.SetUpgraded, and after parts were hung on.
    /// The Forge's finish wins: a forged gun stays as it is. Materials are shared by all guns of a kind and nothing runs per frame.
    /// Patterns are drawn by Tools/weapons/camos.py, where paint chips by Tools/weapons/wear.py, the shader is Weapons/Shaders/WeaponCamo.shader.
    /// </summary>
    public class GunPaint : MonoBehaviour
    {
        /// <summary>How a camo sits on every gun alike. tile = metres one pattern covers, shade = how much of the pattern's light is left, relief = depth in metres, edge and rub = how fast it goes at edges and under hands, play = how much its gloss varies, dirt = how much of the gun's own dirt shows.</summary>
        readonly struct Look
        {
            public readonly Vector4 Paint, Wear; public readonly Color Shade;
            public Look(float tile, float gloss, float shade, float metal = 0, float relief = 0, float edge = 1, float rub = 0.5f, float play = 0.2f, float dirt = 1) { Paint = new Vector4(1f / tile, gloss, metal, relief); Wear = new Vector4(edge, rub, play, dirt); Shade = new Color(shade, shade, shade); }
        }
        // shade: the maps' sun is strong and golden, and paint lighter than about a third of white burns out in it.
        static readonly Dictionary<string, Look> Looks = new()
        {
            ["woodland"] = new(0.34f, 0.28f, 0.74f), ["desert"] = new(0.34f, 0.25f, 0.52f), ["urban"] = new(0.36f, 0.32f, 0.72f), ["tiger"] = new(0.32f, 0.31f, 0.64f), ["winter"] = new(0.34f, 0.24f, 0.58f, edge: 1.2f, rub: 0.75f), ["digital"] = new(0.30f, 0.28f, 0.80f, edge: 0.9f),
            ["carbon"] = new(0.16f, 0.74f, 1f, relief: 0.00022f, edge: 0.55f, rub: 0.2f, play: 0.1f, dirt: 0.5f), ["rust"] = new(0.30f, 0.22f, 0.80f, metal: 0.1f, relief: 0.00030f, edge: 0.75f, rub: 0.7f, play: 0.35f), ["gold"] = new(0.17f, 0.62f, 1f, metal: 0.86f, relief: 0.00016f, edge: 0.45f, rub: 0.2f, play: 0.34f, dirt: 0.7f),
        };
        public static IEnumerable<string> Camos => Looks.Keys;
        /// <summary>Materials that never take paint, by a part of their name. Rounds, bolts, sights, bores and rubber of the guns themselves are left out by their wear map.</summary>
        static readonly string[] Bare = { "arms", "lens", "glass", "dot", "rubber", "brass", "round", "etch" };

        static readonly int Camo = Shader.PropertyToID("_Camo"), WearMap = Shader.PropertyToID("_Wear"), Numbers = Shader.PropertyToID("_SpecColor"), Wearing = Shader.PropertyToID("_EmissionColor"), Stored = Shader.PropertyToID("_Cutoff"), Tint = Shader.PropertyToID("_BaseColor"), Grain = Shader.PropertyToID("_DetailAlbedoMap");
        static readonly int[] Maps = { Shader.PropertyToID("_BaseMap"), Shader.PropertyToID("_BumpMap"), Shader.PropertyToID("_MetallicGlossMap"), Shader.PropertyToID("_OcclusionMap"), Grain, Shader.PropertyToID("_DetailNormalMap") };
        static readonly int[] Strengths = { Shader.PropertyToID("_Smoothness"), Shader.PropertyToID("_BumpScale"), Shader.PropertyToID("_OcclusionStrength"), Shader.PropertyToID("_DetailAlbedoMapScale"), Shader.PropertyToID("_DetailNormalMapScale") };
        static readonly Dictionary<(Material, string, bool), Material> Made = new(); static readonly Dictionary<Mesh, Mesh> Placed = new(); static readonly List<Renderer> Found = new(); static Texture2D _new; static Material _sheet;
        /// <summary>Missing in a finished game older than the camos that runs newer code (Tools/app.py): then guns stay plain.</summary>
        static Material Sheet => _sheet ? _sheet : _sheet = Resources.Load<Material>("Camos/Paint");

        // What a match painted is let go with its scene; the clean-up after it takes the memory back.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Forget(default); SceneManager.sceneUnloaded -= Forget; SceneManager.sceneUnloaded += Forget; }
        static void Forget(Scene _) => Forget();
        /// <summary>Lets go of every coat made so far; guns that wear one keep it. For a page that has shown many.</summary>
        public static void Forget() { Made.Clear(); Placed.Clear(); }

        class Part { public Renderer On; public Material[] Plain, Painted; public Mesh Mesh; }
        readonly List<Part> _parts = new(); string _camo = "";

        /// <summary>Paints a gun the way its class has it: the camo travels in the fitted gun, see Gear.Fit.</summary>
        public static void Apply(GameObject root, WeaponDef gun) { Apply(root, gun && gun.parts != null ? gun.parts.camo : "", gun); if (gun) Tempering.Paint(root, gun.temper); }

        /// <summary>Paints a gun, or cleans it when the camo is empty or unknown. gun: the weapon it is a model of. Cheap to call again.</summary>
        public static void Apply(GameObject root, string camo, WeaponDef gun)
        {
            if (!root) return; var bare = string.IsNullOrEmpty(camo) || !gun || !Looks.ContainsKey(camo) || !Sheet; if (!root.TryGetComponent<GunPaint>(out var p)) { if (bare) return; p = root.AddComponent<GunPaint>(); }
            p.Wear(bare ? "" : camo, gun);
        }

        void Wear(string camo, WeaponDef gun)
        {
            GetComponentsInChildren(true, Found); foreach (var r in Found) if (!Known(r) && !HungOn(r.transform)) _parts.Add(new Part { On = r }); Found.Clear();
            foreach (var p in _parts)
            {
                if (!p.On) continue; var now = p.On.sharedMaterial; if (!now) continue; var painted = p.Painted != null && now == p.Painted[0];
                if (!painted && (p.Plain == null || now != p.Plain[0])) { p.Plain = p.On.sharedMaterials; p.Painted = null; }        // new here, or somebody dressed it since: the Forge
                if (camo == "") { if (painted) { p.On.sharedMaterials = p.Plain; if (p.Mesh) ((SkinnedMeshRenderer)p.On).sharedMesh = p.Mesh; } continue; }
                if (painted && camo == _camo) continue; if (p.Painted == null || camo != _camo) p.Painted = Coat(p, camo, gun); if (p.Painted != null) p.On.sharedMaterials = p.Painted;
            }
            _camo = camo;
        }

        bool Known(Renderer r) { foreach (var p in _parts) if (p.On == r) return true; return false; }
        /// <summary>Attachments stay black, see GearModels.</summary>
        bool HungOn(Transform t) { for (; t && t != transform; t = t.parent) if (t.name.StartsWith("Mount_", System.StringComparison.Ordinal)) return true; return false; }

        /// <summary>Null when nothing on this renderer takes paint.</summary>
        Material[] Coat(Part p, string camo, WeaponDef gun)
        {
            var any = false; var coat = (Material[])p.Plain.Clone(); var skinned = p.On as SkinnedMeshRenderer;
            for (var i = 0; i < coat.Length; i++) if (Takes(coat[i])) { coat[i] = Painted(coat[i], camo, gun, skinned); any = true; }
            if (!any) return null; if (skinned) { if (!p.Mesh) p.Mesh = skinned.sharedMesh; skinned.sharedMesh = Place(p.Mesh, skinned.transform); }
            return coat;
        }
        static bool Takes(Material m) { if (!m || m.shader.name != "Universal Render Pipeline/Lit" || m.renderQueue > 2500) return false; foreach (var b in Bare) if (m.name.IndexOf(b, System.StringComparison.OrdinalIgnoreCase) >= 0) return false; return true; }

        static Material Painted(Material plain, string camo, WeaponDef gun, bool stored)
        {
            var key = (plain, camo, stored); if (Made.TryGetValue(key, out var m) && m) return m; var look = Looks[camo]; m = new Material(Sheet) { name = plain.name + "_" + camo, enableInstancing = true };
            foreach (var t in Maps) if (plain.HasTexture(t) && plain.GetTexture(t) is { } map && map) m.SetTexture(t, map); foreach (var f in Strengths) if (plain.HasFloat(f)) m.SetFloat(f, plain.GetFloat(f)); m.SetTextureScale(Grain, plain.GetTextureScale(Grain));
            var worn = plain.name == "M_" + gun.id ? Resources.Load<Texture2D>("Camos/Wear/" + gun.id) : null; if (!worn) { if (!_new) { _new = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { name = "Unworn" }; _new.SetPixel(0, 0, new Color(0, 1, 0, 0.5f)); _new.Apply(); } worn = _new; }
            m.SetTexture(Camo, Resources.Load<Texture2D>("Camos/" + camo)); m.SetTexture(WearMap, worn); m.SetColor(Tint, look.Shade.gamma); m.SetVector(Numbers, look.Paint); m.SetVector(Wearing, look.Wear); m.SetFloat(Stored, stored ? 1 : 0); return Made[key] = m;
        }

        /// <summary>A moving gun's mesh, with the place and facing of every vertex on the resting gun written into it. Without that the pattern would swim over bolt and magazine.</summary>
        static Mesh Place(Mesh mesh, Transform at)
        {
            if (Placed.TryGetValue(mesh, out var m) && m) return m; if (!mesh.isReadable) { Debug.LogWarning("[HS] " + mesh.name + " cannot be read, its camo will swim (WeaponImport sets this)"); return mesh; }
            var top = at.GetComponentInParent<Animator>(true); var to = (top ? top.transform.worldToLocalMatrix : Matrix4x4.identity) * at.localToWorldMatrix; var v = new List<Vector3>(); m = Instantiate(mesh); m.name = mesh.name + "_painted";   // no hide flags: they would keep it in memory for good
            mesh.GetVertices(v); for (var i = 0; i < v.Count; i++) v[i] = to.MultiplyPoint3x4(v[i]); m.SetUVs(3, v); mesh.GetNormals(v); for (var i = 0; i < v.Count; i++) v[i] = to.MultiplyVector(v[i]).normalized; m.SetUVs(5, v); return Placed[mesh] = m;
        }
    }
}
