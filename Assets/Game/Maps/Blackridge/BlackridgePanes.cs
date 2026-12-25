using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The lit panes of the front (LitWindow) hang 3 mm before the real glass, which can be shot out. Where the glass is gone, its light goes too and the real room shows.
    /// The effects module makes one collider called GlassPane for every pane that can break and switches it off when it does; that is all this looks at, five times a second, once there is power.
    /// </summary>
    public class BlackridgePanes : MonoBehaviour
    {
        class Pane { public BoxCollider Glass; public Mesh Of; public int First; }
        readonly List<Pane> _whole = new(); readonly Dictionary<Mesh, Vector3[]> _points = new();

        void OnEnable() => GameEvents.MomentHappened += Heard;
        void OnDisable() => GameEvents.MomentHappened -= Heard;
        void OnDestroy() { foreach (var m in _points.Keys) Destroy(m); }
        void Heard(MomentEvent e) { if (e.Kind != WorldMoment.PowerBank) return; GameEvents.MomentHappened -= Heard; Pair(); InvokeRepeating(nameof(Look), 0.2f, 0.2f); }

        void Pair()
        {
            var glass = new List<BoxCollider>(); foreach (var b in FindObjectsByType<BoxCollider>(FindObjectsInactive.Include)) if (b.name == "GlassPane") glass.Add(b); if (glass.Count == 0) return;
            foreach (var f in GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.name != "Panes") continue; var m = f.mesh; var v = m.vertices; _points[m] = v;
                for (var i = 0; i + 3 < v.Length; i += 4) { var middle = f.transform.TransformPoint((v[i] + v[i + 2]) * 0.5f); foreach (var b in glass) { var d = b.transform.InverseTransformPoint(middle) - b.center; if (Mathf.Abs(d.x) > b.size.x * 0.5f || Mathf.Abs(d.y) > b.size.y * 0.5f || Mathf.Abs(d.z) > 0.04f) continue; _whole.Add(new Pane { Glass = b, Of = m, First = i }); break; } }
            }
        }
        void Look()
        {
            for (var i = _whole.Count - 1; i >= 0; i--) { var p = _whole[i]; if (p.Glass && p.Glass.enabled) continue; var v = _points[p.Of]; for (var k = 1; k < 4; k++) v[p.First + k] = v[p.First]; p.Of.SetVertices(v); _whole[i] = _whole[^1]; _whole.RemoveAt(_whole.Count - 1); }
        }
        /// <summary>Lit panes that still have their glass, for tests.</summary>
        public int Whole => _whole.Count;
    }
}
