using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A small thing that somebody has left behind (the key, a feather): it floats a hand's breadth over the floor in its own light and turns, until it is taken. It never goes away by itself.</summary>
    public class QuestPickup : MonoBehaviour
    {
        Transform _thing; Vector3 _at; public bool Taken { get; private set; }
        public static QuestPickup Make(string name, Transform root, Vector3 at, Color light, string say, Action<Transform> shape, Action take)
        {
            var g = new GameObject("Pickup " + name); g.transform.SetParent(root, false); g.transform.position = at; var p = g.AddComponent<QuestPickup>(); p._at = at; p._thing = new GameObject("Thing").transform; p._thing.SetParent(g.transform, false); p._thing.localPosition = Vector3.up * 0.75f;
            if (!QuestArt.Model(name, p._thing)) shape(p._thing); QuestArt.Lamp(g.transform, Vector3.up * 0.95f, light, 2.2f, 3.5f);
            QuestSpot.On(g.transform, "Take", new Vector3(0, 0.8f, 0), new Vector3(1.3f, 1.6f, 1.3f), () => p.Taken ? null : say, () => { p.Taken = true; take(); Destroy(g); }); return p;
        }
        void Update() { var t = Time.time; _thing.localPosition = Vector3.up * (0.78f + 0.05f * Mathf.Sin(t * 1.9f)); _thing.localRotation = Quaternion.Euler(0f, t * 55f, 0f); }
    }
}
