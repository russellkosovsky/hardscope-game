using UnityEngine;

namespace Hardscope
{
    /// <summary>The ring of struck steel, made from a handful of decaying partials, heard late from far plates as in life.</summary>
    public static class RangeSound
    {
        static AudioClip[] _rings; static AudioSource[] _voices; static int _next;
        /// <summary>size: 1 = a small plate, 0 = a big gong.</summary>
        public static void Ring(Vector3 at, float size, float loud = 1f)
        {
            if (_rings == null || !_rings[0]) { _rings = new[] { Make(410, 2.2f), Make(690, 1.5f), Make(1080, 1f) }; _voices = null; }
            if (_voices == null || !_voices[0]) { _voices = new AudioSource[8]; var root = new GameObject("RangeSound").transform; for (var i = 0; i < 8; i++) { var s = new GameObject("Voice").AddComponent<AudioSource>(); s.transform.SetParent(root); s.playOnAwake = false; s.spatialBlend = 1; s.minDistance = 6; s.maxDistance = 260; s.rolloffMode = AudioRolloffMode.Logarithmic; s.dopplerLevel = 0; _voices[i] = s; } }
            var v = _voices[_next++ & 7]; v.transform.position = at; v.clip = _rings[Mathf.Clamp(Mathf.RoundToInt(size * 2), 0, 2)]; v.pitch = Random.Range(0.96f, 1.04f); var d = GameSettings.Data; v.volume = loud * d.sfx * d.master; var ear = Local.View ? Vector3.Distance(Local.View.transform.position, at) : 0; v.PlayDelayed(ear / 343f);
        }
        static AudioClip Make(float hz, float seconds)
        {
            const int rate = 44100; var n = (int)(rate * seconds); var data = new float[n]; var r = new System.Random((int)hz); (float f, float a, float d)[] partials = { (1f, 0.5f, 3.2f), (1.52f, 0.34f, 4.4f), (2.31f, 0.3f, 6f), (2.92f, 0.22f, 8f), (4.17f, 0.2f, 13f), (5.63f, 0.14f, 20f), (7.4f, 0.1f, 32f) };
            var phase = new float[partials.Length]; for (var i = 0; i < phase.Length; i++) phase[i] = (float)r.NextDouble() * 6.28f; var stretch = 1.5f / seconds; var max = 0f;
            for (var i = 0; i < n; i++) { var t = i / (float)rate; var s = 0f; for (var k = 0; k < partials.Length; k++) { var p = partials[k]; s += Mathf.Sin(phase[k] + 6.2832f * hz * p.f * t) * p.a * Mathf.Exp(-p.d * t * stretch); } s += ((float)r.NextDouble() * 2 - 1) * 0.6f * Mathf.Exp(-t * 260); data[i] = s * Mathf.Clamp01((n - i) / 2000f); max = Mathf.Max(max, Mathf.Abs(data[i])); }
            for (var i = 0; i < n; i++) data[i] *= 0.8f / max; var c = AudioClip.Create("Steel" + hz, n, 1, rate, false); c.SetData(data, 0); return c;
        }
    }
}
