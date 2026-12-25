using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the house does for whoever is stuck. After a round without progress the lamps near the next thing sink when he comes by and a warm light swells over it, three breaths long: in a ruin where every second lamp stutters, that is something else; after two the portrait turns into a picture of the place, and one is told so wherever one is.</summary>
    public sealed class QuestHelp
    {
        const float Near = 15f, Around = 6f, Long = 3.6f; readonly ZmSecret _s; float _look, _next, _until; readonly List<(Light lamp, float full)> _lamps = new(); Light _own; Vector3 _at; readonly List<QuestMark> _open = new(); int _painted; public int Flickers { get; private set; } public Vector3 LastAt => _at;
        public QuestHelp(ZmSecret s) => _s = s;

        public void Tick(float now)
        {
            if (_until > 0f) { Flicker(now); return; }
            if (now < _look) return; _look = now + 0.5f; if (!_s.State.Lamps) return;
            // Of all that can be done now, the thing he is nearest to; the portrait shows the first in the story, one picture a round.
            QuestMark best = null, first = null; var d = Near; foreach (var p in _s.Parts) { if (!p.Begun || p.Done) continue; first ??= p.Next(); _open.Clear(); p.Nearby(_open); foreach (var n in _open) { var way = n.At - _s.Mode.Hero.transform.position; if (Mathf.Abs(way.y) > 3f || way.magnitude > d) continue; d = way.magnitude; best = n; } }
            if (first != null && _s.State.Portrait && _s.Lantern.At != QuestLantern.Place.Niche && first.Id != "portrait" && (_painted != _s.State.Round || !_s.Portrait.Shows)) { _painted = _s.State.Round; _s.Portrait.Reveal(first); if (Now) _s.Say("THE PORTRAIT HAS CHANGED", "In the Cross Hall it shows " + Called(first.Id)); }
            // While the lantern waits in its niche the canvas stays burnt.
            else if (first != null && _s.State.Portrait && first.Id == "portrait" && _painted != _s.State.Round) { _painted = _s.State.Round; if (Now) _s.Say("SOMETHING GLOWS IN THE CROSS HALL", "Where the portrait hung stands a lantern"); }
            // While the Wailer has put the lamps out they belong to her.
            if (best != null && now >= _next && !(_s.TryGetComponent<ZmPowerGrid>(out var grid) && grid.Dark)) Start(best, now);
        }

        /// <summary>Said in the second and third round without progress, then in every third: whoever only wants to shoot is left alone.</summary>
        bool Now => _s.State.Stuck is 2 or 3 || _s.State.Stuck % 3 == 2;
        /// <summary>What the picture shows, in a few words.</summary>
        static string Called(string id) => id switch
        {
            "watch" => "a burnt watch under glass", "clock_hall" => "the tall clock beside it", "clock_blue" => "the tall clock of the Blue Room", "clock_dining" => "the tall clock of the State Dining Room", "clock_east" => "the tall clock of the East Room",
            "hearth_red" => "the hearth of the Red Room", "hearth_green" => "the hearth of the Green Room", "hearth_blue" => "the hearth of the Blue Room", "hearth_gold" => "the hearth of the State Dining Room", "key" => "a silver key",
            "phone" => "the telephone in the Oval Office", "switchboard" => "the switchboard in the East Wing", "wallmap" => "the map in the Situation Room", "eagle_rose" => "the stone eagle in the Rose Garden", "eagle_theatre" => "the stone eagle in the theatre", "eagle_upstairs" => "the stone eagle upstairs",
            "desk" => "the desk in the Oval Office", "lever_bunker" => "a lever in the bunker", "lever_situation" => "a lever in the Situation Room", "oathstone" => "a stone between four fires", "fountain" => "the fountain on the lawn", _ => "another place"
        };

        void Start(QuestMark at, float now)
        {
            Flickers++; _next = now + Random.Range(9f, 14f); _until = now + Long; _at = at.At + Vector3.up * 1.6f; _lamps.Clear();
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.enabled && l.type != LightType.Directional && l.intensity > 0.05f && (l.transform.position - _at).sqrMagnitude < Around * Around && !l.GetComponentInParent<QuestLantern>() && !l.GetComponentInParent<QuestFire>()) _lamps.Add((l, l.intensity));
            if (!_own) _own = QuestArt.Lamp(_s.Mode.WorldRoot, Vector3.zero, new Color(1f, 0.66f, 0.3f), 0f, 5f); _own.transform.position = _at + at.Out * 0.8f; _own.enabled = true;
            Services.Audio.PlayAt("quest/hint_lamp", _at);
        }
        void Flicker(float now)
        {
            var left = _until - now; var up = left <= 0f ? 0f : Mathf.Pow(Mathf.Sin((Long - left) / Long * 3f * Mathf.PI), 2f); var low = left <= 0f ? 0f : Mathf.Clamp01(Mathf.Min(left, Long - left) * 3f); foreach (var (l, full) in _lamps) if (l) l.intensity = full * (1f - 0.8f * low); if (_own) _own.intensity = 4f * up; if (left > 0f) return; _until = 0f; if (_own) _own.enabled = false; _lamps.Clear();
        }
    }
}
