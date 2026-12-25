using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>Dev_Shaders: every map shader side by side under real lighting, for judging them and the looks.</summary>
    public static class ShaderBench
    {
        const string Dir = "Assets/Game/Rendering/Dev/Bench";
        [MenuItem("Hardscope/Dev/Build Shader Bench")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Dir); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Map").AddComponent<MapInfo>();
            Material S(string n) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Game/Environment/Surfaces/{n}/M_{n}.mat");
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(24, 215, 0); sun.color = new Color(1f, 0.84f, 0.64f); sun.intensity = 4.2f; sun.shadows = LightShadows.Soft; sun.lightmapBakeType = LightmapBakeType.Mixed; RenderSettings.sun = sun; RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Rendering/Dev/M_Sky.mat");
            var concrete = S("ConcreteWorn"); var iron = S("CorrugatedIron"); var plaster = S("PlasterPainted"); var brick = S("BrickRed");
            var dry = WorldMaterials.Make(Dir + "/M_Dry.mat", concrete, WorldMaterials.Mapping.Planar, 3); var wet = WorldMaterials.Make(Dir + "/M_Wet.mat", concrete, WorldMaterials.Mapping.Planar, 3).Wet(0.45f, 0.35f, 6); var blend = WorldMaterials.Make(Dir + "/M_Blend.mat", brick, WorldMaterials.Mapping.Planar, 2, plaster, m => { m.SetFloat("_BlendNoise", 1.6f); m.SetFloat("_BlendBias", 0.25f); m.SetFloat("_BlendNoiseMeters", 5); });
            var tri = WorldMaterials.Make(Dir + "/M_Tri.mat", concrete, WorldMaterials.Mapping.Triplanar, 1.5f); var worn = WorldMaterials.Make(Dir + "/M_Worn.mat", iron, WorldMaterials.Mapping.UV, 2, null, m => m.SetColor("_BaseColor", new Color(0.35f, 0.5f, 0.55f))).Worn(new Color(0.42f, 0.24f, 0.13f), 0.1f, 0.2f); var lamp = WorldMaterials.Make(Dir + "/M_Lamp.mat", plaster, tune: m => m.Glow(new Color(1f, 0.62f, 0.25f) * 14));
            Box("Dry", new Vector3(-12, -0.5f, 0), new Vector3(12, 1, 30), dry); Box("Wet", new Vector3(0, -0.5f, 0), new Vector3(12, 1, 30), wet); Box("Basin", new Vector3(15, -2f, 0), new Vector3(18, 1, 30), dry); Box("WallA", new Vector3(-6, 2.5f, 15), new Vector3(24, 6, 0.4f), blend); Box("Container", new Vector3(-2, 1.3f, 9), new Vector3(6, 2.6f, 2.4f), worn, 0.35f); Box("Post", new Vector3(3.6f, 1.6f, 5), new Vector3(0.25f, 3.2f, 0.25f), tri); Box("Bulb", new Vector3(3.6f, 3.3f, 5), Vector3.one * 0.25f, lamp);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere); ball.transform.position = new Vector3(-9, 1, 4); ball.transform.localScale = Vector3.one * 2; ball.GetComponent<Renderer>().sharedMaterial = tri; ball.isStatic = true;
            var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.position = new Vector3(3.6f, 3.0f, 4.8f); l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.25f); l.intensity = 14; l.range = 10; l.shadows = LightShadows.Soft; l.lightmapBakeType = LightmapBakeType.Realtime;
            var water = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer)); water.transform.position = new Vector3(6, -0.7f, -15); water.GetComponent<MeshFilter>().sharedMesh = Grid(18, 30, 30); water.GetComponent<MeshRenderer>().sharedMaterial = WorldMaterials.Water(Dir + "/M_Water.mat");
            var fence = GameObject.CreatePrimitive(PrimitiveType.Quad); fence.name = "Fence"; fence.transform.position = new Vector3(-10, 1.25f, 9); fence.transform.localScale = new Vector3(6, 2.5f, 1); var fm = WorldMaterials.Cutout(Dir + "/M_Fence.mat", FenceTexture()); fm.SetTextureScale("_BaseMap", new Vector2(24, 10)); fm.SetFloat("_Metallic", 0.8f); fm.SetFloat("_Smoothness", 0.4f); fence.GetComponent<Renderer>().sharedMaterial = fm;
            var haze = GameObject.CreatePrimitive(PrimitiveType.Quad); haze.name = "Haze"; haze.transform.position = new Vector3(-13, 1.2f, 8); haze.transform.localScale = new Vector3(3, 2.4f, 1); haze.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Haze(Dir + "/M_Haze.mat", 0.02f);
            var pv = new GameObject("ProbeVolume").AddComponent<ProbeVolume>(); pv.mode = ProbeVolume.Mode.Scene; var rp = new GameObject("Reflection").AddComponent<ReflectionProbe>(); rp.transform.position = new Vector3(0, 2, 0); rp.size = new Vector3(50, 16, 40); rp.mode = ReflectionProbeMode.Baked; rp.boxProjection = false;
            var v = new GameObject("Look").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Game/Rendering/Looks/Look_Drydock.asset");
            EditorSceneManager.SaveScene(scene, "Assets/Game/Rendering/Dev/Dev_Shaders.unity"); MapBake.Bake("draft"); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("[HS] Dev_Shaders built");
        }

        static void Box(string n, Vector3 c, Vector3 s, Material m, float wear = 0)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.position = c; g.transform.localScale = s; g.GetComponent<Renderer>().sharedMaterial = m; g.isStatic = true; if (wear <= 0) return;
            var mesh = Object.Instantiate(g.GetComponent<MeshFilter>().sharedMesh); mesh.colors = mesh.vertices.Select(p => new Color(1, p.y < 0 ? 0.35f : 0.75f, 1, 1)).ToArray(); mesh.uv = mesh.vertices.Select((p, i) => Mathf.Abs(mesh.normals[i].z) > 0.5f ? new Vector2(p.x * s.x, p.y * s.y) / 2 : Mathf.Abs(mesh.normals[i].x) > 0.5f ? new Vector2(p.z * s.z, p.y * s.y) / 2 : new Vector2(p.x * s.x, p.z * s.z) / 2).ToArray(); AssetDatabase.CreateAsset(mesh, $"{Dir}/{n}.asset"); g.GetComponent<MeshFilter>().sharedMesh = mesh;
        }
        static Mesh Grid(float w, float d, int n)
        {
            var m = new Mesh { name = "WaterGrid" }; var v = new Vector3[(n + 1) * (n + 1)]; var c = new Color[v.Length]; var t = new int[n * n * 6]; for (var i = 0; i < v.Length; i++) { int x = i % (n + 1), z = i / (n + 1); v[i] = new Vector3(w * x / n, 0, d * z / n); c[i] = new Color(Mathf.Clamp01(x / 2f), 1, 1, 1); }
            for (int z = 0, k = 0; z < n; z++) for (var x = 0; x < n; x++) { var a = z * (n + 1) + x; foreach (var o in new[] { a, a + n + 1, a + 1, a + 1, a + n + 1, a + n + 2 }) t[k++] = o; }
            m.vertices = v; m.colors = c; m.triangles = t; m.RecalculateNormals(); m.tangents = v.Select(_ => new Vector4(1, 0, 0, 1)).ToArray(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, Dir + "/WaterGrid.asset"); return m;
        }
        static Texture2D FenceTexture()
        {
            const int N = 128; var p = Dir + "/T_Fence_BC.png"; var t = new Texture2D(N, N); for (var y = 0; y < N; y++) for (var x = 0; x < N; x++) { float u = (x + 0.5f) / N, w = (y + 0.5f) / N, a = Mathf.Abs(Mathf.Repeat(u + w, 1) - 0.5f), b = Mathf.Abs(Mathf.Repeat(u - w, 1) - 0.5f), d = Mathf.Min(a, b); var g = 0.62f - d * 5; t.SetPixel(x, y, new Color(g, g, g * 1.02f, Mathf.Clamp01(1f - (d - 0.035f) * 24))); }
            System.IO.File.WriteAllBytes(p, t.EncodeToPNG()); AssetDatabase.ImportAsset(p); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        public static void All() { LookBuilder.Build(); Build(); }
    }
}
