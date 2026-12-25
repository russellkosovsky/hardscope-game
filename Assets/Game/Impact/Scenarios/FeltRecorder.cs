using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Stands in for the pad's motor and for the finger on it: writes down everything that would be felt, and aims and fires at the nearest enemy.</summary>
    public sealed class FeltRecorder : IHaptics, ITrackpad
    {
        struct Line { public float At, Seconds, Strength; public string What; public bool World; }
        readonly List<Line> _lines = new(); readonly Dictionary<string, (int played, int dropped)> _why = new(); readonly StringBuilder _text = new(); float _start;
        public int Hits, HitsFelt, WhileAway, OwnShots, Doubles; float _tremor = -1f, _cause = -2f; int _hitFrame = -1, _feltFrame = -1;
        readonly TapeMotor _tape = new(); HapticsEngine _engine; FeltPump _pump; readonly List<PadPulse> _pulses = new(); readonly PadPulse[] _into = new PadPulse[64];

        public void Begin()
        {
            _tape.Advance(Time.timeAsDouble); _engine = new HapticsEngine(_tape); _pump = new GameObject("FeltPump").AddComponent<FeltPump>(); _pump.Beat = Beat; Object.DontDestroyOnLoad(_pump.gameObject);
            Haptics.Current = this; Trackpad.Current = this; _start = Time.time; ImpactDirector.Instance.Mixer.Trace = OnTrace; GameEvents.ActorDamaged += OnDamaged; GameEvents.ShotFired += OnShot; Weather.Thunder += OnThunder;
        }
        /// <summary>The real engine, on game time, writing a tape of what the motor would have done.</summary>
        void Beat() { _tape.Advance(Time.timeAsDouble); _engine.Tick(true); int n; while ((n = _tape.History(_into)) > 0) for (var i = 0; i < n; i++) _pulses.Add(_into[i]); }
        public void End() { Object.Destroy(_pump.gameObject); _engine.StopAll(); ImpactDirector.Instance.Mixer.Trace = null; GameEvents.ActorDamaged -= OnDamaged; GameEvents.ShotFired -= OnShot; Weather.Thunder -= OnThunder; }
        void OnThunder(float delay) => Note($"        lightning, thunder in {delay:0.0} s");
        void OnShot(ShotEvent e) { if (e.Shooter && e.Shooter == Local.Actor) OwnShots++; }
        void OnDamaged(DamageEvent e)
        {
            if (!e.Victim || e.Victim != Local.Actor || e.Info.Type is DamageType.World or DamageType.Fire or DamageType.Electric) return;
            Note($"        {e.Info.Type} {e.Info.Amount:0} from {(e.Info.Attacker ? e.Info.Attacker.DisplayName : "nobody")}, health {e.Victim.Health:0}"); if (_hitFrame != Time.frameCount) { _hitFrame = Time.frameCount; Hits++; }
        }
        void OnTrace(float now, Felt f, float share)
        {
            _why.TryGetValue(f.Why, out var n); _why[f.Why] = share > 0f ? (n.played + 1, n.dropped) : (n.played, n.dropped + 1); if (share <= 0f) { if (f.Rank > FeltRank.Faint) Note($"  - {f.Why} dropped, {ImpactDirector.Instance.Mixer.Left:0.00} left in the budget"); return; } if (f.Why == "world shake") _tremor = now; else if (f.Why is "blast" or "far blast" or "hound" or "power" or "nuke" or "zm nuke" or "crate leaves") _cause = now; if (_tremor == _cause) Doubles++; Note($"  {f.Why,-18} {f.Rank,-7} {f.Kind} {f.Strength * share:0.00}{(f.Shake > 0f ? $", shakes {f.Lane} {f.Shake * share:0.00} for {f.Seconds:0.00} s" : "")}{(share < 0.99f ? $" (turned down to {share * 100:0} %)" : "")}");
            if (f.Rank >= FeltRank.Hurt && _hitFrame == Time.frameCount && _feltFrame != _hitFrame) { _feltFrame = _hitFrame; HitsFelt++; }
            if (!f.Always && (!Local.Actor || !Local.Actor.IsAlive || UiState.MenuOpen || Local.View != Local.Player.Camera)) WhileAway++;
            _lines.Add(new Line { At = now, What = f.Why, Strength = f.Strength * share, Seconds = Mathf.Max(ImpactTuning.Length(f.Kind), f.Seconds), World = true });
        }
        public void Note(string s) => _text.AppendLine((Time.time - _start).ToString("000.000", CultureInfo.InvariantCulture) + " " + s);

        // ---- the motor
        public bool Available => true; public float SincePulse => 9f; public void StopAll() => _engine.StopAll(); public void Shake(RumbleLane lane, float strength, float seconds) => _engine.Shake(lane, strength, seconds); public void Hold(RumbleLane lane, float level) => _engine.Hold(lane, level);
        public void Play(HapticKind kind, float strength, WeaponDef gun) { _engine.Play(kind, strength, gun); if (kind is HapticKind.Shot or HapticKind.ShotHeavy or HapticKind.Heartbeat or HapticKind.Kill or HapticKind.Hit or HapticKind.HitHead) Note($"    ({kind} {strength:0.00})"); }

        // ---- the finger
        public bool Shooting = true; bool _fire, _pressed; int _frame = -1; float _burst;
        public bool Active => true; public TrackpadScheme Scheme => TrackpadScheme.TwoFinger; public bool AimHeld => _fire; public bool FireHeld => _fire; public bool FirePressed => _pressed; public bool ZoomToggled => false; public void Haptic(HapticKind kind) { } public WeaponDef Weapon { get; private set; }
        public Vector2 ConsumeLook(in LookContext c)
        {
            if (_frame == Time.frameCount) return Vector2.zero; _frame = Time.frameCount; Weapon = c.Weapon; var was = _fire; _fire = _pressed = false; if (!Shooting || !c.Shooter) return Vector2.zero;
            Actor best = null; var near = 60f * 60f; foreach (var a in Actor.All) { if (!a.IsAlive || !c.Shooter.IsHostileTo(a)) continue; var d = (a.BodyCenter - c.Eye).sqrMagnitude; if (d < near && !Physics.Linecast(c.Eye, a.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore)) { near = d; best = a; } }
            if (!best) return Vector2.zero; var to = Quaternion.LookRotation(best.BodyCenter - c.Eye).eulerAngles; var now = c.View.eulerAngles; var turn = new Vector2(Mathf.DeltaAngle(now.y, to.y), -Mathf.DeltaAngle(now.x, to.x)); var most = 240f * c.DeltaTime;
            // Bursts with pauses, and a shaky hand, like a person.
            _burst += c.DeltaTime; _fire = turn.magnitude < 3f && Mathf.Repeat(_burst, 1.2f) < 0.6f; _pressed = _fire && !was; return Vector2.ClampMagnitude(turn, most) + Random.insideUnitCircle * 0.25f;
        }

        // ---- the verdict
        /// <summary>Longest time without a pause of at least a tenth of a second in what the world does.</summary>
        public (float longest, float at) LongestBuzz()
        {
            float best = 0f, bestAt = 0f, from = -9f, to = -9f; foreach (var l in _lines) { if (l.At > to + 0.1f) { from = l.At; to = l.At; } to = Mathf.Max(to, l.At + l.Seconds); if (to - from > best) { best = to - from; bestAt = from - _start; } }
            return (best, bestAt);
        }
        public int MostInASecond() { var most = 0; for (int i = 0, j = 0; i < _lines.Count; i++) { while (_lines[i].At - _lines[j].At > 1f) j++; most = Mathf.Max(most, i - j + 1); } return most; }
        public bool Felt(string why) => _why.TryGetValue(why, out var n) && n.played > 0;

        /// <summary>On the motor's tape: waveforms played, the most in one second, and the longest stretch in which it never rested for 80 ms.</summary>
        (int count, int most, float longest, float at) Motor()
        {
            _pulses.Sort((a, b) => a.At.CompareTo(b.At)); var most = 0; var best = 0.0; var bestAt = 0.0; var from = 0.0; for (int i = 0, j = 0; i < _pulses.Count; i++) { var at = _pulses[i].At; while (at - _pulses[j].At > 1.0) j++; most = Mathf.Max(most, i - j + 1); if (i == 0 || at - _pulses[i - 1].At > 0.08) from = at; if (at - from > best) { best = at - from; bestAt = from - _start; } }
            return (_pulses.Count, most, (float)best, (float)bestAt);
        }

        public void Report(ScenarioRunner t, string name)
        {
            var path = Path.Combine(t.OutDir, name + "_timeline.txt"); File.WriteAllText(path, _text.ToString()); t.Log("timeline " + path); _tape.Save(Path.Combine(t.OutDir, name + "_haptics.csv")); _tape.Close(); var seconds = Time.time - _start; var busy = 0f; var end = -9f; foreach (var l in _lines) { var from = Mathf.Max(end, l.At); end = Mathf.Max(end, l.At + l.Seconds); busy += Mathf.Max(0f, end - from); }
            foreach (var (why, n) in _why) t.Log($"  {why}: {n.played} felt, {n.dropped} dropped"); var (longest, at) = LongestBuzz(); t.Log($"{_lines.Count} things in {seconds:0} s, moving {busy / seconds * 100f:0} % of the time, at most {MostInASecond()} in a second, longest without a pause {longest:0.0} s (from {at:0.0} s), own shots {OwnShots}");
            var (count, busiest, run, runAt) = Motor(); t.Log($"motor: {count} waveforms, at most {busiest} in a second, longest without 80 ms of rest {run:0.0} s (from {runAt:0.0} s); guns included");
            t.Expect(Doubles == 0, $"no blast or strike is felt twice ({Doubles})"); t.Expect(HitsFelt == Hits, $"every hit taken is felt at once ({HitsFelt} of {Hits})"); t.Expect(WhileAway == 0, $"nothing while dead, in a menu or in a replay ({WhileAway})"); t.Expect(MostInASecond() <= 14, "no spam within a second"); t.Expect(longest < 4f, "no constant buzz");
        }
    }
}
