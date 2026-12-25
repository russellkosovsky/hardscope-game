using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Killstreaks: earned at 3, 5, 7 and 25 kills without dying, kept until used. The player calls them in with the streak keys; bots use theirs when it makes sense.</summary>
    public class Streaks : MonoBehaviour
    {
        const float ReconSeconds = 30f, SweepEvery = 3f, NukeSeconds = 10f; const int Shells = 7;
        static readonly (string id, string title, int needed)[] Kinds = { ("recon", "RECON", 3), ("mortar", "MORTAR STRIKE", 5), ("gunship", "GUNSHIP", 7), ("nuke", "TAC NUKE", 25) };
        sealed class Bank { public readonly bool[] Ready = new bool[4]; public float ThinkAt; }
        struct Sweep { public Actor Owner; public float Until, Next; }

        MultiplayerMatch _m; readonly Dictionary<Actor, Bank> _banks = new(); readonly List<Sweep> _sweeps = new(); readonly List<GunshipActor> _ships = new(); int _allowed; Actor _nuker; IAudioLoop _siren; bool _running = true;
        static WeaponDef _mortar, _gun, _nuke;
        /// <summary>True for the weapons killstreaks kill with. Those kills count, but earn no marksmanship medals.</summary>
        public static bool Owns(WeaponDef w) => w && (w == _mortar || w == _gun || w == _nuke);
        /// <summary>Counting down or gone off. The match clock stands still: the nuke decides.</summary>
        public bool NukeComing => _running && _nuker;
        /// <summary>"mortar", "gunship" or "nuke", else null: these are in no catalog, but a death by one travels by its name.</summary>
        public static WeaponDef Find(string id) => id switch { "mortar" => _mortar, "gunship" => _gun, "nuke" => _nuke, _ => null };
        public static bool IsNuke(WeaponDef w) => w && w == _nuke;
        public readonly int[] Used = new int[4];

        public void Bind(MultiplayerMatch m)
        {
            _m = m; _allowed = m.Rules.StreaksAllowed; _mortar = Make("mortar", "Mortar Strike", WeaponClass.Launcher); _nuke = Make("nuke", "Tac Nuke", WeaponClass.Special);
            _gun = Make("gunship", "Gunship", WeaponClass.Lmg); _gun.rpm = 620; _gun.damageByRange = new[] { new DamagePoint(0, 34), new DamagePoint(120, 34) }; _gun.penetrationCm = 12; _gun.maxPierce = 0; _gun.tracerFx = "tracer/heavy"; _gun.loudness = 90;
            for (var i = 0; i < _allowed; i++) HudState.Streaks.Add(new HudState.StreakSlot { Id = Kinds[i].id, Title = Kinds[i].title, Needed = Kinds[i].needed });
        }
        static WeaponDef Make(string id, string title, WeaponClass c) { var w = ScriptableObject.CreateInstance<WeaponDef>(); w.name = w.id = id; w.displayName = title; w.weaponClass = c; w.audioId = id; w.hideFlags = HideFlags.DontSave; return w; }
        void OnDestroy() { _running = false; _siren?.Stop(0.1f); Destroy(_mortar); Destroy(_gun); Destroy(_nuke); }

        Bank Of(Actor a) { if (!_banks.TryGetValue(a, out var b)) _banks[a] = b = new Bank(); return b; }

        public void OnKill(in KillInfo k)
        {
            if (k.Victim.IsLocalPlayer) HudState.StreakKills = 0; var a = k.Killer; if (!a || a == k.Victim || !a.IsAlive || IsNuke(k.Final.Weapon)) return; // a blast counts for no streak, so it must not hand one out again either
            var n = _m.Medals.StreakOf(a); if (a.IsLocalPlayer) HudState.StreakKills = n;
            for (var i = 0; i < _allowed; i++) if (n == Kinds[i].needed) Grant(a, i);
        }
        public void Grant(Actor a, int i)
        {
            var b = Of(a); b.Ready[i] = true; b.ThinkAt = Time.time + Random.Range(1.2f, 3.5f); if (!a.IsLocalPlayer) { _m.Net?.StreakReady(a, i); return; }
            Ready(a, i, false);
        }
        /// <summary>The player on this Mac may use it now. quiet: it is only given back, nobody celebrates that twice.</summary>
        public void Ready(Actor a, int i, bool quiet)
        {
            if (i >= _allowed) return; Of(a).Ready[i] = true; Show(i, true); if (quiet) return; Services.Audio.Play2D(Cues.StreakReady); GameEvents.Announce(Kinds[i].title, $"Ready. Press {Bindings.Hint("streak" + (i + 1), (i + 3).ToString())}", AnnounceKind.Streak);
        }
        static void Show(int i, bool ready) { var s = HudState.Streaks[i]; s.Ready = ready; HudState.Streaks[i] = s; }
        public bool IsReady(Actor a, int i) => i >= 0 && i < _allowed && _banks.TryGetValue(a, out var b) && b.Ready[i];
        /// <summary>Host: they have left. What they had in the air goes home.</summary>
        public void Forget(Actor a) { _banks.Remove(a); foreach (var s in _ships) if (s && s.Master == a) s.Leave(); }

        void Update()
        {
            if (!_running || _m.Phase != MatchPhase.Playing) return; var now = Time.time; var me = Local.Actor;
            if (me && me.IsAlive && !UiState.MenuOpen) for (var i = 0; i < _allowed; i++) if (IsReady(me, i) && Bindings.Down(Actions[i])) Use(me, i, null);
            foreach (var b in BotWorld.Instance.Bots) if (b.IsAlive && _banks.TryGetValue(b, out var bank) && now > bank.ThinkAt) { bank.ThinkAt = now + 1.5f; for (var i = 0; i < _allowed; i++) if (bank.Ready[i] && BotUse(b, i)) break; }
            var recon = false;
            for (var i = _sweeps.Count - 1; i >= 0; i--)
            {
                var s = _sweeps[i]; if (now > s.Until) { _sweeps.RemoveAt(i); continue; } if (me && !me.IsHostileTo(s.Owner)) recon = true;
                if (now >= s.Next) { s.Next = now + SweepEvery; _sweeps[i] = s; BotWorld.Instance.Reveal(s.Owner); }
            }
            HudState.Recon = recon;
        }
        static readonly string[] Actions = { "streak1", "streak2", "streak3", "streak4" };

        bool BotUse(BotActor b, int i)
        {
            if (i != 1) return Use(b, i, null); var f = b.Senses.Focus; if (f == null || f.Blur > 4f || (f.Position - b.transform.position).sqrMagnitude < 225f) return false; return Use(b, i, f.Position);
        }
        /// <summary>Calls a streak in. For a mortar strike without a given target it lands where the owner is looking.</summary>
        public bool Use(Actor a, int i, Vector3? target)
        {
            if (i == 1 && target == null) { if (!Physics.Raycast(a.EyePosition, a.AimDirection, out var h, 200f, Layers.SightMask, QueryTriggerInteraction.Ignore)) { if (a.IsLocalPlayer) Services.Audio.Play2D(Cues.UiDeny); return false; } target = h.point; }
            if (i == 3 && _nuker) return false;
            Of(a).Ready[i] = false; if (a.IsLocalPlayer) Show(i, false); if (_m.Guest) { _m.Net.UseStreak(i, target ?? default); return true; }
            _m.Net?.StreakCalled(a, i, target ?? default); Called(a, i, target ?? default); return true;
        }
        /// <summary>It comes: said, shown and heard. What it does to anybody is for the host alone (see IDamageGate).</summary>
        public void Called(Actor a, int i, Vector3 target)
        {
            if (i >= _allowed || !_running) return; Used[i]++; var ours = !Local.Actor || !a.IsHostileTo(Local.Actor) || a == Local.Actor;
            GameEvents.Announce(ours ? Kinds[i].title : "ENEMY " + Kinds[i].title, a.DisplayName, ours ? AnnounceKind.Streak : AnnounceKind.Bad);
            switch (i)
            {
                case 0: _sweeps.Add(new Sweep { Owner = a, Until = Time.time + ReconSeconds }); Services.Audio.Play2D(Cues.StreakUav, ours ? 0.8f : 0.5f); break;
                case 1: StartCoroutine(Mortar(a, target)); break;
                case 2: if (_m.Guest) break; var s = ShowShip(a); s.Killed += k => _m.Score(k, 200, "GUNSHIP DOWN"); _m.Net?.Ship(s); break;   // a guest makes it when its first pose arrives
                case 3: if (!_nuker) StartCoroutine(Nuke(a)); break;
            }
        }
        public GunshipActor ShowShip(Actor owner) { var s = GunshipActor.Launch(owner, _gun, _ships.Count); _ships.Add(s); return s; }
        /// <summary>Guest: one shell of somebody's mortar, where the host lets it fall.</summary>
        public void Fall(Actor owner, Vector3 at) { if (_running) StartCoroutine(Shell(owner, at)); }

        IEnumerator Mortar(Actor owner, Vector3 at)
        {
            Services.Vfx.Play("mp/mortar_marker", at, Quaternion.identity); yield return new WaitForSeconds(1.6f); if (_m.Guest) yield break;
            for (var i = 0; i < Shells; i++) { var r = i == 0 ? Vector2.zero : Random.insideUnitCircle * 8.5f; var there = at + new Vector3(r.x, 0, r.y); _m.Net?.Shell(owner, there); StartCoroutine(Shell(owner, there)); yield return new WaitForSeconds(Random.Range(0.35f, 0.7f)); }
        }
        IEnumerator Shell(Actor owner, Vector3 at)
        {
            Services.Audio.PlayAt(Cues.StreakMortar, at + Vector3.up * 6f); yield return new WaitForSeconds(1.1f); if (!_running) yield break;
            var top = new Vector3(at.x, 70f, at.z); if (Physics.Raycast(top, Vector3.down, out var h, 120f, Layers.SightMask, QueryTriggerInteraction.Ignore)) at = h.point; // a roof stops it
            Ballistics.Explode(at + Vector3.up * 0.15f, 7f, 170f, owner, _mortar, 0, "explosion/mortar"); Services.Audio.PlayAt(Cues.ExplosionNear, at); Services.Vfx.Shake(at, 1f, 32f);
        }
        IEnumerator Nuke(Actor owner)
        {
            _nuker = owner; _siren = Services.Audio.PlayLoop(Cues.StreakNuke, Vector3.zero, null, 0.9f);
            for (var s = (int)NukeSeconds; s > 0; s--) { if (!_running) { _siren.Stop(); yield break; } GameEvents.Announce(s.ToString(), "TAC NUKE INCOMING", AnnounceKind.Bad); Services.Audio.Play2D(Cues.Countdown); GameEvents.RaiseMoment(WorldMoment.NukeCountdown, Vector3.zero, 1f - (s - 1) / NukeSeconds); yield return new WaitForSeconds(1f); }
            _siren.Stop(0.12f); if (!_running) yield break;
            // Light first. It goes off beyond the map, where the player is looking; the shock wave needs its time to get here, and brings sound, blow and dust with it. The ground trembles before.
            var eye = Local.View ? Local.View.transform : null; var here = eye ? eye.position : MapInfo.Current.playArea.center; var away = eye ? Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized : Vector3.forward; if (away == Vector3.zero) away = Vector3.forward; var flash = Time.time;
            Services.Vfx.Play("explosion/nuke", new Vector3(here.x, 0, here.z) + away * 900f, Quaternion.LookRotation(-away)); Services.Audio.Play2D(Cues.StreakNukeBlast); Local.Player?.Flash(1f, 0.95f);
            for (var i = 1; i <= 6; i++) { while (Time.time < flash + Bomb.Arrives * (0.4f + 0.1f * i)) { yield return null; if (!_running) yield break; } if (i < 6) Services.Vfx.Shake(here, 0.05f * i, 60f); }
            Services.Vfx.Play("explosion/nuke_wave", Local.View ? Local.View.transform.position : here, Quaternion.LookRotation(-away)); Services.Vfx.Shake(here, 3f, 400f);
            yield return new WaitForSeconds(0.1f); if (_m.Guest) yield break; foreach (var a in _m.Everyone) if (a.IsAlive && owner.IsHostileTo(a)) a.ApplyDamage(new DamageInfo { Amount = 1e5f, Type = DamageType.Explosion, Attacker = owner, Weapon = _nuke, Point = a.BodyCenter, Direction = -away, Force = 250f });
            yield return new WaitForSeconds(1.3f);
            _m.Win(owner);
        }
        /// <summary>The match is over: everything in the air goes home.</summary>
        public void Clear() { _running = false; HudState.Recon = false; _sweeps.Clear(); foreach (var s in _ships) if (s) s.Leave(); }
    }
}
