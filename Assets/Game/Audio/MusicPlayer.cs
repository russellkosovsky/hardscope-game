using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Cross-fades music. A looping cue with several clips is layered: the clips are one piece in stems of equal length that start together, and Intensity decides how many are heard.
    /// In Zombies the intensity follows the round and how close the dead are.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        const int Layers = 5;
        class Deck { public readonly AudioSource[] Src = new AudioSource[Layers]; public readonly float[] Level = new float[Layers]; public SoundCue Cue; public float Fade, Target, Rate; }
        readonly Deck[] _decks = { new(), new() }; int _on; float _intensity, _check;
        /// <summary>0-1. Set by the zombies logic below, or by a test.</summary>
        public float Intensity = 0.2f; public string Current => _decks[_on].Cue != null && _decks[_on].Target > 0f ? _decks[_on].Cue.id : null;

        void Awake()
        {
            foreach (var d in _decks) for (var i = 0; i < Layers; i++) { var s = d.Src[i] = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; s.bypassReverbZones = true; s.priority = 0; s.ignoreListenerPause = true; s.volume = 0f; }
        }

        /// <summary>What the mode asks for. In the White House a boss and the night of 1814 come before it, and it comes back after them.</summary>
        public void Play(string cue, float fade)
        {
            _asked = cue; if (!HouseAmbience.Here) { _over = null; Switch(cue, fade); return; } Follow(fade);
        }
        string _asked, _over; float _morning = -1f; HouseMood.Kind _mood;

        void Follow(float fade)
        {
            if (HouseMood.Now != _mood) { _mood = HouseMood.Now; _morning = _mood == HouseMood.Kind.Morning ? AudioService.Now + 46f : -1f; }
            var boss = HudState.Boss.Name; var over = Match.Current is { Phase: MatchPhase.Ended } ? null : boss != null ? BossMusic(boss) : _mood == HouseMood.Kind.Fire1814 ? WhCues.MusicFinale : AudioService.Now < _morning ? WhCues.MusicMorning : null;
            if (over != _over) { fade = over != null ? 1.2f : 4f; _over = over; } else if (over != null) return;
            Switch(over ?? (_asked is Cues.MusicZombies or Cues.MusicZombiesHigh && SoundBank.Instance.Has(WhCues.MusicHouse) ? WhCues.MusicHouse : _asked), fade); if (over == null) _boost = _asked == Cues.MusicZombiesHigh ? 0.35f : 0f;
        }
        static string BossMusic(string name) { bool Is(string s) => name.IndexOf(s, System.StringComparison.OrdinalIgnoreCase) >= 0; return Is("gardener") ? WhCues.MusicGardener : Is("general") ? WhCues.MusicGeneral : WhCues.MusicButler; }

        void Switch(string cue, float fade)
        {
            var now = _decks[_on]; var high = cue == Cues.MusicZombiesHigh; _boost = high ? 0.35f : 0f; if (high) cue = Cues.MusicZombies;
            if (string.IsNullOrEmpty(cue)) { now.Target = 0f; now.Rate = 1f / Mathf.Max(0.05f, fade); return; }
            if (Current == cue && now.Cue.loop) return;
            var c = SoundBank.Instance.Find(cue); if (c == null || c.clips.Length == 0) return;
            now.Target = 0f; now.Rate = 1f / Mathf.Max(0.05f, fade); _on ^= 1; var d = _decks[_on]; Stop(d); d.Cue = c; d.Target = 1f; d.Rate = 1f / Mathf.Max(0.05f, c.loop ? fade : 0.02f); d.Fade = 0f;
            var at = AudioSettings.dspTime + 0.12; var n = c.loop ? Mathf.Min(Layers, c.clips.Length) : 1; for (var i = 0; i < n; i++) { var s = d.Src[i]; s.clip = c.loop ? c.clips[i] : c.clips[Random.Range(0, c.clips.Length)]; s.loop = c.loop; d.Level[i] = i == 0 ? 1f : 0f; s.PlayScheduled(at); }
        }
        float _boost, _breath = 1f, _waltzUntil = -1f;
        /// <summary>The waltz of the three boxes has the house to itself for so long.</summary>
        public void MakeRoom(float seconds) => _waltzUntil = Time.time + seconds; internal bool Dancing => Time.time < _waltzUntil;
        static void Stop(Deck d) { foreach (var s in d.Src) { s.Stop(); s.clip = null; } d.Cue = null; }

        void LateUpdate()
        {
            var dt = AudioService.Dt; _check -= dt;
            if (HudState.Zombies && _check <= 0f) { _check = 0.5f; Intensity = HouseAmbience.Here && HouseMood.Happening is HouseMood.Event.DinnerBell or HouseMood.Event.Siege ? 1f : Mathf.Clamp01(HudState.Round / 22f + Pressure() * 0.35f + _boost); if (HouseAmbience.Here || _over != null) Night(); }
            _intensity = Mathf.MoveTowards(_intensity, Intensity, dt * 0.12f); var bus = AudioService.Instance ? AudioService.Instance.BusGain(AudioBus.Music) : 1f; var muffle = AudioService.Instance ? AudioService.Instance.Muffle : 0f;
            _breath = Mathf.MoveTowards(_breath, HouseAmbience.Here ? HouseMood.Holding ? 0f : HouseMood.Happening == HouseMood.Event.Blackout ? 0.3f : HouseMood.Happening == HouseMood.Event.Whiteout ? 0.5f : Time.time < _waltzUntil ? 0f : 1f : 1f, dt * (HouseMood.Holding ? 1.6f : 0.5f)); bus *= _breath;
            foreach (var d in _decks)
            {
                if (d.Cue == null) continue; d.Fade = Mathf.MoveTowards(d.Fade, d.Target, d.Rate * dt); if (d.Fade <= 0f && d.Target <= 0f) { Stop(d); continue; }
                var n = d.Cue.clips.Length; var g = Mathf.Pow(10f, d.Cue.volume / 20f) * bus * Mathf.Sin(d.Fade * Mathf.PI * 0.5f) * (1f - 0.4f * muffle);
                for (var i = 0; i < Layers; i++) { if (!d.Src[i].clip) continue; var want = !d.Cue.loop || i == 0 ? 1f : Mathf.Clamp01(_intensity * n - i + 0.6f); d.Level[i] = Mathf.MoveTowards(d.Level[i], want, dt * 0.4f); d.Src[i].volume = g * d.Level[i]; }
            }
        }

        /// <summary>Every half second in the White House: has a boss come or gone, has the night changed? The less a boss has left, the denser his music.</summary>
        void Night()
        {
            if (!HouseAmbience.Here) { _over = null; return; } var boss = HudState.Boss; if (_over != null || boss.Name != null || HouseMood.Now != _mood) Follow(4f);
            if (boss.Name != null) Intensity = Mathf.Lerp(0.4f, 1f, 1f - boss.Health / Mathf.Max(1f, boss.MaxHealth)); else if (_over == WhCues.MusicFinale) Intensity = Mathf.Clamp01(0.45f + Pressure() * 0.55f);
        }

        /// <summary>How many of the undead are close, 0-1.</summary>
        static float Pressure()
        {
            var me = Local.Actor; if (!me) return 0f; var p = me.transform.position; var sum = 0f; foreach (var a in Actor.All) if (a && a.IsUndead && a.IsAlive) sum += Mathf.Clamp01(1f - (a.transform.position - p).magnitude / 14f); return Mathf.Clamp01(sum / 5f);
        }
    }
}
