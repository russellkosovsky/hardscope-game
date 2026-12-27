using System;
using System.Collections.Generic;

namespace Hardscope
{
    /// <summary>Sits between the match and the bus and counts what goes through, by kind of message. Changes nothing.</summary>
    public sealed class NetTap : INetBus
    {
        public readonly INetBus Inner; readonly int[] _out = new int[256], _in = new int[256]; readonly long[] _outBytes = new long[256], _inBytes = new long[256]; NetMsg _kind; long _wireIn, _wireOut; int _again;
        public NetTap(INetBus inner) { Inner = inner; Restart(); }
        /// <summary>Counts from zero: the next match.</summary>
        public void Restart() { Array.Clear(_out, 0, 256); Array.Clear(_in, 0, 256); Array.Clear(_outBytes, 0, 256); Array.Clear(_inBytes, 0, 256); _wireIn = NetStats.BytesIn; _wireOut = NetStats.BytesOut; _again = NetStats.Repeated; }
        public NetRole Role => Inner.Role; public byte Me => Inner.Me; public double Clock => Inner.Clock;
        public IReadOnlyList<LobbySeat> People => Inner.People; public bool Ready => Inner.Ready; public bool CatchingUp => Inner.CatchingUp;
        public event Action<byte> Arrived { add => Inner.Arrived += value; remove => Inner.Arrived -= value; } public event Action<byte> Gone { add => Inner.Gone += value; remove => Inner.Gone -= value; }
        public void On(NetMsg kind, NetHandler handler)
        {
            _handlers[(int)kind] = handler;
            Inner.On(kind, handler == null ? null : (from, r) =>
            {
                _in[(int)kind]++; _inBytes[(int)kind] += r.Left; if (!Learning) { handler(from, r); return; }
                var b = new byte[r.Left]; for (var i = 0; i < b.Length; i++) b[i] = r.Byte(); _real[(int)kind] = b; handler(from, _reader.Set(b, 0, b.Length));
            });
        }
        readonly NetHandler[] _handlers = new NetHandler[256]; readonly byte[][] _real = new byte[256][]; readonly NetReader _reader = new(), _bad = new(); readonly System.Random _dice = new(7);
        /// <summary>Remember one real message of each kind, to spoil it later.</summary>
        public bool Learning;
        /// <summary>Feeds every handler of the match with rubbish, as if it had come from this seat: noise, real messages with a few wrong bytes, real ones cut short. Returns how many. ending: also what can end the match, which would end the test too.</summary>
        public int Rubbish(byte from, bool ending)
        {
            var n = 0;
            for (var k = 0; k < 256; k++)
            {
                if (_handlers[k] == null || !ending && (NetMsg)k is NetMsg.Phase or NetMsg.Result) continue; byte[] b; var way = _dice.Next(3); var real = _real[k];
                if (way == 0 || real == null || real.Length == 0) { b = new byte[_dice.Next(120)]; _dice.NextBytes(b); if (b.Length > 1 && _dice.Next(2) == 0) { b[0] = (byte)_dice.Next(48); b[1] = 0; } }
                else { b = (byte[])real.Clone(); if (way == 1) for (var i = _dice.Next(1, 5); i > 0; i--) b[_dice.Next(b.Length)] = (byte)_dice.Next(256); else Array.Resize(ref b, _dice.Next(b.Length)); }
                if (!ending && (NetMsg)k == NetMsg.HouseSays && b.Length > 0 && b[0] == 10) b[0] = 0; // "the night is over"
                n++; try { _handlers[k](from, _bad.Set(b, 0, b.Length)); } catch (Exception e) { UnityEngine.Debug.LogError($"rubbish {(NetMsg)k} from {from} threw {e.GetType().Name}: {e.Message} [{BitConverter.ToString(b)}]"); UnityEngine.Debug.LogException(e); }
            }
            return n;
        }
        public NetWriter Begin(NetMsg kind) { _kind = kind; return Inner.Begin(kind); }
        void Count(NetWriter w) { _out[(int)_kind]++; _outBytes[(int)_kind] += w.Length; }
        public void Send(NetWriter w, Lane lane, byte except = 0) { Count(w); Inner.Send(w, lane, except); }
        public void SendTo(byte seat, NetWriter w, Lane lane) { Count(w); Inner.SendTo(seat, w, lane); }
        public void Report(NetWatch to)
        {
            to.Note("L", $"{NetStats.BytesIn - _wireIn}\t{NetStats.BytesOut - _wireOut}\t{NetStats.Repeated - _again}"); for (var i = 0; i < 256; i++) if (_in[i] + _out[i] > 0) to.Note("Q", $"{(NetMsg)i}\t{_in[i]}\t{_inBytes[i]}\t{_out[i]}\t{_outBytes[i]}");
        }
    }
}
