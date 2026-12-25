using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The sound of the place, from MapInfo.ambienceCue (or the scene name). For "amb/x" it plays the bed amb/x outdoors and amb/x_in indoors, and scatters single sounds:
    /// amb/x_far from the distance, amb/x_near from close by. No set-up needed in the map.
    /// On Blackridge thunder answers each lightning flash through Weather.Thunder, and rolls by itself now and then when nobody else has played any for a while.
    /// The White House has a sound for every wing: HouseAmbience.
    /// On Highline the distance is the city 130 m below, so its far sounds come from underneath.
    /// </summary>
    public class Ambience : MonoBehaviour
    {
        AudioSource _out, _in; SoundCue _outCue, _inCue, _far, _near; string _cue; float _fade, _nextFar, _nextNear, _thunderAt = -1f, _thunderDelay, _nextRoll; bool _storm, _high;

        void Awake() { _out = Bed(); _in = Bed(); Weather.Thunder += OnLightning; }
        void OnDestroy() => Weather.Thunder -= OnLightning;
        void OnLightning(float delay) { _thunderDelay = delay; _thunderAt = Time.time + delay; _nextRoll = Time.time + 60f; }
        void Boom(float delay)
        {
            // Under about a second and a half the strike is close: a crack. After that only the roll arrives, softer the later it comes.
            var a = AudioService.Instance; var close = delay < 1.4f; var where = Around(a.Ear.position, 70f, 90f, 40f); a.Play(SoundBank.Instance.Find(close ? Cues.Thunder : Cues.ThunderFar), where, close ? 1f : Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(1.4f, 3.4f, delay)));
        }
        AudioSource Bed() { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.bypassReverbZones = true; s.priority = 10; s.volume = 0f; return s; }

        static string Wanted()
        {
            var map = MapInfo.Current; if (!map) return null; if (map.ambienceCue == WhCues.Ambience) return null; if (!string.IsNullOrEmpty(map.ambienceCue)) return map.ambienceCue; var scene = map.gameObject.scene.name.ToLowerInvariant();
            return scene.Contains("drydock") ? Cues.AmbDrydock : scene.Contains("highline") ? Cues.AmbHighline : scene.Contains("blackridge") || scene.Contains("zombies") ? Cues.AmbBlackridge : Cues.AmbOutpost;
        }

        MapInfo _map;
        void Update()
        {
            var a = AudioService.Instance; if (!a) return; if (_map != MapInfo.Current || !_map && _cue != null) { _map = MapInfo.Current; Switch(Wanted()); }
            _fade = Mathf.MoveTowards(_fade, _cue == null ? 0f : 1f, AudioService.Dt / 1.5f); var g = a.BusGain(AudioBus.Ambience) * _fade; var t = a.Room.Indoor * Mathf.PI * 0.5f;
            if (_outCue != null) _out.volume = g * Level(_outCue) * (_inCue != null ? Mathf.Lerp(1f, 0.12f, a.Room.Indoor) : Mathf.Lerp(1f, 0.4f, a.Room.Indoor)); if (_inCue != null) _in.volume = g * Level(_inCue) * Mathf.Sin(t);
            if (_cue == null || Time.timeScale <= 0f) return; var now = Time.time;
            if (_thunderAt > 0f && now >= _thunderAt) { _thunderAt = -1f; Boom(_thunderDelay); } else if (_storm && now > _nextRoll) { _nextRoll = now + Random.Range(18f, 45f); if (Mathf.Min(a.SinceLast(Cues.Thunder), a.SinceLast(Cues.ThunderFar)) > 40f) Boom(3f); }
            if (_far != null && now > _nextFar) { _nextFar = now + Random.Range(5f, 16f); a.Play(_far, _high ? Around(a.Ear.position + Vector3.down * 34f, 18f, 42f, 8f) : Around(a.Ear.position, 28f, 60f, 8f), Random.Range(0.5f, 1f)); }
            if (_near != null && now > _nextNear) { _nextNear = now + Random.Range(4f, 12f); a.Play(_near, Around(a.Ear.position, 5f, 14f, 2.5f), Random.Range(0.5f, 1f)); }
        }
        static float Level(SoundCue c) => Mathf.Pow(10f, c.volume / 20f);
        static Vector3 Around(Vector3 p, float min, float max, float up) { var a = Random.value * Mathf.PI * 2f; var r = Random.Range(min, max); return p + new Vector3(Mathf.Cos(a) * r, Random.Range(0f, up), Mathf.Sin(a) * r); }

        internal void Switch(string cue)
        {
            _cue = cue; _fade = 0f; _out.Stop(); _in.Stop(); _outCue = _inCue = _far = _near = null; if (cue == null) return; var b = SoundBank.Instance;
            SoundCue Opt(string id) => b.Has(id) ? b.Find(id) : null; _outCue = Opt(cue); _inCue = Opt(cue + "_in"); _far = Opt(cue + "_far"); _near = Opt(cue + "_near"); _storm = cue == Cues.AmbBlackridge; _high = cue == Cues.AmbHighline; _nextRoll = Time.time + 12f; _thunderAt = -1f; _nextFar = Time.time + 4f; _nextNear = Time.time + 2f;
            if (_outCue != null) { _out.clip = _outCue.clips[0]; _out.timeSamples = Random.Range(0, _out.clip.samples); _out.Play(); } if (_inCue != null) { _in.clip = _inCue.clips[0]; _in.timeSamples = Random.Range(0, _in.clip.samples); _in.Play(); }
        }
    }
}
