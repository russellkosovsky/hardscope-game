using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// What the Nuke of Zombies costs with 24 of the dead before the player: the same still moment with and without all its effects, by turns, so that whatever else the Mac is doing falls out, less what the map's own effects cost; the fastest tenth counts, because other work can only add time.
    ///   python3 -I Tools/app.py play NukeRingCost .swarm/cost --seconds 200 -- -hsTier 2      -hsPart NukeWave: only parts of that name
    /// </summary>
    public class NukeRingCost : ReelStage
    {
        public override MatchConfig Config => new() { mode = GameMode.Zombies, scene = "ZM_Blackridge" };
        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; QualitySettings.SetQualityLevel(int.Parse(ScenarioRunner.Arg("-hsTier", "2")), true); yield return Enter(Blackridge); var m = ZombiesMode.Current; m.TurnPowerOn(); Me.Invulnerable = true; m.Undead.ClearAll(); m.Undead.Pending = 0; Stage(4.4f, 0, 7.6f, 0); yield return Stand(Spot, G(9, 0, 1)); yield return W(7);
            var cam = Local.View; var urp = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline; var rt = Capture.Target(3456, 2234); var px = new Texture2D(1, 1); var clock = new System.Diagnostics.Stopwatch(); var vfx = GameObject.Find("Vfx"); var worst = 0.0; var only = ScenarioRunner.Arg("-hsPart", "");
            var others = 0.0; foreach (var after in new[] { -1f, 0.12f, 0.35f, 0.6f, 1f })
            {
                m.Undead.ClearAll(); m.Undead.Pending = 0; for (var i = 0; i < 24; i++) if (m.Undead.Spawn(UndeadKind.Walker, 100, UndeadGait.Walk) is { } z) z.HuntFrom(G(4f + i / 6 * 2.2f, (i % 6 - 2.5f) * 1.3f)); yield return W(0.5f); var from = Time.time; if (after > 0f) m.PowerUps.Collect(ZmPowerUp.Nuke, Me.transform.position); while (Time.time < from + SmallBomb.Breath + after) yield return null;
                var parts = vfx.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.name.Contains(only)).ToArray(); var air = vfx.GetComponentsInChildren<Volume>().Where(v => v.enabled && only == "").ToArray(); var lamps = vfx.GetComponentsInChildren<Light>().Where(l => l.enabled && only == "").ToArray(); var ms = new[] { new List<double>(), new List<double>() }; var scale = urp.renderScale; urp.renderScale = GraphicsApplier.Scale(GameSettings.Data.quality, 3456, 2234, 1f); Time.timeScale = 0;
                for (var i = 0; i < 204; i++)
                {
                    var on = i % 2 == 1; foreach (var p in parts) p.forceRenderingOff = !on; foreach (var v in air) v.enabled = on; foreach (var l in lamps) l.enabled = on; clock.Restart(); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old; RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; if (i > 3) ms[i % 2].Add(clock.Elapsed.TotalMilliseconds); yield return null;
                }
                foreach (var p in parts) p.forceRenderingOff = false; Time.timeScale = 1; urp.renderScale = scale; double Fast(int k) => ms[k].OrderBy(x => x).ElementAt(ms[k].Count / 10); var more = Fast(1) - Fast(0) - others; if (after < 0f) others = more; else worst = System.Math.Max(worst, more); T.Log($"{(after < 0f ? "no bomb, the map's own effects" : $"{after:0.00} s after the flash")}: {more:+0.00;-0.00} ms for {parts.Length} parts and {lamps.Length} lamps (frame {Fast(0):0.0} ms without them)"); yield return W(4);
            }
            // And in motion: the longest picture and the memory taken in the second before the click and in the two and a half after it.
            for (var round = 0; round < 3; round++)
            {
                m.Undead.ClearAll(); m.Undead.Pending = 0; for (var i = 0; i < 24; i++) if (m.Undead.Spawn(UndeadKind.Walker, 100, UndeadGait.Walk) is { } z) z.HuntFrom(G(4f + i / 6 * 2.2f, (i % 6 - 2.5f) * 1.3f)); yield return W(0.8f);
                float[] longest = new float[2], when = new float[2]; long[] bytes = new long[2]; for (var k = 0; k < 2; k++) { var from = Time.time; var used = System.GC.GetTotalMemory(false); if (k == 1) m.PowerUps.Collect(ZmPowerUp.Nuke, Me.transform.position); yield return null; while (Time.time < from + (k == 0 ? 1f : 2.5f)) { if (Time.unscaledDeltaTime > longest[k]) { longest[k] = Time.unscaledDeltaTime; when[k] = Time.time - from; } yield return null; } bytes[k] = System.GC.GetTotalMemory(false) - used; }
                T.Log($"round {round + 1}: longest picture {longest[0] * 1000f:0.0} ms before the click, {longest[1] * 1000f:0.0} ms after it (at {when[1]:0.00} s); memory {bytes[0] / 1024} kB in the second before, {bytes[1] / 1024} kB in 2.5 s after"); yield return W(5);
            }
            T.Expect(worst < 1.5, $"at most 1.5 ms more at its height ({worst:0.00})"); Object.Destroy(rt); Object.Destroy(px);
        }
    }
}
