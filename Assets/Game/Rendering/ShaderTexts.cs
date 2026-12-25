using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Unity hands Metal every shader as text, and Metal takes about 130 ms to translate each one the first time. The engine does that one after the other on its render thread, with the picture standing still.
    /// So the game carries the same texts a second time (StreamingAssets/States/*.texts, recorded by Tools/warmup.py) and has them translated here first, side by side and beside the game. macOS keeps the result, and when the engine asks a moment later the answer is there.
    /// The file has parts, as the lists of ShaderWarmup do: the menu, what several maps use, each map. Nothing is lost when a text no longer fits: then the engine's own is translated as before.
    /// </summary>
    static class ShaderTexts
    {
        sealed class Part { public string Name; public int From, Next, Until, Done; }
        static byte[] _all; static int[] _at; static Part[] _parts = Array.Empty<Part>(); static IntPtr _device; static int _left; static volatile string _wanted = ""; static volatile bool _rest; static readonly object Key = new();
        /// <summary>The part that is needed next, after those for everybody. Set it to a scene's name when that scene is chosen.</summary>
        public static string Wanted { set => _wanted = value ?? ""; }
        /// <summary>While somebody plays, only what the running map needs is translated.</summary>
        public static bool Rest { set => _rest = value; }
        public static bool Idle => Volatile.Read(ref _left) <= 0;
        public static bool Ready(string part) { foreach (var p in _parts) if (p.Name == part) return Volatile.Read(ref p.Done) >= p.Until - p.From; return true; }

        public static void Begin(string file)
        {
            if (!Idle || Application.platform != RuntimePlatform.OSXPlayer || !File.Exists(file)) return;
            try
            {
                using var zip = new GZipStream(File.OpenRead(file), CompressionMode.Decompress); using var m = new MemoryStream(); zip.CopyTo(m); var all = m.GetBuffer(); var p = 0; int Int() { p += 4; return BitConverter.ToInt32(all, p - 4); }
                var parts = new Part[Int()]; var n = 0; for (var i = 0; i < parts.Length; i++) { var l = Int(); var name = Encoding.UTF8.GetString(all, p, l); p += l; var count = Int(); parts[i] = new Part { Name = name, From = n, Next = n, Until = n + count }; n += count; }
                _at = new int[n]; for (var i = 0; i < n; i++) { _at[i] = p; p += 8 + BitConverter.ToInt32(all, p) + BitConverter.ToInt32(all, p + 4); }
                _device = MTLCreateSystemDefaultDevice(); if (_device == IntPtr.Zero) return; _all = all; _left = n; _parts = parts;
                // Metal translates about four at once, however many ask.
                for (var i = 0; i < 6; i++) new Thread(Work) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Shader texts" }.Start();
            }
            catch (Exception e) when (e is IOException or InvalidDataException or DllNotFoundException or EntryPointNotFoundException or ArgumentException) { Debug.LogWarning("Shader texts: " + e.Message); _parts = Array.Empty<Part>(); _left = 0; }
        }

        /// <summary>The next text in the order of need: menu, what several maps use, the map that was chosen, the others. Null part = none for now.</summary>
        static (Part part, int text) Take()
        {
            lock (Key)
            {
                foreach (var p in _parts) if (p.Next < p.Until && (p.Name is ShaderWarmup.Menu or ShaderWarmup.Shared)) return (p, p.Next++);
                foreach (var p in _parts) if (p.Next < p.Until && p.Name == _wanted) return (p, p.Next++);
                if (!_rest) foreach (var p in _parts) if (p.Next < p.Until) return (p, p.Next++);
                return (null, 0);
            }
        }

        /// <summary>One text after the other, with the options the engine gives: its macros, fast mathematics, the same result for the same position (preserveInvariance).</summary>
        static void Work()
        {
            var alloc = Sel("alloc"); var init = Sel("init"); var free = Sel("release"); var strings = objc_getClass("NSString"); var options = objc_getClass("MTLCompileOptions"); var tables = objc_getClass("NSMutableDictionary"); var all = _all; var at = _at;
            IntPtr Own(byte[] b, int from, int length) { var h = GCHandle.Alloc(b, GCHandleType.Pinned); var s = Text(Ask(strings, alloc), Sel("initWithBytes:length:encoding:"), h.AddrOfPinnedObject() + from, new IntPtr(length), new IntPtr(4)); h.Free(); return s; }
            while (!Idle)
            {
                var (part, i) = Take(); if (part == null) { Thread.Sleep(50); continue; }
                var pool = objc_autoreleasePoolPush(); var p = at[i]; var length = BitConverter.ToInt32(all, p); var head = BitConverter.ToInt32(all, p + 4); var macros = Ask(Ask(tables, alloc), init);
                foreach (var m in Encoding.UTF8.GetString(all, p + 8, head).Split(';')) { var e = m.IndexOf('='); if (e < 1) continue; var k = Encoding.UTF8.GetBytes(m); var name = Own(k, 0, e); var value = Own(k, e + 1, k.Length - e - 1); Pair(macros, Sel("setObject:forKey:"), value, name); Ask(name, free); Ask(value, free); }
                var o = Ask(Ask(options, alloc), init); Flag(o, Sel("setFastMathEnabled:"), 1); if (Asks(o, Sel("respondsToSelector:"), Sel("setPreserveInvariance:")) != 0) Flag(o, Sel("setPreserveInvariance:"), 1); Tell(o, Sel("setPreprocessorMacros:"), macros);
                var s = Own(all, p + 8 + head, length); var lib = Compile(_device, Sel("newLibraryWithSource:options:error:"), s, o, IntPtr.Zero); if (lib != IntPtr.Zero) Ask(lib, free); foreach (var x in new[] { s, o, macros }) Ask(x, free); objc_autoreleasePoolPop(pool);
                Interlocked.Increment(ref part.Done); if (Interlocked.Decrement(ref _left) == 0) _all = null;
            }
        }

        const string Objc = "/usr/lib/libobjc.A.dylib";
        [DllImport("/System/Library/Frameworks/Metal.framework/Metal")] static extern IntPtr MTLCreateSystemDefaultDevice();
        [DllImport(Objc)] static extern IntPtr objc_getClass(string name); [DllImport(Objc, EntryPoint = "sel_registerName")] static extern IntPtr Sel(string name);
        [DllImport(Objc)] static extern IntPtr objc_autoreleasePoolPush(); [DllImport(Objc)] static extern void objc_autoreleasePoolPop(IntPtr pool);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr Ask(IntPtr o, IntPtr sel);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void Tell(IntPtr o, IntPtr sel, IntPtr v);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void Pair(IntPtr o, IntPtr sel, IntPtr value, IntPtr key);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void Flag(IntPtr o, IntPtr sel, byte v);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern byte Asks(IntPtr o, IntPtr sel, IntPtr v);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr Text(IntPtr o, IntPtr sel, IntPtr bytes, IntPtr length, IntPtr encoding);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr Compile(IntPtr o, IntPtr sel, IntPtr text, IntPtr options, IntPtr error);
    }
}
