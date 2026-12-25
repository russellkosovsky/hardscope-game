using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// What somebody sees who comes to life in a place: six metres of free view ahead of the eye, and nothing solid within a metre.
    /// The match turns its spawns with this once, when it begins; the map checks say with the same words which markers look at a wall, and where they should look (MapSceneCheck, SpawnViews).
    /// </summary>
    public static class SpawnView
    {
        public const float Eye = 1.64f, Ahead = 6f, Around = 1f, Far = 16f; const float Head = 0.2f, Side = 18f;

        static float Free(PhysicsScene w, Vector3 eye, float yaw) => w.SphereCast(eye, Head, Quaternion.Euler(0, yaw, 0) * Vector3.forward, out var h, Far, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance + Head : Far;
        /// <summary>Metres of free view: straight ahead as wide as a head, and half as far a little to the left and to the right, so that a gap between two crates is no view.</summary>
        public static float Room(PhysicsScene w, Vector3 feet, float yaw)
        {
            var eye = feet + Vector3.up * Eye; var room = Free(w, eye, yaw); return room < 1f ? room : Mathf.Min(room, 2f * Mathf.Min(Free(w, eye, yaw - Side), Free(w, eye, yaw + Side)));
        }
        static readonly Collider[] One = new Collider[1];
        /// <summary>Nothing solid within a metre of the body, floor and low kerbs left out.</summary>
        public static bool Clear(PhysicsScene w, Vector3 feet, float around = Around) => w.OverlapSphere(feet + Vector3.up * (around + 0.12f), around, One, Layers.SightMask, QueryTriggerInteraction.Ignore) == 0;
        public static bool Good(PhysicsScene w, Vector3 feet, float yaw) => Room(w, feet, yaw) >= Ahead && Clear(w, feet);

        /// <summary>The way to look from here: the smallest turn that gives a good view, ten metres rather than six when it costs little. home: the way to the middle of the map, for places without a direction of their own. False when there is a wall everywhere.</summary>
        public static bool Best(PhysicsScene w, Vector3 feet, ref float yaw, Vector3? home = null)
        {
            if (home is { } h) { h.y = 0; yaw = h.sqrMagnitude > 0.01f ? Mathf.Round(Quaternion.LookRotation(h).eulerAngles.y) : 0f; }
            var from = yaw; var top = float.MinValue; for (var i = 0; i < 36; i++) { var turn = (i + 1) / 2 * (i % 2 == 0 ? 10f : -10f); var room = Room(w, feet, from + turn); if (room < Ahead + 0.5f) continue; var s = Mathf.Min(room, 10f) - Mathf.Abs(turn) / 6f; if (s > top) { top = s; yaw = Mathf.Repeat(from + turn, 360f); } }
            return top > float.MinValue;
        }

        /// <summary>Makes a spawn good: turned where it stands if that is enough, otherwise moved, three metres at most and on the same floor, to the place that costs least (a metre counts like 45 degrees). False when nothing helps.</summary>
        public static bool Mend(PhysicsScene w, ref Vector3 feet, ref float yaw)
        {
            if (Good(w, feet, yaw)) return true; var (home, look) = (feet, yaw); if (Clear(w, home) && Best(w, home, ref yaw)) return true;
            var least = float.MaxValue; yaw = look; for (var r = 0.25f; r <= 3f && r < least; r += 0.25f) for (var i = 0; i < 16; i++)
                {
                    if (!NavMesh.SamplePosition(home + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * r, out var h, 0.3f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - home.y) > 0.4f || !Clear(w, h.position) || NavMesh.Raycast(home, h.position, out _, NavMesh.AllAreas)) continue;
                    var there = look; if (Room(w, h.position, look) < Ahead && !Best(w, h.position, ref there)) continue; var cost = Vector3.Distance(home, h.position) + Mathf.Abs(Mathf.DeltaAngle(look, there)) / 45f; if (cost < least) { least = cost; feet = h.position; yaw = there; }
                }
            if (least < float.MaxValue) return true; Best(w, home, ref yaw); return false;
        }

        /// <summary>What is wrong with a spawn and what Mend makes of it, in words. Null when it is good as it stands.</summary>
        public static string Advice(PhysicsScene w, Vector3 feet, float yaw, out bool ok, out Vector3 at, out float look)
        {
            at = feet; look = yaw; ok = true; if (Good(w, feet, yaw)) return null; ok = Mend(w, ref at, ref look); var far = Vector3.Distance(feet, at);
            return $"at {feet:0.0} looks {yaw:0}: {Room(w, feet, yaw):0.0} m of view{(Clear(w, feet) ? "" : ", something within a metre")} -> {(ok ? "" : "NO GOOD PLACE NEAR, at best ")}{(far > 0.05f ? $"{far:0.0} m aside to {at:0.0}, " : "")}look {look:0} ({Room(w, at, look):0.0} m)";
        }
    }
}
