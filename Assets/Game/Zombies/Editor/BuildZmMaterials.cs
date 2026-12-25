using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>The material the mode needs from code, as assets, so their shaders and variants survive into a build.</summary>
    public static class BuildZmMaterials
    {
        const string Dir = "Assets/Game/Zombies/Resources/Zm";

        [MenuItem("Hardscope/Zombies/Build Materials")]
        public static void Build()
        {
            Directory.CreateDirectory(Dir); Make("M_Plain", "Universal Render Pipeline/Lit", new Color(0.42f, 0.31f, 0.2f)); AssetDatabase.SaveAssets(); Debug.Log("[HS] zombies materials built");
        }

        static void Make(string name, string shader, Color c)
        {
            var path = $"{Dir}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m);
        }
    }
}
