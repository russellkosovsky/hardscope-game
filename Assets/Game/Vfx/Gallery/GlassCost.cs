using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What broken glass costs in a running match with every picture drawn. breaks: one pane after another shot to pieces, the main thread. frag: a frag in front of the longest rows of windows, every frame before and after, then the same
    /// again where no glass is left. gpu: one pane in the air, all panes around it, and what lies about at the player's feet. Tools/perf.sh with HS_SCENARIO=GlassCost; -hsParts breaks,frag,gpu
    /// </summary>
    public class GlassCost : CostCheck
    {
        List<(GlassPane p, float s)> _best; readonly ProfilerRecorder[] _memory = new[] { "Total Used Memory", "Gfx Used Memory", "GC Used Memory", "System Used Memory" }.Select(n => ProfilerRecorder.StartNew(ProfilerCategory.Memory, n)).ToArray();
        void Memory(string when) => _t.Log($"cost memory {when}: {string.Join(", ", _memory.Select((r, i) => $"{new[] { "used", "graphics", "managed", "process" }[i]} {r.LastValue / 1048576f:0}"))} MB");
        static void Shoot(GlassPane p, float s) => p.ApplyDamage(new DamageInfo { Type = DamageType.Bullet, Point = p.Centre, Direction = -p.Normal * s, Normal = p.Normal * s, Amount = 30 });
        static float Spent() { var s = GlassService.SpentMs; GlassService.SpentMs = 0; return s; }
        static bool Stands(GlassPane p) => p.IsAlive && !p.PiecesFall && p.Now != GlassPane.State.Crazed;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _pictures = ScenarioRunner.Arg("-hsPictures") == "1"; yield return Begin(t); if (!Ready) yield break; yield return Tier(2, 3456, 2234); var parts = ScenarioRunner.Arg("-hsParts", "breaks,frag,gpu"); Memory("at the start"); t.Log($"cost panes found in {GlassService.FindMs:0} ms while the map loads");
            _best = GlassService.Panes.Where(p => p.Now == GlassPane.State.Whole && p.Height > 0.3f && Mathf.Abs(p.Normal.y) < 0.1f).SelectMany(p => new[] { 1f, -1f }.Select(s => (p, s))).Where(x => Physics.Raycast(x.p.Centre + x.p.Normal * (x.s * 1.6f), Vector3.down, out var h, 3f, 1 << Layers.Default) && h.normal.y > 0.9f && !Physics.Raycast(x.p.Centre + x.p.Normal * (x.s * 0.1f), x.p.Normal * x.s, 2.6f, 1 << Layers.Default)).ToList(); if (_best.Count == 0) { t.Fail("no pane to stand before"); yield break; }
            if (parts.Contains("breaks")) yield return Breaks(); if (parts.Contains("frag")) yield return Frags(); Memory("with the glass broken"); if (parts.Contains("gpu")) yield return Gpu(); Time.timeScale = 1; GraphicsApplier.Preview(-1);
        }

        /// <summary>Panes from all over the map, each the only one for a while, so that it comes down in full. "break" is the call that brings it down, "frame" everything glass did in the dearest frame.</summary>
        IEnumerator Breaks()
        {
            var all = _best.GroupBy(x => x.p).Select(g => g.First()).ToList(); var worst = new List<(float one, float frame, string what)>(); var cracks = new List<float>(); var many = Mathf.Min(24, all.Count);
            for (var k = 0; k < many; k++)
            {
                var (p, s) = all[k * all.Count / many]; if (!Stands(p)) continue; Look(p.Centre + p.Normal * (s * 1.9f), Quaternion.LookRotation(-p.Normal * s)); var t0 = Time.time; while (Time.time < t0 + 0.9f) { Draw(); yield return null; }
                Spent(); GlassService.BreakMs = 0; float one = 0, frame = 0; var made = GlassService.PiecesMade; var next = Time.time; var end = Time.time + 1.6f; while (Time.time < end) { if (Stands(p) && Time.time >= next) { next = Time.time + 0.12f; Shoot(p, s); } Draw(); yield return null; var m = Spent(); if (Stands(p)) { if (m > 0.1f) cracks.Add(m); } else { frame = Mathf.Max(frame, m); one = Mathf.Max(one, GlassService.BreakMs); } GlassService.BreakMs = 0; }
                worst.Add((one, frame, $"{p.Width:0.00} x {p.Height:0.00} m, {GlassService.PiecesMade - made} pieces"));
            }
            string Of(IEnumerable<float> v) { var l = v.ToList(); return l.Count == 0 ? "none" : $"median {Q(l, .5f):0.00}, worst {l.Max():0.00}"; }
            _t.Log($"cost breaks, {worst.Count} panes one by one: call {Of(worst.Select(x => x.one))}; dearest frame {Of(worst.Select(x => x.frame))} ms; a hole with cracks {Of(cracks)} ms; load average {Load:0}"); foreach (var x in worst.OrderByDescending(x => x.frame).Take(4)) _t.Log($"cost   {x.frame:0.00} ms in one frame, {x.one:0.00} in the call: {x.what}");
        }

        IEnumerator Frags()
        {
            var rows = _best.Where(x => Stands(x.p)).Select(x => (x.p, x.s, n: GlassService.Panes.Count(q => q.IsAlive && Vector3.Dot(q.Normal, x.p.Normal) is > 0.9f or < -0.9f && (q.Centre - x.p.Centre).sqrMagnitude < 30f))).OrderByDescending(x => x.n).ToList(); var taken = new List<Vector3>();
            foreach (var (p, s, n) in rows)
            {
                if (taken.Count == 3) break; if (taken.Any(q => (q - p.Centre).sqrMagnitude < 144f)) continue; taken.Add(p.Centre); var eye = p.Centre + p.Normal * (s * 2.4f); if (!Physics.Raycast(p.Centre + p.Normal * (s * 1.6f), Vector3.down, out var g, 4f, 1 << Layers.Default)) continue;
                for (var again = 0; again < 2; again++) yield return Moment($"{taken.Count}, {(again == 0 ? $"beside {n} panes" : "again, no glass left")}", eye, Quaternion.LookRotation(p.Centre + Vector3.down * 0.3f - eye), () => Ballistics.Explode(g.point + Vector3.up * 0.2f, 6f, 0, null, null));
            }
        }
        /// <summary>Every frame of the second before something happens and the two and a half after it.</summary>
        IEnumerator Moment(string what, Vector3 eye, Quaternion look, Action act)
        {
            Look(eye, look); for (var i = 0; i < 30; i++) { Draw(); yield return null; } var ids = new List<int>(); List<float> frame = new(), game = new(), glass = new(); var at = 0; var whole = GlassService.Panes.Count(p => p.Now == GlassPane.State.Whole); var made = GlassService.PiecesMade; Spent(); double start = Time.realtimeSinceStartupAsDouble, last = start, before = Cpu;
            while (last < start + 3.5) { if (at == 0 && last > start + 1) { at = frame.Count; act(); } yield return null; game.Add((float)(Cpu - before)); ids.Add(Draw()); before = Cpu; glass.Add(Spent()); var now = Time.realtimeSinceStartupAsDouble; frame.Add((float)(now - last) * 1000); last = now; }
            GpuClock.Begin(); GpuClock.Wait(ids[^1]); var gpu = ids.Select(i => GpuClock.Read(i).gpu).ToList(); string Worst(List<float> v) => $"{v.Take(at).Max():0.0} / {v.Skip(at).Max():0.0}";
            _t.Log($"cost frag {what}: {whole - GlassService.Panes.Count(p => p.Now == GlassPane.State.Whole)} hit, {GlassService.PiecesMade - made} pieces; worst frame before / after {Worst(frame)}, game {Worst(game)}, glass {glass.Skip(at).Max():0.00}, gpu {Worst(gpu)} ms; median frame {Q(frame.Take(at).ToList(), .5f):0.0} / {Q(frame.Skip(at).ToList(), .5f):0.0}; over 16 ms {frame.Take(at).Count(f => f > 16)} / {frame.Skip(at).Count(f => f > 16)}, the dearest {frame.IndexOf(frame.Skip(at).Max()) - at} frames after; load average {Load:0}");
        }

        IEnumerator Gpu()
        {
            var left = _best.Where(x => Stands(x.p)).ToList(); if (left.Count == 0) { _t.Log("cost no whole pane left for the GPU"); yield break; }
            var (pane, side) = left.OrderByDescending(x => Mathf.Min(1.7f, x.p.Width * x.p.Height) * 10 + left.Count(y => y.s == x.s && (y.p.Centre - x.p.Centre).sqrMagnitude < 9f)).First(); var eye = pane.Centre + pane.Normal * (side * 1.9f); var near = left.Where(x => x.p != pane && (x.p.Centre - pane.Centre).sqrMagnitude < 9f).Select(x => x.p).Distinct().ToList();
            Look(eye, Quaternion.LookRotation(pane.Centre - eye)); _place = "pane"; Services.Audio.SetMuffle(0); yield return new WaitForSecondsRealtime(0.5f); yield return Take(); _full = _now; _t.Log($"cost view of a whole pane of {pane.Width:0.00} x {pane.Height:0.00} m: gpu {_now.Gpu:0.0} ms");
            Shoot(pane, side); yield return null; yield return null; Time.timeScale = 0.02f; yield return new WaitForSecondsRealtime(0.4f); yield return Take(); _t.Log($"cost the same pane {pane.Now}: gpu {_now.Gpu:0.0} ms"); if (_pictures) Picture(_t, "glass_crazed", 1728, false);
            var many = GlassService.PiecesAlive; Time.timeScale = 1; for (var i = 0; i < 6 && Stands(pane); i++) Shoot(pane, side); yield return new WaitForSeconds(0.3f); if (!pane.PiecesFall) yield return _t.Until(() => pane.PiecesFall, 2, "the pane falls"); Time.timeScale = 0.02f; _t.Log($"cost one pane, {GlassService.PiecesAlive - many} pieces in the air or down"); yield return Take(); _full = _now; for (var i = 0; i < 2; i++) yield return Row("one falling pane", () => GlassService.Show(false), () => GlassService.Show(true)); if (_pictures) Picture(_t, "glass_falling1", 1728, false);
            Time.timeScale = 1; foreach (var p in near) for (var i = 0; i < 6 && Stands(p); i++) Shoot(p, side); yield return new WaitForSeconds(0.45f); Time.timeScale = 0.02f; _place = "falling"; _t.Log($"cost {near.Count} more panes, {GlassService.PiecesAlive - many} pieces in the air or down"); yield return Take(); _full = _now; for (var i = 0; i < 2; i++) yield return Row("pieces of glass, falling", () => GlassService.Show(false), () => GlassService.Show(true)); if (_pictures) Picture(_t, "glass_falling", 1728, false);
            Time.timeScale = 1; yield return new WaitForSeconds(2.5f); Time.timeScale = 0.02f; Look(eye, Quaternion.LookRotation(pane.Centre + Vector3.down * 1.5f - eye)); _place = "lying"; yield return new WaitForSecondsRealtime(0.5f); _t.Log($"cost {GlassService.PiecesAlive} pieces lie about"); yield return Take(); _full = _now; for (var i = 0; i < 2; i++) yield return Row("pieces of glass, lying", () => GlassService.Show(false), () => GlassService.Show(true)); if (_pictures) Picture(_t, "glass_lying", 1728, false);
        }
    }
}
