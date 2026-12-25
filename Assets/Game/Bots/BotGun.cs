using UnityEngine;

namespace Hardscope
{
    /// <summary>A bot's weapons, with the same timings, spread, recoil and shot rules the player has. Reserve ammunition is unlimited, magazines are not.</summary>
    public class BotGun
    {
        const float QuickScopeWindow = 0.4f, MeleeRange = 2.1f, MeleeDamage = 135f;
        sealed class Slot { public WeaponDef Def; public int Mag; }

        readonly BotActor _b; readonly Slot[] _slots = { new(), new() }; int _cur;
        float _ready, _next, _reloadEnd, _reloadFill, _adsStart, _lastShot, _bloom, _meleeAt = -1f, _meleeNext; bool _wasAds, _filled; int _pattern, _tracer; Transform _port;
        float _throwAt = -1f; Vector3 _throwTo; bool _throwLethal, _throwHigh;

        public WeaponDef Def => _slots[_cur].Def;
        public WeaponDef Other => _slots[1 - _cur].Def;
        public int Slots => _slots[1].Def ? 2 : 1; public int Current => _cur;
        public int Mag => _slots[_cur].Mag;
        public float MagFraction => Def ? (float)Mag / Def.magSize : 0f;
        /// <summary>0 = hip, 1 = down the sights.</summary>
        public float Ads { get; private set; }
        public bool WantAds;
        public bool Reloading { get; private set; }
        public float ReloadLeft => Reloading ? _reloadEnd - Time.time : 0f;
        public float LastShot => _lastShot;
        public bool Throwing => _throwAt > 0f;
        public bool BlocksSprint => WantAds || Reloading || Throwing || Time.time - _lastShot < 0.15f || _meleeAt > 0f;
        public int Lethals, Tacticals; public LethalType Lethal; public TacticalType Tactical;
        public int ShotsFired; public int ShotsHit;

        public BotGun(BotActor b) => _b = b;

        public void Equip(WeaponDef primary, WeaponDef secondary)
        {
            _slots[0].Def = primary; _slots[1].Def = secondary; foreach (var s in _slots) s.Mag = s.Def ? s.Def.magSize : 0;
            _cur = 0; Ads = 0; WantAds = _wasAds = Reloading = false; _next = _bloom = 0; _meleeAt = _throwAt = -1f; _lastShot = -9f; Show(0.2f);
        }
        void Show(float draw)
        {
            _ready = Time.time + draw; _pattern = 0; if (!_b.Body) return;
            _b.Body.SetWeapon(Def); var w = _b.Body.GetComponentInChildren<WorldWeapon>(); _port = w ? w.ejectPort : null;
        }
        public void Swap(int slot) { if (slot == _cur || !_slots[slot].Def) return; Reloading = false; Ads = 0; _cur = slot; Show(Def.drawTime); }

        public void Reload()
        {
            var d = Def; if (Reloading || !d || Mag >= d.magSize || Throwing) return;
            var t = (d.shellReload ? d.shellStartTime + d.shellLoopTime * (d.magSize - Mag) + d.shellEndTime : Mag == 0 ? d.reloadEmptyTime : d.reloadTime) * _b.ReloadScale;
            Reloading = true; _filled = false; _reloadEnd = Time.time + t; _reloadFill = Time.time + t * (d.shellReload ? 1f : d.reloadCommit); WantAds = false; _b.Body.PlayReload(t); GameEvents.RaiseAct(new ActEvent { Actor = _b, Act = BodyAct.Reload, Seconds = t }); Services.Audio.PlayAt($"weapon/{d.audioId}/{(Mag == 0 ? "reload_empty" : "reload")}", _b.EyePosition, 0.7f, 1f, _b.transform);
        }
        /// <summary>Drops a reload that would get the bot killed. Shotguns keep the shells already in.</summary>
        public void CancelReload()
        {
            if (!Reloading) return;
            if (Def.shellReload && !_filled) _slots[_cur].Mag = Mathf.Clamp(Mag + Mathf.FloorToInt((1f - ReloadLeft / Mathf.Max(0.1f, Def.shellLoopTime * (Def.magSize - Mag) + Def.shellStartTime + Def.shellEndTime)) * (Def.magSize - Mag)), Mag, Def.magSize);
            Reloading = false; _ready = Time.time + 0.15f;
        }

        public void Tick(float now, float dt)
        {
            var d = Def; if (!d) return;
            if (Reloading)
            {
                if (!_filled && now >= _reloadFill) { _filled = true; _slots[_cur].Mag = d.magSize; }
                if (now >= _reloadEnd) { Reloading = false; _ready = now; }
            }
            var up = WantAds && !Reloading && !Throwing && now >= _ready && !_b.Motor.Sprinting;
            if (up && !_wasAds) _adsStart = now;
            _wasAds = up; Ads = Mathf.MoveTowards(Ads, up ? 1f : 0f, dt / Mathf.Max(0.01f, (up ? d.adsInTime : d.adsOutTime) * _b.AdsScale));
            _bloom = Mathf.Max(0f, _bloom - d.spreadRecovery * dt); if (now - _lastShot > 0.35f) _pattern = 0;
            if (_meleeAt > 0f && now >= _meleeAt) { _meleeAt = -1f; Strike(); }
            if (_throwAt > 0f && now >= _throwAt) { _throwAt = -1f; Release(); }
        }

        /// <summary>Ready to send a bullet right now.</summary>
        public bool CanFire(float now) => Def && Mag > 0 && !Reloading && !Throwing && _meleeAt < 0f && now >= _ready && now >= _next && !_b.Motor.Sprinting && now - _b.Motor.LastSprint >= Def.sprintOutTime;
        /// <summary>Half-angle of the cone the next shot falls in.</summary>
        public float SpreadDegrees
        {
            get
            {
                var d = Def; var m = _b.Motor; var v = m.Velocity; v.y = 0;
                var hip = Mathf.Min(d.hipSpreadMax, d.hipSpread + _bloom + d.moveSpreadAdd * Mathf.Clamp01(v.magnitude / 5.3f) + (m.Grounded ? 0f : d.airSpreadAdd)) * (m.Stance == Stance.Stand ? 1f : d.crouchSpreadMul);
                return Ads >= d.accurateAt ? d.adsSpread : Mathf.Lerp(hip, d.adsSpread, Ads);
            }
        }

        public void Fire(float now)
        {
            var d = Def; var m = _b.Motor; var slot = _slots[_cur]; slot.Mag--; _b.EndProtection();
            var gap = d.fireMode is FireMode.Bolt or FireMode.Pump ? Mathf.Max(d.rechamberTime, d.ShotInterval) : d.fireMode == FireMode.Semi ? d.ShotInterval * Random.Range(1.05f, 1.5f) : d.ShotInterval;
            _next = now - _next < 0.05f ? _next + gap : now + gap; _lastShot = now;

            var flags = d.quiet ? ShotFlags.Suppressed : ShotFlags.None;
            if (Ads > 0.5f) flags |= ShotFlags.Ads;
            if (d.scopeOverlay && Ads >= d.scopeInAt) flags |= ShotFlags.Scoped;
            if (d.IsSniper && Ads >= d.accurateAt && now - _adsStart <= QuickScopeWindow) flags |= ShotFlags.QuickScope;
            if (d.IsSniper && Ads < 0.3f) flags |= ShotFlags.NoScope;
            if (!m.Grounded) flags |= ShotFlags.Airborne;
            if (m.Sliding) flags |= ShotFlags.Sliding;

            var eye = _b.EyePosition; var spread = SpreadDegrees; var muzzle = _b.Body.Muzzle; var from = muzzle ? muzzle.position : eye; var id = Ballistics.NextShotId(); var hits = 0;
            var line = Ballistics.Spread(_b.Aim.Direction, spread);
            for (var i = 0; i < Mathf.Max(1, d.pellets); i++)
                hits += Ballistics.Fire(new Shot { Shooter = _b, Weapon = d, Origin = eye, Direction = d.pellets > 1 ? Ballistics.Spread(line, d.pelletSpread) : line, VisualOrigin = from, Flags = flags, DamageMul = 1f, ShotId = id, ShowTracer = d.IsSniper || i == 0 && _tracer++ % 3 == 0 }).Hits;
            ShotsFired++; if (hits > 0) ShotsHit++;
            GameEvents.RaiseShot(new ShotEvent { Shooter = _b, Weapon = d, Origin = eye, Direction = line, Flags = flags });
            Services.Audio.PlayShot(d, from, false, d.quiet); if (muzzle) Services.Vfx.MuzzleFlash(muzzle, d, false); if (_port) Services.Vfx.Shell(_port, d, m.Velocity, false);
            _b.Body.PlayFire();

            _bloom += d.spreadPerShot;
            if (d.recoilPattern is { Length: > 0 }) { var n = d.recoilPattern.Length; var k = _pattern < n ? _pattern : n - 1 - (_pattern - n) % Mathf.Min(3, n); var r = d.recoilPattern[k] + new Vector2(Random.Range(-1f, 1f) * d.recoilNoise.x, Random.Range(-1f, 1f) * d.recoilNoise.y); _b.Aim.Kick(r * ((1f - _b.Skill.recoilControl) * (Ads > 0.5f ? 1f : d.hipRecoilMul))); }
            _pattern++;
        }

        // ---------------------------------------------------------------- knife and grenades
        public bool Melee(float now)
        {
            if (now < _meleeNext || _meleeAt > 0f || Throwing) return false;
            Reloading = false; _meleeAt = now + 0.14f; _meleeNext = now + 0.9f; _ready = now + 0.55f; var prey = InFront(MeleeRange + 0.4f); _b.Body.PlayMelee(prey); GameEvents.RaiseAct(new ActEvent { Actor = _b, Act = BodyAct.Melee, Seconds = 0.55f, At = prey }); Services.Audio.PlayAt(Cues.Melee, _b.EyePosition, 0.8f, 1f, _b.transform); return true;
        }
        /// <summary>The nearest enemy his arm would meet.</summary>
        Actor InFront(float reach)
        {
            var dir = _b.Aim.Direction; Actor hit = null;
            foreach (var a in Actor.All)
            {
                if (!a.IsAlive || !_b.IsHostileTo(a)) continue; var to = a.BodyCenter - _b.EyePosition; var dist = new Vector2(to.x, to.z).magnitude;
                if (dist < reach && Mathf.Abs(to.y) < 1.6f && Vector3.Angle(new Vector3(dir.x, 0, dir.z), new Vector3(to.x, 0, to.z)) < 45f && BotSenses.Clear(_b.EyePosition, a.BodyCenter)) { reach = dist; hit = a; }
            }
            return hit;
        }
        void Strike()
        {
            _b.EndProtection(); var hit = InFront(MeleeRange);
            if (!hit) return;
            var to = hit.BodyCenter - _b.EyePosition; var way = to.normalized; var best = new Vector2(to.x, to.z).magnitude; Services.Audio.PlayAt(Cues.MeleeHit, hit.BodyCenter); Services.Vfx.Stab(hit.BodyCenter + new Vector3(-way.x * 0.15f, 0.12f, -way.z * 0.15f), -way);
            hit.ApplyDamage(new DamageInfo { Amount = MeleeDamage, Type = DamageType.Melee, Zone = HitZone.Chest, Point = hit.BodyCenter, Direction = way, Normal = -way, Attacker = _b, Weapon = WeaponCatalog.Get("knife"), Distance = best, ShotId = Ballistics.NextShotId(), Force = 90f });
        }

        public bool CanThrow(bool lethal) => Throwables.Current != null && !Throwing && !Reloading && (lethal ? Lethals > 0 && Lethal != LethalType.None : Tacticals > 0 && Tactical != TacticalType.None);
        /// <summary>Winds up and lets go a moment later. False when it is out of reach or the arm is busy.</summary>
        public bool Throw(bool lethal, Vector3 target, bool high)
        {
            if (!CanThrow(lethal) || !Throwables.Current.Solve(_b.EyePosition, target, high, out _)) return false;
            _throwLethal = lethal; _throwTo = target; _throwHigh = high; _throwAt = Time.time + 0.5f; _ready = Time.time + 0.85f; WantAds = false; _b.Body.PlayThrow(); GameEvents.RaiseAct(new ActEvent { Actor = _b, Act = BodyAct.Throw, Seconds = 0.85f }); return true;
        }
        void Release()
        {
            if (Throwables.Current == null || !Throwables.Current.Solve(_b.EyePosition, _throwTo, _throwHigh, out var v)) return;
            _b.EndProtection(); var from = _b.EyePosition + v.normalized * 0.35f;
            if (_throwLethal) { Lethals--; Throwables.Current.Throw(_b, Lethal, from, v); } else { Tacticals--; Throwables.Current.Throw(_b, Tactical, from, v); }
        }
    }
}
