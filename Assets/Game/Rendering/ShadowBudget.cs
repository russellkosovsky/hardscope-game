using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Keeps live lamp shadows affordable. A point light redraws the scene six times, so only the few lamps that matter most to the current view cast shadows; the others fade theirs out.
    /// Mixed lights keep their baked shadows either way, only moving things stop casting. Works on whatever lights a map or mode has, nothing to set up.
    /// </summary>
    public class ShadowBudget : MonoBehaviour
    {
        /// <summary>Shadow map faces per tier: a point light costs 6, a spot 1.</summary>
        static readonly int[] Faces = { 6, 12, 18, 18 };
        /// <summary>Overrides the tier's budget while measuring. -1 = off.</summary>
        public static int Force = -1;
        class Lamp { public Light L; public LightShadows Kind; public float Full, Now, Score; public bool Want; }
        readonly List<Lamp> _lamps = new(); readonly Dictionary<Light, Lamp> _known = new(); readonly Plane[] _view = new Plane[6]; float _scan, _pick;
        static readonly System.Comparison<Lamp> ByScore = (a, b) => b.Score.CompareTo(a.Score);

        static ShadowBudget _me;
        /// <summary>The lamps whose shadows are drawn just now.</summary>
        public static void Casting(List<Light> into) { into.Clear(); if (_me) foreach (var l in _me._lamps) if (l.L && l.Now > 0 && l.L.isActiveAndEnabled) into.Add(l.L); }
        void OnEnable() { _me = this; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; }
        void OnDisable() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; foreach (var l in _lamps) if (l.L) { l.L.shadows = l.Kind; l.L.shadowStrength = l.Full; } _lamps.Clear(); _known.Clear(); }
        void Loaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => _scan = 0;

        /// <summary>Lamps come and go with the power switch and machines, so look again now and then.</summary>
        void Scan()
        {
            for (var i = _lamps.Count - 1; i >= 0; i--) if (!_lamps[i].L) { _known.Remove(_lamps[i].L); _lamps.RemoveAt(i); }
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type is LightType.Point or LightType.Spot && l.shadows != LightShadows.None && !_known.ContainsKey(l) && l.bakingOutput.lightmapBakeType != LightmapBakeType.Baked) { var n = new Lamp { L = l, Kind = l.shadows, Full = l.shadowStrength, Now = 0f }; l.shadows = LightShadows.None; _known[l] = n; _lamps.Add(n); _pick = 0; }
        }

        void LateUpdate()
        {
            var view = Local.View ? Local.View : Camera.main; if (!view) return; var t = Time.unscaledTime;
            if (t >= _scan) { _scan = t + 3f; Scan(); }
            if (_lamps.Count == 0) return;
            if (t >= _pick)
            {
                _pick = t + 0.15f; GeometryUtility.CalculateFrustumPlanes(view, _view); var eye = view.transform.position;
                foreach (var l in _lamps)
                {
                    l.Want = false; l.Score = 0; if (!l.L || !l.L.isActiveAndEnabled || l.L.intensity < 0.01f) continue; var p = l.L.transform.position; var r = l.L.range;
                    if (!GeometryUtility.TestPlanesAABB(_view, new Bounds(p, Vector3.one * (r * 1.4f)))) continue;
                    // Close and bright wins. A lamp that already casts keeps a small lead, so two equal ones do not take turns.
                    var d = Mathf.Max(1f, Vector3.Distance(eye, p) - r * 0.4f); l.Score = l.L.intensity * r / (d * d) * (l.Now > 0 ? 1.3f : 1f);
                }
                _lamps.Sort(ByScore); var left = Force >= 0 ? Force : Faces[Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, 3)];
                foreach (var l in _lamps) { if (l.Score <= 0) break; var cost = l.L.type == LightType.Point ? 6 : 1; if (cost > left) continue; left -= cost; l.Want = true; }
            }
            var step = Time.unscaledDeltaTime * 4f;
            foreach (var l in _lamps)
            {
                if (!l.L) continue; var goal = l.Want ? 1f : 0f; if (l.Now == goal) continue; l.Now = Mathf.MoveTowards(l.Now, goal, step); l.L.shadowStrength = l.Full * l.Now; var kind = l.Now > 0f ? l.Kind : LightShadows.None; if (l.L.shadows != kind) l.L.shadows = kind;
            }
        }
    }
}
