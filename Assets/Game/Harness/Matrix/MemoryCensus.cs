using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// What fills the memory of the running game, worked out from sizes and formats so that it also works in a release build:
    /// every texture, render target, mesh and sound that is loaded, biggest first, next to what macOS charges the process for.
    /// </summary>
    public static class MemoryCensus
    {
        [DllImport("libc")] static extern int getpid();
        [DllImport("libproc")] static extern int proc_pid_rusage(int pid, int flavor, byte[] info);
        /// <summary>Megabytes this process is charged for, the number in Activity Monitor. -1 if macOS will not say.</summary>
        public static float Footprint { get { try { var b = new byte[512]; return proc_pid_rusage(getpid(), 0, b) == 0 ? BitConverter.ToInt64(b, 16 + 7 * 8) / 1048576f : -1; } catch (Exception) { return -1; } } }

        /// <summary>The same in one line, with Unity's own part and the part of C#: used of reserved.</summary>
        public static string Short { get { const double mb = 1048576.0; return $"footprint {Footprint:0} MB (Unity {Profiler.GetTotalAllocatedMemoryLong() / mb:0} of {Profiler.GetTotalReservedMemoryLong() / mb:0}, C# {Profiler.GetMonoUsedSizeLong() / mb:0} of {Profiler.GetMonoHeapSizeLong() / mb:0})"; } }

        struct Item { public string Kind, Name; public double Mb; public string Note; }

        static Item Of(Texture x)
        {
            if (x is RenderTexture r) return new Item { Kind = "render target", Name = r.name, Mb = Held.Mb(r), Note = $"{r.width}x{r.height}x{r.volumeDepth} {r.graphicsFormat} aa{Mathf.Max(1, r.antiAliasing)}{(r.IsCreated() ? "" : " not created")}" };
            var slices = x switch { Cubemap => 6, Texture2DArray a => a.depth, Texture3D v => v.depth, CubemapArray c => c.cubemapCount * 6, _ => 1 }; var copy = x.isReadable ? 2 : 1;
            return new Item { Kind = "texture", Name = x.name, Mb = Held.Mb(x) * copy, Note = $"{x.width}x{x.height}{(slices > 1 ? "x" + slices : "")} {x.graphicsFormat}{(copy > 1 ? " readable, counted twice" : "")}" };
        }
        static Item Of(Mesh m)
        {
            double b = 0; for (var s = 0; s < m.vertexBufferCount; s++) b += (double)m.vertexCount * m.GetVertexBufferStride(s); for (var s = 0; s < m.subMeshCount; s++) b += (double)m.GetIndexCount(s) * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
            return new Item { Kind = "mesh", Name = m.name, Mb = b * (m.isReadable ? 2 : 1) / 1048576, Note = $"{m.vertexCount} vertices{(m.isReadable ? " readable, counted twice" : "")}" };
        }
        static Item Of(AudioClip c)
        {
            var raw = (double)c.samples * c.channels * 2 / 1048576; var open = c.loadType == AudioClipLoadType.DecompressOnLoad && c.loadState == AudioDataLoadState.Loaded; return new Item { Kind = "sound", Name = c.name, Mb = open ? raw : 0, Note = $"{c.length:0.0} s {c.loadType} {c.loadState}, {raw:0.0} MB if decompressed" };
        }
        /// <summary>T_carbine_BC and T_carbine_N belong together.</summary>
        static string Family(Item i) { var p = i.Name.Split('_'); return i.Kind + " " + (p.Length > 2 ? p[0] + "_" + p[1] : p[0]); }

        public static void Write(ScenarioRunner t, string when)
        {
            var all = new List<Item>(); void Add<T>(Func<T, Item> of) where T : Object { foreach (var o in Resources.FindObjectsOfTypeAll<T>()) try { all.Add(of(o)); } catch (Exception e) { all.Add(new Item { Kind = "unreadable", Name = o ? o.name : "?", Note = e.Message }); } }
            Add<Texture>(Of); Add<Mesh>(Of); Add<AudioClip>(Of); var b = new StringBuilder(); const double mb = 1048576.0;
            var head = $"memory census {when}: footprint {Footprint:0} MB; Unity allocated {Profiler.GetTotalAllocatedMemoryLong() / mb:0}, reserved {Profiler.GetTotalReservedMemoryLong() / mb:0}, managed heap {Profiler.GetMonoUsedSizeLong() / mb:0} of {Profiler.GetMonoHeapSizeLong() / mb:0}; counted: {string.Join(", ", all.GroupBy(i => i.Kind).OrderByDescending(g => g.Sum(i => i.Mb)).Select(g => $"{g.Key} {g.Sum(i => i.Mb):0} MB in {g.Count()}"))}";
            b.AppendLine(head).AppendLine().AppendLine("FAMILIES"); foreach (var g in all.GroupBy(Family).OrderByDescending(g => g.Sum(i => i.Mb)).Take(60)) b.AppendLine($"{g.Sum(i => i.Mb),8:0.0} MB  {g.Count(),4}  {g.Key}");
            b.AppendLine().AppendLine("ITEMS"); foreach (var i in all.OrderByDescending(i => i.Mb).Take(200)) b.AppendLine($"{i.Mb,8:0.0} MB  {i.Kind,-13} {i.Name}  {i.Note}");
            var path = Path.Combine(t.OutDir, "memory_" + when + ".txt"); File.WriteAllText(path, b.ToString()); t.Log(head); t.Log("  in " + path);
        }
    }
}
