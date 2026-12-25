using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Gun and world share one picture (GunPass draws the gun through Local.Gun). What effects have to know about that.</summary>
    public static class GunPicture
    {
        /// <summary>Whether this camera gets the gun into its picture: the one beside the lens.</summary>
        public static bool Draws(Camera c) => Local.Gun && c != Local.Gun && c.transform.parent == Local.Gun.transform.parent;
        /// <summary>Room: lights of the player's own shots that the gun must not see. Own: what it sees in their place; as lights of the scene they are switched off. FxLights keeps both lists.</summary>
        public static readonly List<Light> Room = new(), Own = new();
        /// <summary>Lamps of the map that hang where the hands are just working, and the share of them that the hands get. A lamp put up to light a room from close by burns whatever is held into it. Whoever adds one takes it out again.</summary>
        public static readonly Dictionary<Light, float> Dim = new();
    }
}
