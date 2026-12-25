using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// The map's own lamps (ZmPowerLight markers), dark until the breaker is thrown. Then the light in the breaker's room sags for a moment and the house wakes outwards from the breaker, one bank after the other. A bank is the lamps that see each other: a room.
    /// Every bank has its relay that clacks, its lamps stutter, flare and settle, and all that burn already sag under the new load. So whoever stands in the cellar sees and hears the current run away through the house.
    /// What is there to be seen from outside says in its marker when it follows, see Told: lit windows with the lamps of the room behind them, porch, lamp posts and the sign on the roof after the last room.
    /// Doors and machines wake with their room, see Delay. When the last lamp has settled everything is exactly as the map made it and nothing here runs per frame any more; only the hum of the mains stays.
    /// </summary>
    public partial class ZmPowerGrid : MonoBehaviour
    {
        enum Kind { Filament, Tube, Sodium, Neon }
        /// <summary>Habits: what else moves this lamp, its own flicker. They sleep until everything has settled.</summary>
        class Lamp { public Light[] Lights; public float[] Full; public Color[] Colour; public Part[] Glow; public MonoBehaviour[] Habits; public Vector3 At; public Kind Kind; public float On, Flare; public bool Settled, Told, WithRoom, First, Bursts, Burst; public float Lag; public string Line; public Vector3 Inside; public Quaternion Out; }
        /// <summary>One material of a renderer: the shade of a lamp and its glass glow each in their own way.</summary>
        struct Part { public Renderer Of; public int Slot; public Color Shine; public bool Card; }
        class Bank { public readonly List<Lamp> Lamps = new(); public Vector3 Relay; public float Far, On; public bool Clacked; public string Line; }

        /// <summary>Seconds after the throw: the first relay (ZmSheet.Mains), then from this pause to that between two of them, and the last one lets you wait a little longer.</summary>
        const float Slow = 0.4f, Fast = 0.26f, Last = 0.3f;
        /// <summary>However many rooms a house has, the last one has its light by then: whoever threw the breaker does not wait longer.</summary>
        const float Longest = 6.5f;
        /// <summary>The dip: how much light is left for whoever stands so near the breaker, until when, and how long it takes to come back.</summary>
        float DipEnds => _mains.dark + _mains.lifts; ZmSheet.Mains _mains;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Life = Shader.PropertyToID("_Life"); static readonly Color Ember = new(1f, 0.42f, 0.16f), Pink = new(1f, 0.5f, 0.75f);

        readonly List<Lamp> _lamps = new(); readonly List<Bank> _banks = new(); MaterialPropertyBlock _dark, _block; Vector3 _from; float _thrown = -1f, _sagAt = -9f, _sag; Volume _dip; IAudioLoop _hum; Transform _humAt;

        void Start()
        {
            _mains = ZombiesMode.Current.Numbers.power; _dark = new MaterialPropertyBlock(); _dark.SetColor(Emission, Color.black); _block = new MaterialPropertyBlock(); foreach (var m in MapMarker.Find(MarkerType.ZmPower)) _from = m.transform.position + Vector3.up * 1.3f;
            foreach (var m in MapMarker.Find(MarkerType.ZmPowerLight)) _lamps.Add(Read(m)); Wire(); FindOthers();
            var mode = ZombiesMode.Current; if (mode.PowerOn) Settle(); else { foreach (var l in _lamps) { foreach (var h in l.Habits) h.enabled = false; Set(l, 0f, 1f, 0f); } mode.PowerChanged += Wake; _waking = true; } enabled = false;
        }
        void OnDestroy() { if (ZombiesMode.Current) ZombiesMode.Current.PowerChanged -= Wake; _hum?.Stop(0.1f); Undip(); if (_nightLook) Destroy(_nightLook); }

        static Lamp Read(MapMarker m)
        {
            var l = new Lamp { Lights = m.GetComponentsInChildren<Light>(true), At = m.transform.position }; l.Full = System.Array.ConvertAll(l.Lights, x => x.intensity); l.Colour = System.Array.ConvertAll(l.Lights, x => x.color);
            l.Habits = System.Array.FindAll(m.GetComponentsInChildren<MonoBehaviour>(true), x => x is not MapMarker && x.enabled && x.GetType().Namespace == nameof(Hardscope));
            // What flickers by itself sets its glow as a colour, and a property block takes a colour for sRGB: far brighter than the same number in the material. Both looks are the map's, so each lamp ends with its own.
            var parts = new List<Part>(); foreach (var r in m.GetComponentsInChildren<Renderer>(true)) { var mats = r.sharedMaterials; for (var i = 0; i < mats.Length; i++) { var g = mats[i] && mats[i].HasProperty(Emission) ? mats[i].GetColor(Emission) : Color.black; parts.Add(new Part { Of = r, Slot = i, Shine = l.Habits.Length > 0 ? g.linear : g, Card = mats[i] && mats[i].renderQueue > (int)RenderQueue.GeometryLast }); } } l.Glow = parts.ToArray();
            var c = l.Colour.Length > 0 ? l.Colour[0] : Color.white; l.Kind = c.b > 0.8f ? Kind.Tube : c.b < c.r * 0.36f ? Kind.Sodium : Kind.Filament; Tell(l, m); return l;
        }
        /// <summary>
        /// A marker may say when its lamp follows (param): "room 0.3" = 0.3 s after the lamps of the room behind it (-Z), "end 0.5" = 0.5 s after the last room has its light, "start 0.6" = 0.6 s after the throw; markers with the same id then share a relay.
        /// After that, if wanted: "filament", "tube", "sodium" or "neon" = how it catches, "burst" = it catches, surges, bursts and stays dark.
        /// </summary>
        static void Tell(Lamp l, MapMarker m)
        {
            if (string.IsNullOrEmpty(m.param)) return; var say = m.param.Split(' '); l.Told = true; l.WithRoom = say[0] == "room"; l.First = say[0] == "start"; l.Lag = float.Parse(say[1], System.Globalization.CultureInfo.InvariantCulture); l.Line = m.id; l.Kind = Kind.Filament; l.Out = m.transform.rotation; if (l.WithRoom) l.Inside = m.transform.position - m.transform.forward * 1.3f;
            for (var i = 2; i < say.Length; i++) if (say[i] == "burst") l.Bursts = true; else l.Kind = say[i] == "neon" ? Kind.Neon : say[i] == "tube" ? Kind.Tube : say[i] == "sodium" ? Kind.Sodium : Kind.Filament;
        }

        // ---- the wiring: which lamps hang on one relay, and when it clacks

        static bool SameRoom(Lamp a, Lamp b) { var to = b.At - a.At; var d = to.magnitude; if (d > 10f || Mathf.Abs(to.y) > 3f) return false; if (d < 1.5f) return true; to *= 0.4f / d; return !Physics.Linecast(a.At + to, b.At - to, Layers.SightMask, QueryTriggerInteraction.Ignore); }
        /// <summary>Stairs count double: the current reaches the upper floor later than the rooms below.</summary>
        float Way(Vector3 to) { var d = to - _from; d.y *= 2f; return d.magnitude; }

        void Wire()
        {
            var left = _lamps.FindAll(l => !l.Told); left.Sort((a, b) => Way(a.At).CompareTo(Way(b.At)));
            while (left.Count > 0) { var b = new Bank(); b.Lamps.Add(left[0]); left.RemoveAt(0); for (var i = 0; i < b.Lamps.Count; i++) for (var j = 0; j < left.Count; j++) if (SameRoom(b.Lamps[i], left[j])) { b.Lamps.Add(left[j]); left.RemoveAt(j--); } _banks.Add(b); }
            // Nobody draws a line of its own for one bulb: it hangs on the next relay of its floor.
            for (var i = _banks.Count - 1; i >= 0; i--) { if (_banks[i].Lamps.Count > 1) continue; var one = _banks[i].Lamps[0]; Bank near = null; var best = 7f; foreach (var b in _banks) if (b != _banks[i]) foreach (var l in b.Lamps) { var d = Vector3.Distance(l.At, one.At); if (Mathf.Abs(l.At.y - one.At.y) < 2f && d < best) { best = d; near = b; } } if (near != null) { near.Lamps.Add(one); _banks.RemoveAt(i); } }
            foreach (var b in _banks) { b.Lamps.Sort((x, y) => Way(x.At).CompareTo(Way(y.At))); b.Relay = b.Lamps[0].At; b.Far = Way(b.Relay); } _banks.Sort((a, b) => a.Far.CompareTo(b.Far));
            var all = _mains.first + Last + (_banks.Count - 1) * (Slow + Fast) / 2f; var hurry = Mathf.Min(1f, Longest / all); var t = _mains.first; for (var i = 0; i < _banks.Count; i++) { if (i > 0) t += hurry * Mathf.Lerp(Slow, Fast, (i - 1f) / Mathf.Max(1, _banks.Count - 2)); if (i > 2 && i == _banks.Count - 1) t += Last; _banks[i].On = t; foreach (var l in _banks[i].Lamps) l.On = t + 0.04f + Vector3.Distance(l.At, _banks[i].Relay) * 0.035f; }
            foreach (var l in _lamps) if (l.Told && l.WithRoom) l.On = (Nearest(l.Inside)?.On ?? 0f) + 0.04f + l.Lag;
            foreach (var l in _lamps) if (l.Told && l.WithRoom) Nearest(l.Inside).Lamps.Add(l);
            foreach (var l in _lamps) if (l.Told && !l.WithRoom) { l.On = (l.First ? 0f : t) + l.Lag; var b = _banks.Find(x => x.Line == l.Line); if (b == null) _banks.Add(b = new Bank { Line = l.Line, On = l.On }); if (l.On <= b.On) { b.On = l.On; b.Relay = l.At; } b.Lamps.Add(l); }
            _banks.Sort((a, b) => a.On.CompareTo(b.On));
        }

        /// <summary>Seconds from the throw until there is current here: the relay of the nearest lamp in the same room, or of the nearest lamp at all.</summary>
        public float Delay(Vector3 at) => Mathf.Max(0f, (Nearest(at)?.On ?? 0f) - Early);
        /// <summary>Without a lever nothing has to start first: the wave begins at once, as if it had been thrown that long ago.</summary>
        float Early => ZombiesMode.Current.ByLever ? 0f : Mathf.Max(0f, _mains.first - new ZmSheet.Mains().first);
        Bank Nearest(Vector3 at)
        {
            var best = float.MaxValue; Bank near = null;
            foreach (var b in _banks) foreach (var l in b.Lamps) { if (l.Told) continue; var d = Vector3.Distance(at, l.At); if (Physics.Linecast(at, Vector3.MoveTowards(l.At, at, 0.4f), Layers.SightMask, QueryTriggerInteraction.Ignore)) d += 20f; if (d < best) { best = d; near = b; } }
            return near;
        }

        // ---- the moment itself

        void Wake()
        {
            _thrown = Time.time - Early; enabled = true; _humAt = new GameObject("Mains").transform; _humAt.SetParent(transform, false); _humAt.position = _from; _hum = Services.Audio.PlayLoop(Cues.ZmPowerHum, _from, _humAt); _hum.Set(0f, 0.3f);
            // Over whatever look the map has, which leaves the gain alone. It covers baked light and fire too, which cannot be switched.
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.Add<LiftGammaGain>().gain.Override(new Vector4(1f, 1f, 1f, _mains.left - 1f)); _dip = new GameObject("Dip").AddComponent<Volume>(); _dip.transform.position = _from; _dip.transform.SetParent(transform, true); var room = _dip.gameObject.AddComponent<SphereCollider>(); room.isTrigger = true; room.radius = _mains.reach; _dip.isGlobal = false; _dip.blendDistance = 6f; _dip.priority = 40f; _dip.weight = 0f; _dip.sharedProfile = p;
        }
        void Undip() { if (!_dip) return; Destroy(_dip.sharedProfile); Destroy(_dip.gameObject); _dip = null; }

        void Update()
        {
            var now = Time.time; var t = now - _thrown; var busy = false; if (_dip) { _dip.weight = Mathf.Min(Mathf.Clamp01(t / 0.05f), 1f - Mathf.Clamp01((t - _mains.dark) / _mains.lifts)); if (t > DipEnds) Undip(); }
            for (var n = 0; n < _banks.Count; n++) { var b = _banks[n]; if (b.Clacked || t < b.On) continue; b.Clacked = true; Clack(b, n / Mathf.Max(1f, _banks.Count - 1f)); }
            var sag = Sag(now - _sagAt) * _sag; var i = 0;
            foreach (var l in _lamps)
            {
                var s = t - l.On; if (s < 0f) { busy = true; continue; } if (l.Flare <= 0f) { l.Flare = l.Told ? 1.7f : Far(l.At); if (l.Kind == Kind.Neon) Services.Audio.PlayAt(Cues.ZmNeon, l.At, 1f, 0.9f + 0.03f * (i++ % 7)); }
                if (l.Bursts) { if (s < Surge + 1.2f) busy = true; Burst(l, s); continue; }
                var (k, heat) = Strike(l.Kind, s, l.Flare); l.Settled = s > (l.Kind == Kind.Neon ? 1.1f : 0.4f) + Calm(l.Flare) && (l.Kind != Kind.Sodium || s > 2f); if (!l.Settled) busy = true; Set(l, k * (l.Settled ? 1f - sag : 1f), heat, s);
            }
            Hum(Mathf.Clamp01(t / 1.8f), 1f - 0.25f * sag); if (busy || sag > 0.001f || t < DipEnds) return;
            Settle(); _waking = false; enabled = false; InvokeRepeating(nameof(Drone), 0.1f, 0.1f);
            // Thrown into a Blackout, or a moment before it: when the wave has run through, the darkness has these lamps too.
            if (now < _darkUntil) Blackout(_darkAt, 0f, _reach, _deep);
        }

        /// <summary>Seconds until a lamp that bursts has had enough.</summary>
        const float Surge = 1.9f;
        void Burst(Lamp l, float s)
        {
            if (s < Surge) { var (k, heat) = Strike(l.Kind, s, l.Flare); Set(l, s < Surge - 0.35f ? k : Mathf.Lerp(1f, 2f, (s - Surge) / 0.35f + 1f), heat, s); return; }
            if (!l.Burst) { l.Burst = true; Services.Vfx.Play("zm/arc_hit", l.At, Quaternion.identity); Services.Vfx.Play("impact/glass", l.At, l.Out); Services.Audio.PlayAt(Cues.ZmNeon, l.At, 1f, 0.7f); Services.Audio.PlayAt("impact/glass", l.At, 1f, 0.8f); }
            var u = s - Surge; Set(l, u < 0.05f ? 2.8f : u < 0.12f ? 0f : u < 0.17f ? 1.6f : u < 1.1f ? 0.42f * Mathf.Exp(-3.5f * (u - 0.17f)) : 0f, 0f, s);
        }
        /// <summary>A relay closes, deeper the farther away it is. Everything that burns already feels the load, less and less as the mains come up to speed.</summary>
        void Clack(Bank b, float late)
        {
            _sagAt = Time.time; _sag = Mathf.Lerp(0.6f, 0.2f, late); Services.Audio.PlayAt(Cues.ZmRelay, b.Relay, 1f, Mathf.Lerp(1.1f, 0.78f, late)); GameEvents.RaiseMoment(WorldMoment.PowerBank, b.Relay, 1f - 0.4f * late);
            foreach (var l in b.Lamps) if (l.Kind == Kind.Sodium && !l.WithRoom) Services.Vfx.Play("zm/arc_hit", l.At, Quaternion.identity, null, 0.5f);
        }
        static float Sag(float t) => t < 0.04f ? Mathf.Clamp01(t / 0.04f) : Mathf.Pow(1f - Mathf.Clamp01((t - 0.04f) / 0.28f), 2f);

        /// <summary>How high a lamp flares when it catches: little for whoever stands under it, high for a window on the other side of the yard, which would not be noticed otherwise.</summary>
        static float Far(Vector3 at) => Mathf.Lerp(1.8f, 5f, Local.View ? Mathf.InverseLerp(7f, 16f, Vector3.Distance(Local.View.transform.position, at)) : 0f);
        /// <summary>Seconds in which that flare dies down.</summary>
        static float Calm(float flare) => 0.3f + 0.13f * flare;

        /// <summary>
        /// How bright a lamp is so long after its relay closed, 1 = as the map wants it, and how hot, 0 = just glowing. A room shares one line, so all its lamps stutter alike. Never more than three flashes in a second.
        /// </summary>
        static (float level, float heat) Strike(Kind kind, float t, float flare)
        {
            var u = Mathf.Clamp01((t - 0.4f) / Calm(flare)); var calm = Mathf.Lerp(flare, 1f, u * (2f - u));
            switch (kind)
            {
                case Kind.Tube: return (t < 0.06f ? 0.5f * flare : t < 0.22f ? 0.03f : t < 0.28f ? 0.7f * flare : t < 0.4f ? 0.06f : calm, 1f);
                // A gas letter: it tries, it glimmers, it tries again, and then it burns.
                case Kind.Neon: return (t < 0.06f ? 1f : t < 0.32f ? 0.12f : t < 0.4f ? 1.1f : t < 0.78f ? 0.2f : t < 0.84f ? 1.1f : t < 1.1f ? 0.3f : Mathf.Lerp(1.5f, 1f, (t - 1.1f) / 0.5f), 1f);
                case Kind.Sodium: return t < 0.07f ? (1.5f, 0f) : t < 0.3f ? (0.05f, 0f) : (Mathf.SmoothStep(0.12f, 1f, (t - 0.3f) / 1.7f), Mathf.Clamp01((t - 0.3f) / 1.5f));
                default: return t < 0.07f ? (0.75f * flare, 0.5f) : t < 0.2f ? (0.08f, 0.1f) : t < 0.27f ? (0.55f * flare, 0.5f) : t < 0.4f ? (0.22f, 0.2f) : (calm, Mathf.Clamp01(0.4f + (t - 0.4f) / 0.5f));
            }
        }

        void Set(Lamp l, float k, float heat, float age)
        {
            var tint = Color.Lerp(l.Kind == Kind.Sodium ? Pink : Ember, Color.white, l.Kind == Kind.Tube ? 1f : heat);
            for (var i = 0; i < l.Lights.Length; i++) { l.Lights[i].enabled = k > 0f; l.Lights[i].intensity = l.Full[i] * k; l.Lights[i].color = l.Colour[i] * tint; }
            foreach (var p in l.Glow) { if (p.Card && p.Of.enabled != k > 0f) p.Of.enabled = k > 0f; if (k <= 0f || p.Shine.maxColorComponent <= 0f) { p.Of.SetPropertyBlock(k <= 0f ? _dark : null, p.Slot); continue; } _block.SetVector(Emission, p.Shine * tint * (k * k)); _block.SetFloat(Life, age); p.Of.SetPropertyBlock(_block, p.Slot); }
        }
        /// <summary>Everything as the map made it. A lamp with habits keeps its last full glow until it flickers next.</summary>
        void Settle()
        {
            foreach (var l in _lamps) Restore(l);
        }
        /// <summary>From the start of the night until the wave has run through: dark or waking.</summary>
        bool _waking;
        void Restore(Lamp l)
        {
            if (l.Bursts) { Set(l, 0f, 1f, 0f); return; } foreach (var p in l.Glow) { p.Of.enabled = true; p.Of.SetPropertyBlock(null, p.Slot); } if (l.Habits.Length > 0) foreach (var p in l.Glow) if (p.Slot == 0) { _block.SetVector(Emission, p.Shine); p.Of.SetPropertyBlock(_block); } for (var i = 0; i < l.Lights.Length; i++) { l.Lights[i].enabled = true; l.Lights[i].intensity = l.Full[i]; l.Lights[i].color = l.Colour[i]; } foreach (var h in l.Habits) h.enabled = true;
        }

        // ---- the hum that stays

        void Drone() => Hum(1f, 1f);
        /// <summary>One quiet voice for the whole house: it sits on the side of the nearest lamp that burns, or of the breaker, which is the loudest.</summary>
        void Hum(float up, float speed)
        {
            var view = Local.View; if (!view) return; var ear = view.transform.position; var pull = Vector3.zero; var sum = 0f; var loud = 0f; Lean(_from, 2.2f, 18f); foreach (var l in _lamps) if (l.Settled && !l.WithRoom) Lean(l.At, 1.1f, 11f);
            _humAt.position = ear + Vector3.ClampMagnitude(pull / sum, 1.4f); _hum.Set(loud * up, Mathf.Lerp(0.3f, 1f, up * (2f - up)) * speed);
            void Lean(Vector3 at, float level, float reach) { var to = at - ear; var d = to.magnitude; var w = level / (1f + d * d * d); pull += to * w; sum += w; var u = Mathf.Clamp01(1f - (d - 2f) / reach); loud = Mathf.Max(loud, level * u * u); }
        }
    }
}
