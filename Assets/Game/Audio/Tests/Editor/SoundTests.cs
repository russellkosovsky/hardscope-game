using System.Linq;
using System.Reflection;
using Hardscope.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    public class SoundTests
    {
        [Test] public void Falloff_starts_full_only_falls_and_ends_silent()
        {
            var last = 1f; Assert.AreEqual(1f, Voice.Falloff(3f, 9f, 170f));
            for (var d = 9f; d <= 170f; d += 0.5f) { var g = Voice.Falloff(d, 9f, 170f); Assert.LessOrEqual(g, last + 1e-5f, $"at {d} m"); last = g; }
            Assert.AreEqual(0f, Voice.Falloff(170f, 9f, 170f)); Assert.Greater(Voice.Falloff(60f, 9f, 170f), 0.2f, "a rifle 60 m away must stay audible");
        }

        [Test] public void Limiter_never_passes_its_ceiling_and_leaves_quiet_sound_alone()
        {
            var go = new GameObject("limiter"); go.AddComponent<AudioListener>(); var l = go.AddComponent<MasterLimiter>(); var run = typeof(MasterLimiter).GetMethod("OnAudioFilterRead", BindingFlags.NonPublic | BindingFlags.Instance);
            float Peak(float level) { var top = 0f; for (var b = 0; b < 200; b++) { var x = new float[512]; for (var i = 0; i < 256; i++) x[i * 2] = x[i * 2 + 1] = level * Mathf.Sin((b * 256 + i) * 0.07f) * (b % 20 < 3 ? 1f : 0.2f); run.Invoke(l, new object[] { x, 2 }); if (b > 2) foreach (var v in x) top = Mathf.Max(top, Mathf.Abs(v)); } return top; }
            Assert.Less(Peak(8f), 0.95f, "18 dB too loud still has to fit"); for (var i = 0; i < 40; i++) Peak(0f); Assert.AreEqual(0.4f, Peak(0.4f), 0.01f); Object.DestroyImmediate(go);
        }

        [Test] public void Bank_covers_every_cue_and_every_clip_exists()
        {
            var b = SoundBank.Instance; Assert.IsTrue(b); Assert.IsEmpty(SoundBankBuilder.Missing(b)); Assert.IsEmpty(b.cues.Where(c => c.clips.Length == 0 || c.clips.Any(x => !x)).Select(c => c.id)); Assert.IsEmpty(b.cues.Where(c => c.volume > 0f).Select(c => c.id));
            Assert.IsEmpty(b.cues.Where(c => c.far > 0f && c.bus != AudioBus.Music && c.clips.Any(x => x.channels > 1) && c.clips.Length > 1 && c.id.StartsWith("weapon/") && c.id.EndsWith("_3p")).Select(c => c.id), "third-person shots must be mono");
        }
    }
}
