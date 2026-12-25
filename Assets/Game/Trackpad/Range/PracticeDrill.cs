using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Sixty seconds of dummies popping up somewhere ahead, one at a time. Counts quickscopes, accuracy and how long each one lived. Outside the drill it keeps the same numbers for free shooting.</summary>
    public class PracticeDrill : MonoBehaviour
    {
        public const float Seconds = 60, Lives = 3f;
        public RangeDummy[] popups;
        public bool Running { get; private set; }
        public float Left { get; private set; }
        /// <summary>Above 0 while counting down to the start.</summary>
        public float Countdown { get; private set; }
        public int Quickscopes { get; private set; }
        public int Kills { get; private set; }
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Missed { get; private set; }
        public float LastSeconds { get; private set; }
        public float Accuracy => Shots == 0 ? 0 : Mathf.Min(1f, Hits / (float)Shots);
        public float Reaction => _times == 0 ? 0 : _sum / _times;
        public bool NewBest { get; private set; }
        /// <summary>Counts up whenever a number on the boards may have changed.</summary>
        public int Version { get; private set; }

        public static int BestQuickscopes { get; private set; }
        public static float BestAccuracy { get; private set; }
        public static float BestReaction { get; private set; }
        static void LoadBest() { if (!GameSettings.Persist) return; BestQuickscopes = PlayerPrefs.GetInt("range.quickscopes"); BestAccuracy = PlayerPrefs.GetFloat("range.accuracy"); BestReaction = PlayerPrefs.GetFloat("range.reaction"); }
        static void SaveBest() { if (!GameSettings.Persist) return; PlayerPrefs.SetInt("range.quickscopes", BestQuickscopes); PlayerPrefs.SetFloat("range.accuracy", BestAccuracy); PlayerPrefs.SetFloat("range.reaction", BestReaction); PlayerPrefs.Save(); }

        RangeDummy _now; float _next, _sum, _freeSince; int _times, _lastShot, _last = -1; readonly List<int> _near = new();

        void Awake() => LoadBest();
        void OnEnable() { GameEvents.ShotFired += OnShot; GameEvents.ActorDamaged += OnHit; GameEvents.ActorKilled += OnKill; SteelTarget.Struck += OnSteel; _freeSince = Time.time; }
        void OnDisable() { GameEvents.ShotFired -= OnShot; GameEvents.ActorDamaged -= OnHit; GameEvents.ActorKilled -= OnKill; SteelTarget.Struck -= OnSteel; }

        public void Begin() { Clear(); Running = true; Countdown = 3; Left = Seconds; NewBest = false; if (Local.Player != null) { var w = Local.Player.CurrentWeapon; if (!w || !w.IsSniper) Local.Player.GiveWeapon(WeaponCatalog.Get("longbow")); Local.Player.RefillAmmo(true); } foreach (var p in popups) p.Lower(); }
        public void Stop() { if (!Running) return; Running = false; Countdown = 0; foreach (var p in popups) p.Lower(); _now = null; Clear(); }
        void Clear() { Quickscopes = Kills = Shots = Hits = Missed = _times = 0; _sum = LastSeconds = 0; _now = null; _next = 0; _freeSince = Time.time; Version++; }

        void OnShot(ShotEvent e) { if (e.Shooter != Local.Actor || !e.Shooter || Countdown > 0) return; Shots++; Version++; }
        void Landed(int shot) { if (shot == _lastShot && shot != 0 || Countdown > 0) return; _lastShot = shot; Hits++; Version++; }
        void OnHit(DamageEvent e) { if (e.Info.Attacker && e.Info.Attacker == Local.Actor && e.Info.Type == DamageType.Bullet) Landed(e.Info.ShotId); }
        void OnSteel(SteelTarget t, DamageInfo i) { if (i.Attacker && i.Attacker == Local.Actor) Landed(i.ShotId); }
        void OnKill(KillInfo k)
        {
            if (!k.Killer || k.Killer != Local.Actor || k.Victim is not RangeDummy d) return; Kills++; if ((k.Final.Flags & ShotFlags.QuickScope) != 0) Quickscopes++;
            if (d == _now) { LastSeconds = Time.time - d.RaisedAt; _sum += LastSeconds; _times++; _now = null; _next = Time.time + Random.Range(0.25f, 0.6f); } Version++;
        }

        void Update()
        {
            if (!Running) return;
            if (Countdown > 0) { var before = Mathf.CeilToInt(Countdown); Countdown -= Time.deltaTime; if (Mathf.CeilToInt(Countdown) != before) { Services.Audio.Play2D(Countdown > 0 ? Cues.Countdown : Cues.MatchStart); Trackpad.Haptic(HapticKind.Tick); } if (Countdown > 0) return; Countdown = 0; _next = Time.time + 0.4f; }
            Left -= Time.deltaTime; if (Left <= 0) { Finish(); return; }
            if (_now) { if (Time.time - _now.RaisedAt > Lives) { _now.Lower(); _now = null; Missed++; Version++; _next = Time.time + 0.4f; } }
            else if (Time.time >= _next) { _now = Pick(); if (_now) _now.Raise(); }
        }
        /// <summary>Any dummy but the last one, within a flick of where the player looks.</summary>
        RangeDummy Pick()
        {
            _near.Clear(); var view = Local.View ? Local.View.transform : transform; for (var i = 0; i < popups.Length; i++) { if (i == _last || popups[i].IsAlive) continue; var to = popups[i].transform.position - view.position; to.y = 0; var f = view.forward; f.y = 0; if (Vector3.Angle(f, to) < 38) _near.Add(i); }
            if (_near.Count == 0) for (var i = 0; i < popups.Length; i++) if (i != _last) _near.Add(i); return _near.Count == 0 ? null : popups[_last = _near[Random.Range(0, _near.Count)]];
        }
        void Finish()
        {
            Running = false; Left = 0; if (_now) _now.Lower(); _now = null; if (Quickscopes > BestQuickscopes) { BestQuickscopes = Quickscopes; NewBest = true; } if (Kills >= 5) { if (Accuracy > BestAccuracy) BestAccuracy = Accuracy; if (BestReaction <= 0 || Reaction < BestReaction) BestReaction = Reaction; } SaveBest(); Version++;
            Services.Audio.Play2D(NewBest ? Cues.Victory : Cues.MatchStart, 0.6f); GameEvents.Announce(NewBest ? "New best" : "Time's up", $"{Named(Quickscopes)}, {Accuracy * 100:0}% accuracy", NewBest ? AnnounceKind.Good : AnnounceKind.Info);
        }
        public static string Named(int quickscopes) => quickscopes == 1 ? "1 quickscope" : $"{quickscopes} quickscopes";
        /// <summary>Quickscopes per minute: of the drill, or of free shooting so far.</summary>
        public float PerMinute => Quickscopes * 60f / Mathf.Max(10f, Running ? Seconds - Left : Time.time - _freeSince);
    }
}
