using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// What the living ruin costs in the worst rooms: the same picture with and without all of it, by turns, the fastest tenth counts because other work on the Mac can only add time. Then the director's own time and garbage while one walks.
    ///   app.py play DreadCost .swarm/cost --seconds 300 -- -hsDread $PWD/.swarm/dread.bundle [-hsTier 2]
    /// </summary>
    public class DreadCost : DreadStage
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; var tier = int.Parse(ScenarioRunner.Arg("-hsTier", "2")); QualitySettings.SetQualityLevel(tier, true); yield return Quiet(); var worst = 0.0;
            Put("BarrelFire", -15.6f, 0, -9.6f); Put("CandleHeap", -20, 0, -8); Put("CurtainTorn", -19, 0, -10.8f); Put("SnowIn", -19, 0.8f, -10.75f); Put("MoonBeam", -19, 2.2f, -10.8f); Put("DustRoom", -19, 0, -5); Put("Papers", -17, 0, -3); Put("Drip", -21, 0, -3, 0, 1, 4.6f); Put("Drip", -16, 0, -1, 0, 1, 4.6f); Put("SheetBody", -20, 0, 0, 90); Put("Flies", -20, 0.2f, 0); Put("PaintingTurns", -23.7f, 1.9f, -2, 90);
            Put("LampSwing", 45, -2.42f, -1); Put("LampDying", 47.4f, -2.42f, -4, 90); Put("CableSparks", 43, -2.42f, -5); Put("Drip", 44, Deep, -3, 0, 1, 3.15f); Put("AshRoom", 45, Deep, -3); Put("SmokeThin", 47, Deep, -6); Put("EmberBeam", 43, Deep, -6, 30);
            var urp = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline; var scale = urp.renderScale; urp.renderScale = Mathf.Min(1f, Mathf.Sqrt(Pixels[tier] / (3456f * 2234f))); var rt = Capture.Target(3456, 2234); var px = new Texture2D(1, 1); var clock = new System.Diagnostics.Stopwatch();
            foreach (var (name, x, y, z, yaw) in new[] { ("dining room", -15.4f, 0f, 0.2f, 212f), ("bunker", 48.6f, Deep, 1.6f, 214f), ("lawn in snow", 0f, 0f, -14.4f, 182f) })
            {
                Stand(x, y, z, yaw); yield return new WaitForSeconds(3f); T.Shot("cost_" + name.Replace(' ', '_'), Eye, 1280, 828); var rs = DreadPiece.All.SelectMany(p => p.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray(); var ls = DreadPiece.All.Where(p => p.lamp && p.lamp.enabled).SelectMany(p => p.GetComponentsInChildren<Light>()).ToArray(); bool Drawn(Renderer r, string what) => r.sharedMaterial && r.sharedMaterial.shader.name.EndsWith(what);
                var parts = new (string what, Renderer[] rs, Light[] ls, bool snow)[] { ("everything", rs, ls, true), ("lamps", new Renderer[0], ls, false), ("their shadows", null, ls, false), ("dust, smoke, fire", rs.Where(r => Drawn(r, "Air")).ToArray(), new Light[0], false), ("moonbeams", rs.Where(r => Drawn(r, "Beam")).ToArray(), new Light[0], false), ("curtains", rs.Where(r => Drawn(r, "Cloth")).ToArray(), new Light[0], false), ("snow", new Renderer[0], new Light[0], true) };
                foreach (var part in parts)
                {
                    var on = new List<double>(); var off = new List<double>(); var kinds = part.ls.Select(l => l.shadows).ToArray(); for (var i = 0; i < 124; i++)
                    {
                        var with = i % 2 == 1; if (part.rs == null) for (var k = 0; k < part.ls.Length; k++) part.ls[k].shadows = with ? kinds[k] : LightShadows.None; else { foreach (var r in part.rs) r.forceRenderingOff = !with; foreach (var l in part.ls) l.enabled = with; } if (part.snow) D.Weather.enabled = with; yield return null;
                        clock.Restart(); var old = Eye.targetTexture; Eye.targetTexture = rt; Eye.Render(); Eye.targetTexture = old; RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; if (i > 3) (with ? on : off).Add(clock.Elapsed.TotalMilliseconds);
                    }
                    if (part.rs == null) for (var k = 0; k < part.ls.Length; k++) part.ls[k].shadows = kinds[k]; else { foreach (var r in part.rs) r.forceRenderingOff = false; foreach (var l in part.ls) l.enabled = true; } D.Weather.enabled = true;
                    double Fast(List<double> l) => l.OrderBy(v => v).Take(l.Count / 6).Average(); var more = Fast(on) - Fast(off); if (part.what == "everything") worst = System.Math.Max(worst, more); T.Log($"{name}, tier {tier}, {part.what}: {more:+0.00;-0.00} ms ({more / Fast(off):+0.0 %;-0.0 %} of {Fast(off):0.00}; {part.rs?.Length ?? 0} renderers, {part.ls.Length} lamps)");
                }
            }
            urp.renderScale = scale; Object.Destroy(rt); Object.Destroy(px);
            // The processor: the same frame many times over, once to warm up.
            Stand(-15.4f, 0, 0.2f, 212); yield return new WaitForSeconds(2f); { var idle = System.GC.GetTotalMemory(true); clock.Restart(); while (clock.Elapsed.TotalMilliseconds < 8) { } T.Log($"doing nothing for 8 ms: {System.GC.GetTotalMemory(false) - idle} bytes"); } foreach (var round in new[] { "warming up", "counts" }) { var before = System.GC.GetTotalMemory(true); clock.Restart(); for (var i = 0; i < 2000; i++) D.Tick(); var ms = clock.Elapsed.TotalMilliseconds / 2000; T.Log($"director and {DreadPiece.All.Count} pieces, {DreadPiece.All.Count(p => p.Awake_)} awake, {round}: {ms:0.0000} ms and {(System.GC.GetTotalMemory(false) - before) / 2000.0:0.0} bytes a tick"); } T.Expect(worst < 1.0, $"under 1 ms in the worst room ({worst:0.00})");
        }
        /// <summary>What GraphicsApplier draws at most in each tier.</summary>
        static readonly float[] Pixels = { 1.0e6f, 1.5e6f, 2.3e6f, 4.2e6f };
    }
}
