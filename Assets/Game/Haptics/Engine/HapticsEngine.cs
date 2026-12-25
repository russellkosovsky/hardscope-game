using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Turns what happens in the game into pulses. Moments are short sequences (a hit, then its ring). Shakes and steady rumbles of all lanes are woven into one texture
    /// that is laid out 60 ms ahead, so it neither depends on the frame rate nor outlives a hang. The scheduler behind the motor keeps the space around shots clear.
    /// </summary>
    public sealed class HapticsEngine : IHaptics
    {
        // What wins when two pulses collide. The world's texture gives way to everything, own shots only to a close blast and death.
        const byte Texture = 1, Small = 2, Mid = 3, Strong = 4, Own = 5, Top = 6;
        const float Ahead = 0.06f, HoldLasts = 0.15f;
        /// <summary>How long the pad may still quiver after a pulse, for the trigger. An estimate: nobody has measured it with a finger on the pad.</summary>
        const double Settle = 0.012;

        struct Lane { public float Shake, Seconds, Hold; public double ShakeAt, HoldAt; }
        readonly IPadMotor _motor; readonly Lane[] _lanes = new Lane[6]; readonly PadPulse[] _seq = new PadPulse[32]; readonly double[] _last = new double[64];
        int _n; double _next; bool _idle = true; uint _seed = 7; float _scale; WeaponDef _gun; double _shotAt = -9; int _burst; bool _ready; double _checked = -9;

        public HapticsEngine(IPadMotor motor) { _motor = motor; Array.Fill(_last, -9); }
        public IPadMotor Motor => _motor;
        public bool Available { get { if (_motor.Now - _checked > 0.25 || _motor.Now < _checked) { _checked = _motor.Now; _ready = _motor.Ready; } return _ready; } }
        public float SincePulse => (float)_motor.Since;
        public bool Shaking(double hostTime) => _motor.Moving(hostTime, Settle);
        static float Master => Mathf.Clamp(GameSettings.Data.trackpadHaptics, 0f, 1.5f);
        static float Rumble => Master * Mathf.Clamp(GameSettings.Data.trackpadRumble, 0f, 1.5f);

        /// <summary>A menu came or went: the world lets go of the hand at once, the menu's own ticks stay.</summary>
        public void Quiet() { Array.Clear(_lanes, 0, _lanes.Length); _idle = true; _burst = 0; _motor.Clear(~(1u << (int)RumbleLane.Interface)); }
        public void StopAll() { Array.Clear(_lanes, 0, _lanes.Length); _idle = true; _burst = 0; _motor.Clear(~0u); }

        // ------------------------------------------------------------------ moments
        void Add(PadShape shape, float ms, float strength, byte rank, bool waits = false) { if (_n < _seq.Length) _seq[_n++] = new PadPulse { At = ms * 0.001, Shape = shape, Strength = strength * _scale, Rank = rank, Flags = waits ? PadPulse.Waits : (byte)0 }; }
        void Send(RumbleLane lane, bool replace = false) { for (var i = 0; i < _n; i++) _seq[i].Lane = (byte)lane; if (_n > 0) _motor.Submit(_seq, _n, replace ? 1u << (int)lane : 0); _n = 0; }

        /// <summary>The same thing twice within this many seconds is one thing: eight pellets are one hit.</summary>
        static float Gap(HapticKind k) => k switch { HapticKind.Shot or HapticKind.ShotHeavy => 0.03f, HapticKind.Hit or HapticKind.HitHead or HapticKind.Kill => 0.05f, HapticKind.Explosion => 0.06f, HapticKind.Death => 0.5f, HapticKind.UiHover => 0.035f, _ => 0.025f };

        public void Play(HapticKind kind, float strength = 1f, WeaponDef gun = null)
        {
            var master = Master; if (master <= 0.01f || !(strength > 0.01f)) return; var now = _motor.Now; if (now - _last[(int)kind] < Gap(kind)) return; _last[(int)kind] = now;
            var s = Mathf.Clamp01(strength); _scale = master * (0.35f + 0.65f * s); _n = 0; var heavy = gun && gun.weaponClass is WeaponClass.Lmg or WeaponClass.Launcher or WeaponClass.Shotgun || gun && gun.weaponClass == WeaponClass.Sniper && gun.hapticKick > 0.9f;
            switch (kind)
            {
                case HapticKind.Shot: case HapticKind.ShotHeavy: Shot(gun, strength, kind == HapticKind.ShotHeavy, master, now); return;

                // ---- the gun in the hand
                case HapticKind.TriggerBreak: { var c = Click; if (c <= 0f) return; var pull = gun ? gun.Feel(HudState.Upgraded).Weight : 1f; Add(pull < 0.9f ? PadShape.Tick : pull < 1.2f ? PadShape.Click : PadShape.Latch, 0, c * (0.7f + 0.3f * pull), Mid); if (pull >= 1.2f) Add(PadShape.Click, 13, c, Mid); Send(RumbleLane.Weapon); return; }
                case HapticKind.TriggerReset: { var c = Click; if (c <= 0f) return; Add(PadShape.Tick, 0, c * 0.6f, Small); Send(RumbleLane.Weapon); return; }
                case HapticKind.DryFire: Add(PadShape.Latch, 0, 0.75f, Mid); Add(PadShape.Tick, 42, 0.5f, Small); Send(RumbleLane.Weapon); return;
                case HapticKind.Reload: Add(heavy ? PadShape.Click : PadShape.Latch, 0, heavy ? 1f : 0.85f, Mid); if (s > 0.6f) Add(heavy ? PadShape.Snap : PadShape.Click, 16, 0.8f, Mid); Send(RumbleLane.Weapon); return;
                case HapticKind.Rechamber: if (s < 0.65f) { Add(PadShape.Latch, 0, 0.8f, Mid); Add(PadShape.Rough, 14, 0.9f, Small); Add(PadShape.Rough, 26, 0.7f, Small); } else { Add(PadShape.Rough, 0, 0.8f, Small); Add(PadShape.Click, 10, 1.05f, Mid); Add(PadShape.Ring, 28, 0.6f, Small); } Send(RumbleLane.Weapon); return; // open, then home
                case HapticKind.Swap: Add(PadShape.Soft, 0, 0.7f, Small); Add(PadShape.Latch, 55, 0.6f, Small); Send(RumbleLane.Weapon, true); return;
                case HapticKind.ScopeIn: Add(PadShape.Tick, 0, 0.8f, Small); Send(RumbleLane.Weapon); return; // one tick: the owner felt two as a stutter
                case HapticKind.Melee: Add(PadShape.Rough, 0, 0.8f, Small); Add(PadShape.Rough, 18, 1f, Small); Add(PadShape.Rough, 36, 0.6f, Small); Send(RumbleLane.Weapon, true); return;
                case HapticKind.MeleeHit: Add(PadShape.Punch, 0, 0.95f, Own); Add(PadShape.Low, 30, 0.7f, Mid); Add(PadShape.Low, 54, 0.35f, Small); Send(RumbleLane.Weapon, true); return;
                case HapticKind.PinPull: Add(PadShape.Latch, 0, 0.9f, Mid); Add(PadShape.Rough, 16, 0.6f, Small); Add(PadShape.Tick, 46, 0.8f, Small); Send(RumbleLane.Weapon); return;
                case HapticKind.Throw: Add(PadShape.Rough, 0, 0.6f, Small); Add(PadShape.Soft, 22, 0.9f, Small); Send(RumbleLane.Weapon); return;

                // ---- what the shots do. They wait for the shot that caused them
                case HapticKind.Hit: Add(PadShape.Tick, 0, 0.85f, Mid, true); Send(RumbleLane.Interface); return;
                case HapticKind.HitHead: Add(PadShape.Latch, 0, 0.9f, Strong, true); Add(PadShape.Click, 24, 0.85f, Mid, true); Send(RumbleLane.Interface); return;
                case HapticKind.Kill: Add(PadShape.Snap, 0, 0.95f, Strong, true); Add(PadShape.Soft, 44, 0.95f, Mid, true); Send(RumbleLane.Interface); return;

                // ---- what is done to the player
                case HapticKind.Hurt: Add(PadShape.Crack, 0, 0.72f, Strong, true); Add(PadShape.Low, 26, 0.55f, Mid); Send(RumbleLane.Damage); return;
                case HapticKind.HurtHeavy: Add(PadShape.Punch, 0, 1f, Own, true); Add(PadShape.Low, 30, 0.9f, Mid); Add(PadShape.Low, 54, 0.65f, Mid); Add(PadShape.Low, 82, 0.4f, Small); Send(RumbleLane.Damage); return;
                case HapticKind.Death: Add(PadShape.Thump, 0, 1.1f, Top); for (var i = 0; i < 6; i++) Add(PadShape.Low, 34 + 30 * i + 5 * i * i, 1f - 0.13f * i, Strong); Add(PadShape.Soft, 385, 0.7f, Strong); Send(RumbleLane.Damage, true); return;
                case HapticKind.Heartbeat: Add(PadShape.Soft, 0, 1f, Small); Add(PadShape.Soft, 135, 0.72f, Small); Send(RumbleLane.Body); return;
                case HapticKind.Shield: Add(PadShape.Ring, 0, 1f, Mid); Add(PadShape.Ring, 20, 0.75f, Small); Add(PadShape.Ring, 44, 0.45f, Small); Send(RumbleLane.Body); return;
                case HapticKind.Explosion:
                    if (s > 0.35f) Add(PadShape.Thump, 0, 1.08f, s > 0.6f ? Top : Own, true); else Add(PadShape.Low, 0, 0.9f, Mid, true);
                    for (var i = 0; i < 1 + (int)(s * 6); i++) Add(PadShape.Low, (s > 0.35f ? 30 : 22) + 26 * i + 4 * i * i, 0.95f * Mathf.Exp(-0.3f * i), i < 2 ? Mid : Small); Send(RumbleLane.Blast, true); return;

                // ---- the body and the world
                case HapticKind.Land: if (s < 0.5f) Add(PadShape.Soft, 0, 0.8f, Mid); else { Add(PadShape.Punch, 0, 0.85f, Mid); Add(PadShape.Low, 30, 0.7f, Small); Add(PadShape.Low, 56, 0.4f, Small); } Send(RumbleLane.Body); return;
                case HapticKind.Slide: Add(PadShape.Soft, 0, 0.8f, Small); for (var i = 0; i < 4; i++) Add(PadShape.Rough, 16 + 17 * i, 0.9f - 0.18f * i, Small); Send(RumbleLane.Body); return;
                case HapticKind.Mantle: Add(PadShape.Soft, 0, 0.8f, Small); Add(PadShape.Click, 95, 0.6f, Small); Send(RumbleLane.Body); return;
                case HapticKind.Pickup: Add(PadShape.Click, 0, 0.7f, Mid, true); Add(PadShape.Tick, 48, 0.8f, Small, true); Send(RumbleLane.Interface); return;
                case HapticKind.Medal: Add(PadShape.Click, 0, 0.7f, Mid, true); Add(PadShape.Snap, 62, 0.85f, Mid, true); Send(RumbleLane.Interface); return;
                case HapticKind.RoundStart: Add(PadShape.Punch, 0, 0.6f, Mid, true); Add(PadShape.Punch, 120, 0.75f, Mid, true); Add(PadShape.Thump, 260, 0.95f, Mid, true); Add(PadShape.Low, 292, 0.6f, Small); Send(RumbleLane.World); return;
                case HapticKind.UiHover: Add(PadShape.Tick, 0, 0.6f, Small); Send(RumbleLane.Interface); return;
                case HapticKind.UiClick: Add(PadShape.Click, 0, 0.75f, Small); Send(RumbleLane.Interface); return;
                default: Add(PadShape.Tick, 0, 0.8f, Small); Send(RumbleLane.Interface); return;
            }
        }
        static float Click => Mathf.Clamp(GameSettings.Data.trackpadClick, 0, 3) switch { 0 => 0f, 1 => 0.6f, 2 => 0.9f, _ => 1.25f };

        /// <summary>One round: the blow, for the heaviest a second one, and a ring that dies over the gun's hapticTail. In a burst the beat comes first and the ring only fills what is left between two rounds.</summary>
        void Shot(WeaponDef gun, float strength, bool heavy, float master, double now)
        {
            var hand = gun ? gun.Feel(HudState.Upgraded) : new HandFeel(1f, 0.55f, heavy ? 0.8f : 0.4f, heavy ? 0.2f : 0.05f); var kick = hand.Kick; var tail = hand.Tail; var type = gun ? gun.weaponClass : heavy ? WeaponClass.Sniper : WeaponClass.AssaultRifle;
            var since = (float)(now - _shotAt); var beat = gun ? gun.ShotInterval : 0.09f; var running = gun == _gun && since < Mathf.Max(beat * 1.7f, 0.1f) && (!gun || gun.fireMode is FireMode.Auto or FireMode.Burst or FireMode.Stream);
            _burst = running ? _burst + 1 : 0; _gun = gun; _shotAt = now;
            // The first round stands out, the next ones start a little lower and climb as the gun works itself up.
            var a = master * Mathf.Clamp(strength / 0.8f, 0.3f, 1.12f) * Mathf.Lerp(0.55f, 1.05f, kick) * (_burst == 0 ? 1.05f : Mathf.Lerp(0.88f, 1.1f, 1f - Mathf.Exp(-_burst / 7f))); _scale = 1f; _n = 0;
            var auto = gun && gun.fireMode is FireMode.Auto or FireMode.Stream; var fast = auto && beat < 0.07f; var light = fast && _burst % 2 == 1; if (light) a *= 0.66f; // above 860 rounds a minute: strong, light, strong, light
            var blow = type switch { WeaponClass.Pistol => kick < 0.5f ? PadShape.Snap : PadShape.Crack, WeaponClass.Smg => PadShape.Snap, WeaponClass.AssaultRifle => PadShape.Crack, WeaponClass.Lmg or WeaponClass.Sniper => PadShape.Punch, WeaponClass.Shotgun => PadShape.Thump, WeaponClass.Launcher => PadShape.Soft, WeaponClass.Special => PadShape.Buzz, _ => PadShape.Tick };
            Add(blow, 0, type == WeaponClass.Launcher ? a * 1.4f : a, Own); var t = PadWave.All[(int)blow].Length * 1000f + 10f;
            if (type == WeaponClass.Shotgun) { Add(PadShape.Punch, t, a * 0.7f, Strong); t += 26f; }                                // the boom, then the shove
            else if (type == WeaponClass.Sniper && kick > 0.9f) { Add(PadShape.Thump, t, a * 0.85f, Strong); t += 32f; }            // the .50 hits twice
            else if (type == WeaponClass.Launcher) { Add(PadShape.Thump, t - 6f, a * 0.8f, Strong); t += 24f; }                     // hollow: soft first, then low
            else if (type == WeaponClass.Special) { Add(PadShape.Buzz, t - 6f, a * 0.9f, Strong); Add(PadShape.Snap, t + 9f, a * 0.8f, Strong); t += 26f; }
            var low = type is WeaponClass.Lmg or WeaponClass.Sniper or WeaponClass.Shotgun or WeaponClass.Launcher || kick > 0.7f; var end = tail * 1000f; if (auto) end = light ? 0f : Mathf.Min(end, beat * 1000f - 20f); var gap = 20f;
            for (var start = t; t < end && _n < 16; t += gap, gap *= 1.09f) { var u = (t - start) / Mathf.Max(1f, end - start); Add(low && u < 0.7f ? PadShape.Low : PadShape.Ring, t, a * 0.75f * Mathf.Exp(-2.2f * u), Small); }
            Send(RumbleLane.Weapon, true);
        }

        // ------------------------------------------------------------------ texture
        float Level(ref Lane l, double t)
        {
            var hold = t - l.HoldAt < HoldLasts ? l.Hold : 0f; if (l.Shake <= 0f) return hold;
            var u = (float)((t - l.ShakeAt) / l.Seconds); if (u >= 1f) { l.Shake = 0f; return hold; }
            return Mathf.Max(hold, l.Shake * Mathf.Pow(1f - Mathf.Max(0f, u), 1.4f));
        }
        public void Shake(RumbleLane lane, float strength, float seconds)
        {
            if (!(strength > 0.01f) || !(seconds > 0.01f) || Rumble <= 0.01f) return; var now = _motor.Now; ref var l = ref _lanes[(int)lane]; strength = Mathf.Clamp01(strength); if (Level(ref l, now) >= strength) return;
            l.Shake = strength; l.Seconds = Mathf.Min(seconds, 4f); l.ShakeAt = now; Wake(now); Weave(now);
        }
        public void Hold(RumbleLane lane, float level) { if (float.IsNaN(level)) return; ref var l = ref _lanes[(int)lane]; l.Hold = Mathf.Clamp01(level); l.HoldAt = _motor.Now; Wake(l.HoldAt); }
        void Wake(double now) { if (_idle) { _idle = false; _next = now; } }

        float Chance() { _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5; return (_seed & 0xffff) / 65535f; }

        void Weave(double now)
        {
            if (_idle) return; if (_next < now) _next = now + 0.002; var rumble = Rumble; if (rumble <= 0.01f) return; _n = 0;
            while (_next < now + Ahead)
            {
                int first = -1; float best = 0f, rest = 0f; for (var i = 0; i < _lanes.Length; i++) { var v = Level(ref _lanes[i], _next); if (v > best) { rest = best; best = v; first = i; } else if (v > rest) rest = v; }
                var level = Mathf.Min(1f, best + 0.3f * rest); if (level < 0.03f) { _idle = true; break; }
                // Stronger is denser. Each lane has its own grain, so that a blast, a hit and a slide are told apart.
                var (shape, slow, quick, ragged) = (RumbleLane)first switch
                {
                    RumbleLane.Damage => (level > 0.45f ? PadShape.Low : PadShape.Ring, 46f, 21f, 0.5f), RumbleLane.Blast => (level > 0.75f ? PadShape.Thump : PadShape.Low, 54f, 25f, 0.2f), RumbleLane.World => (level > 0.4f ? PadShape.Low : PadShape.Soft, 72f, 32f, 0.15f),
                    RumbleLane.Body => (PadShape.Rough, 34f, 20f, 0.4f), RumbleLane.Weapon => (_lanes[first].Shake > 0f ? PadShape.Buzz : PadShape.Rough, 30f, 16f, 0.3f), _ => (PadShape.Soft, 60f, 40f, 0f)
                };
                _scale = rumble; if (_n < _seq.Length) { Add(shape, (float)(_next - now) * 1000f, 0.12f + 0.88f * level, Texture); _seq[_n - 1].Lane = (byte)first; }
                _next += Mathf.Lerp(slow, quick, Mathf.Sqrt(level)) * (1f + ragged * (Chance() - 0.5f)) * 0.001f;
            }
            if (_n > 0) _motor.Submit(_seq, _n, 0); _n = 0;
        }

        /// <summary>Once per frame, after everyone has said what they want.</summary>
        public void Tick(bool wanted) { _motor.Beat(wanted); if (wanted) Weave(_motor.Now); }
    }
}
