using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Panes that break. The effects module finds them by themselves on every map (a collider of glass with a flat sheet in it) and installs itself here. Bullets reach a pane as damage, like a barrel (IDamageable), blasts through
    /// GameEvents.Exploded; this is for whatever else runs into one. Without the module glass is a wall that bullets pass.
    /// </summary>
    public interface IGlass
    {
        /// <summary>A blade, a grenade, a body meets this collider at that speed (metres a second); weight 1 is a grenade. True: it was a pane, and it is out of the way now: go on.</summary>
        bool Strike(Collider c, Vector3 point, Vector3 velocity, float weight, Actor by);
        /// <summary>True while this is a pane that stands and can be seen through: clean glass, not yet crazed.</summary>
        bool Clear(Collider c);

        // ---- with other people playing
        /// <summary>How many panes this map has. They are numbered from 0 by their place, so that a number means the same pane on every Mac.</summary>
        int Count { get; }
        bool Broken(int pane);
        /// <summary>The pane whose middle is nearest to this place, -1 without any.</summary>
        int Nearest(Vector3 at);
        /// <summary>Somebody else has broken it. push: the way it was hit; force: as PaneEvent has it. quietly: it was gone before this Mac came. Nothing happens to one that is broken already.</summary>
        void Break(int pane, Vector3 at, Vector3 push, float force, Actor by, bool quietly);
    }

    /// <summary>A pane gives way. Force: metres a second, below 0 for a blast.</summary>
    public struct PaneEvent { public int Pane; public Vector3 At, Push; public float Force; public Actor By; }

    public static class Glass
    {
        public static IGlass Current;
        /// <summary>May this Mac break glass in the name of this actor (null: the world)? If not, bullets still leave holes and cracks, and the pane waits for the word of the Mac that may. Null when nobody else is playing.</summary>
        public static System.Func<Actor, bool> Mine;
        /// <summary>Raised for every pane this Mac has broken by itself. Null when nobody else is playing.</summary>
        public static System.Action<PaneEvent> Broke;
        /// <summary>A ray that goes through clean window panes, as a look does, and stops at everything else in the mask.</summary>
        public static bool Look(Vector3 from, Vector3 way, float far, int mask, out RaycastHit hit)
        {
            for (var panes = 0; ; panes++)
            {
                if (!Physics.Raycast(from, way, out hit, far, mask, QueryTriggerInteraction.Ignore)) return false; if (panes > 3 || Current == null || !Current.Clear(hit.collider)) return true;
                far -= hit.distance + 0.03f; from = hit.point + way * 0.03f; if (far <= 0f) { hit = default; return false; }
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Current = null; Mine = null; Broke = null; }
    }
}
