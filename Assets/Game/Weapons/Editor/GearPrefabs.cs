using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Attachments: prefabs in Resources/Gear from what Tools/weapons/gear.py and mags.py made. Safe to run again.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.GearPrefabs.Build
    /// The origin is the mount (GearMounts). A name without a gun is for every gun that has no model of its own.
    /// </summary>
    public static class GearPrefabs
    {
        const string Models = WeaponImport.Models + "/gear", Out = "Assets/Game/Weapons/Resources/Gear";
        [Serializable] class Model { public string name = "", sheet = ""; public RigData.Vec glass = new(); public float width, height, end; }
        [Serializable] class List { public Model[] models = Array.Empty<Model>(); }
        /// <summary>The same mesh under another gun's name: moved forward, or larger.</summary>
        static readonly (string name, string mesh, float forward, Vector3 size)[] Also = { ("brake_ak", "brake", .024f, Vector3.one), ("suppressor_longbow", "suppressor_sniper", 0, Vector3.one), ("suppressor_warden", "suppressor_sniper", 0, Vector3.one), ("suppressor_reaper", "suppressor_sniper", .1055f, new Vector3(1.28f, 1.28f, 1.05f)) };

        [MenuItem("Hardscope/Weapons/Build Attachments")]
        public static void Build()
        {
            WeaponImport.Apply(new[] { "gear" }); Directory.CreateDirectory(Out); var all = JsonUtility.FromJson<List>(File.ReadAllText("Tools/weapons/rigs/gear.json")).models;
            foreach (var m in all.Where(m => m.name != "suppressor_sniper")) Part(m, m.name, 0, Vector3.one);
            foreach (var (name, mesh, forward, size) in Also) Part(all.First(m => m.name == mesh), name, forward, size);
            var mags = Meshes("mags"); foreach (var (gun, row) in GearMounts.Table) Magazine(gun, row, mags);
            AssetDatabase.SaveAssets(); Debug.Log($"[HS] {Directory.GetFiles(Out, "*.prefab").Length} attachment models");
        }

        static Dictionary<string, Mesh> Meshes(string sheet) => AssetDatabase.LoadAllAssetsAtPath($"{Models}/SM_{sheet}.fbx").OfType<Mesh>().ToDictionary(m => m.name);
        static MeshRenderer Show(Transform on, Mesh mesh, Material m) { var g = new GameObject(mesh.name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.lightProbeUsage = LightProbeUsage.BlendProbes; return r; }
        static void Save(GameObject g) { PrefabUtility.SaveAsPrefabAsset(g, $"{Out}/{g.name}.prefab"); UnityEngine.Object.DestroyImmediate(g); }

        static void Part(Model m, string name, float forward, Vector3 size)
        {
            var root = new GameObject(name).transform; var at = new GameObject("Model").transform; at.SetParent(root, false); at.localPosition = Vector3.forward * forward; at.localScale = size;
            // The grain of the metal is as fine as on the guns, whose sheets cover about four times the length.
            var skin = WeaponPrefabs.Skin("gear", m.sheet); skin.SetTextureScale("_DetailAlbedoMap", Vector2.one * 3.5f); foreach (var mesh in Meshes(m.sheet).Values.Where(x => x.name.StartsWith(m.name + "_LOD")).OrderBy(x => x.name)) Show(at, mesh, skin);
            if (m.end > 0) { var end = new GameObject("Muzzle").transform; end.SetParent(root, false); end.localPosition = Vector3.forward * (forward + m.end * size.z); }
            if (m.width > 0)
            {
                bool square = m.sheet == "holo", deep = m.sheet == "3x"; var eye = new GameObject("Sight").transform; eye.SetParent(root, false); eye.localPosition = m.glass.V; var glass = Show(root, square ? Pane() : WeaponPrefabs.Disc(), null); glass.name = "Glass"; glass.shadowCastingMode = ShadowCastingMode.Off;
                glass.sharedMaterials = new[] { WeaponPrefabs.Glass(m.sheet switch { "holo" => "holo", "3x" => "prism", _ => "reddot" }), WeaponPrefabs.Window(false, square, deep), WeaponPrefabs.Window(true, square, deep) }; glass.transform.localPosition = m.glass.V; glass.transform.localScale = new Vector3(m.width, m.height, 1);
            }
            Save(root.gameObject);
        }

        /// <summary>The longer magazine lies in the gun's own space, like the gun itself; the mount is on the old floor plate.</summary>
        static void Magazine(string gun, GearMounts.Row row, Dictionary<string, Mesh> meshes)
        {
            var root = new GameObject("extended_" + gun).transform; var back = Quaternion.Inverse(Quaternion.Euler(row.Pitch, 0, 0)); var skin = AssetDatabase.LoadAssetAtPath<Material>($"{WeaponImport.Models}/{gun}/M_{gun}.mat");
            for (var i = 0; i < 2; i++) Show(root, meshes[$"{gun}_LOD{i}"], skin).transform.SetLocalPositionAndRotation(back * -row.Magazine, back); Save(root.gameObject);
        }

        /// <summary>A square pane, half size 1, +Z along the sight. The shader rounds its corners.</summary>
        static Mesh Pane()
        {
            const string path = WeaponImport.Models + "/Shared/SM_LensPane.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m) return m;
            m = new Mesh { name = "SM_LensPane", vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; m.RecalculateNormals(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, path); return m;
        }
    }
}
