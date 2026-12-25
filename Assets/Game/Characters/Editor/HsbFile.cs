using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Reads the containers written by Tools/characters/hsb.py.</summary>
    public class HsbFile
    {
        [Serializable] public class ArrayInfo { public string name, type; public int[] shape; public int offset; }
        [Serializable] public class ClipInfo { public string name; public int frames; public bool loop; public float vx, vz, hit, fps; public float[] steps; }
        [Serializable] public class Header { public ArrayInfo[] arrays; public string name; public string[] bones; public int[] parents; public int lods; public bool limbs; public float scale = 1f; public float fps = 30; public ClipInfo[] clips; }
        public readonly Header Head; readonly byte[] _data; readonly int _base;

        public HsbFile(string path)
        {
            _data = File.ReadAllBytes(path); if (Encoding.ASCII.GetString(_data, 0, 4) != "HSB1") throw new Exception(path + " is not an HSB file");
            var n = BitConverter.ToInt32(_data, 4); Head = JsonUtility.FromJson<Header>(Encoding.UTF8.GetString(_data, 8, n)); _base = 8 + n;
        }
        ArrayInfo Info(string n) => Head.arrays.FirstOrDefault(a => a.name == n) ?? throw new Exception("no array " + n);
        public bool Has(string n) => Head.arrays.Any(a => a.name == n);
        T[] Raw<T>(string n, int bytes) where T : struct { var a = Info(n); var c = a.shape.Aggregate(1, (x, y) => x * y); var r = new T[c]; Buffer.BlockCopy(_data, _base + a.offset, r, 0, c * bytes); return r; }
        public float[] Floats(string n) => Raw<float>(n, 4);
        public int[] Ints(string n) => Raw<int>(n, 4);
        public short[] Shorts(string n) => Raw<short>(n, 2);
        public byte[] Bytes(string n) => Raw<byte>(n, 1);
        public Vector3[] V3(string n) { var f = Floats(n); var r = new Vector3[f.Length / 3]; for (var i = 0; i < r.Length; i++) r[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return r; }
        public Vector2[] V2(string n) { var f = Floats(n); var r = new Vector2[f.Length / 2]; for (var i = 0; i < r.Length; i++) r[i] = new Vector2(f[i * 2], f[i * 2 + 1]); return r; }
        public Vector4[] V4(string n) { var f = Floats(n); var r = new Vector4[f.Length / 4]; for (var i = 0; i < r.Length; i++) r[i] = new Vector4(f[i * 4], f[i * 4 + 1], f[i * 4 + 2], f[i * 4 + 3]); return r; }
        public Color32[] Colors(string n) { var b = Bytes(n); var r = new Color32[b.Length / 4]; for (var i = 0; i < r.Length; i++) r[i] = new Color32(b[i * 4], b[i * 4 + 1], b[i * 4 + 2], b[i * 4 + 3]); return r; }
    }
}
