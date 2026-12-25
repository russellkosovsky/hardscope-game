using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Why is it still in memory? Walks from every static field of the game's own code through everything it refers to, and names the way to each destroyed object and each model or skin that is held.
    /// A destroyed component that something still points to keeps its materials and meshes loaded. Slow, for scenarios only.
    /// </summary>
    public static class Held
    {
        public static List<string> Report(int most = 40)
        {
            var seen = new HashSet<object>(ByReference.I); var queue = new Queue<(object o, string way, int depth)>(); var lines = new Dictionary<string, (int n, string way)>();
            foreach (var type in Ours())
            {
                foreach (var f in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) if (!f.IsLiteral && !Bare(f.FieldType)) { object v; try { v = f.GetValue(null); } catch { continue; } Add(v, type.Name + "." + f.Name, 0); }
            }
            void Add(object o, string way, int depth) { if (o == null || o is string || o is Type || o is MemberInfo || depth > 24 || o.GetType().IsPrimitive || o.GetType().IsEnum || !o.GetType().IsValueType && !seen.Add(o)) return; queue.Enqueue((o, way, depth)); }
            void Note(string what, string way) => lines[what] = lines.TryGetValue(what, out var l) ? (l.n + 1, l.way) : (1, way);
            while (queue.Count > 0 && seen.Count < 2000000)
            {
                var (o, way, depth) = queue.Dequeue(); var t = o.GetType();
                if (o is Object u)
                {
                    var gone = !u; if (gone) Note("destroyed " + t.Name, way); else if (o is Texture or Mesh or Material) { Note("asset " + t.Name, way); continue; }
                    if (!gone && o is not (MonoBehaviour or ScriptableObject)) { if (o is GameObject g && !g.scene.IsValid()) Note("prefab " + g.name, way); continue; }
                }
                foreach (var (x, step) in Steps(o)) Add(x, way + step, depth + 1);
            }
            return lines.OrderBy(l => l.Key.StartsWith("destroyed") ? 0 : l.Key.StartsWith("prefab") ? 1 : 2).ThenByDescending(l => l.Value.n).Take(most).Select(l => $"{l.Value.n} x {l.Key}  <- {l.Value.way}").ToList();
        }
        /// <summary>
        /// Only our own types. Reading a static field runs the static constructor of a type that nobody has used yet, and one of Unity's makes a ProfilerMarker with metadata there, which crashes a release player (23 December, with a crash window on the owner's screen).
        /// Of Unity's types only those that are in use since the start of the game: whoever still listens to their events is held by them.
        /// </summary>
        static IEnumerable<Type> Ours() => AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("Hardscope")).SelectMany(a => { try { return a.GetTypes(); } catch (ReflectionTypeLoadException) { return Type.EmptyTypes; } }).Where(t => !t.ContainsGenericParameters);
        static readonly Type[] Known = { typeof(UnityEngine.SceneManagement.SceneManager), typeof(UnityEngine.Rendering.RenderPipelineManager), typeof(Canvas) };
        static readonly Dictionary<Type, bool> Plain = new();
        /// <summary>Holds nobody, so it is not even read: numbers, structs of numbers, pointers, and everything of the profiler.</summary>
        static bool Bare(Type t)
        {
            if (t.IsPrimitive || t.IsEnum || t.IsPointer || t.IsByRef || t.Namespace == "Unity.Profiling") return true; if (!t.IsValueType) return t == typeof(string) || t.IsArray && Bare(t.GetElementType()); if (Plain.TryGetValue(t, out var is_)) return is_;
            Plain[t] = true; return Plain[t] = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).All(f => Bare(f.FieldType));
        }

        /// <summary>Everything an object refers to by itself, with the name of the way.</summary>
        static IEnumerable<(object x, string step)> Steps(object o)
        {
            var t = o.GetType();
            if (o is Delegate d) { foreach (var one in d.GetInvocationList()) yield return (one.Target, $" -> {one.Method.DeclaringType?.Name}.{one.Method.Name}"); yield break; }
            if (o is Array array) { if (!Bare(t.GetElementType())) { var i = 0; foreach (var x in array) { yield return (x, "[]"); if (++i > 20000) break; } } yield break; }
            if (o is IDictionary map) { foreach (DictionaryEntry e in map) { yield return (e.Key, ".key"); yield return (e.Value, "[]"); } yield break; }
            if (t.Namespace is { } ns && (ns.StartsWith("System.Reflection") || ns.StartsWith("System.Threading") || ns.StartsWith("UnityEngine.UIElements"))) yield break;
            for (var b = t; b != null && b != typeof(object) && b != typeof(MonoBehaviour) && b != typeof(ScriptableObject); b = b.BaseType)
                foreach (var f in b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) if (!Bare(f.FieldType)) { object v; try { v = f.GetValue(o); } catch { continue; } yield return (v, "." + f.Name); }
        }

        /// <summary>What an asset or a living object brings along on the engine's side: materials, their textures, the whole model a part belongs to.</summary>
        static IEnumerable<Object> Uses(Object u)
        {
            switch (u)
            {
                case Material m: foreach (var id in m.GetTexturePropertyNameIDs()) yield return m.GetTexture(id); break;
                case Sprite p: yield return p.texture; break;
                case GameObject g: foreach (var c in g.GetComponentsInChildren<Component>(true)) if (c is MonoBehaviour or Renderer or Light) yield return c; break;
                case Component c:
                    if (c is Renderer r) foreach (var m in r.sharedMaterials) yield return m; if (c is Light l) yield return l.cookie; if (!c.gameObject.scene.IsValid()) yield return c.transform.root.gameObject; break;
            }
        }

        /// <summary>Megabytes of a texture on the graphics side, from its size and format: in a release build the engine does not say.</summary>
        public static double Mb(Texture x)
        {
            double Bytes(GraphicsFormat f, int slices, int mips)
            {
                double bw = Mathf.Max(1, GraphicsFormatUtility.GetBlockWidth(f)), bh = Mathf.Max(1, GraphicsFormatUtility.GetBlockHeight(f)), size = GraphicsFormatUtility.GetBlockSize(f), sum = 0;
                for (var m = 0; m < Mathf.Max(1, mips); m++) sum += Math.Ceiling(Math.Max(1, x.width >> m) / bw) * Math.Ceiling(Math.Max(1, x.height >> m) / bh) * size; return sum * slices;
            }
            if (x is RenderTexture r)
            {
                if (!r.IsCreated()) return 0; var aa = Mathf.Max(1, r.antiAliasing); var deep = Mathf.Max(1, r.volumeDepth);
                return (Bytes(r.graphicsFormat, deep, r.useMipMap ? r.mipmapCount : 1) + (r.depthStencilFormat != GraphicsFormat.None ? (double)r.width * r.height * deep * 4 : 0)) * aa / 1048576;
            }
            return Bytes(x.graphicsFormat, x switch { Cubemap => 6, Texture2DArray a => a.depth, Texture3D v => v.depth, CubemapArray c => c.cubemapCount * 6, _ => 1 }, x.mipmapCount) / 1048576;
        }

        static string Name(Texture x) => $"{(x is RenderTexture ? "target " : "")}{x.name} {x.width}x{x.height}";
        /// <summary>The textures that are loaded now, by name, because a scene that is loaded again has new objects: for a comparison later.</summary>
        public static Dictionary<string, int> Now() { var all = new Dictionary<string, int>(); foreach (var x in Resources.FindObjectsOfTypeAll<Texture>()) all[Name(x)] = all.GetValueOrDefault(Name(x)) + 1; return all; }

        /// <summary>
        /// The textures that were not there before, and who holds them: for each static field and each living object the megabytes that hang on it, most first, with the way to its largest texture. One texture can hang on several.
        /// "nobody known" is held by the engine itself, or was made in code and marked to be kept.
        /// </summary>
        public static List<string> Textures(Dictionary<string, int> before, int most = 12)
        {
            var had = new Dictionary<string, int>(before); var more = new HashSet<object>(ByReference.I); var targets = new List<Texture>();
            foreach (var x in Resources.FindObjectsOfTypeAll<Texture>()) { if (had.TryGetValue(Name(x), out var n) && n > 0) { had[Name(x)] = n - 1; continue; } if (Mb(x) < 0.001) continue; if (x is RenderTexture) targets.Add(x); else more.Add(x); }
            var things = new List<object>(); var next = new List<List<int>>(); var number = new Dictionary<object, int>(ByReference.I); var roots = new List<(string name, int at)>(); var steps = new List<(int from, string step)>();
            int Put(object o, int from, string step)
            {
                if (o == null || o is string || o is Type || o is MemberInfo || o.GetType().IsPrimitive || o.GetType().IsEnum) return -1; var known = !o.GetType().IsValueType; if (known && number.TryGetValue(o, out var at)) return at;
                at = things.Count; things.Add(o); next.Add(null); steps.Add((from, step)); if (known) number[o] = at; return at;
            }
            void Root(object o, string name) { var at = Put(o, -1, name); if (at >= 0) roots.Add((name, at)); }
            foreach (var type in Ours().Concat(Known))
                foreach (var f in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) if (!f.IsLiteral && !Bare(f.FieldType)) { object v; try { v = f.GetValue(null); } catch { continue; } Root(v, type.Name + "." + f.Name); }
            foreach (var c in Resources.FindObjectsOfTypeAll<Component>()) if ((c is MonoBehaviour or Renderer or Light) && c.gameObject.scene.IsValid()) Root(c, $"object {c.transform.root.name} in {c.gameObject.scene.name}");
            for (var i = 0; i < things.Count && things.Count < 1500000; i++)
            {
                var o = things[i]; if (o is Texture) continue; var to = next[i] = new List<int>(); void Add(object x, string step) { var at = Put(x, i, step); if (at >= 0) to.Add(at); }
                if (o is Object u) { if (u) foreach (var x in Uses(u)) Add(x, " -> " + (x ? x.name : "")); if (o is not (MonoBehaviour or ScriptableObject)) continue; }
                foreach (var (x, step) in Steps(o)) Add(x, step);
            }
            string Way(int at) { var way = ""; for (var k = 0; at >= 0 && k < 40; k++) { way = steps[at].step + way; at = steps[at].from; } return way.Length > 260 ? way[..170] + " ... " + way[^80..] : way; }
            var lines = new List<(double mb, string text)>(); var found = new HashSet<object>(ByReference.I); var mark = new int[things.Count]; var round = 0; var queue = new Queue<int>();
            foreach (var g in roots.GroupBy(r => r.name))
            {
                round++; queue.Clear(); double mb = 0, big = -1; var n = 0; var most1 = -1; foreach (var r in g) if (mark[r.at] != round) { mark[r.at] = round; queue.Enqueue(r.at); }
                while (queue.Count > 0) { var at = queue.Dequeue(); if (more.Contains(things[at])) { var size = Mb((Texture)things[at]); found.Add(things[at]); mb += size; n++; if (size > big) { big = size; most1 = at; } } if (next[at] is { } to) foreach (var x in to) if (mark[x] != round) { mark[x] = round; queue.Enqueue(x); } }
                if (n > 0) lines.Add((mb, $"{mb:0.0} MB in {n} textures <- {g.Key}   ({Name((Texture)things[most1])} by {Way(most1)})"));
            }
            var lost = more.Where(x => !found.Contains(x)).Cast<Texture>().OrderByDescending(Mb).ToList(); if (lost.Count > 0) lines.Add((lost.Sum(Mb), $"{lost.Sum(Mb):0.0} MB in {lost.Count} textures <- nobody known   ({string.Join(", ", lost.Take(8).Select(x => $"{Name(x)} {Mb(x):0.0} {x.hideFlags}"))})"));
            if (things.Count >= 1500000) lines.Add((double.MaxValue, "stopped after 1.5 million objects: there may be more holders"));
            var top = lines.OrderByDescending(l => l.mb).Take(most).Select(l => l.text).ToList(); string Largest(IEnumerable<Texture> l) => string.Join(", ", l.OrderByDescending(Mb).Take(6).Select(x => $"{Name(x)} {Mb(x):0.0}"));
            top.Insert(0, $"{more.Count} textures more than before, {more.Cast<Texture>().Sum(Mb):0.0} MB, the largest: {Largest(more.Cast<Texture>())}. Render targets are not in that number: {targets.Sum(Mb):0.0} MB more, the largest: {Largest(targets)}"); return top;
        }

        sealed class ByReference : IEqualityComparer<object> { public static readonly ByReference I = new(); bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b); int IEqualityComparer<object>.GetHashCode(object o) => RuntimeHelpers.GetHashCode(o); }
    }
}
