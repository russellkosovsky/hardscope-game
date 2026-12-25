using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A house whose mains are dead has a generator, and the breaker has to start it (ZmSheet.Mains.engine). The throw takes the last light and every sound. In the black the starter turns the engine over, three times it coughs, then it catches:
    /// it shakes on its rails, blows black smoke through the leak in its exhaust, dust falls from the vault, the needles of the switchgear climb one after another, and up in the house an old siren turns once. The lamps are the grid's (ZmPowerGrid).
    /// Below the breaker's marker the map may hang "Needle" (points up its scale at rest, turns about its own origin) and "Breaker_Lamp" (a red lamp that blinks until somebody has thrown the breaker). Without them the rest happens all the same.
    /// </summary>
    public class ZmGenerator : MonoBehaviour
    {
        /// <summary>Seconds after the throw: the three coughs of the starter, the moment it catches, the first needle, the siren.</summary>
        static readonly float[] Coughs = { 0.55f, 0.95f, 1.3f }; public const float Catches = 1.62f, Needles = 1.75f, Siren = 3.4f;
        /// <summary>Metres it jumps on its rails at a cough and when it catches, and what stays of it as long as it runs.</summary>
        const float Cough = 0.007f, Leap = 0.013f, Idle = 0.0018f;
        /// <summary>Where the exhaust leaves the engine, in the model's own space: its joint leaks.</summary>
        static readonly Vector3 Leak = new(-0.85f, 1.86f, -0.05f);
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        class Dial { public Transform Hand; public Quaternion Rest; public float To, Lag, Slack, At, Speed; }
        class Part { public Transform T; public Vector3 Home; public Quaternion Turn; }
        readonly List<Dial> _dials = new(); readonly List<Part> _parts = new(); Transform _engine; Light[] _lamp; float[] _lampFull; Renderer[] _glass; Color[] _shine; MaterialPropertyBlock _block; float _thrown = -1f, _jump, _jumped; bool _dark; ZombiesMode _mode;
        /// <summary>For tests and films: seconds since the throw, below 0 before it.</summary>
        public float Since => _thrown < 0f ? -1f : Time.time - _thrown;
        public bool Runs => _thrown >= 0f && Time.time - _thrown > Catches;
        public int Hands => _dials.Count; public Transform Engine => _engine;

        public static ZmGenerator Create(MapMarker breaker, Transform root)
        {
            var g = new GameObject("Generator").AddComponent<ZmGenerator>(); g.transform.SetParent(root, false); g.transform.position = breaker.transform.position; g.Find(breaker.transform); return g;
        }

        void Find(Transform marker)
        {
            _mode = ZombiesMode.Current; _block = new MaterialPropertyBlock(); var lamps = new List<Light>(); var glass = new List<Renderer>();
            foreach (Transform c in marker)
            {
                if (c.name == "Needle")
                {
                    // Each reads something else; the last of a row stands in the red and trembles.
                    var n = _dials.Count; var red = n % 5 == 4; _dials.Add(new Dial { Hand = c, Rest = c.localRotation, To = red ? 98f : 46f + 31f * Mathf.Repeat(n * 0.618f, 1f), Lag = Vector3.Distance(c.position, marker.position) * 0.32f, Slack = red ? 5f : 1.2f });
                }
                else if (c.name == "Breaker_Lamp") { lamps.AddRange(c.GetComponentsInChildren<Light>(true)); foreach (var r in c.GetComponentsInChildren<Renderer>(true)) if (Shine(r).maxColorComponent > 0f) glass.Add(r); }
            }
            _lamp = lamps.ToArray(); _lampFull = System.Array.ConvertAll(_lamp, l => l.intensity); _glass = glass.ToArray(); _shine = System.Array.ConvertAll(_glass, Shine);
            var engine = GameObject.Find("P_GeneratorBunker") ?? GameObject.Find("GeneratorBunker"); if (engine && Vector3.Distance(engine.transform.position, marker.position) < 15f) { _engine = engine.transform; foreach (var r in engine.GetComponentsInChildren<MeshRenderer>(true)) { var t = r.transform; if (t.GetComponent<Collider>() && t != _engine) continue; _parts.Add(new Part { T = t, Home = t.localPosition, Turn = t.localRotation }); } }
            if (_mode.PowerOn) Warm(); else _mode.PowerChanged += Wake;
        }
        static Color Shine(Renderer r) { foreach (var m in r.sharedMaterials) if (m && m.HasProperty(Emission) && m.GetColor(Emission) is { maxColorComponent: > 0f } c) return c; return Color.black; }
        void OnDestroy() { if (_mode) _mode.PowerChanged -= Wake; }

        void Wake() { if (!_mode.ByLever) { Warm(); return; } _thrown = Time.time; StartCoroutine(Starts()); }
        /// <summary>It has been running for long.</summary>
        void Warm() { _thrown = Time.time - 60f; _dark = true; Lamp(0f); foreach (var d in _dials) d.At = d.To; }

        IEnumerator Starts()
        {
            var at = _engine ? _engine.position + Vector3.up : transform.position + Vector3.up; Lamp(0f); _dark = true;
            // The blow rings on for a moment, then there is nothing: no light, no hum, no music.
            yield return new WaitForSeconds(0.12f); Services.Audio.Hush(Coughs[0] - 0.16f); yield return new WaitForSeconds(Coughs[0] - 0.12f);
            Services.Audio.PlayAt(WhCues.EngineStart, at);
            for (var i = 0; i < Coughs.Length; i++) { Kick(at, Cough, 0.16f + 0.05f * i, 0.4f); Smoke(at, 0.45f + 0.15f * i); yield return new WaitForSeconds((i + 1 < Coughs.Length ? Coughs[i + 1] : Catches) - Coughs[i]); }
            Kick(at, Leap, 0.5f, 1f); Smoke(at, 1f); StartCoroutine(Dust()); StartCoroutine(Leaks(at)); for (var i = 0; i < 5; i++) { yield return new WaitForSeconds(0.13f); Haptics.Play(HapticKind.Land, 0.42f - 0.07f * i); }
            yield return new WaitForSeconds(Siren - Catches - 0.65f); Services.Audio.PlayAt(WhCues.HouseSiren, transform.position + Vector3.up * 2.8f);
        }

        void Kick(Vector3 at, float far, float shake, float feel) { _jump = far; _jumped = Time.time; Services.Vfx.Shake(at, shake, 16f); Haptics.Play(HapticKind.Explosion, feel * 0.5f); }
        void Smoke(Vector3 at, float much) { var p = _engine ? _engine.TransformPoint(Leak) : at + Vector3.up; if (!Services.Vfx.Play("zm/engine_smoke", p, Quaternion.identity, null, much)) Services.Vfx.Dust(SurfaceType.Concrete, p, Vector3.up, 3f * much); }

        /// <summary>It runs rich until it is warm: whoever turns round to it sees it smoke, less and less.</summary>
        IEnumerator Leaks(Vector3 at) { for (var i = 0; i < 12; i++) { yield return new WaitForSeconds(0.45f + 0.09f * i); Smoke(at, 0.75f - 0.045f * i); } }

        /// <summary>It trickles from the vault, first over the engine, then further and further out.</summary>
        IEnumerator Dust()
        {
            var c = _engine ? _engine.position : transform.position; for (var i = 0; i < 9; i++)
            {
                var a = i * 2.4f; var p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.6f + 0.55f * i) + Vector3.up; if (Physics.Raycast(p, Vector3.up, out var vault, 5f, Layers.SightMask, QueryTriggerInteraction.Ignore)) { if (!Services.Vfx.Play("zm/vault_dust", vault.point, Quaternion.Euler(0f, i * 73f, 0f), null, 1.2f - 0.05f * i)) Services.Vfx.Dust(SurfaceType.Concrete, vault.point, Vector3.down, 2.6f - 0.15f * i); }
                yield return new WaitForSeconds(0.11f + 0.05f * i);
            }
        }

        void Lamp(float k)
        {
            for (var i = 0; i < _lamp.Length; i++) { _lamp[i].enabled = k > 0f; _lamp[i].intensity = _lampFull[i] * k; } for (var i = 0; i < _glass.Length; i++) { _block.SetColor(Emission, _shine[i] * k); _glass[i].SetPropertyBlock(_block); }
        }

        void Update()
        {
            var view = Local.View; if (!view || (view.transform.position - transform.position).sqrMagnitude > 900f) return; var now = Time.time;
            // Two short ones and a pause, like something that wants to be found.
            if (!_dark) { var u = now % 2.1f; Lamp(u < 0.16f || u is > 0.36f and < 0.56f ? 1f : Mathf.Max(0.06f, 1f - (u < 0.36f ? (u - 0.16f) / 0.08f : (u - 0.56f) / 0.35f))); return; }
            var t = now - _thrown; var run = t > Catches ? Idle : 0f; var kick = _jump * Mathf.Exp(-(now - _jumped) * (_jump > Cough ? 1.1f : 7f)); var far = run + kick;
            if (far > 0.0002f) foreach (var p in _parts)
            {
                var w = now * 82f; p.T.localPosition = p.Home + new Vector3(Mathf.Sin(w * 0.93f) * 0.5f, Mathf.Abs(Mathf.Sin(w)) * 0.8f, Mathf.Sin(w * 1.21f + 1f)) * far; p.T.localRotation = p.Turn * Quaternion.Euler(Mathf.Sin(w * 0.77f) * far * 34f, 0f, Mathf.Sin(w * 1.07f) * far * 16f);
            }
            var dt = Mathf.Min(Time.deltaTime, 0.05f); foreach (var d in _dials)
            {
                // A hand on a spring: it overshoots, swings back and then never stands quite still.
                var to = t > Needles + d.Lag ? d.To + d.Slack * (Mathf.PerlinNoise(now * 6f, d.Lag * 9f) - 0.5f) * 2f : t > 0f && t < Catches ? 9f * Mathf.Clamp01(1f - Mathf.Abs(t - Coughs[1]) * 3f) : 0f; if (t > 50f && d.Speed == 0f && d.At == 0f) d.At = to;
                d.Speed += ((to - d.At) * 90f - d.Speed * 8.5f) * dt; d.At = Mathf.Clamp(d.At + d.Speed * dt, -3f, 106f); d.Hand.localRotation = d.Rest * Quaternion.Euler(0f, 0f, d.At);
            }
        }
    }
}
