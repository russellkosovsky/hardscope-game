using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>One step as a foot needs to know it: a tread of a flight, a kerb, the edge of a crate.</summary>
    public struct Tread
    {
        /// <summary>Level, towards the next higher step.</summary>
        public Vector3 Up;
        /// <summary>Height of this step in the world, metres up to the next, metres from edge to edge, and how far behind its own edge the point is that was asked for.</summary>
        public float Y, Rise, Depth, Into;
        /// <summary>Height of the ramp the body walks on, here, and how much it rises from step to step.</summary>
        public float Ramp, Per;
        /// <summary>0 is the first step above the floor, -1 the floor itself.</summary>
        public int Index, Last;
        public readonly bool Found => Depth > 0f;
        /// <summary>Felt with rays, not known from a table: what comes after it has to be felt again.</summary>
        public bool Felt;
        /// <summary>The step so far up the flight from this point (down: less than 0).</summary>
        public readonly Tread Along(float up)
        {
            var t = this; var at = Index + (Into + up) / Depth; t.Index = Mathf.Clamp(Mathf.FloorToInt(at), -1, Last); t.Into = (at - t.Index) * Depth; t.Y = Y + (t.Index - Index) * Rise; t.Ramp = Ramp + up / Depth * Per; return t;
        }
        /// <summary>Height of what is drawn so far from the point that was asked for.</summary>
        public readonly float Floor(Vector3 off) => Along(off.x * Up.x + off.z * Up.z).Y;
    }

    /// <summary>
    /// The steps of the maps are only drawn: one walks on a smooth ramp over them, and that ramp is all a ray finds. This tells where the treads are, from the ramp that was hit.
    /// The numbers are those of MapKit.Stairs, of the Ramp helpers of the maps and of the models drawn over them.
    /// Checked against the drawn meshes by TreadCheck. Not in here: the wooden flights of Outpost's towers, whose ramps are boxes; feet stand on the ramp there.
    /// </summary>
    public static class Treads
    {
        /// <summary>The ramp rises by Per for every step and is Ahead steps in front of the first edge where it starts.</summary>
        sealed class Flight { public float Foot, Rise, Per, Ahead; public int Count; }
        static readonly Dictionary<Collider, Flight> Known = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Known.Clear(); SceneManager.sceneUnloaded -= Forget; SceneManager.sceneUnloaded += Forget; }
        static void Forget(Scene s) => Known.Clear();

        /// <summary>The step under p, where the ray hit is on the ramp over it or close by. False for everything that is what it looks like.</summary>
        public static bool At(in RaycastHit hit, Vector3 p, out Tread t)
        {
            t = default; if (hit.normal.y > 0.97f || hit.normal.y < 0.6f) return false; if (!Known.TryGetValue(hit.collider, out var f)) Known[hit.collider] = f = Measure(hit.collider); if (f == null) return false;
            var n = hit.normal; var level = Mathf.Sqrt(n.x * n.x + n.z * n.z); var up = new Vector3(-n.x / level, 0f, -n.z / level); var slope = level / n.y;
            var ramp = hit.point.y + ((p.x - hit.point.x) * up.x + (p.z - hit.point.z) * up.z) * slope; var at = (ramp - f.Foot) / f.Per - f.Ahead; var i = Mathf.Clamp(Mathf.FloorToInt(at), -1, f.Count - 1); var depth = f.Per / slope;
            t = new Tread { Up = up, Y = f.Foot + (i + 1) * f.Rise, Rise = f.Rise, Depth = depth, Into = (at - i) * depth, Index = i, Last = f.Count - 1, Ramp = ramp, Per = f.Per }; return true;
        }

        static Flight Measure(Collider c)
        {
            var b = c.bounds; var foot = b.min.y; var rise = b.size.y; int n;
            var mesh = c is MeshCollider m && m.sharedMesh ? m.sharedMesh.name : ""; if (rise < 0.5f || !mesh.EndsWith("Ramp", System.StringComparison.Ordinal)) return null;
            if (mesh == "Ramp")     // open steel flights: the ramp begins 12 cm before the first edge and is at the top 5 cm early
            {
                n = Mathf.RoundToInt(rise / 0.2f); if (Mathf.Abs(rise - 3.4f) < 0.02f) n = 18; var run = Mathf.Max(b.size.x, b.size.z) - 0.12f; var step = run / n; var slope = rise / (run + 0.07f); return new Flight { Foot = foot, Rise = rise / n, Per = slope * step, Ahead = 0.12f / step, Count = n };
            }
            if (c.name.EndsWith("Ramp", System.StringComparison.Ordinal)) return new Flight { Foot = foot, Rise = rise / 23f, Per = rise * 54f / 23f / 55.4f, Ahead = 1.2f * 23f / 54f, Count = 23 };      // the theatre's curved pair
            n = Mathf.Max(1, Mathf.RoundToInt(rise / 0.18f)); return new Flight { Foot = foot, Rise = rise / n, Per = rise / (n + 0.3f), Ahead = 0.5f, Count = n };
        }
    }
}
