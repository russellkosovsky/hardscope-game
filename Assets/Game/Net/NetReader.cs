using System;
using System.Text;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Reads what NetWriter wrote. Reading past the end never throws: it gives zeros and sets Bad, and whoever handles the message drops it.</summary>
    public sealed class NetReader
    {
        byte[] _b = Array.Empty<byte>(); int _at, _end;
        public bool Bad { get; private set; }
        public int Left => _end - _at;
        public NetReader Set(byte[] b, int start, int length) { _b = b; _at = start; _end = start + length; Bad = false; return this; }
        bool Have(int n) { if (!Bad && _at + n <= _end) return true; Bad = true; _at = _end; return false; }
        public byte Byte() => Have(1) ? _b[_at++] : (byte)0;
        public bool Bool() => Byte() != 0;
        public ushort UShort() { if (!Have(2)) return 0; var v = (ushort)(_b[_at] | _b[_at + 1] << 8); _at += 2; return v; }
        public short Short() => (short)UShort();
        public int Int() { if (!Have(4)) return 0; var v = 0; for (var i = 0; i < 4; i++) v |= _b[_at++] << (8 * i); return v; }
        public long Long() { if (!Have(8)) return 0; var v = 0L; for (var i = 0; i < 8; i++) v |= (long)_b[_at++] << (8 * i); return v; }
        /// <summary>Never NaN or infinite: that would spread through every sum it meets.</summary>
        public float Float() { var v = BitConverter.Int32BitsToSingle(Int()); if (float.IsNaN(v) || float.IsInfinity(v)) { Bad = true; return 0f; } return v; }
        public double Double() { var v = BitConverter.Int64BitsToDouble(Long()); if (double.IsNaN(v) || double.IsInfinity(v)) { Bad = true; return 0; } return v; }
        public float Range(float low, float high) => Mathf.Lerp(low, high, UShort() / 65535f);
        public float Unit() => Byte() / 255f;
        public Vector3 Vector() => new(Float(), Float(), Float());
        public Vector3 Place() => new(Range(-64f, 64f), Range(-64f, 64f), Range(-64f, 64f));
        public Vector3 Direction() { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }
        public string Text() { int n = Byte(); return Read(n); }
        public string LongText() { int n = UShort(); return Read(n); }
        string Read(int n) { if (!Have(n)) return ""; var s = Encoding.UTF8.GetString(_b, _at, n); _at += n; return s; }
    }
}
