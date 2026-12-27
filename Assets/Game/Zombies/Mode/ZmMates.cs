using UnityEngine;

namespace Hardscope
{
    /// <summary>What the screen has to know about the friends of a night: who they are, what they have, who is down and for how long. The mode calls it every frame; alone it does nothing.</summary>
    public static class ZmMates
    {
        static ZombiesMode _mode; static readonly ZmPerson[] _who = new ZmPerson[Online.NightPeople]; static readonly int[] _was = new int[Online.NightPeople], _deaths = new int[Online.NightPeople]; static readonly float[] _full = new float[Online.NightPeople]; /// <summary>They had Second Wind when they fell: they get up without anybody.</summary>
        static readonly bool[] _alone = new bool[Online.NightPeople];
        const int Up = 0, Down = 1, Out = 2;
        static string Name(ZmPerson p) => string.IsNullOrEmpty(p.Actor.DisplayName) ? "Player" : p.Actor.DisplayName;

        public static void Show(ZombiesMode m)
        {
            var list = HudState.Mates; list.Clear(); if (_mode != m) { _mode = m; System.Array.Clear(_who, 0, _who.Length); }
            if (m.People.Count < 2) { HudState.NeedsHelp = HudState.Out = false; HudState.Lifted = 0f; HudState.Helper = null; return; }
            // Who falls last dies at once and never lies there: that counts as down too.
            HudState.WithFriends = true; for (var i = 0; i < m.People.Count && i < _who.Length; i++)
            {
                var p = m.People[i]; if (!p.Actor) continue; var now = p.Out ? Out : p.Down || !p.Actor.IsAlive ? Down : Up; if (_who[i] != p) { _who[i] = p; _was[i] = now; _alone[i] = false; _deaths[i] = p.Actor.Stats.Deaths; }
                var left = p.Down ? Mathf.Max(0f, p.OutAt - Time.time) : 0f; if (now != _was[i]) { if (now == Down) { _full[i] = left; _alone[i] = p.Wind; if (p.Actor.Stats.Deaths == _deaths[i]) p.Actor.Stats.Deaths++; } if (!p.Mine && m.Phase == MatchPhase.Playing) News(p, now, _alone[i]); _was[i] = now; }
                _deaths[i] = p.Actor.Stats.Deaths; var lies = p.Down && p.Lifted < 1f && (!_alone[i] || left > 0f); // getting up takes a moment longer
                if (p.Mine) { HudState.Out = p.Out; HudState.NeedsHelp = lies && !_alone[i]; HudState.Lifted = HudState.NeedsHelp ? p.Lifted : 0f; HudState.Helper = HudState.Lifted > 0f && p.Lifter is { Actor: not null } by ? Name(by) : null; }
                else list.Add(new HudState.Mate { Body = p.Actor, Name = Name(p), Points = p.Points, Down = lies, Out = p.Out, Alone = _alone[i], Left = left, Full = Mathf.Max(left, _full[i]), Lifted = p.Lifted });
            }
        }
        static void News(ZmPerson p, int now, bool alone)
        {
            if (now == Out) GameEvents.Announce(Name(p) + " is out", "Back when the next round begins", AnnounceKind.Bad); else if (now == Down && !alone) GameEvents.Announce(Name(p) + " is down", "Hold the use key beside them", AnnounceKind.Bad);
        }
        /// <summary>The night is gone: whoever is remembered here keeps every body, gun and texture of it in memory.</summary>
        public static void Forget(ZombiesMode m) { if (_mode == m) Reset(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { _mode = null; System.Array.Clear(_who, 0, _who.Length); HudState.Mates.Clear(); }
    }
}
