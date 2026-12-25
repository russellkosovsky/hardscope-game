using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A scenario that records the real mix to WAV files, never to the speakers. Start with AudioService.Tape(true), end with Tape(false).</summary>
    public abstract class TapeScenario : Scenario
    {
        protected ScenarioRunner Runner; List<float> _tape;
        /// <summary>Loudest 0.2 s of the last recording, dB.</summary>
        protected float Loud;

        protected IEnumerator Pump()
        {
            yield return null; var n = AudioRenderer.GetSampleCountForCaptureFrame() * 2; if (n <= 0) yield break; var b = new NativeArray<float>(n, Allocator.Temp); AudioRenderer.Render(b); if (_tape != null) for (var i = 0; i < n; i++) _tape.Add(b[i]); b.Dispose();
        }
        protected IEnumerator Record(string name, float seconds, Action<float> each)
        {
            _tape = new List<float>((int)(seconds * 96000) + 9600); var start = Time.time; while (Time.time - start < seconds) { each(Time.time - start); yield return Pump(); }
            var peak = 0f; var hot = 0; foreach (var v in _tape) { var p = Mathf.Abs(v); if (p > peak) peak = p; if (p >= 0.979f) hot++; } Runner.Expect(peak < 0.979f || hot < 3, $"{name}: peak {20 * Mathf.Log10(Mathf.Max(peak, 1e-6f)):0.0} dBFS, {hot} clipped samples");
            var w = 0.0; var top = 0.0; for (var i = 0; i < _tape.Count; i++) { w += _tape[i] * _tape[i]; if (i % 19200 == 19199) { top = Math.Max(top, w / 19200); w = 0; } } Loud = (float)(10 * Math.Log10(top + 1e-12)); Save(Path.Combine(Runner.OutDir, name + ".wav"), _tape); _tape = null;
        }
        static void Save(string path, List<float> x)
        {
            using var w = new BinaryWriter(File.Create(path)); var bytes = x.Count * 2; w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(AudioSettings.outputSampleRate); w.Write(AudioSettings.outputSampleRate * 4); w.Write((short)4); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(bytes);
            foreach (var v in x) w.Write((short)Mathf.Clamp(v * 32767f, -32768f, 32767f));
        }
    }
}
