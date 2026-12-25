using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Everybody who walks over snow leaves prints: shoes for people, bare or dragged feet for the dead, paws for hounds. One draw call for all of them (DecalBatch), the oldest go first. Put one in the scene and name the places where snow lies.
    /// Where the feet stand is reckoned from the way covered, not from the bones: nobody looks at both.
    /// </summary>
    public class SnowPrints : MonoBehaviour
    {
        [Tooltip("Hardscope/Fx/Decal with the atlas T_SnowPrints")] public Material prints;
        [Tooltip("Boxes with snow on their floor; their lower side is the floor")] public Bounds[] snow = Array.Empty<Bounds>();
        const int Most = 420; const float Near = 34f, Life = 150f;
        class Walker { public Vector3 Last; public float Way; public bool Left; public int Seen; }
        readonly Dictionary<Actor, Walker> _who = new(); readonly List<Actor> _gone = new(); DecalBatch _batch; int _tick;
        /// <summary>How many so far, for tests.</summary>
        public int Count { get; private set; }

        void OnEnable() { if (prints) _batch = new DecalBatch("SnowPrints", prints, Most, 4, transform); }
        void OnDisable() { _batch?.Dispose(); _batch = null; _who.Clear(); }

        void LateUpdate()
        {
            if (_batch == null || Time.deltaTime <= 0f) return; _tick++; var view = Local.View; if (!view) return; var eye = view.transform.position; var all = Actor.All;
            for (var i = 0; i < all.Count; i++)
            {
                var a = all[i]; if (!a || !a.IsAlive) continue; var p = a.transform.position; if ((p - eye).sqrMagnitude > Near * Near || !Lies(p, out var floor)) { _who.Remove(a); continue; }
                if (!_who.TryGetValue(a, out var w)) { _who[a] = new Walker { Last = p, Seen = _tick }; continue; }
                w.Seen = _tick; var d = p - w.Last; d.y = 0f; var step = d.magnitude; if (step < 0.02f) continue; w.Last = p; if (step > 1.5f) { w.Way = 0f; continue; }
                var tall = a.IsUndead ? a.BodyCenter.y - p.y : 1f; var hound = tall is > 0.4f and < 0.9f; w.Way += step; if (w.Way < (hound ? 0.38f : 0.7f)) continue;
                w.Way = 0f; w.Left = !w.Left; d /= step; var side = w.Left ? -1f : 1f; var foot = new Vector3(p.x, floor, p.z) + new Vector3(d.z, 0f, -d.x) * (side * (hound ? 0.09f : 0.11f)); var shoe = w.Left ? 1 : 0; var kind = a.IsUndead ? a.Id & 3 : 0; var cell = hound ? 4 : tall < 0.4f ? 5 : kind == 1 && w.Left ? 5 : kind == 2 ? shoe + 2 : shoe;
                // +Z of the mark points out of the ground, +Y to the toes
                _batch.Add(cell, foot, Quaternion.LookRotation(Vector3.up, Quaternion.Euler(0, side * 7f, 0) * d), 0.5f, 0.4f, new Color32(255, 255, 255, 235), Life, 0f, null); Count++;
            }
            if (_tick % 300 != 0) return; _gone.Clear(); foreach (var (a, w) in _who) if (!a || _tick - w.Seen > 300) _gone.Add(a); foreach (var a in _gone) _who.Remove(a);
        }
        bool Lies(Vector3 p, out float floor) { foreach (var b in snow) if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y > b.min.y - 0.3f && p.y < b.min.y + 0.35f) { floor = b.min.y; return true; } floor = 0f; return false; }
    }
}
