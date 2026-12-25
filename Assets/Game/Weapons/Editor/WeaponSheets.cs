using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Proof pictures through a camera at the prefab origin (vertical FOV 54, 16:9), drawn the way the game draws them: world camera plus stacked gun camera.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.WeaponSheets.Run -- -ids carbine -hsOut .swarm/sheets [-shots "hip;ads;Fire@0.03;Reload@0.5"] [-size 960x540] [-forge 1]
    /// A shot is hip, ads, sprint, kick (peak recoil), or Clip@seconds (add +ads to look through the sights during it).
    /// </summary>
    public static class WeaponSheets
    {
        const string Default = "hip;ads;Fire@0.02;Fire@0.02+ads;Reload@25%;Reload@50%;Reload@75%;ReloadEmpty@80%;Draw@40%;Melee@25%;sprint;Rechamber@40%";
        static Camera _world, _gun;

        /// <summary>A scene with the game's two cameras in it.</summary>
        internal static (Camera world, Camera gun) Stage(string scene = "Assets/Game/Rendering/Dev/Dev_Range.unity")
        {
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            _world = new GameObject("World").AddComponent<Camera>(); _world.transform.position = new Vector3(0, 1.7f, -6); _world.fieldOfView = 51; _world.nearClipPlane = 0.05f; _world.cullingMask = ~(1 << 5 | 1 << Layers.Viewmodel); var a = _world.GetUniversalAdditionalCameraData(); a.renderPostProcessing = true;
            _gun = new GameObject("Gun").AddComponent<Camera>(); _gun.transform.SetParent(_world.transform, false); _gun.fieldOfView = 54; _gun.nearClipPlane = 0.01f; _gun.farClipPlane = 4; _gun.cullingMask = 1 << Layers.Viewmodel; var b = _gun.GetUniversalAdditionalCameraData(); b.renderType = CameraRenderType.Overlay; b.SetRenderer(1); b.renderPostProcessing = true; b.renderShadows = true;
            a.cameraStack.Add(_gun); return (_world, _gun);
        }

        public static void Run()
        {
            var ids = (ScenarioRunner.Arg("-ids") ?? string.Join(",", WeaponTuning.Ids)).Split(','); var dir = ScenarioRunner.Arg("-hsOut", ".swarm/sheets"); var size = ScenarioRunner.Arg("-size", "960x540").Split('x').Select(int.Parse).ToArray(); var forge = ScenarioRunner.Arg("-forge") != null;
            Directory.CreateDirectory(dir); Stage();
            foreach (var id in ids)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.VmPath(WeaponTuning.Grenades.Contains(id) ? "throw" : id)); if (!prefab) { Debug.Log("[HS] no viewmodel for " + id); continue; }
                var rig = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, _gun.transform)).GetComponent<ViewmodelRig>(); if (forge) rig.SetUpgraded(true); GearModels.Dress(rig, GearMounts.Fitted(id));
                if (WeaponTuning.Grenades.Contains(id)) { var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.GrenadePath(id)), rig.weaponRoot); foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Viewmodel; }
                foreach (var s in rig.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
                var tiles = new List<(string, Texture2D)>();
                foreach (var shot in ScenarioRunner.Arg("-shots", Default).Split(';')) { var t = Take(rig, WeaponTuning.Of(id).def, shot.Trim(), size[0], size[1]); if (t) tiles.Add((shot.Trim(), t)); }
                Save(tiles, 3, $"{dir}/{id}{(forge ? "_forge" : "")}.png"); UnityEngine.Object.DestroyImmediate(rig.gameObject);
            }
        }

        /// <summary>Every world model on one board, from both sides, plus its low LODs. -hsOut as above.</summary>
        public static void Lineup()
        {
            var dir = ScenarioRunner.Arg("-hsOut", ".swarm/sheets"); Directory.CreateDirectory(dir); Stage(); _world.transform.SetPositionAndRotation(new Vector3(4, 3.3f, -20), Quaternion.Euler(12, 0, 0)); _world.fieldOfView = 36; var ids = WeaponTuning.Ids.Concat(WeaponTuning.Grenades).ToArray(); var forge = ScenarioRunner.Arg("-forge") != null;
            foreach (var (name, lod, flip) in new[] { ("left", 0, false), ("right", 0, true), ("lod1", 1, true), ("lod2", 2, true) })
            {
                var made = new List<GameObject>();
                for (var i = 0; i < ids.Length; i++)
                {
                    var grenade = WeaponTuning.Grenades.Contains(ids[i]); var g = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(grenade ? WeaponPrefabs.GrenadePath(ids[i]) : WeaponPrefabs.WorldPath(ids[i]))); made.Add(g); if (g.TryGetComponent<WorldWeapon>(out var dressed)) GearModels.Dress(dressed, GearMounts.Fitted(ids[i]));
                    g.transform.SetPositionAndRotation(_world.transform.TransformPoint(new Vector3(-1.9f + i % 4 * 1.25f, 0.85f - i / 4 * 0.42f, 4)), Quaternion.Euler(0, flip ? 90 : -90, 0)); if (grenade) g.transform.localScale = Vector3.one * 2; var l = g.GetComponent<LODGroup>(); if (l) l.ForceLOD(lod); if (forge && !grenade) g.GetComponent<WorldWeapon>().SetUpgraded(true);
                }
                for (var i = 0; i < 4; i++) Capture.Render(_world, 320, 180, false);
                File.WriteAllBytes($"{dir}/lineup_{name}.png", Capture.Render(_world, 1920, 1080, false)); Debug.Log($"[HS] sheet {dir}/lineup_{name}.png"); foreach (var g in made) UnityEngine.Object.DestroyImmediate(g);
            }
        }

        /// <summary>Every attachment close up, from behind and from the front, in the order of their names; -parts holo,3x for some. With -gear also the guns that carry them, as in Lineup. -hsOut as above.</summary>
        public static void Parts()
        {
            var dir = ScenarioRunner.Arg("-hsOut", ".swarm/sheets"); Directory.CreateDirectory(dir); Stage(); _world.fieldOfView = 24; _world.cullingMask = 1 << Layers.Viewmodel; _world.clearFlags = CameraClearFlags.SolidColor; _world.backgroundColor = new Color(.42f, .42f, .41f); _world.GetUniversalAdditionalCameraData().cameraStack.Clear();
            Texture2D Alone(GameObject g, Quaternion turn, float away, int w, int h)
            {
                foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.gameObject.layer = Layers.Viewmodel; if (r.name.EndsWith("_LOD1") || r.name.EndsWith("_LOD2")) r.gameObject.SetActive(false); }
                if (g.TryGetComponent<LODGroup>(out var l)) l.ForceLOD(0); g.transform.rotation = turn; var all = g.GetComponentsInChildren<Renderer>(); var b = all[0].bounds; foreach (var r in all) b.Encapsulate(r.bounds); g.transform.position += _world.transform.TransformPoint(0, 0, b.extents.magnitude * away) - b.center;
                for (var i = 0; i < 3; i++) Capture.Render(_world, 320, 180, false); var t = new Texture2D(2, 2); t.LoadImage(Capture.Render(_world, w, h, false)); UnityEngine.Object.DestroyImmediate(g); return t;
            }
            var tiles = new List<(string, Texture2D)>(); var some = ScenarioRunner.Arg("-parts")?.Split(',');
            foreach (var path in Directory.GetFiles("Assets/Game/Weapons/Resources/Gear", "*.prefab").OrderBy(p => Path.GetFileNameWithoutExtension(p), StringComparer.Ordinal))
            {
                var name = Path.GetFileNameWithoutExtension(path); if (some != null && !some.Contains(name)) continue;
                foreach (var yaw in new[] { 38f, 222f }) tiles.Add((name, Alone(UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)), Quaternion.Euler(-20, 0, 0) * Quaternion.Euler(0, yaw, 0), 3.9f, 480, 360)));
            }
            Save(tiles, 6, $"{dir}/parts.png"); if (ScenarioRunner.Arg("-gear") == null) return; tiles.Clear();
            foreach (var id in GearMounts.Table.Keys) { var w = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.WorldPath(id))).GetComponent<WorldWeapon>(); GearModels.Dress(w, GearMounts.Fitted(id)); tiles.Add((id, Alone(w.gameObject, Quaternion.Euler(-9, 0, 0) * Quaternion.Euler(0, 68, 0), 3.1f, 800, 400))); }
            Save(tiles, 3, $"{dir}/guns.png");
        }

        internal static Texture2D Take(ViewmodelRig rig, WeaponDef def, string shot, int w, int h, bool cross = true)
        {
            var ads = shot.EndsWith("ads"); var name = shot.Replace("+ads", ""); var model = rig.animator.gameObject; if (!rig.TryGet(VmAction.Idle, out var idle)) return null; idle.clip.SampleAnimation(model, 0);
            var pose = ads ? (rig.adsPosition, rig.adsEuler) : (rig.hipPosition, rig.hipEuler); rig.transform.SetLocalPositionAndRotation(pose.Item1, Quaternion.Euler(pose.Item2));
            if (name == "sprint") { var q = Quaternion.Euler(rig.sprintEuler); var hand = new Vector3(0.09f, -0.13f, 0.26f); rig.transform.SetLocalPositionAndRotation(hand + q * (rig.hipPosition + rig.sprintPosition - hand), q * Quaternion.Euler(rig.hipEuler)); }   // as the player module does it
            if (name == "kick")   // the worst moment of a shot, as the player module reaches it: clip, shift and turn together. Aiming, it keeps 82 % of the clip's own motion out of the sights.
            {
                Matrix4x4 Sight() => rig.transform.worldToLocalMatrix * Matrix4x4.TRS(rig.sight.position, rig.sight.rotation, Vector3.one);
                var rest = Sight(); if (rig.TryGet(VmAction.Fire, out var f)) f.clip.SampleAnimation(model, 0.03f); var fix = rest * Sight().inverse; var steady = ads ? 0.82f : 0f;
                var turn = Quaternion.Euler(pose.Item2); var at = pose.Item1 + turn * (fix.GetPosition() * steady); turn *= Quaternion.Slerp(Quaternion.identity, fix.rotation, steady);
                var k = def.gunKick; var soft = ads ? 0.4f : 1f; var pivot = ads ? new Vector3(0, -0.03f, 0.12f) : new Vector3(0.09f, -0.13f, 0.26f); var q = Quaternion.Euler(-k.y * soft, 0.3f * k.y * soft, k.z * soft);
                rig.transform.SetLocalPositionAndRotation(pivot + q * (at + new Vector3(0.1f * k.x * soft, k.y * 0.0012f * soft, -k.x * (ads ? 0.75f : 1f)) - pivot), q * turn);
            }
            if (name.Contains('@'))
            {
                var p = name.Split('@'); if (!rig.TryGet((VmAction)Enum.Parse(typeof(VmAction), p[0]), out var c)) return null;
                c.clip.SampleAnimation(model, p[1].EndsWith("%") ? float.Parse(p[1].TrimEnd('%'), CultureInfo.InvariantCulture) / 100 * c.clip.length : float.Parse(p[1], CultureInfo.InvariantCulture));
            }
            for (var i = 0; i < 3; i++) Capture.Render(_world, 320, 180, false);
            var t = new Texture2D(2, 2); t.LoadImage(Capture.Render(_world, w, h, false));
            if (ads && cross) { var c = new Color(0, 1, 0.3f); for (var x = 0; x < w; x++) if (Mathf.Abs(x - w / 2) > 8) t.SetPixel(x, h / 2, Color.Lerp(t.GetPixel(x, h / 2), c, .6f)); for (var y = 0; y < h; y++) if (Mathf.Abs(y - h / 2) > 8) t.SetPixel(w / 2, y, Color.Lerp(t.GetPixel(w / 2, y), c, .6f)); t.Apply(); }
            return t;
        }

        internal static void Save(List<(string name, Texture2D tex)> tiles, int cols, string path)
        {
            if (tiles.Count == 0) return; var w = tiles[0].tex.width; var h = tiles[0].tex.height; cols = Mathf.Min(cols, tiles.Count); var rows = (tiles.Count + cols - 1) / cols; var sheet = new Texture2D(w * cols, h * rows, TextureFormat.RGB24, false);
            for (var i = 0; i < tiles.Count; i++) sheet.SetPixels32(i % cols * w, (rows - 1 - i / cols) * h, w, h, tiles[i].tex.GetPixels32());
            sheet.Apply(); File.WriteAllBytes(path, sheet.EncodeToPNG()); Debug.Log($"[HS] sheet {path}: {string.Join(" | ", tiles.Select(t => t.name))}");
        }
    }
}
