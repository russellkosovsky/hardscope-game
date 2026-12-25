using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// What every material of the maps is made of, for the eye half a metre away (see HsGrain.hlsl). A new material: add its name to the table. Every build of props and every bake of a map then gives it its grain; at once, or after a change to the table or to a prop's UVs:
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.CloseGrain.Apply
    /// Names without M_, * stands for anything, the first line that fits counts. Materials on URP/Lit move to WorldLit, which looks the same and reads one texture less; glass, cut-outs and those with a fine paint texture of their own stay as they are.
    /// </summary>
    public static class CloseGrain
    {
        const string Map = "Assets/Game/Rendering/Textures/T_Grain.png"; static readonly string[] Roots = { "Assets/Game/Maps", "Assets/Game/Environment/Props", "Assets/Game/Trackpad/Range" };
        const int Metal = 1, Stone = 2, WoodU = 3, Cloth = 4, WoodV = 5; static readonly float[] Metres = { 0, 0.30f, 0.32f, 0.32f, 0.30f, 0.32f }; // size of one tile
        static readonly (string names, int kind, float strength)[] Table =
        {
            ("DesertHills RangeHill BackCrane", 0, 0),
            ("Paint_*", Stone, 0.7f), ("Tile_*", Metal, 0.4f), // Blackridge: painted plaster, glazed tiles
            ("PlanksGrey PlanksOld Planks Bark WoodCrateLong CrateWood1 CrateWood2", WoodV, 1), ("Floor", WoodU, 0.75f), ("Floor_Upper Floor_Ward DarkWood DeckPly Plywood Pallet PalletStack CrateMunition", WoodU, 1), // the way the fibres run in the texture itself
            ("Bags_* PalletSacks_* CementBag BagWhite TentTan CoveredCar", Cloth, 1), ("PalletCartons_* PalletCartonsLow_* CardboardBox BoxCardboard", Cloth, 0.4f),
            ("PlasticTub PalletTubs_* PlasticChair Jerrycan* WetFloorSign", Metal, 0.6f), ("Tyre*", Stone, 0.5f),
            ("Container* Paint* Galvanised ChequerPlate Cladding* Hull* Roof ShutterSteel MetalGreen MetalRusty PlateRusty CorrugatedIron GreenSteel RustPaint Tread SteelBare Steel Iron Hazard Lead HospitalDoor", Metal, 1),
            ("CaseMissile CrateMilitary* CrateShells CrateAmmo* MetalCrateOld DeskMetal LpgTank PropaneTank GasBottle Barrel* PalletDrums_* Generator_* ToolChest StorageCart UtilityBox* PowerBox FoldingChairs_*", Metal, 1),
            ("Joinery Skirting", Stone, 0.5f), ("Concrete* Ground* Wall* OfficePlaster Block* CastWall Slab* Soffit Brick* BoilerWall Floor_* Slate Soil Stone Yard Hill Chips MudPlaster DesertGround RangeGround MossRocks RoadBarrier* Tar", Stone, 1),
        };

        static (int kind, float strength) Of(string name) { foreach (var (names, kind, strength) in Table) if (names.Split(' ').Any(n => Regex.IsMatch(name, "^" + n.Replace("*", ".*") + "$"))) return (kind, strength); return (0, 0); }

        [MenuItem("Hardscope/Build/Close-up Grain")]
        public static void Apply() => Apply(true);
        /// <summary>all = work everything out again; otherwise only materials that have no grain yet or lost something in a rebuild.</summary>
        public static void Apply(bool all)
        {
            var map = AssetDatabase.LoadAssetAtPath<Texture2DArray>(Map); if (!map) throw new Exception(Map + " is not a texture array"); var world = Shader.Find("Hardscope/WorldLit"); var tally = new Dictionary<string, int>(); int moved = 0, changed = 0; Dictionary<Material, float> metres = null; var none = new List<string>();
            foreach (var path in AssetDatabase.FindAssets("t:Material", Roots).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".mat") && !p.Contains("/Surfaces/") && !p.Contains("/Decals/") && !p.Contains("/Dev/")).Distinct())
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path); var (kind, strength) = Of(m.name.StartsWith("M_") ? m.name.Substring(2) : m.name); var lit = m.shader.name == "Universal Render Pipeline/Lit"; if (!lit && !m.HasProperty("_GrainMap")) continue;
                if (kind == 0) { if (!lit && m.GetFloat("_Grain") != 0) { m.SetFloat("_Grain", 0); Save(m); } if (!lit) none.Add(m.name); continue; }
                if (!lit && m.shader == world && path.Contains("/Props/") && m.GetTexture("_MetallicGlossMap") && m.GetFloat("_Metallic") == 0) { m.SetFloat("_Metallic", 1); Save(m); } // PropBuilder writes what URP/Lit wants there
                if (!all && !lit && m.GetTexture("_GrainMap") && m.GetFloat("_Grain") == kind && Mathf.Approximately(m.GetFloat("_GrainStrength"), strength)) continue;
                var before = EditorJsonUtility.ToJson(m); if (lit) { if (!Plain(m)) continue; Move(m, world); moved++; }
                metres ??= Sizes(); var planar = m.shader == world ? m.GetFloat("_Mapping") > 0 : !m.shader.name.EndsWith("Canvas"); var tile = 1 / Metres[kind]; // Blackridge's walls and the desert are laid on in the world, everything else by the UVs
                m.SetFloat("_Grain", kind); m.SetFloat("_GrainStrength", strength); m.SetTexture("_GrainMap", map); m.SetFloat("_GrainTile", planar ? -tile : Mathf.Round(tile * (metres.TryGetValue(m, out var u) ? u : 1) * 10) / 10);
                if (EditorJsonUtility.ToJson(m) != before) { Save(m); changed++; } var key = $"{kind}"; tally[key] = tally.TryGetValue(key, out var c) ? c + 1 : 1;
            }
            if (all || changed > 0) Debug.Log($"[HS] close-up grain: {string.Join(", ", tally.OrderBy(t => t.Key).Select(t => $"{t.Value} of kind {t.Key}"))}; {changed} changed, {moved} moved from Lit to WorldLit; map materials without a line in the table: {(none.Count == 0 ? "none" : string.Join(" ", none))}");
        }
        static void Save(Material m) { EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); }

        /// <summary>Only what WorldLit can show: solid, no cut-out, no fine colour texture of its own.</summary>
        static bool Plain(Material m) => m.renderQueue <= 2000 && !m.IsKeywordEnabled("_ALPHATEST_ON") && !m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") && !m.IsKeywordEnabled("_PARALLAXMAP") && !m.IsKeywordEnabled("_SPECULAR_SETUP") && !m.GetTexture("_DetailAlbedoMap");
        static void Move(Material m, Shader world)
        {
            bool mas = m.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), bump = m.IsKeywordEnabled("_NORMALMAP"), ao = m.IsKeywordEnabled("_OCCLUSIONMAP"), glow = m.IsKeywordEnabled("_EMISSION"), fine = m.GetTexture("_DetailNormalMap") && m.shaderKeywords.Any(k => k.StartsWith("_DETAIL")); var flags = m.globalIlluminationFlags; var fineTile = m.GetTextureScale("_DetailAlbedoMap").x;
            m.shader = world; m.shaderKeywords = glow ? new[] { "_MAPPING_UV", "_EMISSION" } : new[] { "_MAPPING_UV" }; m.SetFloat("_Mapping", 0); m.SetFloat("_Macro", 0); m.SetFloat("_Emission", glow ? 1 : 0); m.globalIlluminationFlags = flags; m.renderQueue = -1;
            if (mas) m.SetFloat("_Metallic", 1); else m.SetTexture("_MetallicGlossMap", null); if (!bump) m.SetTexture("_BumpMap", null); if (!ao) m.SetFloat("_OcclusionStrength", 0); m.SetFloat("_DetailTile", fine ? fineTile : 0); if (!fine) m.SetTexture("_DetailNormalMap", null);
        }

        /// <summary>How many metres one unit of the UVs covers on each prop: half of its surface has more, half less. The map kit's own walls have UVs in metres.</summary>
        static Dictionary<Material, float> Sizes()
        {
            var all = new Dictionary<Material, List<(float area, float metres)>>();
            foreach (var p in AssetDatabase.FindAssets("t:Prefab", Roots).Select(AssetDatabase.GUIDToAssetPath).Distinct()) foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<MeshRenderer>(true)) if (r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && !Regex.IsMatch(r.name, "LOD[1-9]")) Sizes(r, f.sharedMesh, all);
            return all.Where(x => x.Value.Count > 0).ToDictionary(x => x.Key, x => Middle(x.Value));
        }
        public static void Sizes(MeshRenderer r, Mesh mesh, Dictionary<Material, List<(float, float)>> into)
        {
            var uv = mesh.uv; if (uv.Length == 0) return; var v = mesh.vertices; var x = r.transform.localToWorldMatrix; var mats = r.sharedMaterials;
            for (var s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            {
                if (!mats[s]) continue; var t = mesh.GetTriangles(s); if (!into.TryGetValue(mats[s], out var list)) into[mats[s]] = list = new List<(float, float)>(); var step = Mathf.Max(1, t.Length / 3 / 150) * 3;
                for (var i = 0; i + 2 < t.Length; i += step) { Vector3 a = x.MultiplyVector(v[t[i + 1]] - v[t[i]]), b = x.MultiplyVector(v[t[i + 2]] - v[t[i]]); Vector2 c = uv[t[i + 1]] - uv[t[i]], d = uv[t[i + 2]] - uv[t[i]]; float area = Vector3.Cross(a, b).magnitude, flat = Mathf.Abs(c.x * d.y - c.y * d.x); if (area > 1e-7f && flat > 1e-10f) list.Add((area, Mathf.Sqrt(area / flat))); }
            }
        }
        public static float Middle(List<(float area, float metres)> l) { var half = l.Sum(x => x.area) / 2; foreach (var x in l.OrderBy(x => x.metres)) if ((half -= x.area) <= 0) return x.metres; return 0; }
    }
}
