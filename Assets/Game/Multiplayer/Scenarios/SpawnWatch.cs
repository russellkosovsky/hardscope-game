using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Writes down every life that begins while a match runs, bots and player alike: how far the nearest enemy is, whether one has a clear line to the place, how long the wait was, how near to this person's last places it is and how soon it was over.
    /// It looks from outside with its own eyes and asks SpawnDirector nothing, so an old and a new one can be compared. Part of every MatchWatch.
    /// </summary>
    public class SpawnWatch : MonoBehaviour
    {
        /// <summary>Nearer than Close, or a clear line within View: that is a spawn in somebody's face. A life shorter than Short was no life (the first second of it nobody can be hurt). Within Same metres of one of the last two places it is the same spot again.</summary>
        public const float Close = 8f, View = 30f, Short = 2f, Same = 5f; const float None = 999f;
        public class Life
        {
            public Actor Who; public Vector3 At; public float From, Near = None, Open = None, Faced = None, Waited, Back = None, Seconds = -1f;
            public bool Bad => Near < Close || Open < View;
            /// <summary>The order Tools/bots/spawns.py reads: when, who, where; metres to the nearest enemy, to the nearest with a clear line, to the nearest who also looks this way; seconds waited, metres to one of the last two places, seconds lived (-1 = to the end).</summary>
            public override string ToString() => $"{From:0.0}|{(Who ? Who.DisplayName : "-")}|{At.x:0.0}|{At.y:0.0}|{At.z:0.0}|{Near:0.0}|{Open:0.0}|{Faced:0.0}|{Waited:0.00}|{Back:0.0}|{Seconds:0.0}";
        }
        sealed class Seat { public bool Alive; public float Died = -1f; public Life Now; public readonly List<Vector3> Last = new(); }
        public readonly List<Life> Lives = new(); readonly Dictionary<Actor, Seat> _seats = new(); float _start = -1f;

        public int Count(System.Func<Life, bool> what) => Lives.Count(what); public int Bad => Count(l => l.Bad);
        public float Closest => Lives.Count == 0 ? None : Lives.Min(l => l.Near);
        /// <summary>The rule for modes without sides, for one match: a match is short, so one more than three in a hundred is allowed.</summary>
        public bool Fair => Closest >= Close && Bad <= 1 + Lives.Count * 3 / 100;

        void OnEnable() => GameEvents.ActorKilled += Died; void OnDisable() => GameEvents.ActorKilled -= Died;
        void Died(KillInfo k) { if (!k.Victim || !_seats.TryGetValue(k.Victim, out var s)) return; s.Died = Time.time; if (s.Now == null) return; if (k.Killer && k.Killer != k.Victim) s.Now.Seconds = Time.time - _start - s.Now.From; s.Now = null; }

        void LateUpdate()
        {
            var m = Match.Current; if (m == null || m.Phase is not (MatchPhase.Warmup or MatchPhase.Playing)) return; var playing = m.Phase == MatchPhase.Playing && m.ResultTitle.Length == 0; if (playing && _start < 0f) _start = Time.time;
            foreach (var a in m.Players)
            {
                if (!_seats.TryGetValue(a, out var s)) _seats[a] = s = new Seat(); if (a.IsAlive == s.Alive) continue; s.Alive = a.IsAlive; if (!s.Alive) continue;
                var at = a.transform.position; if (playing) Lives.Add(s.Now = Born(a, at, s)); s.Last.Add(at); if (s.Last.Count > 2) s.Last.RemoveAt(0);
            }
        }
        Life Born(Actor a, Vector3 at, Seat s)
        {
            var l = new Life { Who = a, At = at, From = Time.time - _start, Waited = s.Died < 0f ? 0f : Time.time - s.Died }; foreach (var p in s.Last) l.Back = Mathf.Min(l.Back, Vector3.Distance(p, at));
            foreach (var e in Actor.All)
            {
                if (!e.IsAlive || e is AirTarget || !a.IsHostileTo(e)) continue; var d = Vector3.Distance(e.transform.position, at); l.Near = Mathf.Min(l.Near, d); var eye = e.EyePosition; if (d > 110f || d > l.Faced) continue;
                if (!BotSenses.Clear(eye, at + Vector3.up * 1.62f) && !BotSenses.Clear(eye, at + Vector3.up * 0.9f)) continue; l.Open = Mathf.Min(l.Open, d); if (Vector3.Dot((at + Vector3.up - eye).normalized, e.AimDirection) > 0.6f) l.Faced = d;
            }
            return l;
        }

        /// <summary>One line of sums, and with all every life on a line of its own. Read by Tools/bots/spawns.py.</summary>
        public void Report(ScenarioRunner t, string tag, bool all = false)
        {
            if (all) foreach (var l in Lives) t.Log($"LIFE|{tag}|{l}"); var n = Mathf.Max(1, Lives.Count);
            t.Log($"SPAWNS|{tag}|{Lives.Count}|{Count(l => l.Open < View)}|{Count(l => l.Near < Close)}|{Bad}|{Count(l => l.Faced < View)}|{Count(l => l.Seconds >= 0f && l.Seconds < Short)}|{Closest:0.0}|{Lives.Sum(l => l.Waited) / n:0.00}|{(Lives.Count == 0 ? 0f : Lives.Max(l => l.Waited)):0.00}|{Count(l => l.Back < Same)}");
        }
    }
}
