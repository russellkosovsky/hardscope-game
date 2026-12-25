using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// The lamps around a place go out for a while and come back exactly as they were (the Wailer's scream). Lamps of the grid go through the same hands that woke them, so shade and bulb agree;
    /// other lamps of the map are only switched off and on, whoever changes their strength meanwhile is not disturbed. Machines keep their own light: they are what one finds the way by.
    /// Baked light cannot be switched, a dark volume covers it. One darkness at a time; a second scream makes the first one last longer.
    /// </summary>
    public partial class ZmPowerGrid
    {
        /// <summary>Light that is left, seconds in which it goes and comes, seconds in which the lamps come back one after another, seconds one needs to catch.</summary>
        const float Left = 0.34f, Goes = 0.35f, Comes = 0.9f, Late = 0.7f, Catches = 1f;
        class Out { public Lamp Grid; public Light Other; public MonoBehaviour Habit; public Vector3 At; public float Lag; public int Shown; }
        readonly List<Out> _out = new(); readonly Stack<Out> _spare = new(); Light[] _others; MonoBehaviour[] _habits; Volume _night; VolumeProfile _nightLook; Vector3 _darkAt; float _darkFrom = -99f, _darkUntil = -99f; bool _backSaid; float _deep = 1f, _reach;
        public bool Dark => _out.Count > 0 || Time.time < _darkUntil + Comes;

        /// <summary>Fires need no current: named "Fire...", or below something named so.</summary>
        static bool Fire(Transform t) { for (; t; t = t.parent) if (t.name.StartsWith("Fire", System.StringComparison.Ordinal)) return true; return false; }
        /// <summary>The map's lamps that hang on no marker, found while it loads: later there are lights of effects and machines about, too.</summary>
        void FindOthers()
        {
            var own = new HashSet<Light>(); foreach (var l in _lamps) foreach (var x in l.Lights) own.Add(x); var map = gameObject.scene; var found = new List<Light>(); var habits = new List<MonoBehaviour>();
            foreach (var x in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) { if (x.type == LightType.Directional || own.Contains(x) || x.gameObject.scene != map || x.transform.IsChildOf(transform) || x.GetComponentInParent<Actor>() || Fire(x.transform)) continue; found.Add(x); habits.Add(System.Array.Find(x.GetComponentsInParent<MonoBehaviour>(), h => h.GetType().Name == "LampFlicker")); }
            _others = found.ToArray(); _habits = habits.ToArray();
            _nightLook = ScriptableObject.CreateInstance<VolumeProfile>(); _nightLook.Add<LiftGammaGain>().gain.Override(new Vector4(0.94f, 0.98f, 1.1f, Left - 1f)); _night = new GameObject("Dark").AddComponent<Volume>(); _night.transform.SetParent(transform, false); var room = _night.gameObject.AddComponent<SphereCollider>(); room.isTrigger = true; _night.isGlobal = false; _night.blendDistance = 5f; _night.priority = 45f; _night.weight = 0f; _night.sharedProfile = _nightLook; _night.enabled = false;
        }

        /// <summary>Lamps on again now, one after another.</summary>
        public void Relight() { if (Time.time < _darkUntil) _darkUntil = Time.time; }
        /// <summary>deep: how much of the darkness lies over the picture, 1 for a scream. reach over 100 m: the whole house, all floors.</summary>
        public void Blackout(Vector3 at, float seconds, float reach, float deep = 1f)
        {
            // The whole house is dark for a round, and a Wailer screams: her small, deep darkness must not take the place of the large one, which would leave the rest of the house bright until the round is over.
            var now = Time.time; if (now + seconds < _darkUntil && reach < _reach) { Services.Audio.PlayAt(WhCues.LampBurst, at, 0.8f); return; } _reach = reach;
            if (now > _darkUntil || deep > _deep) _deep = deep; if (_out.Count == 0) _darkFrom = now; _darkAt = at; _darkUntil = Mathf.Max(_darkUntil, now + seconds); _backSaid = false; _night.enabled = true; _night.transform.position = at; _night.GetComponent<SphereCollider>().radius = Mathf.Max(1f, reach - 3f);
            // While the house still wakes its lamps belong to the wave.
            if (ZombiesMode.Current.PowerOn && !_waking) foreach (var l in _lamps) if (!l.Bursts && Near(l.At)) Take(l, null, null, l.At);
            for (var i = 0; i < _others.Length; i++) { var x = _others[i]; if (x && x.isActiveAndEnabled && Near(x.transform.position)) Take(null, x, _habits[i], x.transform.position); }
            Services.Audio.PlayAt(WhCues.LampBurst, at, 0.8f); if (!_darkening) { _darkening = true; StartCoroutine(Darken()); }

            bool Near(Vector3 p) => (p - at).sqrMagnitude < reach * reach && (reach > 100f || Mathf.Abs(p.y - at.y) < 5f);
            void Take(Lamp grid, Light other, MonoBehaviour habit, Vector3 p)
            {
                foreach (var o in _out) if (o.Grid == grid && o.Other == other) return;
                var n = _spare.Count > 0 ? _spare.Pop() : new Out(); (n.Grid, n.Other, n.Habit, n.At, n.Lag, n.Shown) = (grid, other, habit, p, Vector3.Distance(p, at) / reach, -1); if (grid != null) foreach (var h in grid.Habits) h.enabled = false; _out.Add(n);
            }
        }
        bool _darkening;

        /// <summary>Out: a stutter and gone, the near ones first. Back: each catches as it did when the power came, then it is what the map made it.</summary>
        System.Collections.IEnumerator Darken()
        {
            while (_out.Count > 0 || Time.time < _darkUntil + Comes)
            {
                var now = Time.time; var back = now - _darkUntil; _night.weight = _deep * Mathf.Min(Mathf.SmoothStep(0f, 1f, (now - _darkFrom) / Goes), 1f - Mathf.SmoothStep(0f, 1f, back / Comes)); if (back >= 0f && !_backSaid) { _backSaid = true; Services.Audio.PlayAt(WhCues.LampsBack, _darkAt + Vector3.up * 2f); }
                for (var i = _out.Count - 1; i >= 0; i--)
                {
                    var o = _out[i]; var s = back - o.Lag * Late; var gone = now - _darkFrom - o.Lag * 0.15f; var done = s >= Catches;
                    if (o.Grid != null)
                    {
                        if (done) Restore(o.Grid); else if (s >= 0f) { o.Shown = -1; var (k, heat) = Strike(o.Grid.Kind == Kind.Sodium ? Kind.Filament : o.Grid.Kind, s, 1.2f); Set(o.Grid, k, heat, s); }
                        else { var lit = gone < 0f || gone is > 0.07f and < 0.13f ? 1 : 0; if (lit != o.Shown) { o.Shown = lit; Set(o.Grid, lit, 1f, 1f); } }
                    }
                    else if (o.Other) { var lit = gone < 0f || gone is > 0.07f and < 0.13f || s is >= 0f and < 0.07f || s > 0.3f; if (o.Other.enabled != lit) o.Other.enabled = lit; if (o.Habit && o.Habit.enabled != lit) o.Habit.enabled = lit; }
                    if (done) { _spare.Push(o); _out.RemoveAt(i); }
                }
                yield return null;
            }
            _night.weight = 0f; _night.enabled = false; _darkening = false;
        }
    }
}
