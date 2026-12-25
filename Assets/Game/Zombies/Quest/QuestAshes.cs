using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Ash with a glowing heart that leaves one who has fallen and flies in a curve to whatever feeds on it: the lantern, an eagle. Pooled.</summary>
    public class QuestAshes : MonoBehaviour
    {
        const float Seconds = 0.9f; static readonly Stack<QuestAshes> Free = new(); QuestFire _spark; TrailRenderer _trail; Vector3 _from, _bow; Func<Vector3> _to; Action _there; float _t;

        public static void Fly(Vector3 from, Func<Vector3> to, Color c, Action there)
        {
            QuestAshes a = null; while (Free.Count > 0 && !a) a = Free.Pop(); if (!a) { if (!ZombiesMode.Current) return; a = new GameObject("Ashes").AddComponent<QuestAshes>(); a.transform.SetParent(ZombiesMode.Current.WorldRoot, false); a.Build(); }
            a._from = from; a._to = to; a._there = there; a._t = 0f; var way = to() - from; a._bow = Vector3.up * (0.7f + way.magnitude * 0.12f) + Vector3.Cross(Vector3.up, way).normalized * UnityEngine.Random.Range(-1.3f, 1.3f); a.transform.position = from; a.gameObject.SetActive(true); a._spark.Colour = c; a._spark.Set(1f, true); a._trail.Clear(); a._trail.startColor = c; a._trail.endColor = new Color(c.r, c.g, c.b, 0f);
        }
        void Build()
        {
            _spark = QuestFire.Make(transform, Vector3.down * 0.06f, 0.16f, 1, 0f, QuestArt.Ember, 1.2f, 3f); _trail = gameObject.AddComponent<TrailRenderer>(); _trail.time = 0.45f; _trail.startWidth = 0.07f; _trail.endWidth = 0f; _trail.minVertexDistance = 0.06f; _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var m = ZmArt.Material("QuestTrail"); if (m) _trail.sharedMaterial = m; else _trail.enabled = false;
        }
        void Update()
        {
            _t += Time.deltaTime / Seconds; var to = _to(); if (_t >= 1f) { var then = _there; _there = null; _to = null; gameObject.SetActive(false); Free.Push(this); then?.Invoke(); return; }
            var u = _t * _t * (3f - 2f * _t); transform.position = Vector3.Lerp(_from, to, u) + _bow * (4f * u * (1f - u)) + Vector3.up * (0.03f * Mathf.Sin(_t * 31f));
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Free.Clear();
    }
}
