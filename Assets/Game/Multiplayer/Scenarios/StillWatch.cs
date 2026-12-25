using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Writes down every time a bot stands about: longer than two seconds inside a circle of 60 cm although it is on its way somewhere, or in a fight where an enemy can see its chest.
    /// Holding an angle, standing on a flag, listening at the place where an enemy should be, and cover are reasons and do not count.
    /// </summary>
    public class StillWatch : MonoBehaviour
    {
        const float Long = 2f, Circle = 0.6f;
        public struct Stop
        {
            public BotActor Who; public Goal Goal; public Vector3 At; public float From, Seconds, Foe, Aimed, Left; public string Gun, Why; public int Shots;
            /// <summary>The order Tools/bots/still.py reads: when, who, what for, where, how long, doing what; metres to the enemy, gun, share of the time down the sights, shots, metres of path left.</summary>
            public override string ToString() => $"{From:0}|{Who.DisplayName}|{Who.Persona.Style}|{Goal}|{At.x:0.0}|{At.y:0.0}|{At.z:0.0}|{Seconds:0.0}|{Why}|{Foe:0}|{Gun}|{Aimed:0.0}|{Shots}|{(Left < 0f ? "-" : Left.ToString("0.0"))}";
        }
        sealed class Seat { public Vector3 Anchor, Wide; public float Idle, Stay, NextLook, Foe, Aimed; public bool Alive, Seen; public int Shots; public readonly Dictionary<string, float> Doing = new(); }

        public readonly List<Stop> Stops = new(); readonly Dictionary<BotActor, Seat> _seats = new(); readonly Dictionary<string, float> _all = new(); float _start = -1f;
        /// <summary>Minutes of life watched, all bots together.</summary>
        public float Minutes { get; private set; }
        public float Longest => Stops.Count == 0 ? 0f : Stops.Max(s => s.Seconds);
        public int Over(float seconds) => Stops.Count(s => s.Seconds > seconds);
        /// <summary>How long this bot has by now been without a reason to stay within one metre: also true for one that runs against something.</summary>
        public float Stay(BotActor b) => _seats.TryGetValue(b, out var s) && s.Alive ? s.Stay : 0f;

        void LateUpdate()
        {
            var m = Match.Current; if (m == null || m.Phase != MatchPhase.Playing) return; var now = Time.time; var dt = Time.deltaTime; if (_start < 0f) _start = now;
            foreach (var b in BotWorld.Instance.Bots)
            {
                if (!_seats.TryGetValue(b, out var s)) _seats[b] = s = new Seat();
                if (!b.IsAlive || b.Frozen) { if (s.Alive) Close(b, s, now); s.Alive = false; continue; }
                if (!s.Alive) { s.Alive = true; s.Stay = 0f; Open(b, s); }
                if (now >= s.NextLook) { s.NextLook = now + 0.2f; s.Seen = Seen(b); }
                Minutes += dt / 60f; var doing = Doing(b, s.Seen, out var reason); _all.TryGetValue(doing, out var a); _all[doing] = a + dt;
                if (reason || (b.transform.position - s.Wide).sqrMagnitude > 1f) { s.Wide = b.transform.position; s.Stay = 0f; } else s.Stay += dt;
                var off = b.transform.position - s.Anchor; if (reason || new Vector2(off.x, off.z).sqrMagnitude > Circle * Circle || Mathf.Abs(off.y) > 1f) { Close(b, s, now); Open(b, s); continue; }
                s.Idle += dt; s.Doing.TryGetValue(doing, out var w); s.Doing[doing] = w + dt; s.Aimed += b.Gun.Ads * dt; if (b.Senses.Focus is { } f && f.Actor) s.Foe = Vector3.Distance(b.transform.position, f.Actor.transform.position);
            }
        }
        static void Open(BotActor b, Seat s) { s.Anchor = b.transform.position; s.Idle = s.Aimed = s.Foe = 0f; s.Shots = b.Gun.ShotsFired; s.Doing.Clear(); }
        void Close(BotActor b, Seat s, float now)
        {
            if (s.Idle < Long) return; var most = s.Doing.OrderByDescending(x => x.Value).First().Key;
            Stops.Add(new Stop { Who = b, Why = most, Goal = b.Brain.Goal, At = s.Anchor, From = now - s.Idle - _start, Seconds = s.Idle, Foe = s.Foe, Gun = b.Gun.Def ? b.Gun.Def.id : "-", Shots = b.Gun.ShotsFired - s.Shots, Aimed = s.Aimed / s.Idle, Left = b.Motor.Going ? b.Motor.Remaining : -1f });
        }

        static string Doing(BotActor b, bool seen, out bool reason)
        {
            var g = b.Brain.Goal; var there = b.Motor.Arrived; reason = true;
            switch (g)
            {
                case Goal.Hold or Goal.Perch when there: case Goal.Fight or Goal.Retreat or Goal.Evade when b.Brain.OnPerch: return "angle";
                case Goal.Objective when there: return "flag";
                case Goal.Chase or Goal.Investigate when there: return "listens";
                case Goal.Fight when !seen: case Goal.Retreat when there && !seen: return "cover";
            }
            reason = false; if (g == Goal.Fight) return b.Senses.Focus is { Actor: AirTarget } ? "gunship" : b.Brain.Planted ? "stands" : "steps";
            return g == Goal.Retreat ? "hides" : g == Goal.Evade ? "dodges" : b.Motor.Failed ? "no path" : b.Motor.Blocked ? "blocked" : b.Motor.Going ? "on its way" : "nowhere to go";
        }
        /// <summary>Can any enemy on foot see the chest?</summary>
        static bool Seen(BotActor b) { foreach (var e in Actor.All) if (e.IsAlive && e is not AirTarget && b.IsHostileTo(e) && (e.transform.position - b.transform.position).sqrMagnitude < 8100f && BotSenses.Clear(e.EyePosition, b.BodyCenter)) return true; return false; }

        /// <summary>Every stop on a line, the sums, and what all bots did with their time. Read by Tools/bots/still.py.</summary>
        public void Report(ScenarioRunner t, string tag)
        {
            foreach (var s in Stops) t.Log($"STOP|{tag}|{s}"); t.Log($"STILL|{tag}|{Stops.Count}|{Over(4f)}|{Over(8f)}|{Longest:0.0}|{Minutes:0.0}");
            t.Log($"TIME|{tag}|" + string.Join(", ", _all.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / (Minutes * 0.6f):0.0} %")));
        }
    }
}
