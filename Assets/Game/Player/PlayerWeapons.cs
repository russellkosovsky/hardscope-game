using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What the hands are doing: slots, aiming, firing, reloading, swapping, melee, grenades. Every state can be interrupted; the only waits are
    /// the ones a weapon's numbers ask for. Times are kept exactly, so rate of fire does not depend on frame rate.
    /// </summary>
    public sealed class PlayerWeapons
    {
        public enum Hand { Ready, Draw, Holster, Reload, ShellStart, ShellLoop, ShellEnd, Melee, Cook, Throw, Gesture }

        public sealed class Slot
        {
            public WeaponDef Def; public bool Upgraded; public int Mag, Reserve;
            /// <summary>Seconds until the bolt or pump is home, and whether the fired case is still in there.</summary>
            public float Chamber; public bool Spent;
            public int MagSize => Mathf.Max(1, Mathf.RoundToInt(Def.magSize * (Upgraded ? Def.forgeMagMul : 1f)));
            public int MaxReserve => Mathf.RoundToInt((GameSession.Config.mode == GameMode.Zombies && Def.zombiesReserve > 0 ? Def.zombiesReserve : Def.reserveAmmo) * (Upgraded ? Def.forgeReserveMul : 1f));
            public void Fill() { Mag = MagSize; Reserve = MaxReserve; Chamber = 0f; Spent = false; }
        }

        const float QuickscopeWindow = 0.4f, MeleeHit = 0.12f, MeleeTime = 0.45f, KnifeClip = 0.52f, MeleeReach = 1.7f, LungeReach = 3.1f, PinTime = 0.32f, ReleaseTime = 0.1f, ThrowTime = 0.42f, GunBack = 0.22f, FragFuse = 3.5f, BreathTime = 4f;

        readonly PlayerActor _p; readonly List<Slot> _slots = new(); int _current = -1, _next = -1, _previous = -1, _limit = 2;
        double _now, _nextShot, _adsStart = -9, _pressed = -9, _lastShot = -9; float _handTime, _handLength; bool _queued, _latchAim, _committed, _meleeDone, _released;
        float _ads, _sprint, _bloom, _scopedFor, _breath = 1f, _winded, _swayClock; int _string, _burst, _tracer; bool _zoom2, _aimHeld, _overlay, _fireHeld, _autoReload;
        bool _lethalInHand, _slash; double _lastBlow = -9; float _cooked, _held, _pulse, _pulseGap; Vector2 _swayNow; Actor _prey;
        readonly float[] _yawBins = new float[128]; int _yawBin; float _yawTime;
        static readonly RaycastHit[] Hits = new RaycastHit[16];
        readonly Dictionary<(string, string), string> _cues = new();

        public LethalType Lethal; public int LethalCount; public TacticalType Tactical; public int TacticalCount;

        public PlayerWeapons(PlayerActor player) { _p = player; _p.GunView.Moment += OnMoment; }

        public Slot Current => _current >= 0 && _current < _slots.Count ? _slots[_current] : null;
        public Slot Other { get { for (var k = 1; k < _slots.Count; k++) { var s = _slots[(_current + k) % _slots.Count]; if (s != Current) return s; } return null; } }
        public WeaponDef Def => Current?.Def;
        public Hand State { get; private set; } = Hand.Ready;
        public float Ads => _ads;
        public float SprintPose => _sprint;
        public bool Scoped => _overlay;
        public bool Aiming => _aimHeld;
        public Vector2 Sway => _swayNow;
        public float BreathLeft => _breath;
        public float Magnification => !Def ? 1f : _zoom2 && Def.adsZoom2 > 0f ? Def.adsZoom2 : Mathf.Max(1f, Def.adsZoom);
        public bool Reloading => State is Hand.Reload or Hand.ShellStart or Hand.ShellLoop or Hand.ShellEnd;
        public float Progress => _handLength > 0f ? Mathf.Clamp01(1f - _handTime / _handLength) : 1f;
        public float ReloadProgress => !Reloading || Current == null ? 0f : State == Hand.Reload ? Progress : (float)Current.Mag / Current.MagSize;
        public bool Cooking => State == Hand.Cook && _lethalInHand && Lethal == LethalType.Frag;
        public bool CanFire => Current is { Mag: > 0 } s && s.Chamber <= 0f && State == Hand.Ready && _sprint <= 0f && _now >= _nextShot;
        PlayerMotor Motor => _p.Motor; PlayerView View => _p.View; GunView Gun => _p.GunView; PlayerModifiers Mods => _p.Modifiers;

        /// <summary>Sprinting waits while the weapon is in use. Auto-sprint waits a little longer after a shot, so a fight is not interrupted by the gun dropping.</summary>
        public bool BlocksSprint(bool autoOnly) => _aimHeld || _ads > 0.3f || _fireHeld && Def && Def.weaponClass != WeaponClass.Melee || _latchAim || Reloading || State is Hand.Melee or Hand.Cook or Hand.Throw || _now - _lastShot < (autoOnly ? 0.4f : 0.1f);

        // ---------------------------------------------------------------- inventory

        public void Clear()
        {
            foreach (var s in _slots) Gun.Forget(s.Def); _slots.Clear(); _current = _next = _previous = -1; _limit = 2; State = Hand.Ready; _handTime = 0f; _ads = _sprint = _bloom = _scopedFor = _winded = 0f; _breath = 1f; _queued = _latchAim = _overlay = _zoom2 = _autoReload = false; _swayNow = Vector2.zero;
            _nextShot = 0; _lastShot = _adsStart = _pressed = -9; _string = _burst = 0; Lethal = LethalType.None; Tactical = TacticalType.None; LethalCount = TacticalCount = 0; Array.Clear(_yawBins, 0, _yawBins.Length); _carrying = HandWanted = false; _after = -1; _before = null; Gun.ShowCarry(null, null); Gun.HideThrow(); Gun.Equip(null, false, false); Gun.SetHidden(false); Gun.LowerNow(0f);
        }

        // ---------------------------------------------------------------- something in the left hand

        bool _carrying; int _after = -1; Slot _before;
        /// <summary>He has reached for a gun that needs both hands: whoever put the thing into the left one takes it back.</summary>
        public bool HandWanted { get; private set; }
        static bool OneHand(WeaponDef d) => !d || d.weaponClass is WeaponClass.Pistol or WeaponClass.Melee;
        /// <summary>The gun is on his back, because one hand cannot hold it.</summary>
        public bool Stowed => _carrying && Current != null && !OneHand(Def);
        int Pistol() { for (var k = 0; k < _slots.Count; k++) if (_slots[k].Def.weaponClass == WeaponClass.Pistol) return k; return -1; }
        public void Carry(Transform thing)
        {
            HandWanted = false; if (thing) { FinishSwap(); Interrupt(); _carrying = true; _after = -1; _before = null; _queued = _latchAim = false; Gun.ShowCarry(thing, WeaponCatalog.Get(LethalType.Frag)); if (OneHand(Def)) return; var p = Pistol(); if (p >= 0) { _before = Current; SwapTo(p); } else Gun.Lower(1f, 0.2f); return; }
            if (!_carrying) return; var stowed = Stowed; _carrying = false; Gun.ShowCarry(null, null); var back = _after >= 0 && _after < _slots.Count ? _after : _before != null ? _slots.IndexOf(_before) : -1; _after = -1; _before = null; if (back >= 0 && back != _current) SwapTo(back); else if (stowed && State is not (Hand.Cook or Hand.Throw or Hand.Gesture)) { _next = -1; Gun.LowerNow(1f); Gun.Lower(0f, 0.25f); Set(Hand.Draw, 0.25f); }      // a drink or a grenade brings the gun back itself when it is over
        }
        /// <summary>A swap while the left hand is full: between pistols as always, for anything bigger the hand must be free first. The gun that is just going down can always be taken back.</summary>
        void Reach(int at) { if (at < 0 || at >= _slots.Count || at == _current && !Stowed && State != Hand.Holster || State is Hand.Cook or Hand.Throw or Hand.Gesture) return; if (!_carrying || OneHand(_slots[at].Def)) { SwapTo(at); return; } _after = at; HandWanted = true; }

        public void SetSlots(int n) { _limit = Mathf.Max(1, n); while (_slots.Count > _limit) Remove(_slots.Count - 1); }

        public Slot Find(string id) { foreach (var s in _slots) if (s.Def.id == id) return s; return null; }

        public void Give(WeaponDef def, bool upgraded, bool switchTo)
        {
            if (!def) return;
            var slot = Find(def.id); var fresh = slot == null; var changed = fresh || slot.Upgraded != upgraded || slot.Def != def; var at = fresh ? _slots.Count < _limit ? _slots.Count : Mathf.Max(0, _current) : _slots.IndexOf(slot);
            if (fresh) { slot = new Slot { Def = def }; Gun.Prepare(def); if (at < _slots.Count) { Gun.Forget(_slots[at].Def); _slots[at] = slot; } else _slots.Add(slot); }
            else if (slot.Def != def) { Gun.Forget(slot.Def); slot.Def = def; Gun.Prepare(def); }   // the same gun with other parts on
            slot.Upgraded = upgraded; slot.Fill();
            if (_carrying && at == _current && !OneHand(def)) { _after = at; HandWanted = true; }
            if (_current < 0 || at == _current && changed) Raise(at, 1f); else if (at == _current) Gun.SetEmpty(false);
            else if (switchTo) { if (State is Hand.Cook or Hand.Throw) Raise(at, 1f); else if (_carrying) Reach(at); else SwapTo(at); }   // a grenade in the hand is put away unspent, it must not keep a new gun out of it
        }

        public void RemoveCurrent() { if (Current != null) Remove(_current); }
        void Remove(int at)
        {
            var was = _current; Gun.Forget(_slots[at].Def); _slots.RemoveAt(at); _previous = -1; if (at < was) _current--;
            if (at != was) return;
            _current = -1; _next = -1; if (_slots.Count > 0) Raise(Mathf.Min(at, _slots.Count - 1), 1f); else { Gun.Equip(null, false, false); Set(Hand.Ready, 0f); }
        }

        public bool NeedsAmmo(string id) { var s = Find(id); return s == null || s.Reserve < s.MaxReserve; }
        public void RefillAmmo(bool magazines) { foreach (var s in _slots) { s.Reserve = s.MaxReserve; if (magazines) s.Mag = s.MagSize; } Gun.SetEmpty(Current is { Mag: 0 }); }
        public void AddAmmo(string id, int rounds) { var s = string.IsNullOrEmpty(id) ? Current : Find(id); if (s != null) s.Reserve = Mathf.Min(s.MaxReserve, s.Reserve + rounds); }

        /// <summary>The bolt of a gun that has left the hand is home. Not before: a swap taken back half-way does not skip it.</summary>
        static void Home(Slot s) { if (s != null) { s.Chamber = 0f; s.Spent = false; } }

        void Set(Hand h, float seconds) { State = h; _handTime = _handLength = seconds; }

        void Raise(int at, float scale)
        {
            if (_current != at) { Home(Current); if (_current >= 0) _previous = _current; }
            _current = at; _next = -1; _zoom2 = false; _queued = false; _bloom = 0f; _string = _burst = 0; _nextShot = 0; Gun.HideThrow(); var s = Current; if (s == null) return;
            var time = s.Def.drawTime * scale; Set(Hand.Draw, time); Gun.Equip(s.Def, s.Upgraded, s.Mag == 0); if (Gun.Play(VmAction.Draw, time, 0f)) Gun.LowerNow(0f); else { Gun.LowerNow(1f); Gun.Lower(0f, time); }
            Cue(s.Def, "draw", 0.7f);
        }

        /// <summary>Starts a swap. It cancels whatever the hands are doing, including the bolt: come back and the rifle is ready.</summary>
        void SwapTo(int at)
        {
            if (at < 0 || at >= _slots.Count || State is Hand.Cook or Hand.Throw or Hand.Gesture) return;
            if (State == Hand.Holster) { if (at == _current) TakeBack(); else _next = at; return; }
            if (at == _current) return;
            var part = State == Hand.Draw ? Progress : 1f; Interrupt(); _next = at; _latchAim = _queued = false;
            var time = (Def ? Def.holsterTime : 0f) * part; Set(Hand.Holster, time); if (Def) Cue(Def, "holster", 0.5f); if (part < 1f || !Gun.Play(VmAction.Holster, time)) Gun.Lower(1f, time);
        }

        /// <summary>Changed your mind half-way down: the same gun comes straight back up.</summary>
        void TakeBack() { var time = Mathf.Max(0.05f, Def.drawTime * Progress); _next = -1; Set(Hand.Draw, time); Gun.Idle(Mathf.Min(0.12f, time)); Gun.Lower(0f, time); }

        /// <summary>Something more urgent than the swap came up (a knife, a grenade): the next gun is simply the one in the hand.</summary>
        void FinishSwap()
        {
            if (State != Hand.Holster) return;
            if (_next >= 0 && _next != _current) { Home(Current); _previous = _current; _current = _next; }
            _next = -1; _zoom2 = false; _bloom = 0f; _string = _burst = 0; _nextShot = 0; var s = Current; Gun.Equip(s.Def, s.Upgraded, s.Mag == 0); Gun.LowerNow(1f); Gun.Lower(0f, 0.15f); Set(Hand.Ready, 0f);
        }

        void Interrupt() { if (Reloading) Gun.Idle(0.08f); _autoReload = false; _burst = 0; if (State is Hand.Reload or Hand.ShellStart or Hand.ShellLoop or Hand.ShellEnd or Hand.Melee) Set(Hand.Ready, 0f); }

        // ---------------------------------------------------------------- frame

        public void Tick(in PlayerCommand c, Vector2 looked, float dt)
        {
            _now += dt; TrackYaw(looked.x, dt); _fireHeld = c.Fire.Held; if (c.Fire.Down) { _queued = true; _pressed = _now; }
            var s = Current; if (s != null && s.Chamber > 0f && State != Hand.Holster) { var before = s.Chamber; s.Chamber -= dt * Mods.FireRate; Bolt(s, before); }
            HandTick(c, dt); if (!_p.IsAlive) return;   // a grenade held too long
            Choose(c); AimTick(c, dt); SprintTick(dt); Trigger(c); Settle(dt);
            if (Stowed && State is Hand.Ready or Hand.Draw && Stowed) Gun.Lower(1f, 0.18f); else if (Stowed && State == Hand.Melee) Gun.Lower(0f, 0.08f);
            Gun.SetScoped(_overlay);
        }

        void Choose(in PlayerCommand c)
        {
            if (_p.Downed) { }
            else if (c.Melee.Down && State is not (Hand.Melee or Hand.Cook or Hand.Throw or Hand.Gesture)) { Melee(); return; }
            else if (c.Lethal.Down && LethalCount > 0 && Lethal != LethalType.None) { StartThrow(true); return; }
            else if (c.Tactical.Down && TacticalCount > 0 && Tactical != TacticalType.None) { StartThrow(false); return; }
            if (Stowed && c.Swap.Down && _slots.Count == 1) { _after = _current; HandWanted = true; }
            if (c.Tactical.Down && Tactical == TacticalType.None && !_p.Downed) Local.RaiseSpareKey();
            if (_slots.Count > 1)
            {
                var from = _next >= 0 ? _next : _current;
                if (c.Slot > 0) Reach(c.Slot - 1); else if (c.Wheel != 0) Reach((from + c.Wheel + _slots.Count) % _slots.Count);
                else if (c.Swap.Down) Reach(_next < 0 && _previous >= 0 && _previous < _slots.Count && _previous != _current ? _previous : (from + 1) % _slots.Count);
            }
            if (c.Sprint.Down && Reloading && c.Move.y > 0.3f) Interrupt();   // sprint cancel; what is already in the gun stays there
            if (c.Reload.Down && !Stowed) { if (!Reload() && State == Hand.Ready && _ads <= 0f) Gun.Play(VmAction.Inspect); }
            if (c.Inspect.Down && State == Hand.Ready && _ads <= 0f) Gun.Play(VmAction.Inspect);
            if (c.Zoom.Down && _overlay && Def.adsZoom2 > 0f) { _zoom2 = !_zoom2; Services.Audio.Play2D(Cues.ScopeIn, 0.6f, 1.25f); Haptics.Play(HapticKind.Tick, 0.6f); }
        }

        void HandTick(in PlayerCommand c, float dt)
        {
            if (State == Hand.Ready) return;
            _handTime -= dt; var s = Current;
            switch (State)
            {
                case Hand.Reload:
                    if (!_committed && Progress >= s.Def.reloadCommit) { _committed = true; Load(s, s.MagSize); }
                    break;
                case Hand.Melee: if (!_meleeDone && _handLength - _handTime >= MeleeHit) MeleeStrike(); break;
                case Hand.Cook:
                    if (Progress >= 1f && _lethalInHand && Lethal == LethalType.Frag) { _cooked += dt; if (_cooked >= FragFuse) { BlowUpInHand(); return; } }
                    var held = _lethalInHand ? c.Lethal.Held : c.Tactical.Held; _held += dt; if (_handTime <= 0f && !held) { if (_held > PinTime + 0.4f) Act(BodyAct.Throw, ThrowTime); /* the arm others saw is long down again */ Set(Hand.Throw, ThrowTime); _released = false; Gun.PlayThrow(VmAction.ThrowEnd, ThrowTime); Services.Audio.Play2D(Cues.GrenadeThrow); }
                    return;
                case Hand.Throw: if (!_released && _handLength - _handTime >= ReleaseTime) ReleaseThrow(); if (_handLength - _handTime >= GunBack) Gun.Aside(0f, 0.34f); break;
                // Somebody is behind them: once the drink is down, trigger, sights or knife bring the gun back at once, and the bottle just falls.
                case Hand.Gesture: if (Gun.Drunk && (c.Fire.Held || c.Ads.Held || c.Melee.Down)) _handTime = 0f; break;
            }
            if (_handTime > 0f) return;
            switch (State)
            {
                case Hand.Holster: Raise(_next >= 0 ? _next : _current, 1f); Haptics.Play(HapticKind.Swap, Heft(Def), Def); break;
                // No fade before a shell: the hands are where the clip begins, and the shell is in the hand at once instead of flying there.
                case Hand.ShellStart: Set(Hand.ShellLoop, s.Def.shellLoopTime / Mods.Reload); Gun.Play(VmAction.ReloadLoop, _handLength, 0f); break;
                case Hand.ShellLoop:
                    Load(s, s.Mag + 1); if (!Gun.HasMoments(VmAction.ReloadLoop)) { Cue(s.Def, "shell"); Feel(HapticKind.Reload, ReloadFeel("shell")); }
                    if (s.Mag < s.MagSize && s.Reserve > 0) { Set(Hand.ShellLoop, s.Def.shellLoopTime / Mods.Reload); Gun.Play(VmAction.ReloadLoop, _handLength, 0f); }
                    else { Set(Hand.ShellEnd, s.Def.shellEndTime / Mods.Reload); Gun.Play(VmAction.ReloadEnd, _handLength); }
                    break;
                case Hand.Throw: Gun.HideThrow(); Gun.Lower(0f, 0.2f); Set(Hand.Draw, 0.16f); break;
                case Hand.Gesture: Gun.HideThrow(); Gun.LowerNow(1f); Gun.Lower(0f, 0.25f); Set(Hand.Draw, 0.2f); break;
                default: Set(Hand.Ready, 0f); break;
            }
        }

        void AimTick(in PlayerCommand c, float dt)
        {
            var d = Def; if (!d || Stowed) { _ads = 0f; _aimHeld = _overlay = false; return; }
            // Raising the sights may overlap the tail of a draw or reload, so aiming is ready the moment the hands are.
            var lead = d.adsInTime * 0.6f; var free = State == Hand.Ready || State == Hand.Draw && _handTime < lead || State == Hand.Reload && _committed && (c.Ads.Down || _handTime < lead) || State == Hand.ShellEnd && _handTime < lead;
            free &= d.weaponClass != WeaponClass.Melee && !(Motor.Mantling && !Motor.Vaulting);
            if (c.Ads.Down && State is (Hand.ShellLoop or Hand.ShellStart) && Current.Mag > 0) { Interrupt(); free = true; }
            var want = (c.Ads.Held || _latchAim) && free; if (want && State == Hand.Reload) Interrupt();
            if (want && !_aimHeld) { _adsStart = _now - dt; Services.Audio.Play2D(Cues.AdsIn, 0.5f); } else if (!want && _aimHeld) Services.Audio.Play2D(Cues.AdsOut, 0.5f);
            _aimHeld = want; _ads = Mathf.Clamp01(_ads + dt * Mods.AdsSpeed / (want ? Mathf.Max(0.01f, d.adsInTime) : -Mathf.Max(0.01f, d.adsOutTime)));

            var over = d.scopeOverlay && _ads >= d.scopeInAt; if (over && !_overlay) { Services.Audio.Play2D(Cues.ScopeIn, 0.8f); Haptics.Play(HapticKind.ScopeIn, 0.8f, d); } _overlay = over;
            Pulse(over && c.Sprint.Held && _breath > 0f && _winded <= 0f && _scopedFor > d.swayDelay, dt);
            if (!over) { _scopedFor = 0f; _swayNow = Ease2.Damp(_swayNow, Vector2.zero, 0.03f, dt); _breath = Mathf.Min(1f, _breath + dt / 3f); _winded = Mathf.Max(0f, _winded - dt); if (_ads <= 0f) _zoom2 = false; return; }

            // Steady at first, so a quickscope is never spoiled; then a slow figure of eight that holding breath flattens.
            _scopedFor += dt; var steady = c.Sprint.Held && _breath > 0f && _winded <= 0f;
            if (steady) { _breath -= dt / BreathTime; if (_breath <= 0f) { _breath = 0f; _winded = 2f; } } else { _breath = Mathf.Min(1f, _breath + dt / 3f); _winded = Mathf.Max(0f, _winded - dt); }
            var size = d.swayDegrees * Mods.Sway * Curve.InOut((_scopedFor - d.swayDelay) / 0.8f) * (steady ? 0.07f : _winded > 0f ? 1.7f : 1f) * (Motor.Stance switch { Stance.Prone => 0.4f, Stance.Crouch => 0.7f, _ => 1f }) * (1f + Mathf.Clamp01(Motor.Speed / 4f) * 0.8f);
            _swayClock += dt * (steady ? 0.35f : 1f); var t = _swayClock * Mathf.PI * 2f;
            var to = new Vector2(Mathf.Sin(t * 0.21f) * 0.75f + Mathf.Sin(t * 0.47f + 1.3f) * 0.25f, Mathf.Sin(t * 0.42f + 0.4f) * 0.55f + Mathf.Sin(t * 0.83f) * 0.15f) * size; _swayNow = Ease2.Damp(_swayNow, to, 0.05f, dt);
        }

        /// <summary>Holding breath through the scope: your own pulse, just at the edge of feeling, slowing as you settle. Silent when the low-health heartbeat is up.</summary>
        void Pulse(bool on, float dt)
        {
            if (!on || _p.HeartPounding) { _pulse = 0.5f; _pulseGap = 0.8f; return; }
            if ((_pulse -= dt) > 0f) return; _pulse = _pulseGap; _pulseGap = Mathf.Min(1.15f, _pulseGap + 0.12f); Haptics.Play(HapticKind.Heartbeat, 0.12f);
        }

        static class Ease2 { public static Vector2 Damp(Vector2 a, Vector2 b, float half, float dt) => Vector2.Lerp(b, a, Mathf.Pow(2f, -dt / half)); }

        void SprintTick(float dt)
        {
            var down = Motor.Sprinting && State is not (Hand.Melee or Hand.Cook or Hand.Throw); var outTime = Def ? Mathf.Max(0.02f, Def.sprintOutTime) : 0.15f;
            _sprint = Mathf.Clamp01(_sprint + (down ? dt / 0.2f : -dt / outTime)); if (_sprint < 1e-4f) _sprint = 0f;
        }

        void Settle(float dt)
        {
            var d = Def; if (!d) return;
            if (d.fireMode == FireMode.Stream && _string > 0 && State == Hand.Ready && _now - _lastShot > d.ShotInterval * 2f) { _string = 0; Gun.Idle(); }
            _bloom = Mathf.Max(0f, _bloom - d.spreadRecovery * dt); if (_now - _lastShot > Mathf.Max(0.22f, d.ShotInterval * 1.6f)) _string = 0;
            if (_autoReload && _now - _lastShot > 0.18f + (d.rechamberTime > 0f ? 0.1f : 0f)) { _autoReload = false; Reload(); }
        }

        /// <summary>Half-angle of the cone the next shot falls in. The crosshair shows exactly this.</summary>
        public float Spread()
        {
            var d = Def; if (!d) return 0f; if (_ads >= d.accurateAt) return d.adsSpread;
            var hip = d.hipSpread + _bloom + Mathf.Clamp01(Motor.Speed / Motor.T.run) * d.moveSpreadAdd + (Motor.Grounded || Motor.Mantling ? 0f : d.airSpreadAdd); if (Motor.Stance != Stance.Stand) hip *= d.crouchSpreadMul;
            var t = _ads / Mathf.Max(0.01f, d.accurateAt); return Mathf.Lerp(Mathf.Min(hip, d.hipSpreadMax), d.adsSpread, t * t);
        }

        // ---------------------------------------------------------------- firing

        void Trigger(in PlayerCommand c)
        {
            if (!_queued) _latchAim = false;   // the sights are only held up for a shot that is still to come
            var s = Current; if (s == null || Stowed) { _queued = false; return; }
            var d = s.Def; if (d.weaponClass == WeaponClass.Melee) { if (_queued) { _queued = false; if (State != Hand.Melee) Melee(); } return; }
            if (_queued && !_latchAim && _now - _pressed > (c.Fire.Held ? 0.45 : 0.18) + (_sprint > 0f ? d.sprintOutTime : 0f)) _queued = false;
            if (Reloading) { if (!c.Fire.Down || s.Mag <= 0) return; Interrupt(); }
            if (s.Mag <= 0)
            {
                if (_queued && State == Hand.Ready) { _queued = false; Cue(d, "dry"); Feel(HapticKind.DryFire, 0.8f); Gun.Push(new Vector3(0f, 0f, 0.002f), new Vector3(0.5f, 0f, 0f)); _burst = 0; Reload(); }
                return;
            }
            if (_burst > 0) { while (_burst > 0 && State == Hand.Ready && _now >= _nextShot && s.Mag > 0) { _burst--; Fire(s, d.ShotInterval / Mods.FireRate); } if (Current != s) return; if (s.Mag == 0) _burst = 0; if (_burst == 0) _nextShot += 0.12; return; }
            if (State != Hand.Ready || _sprint > 0f || s.Chamber > 0f) return;

            var full = d.fireMode is FireMode.Auto or FireMode.Stream;
            if (!(full && c.Fire.Held) && !_queued) return;
            if (HoldForScope(d, c)) { _latchAim = true; return; }
            for (var n = 0; n < 4 && _now >= _nextShot && s.Mag > 0; n++)
            {
                _queued = _latchAim = false; Fire(s, d.ShotInterval / Mods.FireRate); if (Current != s) return;   // the kill changed the gun
                if (d.fireMode == FireMode.Burst) _burst = d.burstCount - 1;
                if (!full || !c.Fire.Held) break;
            }
        }

        /// <summary>A sniper shot pressed a moment before the scope settles waits for that exact moment, even if the aiming finger is already lifting.</summary>
        bool HoldForScope(WeaponDef d, in PlayerCommand c)
        {
            if (!d.IsSniper || !d.scopeOverlay || _ads >= d.accurateAt || !(_aimHeld || _latchAim)) return false;
            var buffer = GameSettings.Data.quickscopeBuffer; if (Trackpad.Active && Trackpad.Current.Scheme == TrackpadScheme.Squeeze) buffer = Mathf.Max(buffer, 0.3f);
            var left = (d.accurateAt - _ads) * d.adsInTime / Mods.AdsSpeed; return _now + left - _pressed <= buffer + 1e-3;
        }

        void Fire(Slot s, float interval)
        {
            var d = s.Def; if (d.rechamberTime > 0f) interval = 0.05f;   // the bolt or pump sets the pace
            _nextShot = Math.Max(_nextShot, _now - Time.deltaTime) + interval; _lastShot = _now; if (!Mods.InfiniteAmmo) s.Mag--;
            if (_autoReload) _autoReload = false; Physics.SyncTransforms();
            var flags = d.quiet ? ShotFlags.FirstPerson | ShotFlags.Suppressed : ShotFlags.FirstPerson; if (_ads >= d.accurateAt) flags |= ShotFlags.Ads; if (_overlay) flags |= ShotFlags.Scoped;
            if (d.IsSniper) { if (_ads < d.scopeInAt) flags |= ShotFlags.NoScope; else if (_now - _adsStart <= QuickscopeWindow) flags |= ShotFlags.QuickScope; }
            if (!Motor.Grounded && !Motor.Mantling) flags |= ShotFlags.Airborne; if (Motor.Sliding) flags |= ShotFlags.Sliding; if (Spun()) flags |= ShotFlags.Spin360; if (s.Upgraded) flags |= ShotFlags.Upgraded; if (Mods.Deathblow) flags |= ShotFlags.Deathblow;

            var eye = View.EyePosition; var aim = Ballistics.Spread(View.Forward, Spread()); var muzzle = Gun.MuzzleWorld();
            var shot = new Shot { Shooter = _p, Weapon = d, Origin = eye, Direction = aim, VisualOrigin = muzzle, Flags = flags, DamageMul = Mods.Damage * (s.Upgraded ? d.forgeDamageMul : 1f), HeadMul = Mods.HeadshotDamage, ShotId = Ballistics.NextShotId() };
            if (d.fireMode == FireMode.Stream) SpecialFire.Flame(shot, _p);
            else if (d.id == "arc") SpecialFire.Arc(shot);
            else if (d.blastRadius > 0f && d.projectileSpeed > 0f && d.weaponClass is WeaponClass.Launcher) ThrowableService.Launch(shot, _p.Velocity);
            else
                for (var k = 0; k < Mathf.Max(1, d.pellets); k++)
                {
                    shot.Direction = d.pellets > 1 ? Ballistics.Spread(aim, d.pelletSpread) : aim; shot.ShowTracer = d.IsSniper || d.pellets > 1 && k % 3 == 0 || d.pellets <= 1 && (_tracer++ % 3 == 0 || s.Mag < 5); Ballistics.Fire(shot);
                }
            GameEvents.RaiseShot(new ShotEvent { Shooter = _p, Weapon = d, Origin = eye, Direction = aim, Flags = flags }); Services.Audio.PlayShot(d, eye, true, d.quiet, s.Upgraded);
            if (Current != s || !_p.IsAlive) return;   // that shot ended something: the mode has changed the gun, or a barrel took the shooter along. The rest is for the gun that fired

            // The hand feels what was fired: single hits for guns, a steady roar or crackle for the two that do not fire bullets.
            if (d.fireMode != FireMode.Stream) { Feel(d.weaponClass is WeaponClass.Sniper or WeaponClass.Shotgun or WeaponClass.Launcher || d.hapticKick >= 0.75f ? HapticKind.ShotHeavy : HapticKind.Shot, 0.8f); if (d.id == "arc") Haptics.Shake(RumbleLane.Weapon, s.Upgraded ? 0.6f : 0.45f, 0.3f); }

            var p = d.recoilPattern; var kick = Vector2.zero;
            if (p is { Length: > 0 }) { var loop = Mathf.Min(4, p.Length); kick = p[_string < p.Length ? _string : p.Length - loop + (_string - p.Length) % loop]; }
            kick += new Vector2(UnityEngine.Random.Range(-1f, 1f) * d.recoilNoise.x, UnityEngine.Random.Range(-1f, 1f) * d.recoilNoise.y); kick *= Mathf.Lerp(d.hipRecoilMul, 1f, _ads) * (Motor.Stance switch { Stance.Prone => 0.7f, Stance.Crouch => 0.85f, _ => 1f });
            var help = _p.Touch && d.fireMode == FireMode.Auto ? Mathf.Clamp(GameSettings.Data.trackpadRecoil, 0, 2) : 0;
            if (help > 0) View.Kick(kick, d.recoilRecovery, interval, _string, GunClimb.Levels[help]); else View.Kick(kick, d.recoilRecovery, d.fireMode is FireMode.Auto or FireMode.Stream ? interval * 1.25f : 0.07f);
            View.Jolt(new Vector3(-0.35f, 0f, UnityEngine.Random.Range(-1f, 1f)) * d.cameraShake); _string++; _bloom += d.spreadPerShot * (1f - _ads);

            var last = s.Mag == 0; Gun.SetEmpty(last); var cycles = d.rechamberTime > 0f;
            Gun.Fired(d, _ads, last && Gun.Has(VmAction.FireLast) ? VmAction.FireLast : VmAction.Fire, 0f);
            if (!_overlay && d.fireMode != FireMode.Stream && Gun.Rig) Services.Vfx.MuzzleFlash(Gun.Rig.muzzle, d, true, s.Upgraded);
            if (cycles) { s.Spent = true; if (!last) s.Chamber = d.rechamberTime; } else if (!BreakAction(d)) Eject(d);
            if (last && s.Reserve > 0) _autoReload = true;
        }

        /// <summary>Holds its spent shells until it is opened.</summary>
        static bool BreakAction(WeaponDef d) => d.weaponClass == WeaponClass.Shotgun && d.rechamberTime <= 0f;

        void Eject(WeaponDef d) { if (!string.IsNullOrEmpty(d.shellFx) && Gun.Rig && Gun.Rig.ejectPort && !_overlay) Services.Vfx.Shell(Gun.Rig.ejectPort, d, _p.Velocity, true); }

        /// <summary>The bolt or pump: a beat after the shot, then the clip, with the case flying out as it opens. Felt as two moments: it comes back, then goes home, harder.</summary>
        void Bolt(Slot s, float before)
        {
            var d = s.Def; var free = State == Hand.Ready; bool Passes(float share) => before > d.rechamberTime * share && s.Chamber <= d.rechamberTime * share;
            if (Passes(0.88f) && free) { if (!Gun.Play(VmAction.Rechamber, d.rechamberTime * 0.88f / Mods.FireRate)) Gun.Push(new Vector3(0.006f, -0.01f, -0.015f), new Vector3(-2f, 0f, 7f)); if (!Gun.HasMoments(VmAction.Rechamber)) Cue(d, "bolt"); }
            if (Passes(0.66f)) { Unload(s); if (free) Feel(HapticKind.Rechamber, 0.5f); if (_overlay) View.Jolt(new Vector3(0.25f, 0.15f, 0.6f)); }
            if (Passes(0.26f) && free) Feel(HapticKind.Rechamber, 0.8f);
            if (s.Chamber < 0f) s.Chamber = 0f;
        }

        void Unload(Slot s) { if (!s.Spent) return; s.Spent = false; Eject(s.Def); }

        void TrackYaw(float yaw, float dt) { _yawTime += dt; while (_yawTime >= 0.01f) { _yawTime -= 0.01f; _yawBin = (_yawBin + 1) % _yawBins.Length; _yawBins[_yawBin] = 0f; } _yawBins[_yawBin] += yaw; }

        /// <summary>330 degrees or more one way within the last 1.2 s. Small wobbles back do not break it.</summary>
        bool Spun()
        {
            float sum = 0f, best = 0f;
            for (var k = 0; k < 120; k++) { sum += _yawBins[(_yawBin - k + _yawBins.Length) % _yawBins.Length]; if (Mathf.Abs(sum) > Mathf.Abs(best)) best = sum; else if (Mathf.Abs(best) > 20f && Mathf.Abs(best - sum) > 15f) break; }
            return Mathf.Abs(best) >= 330f;
        }

        // ---------------------------------------------------------------- reload

        bool Reload()
        {
            var s = Current; if (s == null || s.Mag >= s.MagSize || s.Reserve <= 0 || State is not (Hand.Ready or Hand.ShellEnd) || s.Def.weaponClass == WeaponClass.Melee) return false;
            var d = s.Def; _committed = false; _autoReload = _queued = false; _burst = 0; _latchAim = false; var empty = s.Mag == 0;   // the bolt keeps its own time: reloading does not skip it
            Act(BodyAct.Reload, d.shellReload ? (d.shellStartTime + d.shellLoopTime * Mathf.Min(s.MagSize - s.Mag, s.Reserve) + d.shellEndTime) / Mods.Reload : (empty ? d.reloadEmptyTime : d.reloadTime) / Mods.Reload);
            if (d.shellReload) { Unload(s); Set(Hand.ShellStart, d.shellStartTime / Mods.Reload); Gun.Play(VmAction.ReloadStart, _handLength); return true; }
            Set(Hand.Reload, (empty ? d.reloadEmptyTime : d.reloadTime) / Mods.Reload); var clip = empty && Gun.Has(VmAction.ReloadEmpty) ? VmAction.ReloadEmpty : VmAction.Reload;
            if (!Gun.Play(clip, _handLength, 0.1f)) { Gun.Lower(0.55f, _handLength * 0.2f); } if (!Gun.HasMoments(clip)) Cue(d, empty ? "reload_empty" : "reload"); return true;
        }

        void Act(BodyAct act, float seconds, Actor at = null) => GameEvents.RaiseAct(new ActEvent { Actor = _p, Act = act, Seconds = seconds, At = at });

        void Load(Slot s, int to) { var take = Mathf.Clamp(Mathf.Min(to, s.MagSize) - s.Mag, 0, s.Reserve);   // Resupply may have filled it meanwhile
            s.Mag += take; if (!Mods.InfiniteAmmo) s.Reserve -= take; Gun.SetEmpty(false); if (!Gun.Has(VmAction.Reload)) Gun.Lower(0f, 0.25f); }

        void Feel(HapticKind kind, float strength) => Haptics.Play(kind, Force(kind, strength, Current is { Upgraded: true }), Def);
        /// <summary>A Forge gun works a quarter harder in the hand: bolt, magazine, dry fire. Not its shots: the haptics engine takes their kick from gun.Feel(HudState.Upgraded), and once is enough.</summary>
        public static float Force(HapticKind kind, float strength, bool upgraded) => upgraded && kind is not (HapticKind.Shot or HapticKind.ShotHeavy) ? Mathf.Min(1f, strength * 1.25f) : strength;
        static float ReloadFeel(string moment) => moment switch { "magin" => 0.75f, "bolt" => 0.8f, "open" => 0.6f, "magout" => 0.45f, "shell" => 0.5f, "tap" => 0.65f, _ => 0.35f };
        /// <summary>How the gun answers a moment of a reload: metres and degrees at the peak, then the view. The bolt pulls and pushes along the barrel, a palm under the magazine lifts it.</summary>
        static (Vector3 move, Vector3 turn, Vector3 jolt) Answer(string moment) => moment switch
        {
            "boltup" => (new(0f, 0.002f, 0f), new(-0.4f, 0f, 2.2f), new(0f, 0f, 0.08f)), "boltback" => (new(0f, 0.002f, -0.014f), new(-2f, 0f, 1.2f), new(-0.10f, 0f, 0.12f)), "tap" => (new(0f, 0.013f, 0.002f), new(-3.6f, 0f, 1.6f), new(-0.16f, 0f, 0.10f)),
            "bolthome" => (new(0f, -0.002f, 0.013f), new(1.8f, 0f, -1.2f), new(0.13f, 0f, -0.12f)), "boltdown" => (new(0f, -0.002f, 0f), new(0.4f, 0f, -2.4f), new(0f, 0f, -0.10f)),
            "magin" or "bolt" => (new(0f, 0.011f, -0.006f), new(-3.2f, 0f, 2.4f), new(-0.12f, 0f, 0.18f)), _ => (new(0f, 0.005f, -0.0027f), new(-1.44f, 0f, 1.08f), new(-0.054f, 0f, 0.081f))
        };
        static float Heft(WeaponDef d) => !d ? 0f : d.weaponClass switch { WeaponClass.Lmg or WeaponClass.Launcher or WeaponClass.Special => 0.8f, WeaponClass.Sniper or WeaponClass.Shotgun => 0.65f, WeaponClass.Pistol or WeaponClass.Melee => 0.35f, _ => 0.5f };

        void OnMoment(VmAction a, string name)
        {
            if (a is VmAction.ThrowStart or VmAction.ThrowEnd) { if (name == "pin") PullPin(); return; }
            if (!Def) return; if (name == "belt") { Cue(Def, name); return; }   // the new box is still in the hand, the gun knows nothing of it
            if (name is "open" or "magout" && BreakAction(Def)) for (var k = Current.Mag; k < Current.MagSize; k++) Eject(Def);
            if (name is "bolt" or "boltback" && Reloading) Unload(Current);   // the last round's case leaves when the bolt is opened
            Cue(Def, name); if (!Reloading) return; var (move, turn, jolt) = Answer(name); Gun.Push(move, turn); View.Jolt(jolt);
            if (name is "boltback" or "bolthome") Feel(HapticKind.Rechamber, name == "boltback" ? 0.5f : 0.8f); else Feel(HapticKind.Reload, ReloadFeel(name));   // the same bolt as between two shots
        }

        void Cue(WeaponDef d, string part, float volume = 1f)
        {
            var key = (d.audioId, part); if (!_cues.TryGetValue(key, out var cue)) _cues[key] = cue = $"weapon/{d.audioId}/{part}"; Services.Audio.Play2D(cue, volume);
        }

        // ---------------------------------------------------------------- melee

        void Melee()
        {
            FinishSwap(); Interrupt(); Gun.Lower(0f, 0.08f); _queued = _latchAim = false; Set(Hand.Melee, MeleeTime); _meleeDone = false; Services.Audio.Play2D(Cues.Melee); Haptics.Play(HapticKind.Melee, 0.5f);
            // The knife stabs first; whoever goes on at once slashes and stabs by turns. A gun strikes with its butt.
            _slash = Knife && !_slash && _now - _lastBlow < 1.2; _lastBlow = _now; Gun.Play(Knife && !_slash ? VmAction.Fire : VmAction.Melee, Knife ? KnifeClip : MeleeTime, 0.03f); Gun.Swing(Knife ? _slash ? Blows.Slash : Blows.Stab : OneHand(Def) ? Blows.Pistol : Blows.Butt); View.Jolt(new Vector3(-0.35f, 0.3f, 0.4f));
            // A short lunge at whoever is in front, and a nudge of the view to face them.
            Actor best = null; var bestScore = 0f; var eye = View.EyePosition;
            foreach (var a in Actor.All)
            {
                if (!a.IsAlive || !_p.IsHostileTo(a)) continue;
                var to = a.BodyCenter - eye; var d = Curve.Flat(to).magnitude; if (d > LungeReach || Mathf.Abs(to.y) > 1.8f) continue; var dot = Vector3.Dot(Curve.Flat(to).normalized, Curve.Flat(View.Forward).normalized); var score = dot - 0.05f * d;   // of two in the way the nearer one
                if (dot > 0.86f && score > bestScore && !Physics.Linecast(eye, a.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore)) { bestScore = score; best = a; }
            }
            _prey = best; Act(BodyAct.Melee, MeleeTime, best); if (!best) return;
            var flat = Curve.Flat(best.transform.position - Motor.Position); var gap = flat.magnitude - 0.9f; if (gap > 0.05f) Motor.Lunge(flat.normalized * Mathf.Min(gap / MeleeHit, 14f), MeleeHit, AfterLunge);
            View.Look(new Vector2(Mathf.Clamp(Mathf.DeltaAngle(View.AimYaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg), -12f, 12f) * 0.6f, 0f));
        }

        /// <summary>What is left of the run after a lunge, metres a second: one stops in front of the man instead of running through him. Whoever goes on running is at full speed again at once.</summary>
        const float AfterLunge = 2f;

        void MeleeStrike()
        {
            _meleeDone = true; View.Jolt(Knife && !_slash ? new Vector3(1.1f, -0.3f, -0.8f) : new Vector3(0.3f, -0.9f, 1.1f)); Physics.SyncTransforms(); var knife = Def && Def.weaponClass == WeaponClass.Melee ? Def : WeaponCatalog.Get("knife"); var eye = View.EyePosition; var dir = View.Forward; var damage = knife ? knife.DamageAt(0f) : 135f;
            // A window gives way, and the blade goes on to whoever stands behind it.
            var glass = Glass.Current != null && Physics.Raycast(eye, dir, out var pane, MeleeReach, Layers.BulletMask, QueryTriggerInteraction.Ignore) && Glass.Current.Strike(pane.collider, pane.point, dir * 6f, 1f, _p); if (glass) { Haptics.Play(HapticKind.MeleeHit, 0.45f); View.Jolt(new Vector3(-0.3f, 0.3f, 0.4f)); }
            var target = Stab(eye, dir, out var hit, out var zone);
            // The lunge has carried the body to someone who is not on the line of sight: below a jump, crouched, prone. The blade goes where the body went.
            if (target == null && _prey && _prey.IsAlive) { var to = (_prey.BodyCenter - eye).normalized; if ((target = Stab(eye, to, out hit, out zone)) != null) dir = to; }
            if (target != null)
            {
                var point = hit.distance > 0f ? hit.point : hit.collider.bounds.center; if (Physics.Linecast(eye, point, out var wall, Layers.SightMask, QueryTriggerInteraction.Ignore) && wall.collider != hit.collider) return;
                target.ApplyDamage(new DamageInfo { Amount = damage * Mods.Damage, Type = DamageType.Melee, Zone = zone, Point = point, Direction = dir, Normal = -dir, Attacker = _p, Weapon = knife, Flags = ShotFlags.FirstPerson | (Motor.Sliding ? ShotFlags.Sliding : 0) | (Motor.Grounded ? 0 : ShotFlags.Airborne), Distance = hit.distance, ShotId = Ballistics.NextShotId(), Collider = hit.collider, Force = 90f });
                Stuck(1f); Services.Audio.Play2D(Cues.MeleeHit); if (target is Actor v) { if (v.Skin == SurfaceType.Flesh) Services.Vfx.Blood(point, -dir, dir, zone, !v.IsAlive, hit.collider.transform); else Services.Vfx.Impact(v.Skin, point, -dir, dir, 0.7f, hit.collider.transform); } View.Jolt(new Vector3(1.3f, -0.9f, 1.9f)); Haptics.Play(HapticKind.MeleeHit, target.IsAlive ? 0.75f : 1f);
            }
            else if (!glass && Physics.Raycast(eye, dir, out var w, MeleeReach, Layers.BulletMask, QueryTriggerInteraction.Ignore) && !w.collider.GetComponent<Hitbox>()) { Stuck(0.6f); var surface = Surface.Of(w.collider); Services.Vfx.Impact(surface, w.point, w.normal, dir, 0.5f, w.collider.transform); Services.Audio.PlayImpact(surface, w.point); Haptics.Play(HapticKind.MeleeHit, 0.45f); View.Jolt(new Vector3(-0.4f, 0.4f, 0.6f)); }
        }

        bool Knife => Def && Def.weaponClass == WeaponClass.Melee;
        /// <summary>Blade or butt has met something: it stops there for three or four pictures, and the hand feels the shock.</summary>
        void Stuck(float hard) { Gun.Halt(0.06f * hard); Gun.Push(new Vector3(0.004f, 0.006f, -0.02f) * hard, new Vector3(-2.5f, 1.5f, 3f) * hard); }

        /// <summary>The nearest living enemy, or thing that breaks, within a blade's reach along a line.</summary>
        IDamageable Stab(Vector3 eye, Vector3 dir, out RaycastHit hit, out HitZone zone)
        {
            hit = default; zone = HitZone.Chest; IDamageable target = null; var near = 99f; var n = Physics.SphereCastNonAlloc(eye - dir * 0.2f, 0.32f, dir, Hits, MeleeReach + 0.2f, Layers.BulletMask, QueryTriggerInteraction.Ignore);
            for (var k = 0; k < n; k++)
            {
                var h = Hits[k]; var box = h.collider.GetComponent<Hitbox>(); var t = box ? box.Owner : h.collider.GetComponentInParent<IDamageable>(); if (t is not { IsAlive: true } || t is Actor a && (a == _p || !_p.IsHostileTo(a)) || h.distance >= near || !box && Surface.Of(h.collider) == SurfaceType.Glass) continue;
                near = h.distance; target = t; hit = h; if (box) zone = box.Zone;
            }
            return target;
        }

        // ---------------------------------------------------------------- grenades and gestures

        void StartThrow(bool lethal)
        {
            if (State is Hand.Cook or Hand.Throw or Hand.Gesture or Hand.Melee) return;
            FinishSwap(); Interrupt(); _queued = _latchAim = false; _lethalInHand = lethal; _cooked = 0f; var def = lethal ? WeaponCatalog.Get(Lethal) : WeaponCatalog.Get(Tactical);
            _held = 0f; Act(BodyAct.Throw, PinTime + ThrowTime); Set(Hand.Cook, PinTime); if (Gun.ShowThrow(def)) { Gun.PlayThrow(VmAction.ThrowStart, PinTime); if (Def) Cue(Def, "holster", 0.5f); } else { Gun.Lower(0.8f, 0.14f); PullPin(); }
        }

        /// <summary>A finger of the hand on the gun holds the ring, the other hand jerks the grenade away: both feel it.</summary>
        void PullPin() { Services.Audio.Play2D(Cues.GrenadePin); Haptics.Play(HapticKind.PinPull, 0.8f); Gun.Push(new Vector3(-0.006f, 0.002f, 0f), new Vector3(0f, -2f, 2.5f)); }

        void ReleaseThrow()
        {
            _released = true; Haptics.Play(HapticKind.Throw, 0.6f); View.Jolt(new Vector3(0.45f, 0.2f, -0.6f)); Gun.Push(new Vector3(0.008f, -0.006f, -0.012f), new Vector3(1.5f, 2f, -2.5f)); Gun.ReleaseGrenade(); var dir = Quaternion.AngleAxis(-7f, View.transform.right) * View.Forward; var from = View.EyePosition + View.Forward * 0.65f - View.transform.right * 0.12f - View.transform.up * 0.1f;   // the left hand throws
            var velocity = dir * ThrowableService.ThrowSpeed + _p.Velocity * 0.5f;
            if (_lethalInHand) { LethalCount--; Throwables.Current?.Throw(_p, Lethal, from, velocity, Lethal == LethalType.Frag ? FragFuse - _cooked : -1f); } else { TacticalCount--; Throwables.Current?.Throw(_p, Tactical, from, velocity); }
        }

        void BlowUpInHand()
        {
            LethalCount--; Gun.HideThrow(); Gun.Lower(0f, 0.2f); Set(Hand.Draw, 0.2f); var at = View.EyePosition + View.Forward * 0.4f - Vector3.up * 0.3f; ThrowableService.InHand(_p, LethalType.Frag, at);
            // Blasts hurt their owner at half strength, which would make this a cheap mistake. It is not.
            _p.ApplyDamage(new DamageInfo { Amount = _p.MaxHealth * 4f, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = at, Direction = -View.Forward, Normal = View.Forward, Attacker = _p, Weapon = WeaponCatalog.Get(LethalType.Frag), Force = 200f });
        }

        public void Gesture(float seconds, Drink bottle = null) { FinishSwap(); Interrupt(); Gun.HideThrow(); Set(Hand.Gesture, seconds); Gun.Lower(1f, GunView.Away); if (bottle) Gun.ShowDrink(bottle, WeaponCatalog.Get(LethalType.Frag)); _queued = _latchAim = false; }

        /// <summary>Dying drops whatever was in the hand, cooked or not.</summary>
        public void OnDeath()
        {
            if (State == Hand.Cook && _lethalInHand && Lethal == LethalType.Frag && Progress >= 1f) Throwables.Current?.Throw(_p, Lethal, View.EyePosition, Vector3.up, FragFuse - _cooked);
            State = Hand.Ready; _ads = 0f; _overlay = _aimHeld = _latchAim = _queued = false; _carrying = HandWanted = false; Gun.ShowCarry(null, null); Gun.HideThrow(); Gun.SetHidden(true); Gun.SetScoped(false);
        }

        public void Idle(float dt) { _aimHeld = _fireHeld = _queued = _latchAim = false; _now += dt; _ads = Mathf.Max(0f, _ads - dt * 6f); if (_ads <= 0f) _overlay = false; Gun.SetScoped(_overlay); }
    }
}
