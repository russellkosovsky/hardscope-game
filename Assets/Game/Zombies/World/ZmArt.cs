using UnityEngine;

namespace Hardscope
{
    /// <summary>Finds the mode's models (Resources/Zm/...). A missing one becomes a plain box of the right size, so logic never waits for art.</summary>
    public static class ZmArt
    {
        /// <summary>Not kept in a list of our own: Unity finds a loaded one again at once, and a list would hold 139 MB of textures through the menus.</summary>
        public static GameObject Find(string id) => Load<GameObject>(id);
        /// <summary>-hsArt file: what is in this bundle (FxBundle.Art) wins, to look at new pieces in the finished game without a build.</summary>
        static T Load<T>(string id) where T : Object
        {
            if (!_asked) { _asked = true; var a = System.Environment.GetCommandLineArgs(); var i = System.Array.IndexOf(a, "-hsArt"); if (i >= 0 && i + 1 < a.Length) _new = AssetBundle.LoadFromFile(a[i + 1]); }
            var it = _new ? _new.LoadAsset<T>(id) : null; return it ? it : Resources.Load<T>("Zm/" + id);
        }
        static AssetBundle _new; static bool _asked;

        /// <summary>Material assets, never Shader.Find: a build only contains shaders and variants that some asset uses.</summary>
        public static Material Material(string id) => Load<Material>("M_" + id);
        public static Material Tinted(Color c) => new(Material("Plain")) { color = c };

        public static GameObject Spawn(string id, Transform parent, Vector3 fallbackSize, Color? colour = null)
        {
            var prefab = Find(id); if (prefab) { var g = Object.Instantiate(prefab, parent, false); g.name = id; return g; }
            var root = new GameObject(id); root.transform.SetParent(parent, false); var box = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(box.GetComponent<Collider>()); box.transform.SetParent(root.transform, false);
            box.transform.localScale = fallbackSize; box.transform.localPosition = fallbackSize.y > 0.4f ? new Vector3(0, fallbackSize.y / 2f, 0) : Vector3.zero;
            box.GetComponent<Renderer>().sharedMaterial = Tinted(colour ?? new Color(0.42f, 0.31f, 0.2f));
            return root;
        }
    }
}
