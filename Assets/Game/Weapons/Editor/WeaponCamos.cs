using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Camos: import settings for what camos.py and wear.py drew, and proof pictures of painted guns in the light of a map.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.WeaponCamos.Build
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.WeaponCamos.Sheets -- -hsOut .swarm/camo/x [-hsBuild 1] [-maps MP_Drydock,MP_Outpost] [-parts wall,all,close,hands] [-ids ak,p9] [-camos gold,rust] [-one digital] [-near ak] [-held ak:gold,p9:rust]
    /// wall = guns against camos, all = every gun in one camo, close = one gun large in every camo, hands = first person from the hip and aimed.
    /// </summary>
    public static class WeaponCamos
    {
        const string Folder = "Assets/Game/Weapons/Resources/Camos"; static readonly string[] Five = { "carbine", "ak", "longbow", "spx", "p9" };

        [MenuItem("Hardscope/Weapons/Build Camos")]
        public static void Build()
        {
            AssetDatabase.Refresh(); foreach (var f in Directory.GetFiles(Folder, "*.png", SearchOption.AllDirectories)) Import(f.Replace('\\', '/'));
            var path = Folder + "/Paint.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Hardscope/WeaponCamo")); AssetDatabase.CreateAsset(m, path); } m.shader = Shader.Find("Hardscope/WeaponCamo"); m.enableInstancing = true; EditorUtility.SetDirty(m);
            foreach (var id in WeaponTuning.Ids) if (AssetImporter.GetAtPath($"{WeaponImport.Models}/{id}/SK_{id}_vm.fbx") is ModelImporter { isReadable: false } i) { i.isReadable = true; i.SaveAndReimport(); }
            AssetDatabase.SaveAssets(); Debug.Log("[HS] camos: " + string.Join(" ", GunPaint.Camos));
        }

        static void Import(string path)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path); t.textureType = TextureImporterType.Default; t.sRGBTexture = !path.Contains("/Wear/"); t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.streamingMipmaps = false; t.anisoLevel = 8; t.maxTextureSize = 1024; t.wrapMode = TextureWrapMode.Repeat;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.BC7, compressionQuality = 50 }); t.SaveAndReimport();
        }

        // ---- pictures

        public static void Sheets()
        {
            if (ScenarioRunner.Arg("-hsBuild") != null) Build(); var dir = ScenarioRunner.Arg("-hsOut", ".swarm/camo"); Directory.CreateDirectory(dir); var ids = ScenarioRunner.Arg("-ids")?.Split(',') ?? Five; var camos = ScenarioRunner.Arg("-camos")?.Split(',') ?? GunPaint.Camos.ToArray(); var parts = ScenarioRunner.Arg("-parts", "wall,all,close,hands").Split(','); var one = ScenarioRunner.Arg("-one", "digital");
            foreach (var map in ScenarioRunner.Arg("-maps", "MP_Drydock,MP_Outpost").Split(','))
            {
                var (cam, gun) = WeaponSheets.Stage(AssetDatabase.FindAssets(map + " t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(p => p.EndsWith("/" + map + ".unity"))); Spot(cam.transform); var name = map.Replace("MP_", "").Replace("Dev_", "").ToLowerInvariant();
                if (parts.Contains("cost")) Cost(cam, gun);
                if (parts.Contains("wall")) Wall(cam, $"{dir}/wall_{name}.jpg", camos.SelectMany(c => ids.Select(i => (i, c))).ToList(), ids.Length, 2400);
                if (parts.Contains("all")) Wall(cam, $"{dir}/all_{name}.jpg", WeaponTuning.Ids.Where(i => i != "knife").Select(i => (i, one)).ToList(), 4, 2000);
                if (parts.Contains("close")) foreach (var id in ScenarioRunner.Arg("-near")?.Split(',') ?? ids.Take(2)) Wall(cam, $"{dir}/close_{id}_{name}.jpg", camos.Select(c => (id, c)).ToList(), Mathf.Min(3, camos.Length), 2400);
                if (parts.Contains("hands"))
                {
                    var tiles = new List<(string, Texture2D)>();
                    foreach (var pair in ScenarioRunner.Arg("-held", "carbine:woodland,longbow:digital,ak:gold,spx:rust,p9:carbon").Split(',').Select(p => p.Split(':')))
                    {
                        var (id, camo) = (pair[0], pair[1]);
                        var rig = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.VmPath(id)), gun.transform)).GetComponent<ViewmodelRig>(); foreach (var s in rig.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
                        GunPaint.Apply(rig.gameObject, camo, WeaponCatalog.Get(id)); foreach (var shot in ScenarioRunner.Arg("-shots", "hip;ads").Split(';')) if (WeaponSheets.Take(rig, WeaponTuning.Of(id).def, shot, 1200, 675, false) is { } t) tiles.Add(($"{id} {camo} {shot}", t)); Object.DestroyImmediate(rig.gameObject);
                    }
                    WeaponSheets.Save(tiles, 2, $"{dir}/hands_{name}.png");
                }
            }
        }

        /// <summary>What the paint costs: the same first-person picture with and without it, turn and turn about, four times the owner's pixels so that the shader shows and not the noise.</summary>
        static void Cost(Camera cam, Camera gun)
        {
            const int w = 3456, h = 2234; var level = QualitySettings.GetQualityLevel(); QualitySettings.SetQualityLevel(2, true); var rt = Capture.Target(w, h); cam.targetTexture = rt; var px = new Texture2D(1, 1); void Sync() { RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); px.Apply(); RenderTexture.active = null; }
            foreach (var id in new[] { "ak", "longbow" })
            {
                var rig = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.VmPath(id)), gun.transform)).GetComponent<ViewmodelRig>(); rig.TryGet(VmAction.Idle, out var idle); idle.clip.SampleAnimation(rig.animator.gameObject, 0); var looks = new[] { "", "woodland", "gold" }; var times = looks.Select(_ => new List<double>()).ToArray();
                for (var round = 0; round < 24; round++) for (var k = 0; k < looks.Length; k++)
                {
                    GunPaint.Apply(rig.gameObject, looks[k], WeaponCatalog.Get(id)); for (var i = 0; i < 4; i++) cam.Render(); Sync(); var t = System.Diagnostics.Stopwatch.StartNew(); for (var i = 0; i < 12; i++) cam.Render(); Sync(); times[k].Add(t.Elapsed.TotalMilliseconds / 12);
                }
                double Low(List<double> l) => l.OrderBy(x => x).Take(8).Average(); Debug.Log($"[HS] cost {id} at {w}x{h}, High: plain {Low(times[0]):0.000} ms, " + string.Join(", ", looks.Skip(1).Select((l, i) => $"{l} {Low(times[i + 1]) - Low(times[0]):+0.000;-0.000} ms"))); Object.DestroyImmediate(rig.gameObject);
            }
            cam.targetTexture = null; rt.Release(); QualitySettings.SetQualityLevel(level, true);
        }

        /// <summary>A place on the map in full sun with a long view, the sun behind the camera.</summary>
        static void Spot(Transform cam)
        {
            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional).OrderByDescending(l => l.intensity).FirstOrDefault(); if (!sun) return; Physics.SyncTransforms(); const QueryTriggerInteraction no = QueryTriggerInteraction.Ignore; var best = float.MinValue; var flat = Vector3.ProjectOnPlane(sun.transform.forward, Vector3.up).normalized;
            foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsSortMode.None)) for (var i = 0; i < 16; i++)
            {
                var eye = m.transform.position + Vector3.up * 1.6f; var ahead = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward; var at = eye + ahead * 3; if (!Physics.Raycast(eye, Vector3.down, 2.4f, Layers.SightMask, no) || Physics.CheckSphere(eye, 0.3f, Layers.SightMask, no) || Physics.CheckSphere(at, 0.9f, Layers.SightMask, no) || new[] { -0.8f, 0f, 0.9f }.Any(y => Physics.Raycast(at + Vector3.up * y, -sun.transform.forward, 200, Layers.SightMask, no))) continue;
                var score = (Physics.SphereCast(eye, 0.4f, ahead, out var h, 45, Layers.SightMask, no) ? h.distance : 45) - 25 * Mathf.Abs(Vector3.Dot(ahead, flat) - 0.55f); if (score > best) { best = score; cam.SetPositionAndRotation(eye, Quaternion.LookRotation(ahead)); }
            }
            Debug.Log($"[HS] spot {cam.position:F1} yaw {cam.eulerAngles.y:0}, score {best:0}, sun {sun.transform.eulerAngles:F0} x {sun.intensity:0.0}");
        }

        static void Wall(Camera cam, string path, List<(string id, string camo)> guns, int cols, int width)
        {
            var made = new List<GameObject>(); var rows = (guns.Count + cols - 1) / cols; const float cell = 1.06f, high = 0.36f; var w = cols * cell; var h = rows * high; var away = 3f; var fov = 2 * Mathf.Atan(h / 2 / away) * Mathf.Rad2Deg; var old = cam.fieldOfView; cam.fieldOfView = fov;
            for (var i = 0; i < guns.Count; i++)
            {
                var g = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.WorldPath(guns[i].id))); made.Add(g); if (g.TryGetComponent<LODGroup>(out var l)) l.ForceLOD(0); g.transform.rotation = cam.transform.rotation * Quaternion.Euler(0, -90, 14); g.transform.position = Vector3.zero;
                var b = g.GetComponent<WorldWeapon>().renderers[0].bounds; var small = Mathf.Min(1.7f, 0.96f / b.size.magnitude); g.transform.localScale = Vector3.one * small; b = g.GetComponent<WorldWeapon>().renderers[0].bounds; g.transform.position = cam.transform.TransformPoint(new Vector3((i % cols - (cols - 1) / 2f) * cell, ((rows - 1) / 2f - i / cols) * high, away)) - b.center; GunPaint.Apply(g, guns[i].camo, WeaponCatalog.Get(guns[i].id));
            }
            var height = Mathf.RoundToInt(width * h / w); for (var i = 0; i < 4; i++) Capture.Render(cam, 320, 180, false); var t = new Texture2D(2, 2); t.LoadImage(Capture.Render(cam, width, height, false)); File.WriteAllBytes(path, t.EncodeToJPG(90)); Debug.Log("[HS] sheet " + path); foreach (var g in made) Object.DestroyImmediate(g); cam.fieldOfView = old;
        }
    }
}
