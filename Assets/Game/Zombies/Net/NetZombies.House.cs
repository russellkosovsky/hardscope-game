using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The house and the night between the Macs. A guest says "I use thing 17"; the host does it with that friend's body, purse and hands, and tells everybody what has come of it. Things say themselves what they look like (ZmUsable.Heard), and tell it again to somebody who comes in late (ZmUsable.Retell).
    /// </summary>
    public sealed partial class NetZombies
    {
        enum Say : byte { Thing, Board, Opened, Dropped, Collected, Round, Calm, Left, Purse, Life, Over, Tell, Denied, PowerIsOn, Running }
        enum Ask : byte { Use, Lift, Fell, Kit }
        const float Arm = 4.5f;
        byte _to; readonly Dictionary<int, ZmPowerUpToken> _tokens = new(); int _token; string _held = ""; float _kitAt; bool _telling;

        void BeginHouse()
        {
            if (Host) { _bus.On(NetMsg.HouseAsks, OnAsked); _g.Strength = Strong; } else { _bus.On(NetMsg.HouseSays, OnSaid); _bus.On(NetMsg.Hands, OnHands); }
        }
        /// <summary>What tonics and the Forge add to a hit and to the pace: a claim may be so much larger.</summary>
        (float hit, float pace) Strong(Actor a, WeaponDef gun) { var p = _mode.Of(a); if (p == null) return (1f, 1f); var forged = !p.Forged.Contains(gun.id) ? 1f : gun.forgeDamageMul * (p.StepOf(gun.id) > 1 ? 2f : 1f); return (forged * (p.Perks.Has(ZmPerks.HairTrigger) ? 2f : 1f) * (p.Perks.Has(ZmPerks.DeadEye) ? 1.6f : 1f), p.Perks.Has(ZmPerks.HairTrigger) ? 1.33f : 1f); }

        // ---------------------------------------------------------------- host: says
        NetWriter Words(Say what) => _bus.Begin(NetMsg.HouseSays).Byte((int)what);
        /// <summary>To everybody, or only to whoever has just come in.</summary>
        void Out(NetWriter w) { if (_to != 0) _bus.SendTo(_to, w, Lane.Sure); else _bus.Send(w, Lane.Sure); }
        /// <summary>Whoever loads late hears all of it, before anything new.</summary>
        void GreetHouse(byte seat)
        {
            _to = seat; try
            {
                Round(_mode.Round, _mode.HoundRound, true); if (_mode.PowerOn) Out(Words(Say.PowerIsOn)); foreach (var b in _mode.Barriers) b.Retell(this); foreach (var t in _mode.Things) if (t && t is not ZmBarrier) t.Retell(this);
                foreach (var (n, t) in _tokens) if (t && t.gameObject.activeSelf) Out(Words(Say.Dropped).Byte(n).Byte((int)t.Kind).Vector(t.transform.position));
                for (var i = 0; i < ZmPowerUps.Ids.Length; i++) if (_mode.PowerUps.Left((ZmPowerUp)i) is > 0.5f and var left) Out(Words(Say.Running).Byte(i).Float(left)); foreach (var p in _mode.People) { Life(p); Purse(p, 0, ""); }
            }
            finally { _to = 0; }
        }
        public void Board(ZmBarrier window, int board, bool nailed, float delay = 0f) { if (Host) Out(Words(Say.Board).Byte(_mode.NumberOf(window)).Byte(board).Bool(nailed).Float(delay)); }
        public void Opened(ZmGate gate, Vector3 from) { if (Host) Out(Words(Say.Opened).Byte(_mode.NumberOf(gate)).Vector(from)); }
        public void Thing(ZmUsable thing, ZmStep step, ZmPerson who, string detail = null, int number = 0) { if (Host && _mode.NumberOf(thing) is >= 0 and var n) Out(Words(Say.Thing).Byte(n).Byte((int)step).Byte(who?.Id ?? 0).Text(detail).UShort(number)); }
        public void Dropped(ZmPowerUpToken t) { if (!Host) return; foreach (var (n, o) in _tokens) if (o == t) { _tokens.Remove(n); break; } /* it lay somewhere before and nobody came */ _token = (_token + 1) & 255; _tokens[_token] = t; Out(Words(Say.Dropped).Byte(_token).Byte((int)t.Kind).Vector(t.transform.position)); }
        public void Collected(ZmPowerUpToken t, ZmPerson by) { if (!Host) return; foreach (var (n, o) in _tokens) if (o == t) { Out(Words(Say.Collected).Byte(n).Byte((int)t.Kind).Vector(t.transform.position).Byte(by?.Id ?? 0)); _tokens.Remove(n); return; } }
        public void Round(int round, bool hounds) => Round(round, hounds, false);
        void Round(int round, bool hounds, bool late) { if (Host) Out(Words(Say.Round).Byte(Mathf.Clamp(round, 0, 255)).Bool(hounds).Bool(late)); }
        public void Calm() { if (Host) Out(Words(Say.Calm)); }
        int _left = -1; public void Left(int zombies) { if (!Host || zombies == _left) return; _left = zombies; Out(Words(Say.Left).UShort(zombies)); }
        public void Purse(ZmPerson who, int by, string reason) { if (Host) Out(Words(Say.Purse).Byte(who.Id).Int(who.Points).Int(who.Score).Int(by).Text(reason)); }
        public void Life(ZmPerson who)
        {
            if (!Host) return; var bits = 0; for (var i = 0; i < ZmPerks.All.Length; i++) if (who.Perks.Has(ZmPerks.All[i].Id)) bits |= 1 << i;
            var w = Words(Say.Life).Byte(who.Id).Byte((who.Down ? 1 : 0) | (who.Out ? 2 : 0) | (who.Wind ? 4 : 0)).Byte(who.Lifter?.Id ?? 0).Float(who.Down ? Mathf.Max(0f, who.OutAt - Time.time) : 0f).Byte(who.Perks.Count); foreach (var o in who.Perks.Owned) w.Byte(System.Array.FindIndex(ZmPerks.All, p => p.Id == o)); w.Byte(who.Perks.SecondWindsSold); Out(w);
        }
        public void Over(int round) { if (Host) Out(Words(Say.Over).Byte(Mathf.Clamp(round, 0, 255))); }
        public void Tell(ZmPerson who, string title, string line, AnnounceKind kind) { if (Host) _bus.SendTo((byte)who.Id, Words(Say.Tell).Text(title).Text(line).Byte((int)kind), Lane.Sure); }
        public void Denied(ZmPerson who) { if (Host) _bus.SendTo((byte)who.Id, Words(Say.Denied), Lane.Sure); }

        /// <summary>The house and everybody in it as this Mac has them, a line each: the same on every Mac when nothing is on its way.</summary>
        public List<string> Picture()
        {
            var l = new List<string> { $"round {_mode.Round}{(_mode.HoundRound ? " hounds" : "")} power {_mode.PowerOn} left {HudState.ZombiesLeft}" }; for (var i = 0; i < _mode.Things.Count; i++) if (_mode.Things[i] && _mode.Things[i].Stands is { } s) l.Add($"thing {i} {_mode.Things[i].name} {s}");
            var all = new List<ZmPerson>(_mode.People); all.Sort((a, b) => a.Id - b.Id); foreach (var p in all) l.Add($"person {p.Id} points {p.Points} score {p.Score} tonics {string.Join("+", p.Perks.Owned)}{(p.Down ? " down" : "")}{(p.Out ? " out" : "")}"); foreach (var z in _mode.Undead.Alive) l.Add($"undead {z.NetId} {z.Kind}"); l.Sort(1, l.Count - 1, System.StringComparer.Ordinal); return l;
        }

        // ---------------------------------------------------------------- host: is asked
        void OnAsked(byte from, NetReader r)
        {
            var what = (Ask)r.Byte(); var who = _mode.Of(_g.Find(from)); if (who == null || who.Player is not FarHands hands) return;
            if (what == Ask.Kit) { hands.Read(r); return; }
            if (what == Ask.Use) { var t = _mode.Thing(r.Byte()); if (r.Bad || !t || !who.Up || !Near(t, who.Actor)) return; t.Interact(who.Actor); }
            else if (what == Ask.Lift) { var friend = _mode.Of(_g.Find(r.Byte())); var on = r.Bool(); if (!r.Bad && friend != null) _mode.Lift(friend, who, on); }
            else if (what == Ask.Fell) { r.Byte(); if (!r.Bad) _mode.Fell(who); }
        }
        /// <summary>The friend is seen a little late here: an arm more than the use key reaches.</summary>
        static bool Near(ZmUsable t, Actor a) => t.TryGetComponent<Collider>(out var c) ? (c.bounds.ClosestPoint(a.BodyCenter) - a.BodyCenter).sqrMagnitude < 9f : (t.transform.position - a.transform.position).sqrMagnitude < Arm * Arm;

        // ---------------------------------------------------------------- guest: asks
        NetWriter Please(Ask what) => _bus.Begin(NetMsg.HouseAsks).Byte((int)what);
        public void Use(ZmUsable thing) { if (Host || _mode.NumberOf(thing) is not (>= 0 and var n)) return; TellKit(true); _bus.Send(Please(Ask.Use).Byte(n), Lane.Sure); }
        public void Lift(ZmPerson friend, bool on) { if (!Host) _bus.Send(Please(Ask.Lift).Byte(friend.Id).Bool(on), Lane.Sure); }
        public void Fell(int by) { if (!Host) _bus.Send(Please(Ask.Fell).Byte(by), Lane.Sure); }
        /// <summary>What this player holds and lacks: the host asks these hands before it sells them anything.</summary>
        void TellKit(bool now)
        {
            var hands = _mode.Player; if (hands == null) return; var gun = hands.CurrentWeapon; var held = (gun ? gun.id : "") + hands.CurrentUpgraded + (gun ? gun.temper : Temper.None); if (!now && held == _held && Time.time < _kitAt) return; _held = held; _kitAt = Time.time + 0.5f; FarHands.Write(Please(Ask.Kit), hands, out var w); _bus.Send(w, Lane.Sure);
        }

        // ---------------------------------------------------------------- guest: hears
        void OnSaid(byte from, NetReader r)
        {
            var what = (Say)r.Byte(); switch (what)
            {
                case Say.Thing: { var t = _mode.Thing(r.Byte()); var step = (ZmStep)r.Byte(); var who = _mode.Of(_g.Find(r.Byte())); var detail = r.Text(); var n = r.UShort(); if (!r.Bad && t) t.Heard(step, who, detail, n); break; }
                case Say.Board: { var t = _mode.Thing(r.Byte()) as ZmBarrier; var i = r.Byte(); var nailed = r.Bool(); var delay = r.Float(); if (!r.Bad && t) t.HearBoard(i, nailed, delay); break; }
                case Say.Opened: { var t = _mode.Thing(r.Byte()) as ZmGate; var at = r.Vector(); if (!r.Bad && t) t.Open(at); break; }
                case Say.Dropped: { var n = r.Byte(); var kind = r.Byte(); var at = r.Vector(); if (!r.Bad && kind < ZmPowerUps.Ids.Length) _tokens[n] = _mode.PowerUps.HearDrop((ZmPowerUp)kind, at); break; }
                case Say.Collected: { var n = r.Byte(); var kind = r.Byte(); var at = r.Vector(); if (r.Bad || kind >= ZmPowerUps.Ids.Length) return; _tokens.TryGetValue(n, out var t); _tokens.Remove(n); _mode.PowerUps.HearCollected(t, (ZmPowerUp)kind, at); break; }
                case Say.Running: { var kind = r.Byte(); var left = r.Float(); if (!r.Bad && kind < ZmPowerUps.Ids.Length) _mode.PowerUps.HearRunning((ZmPowerUp)kind, left); break; }
                case Say.Round: { var round = r.Byte(); var hounds = r.Bool(); var late = r.Bool(); if (!r.Bad) _mode.HearRound(round, hounds, late); break; }
                case Say.Calm: _mode.HearCalm(); break;
                case Say.Left: { var n = r.UShort(); if (!r.Bad) HudState.ZombiesLeft = n; break; }
                case Say.Purse: { var who = _mode.Of(_g.Find(r.Byte())); var points = r.Int(); var score = r.Int(); var by = r.Int(); var why = r.Text(); if (!r.Bad && who != null) _mode.HearPurse(who, points, score, by, why); break; }
                case Say.Life:
                {
                    var who = _mode.Of(_g.Find(r.Byte())); var state = r.Byte(); var lifter = _mode.Of(_g.Find(r.Byte())); var left = r.Float(); int n = r.Byte(); _owned.Clear(); for (var i = 0; i < n && !r.Bad; i++) if (r.Byte() is var k && k < ZmPerks.All.Length) _owned.Add(ZmPerks.All[k].Id); var sold = r.Byte(); if (r.Bad || who == null) return;
                    _mode.Told(who, (state & 1) != 0, (state & 4) != 0, (state & 2) != 0, left, lifter); who.Perks.Hear(_owned, sold); break;
                }
                case Say.Over: { var round = r.Byte(); if (!r.Bad) _mode.ToldOver(round); break; }
                case Say.Tell: { var title = r.Text(); var line = r.Text(); var kind = r.Byte(); if (!r.Bad) GameEvents.Announce(title, line, (AnnounceKind)kind); break; }
                case Say.Denied: Services.Audio.Play2D(Cues.UiDeny); break;
                case Say.PowerIsOn: _mode.TurnPowerOn(); break;
            }
        }
        readonly List<string> _owned = new();
        void OnHands(byte from, NetReader r) => FarHands.Do(r, _mode);
        internal void ToHands(Actor of, System.Action<NetWriter> fill) { var w = _bus.Begin(NetMsg.Hands); fill(w); _bus.SendTo((byte)of.NetId, w, Lane.Sure); }
    }
}
