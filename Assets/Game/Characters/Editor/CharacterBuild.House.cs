using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>The undead of the White House: the clothes of its zones, three special ones, three bosses and what they carry. Its own menu entry, so that nothing of Blackridge is touched.</summary>
    public static partial class CharacterBuild
    {
        static readonly (string name, string[] bodies)[] Wardrobes =
        {
            ("gala", new[] { "Dead_Guest_1", "Dead_Lady_1", "Dead_Guest_2", "Dead_Waiter", "Dead_Lady_2", "Dead_Musician", "Dead_Waiter" }), ("garden", new[] { "Dead_Gardener", "Dead_Coat", "Undead_Groundsman" }), ("staff", new[] { "Dead_Clerk", "Dead_Secretary", "Dead_Coat" }),
            ("hazmat", new[] { "Dead_Suit_1", "Dead_Suit_2", "Undead_Orderly" }), ("night", new[] { "Dead_Night_1", "Dead_Night_2", "Undead_Nurse" })
        };
        static readonly string[] Kinds = { "detail", "burster", "wailer", "butler", "gardener", "general" };

        [MenuItem("Hardscope/Characters/White House")]
        public static void House()
        {
            Textures(); foreach (var f in Directory.GetFiles(Src + "/Bodies", "Dead_*.hsb")) Body(f); foreach (var k in Kinds) ClipFile($"{Src}/Clips/{k}.hsb");
            foreach (var (name, bodies) in Wardrobes) { var path = $"{Dir}/Resources/Wardrobe_{name}.asset"; var w = AssetDatabase.LoadAssetAtPath<Wardrobe>(path); if (!w) { w = ScriptableObject.CreateInstance<Wardrobe>(); AssetDatabase.CreateAsset(w, path); } w.bodies = Load(bodies); if (w.bodies.Length != bodies.Length) Debug.LogError($"wardrobe {name}: a body is missing"); EditorUtility.SetDirty(w); }
            Body(Src + "/Bodies/GoodBoy.hsb"); ClipFile(Src + "/Clips/goodboy.hsb"); HousePrefabs();
        }

        /// <summary>After a pose or a shape has changed: textures and bodies stay as they are.</summary>
        [MenuItem("Hardscope/Characters/White House, clips and prefabs")]
        public static void HouseMoves() { foreach (var k in Kinds) ClipFile($"{Src}/Clips/{k}.hsb"); HousePrefabs(); }

        [MenuItem("Hardscope/Characters/White House, prefabs only")]
        public static void HousePrefabs()
        {
            var things = new HsbFile(Src + "/HouseThings.hsb"); var look = Material("HouseThings", Dir + "/Bodies/HouseThings"); var fire = FireCoat();
            MeshRenderer Hang(string mesh, Transform on, Vector3 at, Quaternion turn, string name = null)
            {
                var path = $"{Dir}/Bodies/HouseThings/SM_{mesh}.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (!m) { m = new Mesh { name = "SM_" + mesh }; AssetDatabase.CreateAsset(m, path); } m.Clear(); Static(things, mesh + ".", m); EditorUtility.SetDirty(m);
                var go = new GameObject(name ?? mesh); go.transform.SetParent(on, false); go.transform.SetLocalPositionAndRotation(at, turn); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = look; return r;
            }
            Special(UndeadKind.Detail, "Dead_Detail", 1.10f, 1.5f, true, new Color(0.80f, 0.29f, 0.035f), (so, b, j) => Set(so, "armour", new Object[] { Hang("vest_front", b[(int)Bone.Spine2], default, Quaternion.identity), Hang("vest_left", b[(int)Bone.Spine1], default, Quaternion.identity), Hang("vest_belly", b[(int)Bone.Spine], default, Quaternion.identity), Hang("vest_right", b[(int)Bone.Spine1], default, Quaternion.identity), Hang("vest_back", b[(int)Bone.Spine2], default, Quaternion.identity) }));
            Special(UndeadKind.Burster, "Dead_Burster", 1.07f, 1.8f, true, new Color(0.42f, 0.72f, 0.06f), (so, b, j) => so.FindProperty("inside").colorValue = new Color(0.62f, 1.10f, 0.10f));
            Special(UndeadKind.Wailer, "Dead_Wailer", 1.08f, 0.8f, true, new Color(0.66f, 0.86f, 1.05f), null);
            Special(UndeadKind.Butler, "Dead_Butler", 1.33f, 2.4f, false, new Color(0.80f, 0.29f, 0.035f), (so, b, j) =>
            {
                GardenTools.Frame(j, false, out var f, out var p, out _); GardenTools.Frame(j, true, out var fl, out _, out var al); var bell = GardenTools.Fist(j, true);
                Things(so, ("tray", Hang("tray", b[(int)Bone.R_Hand], f * 0.33f + p * 0.022f, Quaternion.LookRotation(p, f)).transform, "", false), ("bell", Hang("bell", b[(int)Bone.L_Hand], bell - al * 0.03f, Quaternion.LookRotation(fl, al)).transform, "bell", false));
            });
            Special(UndeadKind.Gardener, "Dead_GardenerBoss", 1.33f, 3f, false, new Color(0.80f, 0.29f, 0.035f), (so, b, j) =>
            {
                GardenTools.Frame(j, false, out var f, out _, out var a); var s = Hang("shears_a", b[(int)Bone.R_Hand], GardenTools.Fist(j, false), Quaternion.LookRotation(a, f), "shears"); var h = Hang("shears_b", s.transform, new Vector3(0, 0, 0.72f), Quaternion.Euler(0, 9, 0)); so.FindProperty("half").objectReferenceValue = h.transform; so.FindProperty("fistLeft").boolValue = so.FindProperty("fistRight").boolValue = true;
                Things(so, ("shears", s.transform, "", false), ("sack", Hang("sack", b[0].parent, new Vector3(-0.4f, 0.8f, -0.2f), Quaternion.identity).transform, "", false));
            });
            Special(UndeadKind.General, "Dead_General", 1.38f, 2.8f, false, new Color(1.5f, 0.42f, 0.05f), (so, b, j) =>
            {
                GardenTools.Frame(j, false, out var f, out _, out var a); GardenTools.Frame(j, true, out var fl, out _, out var al); so.FindProperty("fistRight").boolValue = true; so.FindProperty("coat").objectReferenceValue = fire; so.FindProperty("inside").colorValue = new Color(1.5f, 0.42f, 0.05f);
                Things(so, ("sabre", Hang("sabre", b[(int)Bone.R_Hand], GardenTools.Fist(j, false), Quaternion.LookRotation(a, f)).transform, "", false), ("standard", Hang("standard", b[(int)Bone.L_Hand], GardenTools.Fist(j, true), Quaternion.LookRotation(al, fl)).transform, "plant", true));
            });
            GoodBoy(); AssetDatabase.SaveAssets();
        }
        /// <summary>The friendly dog: made like the hound, with a class, clips and a coat of his own.</summary>
        static void GoodBoy()
        {
            var body = Load(new[] { "GoodBoy" })[0]; Make<DogBody>("Undead_GoodBoy", new[] { body }, "GoodboyClips", 0.8f, (so, root) =>
            {
                Transform T(string n) => root.GetComponentsInChildren<Transform>().First(t => t.name == n); so.FindProperty("body").objectReferenceValue = body; so.FindProperty("head").objectReferenceValue = T("Head"); so.FindProperty("chest").objectReferenceValue = T("Spine2"); so.FindProperty("neck").objectReferenceValue = T("Neck1"); so.FindProperty("embers").colorValue = Color.black;
            }, new HsbFile(Src + "/Bodies/GoodBoy.hsb").Head.bones);
        }

        /// <summary>One prefab: body, height against its natural one, weight, whether limbs come off, the light of its eyes, and what is special.</summary>
        static void Special(UndeadKind kind, string body, float size, float mass, bool limbs, Color eyes, System.Action<SerializedObject, Transform[], Vector3[]> extra)
        {
            var b = Load(new[] { body }); var clips = kind.ToString(); Make<SpecialBody>("Undead_" + kind, b, clips + "Clips", mass, (so, root) =>
            {
                Set(so, "bodies", b); so.FindProperty("kind").enumValueIndex = (int)kind; so.FindProperty("size").vector2Value = kind >= UndeadKind.Butler ? new Vector2(size, size) : new Vector2(size * 0.98f, size * 1.02f); so.FindProperty("eyes").colorValue = eyes; so.FindProperty("canLoseLimbs").boolValue = limbs;
                var tall = b[0].scale * size; var lod = root.GetComponent<LODGroup>(); lod.localReferencePoint = Vector3.up * (0.9f * tall); lod.size = 1.9f * tall; extra?.Invoke(so, root.GetComponentInChildren<BodyRig>().bones, b[0].joints);
                // Hand things are small: they go with the body's last mesh.
            });
        }
        /// <summary>What it carries, by the names the bosses ask for.</summary>
        static void Things(SerializedObject so, params (string name, Transform at, string during, bool untilHit)[] things)
        {
            var p = so.FindProperty("things"); p.arraySize = things.Length; for (var i = 0; i < things.Length; i++) { var e = p.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = things[i].name; e.FindPropertyRelative("at").objectReferenceValue = things[i].at; e.FindPropertyRelative("during").stringValue = things[i].during; e.FindPropertyRelative("untilHit").boolValue = things[i].untilHit; things[i].at.gameObject.SetActive(things[i].during == ""); }
        }
        static Material FireCoat()
        {
            var path = Dir + "/Bodies/Dead_General/M_FireCoat.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); var shader = Shader.Find("Hardscope/FireCoat"); if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); } m.shader = shader; m.SetTexture("_GrimeMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Shaders/T_Grime.png")); foreach (var c in new[] { "_Hot", "_Cool" }) m.SetColor(c, shader.GetPropertyDefaultVectorValue(shader.FindPropertyIndex(c))); m.renderQueue = 3000; EditorUtility.SetDirty(m); return m;
        }
    }
}
