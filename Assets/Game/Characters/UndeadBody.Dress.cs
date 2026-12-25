using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Clothes of a zone: Resources/Wardrobe_gala and so on, loaded when somebody first asks.</summary>
    public partial class UndeadBody
    {
        static readonly System.Collections.Generic.Dictionary<string, Wardrobe> Sets = new(); Wardrobe _set; string _one;
        /// <summary>With the map they go: held here, the clothes of the White House (240 MB of pictures) stayed in memory on every other map and at the menu.</summary>
        static void Undress(Scene s) => Sets.Clear();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Bare() { Sets.Clear(); SceneManager.sceneUnloaded -= Undress; SceneManager.sceneUnloaded += Undress; }
        public override void Randomize(int seed, string clothes)
        {
            _set = null; string one = null; if (clothes != null && clothes.IndexOf('/') is var cut and > 0) { one = clothes[(cut + 1)..]; clothes = clothes[..cut]; } if (kind == UndeadKind.Walker && !string.IsNullOrEmpty(clothes) && (!Sets.TryGetValue(clothes, out _set) || !_set)) Sets[clothes] = _set = Resources.Load<Wardrobe>("Wardrobe_" + clothes);
            if (_set && _set.bodies.Length == 0) _set = null; _one = one; Randomize(seed); _set = null; _one = null;
        }
    }
}
