using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>All maps. One asset at Resources/MapCatalog.</summary>
    [CreateAssetMenu(menuName = "Hardscope/Map Catalog")]
    public class MapCatalog : ScriptableObject
    {
        public MapEntry[] maps = Array.Empty<MapEntry>();
        static MapCatalog _i;
        public static MapCatalog Instance => _i ? _i : _i = Resources.Load<MapCatalog>("MapCatalog");
    }
}
