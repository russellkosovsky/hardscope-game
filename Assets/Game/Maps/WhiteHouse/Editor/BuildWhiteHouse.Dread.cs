using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>What moves, burns, drips and flickers in the ruin. The dressers put these into their rooms with D; the list is at the top of PROPS.md, the pieces are made by DreadBuilder.</summary>
    public static partial class BuildWhiteHouse
    {
        static readonly HashSet<string> _noDread = new();

        /// <summary>P_Dread_&lt;name&gt; from WhiteHouse/Dread. A piece that is not made yet is said once and left out, the build goes on. tall = metres, for what runs from the ceiling to the floor.</summary>
        static GameObject D(string name, float x, float y, float z, float yaw = 0, float scale = 1, float tall = 0)
        {
            var path = $"{Art}Dread/P_Dread_{name}.prefab"; if (!File.Exists(path)) { if (_noDread.Add(name)) Debug.LogWarning($"[HS] dread piece {name} is not made yet"); return null; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)); k.Adopt(g); g.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0)); g.transform.localScale = new Vector3(scale, tall > 0 ? tall : scale, scale);
            // A live shadow of a fire costs more than everything else of the ruin together (DreadCost), so walls and columns throw theirs in the lightmap; the piece brings the flicker.
            if (name == "BarrelFire") k.Lamp("Fire_Baked", new Vector3(x, y + 1.9f, z), new Color(1f, 0.50f, 0.20f), 9, 12, LightmapBakeType.Baked); return g;
        }
    }
}
