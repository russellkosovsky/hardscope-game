using System;
using System.Text;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Writes one message, little end first, without allocating once it has grown.</summary>
    public sealed class NetWriter
    {
        byte[] _b = new byte[256]; int _n;
        public byte[] Buffer => _b; public int Length => _n;
        public NetWriter Clear() { _n = 0; return this; }
        void Need(int n) { if (_n + n > _b.Length) Array.Resize(ref _b, Mathf.Max(_b.Length * 2, _n + n)); }
        public NetWriter Byte(int v) { Need(1); _b[_n++] = (byte)v; return this; }
        public NetWriter Bool(bool v) => Byte(v ? 1 : 0);
        public NetWriter UShort(int v) { Need(2); _b[_n++] = (byte)v; _b[_n++] = (byte)(v >> 8); return this; }
        public NetWriter Short(int v) => UShort(v & 0xffff);
        public NetWriter Int(int v) { Need(4); for (var i = 0; i < 4; i++) _b[_n++] = (byte)(v >> (8 * i)); return this; }
        public NetWriter Long(long v) { Need(8); for (var i = 0; i < 8; i++) _b[_n++] = (byte)(v >> (8 * i)); return this; }
        public NetWriter Float(float v) => Int(BitConverter.SingleToInt32Bits(v));
        public NetWriter Double(double v) => Long(BitConverter.DoubleToInt64Bits(v));
        /// <summary>A value between low and high in 16 bits.</summary>
        public NetWriter Range(float v, float low, float high) => UShort(Mathf.RoundToInt(Mathf.InverseLerp(low, high, v) * 65535f));
        /// <summary>A share from 0 to 1 in 8 bits.</summary>
        public NetWriter Unit(float v) => Byte(Mathf.RoundToInt(Mathf.Clamp01(v) * 255f));
        /// <summary>Exact.</summary>
        public NetWriter Vector(Vector3 v) => Float(v.x).Float(v.y).Float(v.z);
        /// <summary>A place on a map, within 2 mm (6 bytes, up to 64 m from the origin on each axis; further out it is held at the edge).</summary>
        public NetWriter Place(Vector3 v) => Range(v.x, -64f, 64f).Range(v.y, -64f, 64f).Range(v.z, -64f, 64f);
        /// <summary>A direction of length 1, within 0.01 degrees (6 bytes).</summary>
        public NetWriter Direction(Vector3 v) => Range(v.x, -1f, 1f).Range(v.y, -1f, 1f).Range(v.z, -1f, 1f);
        /// <summary>At most 255 bytes of UTF-8; what does not fit is cut off.</summary>
        public NetWriter Text(string s) { var b = Encoding.UTF8.GetBytes(s ?? ""); var n = Mathf.Min(255, b.Length); while (n > 0 && n < b.Length && (b[n] & 0xC0) == 0x80) n--; Byte(n); Need(n); Array.Copy(b, 0, _b, _n, n); _n += n; return this; }
        /// <summary>Up to 65535 bytes of UTF-8, for JSON.</summary>
        public NetWriter LongText(string s) { var b = Encoding.UTF8.GetBytes(s ?? ""); if (b.Length > 65535) throw new ArgumentException("text too long for a message"); UShort(b.Length); Need(b.Length); Array.Copy(b, 0, _b, _n, b.Length); _n += b.Length; return this; }
    }
}
