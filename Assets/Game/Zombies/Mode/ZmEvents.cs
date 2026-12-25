using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>What a round is in the rhythm of a map: something ordinary, something new, ordinary but meaner, hounds, a boss.</summary>
    public enum ZmSlot { Ordinary, New, Meaner, Hounds, Boss }

    /// <summary>Which event runs, which comes next. One at a time; whatever ends the round, ends it.</summary>
    public sealed class ZmEvents
    {
        /// <summary>Tests and quests: the next round is this one, whatever the rhythm says.</summary>
        public string Next;
        public ZmEvent Now { get; private set; }
        /// <summary>The secret has its own night just now (the oath, the finale): what runs ends, and nothing new begins until it is false again.</summary>
        public bool Hold { get => _hold; set { _hold = value; if (value) End(); } } bool _hold;
        readonly ZombiesMode _mode; readonly ZmEvent[] _all; readonly List<ZmEvent> _bag = new(); readonly string _always;

        public ZmEvents(ZombiesMode mode)
        {
            _mode = mode; _all = new ZmEvent[] { new DinnerBell(), new Blackout(), new Siege(), new Whiteout() }; foreach (var e in _all) e.Mode = mode;
            var args = Environment.GetCommandLineArgs(); var i = Array.IndexOf(args, "-hsEvent"); if (i >= 0 && i + 1 < args.Length) _always = args[i + 1];
        }
        public ZmEvent Find(string id) => Array.Find(_all, e => e.Id == id);

        /// <summary>The event of this round, or null. The first of the night is the kind one: half of them, and all pay double. After that each comes once before one comes again.</summary>
        public ZmEvent For(ZmSlot slot, int round, bool hounds)
        {
            var asked = Next ?? _always; Next = null; if (Hold) return null; if (asked != null) return Find(asked);
            if (slot != ZmSlot.New && !(slot == ZmSlot.Hounds && (!hounds || round > 10 && Random.value < 0.34f))) return null;
            if (round < 7) { _bag.Clear(); for (var i = 1; i < _all.Length; i++) _bag.Insert(Random.Range(0, _bag.Count + 1), _all[i]); return _all[0]; }
            for (var tries = 0; tries < 2; tries++)
            {
                if (_bag.Count == 0) foreach (var e in _all) _bag.Insert(Random.Range(0, _bag.Count + 1), e);
                for (var i = 0; i < _bag.Count; i++) if (_bag[i].Fits) { var e = _bag[i]; _bag.RemoveAt(i); return e; }
                _bag.Clear();
            }
            return null;
        }

        public void Begin(ZmEvent e) { End(); Now = e; HouseEvent.Begin(e.Id); GameEvents.Announce(e.Title, e.Line, AnnounceKind.Round); e.Begin(); }
        public void End() { if (Now == null) return; var e = Now; Now = null; e.End(); _mode.Undead.Way = null; _mode.Undead.Loud = 1f; HouseEvent.End(); }
    }

    /// <summary>One round that plays differently. The horde asks it: how many, how fast, by which ways, now or later.</summary>
    public abstract class ZmEvent
    {
        public ZombiesMode Mode; public abstract string Id { get; } public abstract string Title { get; } public abstract string Line { get; }
        /// <summary>Share of the round's number, of the gap between two of them, and what everything pays.</summary>
        public virtual float Count => 1f; public virtual float Gap => 1f; public virtual int Pays => 1;
        /// <summary>Does the round bring its special kinds, too?</summary>
        public virtual bool Specials => true;
        public virtual bool Fits => true;
        public virtual UndeadGait Gait(UndeadGait usual) => usual;
        public virtual void Begin() { }
        /// <summary>May somebody set out now? total: of this round, come: already here or dead.</summary>
        public virtual bool Ready(float now, int come, int total) => true;
        public virtual void End() { }
    }

    /// <summary>The lamps go out for the whole round. They come in three waves with a pause to breathe and to load; the eyes glow.</summary>
    public sealed class Blackout : ZmEvent
    {
        public const float WaveSeconds = 40f, Breath = 5f; public const int Waves = 3;
        int _wave; float _from, _quiet;
        public override string Id => "blackout"; public override string Title => "BLACKOUT"; public override string Line => "Watch for their eyes"; public override float Gap => 0.55f;
        public override void Begin() { _wave = 0; _from = -99f; _quiet = 0f; Mode.House(true); }
        public override bool Ready(float now, int come, int total)
        {
            if (come < Mathf.CeilToInt(total * _wave / (float)Waves)) return true; if (Mode.Undead.Alive.Count > 0) _quiet = now;
            if (_wave > 0 && now < _from + WaveSeconds && now < _quiet + Breath) return false;
            _wave++; _from = now; HouseEvent.RaiseWave(_wave); return true;
        }
        public override void End() => Mode.House(false);
    }

    /// <summary>All windows around the player at once, and their boards are already loose.</summary>
    public sealed class Siege : ZmEvent
    {
        public const int Least = 3, Most = 6; const float Room = 18f, TooFar = 40f;
        readonly List<ZmBarrier> _windows = new();
        public IReadOnlyList<ZmBarrier> Windows => _windows;
        public override string Id => "siege"; public override string Title => "SIEGE"; public override string Line => "They are at every window"; public override float Gap => 0.5f; public override bool Specials => false;
        public override bool Fits { get { Choose(); return _windows.Count >= Least; } }
        public override void Begin()
        {
            Choose(); foreach (var w in _windows) for (var i = 0; i < 2; i++) w.Tear(null);
            // Who walks away is followed: then they come as always.
            Mode.Undead.Way = p => p.Window && _windows.Contains(p.Window) || _windows.TrueForAll(w => Far(w) > TooFar);
        }
        public override void End() => _windows.Clear();
        float Far(ZmBarrier w) => Vector3.Distance(w.JustInside, Mode.Hero.transform.position);
        void Choose()
        {
            // The breaker opens the west wing from inside, the balcony opens the lawn: a part of the house can be open and still have no way to where the player is. Nobody besieges him from there.
            _windows.Clear(); if (!Mode.Hero) return; foreach (var p in Mode.SpawnPoints) if (p.Window is { } b && b && p.Walk < ZmSpawnPoint.NoWay && Mode.Zones.IsOpen(b.Zone) && Mathf.Abs(b.JustInside.y - Mode.Hero.transform.position.y) < 2f && Far(b) < Room) _windows.Add(b);
            _windows.Sort((a, b) => Far(a).CompareTo(Far(b))); if (_windows.Count > Most) _windows.RemoveRange(Most, _windows.Count - Most);
        }
    }

    /// <summary>The storm blows through the house: one sees twelve metres (whoever does the weather listens to HouseEvent) and hears them all the more.</summary>
    public sealed class Whiteout : ZmEvent
    {
        public override string Id => "whiteout"; public override string Title => "WHITEOUT"; public override string Line => "Listen"; public override float Count => 0.85f; public override void Begin() => Mode.Undead.Loud = 2f;
    }

    /// <summary>Dinner is served: half of them, but all run, and everything pays double.</summary>
    public sealed class DinnerBell : ZmEvent
    {
        public override string Id => "dinnerbell"; public override string Title => "THE DINNER BELL"; public override string Line => "They all run. Everything pays double"; public override float Count => 0.5f; public override int Pays => 2; public override bool Specials => false;
        /// <summary>Early in the night running is a jog: nobody has learnt yet to shoot at a sprinter.</summary>
        public override UndeadGait Gait(UndeadGait usual) => Mode.Round < 7 ? UndeadGait.Jog : UndeadGait.Sprint;
    }
}
