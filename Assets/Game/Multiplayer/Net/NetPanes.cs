using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Broken windows are broken on every Mac: Pane, Panes. Whoever breaks one says so and the host passes it on. Bullets, blasts, grenades and bodies from elsewhere break nothing here by themselves: a bullet leaves its hole and its cracks,
    /// and the pane falls when the word comes. So no window stays open on one Mac and closed on another.
    /// </summary>
    public sealed class NetPanes : INetPart
    {
        NetGame _g; INetBus _bus;
        /// <summary>For the tests: panes broken here, and heard of.</summary>
        public int Told, Heard;
        public void Begin(NetGame g)
        {
            _g = g; _bus = g.Bus; Glass.Mine = by => by ? g.Mine(by) : g.Host; Glass.Broke = Broke; _bus.On(NetMsg.Pane, OnPane); if (g.Host) g.Joined += Joined; else _bus.On(NetMsg.Panes, OnPanes);
        }
        public void Tick(float dt) { if (_end == null && _g.Match && _g.Match.Phase == MatchPhase.Ended) _end = Report(); }
        /// <summary>Which are broken, as one number to compare between Macs.</summary>
        string _end; static string Report() { var glass = Glass.Current; if (glass == null) return "no glass"; int n = 0, sum = 17; for (var i = 0; i < glass.Count; i++) if (glass.Broken(i)) { n++; sum = unchecked(sum * 31 + i); } return $"{n} of {glass.Count} broken, sum {sum:x8}"; }
        public void End() { if (_g == null) return; if (Application.isBatchMode) Debug.Log($"[HS] panes {_end ?? "match not played to the end"}, {Told} told, {Heard} heard; throws of others {_g.Throws.Seen}, without a word {_g.Throws.Missed}"); Glass.Mine = null; Glass.Broke = null; _bus.On(NetMsg.Pane, null); _bus.On(NetMsg.Panes, null); _g.Joined -= Joined; _g = null; }

        void Broke(PaneEvent e) { if (e.Pane < 0) return; Told++; Send(e, Glass.Current.Count, e.By ? e.By.NetId : (ushort)0, 0); }
        void Send(in PaneEvent e, int of, ushort by, byte except) => _bus.Send(_bus.Begin(NetMsg.Pane).UShort(e.Pane).UShort(of).UShort(by).Place(e.At).Direction(e.Push).Range(e.Force, -16f, 16f), Lane.Sure, except);
        void OnPane(byte from, NetReader r)
        {
            var e = new PaneEvent { Pane = r.UShort() }; int of = r.UShort(); var by = r.UShort(); e.At = r.Place(); e.Push = r.Direction(); e.Force = r.Range(-16f, 16f); if (r.Bad) return; Heard++; if (_g.Host) Send(e, of, by, from); var glass = Glass.Current; if (glass == null) return;
            glass.Break(of == glass.Count ? e.Pane : glass.Nearest(e.At), e.At, e.Push, e.Force, _g.Find(by), _bus.CatchingUp);
        }

        /// <summary>Everything that is broken already, one bit for every pane.</summary>
        void Joined(byte seat)
        {
            var glass = Glass.Current; if (glass == null || seat == _bus.Me) return; var n = glass.Count; var w = _bus.Begin(NetMsg.Panes).UShort(n); for (var i = 0; i < n; i += 8) { var bits = 0; for (var k = 0; k < 8; k++) if (glass.Broken(i + k)) bits |= 1 << k; w.Byte(bits); } _bus.SendTo(seat, w, Lane.Sure);
        }
        void OnPanes(byte from, NetReader r)
        {
            int n = r.UShort(); var glass = Glass.Current; if (r.Bad || glass == null) return; if (n != glass.Count) { Debug.LogWarning($"This Mac has {glass.Count} panes, the host {n}"); return; }
            for (var i = 0; i < n; i += 8) { int bits = r.Byte(); for (var k = 0; k < 8; k++) if ((bits >> k & 1) != 0) glass.Break(i + k, default, Vector3.forward, 1f, null, true); }
        }
    }
}
