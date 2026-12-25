using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// On every P_Dread_* prefab: what it is and what of it moves. It has no Update of its own: ZmDread wakes it when somebody is near and moves only what can be seen. Without ZmDread (in the editor) it simply stands there.
    /// Cards, cloth and shafts of light are moved by their shaders; here is only what needs a hand: lamps, swinging things, sound, frights.
    /// </summary>
    public class DreadPiece : MonoBehaviour
    {
        public enum What { Still, Fire, Sparks, Swing, Dying, Cloth, Candles, Body, Painting, Hands, Pane, Door, Chair, Coats, Moves, Planks }
        public What what; [Tooltip("Awake within so many metres")] public float reach = 26f;
        [Tooltip("Loop of WhCues, heard within 14 m")] public string loop; [Range(0, 1)] public float loud = 1f;
        public Light lamp; [Tooltip("Turns about its own origin")] public Transform mover; [Tooltip("Its emission follows the lamp")] public Renderer glow;
        [Tooltip("Switched off while nobody is near")] public Renderer[] live = System.Array.Empty<Renderer>();
        [Tooltip("How it looks before and after the house has played with it")] public GameObject before, after;
        public static readonly List<DreadPiece> All = new(128);

        [System.NonSerialized] public bool Awake_ = true, Seen; [System.NonSerialized] public float Kick, Level = 1f; IAudioLoop _sound; float _full, _seed, _next, _glint = -1f; Vector3 _lampAt; Color _shine; MaterialPropertyBlock _block; bool _ready;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Push = Shader.PropertyToID("_Push"), LevelId = Shader.PropertyToID("_Level");
        public Vector3 Middle => _middle; Vector3 _middle; float _round;
        /// <summary>Just above it: seen from there, seen.</summary>
        public Vector3 Over { get; private set; } public Vector3 Home { get; private set; }

        /// <summary>From when on there is current here. Tubes and torn cables are dead before.</summary>
        [System.NonSerialized] public float CurrentFrom = float.MaxValue;

        void OnEnable() { All.Add(this); Prepare(); }
        void OnDisable() { All.Remove(this); Quiet(); }
        void Prepare()
        {
            if (_ready) return; _ready = true; _seed = Mathf.Abs(transform.position.x * 7.3f + transform.position.z * 3.1f + transform.position.y) % 100f; _block = new MaterialPropertyBlock(); if (lamp) { _full = lamp.intensity; _lampAt = lamp.transform.localPosition; } if (glow) _shine = glow.sharedMaterial.GetColor(Emission); if (after && what != What.Planks) after.SetActive(false); if (mover) Home = mover.localPosition;
            var b = new Bounds(transform.position, Vector3.one * 0.5f); foreach (var r in GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); _middle = b.center; _round = b.extents.magnitude; Over = new Vector3(b.center.x, b.max.y + 0.08f, b.center.z);
        }
        void Quiet() { _sound?.Stop(0.4f); _sound = null; }

        /// <summary>Near enough to be alive? Asked now and then.</summary>
        public void Consider(Vector3 eye, bool dead)
        {
            var d = _middle - eye; var on = !dead && Mathf.Abs(d.y) < 6f && d.sqrMagnitude < (Awake_ ? reach * reach * 1.15f : reach * reach); if (on != Awake_) { Awake_ = on; foreach (var r in live) r.enabled = on; if (lamp && what is What.Fire or What.Candles) lamp.enabled = on; }
            var hear = on && !string.IsNullOrEmpty(loop) && d.sqrMagnitude < (_sound == null ? 14f * 14f : 16f * 16f) && Mathf.Abs(d.y) < 3.5f; if (hear && _sound == null) _sound = Services.Audio.PlayLoop(loop, _middle, null, loud); else if (!hear) Quiet();
        }
        public bool InView(Plane[] view) { foreach (var p in view) if (p.GetDistanceToPoint(_middle) < -_round) return false; return true; }

        /// <summary>Every frame while it is awake and in view, or its light may be. locked: the lamps belong to somebody else (the Wailer, a blackout).</summary>
        public void Tick(float now, float dt, bool locked, Vector3 hero, Vector3 heroSpeed)
        {
            var t = now + _seed; switch (what)
            {
                case What.Fire: Shine((0.70f + 0.42f * Mathf.PerlinNoise(t * 7f, _seed) + 0.14f * Mathf.PerlinNoise(t * 21f, 3f)) * Level); if (lamp) lamp.transform.localPosition = _lampAt + new Vector3(Mathf.PerlinNoise(t * 5f, 1f) - 0.5f, (Mathf.PerlinNoise(t * 6f, 2f) - 0.5f) * 0.6f, Mathf.PerlinNoise(t * 5f, 7f) - 0.5f) * 0.12f; break;
                case What.Candles: Shine((0.8f + 0.25f * Mathf.PerlinNoise(t * 5f, _seed)) * Level); break;
                case What.Dying: if (now < CurrentFrom) Shine(0f); else if (!locked) Stutter(now); break;
                case What.Swing: Swing(t, dt); if (!locked) Shine(Mathf.PerlinNoise(t * 0.7f, 5f) > 0.72f && Mathf.PerlinNoise(t * 14f, 9f) > 0.5f ? 0.25f : 1f); break;
                case What.Sparks: Swing(t, dt); if (now >= CurrentFrom && now >= _next) Spark(now); break;
                case What.Cloth: Part(hero, heroSpeed, dt); break;
                case What.Coats: if (Kick > 0.01f) { mover.localRotation = Quaternion.Euler(Mathf.Sin(t * 3.1f) * 7f * Mathf.Clamp01(Kick), 0, 0); Kick -= dt / 5f; if (Kick <= 0.01f) mover.localRotation = Quaternion.identity; } break;
                case What.Chair: if (Kick > 0.01f) { mover.localRotation = Quaternion.Euler(Mathf.Sin(t * 3.4f) * 15f * Mathf.Clamp01(Kick * Kick), 0, 0); Kick -= dt / 7f; } break;
            }
        }
        // ---- beams of moonlight
        static readonly int ColorId = Shader.PropertyToID("_Color"), LengthId = Shader.PropertyToID("_Length"); Renderer _beam; bool _looked; Color _haze; float _long, _thin = 1f;
        /// <summary>
        /// Whoever stands in a beam near its side sees that side as a hard edge from ceiling to floor, with half the view behind blue haze. So a beam thins out while the eye comes to its side, and inside only a breath of it is left; from 60 cm away it is as ever.
        /// Reckoned as in DreadBeam.shader: the window is the near end, the rest is pulled along the light of the moon.
        /// </summary>
        public void Thin(Vector3 eye)
        {
            if (!_looked) { _looked = true; foreach (var r in live) if (r && r.sharedMaterial && r.sharedMaterial.HasProperty(LengthId) && r.sharedMaterial.HasProperty(ColorId)) { _beam = r; _haze = r.sharedMaterial.GetColor(ColorId); _long = r.sharedMaterial.GetFloat(LengthId); } }
            if (!_beam) return; var sun = RenderSettings.sun; var thin = 1f; var b = _beam.transform; var ahead = sun ? Vector3.Dot(sun.transform.forward, b.forward) : 0f;
            if (ahead > 0.15f)
            {
                var a = eye - b.position; var along = Vector3.Dot(a, b.forward) / ahead; var q = a - sun.transform.forward * along; var size = b.lossyScale; // how deep inside, in metres; below 0: how far outside
                var deep = Mathf.Min(Mathf.Min(size.x * 0.5f - Mathf.Abs(Vector3.Dot(q, b.right)), size.y * 0.5f - Mathf.Abs(Vector3.Dot(q, b.up))), Mathf.Min(along, _long - along)); thin = Mathf.Lerp(1f, 0.14f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.6f, 0.05f, deep)));
            }
            if (Mathf.Abs(thin - _thin) < 0.004f && (thin < 1f || _thin == 1f)) return; _thin = thin; if (thin >= 1f) { _beam.SetPropertyBlock(null); return; } _block.Clear(); _block.SetColor(ColorId, _haze * thin); _beam.SetPropertyBlock(_block);
        }
        /// <summary>For a barrel in a scene that was baked before its fire was: the flicker alone would leave the room dark.</summary>
        public void BurnAlone() { if (lamp) { _full *= 2.2f; lamp.range = 9.5f; } }
        /// <summary>0 to 1 and a little more: the lamp and what glows with it.</summary>
        public void Shine(float k) { if (lamp) lamp.intensity = _full * k; if (!glow || Mathf.Abs(k - _glint) < 0.01f) return; _glint = k; _block.SetColor(Emission, _shine * k); glow.SetPropertyBlock(_block); }

        /// <summary>A tube at its end: long half dark, then it catches, burns for a while and goes with a click.</summary>
        void Stutter(float now)
        {
            if (now < _next) return; var r = Random.value; if (Kick > 0f) { Kick = 0f; Shine(0.04f); _next = now + (r < 0.6f ? Random.Range(0.04f, 0.12f) : Random.Range(0.8f, 3.5f)); } else { Kick = 1f; var strong = r > 0.7f; Shine(strong ? 1f : Random.Range(0.3f, 0.75f)); _next = now + (strong ? Random.Range(0.6f, 3f) : Random.Range(0.03f, 0.1f)); if (strong) Services.Audio.PlayAt(Cues.ZmNeon, _middle, 0.35f, 1.2f); }
        }
        /// <summary>Never quite still; Kick = somebody has pushed it (1 = hard), dies down by itself.</summary>
        void Swing(float t, float dt)
        {
            Kick = Mathf.Max(0f, Kick - dt / 9f); var a = Mathf.Lerp(4f + 5f * Mathf.PerlinNoise(t * 0.11f, 4f), 24f, Kick * Kick * (3f - 2f * Kick)); mover.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.35f) * a, 0f, Mathf.Sin(t * 2.19f + 0.8f) * a * 0.6f);
        }
        void Spark(float now)
        {
            _next = now + (Random.value < 0.35f ? Random.Range(0.12f, 0.3f) : Random.Range(3.5f, 10f)); var tip = lamp ? lamp.transform.position : _middle; Services.Vfx.Play("zm/arc_hit", tip, Quaternion.LookRotation(Vector3.down, transform.forward), null, 0.45f); Services.Audio.PlayAt(WhCues.Sparks, tip, 0.8f, Random.Range(0.9f, 1.15f));
        }
        /// <summary>Whoever walks through a sheet of plastic takes it along for a moment.</summary>
        void Part(Vector3 hero, Vector3 speed, float dt)
        {
            var d = hero - transform.position; var near = Mathf.Abs(d.y) < 2f && new Vector2(d.x, d.z).sqrMagnitude < 2.4f; var want = near ? Mathf.Clamp(Vector3.Dot(speed, transform.forward) * 0.22f, -0.7f, 0.7f) : 0f; if (want == 0f && Mathf.Abs(Kick) < 0.002f) return; Kick = Smooth.Damp(Kick, want, near ? 0.06f : 0.35f, dt);
            _block.SetVector(Push, new Vector4(hero.x, hero.y + 1f, hero.z, Mathf.Abs(Kick) < 0.002f ? 0f : Kick)); foreach (var r in live) r.SetPropertyBlock(_block);
        }
        /// <summary>How strong its flames are drawn, 0 = out.</summary>
        public void Flames(float k) { Level = k; _block.Clear(); _block.SetFloat(LevelId, k); foreach (var r in live) r.SetPropertyBlock(_block); if (what == What.Candles) Shine(k); }
        /// <summary>One number of the material of its pane or cloth.</summary>
        public void Say(int id, float v) { _block.SetFloat(id, v); foreach (var r in live) r.SetPropertyBlock(_block); }
    }
}
