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
    /// Turns what Tools/characters wrote into Source~ (bodies, clips) and the painted textures into game assets and prefabs. Re-run any time: Hardscope/Characters/Build All.
    /// </summary>
    public static partial class CharacterBuild
    {
        const string Dir = "Assets/Game/Characters", Src = Dir + "/Source~";
        static readonly string[] Alpha = { "Alpha_1", "Alpha_2", "Alpha_3", "Alpha_4", "Alpha_5" }, Bravo = { "Bravo_1", "Bravo_2", "Bravo_3", "Bravo_4" };

        [MenuItem("Hardscope/Characters/Build All")]
        public static void All() { Bodies(); Clips(); Prefabs(); }

        // ------------------------------------------------------------ bodies
        [MenuItem("Hardscope/Characters/Bodies")]
        public static void Bodies()
        {
            Textures(); foreach (var f in Directory.GetFiles(Src + "/Bodies", "*.hsb")) Body(f); AssetDatabase.SaveAssets();
        }

        /// <summary>Longest side of normal maps in the game. Half of the colour maps: nobody can tell, and it saves about 90 MB.</summary>
        public static int NormalSize = 2048;
        public static void Textures()
        {
            foreach (var p in Directory.GetFiles(Dir, "T_*.*", SearchOption.AllDirectories).Where(p => p.EndsWith(".png") || p.EndsWith(".jpg")))
            {
                if (AssetImporter.GetAtPath(p) is not TextureImporter t) { AssetDatabase.ImportAsset(p); t = (TextureImporter)AssetImporter.GetAtPath(p); }
                var normal = p.EndsWith("_N.png"); var colour = Path.GetFileNameWithoutExtension(p).EndsWith("_BC"); var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; var mac = t.GetPlatformTextureSettings("Standalone"); var size = normal ? NormalSize : 4096; var format = normal ? TextureImporterFormat.BC5 : colour && p.EndsWith(".jpg") && Path.GetFileName(p).StartsWith("T_Dead_") ? TextureImporterFormat.DXT1 : TextureImporterFormat.BC7;      // a whole wardrobe more: half the memory, and in grime nobody sees it
                if (t.textureType == type && t.sRGBTexture == colour && t.maxTextureSize == size && mac.maxTextureSize == size && mac.overridden && mac.format == format) continue;
                t.textureType = type; t.sRGBTexture = colour; t.maxTextureSize = size; t.mipmapEnabled = true; t.streamingMipmaps = false; t.anisoLevel = 4; t.alphaIsTransparency = false; mac.overridden = true; mac.maxTextureSize = size; mac.format = format; t.SetPlatformTextureSettings(mac); t.SaveAndReimport();
            }
        }

        static void Body(string file)
        {
            var h = new HsbFile(file); var name = h.Head.name; var folder = $"{Dir}/Bodies/{name}"; Directory.CreateDirectory(folder); var path = $"{folder}/{name}.asset"; var asset = AssetDatabase.LoadAssetAtPath<BodyAsset>(path);
            if (!asset) { asset = ScriptableObject.CreateInstance<BodyAsset>(); AssetDatabase.CreateAsset(asset, path); }
            var old = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name);
            Mesh Slot(string n) { if (old.TryGetValue(n, out var m)) { old.Remove(n); m.Clear(); return m; } m = new Mesh { name = n }; AssetDatabase.AddObjectToAsset(m, asset); return m; }
            asset.joints = h.V3("joints"); asset.scale = h.Head.scale; asset.lods = Enumerable.Range(0, h.Head.lods).Select(i => Skinned(h, $"lod{i}.", Slot($"SK_{name}_LOD{i}"), asset.joints)).ToArray();
            asset.severed = Enumerable.Range(1, 5).Where(p => h.Has($"gib{p}.pos")).Select(p => new BodyAsset.Severed { part = p, mesh = Static(h, $"gib{p}.", Slot($"SM_{name}_Part{p}")), at = h.V3($"gib{p}.at")[0] }).ToArray();
            asset.material = Material(name, folder); foreach (var m in old.Values) UnityEngine.Object.DestroyImmediate(m, true);
            EditorUtility.SetDirty(asset); Debug.Log($"[HS] body {name}: {string.Join("/", asset.lods.Select(l => l.triangles.Length / 3))} tris, {asset.severed.Length} pieces");
        }

        static Mesh Static(HsbFile h, string k, Mesh m)
        {
            m.indexFormat = IndexFormat.UInt16; m.vertices = h.V3(k + "pos"); m.normals = h.V3(k + "nrm"); m.tangents = h.V4(k + "tan"); m.uv = h.V2(k + "uv"); m.colors32 = h.Colors(k + "col"); m.triangles = h.Ints(k + "idx"); m.RecalculateBounds(); return m;
        }
        static Mesh Skinned(HsbFile h, string k, Mesh m, Vector3[] joints)
        {
            Static(h, k, m); var bi = h.Bytes(k + "bi"); var bw = h.Floats(k + "bw"); var w = new BoneWeight[bi.Length / 4];
            for (var i = 0; i < w.Length; i++) w[i] = new BoneWeight { boneIndex0 = bi[i * 4], boneIndex1 = bi[i * 4 + 1], boneIndex2 = bi[i * 4 + 2], boneIndex3 = bi[i * 4 + 3], weight0 = bw[i * 4], weight1 = bw[i * 4 + 1], weight2 = bw[i * 4 + 2], weight3 = bw[i * 4 + 3] };
            m.ClearBlendShapes(); if (h.Has(k + "swell")) m.AddBlendShapeFrame("Swell", 100f, h.V3(k + "swell"), null, null);
            m.boneWeights = w; m.bindposes = joints.Select(j => Matrix4x4.Translate(-j)).ToArray(); m.UploadMeshData(false); return m;
        }

        static Material Material(string name, string folder)
        {
            var path = $"{folder}/M_{name}.mat"; var shader = Shader.Find("Hardscope/Character"); var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader; Texture2D T(string s) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/T_{name}_{s}"); var cut = T("BC.png");
            m.SetTexture("_BaseMap", cut ? cut : T("BC.jpg")); m.SetTexture("_BumpMap", T("N.png")); m.SetTexture("_MasMap", T("MAS.png")); m.SetTexture("_GrimeMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Shaders/T_Grime.png"));
            m.SetFloat("_AlphaClip", cut ? 1 : 0); m.SetFloat("_Cull", cut && !name.StartsWith("Undead_") && !name.StartsWith("Dead_") ? 0 : 2);      // the hair of the dead is modelled on both sides: drawing the far one too puts lit back faces on top
            var foe = name.StartsWith("Bravo"); var friend = name.StartsWith("Alpha"); m.SetFloat("_Fill", foe ? 2f : friend ? 0.4f : 0f); m.SetFloat("_Lift", foe ? 0.15f : friend ? 0.05f : 0f); m.SetFloat("_Matt", foe || friend ? 0.7f : 0f); m.SetFloat("_Own", name.StartsWith("Bravo") ? 0.45f : 0f);
            CoreUtils.SetKeyword(m, "_ALPHATEST_ON", cut); m.renderQueue = cut ? (int)RenderQueue.AlphaTest : -1; m.enableInstancing = false; EditorUtility.SetDirty(m); return m;
        }

        // ------------------------------------------------------------ clips
        [MenuItem("Hardscope/Characters/Clips")]
        public static void Clips() { foreach (var f in Directory.GetFiles(Src + "/Clips", "*.hsb")) ClipFile(f); AssetDatabase.SaveAssets(); }

        [MenuItem("Hardscope/Characters/Clips of soldiers only")]
        public static void SoldierClips() { ClipFile(Src + "/Clips/soldier.hsb"); AssetDatabase.SaveAssets(); }

        static void ClipFile(string file)
        {
            var h = new HsbFile(file); var name = Path.GetFileNameWithoutExtension(file); var path = $"{Dir}/Clips/{char.ToUpper(name[0]) + name[1..]}Clips.asset"; Directory.CreateDirectory(Dir + "/Clips"); var set = AssetDatabase.LoadAssetAtPath<ClipSet>(path);
            if (!set) { set = ScriptableObject.CreateInstance<ClipSet>(); AssetDatabase.CreateAsset(set, path); }
            var old = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToDictionary(c => c.name); var bones = h.Head.bones; var parents = h.Head.parents; var paths = new string[bones.Length]; for (var b = 0; b < bones.Length; b++) paths[b] = (parents[b] < 0 ? "Rig" : paths[parents[b]]) + "/" + bones[b];
            set.entries = h.Head.clips.Select(ci =>
            {
                if (old.TryGetValue(ci.name, out var clip)) { old.Remove(ci.name); clip.ClearCurves(); } else { clip = new AnimationClip { name = ci.name }; AssetDatabase.AddObjectToAsset(clip, set); }
                var fps = ci.fps > 0f ? ci.fps : h.Head.fps; clip.frameRate = fps; Fill(clip, ci, h.Shorts(ci.name + ".rot"), h.V3(ci.name + ".hips"), bones.Length, parents, paths, fps);
                var s = AnimationUtility.GetAnimationClipSettings(clip); s.loopTime = ci.loop; AnimationUtility.SetAnimationClipSettings(clip, s); EditorUtility.SetDirty(clip);
                return new ClipSet.Entry { name = ci.name, clip = clip, velocity = new Vector2(ci.vx, ci.vz), hit = ci.hit };
            }).ToArray();
            foreach (var c in old.Values) UnityEngine.Object.DestroyImmediate(c, true);
            if (paths.Any(p => p.EndsWith("/Spine"))) set.upperBody = Mask(set, path, paths, bones, parents);
            EditorUtility.SetDirty(set); Debug.Log($"[HS] clips {name}: {set.entries.Length}");
        }

        static void Fill(AnimationClip clip, HsbFile.ClipInfo ci, short[] rot, Vector3[] hips, int nb, int[] parents, string[] paths, float fps)
        {
            var n = ci.frames; var keys = ci.loop ? n + 1 : n; var bind = new List<EditorCurveBinding>(); var curves = new List<AnimationCurve>();
            Quaternion Model(int f, int b) { var i = (f % n * nb + b) * 4; return new Quaternion(rot[i], rot[i + 1], rot[i + 2], rot[i + 3]).normalized; }
            for (var b = 0; b < nb; b++)
            {
                var q = new Quaternion[keys]; for (var f = 0; f < keys; f++) { q[f] = parents[b] < 0 ? Model(f, b) : Quaternion.Inverse(Model(f, parents[b])) * Model(f, b); if (f > 0 && Quaternion.Dot(q[f], q[f - 1]) < 0) q[f] = new Quaternion(-q[f].x, -q[f].y, -q[f].z, -q[f].w); }
                for (var c = 0; c < 4; c++) { bind.Add(EditorCurveBinding.FloatCurve(paths[b], typeof(Transform), "m_LocalRotation." + "xyzw"[c])); curves.Add(Curve(q.Select(v => v[c]).ToArray(), ci.loop, fps)); }
            }
            for (var c = 0; c < 3; c++) { bind.Add(EditorCurveBinding.FloatCurve(paths[0], typeof(Transform), "m_LocalPosition." + "xyz"[c])); curves.Add(Curve(Enumerable.Range(0, keys).Select(f => hips[f % n][c]).ToArray(), ci.loop, fps)); }
            AnimationUtility.SetEditorCurves(clip, bind.ToArray(), curves.ToArray());
        }
        static AnimationCurve Curve(float[] v, bool loop, float fps)
        {
            var n = v.Length; var k = new Keyframe[n]; for (var i = 0; i < n; i++) { var a = i > 0 ? v[i - 1] : loop ? v[n - 2] : v[i]; var b = i < n - 1 ? v[i + 1] : loop ? v[1] : v[i]; if (loop && (i == 0 || i == n - 1) && Mathf.Abs(v[0] - v[n - 1]) > 0.5f) { a = i == 0 ? -a : a; b = i == n - 1 ? -b : b; } var t = (b - a) * fps * 0.5f; k[i] = new Keyframe(i / fps, v[i], t, t); }
            return new AnimationCurve(k);
        }
        static AvatarMask Mask(ClipSet set, string path, string[] paths, string[] bones, int[] parents)
        {
            var m = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AvatarMask>().FirstOrDefault(); if (!m) { m = new AvatarMask { name = "UpperBody" }; AssetDatabase.AddObjectToAsset(m, set); }
            var spine = Array.IndexOf(bones, "Spine"); bool Upper(int b) { while (b >= 0) { if (b == spine) return true; b = parents[b]; } return false; }
            m.transformCount = paths.Length + 1; m.SetTransformPath(0, "Rig"); m.SetTransformActive(0, false); for (var i = 0; i < paths.Length; i++) { m.SetTransformPath(i + 1, paths[i]); m.SetTransformActive(i + 1, Upper(i)); }
            return m;
        }

        // ------------------------------------------------------------ prefabs
        static BodyAsset[] Load(IEnumerable<string> names) => names.Select(n => AssetDatabase.LoadAssetAtPath<BodyAsset>($"{Dir}/Bodies/{n}/{n}.asset")).Where(b => b).ToArray();
        static BodyAsset[] LoadPrefix(string prefix) => Load(Directory.GetDirectories(Dir + "/Bodies").Select(Path.GetFileName).Where(n => n.StartsWith(prefix)).OrderBy(n => n));

        [MenuItem("Hardscope/Characters/Prefabs")]
        public static void Prefabs()
        {
            Directory.CreateDirectory(Dir + "/Resources"); var alpha = Load(Alpha); var bravo = Load(Bravo); if (bravo.Length == 0) bravo = alpha; var walkers = LoadPrefix("Undead_").Where(b => !b.name.StartsWith("Undead_Brute")).ToArray(); var brute = LoadPrefix("Undead_Brute");
            if (alpha.Length > 0) Make<SoldierBody>("Soldier", alpha.Concat(bravo).Distinct().ToArray(), "SoldierClips", 1f, (so, root) =>
            {
                Set(so, "alpha", alpha); Set(so, "bravo", bravo); var mz = new GameObject("Muzzle").transform; mz.SetParent(root.transform, false); mz.localPosition = new Vector3(0.1f, 1.45f, 0.7f); so.FindProperty("bareMuzzle").objectReferenceValue = mz;
            });
            if (walkers.Length > 0) Make<UndeadBody>("Undead_Walker", walkers, "UndeadClips", 1f, (so, _) => { Set(so, "bodies", walkers); so.FindProperty("kind").enumValueIndex = (int)UndeadKind.Walker; });
            if (brute.Length > 0) Make<UndeadBody>("Undead_Brute", brute, "BruteClips", 2.6f, (so, root) => { so.FindProperty("plate").objectReferenceValue = Plate(root.GetComponentInChildren<BodyRig>()[Bone.Head]); Set(so, "bodies", brute); so.FindProperty("kind").enumValueIndex = (int)UndeadKind.Brute; so.FindProperty("canLoseLimbs").boolValue = false; so.FindProperty("size").vector2Value = new Vector2(0.99f, 1.03f); });
            Hound(); AssetDatabase.SaveAssets();
        }
        static void Set(SerializedObject so, string field, UnityEngine.Object[] items) { var p = so.FindProperty(field); p.arraySize = items.Length; for (var i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i]; }

        static MeshRenderer Plate(Transform head)
        {
            var folder = Dir + "/Bodies/BrutePlate"; var h = new HsbFile(Src + "/BrutePlate.hsb"); var path = folder + "/SM_BrutePlate.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (!m) { m = new Mesh { name = "SM_BrutePlate" }; AssetDatabase.CreateAsset(m, path); } m.Clear(); Static(h, "plate.", m); EditorUtility.SetDirty(m);
            var go = new GameObject("Plate"); go.transform.SetParent(head, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Material("BrutePlate", folder); return r;
        }

        static void Hound()
        {
            var body = AssetDatabase.LoadAssetAtPath<BodyAsset>(Dir + "/Bodies/Hound/Hound.asset"); if (!body) return; var head = new HsbFile(Src + "/Bodies/Hound.hsb").Head;
            Make<HoundBody>("Undead_Hound", new[] { body }, "HoundClips", 1f, (so, root) =>
            {
                Transform T(string n) => root.GetComponentsInChildren<Transform>().First(t => t.name == n); so.FindProperty("body").objectReferenceValue = body; so.FindProperty("head").objectReferenceValue = T("Head"); so.FindProperty("chest").objectReferenceValue = T("Spine2"); so.FindProperty("neck").objectReferenceValue = T("Neck1");
            }, head.bones);
        }

        static void Make<T>(string name, BodyAsset[] bodies, string clips, float mass, Action<SerializedObject, GameObject> extra, string[] boneNames = null) where T : MonoBehaviour
        {
            var hound = boneNames != null; boneNames ??= Enum.GetNames(typeof(Bone)).Take((int)Bone.Count).ToArray();
            var root = new GameObject(name); var anim = root.AddComponent<Animator>(); anim.applyRootMotion = false; var first = bodies[0];
            var rigGo = new GameObject("Rig"); rigGo.transform.SetParent(root.transform, false); var rig = rigGo.AddComponent<BodyRig>(); var bones = new Transform[boneNames.Length]; var parents = new HsbFile($"{Src}/Bodies/{first.name}.hsb").Head.parents;
            for (var i = 0; i < bones.Length; i++) { bones[i] = new GameObject(boneNames[i]).transform; bones[i].SetParent(parents[i] < 0 ? rigGo.transform : bones[parents[i]], false); bones[i].position = first.joints[i]; }
            rig.bones = bones; var skins = new GameObject("Skins").transform; skins.SetParent(root.transform, false); rig.lods = new SkinnedMeshRenderer[3];
            for (var l = 0; l < 3; l++)
            {
                var r = new GameObject("LOD" + l).AddComponent<SkinnedMeshRenderer>(); r.transform.SetParent(skins, false); r.bones = bones; r.rootBone = bones[0]; r.sharedMesh = first.lods[Mathf.Min(l, first.lods.Length - 1)]; r.sharedMaterial = first.material; r.localBounds = new Bounds(new Vector3(0, 0, 0.1f), new Vector3(2.2f, 2.4f, 2.4f));
                r.quality = l == 0 ? SkinQuality.Bone4 : l == 1 ? SkinQuality.Bone2 : SkinQuality.Bone1; r.skinnedMotionVectors = false; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; r.lightProbeUsage = LightProbeUsage.BlendProbes; rig.lods[l] = r;
            }
            var lod = root.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.42f, new Renderer[] { rig.lods[0] }), new LOD(0.14f, new Renderer[] { rig.lods[1] }), new LOD(0.012f, new Renderer[] { rig.lods[2] }) }); lod.localReferencePoint = Vector3.up * 0.9f; lod.size = 1.9f; rig.lodGroup = lod;
            var boxes = hound ? BodyColliders.HoundHitboxes(first, bones) : BodyColliders.Hitboxes(bodies, bones); var doll = hound ? BodyColliders.HoundRagdoll(root, first, bones) : BodyColliders.Ragdoll(root, bodies, bones, mass, typeof(T) == typeof(SpecialBody));
            var c = root.AddComponent<T>(); var so = new SerializedObject(c); so.FindProperty("animator").objectReferenceValue = anim; so.FindProperty("rig").objectReferenceValue = rig; so.FindProperty("clips").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ClipSet>($"{Dir}/Clips/{clips}.asset"); so.FindProperty("ragdoll").objectReferenceValue = doll; Set(so, "hitboxes", boxes); extra(so, root); so.ApplyModifiedPropertiesWithoutUndo();
            var path = $"{Dir}/Resources/{name}.prefab"; PrefabUtility.SaveAsPrefabAsset(root, path); UnityEngine.Object.DestroyImmediate(root); Debug.Log($"[HS] prefab {path}: {bodies.Length} bodies, {boxes.Length} hitboxes, {doll.bodies.Length} ragdoll parts");
        }
    }
}
