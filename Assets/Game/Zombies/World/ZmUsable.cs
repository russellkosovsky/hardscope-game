using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Base of everything the player can use in Zombies: a trigger box on Layers.Interact with a price tag.</summary>
    public abstract class ZmUsable : MonoBehaviour, IInteractable
    {
        protected ZombiesMode Mode => ZombiesMode.Current;
        public abstract string Prompt(Actor user);
        public virtual float HoldSeconds => 0f;
        public virtual bool RepeatWhileHeld => false;
        public abstract void Interact(Actor user);
        /// <summary>A guest only asks: the host does it, and what comes of it comes back over the wire.</summary>
        void IInteractable.Interact(Actor user) { if (Online.Guest && Mode && Mode.Wire is { } w) Ask(w); else Interact(user); }
        protected virtual void Ask(IZmWire w) => w.Use(this);
        /// <summary>Guest: the host has done something with it. Only what is seen and heard; money, guns and tonics come by themselves.</summary>
        internal virtual void Heard(ZmStep step, ZmPerson who, string detail, int number) { }
        /// <summary>Host: says once more how it stands, for somebody who has come in late. Nothing when it is as it was in the beginning.</summary>
        internal virtual void Retell(IZmWire w) { }
        /// <summary>How it stands in a few letters, to lay two Macs side by side; null: nothing to say.</summary>
        internal virtual string Stands => null;

        /// <summary>Makes the use area on this object: centre and size in local space.</summary>
        protected BoxCollider UseArea(Vector3 centre, Vector3 size)
        {
            gameObject.layer = Layers.Interact; var b = gameObject.AddComponent<BoxCollider>(); b.isTrigger = true; b.center = centre; b.size = size; return b;
        }

        /// <summary>Puts a new object of this type at a marker, under the mode's world root.</summary>
        protected static T Make<T>(MapMarker m, string name) where T : ZmUsable
        {
            var go = new GameObject(name); go.transform.SetParent(ZombiesMode.Current.WorldRoot, false); go.transform.SetPositionAndRotation(m.transform.position, m.transform.rotation); return go.AddComponent<T>();
        }

        /// <summary>Same, for machines that stand against a wall: the marker is the centre of the footprint, the object's origin goes to its back edge.</summary>
        protected static T MakeAtWall<T>(MapMarker m, string name) where T : ZmUsable { var t = Make<T>(m, name); t.transform.position -= m.transform.forward * (m.size.z / 2f); return t; }

        protected static GameObject Solid(Transform parent, Vector3 centre, Vector3 size)
        {
            var g = new GameObject("Solid") { layer = Layers.Default }; g.transform.SetParent(parent, false); var b = g.AddComponent<BoxCollider>(); b.center = centre; b.size = size;
            var o = g.AddComponent<UnityEngine.AI.NavMeshObstacle>(); o.shape = UnityEngine.AI.NavMeshObstacleShape.Box; o.center = centre; o.size = size; o.carving = true; o.carveOnlyStationary = true; return g;
        }

        /// <summary>Seconds from the throw of the breaker until there is current at this place.</summary>
        protected float Current(Vector3 at) => Mode.TryGetComponent<ZmPowerGrid>(out var g) ? g.Delay(at) : 0f;
        protected static IEnumerator After(float seconds, System.Action then) { if (seconds > 0f) yield return new WaitForSeconds(seconds); then(); }

        /// <summary>"R-357, 900 points". Not in brackets: those stand around the key.</summary>
        protected static string Priced(string what, int cost) => $"{what}, {cost} points";
    }
}
