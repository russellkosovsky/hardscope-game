using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>A way that only the secret opens: the blast door before the Forge and the wall of 1814. The leaf is what the map has put under the marker. Shuts out feet and paths until then.</summary>
    public class QuestDoor : MonoBehaviour
    {
        public bool IsOpen { get; private set; } public QuestMark At { get; private set; } string _zones; readonly System.Collections.Generic.List<Transform> _leaf = new(); GameObject _block; Vector3 _size; bool _sinks;

        public static QuestDoor Make(ZmSecret s, QuestMark m, bool sinks, string zones)
        {
            var t = s.Put(m, m.Id); var d = t.gameObject.AddComponent<QuestDoor>(); d.At = m; d._sinks = sinks; d._zones = string.IsNullOrEmpty(m.Zone) ? zones : m.Zone; d._size = m.Real ? new Vector3(Mathf.Max(1.2f, m.Size.x), Mathf.Max(2f, m.Size.y), Mathf.Max(0.3f, m.Size.z)) : new Vector3(1.6f, 2.2f, 0.3f);
            if (m.Real) foreach (Transform c in m.Of) d._leaf.Add(c); if (d._leaf.Count == 0) d._leaf.Add(QuestArt.Block(t, "Leaf", PrimitiveType.Cube, new Vector3(0, d._size.y / 2f, 0), d._size, sinks ? new Color(0.3f, 0.14f, 0.1f) : new Color(0.24f, 0.25f, 0.24f)));
            d._block = new GameObject("Block") { layer = Layers.PlayerClip }; d._block.transform.SetParent(t, false); var b = d._block.AddComponent<BoxCollider>(); b.center = new Vector3(0, d._size.y / 2f, 0); b.size = d._size; var o = d._block.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Box; o.center = b.center; o.size = new Vector3(d._size.x + 0.4f, d._size.y, Mathf.Max(0.5f, d._size.z)); o.carving = true; return d;
        }

        /// <summary>Slides aside or sinks, heavy and slow. What was shut in behind it belongs to the house from now on.</summary>
        public void Open(float seconds)
        {
            if (IsOpen) return; IsOpen = true; _block.SetActive(false); foreach (var l in _leaf) foreach (var c in l.GetComponentsInChildren<Collider>()) c.enabled = false; if (!string.IsNullOrEmpty(_zones)) ZombiesMode.Current.Zones.Open(_zones); StartCoroutine(Move(seconds));
        }
        IEnumerator Move(float seconds)
        {
            var home = _leaf.ConvertAll(l => l.position); var mid = transform.position + Vector3.up; GameEvents.RaiseNoise(new NoiseEvent { Position = mid, Radius = 40f });
            for (var t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                var u = t * t * (3f - 2f * t); for (var i = 0; i < _leaf.Count; i++) { var side = _leaf.Count == 1 ? 1f : transform.InverseTransformPoint(home[i]).x >= 0f ? 1f : -1f; _leaf[i].position = home[i] + (_sinks ? Vector3.down * (_size.y + 0.1f) : transform.right * (side * _size.x * (_leaf.Count == 1 ? 1.02f : 0.52f))) * u + (_sinks ? transform.right * (0.006f * Mathf.Sin(t * 190f)) : Vector3.zero); }
                if (Random.value < Time.deltaTime * 9f) Services.Vfx.Dust(_sinks ? SurfaceType.Brick : SurfaceType.Metal, transform.TransformPoint(Random.Range(-0.5f, 0.5f) * _size.x, _sinks ? 0.1f : _size.y, 0.2f), _sinks ? Vector3.up : Vector3.down, 2.5f); yield return null;
            }
            foreach (var l in _leaf) if (_sinks) l.gameObject.SetActive(false); Services.Vfx.Shake(mid, 0.5f, 14f);
        }
    }
}
