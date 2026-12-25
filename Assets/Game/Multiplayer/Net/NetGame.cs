using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A part of a match with other people: hooks itself up in Begin, lets go of everything in End.</summary>
    public interface INetPart { void Begin(NetGame g); void Tick(float dt); void End(); }

    /// <summary>
    /// Everything a match needs that is played with other people, made by MultiplayerMatch when Online.Active. Knows every actor by its number and runs the parts in a fixed order, right after the messages of this frame have been read.
    /// </summary>
    [DefaultExecutionOrder(-190)]
    public sealed class NetGame : MonoBehaviour
    {
        public static NetGame Current { get; private set; }
        public MultiplayerMatch Match { get; private set; }
        public INetBus Bus { get; private set; }
        public bool Host => Bus.Role == NetRole.Host;
        readonly Dictionary<ushort, Actor> _actors = new();
        /// <summary>In the order they run.</summary>
        public readonly NetPoses Poses = new(); public readonly NetCombat Combat = new(); public readonly NetThrows Throws = new(); public readonly NetMatch Game = new(); public readonly NetPanes Panes = new();
        INetPart[] _parts;
        /// <summary>Host: this seat has loaded the map and is in the match from now on, perhaps in the middle of it. Tell it what it has missed (SendTo).</summary>
        public event Action<byte> Joined; public void RaiseJoined(byte seat) => Joined?.Invoke(seat);

        public static NetGame Make(MultiplayerMatch m)
        {
            var g = m.gameObject.AddComponent<NetGame>(); g.Match = m; g.Bus = NetBus.Current; Current = g; g._parts = new INetPart[] { g.Poses, g.Combat, g.Throws, g.Game, g.Panes }; foreach (var p in g._parts) p.Begin(g); return g;
        }
        /// <summary>Only the fighting, on a bus of the caller's, without a match round it: for tests of hits, deaths and grenades in one process.</summary>
        public static NetGame Fight(INetBus bus) { var g = new GameObject("Fight").AddComponent<NetGame>(); g.Bus = bus; Current = g; g._parts = new INetPart[] { g.Poses, g.Combat, g.Throws, g.Panes }; foreach (var p in g._parts) p.Begin(g); return g; }
        public void Add(Actor a, ushort id) { if (_actors.TryGetValue(id, out var old)) List.Remove(old); a.NetId = id; _actors[id] = a; List.Add(a); }
        public void Remove(ushort id) { if (_actors.TryGetValue(id, out var a)) List.Remove(a); _actors.Remove(id); }
        /// <summary>The same as Actors, for loops that run every frame.</summary>
        public readonly List<Actor> List = new(16);
        /// <summary>Null when there is nobody with this number (0, or somebody who has left).</summary>
        public Actor Find(ushort id) => id != 0 && _actors.TryGetValue(id, out var a) && a ? a : null;
        public IReadOnlyDictionary<ushort, Actor> Actors => _actors;
        /// <summary>Does this Mac move this actor? Its own player everywhere, and on the host the bots.</summary>
        public bool Mine(Actor a) => a && (a.IsLocalPlayer || Host && a is not NetActor);

        void Update() { foreach (var p in _parts) p.Tick(Time.unscaledDeltaTime); }
        void LateUpdate() => Poses.Late();
        void OnDestroy() { if (_parts != null) foreach (var p in _parts) p.End(); _actors.Clear(); if (Current == this) Current = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Current = null;
    }
}
