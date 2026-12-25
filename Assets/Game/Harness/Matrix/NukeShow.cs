using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// The killstreak's bomb without a match around it, on every map, films of eight seconds: over water, sky, hills, city, by day, dusk and night. Names: N_map_yaw. -hsMaps dohz picks maps (Drydock, Outpost, Highline, Blackridge),
    /// -hsWays 1 only the first direction of each; -hsLeave 1 also quits a map two seconds after the flash: nothing of the bomb may follow into the next; -hsCost 1 takes no films
    /// but says what the bomb costs the GPU at four moments, at the size of a 16-inch MacBook Pro. F24 (ReelF) shows it in a real match, from the countdown to the result.
    /// </summary>
    public class NukeShow : ReelStage
    {
        static readonly (char key, string map, float x, float y, float z, float[] yaws)[] Places =
        {
            ('d', Drydock, -31.8f, 0, -9.8f, new[] { 180f, 60f }), ('o', Outpost, -10.9f, 0.2f, -25.4f, new[] { 15f, 200f }), ('h', Highline, 0, 0, 7.4f, new[] { 208f, 0f }), ('z', Blackridge, 4.4f, 0, 7.6f, new[] { 0f, 180f })
        };
        public override MatchConfig Config => On(Drydock);
        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; var maps = ScenarioRunner.Arg("-hsMaps", "dohz"); var ways = int.Parse(ScenarioRunner.Arg("-hsWays", "9")); var tier = ScenarioRunner.Arg("-hsTier"); if (tier != null) QualitySettings.SetQualityLevel(int.Parse(tier), true);
            foreach (var p in Places)
            {
                if (maps.IndexOf(p.key) < 0) continue; yield return Enter(p.map);
                for (var i = 0; i < p.yaws.Length && i < ways; i++) { Stage(p.x, p.y, p.z, p.yaws[i]); yield return Stand(Spot, Spot + Ahead * 20 + Vector3.up * 3.4f); yield return ScenarioRunner.Arg("-hsCost") != null ? Costs($"{p.map}, {p.yaws[i]:0} degrees") : Bang($"N_{p.key}_{p.yaws[i]:0}"); }
            }
            if (ScenarioRunner.Arg("-hsLeave") != null)
            {
                yield return Enter(Outpost); yield return Stand(Spot, Spot + Ahead * 20); Flash(Local.View.transform.position); yield return W(2); T.Expect(RenderSettings.sun && RenderSettings.sun.transform.IsChildOf(GameObject.Find("Vfx").transform), "the bomb is the sun for a moment");
                yield return Enter(Drydock); var sun = RenderSettings.sun; T.Expect(sun && sun.gameObject.scene == SceneManager.GetActiveScene(), "the next map has its own sun back"); var left = Bombs().ToArray(); T.Expect(left.Length > 0 && left.All(b => !b.gameObject.activeSelf), $"and the bomb is put away ({left.Length} found)");
            }
        }
        /// <summary>The same still moment with and without the bomb (its pictures, its light, its air; nothing else), by turns, so that whatever else the Mac is doing falls out; the fastest tenth counts, because other work can only add time.</summary>
        IEnumerator Costs(string where)
        {
            var here = Local.View.transform.position; var sun = RenderSettings.sun; Flash(here); var cam = Local.View; var urp = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline; var rt = Capture.Target(3456, 2234); var px = new Texture2D(1, 1); var clock = new System.Diagnostics.Stopwatch(); var flash = Time.time; var blown = false;
            foreach (var at in new[] { 1f, 2.4f, 3.4f, 3.9f })
            {
                while (Time.time < flash + at) { yield return null; if (!blown && Time.time >= flash + Bomb.Arrives) { blown = true; Services.Vfx.Play("explosion/nuke_wave", here, Quaternion.LookRotation(-Ahead)); } }
                var bomb = Bombs().Where(x => x.gameObject.activeSelf).ToArray(); var parts = bomb.SelectMany(x => x.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray(); var lamp = bomb.SelectMany(x => x.GetComponentsInChildren<Light>()).First(); var air = bomb.SelectMany(x => x.GetComponentsInChildren<Volume>()).First(); var shines = lamp.enabled; var ms = new[] { new List<double>(), new List<double>() }; var scale = urp.renderScale; urp.renderScale = GraphicsApplier.Scale(GameSettings.Data.quality, 3456, 2234, 1f); Time.timeScale = 0;
                for (var i = 0; i < 244; i++) { var on = i % 2 == 1; foreach (var p in parts) p.enabled = on; air.enabled = on; lamp.enabled = on && shines; RenderSettings.sun = on && shines ? lamp : sun; clock.Restart(); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old; RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; if (i > 3) ms[i % 2].Add(clock.Elapsed.TotalMilliseconds); yield return null; }
                Time.timeScale = 1; urp.renderScale = scale; double Fast(int k) => ms[k].OrderBy(x => x).ElementAt(ms[k].Count / 10); T.Log($"{where}, {at:0.0} s after the flash: {Fast(1) - Fast(0):+0.00;-0.00} ms for {parts.Length} parts (frame {Fast(0):0.0} ms without them)");
            }
            Object.Destroy(rt); Object.Destroy(px); yield return W(13);
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); IEnumerator Bytes(float until, long[] sum) { while (Time.time < until) { yield return null; sum[0] += gc.LastValue; sum[1]++; } }
            long[] calm = new long[2], blast = new long[2]; yield return Bytes(Time.time + 2.2f, calm); Flash(here); flash = Time.time; yield return W(1.2f); yield return Bytes(flash + 3.4f, blast);
            double a = calm[0] / (double)calm[1], b = blast[0] / (double)blast[1]; T.Log($"{where}: bytes a frame {a:0.0} before the flash, {b:0.0} while the cloud rises ({blast[1]} frames, counter {(gc.Valid ? "works" : "MISSING")})"); T.Expect(gc.Valid && b <= a + 1, "the bomb leaves no garbage"); yield return W(15);
        }
        /// <summary>The bomb's own copies in the pool of effects, running or put away.</summary>
        static IEnumerable<Transform> Bombs() => GameObject.Find("Vfx").transform.Cast<Transform>().Where(x => x.name.Contains("explosion_nuke"));
        void Flash(Vector3 here) { Services.Vfx.Play("explosion/nuke", new Vector3(here.x, 0, here.z) + Ahead * 900f, Quaternion.LookRotation(-Ahead)); Local.Player.Flash(1f, 0.95f); }
        IEnumerator Bang(string name)
        {
            var film = T.Film(name, name, 8, hud: false); yield return W(0.4f); var here = Local.View.transform.position; var flash = Time.time;
            Flash(here); while (Time.time < flash + Bomb.Arrives) yield return null;
            Services.Vfx.Play("explosion/nuke_wave", here, Quaternion.LookRotation(-Ahead)); Services.Vfx.Shake(here, 3f, 400f); yield return film; yield return W(9);
        }
    }
}
