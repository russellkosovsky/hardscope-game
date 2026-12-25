using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Who comes next in a round, on a map that has special kinds: mostly ordinary ones, between them the kind that lives where the player is. A kind that shows itself for the first time tonight does so alone:
    /// nobody new comes until only a few are left, and nobody new after it until it is dead or has had its time.
    /// </summary>
    public sealed class ZmMix
    {
        /// <summary>Seconds the round waits at most: for the others to thin out, and for the first meeting itself.</summary>
        const float Thin = 14f, Meeting = 22f;
        readonly ZombiesMode _mode; readonly HashSet<UndeadKind> _met = new(); ZmSheet.Special _first; ZombieActor _alone; float _next, _thinBy, _aloneBy;
        public ZmMix(ZombiesMode mode) => _mode = mode;
        /// <summary>For tests and quests: has this kind been here tonight?</summary>
        public bool Met(UndeadKind k) => _met.Contains(k);

        int About() { var n = 0; foreach (var k in _mode.Numbers.kinds) { var here = 0; foreach (var z in _mode.Undead.Alive) if (z.Kind == k.Is && !z.Extra) here++; n += (here + k.group - 1) / k.group; } return n; }

        /// <summary>True: this moment is taken, by a special one that has come or by the quiet around it. False: an ordinary one may come.</summary>
        public bool Takes(float now)
        {
            var u = _mode.Undead; if (_mode.Numbers.kinds.Length == 0 || _mode.Events.Now is { Specials: false }) return false;
            if (_alone) { if (_alone.IsAlive && _alone.gameObject.activeSelf && now < _aloneBy) return u.Specials; _alone = null; }
            if (!u.Specials) { _first = null; return false; }
            if (_first != null)
            {
                if (_first != _mode.Numbers.roams.Is && _mode.Numbers.Named(_mode.HeroZone)?.Kind != _first) { _first = null; return false; }
                if (u.Alive.Count > _mode.Numbers.companyAtFirst && now < _thinBy) return true;
                var k = _first; _first = null; if (!Bring(k, now)) return false; _alone = u.Alive[u.Alive.Count - 1]; _aloneBy = now + Meeting; return true;
            }
            if (now < _next) return false; var pick = _mode.Numbers.Pick(_mode.Round, _mode.HeroZone, About(), Random.value); if (pick == null || u.Pending < pick.group) return false;
            if (pick == _mode.Numbers.roams.Is && _mode.Numbers.Named(_mode.HeroZone)?.Kind != pick) foreach (var z in u.Alive) if (z.Kind == pick.Is) return false;
            if (pick.Is == UndeadKind.Hound || _met.Contains(pick.Is)) return Bring(pick, now);
            _first = pick; _thinBy = now + Thin; return true;
        }
        bool Bring(ZmSheet.Special k, float now)
        {
            var came = 0; for (var i = 0; i < k.group; i++) if (_mode.Undead.Spawn(k.Is, _mode.HealthOf(k.Is), _mode.GaitOf(k.Is))) { came++; _mode.Undead.Pending--; }
            _next = now + (came > 0 ? _mode.Numbers.specialGap * (_mode.Slot == ZmSlot.Meaner ? 0.6f : 1f) * (_mode.Numbers.bad.Has(_mode.Round) ? _mode.Numbers.bad.gap : 1f) : 1f); if (came > 0) _met.Add(k.Is); return came > 0;
        }
    }
}
