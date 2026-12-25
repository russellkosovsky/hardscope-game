using UnityEngine;

namespace Hardscope
{
    /// <summary>Works out what kind of space the listener is in (map volumes plus one ray per frame) and sets the reverb to match.</summary>
    public class Acoustics : MonoBehaviour
    {
        const int Rays = 14; const float Reach = 60f;
        /// <summary>0-1, smoothed. Open = outdoors with nothing near; neither = outdoors between walls.</summary>
        public float Indoor { get; private set; }
        public float Open { get; private set; }
        /// <summary>Typical distance to the walls in metres.</summary>
        public float Size { get; private set; } = 20f;
        readonly float[] _hit = new float[Rays]; readonly Vector3[] _dir = new Vector3[Rays]; int _next; float _tick; bool _inside; AudioReverbZone _zone;

        struct Space { public float Room, RoomHF, Decay, HFRatio, Early, EarlyDelay, Late, LateDelay, Diffusion; }
        static readonly Space Field = new() { Room = -2000, RoomHF = -1100, Decay = 1.3f, HFRatio = 0.45f, Early = -3200, EarlyDelay = 0.09f, Late = -900, LateDelay = 0.07f, Diffusion = 45 };
        static readonly Space Yard = new() { Room = -1500, RoomHF = -600, Decay = 1.7f, HFRatio = 0.6f, Early = -1000, EarlyDelay = 0.045f, Late = -700, LateDelay = 0.05f, Diffusion = 60 };
        static readonly Space Small = new() { Room = -1100, RoomHF = -500, Decay = 0.55f, HFRatio = 0.75f, Early = -300, EarlyDelay = 0.006f, Late = -200, LateDelay = 0.011f, Diffusion = 100 };
        static readonly Space Hall = new() { Room = -1000, RoomHF = -650, Decay = 2.1f, HFRatio = 0.6f, Early = -1000, EarlyDelay = 0.022f, Late = -200, LateDelay = 0.03f, Diffusion = 100 };

        void Awake()
        {
            _zone = gameObject.AddComponent<AudioReverbZone>(); _zone.reverbPreset = AudioReverbPreset.User; _zone.minDistance = 5000f; _zone.maxDistance = 6000f; _zone.density = 100f; _zone.HFReference = 5000f; _zone.LFReference = 250f; _zone.roomLF = -400;
            for (var i = 0; i < Rays; i++) { _hit[i] = 25f; _dir[i] = i < 9 ? Quaternion.Euler(0, i * 40f, 0) * Vector3.forward : i < 13 ? Quaternion.Euler(-50f, i * 90f, 0) * Vector3.forward : Vector3.up; }
            Apply();
        }

        void Update()
        {
            var p = transform.position; _hit[_next] = Physics.Raycast(p, _dir[_next], out var h, Reach, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance : Reach; _next = (_next + 1) % Rays;
            _tick -= AudioService.Dt; if (_tick > 0f) return; _tick = 0.1f;
            var sum = 0f; for (var i = 0; i < 9; i++) sum += Mathf.Log(Mathf.Max(0.5f, _hit[i])); Size = Mathf.Exp(sum / 9f);
            var sky = 0; for (var i = 9; i < Rays; i++) if (_hit[i] >= Reach) sky++;
            var map = MapInfo.Current; _inside = map && map.indoorVolumes is { Length: > 0 } ? map.IsIndoor(p) : sky == 0;
            Indoor = Mathf.MoveTowards(Indoor, _inside ? 1f : 0f, 0.25f); Open = Mathf.MoveTowards(Open, _inside ? 0f : Mathf.InverseLerp(11f, 24f, Size), 0.12f); Apply();
        }

        void Apply()
        {
            var room = Mathf.InverseLerp(3.5f, 11f, Size); float L(float field, float yard, float small, float hall) => Mathf.Lerp(Mathf.Lerp(yard, field, Open), Mathf.Lerp(small, hall, room), Indoor);
            _zone.room = (int)L(Field.Room, Yard.Room, Small.Room, Hall.Room); _zone.roomHF = (int)L(Field.RoomHF, Yard.RoomHF, Small.RoomHF, Hall.RoomHF); _zone.decayTime = L(Field.Decay, Yard.Decay, Small.Decay, Hall.Decay); _zone.decayHFRatio = L(Field.HFRatio, Yard.HFRatio, Small.HFRatio, Hall.HFRatio);
            _zone.reflections = (int)L(Field.Early, Yard.Early, Small.Early, Hall.Early); _zone.reflectionsDelay = L(Field.EarlyDelay, Yard.EarlyDelay, Small.EarlyDelay, Hall.EarlyDelay); _zone.reverb = (int)L(Field.Late, Yard.Late, Small.Late, Hall.Late); _zone.reverbDelay = L(Field.LateDelay, Yard.LateDelay, Small.LateDelay, Hall.LateDelay); _zone.diffusion = L(Field.Diffusion, Yard.Diffusion, Small.Diffusion, Hall.Diffusion);
        }
    }
}
