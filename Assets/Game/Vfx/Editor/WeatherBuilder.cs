using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    public static partial class FxBuilder
    {
        static GameObject _rain;
        /// <summary>Prefab to drop into a map: Assets/Game/Vfx/Prefabs/P_Rain.prefab.</summary>
        static void Weather()
        {
            var drops = Mat("RainDrops", "Hardscope/Fx/Rain", m => { m.SetTexture("_Shapes", Tex("T_FxShapes")); m.SetColor("_Color", C(0.72f, 0.78f, 0.84f, 0.85f)); }); var splash = Mat("RainSplash", "Hardscope/Fx/Rain", m => { m.SetFloat("_Splash", 1); m.EnableKeyword("_SPLASH"); m.SetTexture("_Shapes", Tex("T_FxShapes")); m.SetColor("_Color", C(0.75f, 0.80f, 0.85f, 0.26f)); });
            var p = Root + "/Meshes/SM_RainField.asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, p); }
            const int N = 5200; var r = new System.Random(5); var v = new Vector3[N * 4]; var u = new Vector2[N * 4]; var t = new int[N * 6];
            for (var i = 0; i < N; i++) { var q = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()); for (var j = 0; j < 4; j++) { v[i * 4 + j] = q; u[i * 4 + j] = new Vector2(j & 1, j >> 1); } var b = i * 4; var o = i * 6; t[o] = b; t[o + 1] = b + 1; t[o + 2] = b + 2; t[o + 3] = b + 2; t[o + 4] = b + 1; t[o + 5] = b + 3; }
            mesh.Clear(); mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000); EditorUtility.SetDirty(mesh);
            var g = new GameObject("P_Rain"); var w = g.AddComponent<RainWeather>(); w.drops = drops; w.splashes = splash; w.quads = mesh; _rain = PrefabUtility.SaveAsPrefabAsset(g, Prefabs + "/P_Rain.prefab"); Object.DestroyImmediate(g);
        }
    }
}
