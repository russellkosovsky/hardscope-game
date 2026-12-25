using UnityEngine;

namespace Hardscope
{
    /// <summary>What dread and weather draw with and nobody has placed in the scene. Written by DreadBuilder to Resources/Zm/DreadKit.</summary>
    public class DreadKit : ScriptableObject
    {
        public Mesh cards, flakes, grains; public Material breath, snow, sand, haze;
        /// <summary>Tests put one from a bundle here before the map loads.</summary>
        public static DreadKit Test; public static DreadKit Get() => Test ? Test : Resources.Load<DreadKit>("Zm/DreadKit");
    }
}
