using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{

    public static class Surface
    {
        static readonly Dictionary<Collider, SurfaceType> Cache = new();

        public static SurfaceType Of(Collider c)
        {
            if (!c) return SurfaceType.Concrete;
            if (Cache.TryGetValue(c, out var s)) return s;
            var tag = c.GetComponentInParent<SurfaceTag>();
            if (tag) s = tag.type;
            else if (c.sharedMaterial && c.sharedMaterial.name is var n && n.StartsWith("S_") && System.Enum.TryParse(n.Substring(2).Split(' ')[0], out SurfaceType p)) { s = p; if (n.Contains(" packed")) Packed.Add(c); }
            else if (c.GetComponent<Hitbox>()) s = SurfaceType.Flesh;
            return Cache[c] = s;
        }

        /// <summary>A box or pallet full of goods sounds and bursts like cloth or card but stops bullets like wood: PhysicsMaterial "S_Fabric packed".</summary>
        static readonly HashSet<Collider> Packed = new();
        public static float Resistance(Collider c, SurfaceType s) => Packed.Contains(c) ? Mathf.Max(1, Resistance(s)) : Resistance(s);

        /// <summary>How many times harder than wood this is to shoot through. Infinity means never.</summary>
        public static float Resistance(SurfaceType s) => s switch
        {
            SurfaceType.Glass or SurfaceType.Fabric or SurfaceType.Water => 0.2f,
            SurfaceType.Wood => 1f,
            SurfaceType.Plaster => 0.7f,
            SurfaceType.Metal => 6f,
            SurfaceType.Tile or SurfaceType.Brick => 3.5f,
            SurfaceType.Concrete => 5f,
            SurfaceType.Flesh => 0.5f,
            _ => float.PositiveInfinity
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Forget(default); SceneManager.sceneUnloaded -= Forget; SceneManager.sceneUnloaded += Forget; }
        static void Forget(Scene _) { Cache.Clear(); Packed.Clear(); }   // every map has colliders of its own
    }
}
