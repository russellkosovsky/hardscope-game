using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Fighting between two Macs in one process, without a socket: first this is the guest, and what it sends is kept; then it is the host and gets exactly that; then the guest again and hears the host's word.
    /// </summary>
    public class NetGates : Scenario
    {
        /// <summary>Keeps what is sent, and hands over what somebody else is said to have sent.</summary>
        sealed class Wire : INetBus
        {
            public NetRole Role { get; set; } public byte Me { get; set; } public double Clock => Time.timeAsDouble; public IReadOnlyList<LobbySeat> People { get; } = new List<LobbySeat>(); public bool Ready => true; public bool CatchingUp { get; set; }
            public event Action<byte> Arrived { add { } remove { } } public event Action<byte> Gone { add { } remove { } }
            public readonly List<(NetMsg kind, byte[] data)> Sent = new(); readonly Dictionary<NetMsg, NetHandler> _on = new(); readonly NetWriter _w = new(); NetMsg _kind;
            public void On(NetMsg kind, NetHandler h) { if (h == null) _on.Remove(kind); else _on[kind] = h; }
            public NetWriter Begin(NetMsg kind) { _kind = kind; return _w.Clear(); }
            public void Send(NetWriter w, Lane lane, byte except = 0) => Sent.Add((_kind, w.Buffer.AsSpan(0, w.Length).ToArray())); public void SendTo(byte seat, NetWriter w, Lane lane) => Send(w, lane);
            public void Hand(byte from, (NetMsg kind, byte[] data) m) { if (_on.TryGetValue(m.kind, out var h)) h(from, new NetReader().Set(m.data, 0, m.data.Length)); }
            /// <summary>What was sent of the fight, and forgets it.</summary>
            public List<(NetMsg kind, byte[] data)> Take() { var l = Sent.Where(m => m.kind is >= NetMsg.Shot and < NetMsg.Roster or NetMsg.Pane).ToList(); Sent.Clear(); return l; }
        }
        public override MatchConfig Config => new() { mode = GameMode.TeamDeathmatch, scene = "MP_Drydock", friendlyBots = 0, enemyBots = 0, scoreLimit = 0, timeLimit = 0, spectate = true };

        ScenarioRunner _t; readonly Wire _wire = new(); NetGame _g; StandInHero _me; NetActor _other; Vector3 _spot = new(0f, 60f, 0f); int _marks, _kills; DamageEvent _mark; KillInfo _kill;
        static string Kinds(IEnumerable<(NetMsg kind, byte[] data)> l) => string.Join(" ", l.Select(m => m.kind));

        /// <summary>Two people 12 m apart, high above the map: the hero of this Mac and somebody of another one.</summary>
        void Sit(NetRole role, byte mine, byte theirs, WeaponDef gun)
        {
            if (_g) UnityEngine.Object.DestroyImmediate(_g.gameObject); if (_me) UnityEngine.Object.DestroyImmediate(_me.gameObject); if (_other) { _other.Despawn(); UnityEngine.Object.DestroyImmediate(_other.gameObject); }
            _wire.Role = role; _wire.Me = mine; _g = NetGame.Fight(_wire); _me = new GameObject("Me") { layer = Layers.Actor }.AddComponent<StandInHero>(); _me.Team = Team.Alpha; _me.Gun = gun; _me.ResetHealth(100f); _me.transform.position = _spot;
            var box = new GameObject("Box") { layer = Layers.Hitbox }; box.transform.SetParent(_me.transform, false); box.transform.localPosition = Vector3.up; box.AddComponent<BoxCollider>().size = new Vector3(0.6f, 1.6f, 0.4f); box.AddComponent<Hitbox>().Owner = _me;
            _other = NetActor.Create("Other", Team.Bravo, true, 0, null); _other.Spawn(_spot + Vector3.forward * 12f, 180f, new Loadout { primary = gun.id }, 0f); _g.Add(_me, mine); _g.Add(_other, theirs); Physics.SyncTransforms(); _wire.Sent.Clear(); _marks = _kills = 0;
        }
        void Pull(WeaponDef gun, Vector3 at, ShotFlags flags = ShotFlags.QuickScope)
        {
            var id = Ballistics.NextShotId(); var way = (at - _me.EyePosition).normalized; for (var i = 0; i < Mathf.Max(1, gun.pellets); i++) Ballistics.Fire(new Shot { Shooter = _me, Weapon = gun, Origin = _me.EyePosition, VisualOrigin = _me.EyePosition, Direction = way, DamageMul = 1f, ShotId = id, Flags = flags | ShotFlags.FirstPerson });
            GameEvents.RaiseShot(new ShotEvent { Shooter = _me, Weapon = gun, Origin = _me.EyePosition, Direction = way, Flags = flags });
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return new WaitForSeconds(0.5f); void Mark(DamageEvent e) { _marks++; _mark = e; } void Kill(KillInfo k) { _kills++; _kill = k; } GameEvents.ActorDamaged += Mark; GameEvents.ActorKilled += Kill;
            var sniper = WeaponCatalog.Get("longbow"); var rifle = WeaponCatalog.Get("carbine"); var shotgun = WeaponCatalog.Instance.weapons.First(w => w && w.pellets > 1 && w.inMultiplayer);

            // ---- the guest fires
            Sit(NetRole.Guest, 2, 1, sniper); yield return null; Physics.SyncTransforms(); _wire.Take(); Pull(sniper, _other.EyePosition); var quick = _wire.Take(); t.Expect(Kinds(quick) == "Shot Claim", $"one shot, then one claim: {Kinds(quick)}"); t.Log($"a shot is {quick[0].data.Length + 1} bytes, a claim {quick[1].data.Length + 1}");
            t.Expect(_marks == 1 && _mark.Killed && _mark.Victim == _other, "the marker of the kill is there in the same frame"); t.Expect(_other.IsAlive && _other.Health == 100f && _kills == 0, "nobody is dead before the host says so");
            Pull(sniper, _other.EyePosition); t.Expect(_marks == 1, "no second kill marker on somebody as good as dead"); _wire.Take();
            var world = new DamageInfo { Amount = 1e5f, Type = DamageType.World, Direction = Vector3.down }; for (var i = 0; i < 5; i++) _me.ApplyDamage(world); var lost = _wire.Take(); t.Expect(Kinds(lost) == "Claim" && _me.Health == 100f, "below the map: one claim, however many frames");
            _me.ApplyDamage(new DamageInfo { Amount = 50f, Type = DamageType.Bullet, Attacker = _other, Weapon = rifle }); t.Expect(_wire.Take().Count == 0 && _me.Health == 100f, "a hit by somebody else is only an echo here");
            Sit(NetRole.Guest, 2, 1, shotgun); yield return null; Physics.SyncTransforms(); _wire.Take(); Pull(shotgun, _other.BodyCenter); var pellets = _wire.Take(); t.Expect(pellets[0].kind == NetMsg.Shot && pellets.Count(m => m.kind == NetMsg.Shot) == 1 && pellets.Count == shotgun.pellets + 1, $"all pellets in one message, a claim for each that hit: {Kinds(pellets)}");
            t.Log($"a shot with {shotgun.pellets} pellets is {pellets[0].data.Length + 1} bytes");

            // ---- the host gets it
            Sit(NetRole.Host, 1, 2, rifle); var foe = _me; Vector3 a = _me.transform.position, b = _other.transform.position; _me.transform.position = b; _other.Place(new NetActor.Pose { At = a, Aim = Vector3.forward, Eye = 1.62f, Grounded = true }); _other.Hold(sniper); Physics.SyncTransforms(); yield return null; _wire.Take();
            foreach (var m in quick) _wire.Hand(2, Fresh(m)); var word = _wire.Take(); t.Expect(Kinds(word) == "Shot Hurt Died", $"passed on, then told: {Kinds(word)}"); t.Expect(!foe.IsAlive && _kills == 1 && _kill.Killer == _other && (_kill.Final.Flags & ShotFlags.QuickScope) != 0 && _kill.Final.Weapon.id == "longbow", $"dead by the guest's quickscope ({_kill.Final.Flags}, {_g.Combat.Report()})");
            foreach (var m in quick) if (m.kind == NetMsg.Claim) _wire.Hand(2, Fresh(m)); t.Expect(_kills == 1 && _g.Combat.Count.By[(int)Verdict.Late] == 1 && _g.Combat.Count.Refused == 0, "the same again comes too late, and is no refusal"); _wire.Take();
            foe.ResetHealth(100f); _wire.Hand(2, Bent(quick[1], (ref NetHit h) => h.Amount = 5000f)); _wire.Hand(2, Bent(quick[1], (ref NetHit h) => h.Point += Vector3.right * 6f)); _wire.Hand(2, Bent(quick[1], (ref NetHit h) => h.Attacker = 1)); _wire.Hand(3, Fresh(quick[1])); _wire.Hand(2, Bent(quick[1], (ref NetHit h) => h.Weapon = 0)); var c = _g.Combat.Count;
            t.Expect(foe.Health == 100f && c.By[(int)Verdict.Amount] == 1 && c.By[(int)Verdict.Place] == 1 && c.By[(int)Verdict.Sender] == 2 && c.By[(int)Verdict.Weapon] == 1, $"nonsense is refused: {_g.Combat.Report()}");
            foreach (var bad in new[] { 0, 7, 20 }) _wire.Hand(2, (NetMsg.Claim, quick[1].data.Take(bad).ToArray())); t.Expect(foe.Health == 100f, "a cut message is dropped");

            // Both fire in the same moment: the host's bullet is first, the guest's still counts.
            _wire.Take(); _other.ApplyDamage(new DamageInfo { Amount = 200f, Type = DamageType.Bullet, Attacker = _me, Weapon = rifle, Point = _other.BodyCenter, Direction = Vector3.back }); t.Expect(!_other.IsAlive, "the host's hero kills the guest"); _wire.Hand(2, Fresh(quick[1])); t.Expect(!foe.IsAlive, "and the guest, dead for a moment, kills him too"); var both = _wire.Take(); t.Expect(Kinds(both) == "Hurt Died Hurt Died", Kinds(both));
            foe.ResetHealth(100f); yield return new WaitForSeconds(0.6f); _wire.Hand(2, Fresh(quick[1])); t.Expect(foe.IsAlive && c.By[(int)Verdict.Dead] == 1, "half a second later a dead man's shot is refused"); _wire.Take();

            // ---- the guest hears it
            Sit(NetRole.Guest, 2, 1, sniper); yield return null; Physics.SyncTransforms(); _wire.Take(); Pull(sniper, _other.EyePosition); _marks = _kills = 0; foreach (var m in word.Skip(1)) _wire.Hand(1, m);
            // This hit has another shot number than the one the host answers to: it must be shown. The next is the guest's own.
            t.Expect(!_other.IsAlive && _kills == 1 && _kill.Killer == _me && _kill.Victim == _other && _kill.Time == Time.time, "the other one falls when the host says so"); t.Expect((_kill.Final.Flags & (ShotFlags.QuickScope | ShotFlags.FirstPerson)) == (ShotFlags.QuickScope | ShotFlags.FirstPerson), $"what kind of shot it was is still known ({_kill.Final.Flags})");
            foreach (var m in word.Skip(1)) _wire.Hand(1, m); t.Expect(_kills == 1, "nobody dies twice"); _other.Spawn(_spot + Vector3.forward * 12f, 180f, new Loadout(), 0f); Physics.SyncTransforms(); yield return null; _wire.Take(); _marks = 0; Pull(rifle, _other.BodyCenter); var one = _wire.Take(); var shown = _mark.Info.Amount;
            _wire.Hand(1, Hurt(one[1], shown, 100f - shown)); t.Expect(_marks == 1 && Mathf.Abs(_other.Health - (100f - shown)) < 0.1f && _g.Combat.Count.Words == 1, $"one hit, one marker, and the health is the host's ({_marks} markers, {_other.Health:0.0} left, {_g.Combat.Report()})");

            // ---- a grenade there and back
            _wire.Take(); Throwables.Current.Throw(_me, LethalType.Frag, _me.EyePosition + Vector3.forward * 0.5f, new Vector3(0f, 2f, 9f), 0.7f); var left = _wire.Take(); t.Expect(Kinds(left) == "Thrown", $"thrown: {Kinds(left)}"); t.Log($"a throw is {left[0].data.Length + 1} bytes"); yield return new WaitForSeconds(0.9f); var off = _wire.Take().Where(m => m.kind == NetMsg.WentOff).ToList(); t.Expect(off.Count == 1, "it says once that it has gone off");
            Sit(NetRole.Host, 1, 2, rifle); yield return null; _wire.Take(); var bangs = 0; var where = Vector3.zero; void Bang(ExplosionEvent e) { bangs++; where = e.Position; } GameEvents.Exploded += Bang; _wire.Hand(2, left[0]); yield return new WaitForSeconds(0.5f); t.Expect(bangs == 0, "the echo waits for the word"); _wire.Hand(2, off[0]); t.Expect(bangs == 1, "and goes off with it"); yield return new WaitForSeconds(0.8f); t.Expect(bangs == 1 && _g.Throws.Missed == 0, "once");
            _wire.Hand(2, Renumber(left[0])); yield return new WaitForSeconds(1.5f); t.Expect(bangs == 2, "without a word it goes off by itself, half a second late"); t.Expect(_me.Health == 100f, "and hurts nobody: that would be the thrower's claim"); GameEvents.Exploded -= Bang; t.Log($"the last blast was at {where}");

            // ---- glass
            var panes = Glass.Current; if (panes != null && panes.Count > 0)
            {
                _wire.Take(); var n = panes.Count / 2; _g.RaiseJoined(3); var none = _wire.Sent.Last(); _wire.Sent.Clear(); panes.Break(n, default, Vector3.forward, 2f, null, true); t.Expect(panes.Broken(n), "a pane is gone"); _g.RaiseJoined(3); var gone = _wire.Sent.Last(); var bits = 0; for (var i = 2; i < gone.data.Length; i++) for (var k = 0; k < 8; k++) bits += (gone.data[i] ^ none.data[i]) >> k & 1; t.Expect(gone.kind == NetMsg.Panes && bits == 1, $"somebody late is told of it ({panes.Count} panes, {gone.data.Length + 1} bytes)");
            }
            else t.Log("no glass here");
            yield return Windows();
            yield return Blade();

            GameEvents.ActorDamaged -= Mark; GameEvents.ActorKilled -= Kill; UnityEngine.Object.DestroyImmediate(_g.gameObject); t.Expect(Actor.Gate == null && Ballistics.Traced == null && Throwables.Link == null && Glass.Mine == null && Glass.Broke == null, "nothing is left hooked up");
        }

        /// <summary>A window shot out on one Mac: the other shows the holes, and lets it fall when it hears of it.</summary>
        IEnumerator Windows()
        {
            var rifle = WeaponCatalog.Get("carbine"); GlassPane pane = null; foreach (var p in GlassService.Panes) if (p.IsAlive && !p.Safety && p.Hits > 2f && !Physics.CheckBox(p.Centre + p.Normal * 1.6f, new Vector3(0.3f, 0.3f, 0.3f), Quaternion.identity, Layers.SightMask) && Physics.Raycast(p.Centre + p.Normal * 1.6f, -p.Normal, out var h, 2f, Layers.BulletMask) && h.collider.gameObject == p.gameObject) { pane = p; break; }
            if (!pane) { _t.Fail("no window to shoot at"); yield break; } var from = pane.Centre + pane.Normal * 1.6f; Shot Bullet(Actor by, bool echo) => new() { Shooter = by, Weapon = rifle, Origin = from, VisualOrigin = from, Direction = -pane.Normal, DamageMul = 1f, ShotId = Ballistics.NextShotId(), Echo = echo };
            Sit(NetRole.Guest, 2, 1, rifle); yield return null; _wire.Take(); for (var i = 0; i < 12; i++) { Ballistics.Fire(Bullet(_other, true)); yield return null; } _t.Expect(pane.IsAlive && !pane.Going && pane.Now == GlassPane.State.Cracked && _wire.Take().Count == 0, $"twelve bullets of somebody else crack it and do not break it ({pane.Now})");
            var strike = Glass.Current.Strike(pane.GetComponent<Collider>(), pane.Centre, -pane.Normal * 20f, 1f, _other); _t.Expect(strike && !pane.Going, "their grenade goes on through it, and it waits for the word too");
            var n = 0; while (!pane.Going && n < 12) { Ballistics.Fire(Bullet(_me, false)); n++; } var said = _wire.Sent.Where(m => m.kind == NetMsg.Pane).ToList(); _t.Expect(pane.Going && said.Count == 1, $"my own {n} bullets break it, and that is said once ({said.Count})"); _t.Log($"a pane is {said[0].data.Length + 1} bytes"); yield return new WaitForSeconds(0.3f); _t.Expect(!pane.IsAlive, "it is gone");
            _wire.Hand(1, said[0]); yield return new WaitForSeconds(0.2f); _t.Expect(_g.Panes.Heard == 1 && !pane.IsAlive, "the word about a pane that is gone does nothing");
            // Another one, by number, as the host hears it.
            GlassPane other = null; foreach (var p in GlassService.Panes) if (p.IsAlive && p != pane && !p.Going) { other = p; break; } var number = Glass.Current.Nearest(other.Centre); Sit(NetRole.Host, 1, 2, rifle); yield return null; _wire.Sent.Clear(); var w = new NetWriter(); w.UShort(number).UShort(Glass.Current.Count).UShort(2).Place(other.Centre).Direction(-other.Normal).Range(3f, -16f, 16f);
            _wire.Hand(2, (NetMsg.Pane, w.Buffer.AsSpan(0, w.Length).ToArray())); yield return new WaitForSeconds(0.9f); _t.Expect(!other.IsAlive && _wire.Sent.Count(m => m.kind == NetMsg.Pane) == 1 && _g.Panes.Told == 0, "a guest's window falls on the host too, and is passed on once");
        }

        /// <summary>A knife, and a grenade that sticks.</summary>
        IEnumerator Blade()
        {
            var knife = WeaponCatalog.Get("knife"); Sit(NetRole.Guest, 2, 1, knife); _other.Place(new NetActor.Pose { At = _spot + Vector3.forward * 1.4f, Aim = Vector3.back, Eye = 1.62f, Grounded = true }); Physics.SyncTransforms(); _wire.Take();
            _other.ApplyDamage(new DamageInfo { Amount = 135f, Type = DamageType.Melee, Zone = HitZone.Chest, Point = _other.BodyCenter, Direction = Vector3.forward, Attacker = _me, Weapon = knife, Distance = 1.1f, ShotId = Ballistics.NextShotId() }); var stab = _wire.Take(); _t.Expect(Kinds(stab) == "Claim" && _mark.Killed, "a stab is a claim, and seen at once");
            Throwables.Current.Throw(_me, LethalType.Sticky, _me.EyePosition + Vector3.forward * 0.4f, Vector3.forward * 12f); for (var i = 0; i < 30 && !_wire.Sent.Any(m => m.kind == NetMsg.Stuck); i++) yield return null; var flight = _wire.Take(); _t.Expect(Kinds(flight) == "Thrown Stuck", $"the grenade sticks: {Kinds(flight)}");
            Sit(NetRole.Host, 1, 2, knife); var here = _spot + Vector3.forward * 1.4f; _me.transform.position = here; _me.Aim = Vector3.back; _other.Place(new NetActor.Pose { At = _spot, Aim = Vector3.forward, Eye = 1.62f, Grounded = true }); Physics.SyncTransforms(); yield return null; _wire.Take(); _wire.Hand(2, Fresh(stab[0])); _t.Expect(!_me.IsAlive && _kill.Final.Type == DamageType.Melee && _me.Hurts == 1, "the host's hero feels it and falls"); _me.ResetHealth(100f);
            var before = new HashSet<Transform>(Throwables.Live); foreach (var m in flight) _wire.Hand(2, m); var stuck = Throwables.Live.FirstOrDefault(x => !before.Contains(x)); yield return null; _me.transform.position += Vector3.right * 3f; Physics.SyncTransforms(); yield return null; yield return null;
            _t.Expect(stuck && Vector3.Distance(stuck.position, _me.BodyCenter) < 1f, $"it hangs on him and goes where he goes ({(stuck ? Vector3.Distance(stuck.position, _me.BodyCenter) : -1f):0.00} m from his middle)");
        }

        delegate void Bend(ref NetHit h);
        /// <summary>The same claim, made just now. The others of the two stood where these stand.</summary>
        (NetMsg, byte[]) Fresh((NetMsg kind, byte[] data) m) => m.kind == NetMsg.Claim ? Bent(m, (ref NetHit _) => { }) : m;
        (NetMsg, byte[]) Bent((NetMsg kind, byte[] data) m, Bend bend) { NetHit.Read(new NetReader().Set(m.data, 0, m.data.Length), out var h); bend(ref h); var w = new NetWriter(); h.Write(w); w.Double(_wire.Clock); return (NetMsg.Claim, w.Buffer.AsSpan(0, w.Length).ToArray()); }
        static (NetMsg, byte[]) Hurt((NetMsg kind, byte[] data) claim, float amount, float left) { NetHit.Read(new NetReader().Set(claim.data, 0, claim.data.Length), out var h); h.Amount = amount; var w = new NetWriter(); h.Write(w); w.Float(left).Bool(false); return (NetMsg.Hurt, w.Buffer.AsSpan(0, w.Length).ToArray()); }
        static (NetMsg, byte[]) Renumber((NetMsg kind, byte[] data) m) { var d = (byte[])m.data.Clone(); d[0] ^= 0x55; return (m.kind, d); }
    }
}
