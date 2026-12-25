using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>The main object of a map's _Geometry.asset, its built meshes hang under it. It is here for its attribute: the file is written binary, half the size of the text Unity writes otherwise.</summary>
    [PreferBinarySerialization] public sealed class MapMeshes : ScriptableObject { }
}
