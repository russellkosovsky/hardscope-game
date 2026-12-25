using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>Materials, first-person prefabs and world prefabs for every weapon.</summary>
    public static class WeaponPrefabs
    {
        const string Models = WeaponImport.Models, Prefabs = "Assets/Game/Weapons/Prefabs";

        public static string VmPath(string id) => $"{Prefabs}/P_{id}_vm.prefab";
        public static string WorldPath(string id) => $"{Prefabs}/P_{id}_w.prefab";
        public static string GrenadePath(string id) => $"{Prefabs}/P_{id}.prefab";

        // ---- materials

        static Material Asset(string path, string shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); var s = Shader.Find(shader);
            if (!s) throw new Exception("No shader " + shader);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } else if (m.shader != s) m.shader = s;
            return m;
        }

        static Texture2D Tex(string folder, string name, string kind) => Directory.GetFiles($"{Models}/{folder}", $"T_{name}_{kind}.*").Where(f => !f.EndsWith(".meta")).Select(f => AssetDatabase.LoadAssetAtPath<Texture2D>(f.Replace('\\', '/'))).FirstOrDefault();

        /// <summary>The Forge finish, or null when the etching has not been baked.</summary>
        static Material Forged(string id)
        {
            var etch = Tex(id, id, "ETCH"); if (!etch) return null;
            var m = Asset($"{Models}/{id}/M_{id}_forge.mat", "Hardscope/WeaponForge"); var mas = Tex(id, id, "MAS"); m.SetTexture("_BaseMap", Tex(id, id, "BC")); m.SetTexture("_BumpMap", Tex(id, id, "N")); m.SetTexture("_MetallicGlossMap", mas); m.SetTexture("_OcclusionMap", mas); m.SetTexture("_EmissionMap", etch); m.SetColor("_EmissionColor", new Color(1.7f, .30f, .04f)); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        static ForgeSkin[] Forge(string id, IEnumerable<Renderer> renderers)
        {
            var f = Forged(id); return !f ? Array.Empty<ForgeSkin>() : renderers.Where(r => r.name != "Lens").Select(r => new ForgeSkin { renderer = r, standard = r.sharedMaterials, forged = r.sharedMaterials.Select(_ => f).ToArray() }).ToArray();
        }

        public static Material Skin(string folder, string name)
        {
            Texture2D T(string s) => Tex(folder, name, s);
            var m = Asset($"{Models}/{folder}/M_{name}.mat", "Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", T("BC")); m.SetColor("_BaseColor", Color.white); m.SetTexture("_BumpMap", T("N")); m.SetFloat("_BumpScale", 1); m.SetTexture("_MetallicGlossMap", T("MAS")); m.SetTexture("_OcclusionMap", T("MAS")); m.SetFloat("_OcclusionStrength", 1); m.SetFloat("_Smoothness", 1); m.SetFloat("_SmoothnessTextureChannel", 0);
            // Close-up grain and hair scratches: the sheets alone go soft when the gun fills the screen. More than a breath of it turns steel into leather.
            m.SetTexture("_DetailAlbedoMap", Tex("Shared", "detail", "GREY")); m.SetTexture("_DetailNormalMap", Tex("Shared", "detail", "N")); m.SetTextureScale("_DetailAlbedoMap", Vector2.one * (folder == "arms" ? 9 : 12)); m.SetFloat("_DetailAlbedoMapScale", 1); m.SetFloat("_DetailNormalMapScale", folder == "arms" ? 0.35f : 0.14f); m.EnableKeyword("_DETAIL_MULX2");
            m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        /// <summary>A disc of glass, radius 1, +Z along the sight.</summary>
        internal static Mesh Disc()
        {
            const string path = Models + "/Shared/SM_LensDisc.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m) return m;
            Directory.CreateDirectory(Models + "/Shared"); const int n = 40; m = new Mesh { name = "SM_LensDisc" };
            m.vertices = Enumerable.Range(0, n + 1).Select(i => i == 0 ? Vector3.zero : new Vector3(Mathf.Cos(i * 2 * Mathf.PI / n), Mathf.Sin(i * 2 * Mathf.PI / n))).ToArray();
            m.triangles = Enumerable.Range(1, n).SelectMany(i => new[] { 0, i % n + 1, i }).ToArray(); m.RecalculateNormals(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, path); return m;
        }

        /// <summary>reddot, ring and holo are clear, prism and scope are black eyepieces in which the picture opens.</summary>
        internal static Material Glass(string kind)
        {
            Directory.CreateDirectory(Models + "/Shared"); var m = Asset($"{Models}/Shared/M_Lens_{kind}.mat", "Hardscope/WeaponDot");
            m.SetColor("_Tint", new Color(.2f, .3f, .34f, .06f)); m.SetColor("_Coat", new Color(.3f, .48f, .68f, 1)); m.SetFloat("_Dome", .32f); m.SetFloat("_Wall", .4f);
            // More light means less colour: the tone curve turns red pink from about 1 upward. So the mark is a strong red, and only its middle is hot.
            m.SetColor("_Mark", new Color(.62f, 0, 0)); m.SetColor("_Core", new Color(3, 2, 1.6f)); m.SetFloat("_Night", .65f); m.SetFloat("_Line", .8f);
            m.SetFloat("_Dot", kind == "ring" ? 2.4f : 2.9f); m.SetFloat("_Ring", kind == "ring" ? 17 : 0); m.SetFloat("_RingWidth", .7f); if (kind is "ring" or "holo") m.SetFloat("_Line", .55f);   // a ring with a line on both sides soon looks heavy
            if (kind == "holo") { m.SetFloat("_Square", 9); m.SetFloat("_Rim", .955f); m.SetFloat("_Wall", .22f); m.SetFloat("_Dot", 2.4f); m.SetFloat("_Ring", 21); m.SetFloat("_RingWidth", .85f); m.SetVector("_Lines", new Vector4(.85f, 21, 27, 99)); m.SetFloat("_Ink", 1); }
            if (kind is "prism" or "scope") { m.SetFloat("_Rim", .92f); m.SetFloat("_Wall", .6f); m.SetFloat("_Deep", .93f); m.SetFloat("_Dot", 0); m.SetColor("_Coat", new Color(.3f, .4f, .62f)); m.SetFloat("_Dome", .2f); }
            if (kind == "prism") { m.SetFloat("_Dot", 2.4f); m.SetVector("_Lines", new Vector4(.6f, 6, 200, 70)); m.SetFloat("_Step", 13); }
            EditorUtility.SetDirty(m); return m;
        }

        /// <summary>Opens the view through the tube before the gun is drawn, or shuts it afterwards. Together with the glass on one disc, see WeaponWindow.shader. deep: only as far as the picture in a scope is open.</summary>
        internal static Material Window(bool shut, bool square = false, bool deep = false)
        {
            var m = Asset($"{Models}/Shared/M_Lens_window{(square ? "_square" : deep ? "_scope" : "")}{(shut ? "_shut" : "")}.mat", "Hardscope/WeaponWindow"); m.SetFloat("_Shut", shut ? 1 : 0); m.SetFloat("_Square", square ? 9 : 0); m.SetFloat("_Deep", deep ? 1 : 0); m.SetFloat("_ZTest", (float)(shut ? CompareFunction.Always : CompareFunction.LessEqual)); m.renderQueue = shut ? 2500 : 1900; EditorUtility.SetDirty(m); return m;
        }

        /// <summary>The glass. In first person it also gets a window behind it, or a dot sight would be a keyhole and a scope would hide the target until its picture is up.</summary>
        static MeshRenderer Lens(RigData r, Transform parent, Vector3 world, Quaternion rotation, bool firstPerson)
        {
            if (string.IsNullOrEmpty(r.lens.kind)) return null; var scope = r.lens.kind == "scope";
            var g = new GameObject("Lens"); g.AddComponent<MeshFilter>().sharedMesh = Disc(); var m = g.AddComponent<MeshRenderer>(); m.shadowCastingMode = ShadowCastingMode.Off;
            m.sharedMaterials = !firstPerson ? new[] { Glass(r.lens.kind) } : scope ? new[] { Glass(r.lens.kind), Window(false, deep: true) } : new[] { Glass(r.lens.kind), Window(false), Window(true) };
            g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(world - rotation * Vector3.forward * (scope ? 0.002f : 0), rotation); g.transform.localScale = Vector3.one * r.lens.radius; return m;
        }

        // ---- first person

        public static ViewmodelRig Viewmodel(string id)
        {
            var r = RigData.Load(id); var root = new GameObject($"P_{id}_vm"); var rig = root.AddComponent<ViewmodelRig>();
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{id}/SK_{id}_vm.fbx"), root.transform); model.name = "Model";
            // The prefab's origin is the camera: move the gun to where the hip camera sees it.
            var eye = Quaternion.Euler(r.cam.pitch, r.cam.yaw, 0); model.transform.SetLocalPositionAndRotation(Quaternion.Inverse(eye) * -r.cam.position.V, Quaternion.Inverse(eye));
            var bones = model.GetComponentsInChildren<Transform>(true).ToLookup(t => t.name); Transform Bone(string n) => bones[n].FirstOrDefault() ?? throw new Exception($"{id}: no bone {n}");
            rig.animator = model.GetComponent<Animator>(); if (!rig.animator) rig.animator = model.AddComponent<Animator>(); rig.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; rig.animator.applyRootMotion = false;

            var arms = new List<Renderer>(); var guns = new List<Renderer>();
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; s.shadowCastingMode = ShadowCastingMode.On; s.lightProbeUsage = LightProbeUsage.BlendProbes; s.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes; s.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
                if (s.name == "Arms") { s.sharedMaterial = Skin("arms", "arms"); arms.Add(s); }
                else { s.sharedMaterial = Skin(id, id); guns.Add(s); }
            }
            rig.armRenderers = arms.ToArray(); rig.weaponRenderers = guns.ToArray(); rig.weaponRoot = id == "throw" ? Hold(Bone(r.root)) : Bone(r.root);

            Transform Socket(string n, string bone, Vector3 p, Quaternion q) { var t = new GameObject(n).transform; t.SetParent(Bone(bone), false); t.SetPositionAndRotation(model.transform.TransformPoint(p), model.transform.rotation * q); return t; }
            rig.muzzle = Socket("Muzzle", r.sight.bone, r.muzzle.V, Quaternion.identity); rig.ejectPort = Socket("EjectPort", r.sight.bone, r.eject.V, Quaternion.LookRotation(new Vector3(1, 0.35f, -0.15f), Vector3.up));
            rig.sight = Socket("Sight", r.sight.bone, r.sight.position.V, Quaternion.LookRotation(r.sight.forward.V, Vector3.up));

            GearMounts.Hands(id, r, Socket);

            var lens = Lens(r, rig.sight.parent, model.transform.TransformPoint(r.lens.position.V), rig.sight.rotation, true); if (lens) rig.weaponRenderers = rig.weaponRenderers.Append(lens).ToArray();

            var clips = AssetDatabase.LoadAllAssetsAtPath($"{Models}/{id}/SK_{id}_vm.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
            rig.clips = r.clips.Where(c => Enum.IsDefined(typeof(VmAction), c.name)).Select(c => new VmClip { action = (VmAction)Enum.Parse(typeof(VmAction), c.name), clip = clips[c.name], moments = c.moments }).ToArray();
            rig.hipPosition = rig.hipEuler = Vector3.zero;

            // Every clip must put hands and bolt where the source had them.
            var worst = 0f; var where = "";
            foreach (var p in r.check) { clips[p.clip].SampleAnimation(model, Mathf.Min(p.time, clips[p.clip].length)); var e = Vector3.Distance(model.transform.InverseTransformPoint(Bone(p.bone).position), p.position.V) * 1000; if (e > worst) { worst = e; where = $"{p.clip}@{p.time:0.00} {p.bone}"; } }
            if (worst > 1f) Debug.LogError($"[HS] {id}: imported animation is off by {worst:0.0} mm ({where})"); else Debug.Log($"[HS] {id}: imported animation within {worst:0.00} mm of the source");

            // Aim: with this root pose the sight looks straight down the camera axis, at a comfortable distance from the eye.
            var tune = WeaponTuning.Of(id); clips["Idle"].SampleAnimation(model, 0);
            var q0 = Quaternion.Inverse(rig.sight.rotation); rig.adsEuler = q0.eulerAngles; rig.adsPosition = new Vector3(0, 0, tune.eyeRelief) - q0 * rig.sight.position;
            if (tune.def.weaponClass == WeaponClass.Melee) rig.adsPosition = rig.adsEuler = Vector3.zero;
            rig.sprintPosition = tune.sprintShift; rig.sprintEuler = tune.sprintEuler;
            rig.hideWhenScoped = tune.def.scopeOverlay ? model.GetComponentsInChildren<Renderer>(true).Select(x => x.gameObject).ToArray() : Array.Empty<GameObject>();
            rig.forgeSkins = Forge(id, rig.weaponRenderers);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Viewmodel;
            Directory.CreateDirectory(Prefabs); var saved = PrefabUtility.SaveAsPrefabAsset(root, VmPath(id)); UnityEngine.Object.DestroyImmediate(root); return saved.GetComponent<ViewmodelRig>();
        }

        /// <summary>Where a grenade sits in the throwing hand: +Y up through the fuze, +Z away from the player.</summary>
        static Transform Hold(Transform bone) { var t = new GameObject("Hold").transform; t.SetParent(bone, false); t.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward); return t; }

        /// <summary>frag, sticky, flash, smoke: one mesh, origin in the middle, +Y up. No collider or physics: whoever throws it adds what it needs.</summary>
        public static GameObject Grenade(string id)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/grenades/SM_{id}.fbx")); PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); root.name = $"P_{id}";
            foreach (var m in root.GetComponentsInChildren<MeshRenderer>()) m.sharedMaterial = Skin("grenades", id == "frag" ? "frag" : "grenades");
            var saved = PrefabUtility.SaveAsPrefabAsset(root, GrenadePath(id)); UnityEngine.Object.DestroyImmediate(root); return saved;
        }

        // ---- world

        public static WorldWeapon World(string id)
        {
            var r = RigData.Load(id); var root = new GameObject($"P_{id}_w"); var w = root.AddComponent<WorldWeapon>();
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{id}/SM_{id}_w.fbx"), root.transform); model.name = "Model"; model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var auto = model.GetComponent<LODGroup>(); if (auto) UnityEngine.Object.DestroyImmediate(auto);
            var meshes = model.GetComponentsInChildren<MeshRenderer>(true).ToLookup(m => m.name.Contains("_no")); var all = meshes[false].ToArray(); foreach (var m in meshes[true]) m.gameObject.SetActive(false);   // only kept for GearModels
            // Pump or bolt: a piece of its own, moved by a soldier's hand (Characters/SoldierBody.cs finds it by this name).
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{id}/SM_{id}_a.fbx") is { } loose)
            {
                var part = (GameObject)PrefabUtility.InstantiatePrefab(loose, Socket("Action", r.world.action.V, Quaternion.identity)); part.name = "Part"; part.transform.SetLocalPositionAndRotation(-r.world.action.V, Quaternion.identity); if (part.TryGetComponent<LODGroup>(out var own)) UnityEngine.Object.DestroyImmediate(own); all = all.Concat(part.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            }
            var glass = Lens(r, root.transform, r.lens.position.V - r.grip.V, Quaternion.LookRotation(r.sight.forward.V, Vector3.up), false);
            foreach (var m in all) { m.sharedMaterial = Skin(id, id); m.lightProbeUsage = LightProbeUsage.BlendProbes; }
            var lods = root.AddComponent<LODGroup>(); lods.SetLODs(Enumerable.Range(0, 3).Select(i => new LOD(new[] { 0.28f, 0.09f, 0.008f }[i], all.Where(m => m.name.EndsWith("_LOD" + i)).Cast<Renderer>().Concat(glass && i < 2 ? new Renderer[] { glass } : Array.Empty<Renderer>()).ToArray())).ToArray()); lods.RecalculateBounds();
            w.renderers = glass ? all.Append(glass).ToArray() : all; var front = all.Max(m => m.bounds.max.z); if (Mathf.Abs(front - r.world.muzzle.V.z) > 0.12f) Debug.LogError($"[HS] {id}: world model faces the wrong way (front {front:0.00} m)");
            w.forgeSkins = Forge(id, all);
            Transform Socket(string n, Vector3 p, Quaternion q) { var t = new GameObject(n).transform; t.SetParent(root.transform, false); t.SetLocalPositionAndRotation(p, q); return t; }
            w.muzzle = Socket("Muzzle", r.world.muzzle.V, Quaternion.identity); w.ejectPort = Socket("EjectPort", r.world.eject.V, Quaternion.LookRotation(new Vector3(1, 0.35f, -0.15f), Vector3.up));
            w.leftHandGrip = Socket("LeftHandGrip", r.world.leftHand.position.V, r.world.leftHand.Rotation); w.rightHandGrip = Socket("RightHandGrip", r.world.rightHand.position.V, r.world.rightHand.Rotation);
            GearMounts.World(id, r, Socket);
            Directory.CreateDirectory(Prefabs); var saved = PrefabUtility.SaveAsPrefabAsset(root, WorldPath(id)); UnityEngine.Object.DestroyImmediate(root); return saved.GetComponent<WorldWeapon>();
        }
    }
}
