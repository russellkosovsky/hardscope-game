using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    public enum MarkerType
    {
        // Multiplayer
        SpawnAlpha, SpawnBravo, SpawnAny, Flag, Snipe, Cover, Lane, HeliPath,
        // Zombies
        ZmPlayerSpawn, ZmBarrier, ZmRiser, ZmHoundSpawn, ZmDoor, ZmWallBuy, ZmPerk, ZmBox, ZmPower, ZmForge, ZmTrap, ZmPowerLight,
        // Both
        IntroCamera,
        // Zombies, later (at the end, because scenes keep the number)
        ZmQuest, ZmBoss
    }

    /// <summary>
    /// A point of gameplay in a map. Maps contain only markers plus scenery; the mode spawns the working thing here.
    /// +Z is "forward": the way a spawn faces, the player's side of a barrier, out of a wall-buy, the front of a machine.
    ///   Flag: id A/B/C, radius.             Snipe/Cover: +Z is where to look/shoot.   Lane: patrol node, id = lane name.
    ///   ZmBarrier: id, zone it leads INTO; size = opening width/height/depth; zombies spawn on the -Z side at child markers or 6 m back.
    ///              Origin = bottom centre of the opening (the sill). Leave the opening empty: the mode adds planks and keeps the player in.
    ///   ZmDoor: id, cost, zones "a,b" it connects; its children are the door/debris meshes and blocking colliders to clear away.
    ///           Origin = floor centre of the doorway, size = doorway width/height/depth. Bake the NavMesh as if the children were not there
    ///           (NavMeshModifier with Ignore From Build on this marker): the mode blocks the way until it is bought.
    ///           param "" = bought from either side.  "power" = free, opens by itself when the power comes on.  "inside" = free, but only for someone standing on its +Z side.
    ///           "back" = costs its price from the front, free from the +Z side (the way home from where a "drop" leads).
    ///           "open" = no door at all, the two zones are simply joined: when one opens, so does the other.  "drop" = same, but only from the first zone to the second (a hole to jump down).
    ///   ZmRiser: zone, a spot of open ground.   ZmWallBuy: param = weapon id, or "frag".   ZmPerk: param = perk id.   ZmBox: param "start" for the first spot.
    ///   ZmQuest: a thing or a place of the map's secret; id = which (docs/WHITEHOUSE.md), param = what the step needs to know.   ZmBoss: where a boss enters; id = butler, gardener or general; radius = room to fight in.
    ///   ZmPower, ZmForge, ZmTrap (cost; size = trap volume).   ZmPowerLight: its lamps and glowing parts come on with the power; param = when and how it follows, see ZmPowerGrid.
    /// </summary>
    public class MapMarker : MonoBehaviour
    {
        public MarkerType type;
        public string id;
        public string zone;
        public string param;
        public int cost;
        public float radius = 1f;
        public Vector3 size = Vector3.one;

        static readonly List<MapMarker> Buffer = new();
        public static List<MapMarker> Find(MarkerType t)
        {
            Buffer.Clear();
            foreach (var m in FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude)) if (m.type == t) Buffer.Add(m);
            Buffer.Sort(ByName);
            var found = new List<MapMarker>(Buffer); Buffer.Clear(); return found;
        }

        /// <summary>Those with the same name by their place: Unity gives them in another order every time, and this one has to be the same on every Mac.</summary>
        static readonly System.Comparison<MapMarker> ByName = (a, b) =>
        {
            var n = string.CompareOrdinal(a.name, b.name); if (n != 0) return n; var p = a.transform.position; var q = b.transform.position;
            n = p.x.CompareTo(q.x); if (n == 0) n = p.z.CompareTo(q.z); return n != 0 ? n : p.y.CompareTo(q.y);
        };

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = type switch { MarkerType.SpawnAlpha => Color.cyan, MarkerType.SpawnBravo => Color.red, MarkerType.Snipe => Color.magenta, MarkerType.Cover => Color.yellow, MarkerType.ZmBarrier => new Color(1, .5f, 0), _ => Color.green };
            Gizmos.DrawWireCube(Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f)); Gizmos.DrawRay(Vector3.up * 0.9f, Vector3.forward);
        }
    }
}
