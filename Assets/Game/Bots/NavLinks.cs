using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Teaches the baked NavMesh what a player can do that walking cannot: jump a gap, vault low cover, climb a ledge up to 1.9 m, drop off an edge.
    /// Runs once when a map loads by feeling outward from every edge of the walkable area. Links a map brings itself are respected: only places without a quick way across get a new one.
    /// </summary>
    public static class NavLinks
    {
        const float MaxJump = 4.3f, MaxClimb = 1.95f, MaxDrop = 4.6f, Spacing = 2.2f; const int MaxLinks = 260;
        public struct Link { public Vector3 From, To; public bool BothWays; }
        public static readonly List<Link> All = new(); static readonly List<NavMeshLinkInstance> Live = new();

        public static void Build()
        {
            Clear(); var tri = NavMesh.CalculateTriangulation(); var verts = tri.vertices; var idx = tri.indices; if (idx.Length == 0) return;
            // Triangles do not share vertices between tiles, so match edges by position.
            var ids = new Dictionary<Vector3Int, int>(); var weld = new int[verts.Length]; for (var i = 0; i < verts.Length; i++) { var k = Vector3Int.RoundToInt(verts[i] * 20f); if (!ids.TryGetValue(k, out var n)) ids[k] = n = ids.Count; weld[i] = n; }
            var edges = new Dictionary<(int, int), (int a, int b, int c, int uses)>();
            for (var t = 0; t < idx.Length; t += 3) for (var e = 0; e < 3; e++) { int a = idx[t + e], b = idx[t + (e + 1) % 3], c = idx[t + (e + 2) % 3]; var key = weld[a] < weld[b] ? (weld[a], weld[b]) : (weld[b], weld[a]); edges[key] = edges.TryGetValue(key, out var old) ? (old.a, old.b, old.c, old.uses + 1) : (a, b, c, 1); }
            var path = new NavMeshPath(); var corners = new Vector3[32];
            foreach (var e in edges.Values)
            {
                if (e.uses != 1 || All.Count >= MaxLinks) continue; Vector3 a = verts[e.a], b = verts[e.b], along = b - a; var len = along.magnitude; if (len < 0.35f) continue;
                var outward = Vector3.Cross(Vector3.up, along).normalized; if (Vector3.Dot(outward, verts[e.c] - a) > 0) outward = -outward;
                var n = Mathf.Max(1, Mathf.FloorToInt(len / Spacing)); for (var i = 0; i < n; i++) Feel(Vector3.Lerp(a, b, (i + 0.5f) / n), outward, path, corners);
            }
            foreach (var l in All) Live.Add(NavMesh.AddLink(new NavMeshLinkData { startPosition = l.From, endPosition = l.To, bidirectional = l.BothWays, width = 0f, area = 0, agentTypeID = 0, costModifier = 3f + Vector3.Distance(l.From, l.To) * 1.2f + Mathf.Abs(l.To.y - l.From.y) }));
        }
        public static void Clear() { foreach (var l in Live) if (NavMesh.IsLinkValid(l)) NavMesh.RemoveLink(l); Live.Clear(); All.Clear(); }

        static bool Open(Vector3 a, Vector3 b, float height, float radius) { var d = b - a; return !Physics.SphereCast(a + Vector3.up * height, radius, d.normalized, out _, d.magnitude, Layers.MoveMask, QueryTriggerInteraction.Ignore); }
        /// <summary>The mesh also covers the floor inside closed containers. A cast that begins in there does not see the walls, and a link from there leads bots right through them.</summary>
        public static bool Solid(Vector3 p) => Physics.CheckCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.6f, 0.2f, Layers.MoveMask, QueryTriggerInteraction.Ignore);
        static void Feel(Vector3 p, Vector3 way, NavMeshPath path, Vector3[] corners)
        {
            if (!NavMesh.SamplePosition(p, out var s, 0.3f, NavMesh.AllAreas) || Solid(s.position)) return; p = s.position;
            for (var d = 1f; d <= MaxJump; d += 0.4f)
            {
                var q = p + way * d; if (!Open(p, new Vector3(q.x, p.y, q.z), 1.62f, 0.2f)) return; // a wall: nothing beyond it is reachable
                if (!Physics.Raycast(q + Vector3.up * 1.6f, Vector3.down, out var h, 1.6f + MaxDrop, Layers.MoveMask, QueryTriggerInteraction.Ignore)) continue;
                if (!NavMesh.SamplePosition(h.point, out s, 0.45f, NavMesh.AllAreas) || Mathf.Abs(s.position.y - h.point.y) > 0.35f) continue;
                var to = s.position; var rise = to.y - p.y; var flat = new Vector2(to.x - p.x, to.z - p.z).magnitude; if (flat < 0.7f || rise > MaxClimb || rise > 0.5f && flat > 2.6f || rise < -2.2f && flat > 3f) continue;
                if (rise > -0.5f && !Open(p, to, 1.35f, 0.2f) || rise <= -0.5f && !Open(new Vector3(to.x, p.y, to.z), to, 1f, 0.2f) || Physics.CheckCapsule(to + Vector3.up * 0.55f, to + Vector3.up * 1.6f, 0.28f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) continue;
                if (!NavMesh.Raycast(p, to, out _, NavMesh.AllAreas) || Walk(p, to, path, corners) < flat * 2f + 5f) return; // it is quicker to walk
                foreach (var l in All) if ((l.From - p).sqrMagnitude < 4f && (l.To - to).sqrMagnitude < 6f || l.BothWays && (l.From - to).sqrMagnitude < 4f && (l.To - p).sqrMagnitude < 6f) return;
                All.Add(new Link { From = p, To = to, BothWays = Mathf.Abs(rise) <= MaxClimb && flat < 2.6f || Mathf.Abs(rise) < 0.5f }); return;
            }
        }
        static float Walk(Vector3 a, Vector3 b, NavMeshPath path, Vector3[] corners)
        {
            if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return 999f; var n = path.GetCornersNonAlloc(corners); var l = 0f; for (var i = 1; i < n; i++) l += Vector3.Distance(corners[i - 1], corners[i]); return l;
        }
    }
}
