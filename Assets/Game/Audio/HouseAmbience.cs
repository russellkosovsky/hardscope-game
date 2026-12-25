using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The White House sounds different in every wing. Beds cross-fade with the zone the listener stands in (the boxes of docs/WHITEHOUSE.md), with the power and with HouseMood; single sounds are scattered near and far.
    /// The city around it is heard above ground, and now and then the house frightens by sound alone: never twice the same in a row, never while a boss is here (HouseMood.MayScare).
    /// The four events (HouseEvent) have their start, their loop through the whole house and their end here. While HouseMood holds its breath everything sinks away.
    /// Runs only where MapInfo.ambienceCue is WhCues.Ambience. Clips: amb/wh_[zone], amb/wh_[zone]_near, amb/wh_[zone]_far.
    /// The state rooms have no ticking on purpose: a clock that ticks is an answer of the secret.
    /// </summary>
    public class HouseAmbience : MonoBehaviour
    {
        public enum Zone { State, Snow, West, East, Bunker, Tunnel, Upstairs }
        enum Bed { State, Snow, West, WestOn, East, Bunker, BunkerOn, Tunnel, Upstairs, Fire, FireInside, Morning, Blackout, Siege, Whiteout, DinnerBell }
        static readonly string[] BedCues = { "amb/wh_state", "amb/wh_snow", "amb/wh_west", "amb/wh_west_on", "amb/wh_east", "amb/wh_bunker", "amb/wh_bunker_on", "amb/wh_tunnel", "amb/wh_upstairs", "amb/wh_1814", "amb/wh_1814_in", "amb/wh_morning", WhCues.BlackoutLoop, WhCues.SiegeLoop, WhCues.WhiteoutLoop, WhCues.DinnerLoop };
        static readonly string[] Starts = { null, WhCues.Blackout, WhCues.Siege, WhCues.Whiteout, WhCues.DinnerBell }, Scares = { WhCues.ScareKnock, WhCues.ScareBreath, WhCues.ScareScratch, WhCues.ScareDoor, WhCues.ScareRun, WhCues.ScareFall };
        static readonly string[] Zones = { "state", "snow", "west", "east", "bunker", "tunnel", "upstairs" };
        /// <summary>Where the waltz comes from, and the music box: the ball room, the dining room when one stands in the ball room, the nursery.</summary>
        static readonly Vector3 BallRoom = new(19f, 2f, 0f), DiningRoom = new(-19f, 2f, -5f), Nursery = new(17f, 7f, -6f);

        public static bool Here => MapInfo.Current && MapInfo.Current.ambienceCue == WhCues.Ambience;
        public Zone At { get; private set; }
        public bool Power { get; private set; }
        internal System.Action<string> Frightened;
        /// <summary>For tests that turn a scene into the White House while it runs.</summary>
        internal void Restart() => _map = null;
        internal float EventLevel => _event == HouseMood.Event.None ? 0f : _level[(int)Bed.Blackout + (int)_event - 1];
        internal string BedNow { get { var best = -1; for (var i = 0; i < (int)Bed.Blackout; i++) if (_level[i] > 0.5f && (best < 0 || _level[i] > _level[best])) best = i; return best < 0 ? null : BedCues[best]; } }

        readonly AudioSource[] _beds = new AudioSource[BedCues.Length]; readonly SoundCue[] _bedCue = new SoundCue[BedCues.Length], _near = new SoundCue[Zones.Length], _far = new SoundCue[Zones.Length]; readonly float[] _level = new float[BedCues.Length];
        SoundCue _waltz, _box, _fireNear, _fireFar, _city; MapInfo _map; bool _on, _ready, _walledIn; float _nextNear, _nextFar, _nextTune, _nextCity, _nextScare, _breath = 1f; int _lastScare = -1; HouseMood.Event _event;

        void OnEnable() { GameEvents.MomentHappened += OnMoment; HouseEvent.Wave += OnWave; }
        void OnDisable() { GameEvents.MomentHappened -= OnMoment; HouseEvent.Wave -= OnWave; }
        void OnWave(int number) { if (_on && number > 1) Services.Audio.Play2D(WhCues.Wave); }
        void OnMoment(MomentEvent e) { if (e.Kind == WorldMoment.PowerOn) Power = true; }

        void Prepare()
        {
            _ready = true; var b = SoundBank.Instance; SoundCue Opt(string id) => b.Has(id) ? b.Find(id) : null;
            for (var i = 0; i < BedCues.Length; i++) { _bedCue[i] = Opt(BedCues[i]); var s = _beds[i] = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.bypassReverbZones = true; s.priority = 10; s.volume = 0f; if (_bedCue[i] != null) s.clip = _bedCue[i].clips[0]; }
            for (var i = 0; i < Zones.Length; i++) { _near[i] = Opt($"amb/wh_{Zones[i]}_near"); _far[i] = Opt($"amb/wh_{Zones[i]}_far"); }
            _waltz = Opt("amb/wh_waltz"); _box = Opt("amb/wh_musicbox"); _fireNear = Opt("amb/wh_1814_near"); _fireFar = Opt("amb/wh_1814_far"); _city = Opt("amb/wh_city");
        }

        /// <summary>The zone of a point at ear height, by the plan of the house.</summary>
        public static Zone ZoneAt(Vector3 p)
        {
            if (p.y < -2.3f) return p.x > 39f || p.x < -47f ? Zone.Bunker : Zone.Tunnel;
            if (p.y > 5.2f) return p.z < -12.3f ? Zone.Snow : Zone.Upstairs;
            if (Mathf.Abs(p.x) <= 24.2f) return p.z < -12.3f ? Zone.Snow : Zone.State;
            if (p.x < -40.2f) return p.z < -14f ? Zone.Snow : Zone.West;
            if (p.x < 0f) return Zone.Snow;
            return p.z < (p.x > 39.8f ? -8.5f : 2.8f) ? Zone.Snow : Zone.East;
        }

        /// <summary>The walled-in room under the south side, where the night of 1814 never ended.</summary>
        static bool WalledIn(Vector3 p) => p.y < -2.3f && Mathf.Abs(p.x) < 6.5f && p.z < -9.4f;
        Bed Wanted()
        {
            if (_walledIn) return Bed.FireInside;
            if (HouseMood.Now == HouseMood.Kind.Fire1814) return At == Zone.Snow ? Bed.Fire : At is Zone.State or Zone.Upstairs ? Bed.FireInside : Own();
            return HouseMood.Now == HouseMood.Kind.Morning && At == Zone.Snow ? Bed.Morning : Own();
        }
        Bed Own() => At switch { Zone.Snow => Bed.Snow, Zone.West => Power ? Bed.WestOn : Bed.West, Zone.East => Bed.East, Zone.Bunker => Power ? Bed.BunkerOn : Bed.Bunker, Zone.Tunnel => Bed.Tunnel, Zone.Upstairs => Bed.Upstairs, _ => Bed.State };

        void Update()
        {
            var a = AudioService.Instance; if (!a) return;
            if (_map != MapInfo.Current || _on && !_map) { /* the menu has no map, and a map that is gone is equal to none: without the second question the house went on sounding there, scares and all */ _map = MapInfo.Current; a.Music.MakeRoom(0f); /* started again in the middle of the waltz, the new night would have had no music for a minute */ Power = false; _on = Here; _breath = a.PlaceLevel = 1f; if (_on && !_ready) Prepare(); _nextNear = Time.time + 3f; _nextFar = Time.time + 5f; _nextTune = Time.time + 60f; _nextCity = Time.time + 9f; _nextScare = Time.time + 45f; _event = HouseMood.Event.None; }
            if (!_ready) return; var ear = a.Ear.position; if (_on) Follow(a); _breath = Mathf.MoveTowards(_breath, HouseMood.Holding ? 0.03f : a.Music.Dancing ? 0.3f : 1f, AudioService.Dt * (HouseMood.Holding ? 1.6f : 0.5f)); a.PlaceLevel = _on ? _breath : 1f; At = ZoneAt(ear); _walledIn = WalledIn(ear); var want = _on ? (int)Wanted() : -1; var loop = _event == HouseMood.Event.None ? -1 : (int)Bed.Blackout + (int)_event - 1; /* without an event the reckoning names the bed before the first of them, which is the morning */ var bus = a.BusGain(AudioBus.Ambience);
            for (var i = 0; i < _beds.Length; i++)
            {
                if (_bedCue[i] == null) continue; var s = _beds[i]; _level[i] = Mathf.MoveTowards(_level[i], i == want ? Share : i == loop ? 1f : 0f, AudioService.Dt / 1.3f);
                if (_level[i] <= 0f) { if (s.isPlaying) s.Stop(); continue; }
                if (!s.isPlaying && Time.timeScale > 0f) { s.timeSamples = Random.Range(0, s.clip.samples); s.Play(); } var deep = _event == HouseMood.Event.Whiteout && i == (int)Bed.Whiteout && At is Zone.Bunker or Zone.Tunnel ? 0.3f : 1f; s.volume = Mathf.Sin(_level[i] * Mathf.PI * 0.5f) * Gain(_bedCue[i]) * bus * deep;
            }
            if (!_on || Time.timeScale <= 0f || HouseMood.Holding) return; var now = Time.time; var fire = _walledIn || HouseMood.Now == HouseMood.Kind.Fire1814 && At is (Zone.Snow or Zone.State or Zone.Upstairs);
            if (now > _nextNear) { _nextNear = now + Random.Range(5f, 13f); a.Play(fire ? _fireNear : _near[(int)At], Around(ear, 4f, 11f, 2f), Random.Range(0.55f, 1f)); }
            if (now > _nextFar) { _nextFar = now + Random.Range(8f, 20f); a.Play(fire ? _fireFar : _far[(int)At], Around(ear, 25f, 50f, 6f), Random.Range(0.55f, 1f)); }
            if (now > _nextCity) { _nextCity = now + Random.Range(16f, 45f); if (At is not (Zone.Bunker or Zone.Tunnel) && HouseMood.Now != HouseMood.Kind.Morning && !fire) a.Play(_city, Around(ear, 40f, 70f, 6f), At == Zone.Snow ? 1f : 0.6f); }
            if (now > _nextScare) { _nextScare = now + Random.Range(40f, 95f); if (HouseMood.MayScare && _event == HouseMood.Event.None && At != Zone.Snow && !fire) Scare(a, ear); }
            if (now > _nextTune && _event == HouseMood.Event.None && !fire && HudState.Boss.Name == null)
            {
                _nextTune = now + Random.Range(130f, 260f);
                if (At == Zone.State) a.Play(_waltz, ear.x > 12f ? DiningRoom : BallRoom); else if (At == Zone.Upstairs) a.Play(_box, Nursery);
            }
        }
        /// <summary>How much of a room's own sound is left while an event goes on: in a Blackout the machines are off, in the storm one hears little else.</summary>
        float Share => _event switch { HouseMood.Event.Blackout => 0.35f, HouseMood.Event.Whiteout => 0.25f, HouseMood.Event.None => 1f, _ => 0.6f };
        void Follow(AudioService a)
        {
            if (HouseMood.Happening == _event) return; var before = _event; _event = HouseMood.Happening;
            if (_event != HouseMood.Event.None) a.Play2D(Starts[(int)_event]); else if (before != HouseMood.Event.None) a.Play2D(WhCues.EventOver);
        }
        /// <summary>A scare without a picture: somewhere behind the player, six to nine metres off, as if in the next wall.</summary>
        void Scare(AudioService a, Vector3 ear)
        {
            var i = Random.Range(0, Scares.Length); if (i == _lastScare) i = (i + 1) % Scares.Length; _lastScare = i; HouseMood.LastScare = Time.time; Frightened?.Invoke(Scares[i]); var back = Quaternion.Euler(0f, Random.Range(110f, 250f), 0f) * Vector3.ProjectOnPlane(a.Ear.forward, Vector3.up).normalized;
            a.PlayAt(Scares[i], ear + back * Random.Range(6f, 9f) + Vector3.up * (Scares[i] == WhCues.ScareRun ? 4f : 0.5f));
        }
        static float Gain(SoundCue c) => Mathf.Pow(10f, c.volume / 20f);
        static Vector3 Around(Vector3 p, float min, float max, float up) { var a = Random.value * Mathf.PI * 2f; var r = Random.Range(min, max); return p + new Vector3(Mathf.Cos(a) * r, Random.Range(0f, up), Mathf.Sin(a) * r); }
    }
}
