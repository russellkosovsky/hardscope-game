using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Guns, machines, props and surfaces filling the screen under a hard raking light: the worst case for smaller textures.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.CloseUps.Diet -- -hsOut dir      pictures now, after TextureDiet, and with world colour maps in the small BC1 format (tried, then put back)
    /// </summary>
    public static class CloseUps
    {
        static readonly string[] Colour = { "Assets/Game/Environment", "Assets/Game/Maps" };

        public static void Diet()
        {
            var dir = ScenarioRunner.Arg("-hsOut", ".swarm/closeups"); Shoot(dir + "/a_before"); TextureDiet.Apply(); Shoot(dir + "/b_diet");
            var world = AssetDatabase.FindAssets("t:Texture2D", Colour).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith("_BC.jpg")).ToList(); Format(world, TextureImporterFormat.DXT1); Shoot(dir + "/c_bc1"); Format(world, TextureImporterFormat.BC7);
        }
        /// <summary>
        /// Is Crunch worth it for a DMG? Every 24th prop and every 6th wall of the world, before and after, with bytes and import seconds in the log; then everything is put back.
        ///   python3 -I Tools/u.py method Hardscope.EditorTools.CloseUps.Crunch -- -hsOut dir
        /// </summary>
        public static void Crunch()
        {
            var dir = ScenarioRunner.Arg("-hsOut", ".swarm/crunch"); string[] Every(string filter, string part, int n) => AssetDatabase.FindAssets(filter, Colour).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains(part) && !p.Contains("/Dev/")).Distinct().OrderBy(p => p).Where((_, i) => i % n == 0).ToArray();
            var props = Every("t:Prefab", "/Props/", 24); var walls = Every("t:Material", "/Surfaces/", 6); var used = AssetDatabase.GetDependencies(props.Concat(walls).ToArray(), true).Where(p => p.EndsWith("_BC.jpg") || p.EndsWith("_N.png") || p.EndsWith("_MAS.png")).ToList();
            var size = System.Type.GetType("UnityEditor.TextureUtil,UnityEditor.CoreModule")?.GetMethod("GetStorageMemorySizeLong", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); long Bytes(string p) => size == null ? 0 : (long)size.Invoke(null, new object[] { AssetDatabase.LoadAssetAtPath<Texture2D>(p) });
            Shoot(dir + "/a_now", props, walls);
            foreach (var (end, f) in new[] { ("_BC.jpg", TextureImporterFormat.DXT1Crunched), ("_N.png", TextureImporterFormat.DXT5Crunched), ("_MAS.png", TextureImporterFormat.DXT5Crunched) })
            {
                var some = used.Where(p => p.EndsWith(end)).ToList(); var before = some.Sum(Bytes); var old = some.ToDictionary(p => p, p => File.ReadAllText(p + ".meta")); var watch = System.Diagnostics.Stopwatch.StartNew(); Format(some, f, 100); var t = watch.Elapsed.TotalSeconds;
                Debug.Log($"[HS] crunch {end}: {some.Count} textures, {before / 1024} KB now, {some.Sum(Bytes) / 1024} KB crunched, {t:0} s to import"); foreach (var o in old) Undo[o.Key] = o.Value;
            }
            Shoot(dir + "/b_crunch", props, walls); foreach (var o in Undo) File.WriteAllText(o.Key + ".meta", o.Value); AssetDatabase.Refresh();
        }
        static readonly Dictionary<string, string> Undo = new();

        static void Format(List<string> paths, TextureImporterFormat f, int quality = 50)
        {
            AssetDatabase.StartAssetEditing();
            try { foreach (var p in paths) { var t = (TextureImporter)AssetImporter.GetAtPath(p); var m = t.GetPlatformTextureSettings("Standalone"); if (!m.overridden) continue; m.format = f; m.compressionQuality = quality; t.SetPlatformTextureSettings(m); AssetDatabase.WriteImportSettingsIfDirty(p); AssetDatabase.ImportAsset(p); } }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        /// <summary>All prefabs and walls, or only the given ones. Full resolution, whatever the quality tier upscales from.</summary>
        public static void Shoot(string dir, string[] prefabs = null, string[] materials = null, bool jpg = false)
        {
            var urp = UniversalRenderPipeline.asset; var scale = urp ? urp.renderScale : 1f; if (urp) urp.renderScale = 1f; Directory.CreateDirectory(dir); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.34f, 0.37f, 0.42f); RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.22f); RenderSettings.ambientGroundColor = new Color(0.12f, 0.11f, 0.1f);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2.4f; sun.color = new Color(1, 0.94f, 0.86f); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = 0.02f; cam.fieldOfView = 55; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.21f, 0.22f); cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            void Take(string name) { for (var i = 0; i < 4; i++) Capture.Render(cam, 320, 180, false); var png = Capture.Render(cam, 1728, 1117, false); if (!jpg) { File.WriteAllBytes($"{dir}/{name}.png", png); return; } var t = new Texture2D(2, 2); t.LoadImage(png); File.WriteAllBytes($"{dir}/{name}.jpg", t.EncodeToJPG(95)); Object.DestroyImmediate(t); }
            var taken = 0; foreach (var path in prefabs ?? AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Weapons/Prefabs", "Assets/Game/Zombies/Resources/Zm", "Assets/Game/Maps", "Assets/Game/Environment" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                var n = Path.GetFileNameWithoutExtension(path); var gun = path.Contains("/Weapons/"); if (gun && !n.EndsWith("_w") || n.StartsWith("Chalk") || n.StartsWith("PowerUp")) continue;
                var g = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); foreach (var l in g.GetComponentsInChildren<Light>()) l.enabled = false; var rs = g.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) { Object.DestroyImmediate(g); continue; }
                foreach (var lod in g.GetComponentsInChildren<LODGroup>()) lod.ForceLOD(0); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                // From the side that shows most, as near as a player's eye gets: 35 cm for a gun, 90 cm for anything standing in the world.
                var side = b.size.x > b.size.z ? Vector3.back : Vector3.right; var near = gun ? 0.35f : 0.9f; var at = b.center + side * (Vector3.Scale(b.extents, new Vector3(Mathf.Abs(side.x), 0, Mathf.Abs(side.z))).magnitude + near); at.y = Mathf.Max(b.center.y, Mathf.Min(1.6f, b.max.y - 0.2f));
                cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-side)); sun.transform.rotation = Quaternion.LookRotation(Quaternion.AngleAxis(68, Vector3.up) * -side + Vector3.down * 0.45f); Take((gun ? "gun_" : "obj_") + n); Object.DestroyImmediate(g); if (++taken % 20 == 0) EditorUtility.UnloadUnusedAssetsImmediate(); /* else the pictures of every prop stay in memory: 50 GB, and the guard comes */
            }
            // Tiling surfaces: a wall seen from 80 cm.
            var wall = GameObject.CreatePrimitive(PrimitiveType.Quad); cam.transform.SetPositionAndRotation(new Vector3(0, 0, -0.8f), Quaternion.identity); sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.9f, -0.35f, 0.4f)); wall.transform.localScale = new Vector3(2, 2, 1); wall.GetComponent<MeshFilter>().sharedMesh = Wall();
            foreach (var path in materials ?? AssetDatabase.FindAssets("t:Material", new[] { "Assets/Game/Maps", "Assets/Game/Environment" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("/Surfaces/")).Distinct()) { wall.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(path); Take("wall_" + path.Split('/')[3] + "_" + Path.GetFileNameWithoutExtension(path)); }
            if (urp) urp.renderScale = scale;
        }
        /// <summary>Two metres square with UVs in metres, as the map kit makes them.</summary>
        static Mesh Wall()
        {
            var m = new Mesh { vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, new Vector2(2, 0), new Vector2(0, 2), new Vector2(2, 2) }, triangles = new[] { 0, 2, 1, 2, 3, 1 } };
            m.RecalculateNormals(); m.RecalculateTangents(); return m;
        }
    }
}
