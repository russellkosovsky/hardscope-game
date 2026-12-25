using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>The six power-ups: the models from Tools/zombies/art.sh, each in its own light (Zombies/Shaders/PowerUp*.shader). They must be seen from the other end of the yard, known by their shape and found by their colour.</summary>
    public static class BuildZmPowerUps
    {
        const string Art = "Assets/Game/Zombies/Art", Out = "Assets/Game/Zombies/Resources/Zm";

        [MenuItem("Hardscope/Zombies/Build Power-ups")]
        public static void Build()
        {
            foreach (ZmPowerUp p in System.Enum.GetValues(typeof(ZmPowerUp))) One(p); AssetDatabase.SaveAssets(); Debug.Log("[HS] power-ups built");
        }

        static void One(ZmPowerUp p)
        {
            var name = "PowerUp_" + p; var own = ZmPowerUps.Lights[(int)p]; var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/{name}/SM_{name}.fbx"); if (!model) { Debug.LogError("[HS] no model " + name); return; }
            var root = new GameObject(name); var body = Object.Instantiate(model, root.transform); body.name = "Body"; foreach (var f in body.GetComponentsInChildren<MeshFilter>().ToArray())
            {
                f.GetComponent<MeshRenderer>().sharedMaterial = Look(name, own); Quiet(f.gameObject); var rim = Part(f.transform, "Rim", Rim(name, f.sharedMesh), Paint(name + "_Rim", "PowerUpRim", own * 1.15f)); rim.localRotation = Quaternion.identity;
            }
            if (p == ZmPowerUp.Deathblow) body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * body.transform.localRotation;     // the skull came looking the other way
            Part(root.transform, "Beam", Sheet(), Paint(name + "_Beam", "PowerUpBeam", own)); Part(root.transform, "Pool", Box(), Paint(name + "_Pool", "PowerUpPool", own));
            // The lamp shines down from below the model: inside it, it would burn whatever hangs a finger's breadth away.
            var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0f, -0.25f, 0f); l.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); l.type = LightType.Spot; l.spotAngle = 150f; l.innerSpotAngle = 50f; l.color = own; l.intensity = 5f; l.range = 5f; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
            PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{name}.prefab"); Object.DestroyImmediate(root);
        }

        static void Quiet(GameObject g) { var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; }
        static Transform Part(Transform to, string name, Mesh mesh, Material look) { var g = new GameObject(name); g.transform.SetParent(to, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = look; Quiet(g); return g.transform; }

        /// <summary>A clean material: what an older shader left behind does not stay in the file.</summary>
        static Material Paint(string name, string shader, Color own)
        {
            var dir = Art + "/" + string.Join("_", name.Split('_').Take(2)); var path = $"{dir}/M_{name}.mat"; var fresh = new Material(Shader.Find("Hardscope/Zombies/" + shader)); fresh.SetColor("_Own", own);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { AssetDatabase.CreateAsset(fresh, path); return fresh; } fresh.name = m.name; EditorUtility.CopySerialized(fresh, m); Object.DestroyImmediate(fresh); EditorUtility.SetDirty(m); return m;
        }
        static Material Look(string name, Color own)
        {
            var m = Paint(name, "PowerUp", own); var d = $"{Art}/{name}/T_{name}"; m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(d + "_BC.jpg")); m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(d + "_N.png")); m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(d + "_MAS.png")); return m;
        }

        static Mesh Save(string path, Mesh fresh)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!); fresh.name = Path.GetFileNameWithoutExtension(path); var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (!old) { AssetDatabase.CreateAsset(fresh, path); return fresh; }
            EditorUtility.CopySerialized(fresh, old); Object.DestroyImmediate(fresh); EditorUtility.SetDirty(old); return old;
        }
        /// <summary>The same shape with one normal per point: the line round it must not tear where the paint has a seam or the shape an edge.</summary>
        static Mesh Rim(string name, Mesh from)
        {
            var v = from.vertices; var t = from.triangles; var at = new Dictionary<Vector3Int, int>(); var p = new List<Vector3>(); var n = new List<Vector3>(); var of = new int[v.Length];
            for (var i = 0; i < v.Length; i++) { var key = Vector3Int.RoundToInt(v[i] * 10000f); if (!at.TryGetValue(key, out of[i])) { of[i] = at[key] = p.Count; p.Add(v[i]); n.Add(Vector3.zero); } }
            var faces = new List<int>();
            for (var i = 0; i < t.Length; i += 3)
            {
                int a = of[t[i]], b = of[t[i + 1]], c = of[t[i + 2]]; if (a == b || b == c || a == c) continue; faces.Add(a); faces.Add(b); faces.Add(c); var face = Vector3.Cross(p[b] - p[a], p[c] - p[a]).normalized;
                n[a] += face * Vector3.Angle(p[b] - p[a], p[c] - p[a]); n[b] += face * Vector3.Angle(p[a] - p[b], p[c] - p[b]); n[c] += face * Vector3.Angle(p[a] - p[c], p[b] - p[c]);
            }
            var m = new Mesh { indexFormat = p.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(p); m.SetNormals(n.Select(x => x.normalized).ToList()); m.SetTriangles(faces, 0); m.RecalculateBounds(); MeshUtility.Optimize(m); return Save($"{Art}/{name}/SM_{name}_Rim.asset", m);
        }
        const float Ground = -0.95f, Top = 3.4f;
        /// <summary>Upright, to be turned to the viewer by the shader. Its bounds are those of all the directions it can take.</summary>
        static Mesh Sheet()
        {
            var m = new Mesh { vertices = new[] { new Vector3(-0.9f, Ground), new Vector3(-0.9f, Top), new Vector3(0.9f, Top), new Vector3(0.9f, Ground) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.bounds = new Bounds(new Vector3(0f, (Ground + Top) / 2f, 0f), new Vector3(1.8f, Top - Ground, 1.8f)); return Save(Art + "/PowerUpLight/SM_PowerUpBeam.asset", m);
        }
        static Mesh Box()
        {
            var s = new Vector3(1.6f, 0.7f, 1.6f); var c = new Vector3(0f, Ground, 0f); var v = new Vector3[8]; for (var i = 0; i < 8; i++) v[i] = c + Vector3.Scale(s, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1));
            return Save(Art + "/PowerUpLight/SM_PowerUpPool.asset", new Mesh { vertices = v, triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 } });
        }
    }
}
