using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>
    /// A whole night (-hsMap, else Blackridge) with the real player, hands like a person's on a trackpad (NightHands) and sensible shopping. One line of numbers per round: how many, how tough, how long, how long nobody was there to shoot,
    /// what it earned and bought, bullets per kill and gun, hits taken. A blow that would have ended the night is counted and healed, so that every round gets measured.
    /// -hsRounds 25 (last round), -hsFrom 12 -hsKit "..." (goes on where another run stopped, see its last KIT line), -hsHands new | average | good, -hsSeed 1.
    /// -hsMortal 1: the first blow that would end the night ends it (how far do people get? Tools/zombies/nights.py plays many of these). -hsWay east | west: which half of the White House comes first, else the seed decides.
    /// -hsBlind 1: nothing is drawn and nothing sounds (nights.py adds -nographics), so a night takes a fraction of the time; the game itself counts sixtieths of a second as before (-hsFixed 60).
    /// -hsShop careless | normal | best (White House): no tonics, the first good gun off a wall, no Forge | one good gun, Ironhide, a second tonic from round 12, the Forge from round 14 | everything as early as it can be had, Ironhide first (-hsFirst hairtrigger: that one first), and the crate: four pulls, then the best gun off a wall; later, when rich, more of them for a gun that no wall sells.
    /// The careless do not know the house: they run into rooms with one door and fetch only the power-ups that lie at their feet.
    /// </summary>
    public class ZmNight : Scenario
    {
        /// <summary>Which night, and how it shops; null: as -hsSeed and -hsShop say. Written by ZmNights.</summary>
        public string Seed, Shops;
        public override MatchConfig Config { get { if (Same) ZombiesMode.TestSeed = int.Parse(Seed ?? ScenarioRunner.Arg("-hsSeed", "1")); return ZmKit.Real(); } }
        /// <summary>-hsSame 1, with -hsBlind 1 and -hsFixed 60: chance falls the same way every time, and a TRACK line says every second where everybody is. Two versions that play the same way write the same lines.</summary>
        static bool Same => ScenarioRunner.Arg("-hsSame", "0") == "1";
        sealed class Tally { public int Shots, Hits, Heads, Kills; }
        sealed class Wish { public string What; public int Cost; public ZmUsable Use; public Func<bool> Done; public string Hold; /// <summary>Only at the end of a round: nobody carries a gun to the Forge through a horde.</summary>
            public bool Late; }

        ScenarioRunner _t; ZombiesMode _m; PlayerActor _me; NightHands _hands; readonly SortedDictionary<string, Tally> _guns = new(); readonly HashSet<int> _shotSeen = new(), _shotKilled = new(); int _earned, _hits, _deaths, _downs, _kills; float _damage, _dealt, _lost; readonly List<string> _bought = new(); readonly Dictionary<ZmUsable, float> _later = new();
        ZmWallBuy[] _walls; ZmPerkMachine[] _perks; ZmForge _forge; ZmAmmoLocker _locker; ZmPowerSwitch _lever; bool _forging; string _main = "p9", _forged; float _forgedAt; bool _dead, _mortal, _blind; float _dark; NightNews _news; string[] _way; string _shop = "normal"; int _pulls;

        string Key(WeaponDef w) => w ? w.id + (_me.CurrentWeapon == w && _me.CurrentUpgraded ? w.temper == Temper.None ? "+" : "+" + w.temper : "") : "?";
        Tally Of(WeaponDef w) { var k = Key(w); if (!_guns.TryGetValue(k, out var g)) _guns[k] = g = new Tally(); return g; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; Random.InitState(int.Parse(Seed ?? ScenarioRunner.Arg("-hsSeed", "1"))); yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 20, "the night begins"); _m = ZombiesMode.Current; _me = _m ? _m.Hero as PlayerActor : null; if (!_me) { t.Fail("no real player"); yield break; }
            _hands = new NightHands(); var skill = ScenarioRunner.Arg("-hsHands", "average"); NightHands.Like(_hands, skill); _hands.Keep = skill switch { "new" => 3.4f, "good" => 5.5f, _ => _hands.Keep };
            // The player does not know where the power is: some look for it in the west first.
            _shop = Shops ?? ScenarioRunner.Arg("-hsShop", "normal"); (_hands.Greed, _hands.Wise) = _shop switch { "careless" => (12f, false), "best" => (34f, true), _ => (22f, true) }; if (ZmKit.Map == ZmKit.WhiteHouse)
            {
                var west = ScenarioRunner.Arg("-hsWay", Random.value < 0.4f ? "west" : "east") == "west"; string[] east = { "hall,east_room", "east_room,east_wing", "east_wing,bunker", "power" }, other = { "hall,dining", "dining,rose", "rose,west_wing" };
                _way = _shop switch
                {
                    "careless" => west ? other.Concat(east).ToArray() : east.Concat(other).ToArray(),
                    "best" => (ScenarioRunner.Arg("-hsFirst", "ironhide") == "hairtrigger" ? east.Append("hairtrigger") : east).Concat(other).Concat(new[] { "ironhide", "hairtrigger", "quickhands", "box", "gun", "west_wing,situation", "situation,tunnel", "levers", "forge", "secondwind", "deadeye", "fleetfoot", "wonder" }).ToArray(),
                    _ => (west ? other.Concat(east) : east.Concat(other)).Concat(new[] { "ironhide", "secondwind", "west_wing,situation", "situation,tunnel", "levers", "box", "forge late", "hairtrigger late" }).ToArray()
                };
            }
            if (ScenarioRunner.Arg("-hsTrace", "0") == "1") _hands.Trace = l => t.Log("TRACE " + l);
            _mortal = ScenarioRunner.Arg("-hsMortal", "0") == "1"; _news = new NightNews(t, _m, _me); if (_way != null) t.Log($"way ({_shop}): " + string.Join(" > ", _way));
            _me.Source = _hands; _walls = Object.FindObjectsByType<ZmWallBuy>(FindObjectsInactive.Exclude); _perks = Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude); _forge = Object.FindAnyObjectByType<ZmForge>(); _locker = Object.FindAnyObjectByType<ZmAmmoLocker>(); _lever = Object.FindAnyObjectByType<ZmPowerSwitch>(); _levers = Object.FindObjectsByType<ZmUsable>(FindObjectsInactive.Exclude).Where(u => u is not ZmPowerSwitch && u.name.IndexOf("lever", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            var real = _me.DamageFilter; _me.DamageFilter = (a, d) => { var take = real(a, d); if (take <= 0f) return 0f; _hits++; _damage += take; _lost += take / Mathf.Max(1f, _me.MaxHealth); _news.Blow(d, take); if (take < a.Health || _dead && _mortal) return take < a.Health ? take : 0f; if (!_dead) { _news.Died(_hands); _dead = true; _deaths++; _bought.Add("DEAD"); } return 0f; };
            GameEvents.ShotFired += Shot; GameEvents.ActorDamaged += Hurt; GameEvents.ActorKilled += Killed; GameEvents.ScoreAwarded += Money;
            var from = int.Parse(ScenarioRunner.Arg("-hsFrom", "1")); var last = int.Parse(ScenarioRunner.Arg("-hsRounds", "25")); if (Seed != null && _shop == "careless") last = Mathf.Min(last, 17); if (from > 1) { Restore(ScenarioRunner.Arg("-hsKit", "")); _m.SkipTo(from); }
            // -hsAt "44 -1.2 5": the night goes on from this place, a narrow room for example.
            if (ScenarioRunner.Arg("-hsAt", "") is { Length: > 0 } spot) { var (stand, yaw) = ZmShop.Place(spot + " 0"); yield return new WaitForSeconds(1f); if (NavMesh.SamplePosition(stand, out var floor, 2f, NavMesh.AllAreas)) { _me.Teleport(floor.position + Vector3.up * 0.05f, yaw); _hands.Forget(); } else t.Fail("no floor at " + spot); }
            t.Log("ROW\tround\tkind\tundead\thealth\tseconds\tnobody\tlongest\tnear5\tearned\tpoints\thits\tdamage\tdowns\tdead\tpeak\tboth\tguns\tbought");
            _blind = ScenarioRunner.Arg("-hsBlind", "0") == "1"; if (_blind) Services.Mute(); if (Same) { Random.InitState(int.Parse(Seed ?? ScenarioRunner.Arg("-hsSeed", "1"))); _m.StartCoroutine(Track()); } var shop = Shop(); var began = Time.time; var wall = Time.realtimeSinceStartup; var cpu = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds;
            for (var r = from; r <= last; r++)
            {
                yield return t.Until(() => _m.Round >= r, 30, $"round {r} began"); if (_m.Round < r) break; Reset(); var start = Time.time; var hounds = _m.HoundRound; var nobody = 0f; var gap = 0f; var longest = 0f; var peak = 0; var look = 0f; var seen = false; var ended = 0f; var pressed = 0f; var many = 0f; var low = 0f; var faint = 0f; var worst = 1f;
                while (_m.Round == r && _m.Phase == MatchPhase.Playing)
                {
                    if (_dead) { if (_mortal) break; Again(); } _news.Tick(); if (_blind && Time.time >= _dark) { _dark = Time.time + 1f; foreach (var cam in Camera.allCameras) cam.enabled = false; foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false; } if (Time.time >= look) { look = Time.time + 0.1f; seen = false; foreach (var z in _m.Undead.Alive) if (z.IsAlive && (z.BodyCenter - _me.EyePosition).sqrMagnitude < 1600f && NightHands.Sees(_me, z)) { seen = true; break; } }
                    if (seen) gap = 0f; else { nobody += Time.deltaTime; gap += Time.deltaTime; longest = Mathf.Max(longest, gap); } if (_hands.Near < 5f) pressed += Time.deltaTime; if (_hands.Crowd >= 5) many += Time.deltaTime; var fit = _me.Health / _me.MaxHealth; worst = Mathf.Min(worst, fit); if (fit < 0.5f) low += Time.deltaTime; if (fit < 0.25f) faint += Time.deltaTime;
                    peak = Mathf.Max(peak, _m.Undead.Alive.Count); if (_m.Undead.Alive.Count + _m.Undead.Pending > 0 || Time.time - start < 6f) ended = Time.time; shop.MoveNext();
                    if (Time.time - start > 300f && _m.Undead.Alive.Count + _m.Undead.Pending > 0)
                    {
                        // Slow hands are no fault of the round; somebody who does not get anywhere is.
                        var lost = _m.Undead.Alive.Where(z => z.StuckFor > 5f).ToArray(); t.Expect(lost.Length == 0, $"round {r}: nobody stuck after five minutes ({_m.Undead.Pending} to come, {_m.Undead.Alive.Count} alive)"); foreach (var z in lost) t.Log($"   {z.Kind} {z.State} {z.Gait} at {z.transform.position:0.0} stuck {z.StuckFor:0.0}");
                        _bought.Add("CUT after 300 s"); _m.Undead.ClearAll(); _m.Undead.Pending = 0;
                    }
                    yield return null;
                }
                var health = hounds ? _m.Numbers.HoundHealth(r) : _m.Numbers.Health(r); var guns = string.Join(" ", _guns.Where(g => g.Value.Shots > 0 || g.Value.Kills > 0).Select(g => $"{g.Key}:{g.Value.Shots}/{g.Value.Hits}/{g.Value.Heads}/{g.Value.Kills}"));
                t.Log($"ROW\t{r}\t{(hounds ? "hounds" : "horde")}\t{_kills}\t{health:0}\t{ended - start:0}\t{nobody:0}\t{longest:0}\t{pressed:0}\t{_earned}\t{_m.Points}\t{_hits}\t{_damage:0}\t{_downs}\t{_deaths}\t{peak}\t{many:0}\t{guns}\t{string.Join(", ", _bought)}"); _news.Hurts(r); t.Log($"FELT\t{r}\t{low:0}\t{faint:0}\t{worst * 100f:0}\t{_news.Prizes(out var lay)}\t{lay}\t{_lost:0.00}"); t.Log($"DEALT\t{r}\t{_dealt:0}\t{_dealt / Mathf.Max(1f, _hands.Spent[1]):0} a second with somebody in view"); t.Log("KIT " + Kit()); t.Log($"hands: running {_hands.Spent[0]:0} s, somebody in view {_hands.Spent[1]:0}, aiming {_hands.Spent[2]:0}, firing {_hands.Spent[3]:0}, reloading {_hands.Spent[4]:0}, no ammunition {_hands.Spent[5]:0}, on three sides at arm's length {_hands.Spent[6]:0.0}"); Array.Clear(_hands.Spent, 0, 7);
                if (_m.Phase != MatchPhase.Playing || _dead && _mortal) break;
            }
            t.Log($"cost: {System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds - cpu:0} s of processor and {Time.realtimeSinceStartup - wall:0} s by the clock for {Time.time - began:0} s of the game"); _news.Sum(); t.Log($"night of {(Time.time - began) / 60f:0.0} minutes; caught {_hands.Caught.Count}: {string.Join("; ", _hands.Caught)}"); foreach (var b in _hands.Blocked.OrderByDescending(b => b.Value.times)) t.Log($"BLOCKED\t{b.Value.times}\t{b.Key}\t{b.Value.at:0.0}"); GameEvents.ShotFired -= Shot; GameEvents.ActorDamaged -= Hurt; GameEvents.ActorKilled -= Killed; GameEvents.ScoreAwarded -= Money;
        }

        IEnumerator Track()
        {
            var from = Time.time; var n = 0;
            while (_m && _m.Phase == MatchPhase.Playing)
            {
                if (Time.time - from >= n) { n++; var line = $"TRACK\t{n}\t{_m.Round}\t{_m.Points}\t{_me.Health:0}\t{_me.transform.position:0.000}"; foreach (var z in _m.Undead.Alive) line += $"\t{z.State} {z.Health:0} {z.transform.position:0.00}"; _t.Log(line); }
                yield return null;
            }
        }

        /// <summary>The night would be over here. It goes on far from everybody, with full health and the same guns, so that the next rounds are measured too.</summary>
        void Again()
        {
            _dead = false; var best = _me.transform.position; var top = 0f; foreach (var w in _walls.Cast<ZmUsable>().Concat(_perks)) { if (StandAt(w) is not { } p) continue; var room = 40f; foreach (var z in _m.Undead.Alive) room = Mathf.Min(room, (z.transform.position - p).magnitude); if (room > top) { top = room; best = p; } }
            _me.Teleport(best, 0f); _me.Heal(1000f); _hands.Forget();
        }

        void Reset() { _guns.Clear(); _shotSeen.Clear(); _shotKilled.Clear(); _earned = _hits = _deaths = _downs = _kills = 0; _damage = _dealt = _lost = 0f; _bought.Clear(); }
        void Shot(ShotEvent s) { if (s.Shooter == _me && s.Weapon && s.Weapon.weaponClass != WeaponClass.Melee) Of(s.Weapon).Shots++; }
        void Hurt(DamageEvent e) { if (e.Info.Attacker == _me && e.Victim != _me) _dealt += e.Info.Amount; if (e.Info.Attacker != _me || !(e.Victim is ZombieActor) || !e.Info.Weapon || e.Info.Type != DamageType.Bullet || e.Info.ShotId != 0 && !_shotSeen.Add(e.Info.ShotId)) return; var g = Of(e.Info.Weapon); g.Hits++; if (e.Info.Zone == HitZone.Head) g.Heads++; }
        void Killed(KillInfo k) { if (!(k.Victim is ZombieActor)) return; _kills++; if (k.Final.Attacker != _me) return; if (k.Final.Weapon && k.Final.Type == DamageType.Bullet) Of(k.Final.Weapon).Kills++; else { var n = k.Final.Type == DamageType.Melee ? "knife" : k.Final.Type.ToString().ToLowerInvariant(); if (!_guns.TryGetValue(n, out var g)) _guns[n] = g = new Tally(); g.Kills++; } }
        void Money(ScoreEvent s) { if (s.Actor == _me && s.Points > 0 && s.Reason != "Refund") _earned += s.Points; }

        // ---- What a sensible player has, and wants next ----

        string Kit() { string Gun(PlayerWeapons.Slot s) => s == null ? "" : $"{s.Def.id}{(!s.Upgraded ? "" : s.Def.temper == Temper.None ? "+" : "+" + (int)s.Def.temper + "+")}:{s.Mag}:{s.Reserve}"; return $"{_m.Points};{Gun(_me.Weapons.Current)},{Gun(_me.Weapons.Other)};{string.Join(",", HudState.Perks)};{string.Join("|", _m.Gates.Where(g => g.IsOpen).Select(g => g.Zones))};{(_m.PowerOn ? "power" : "")};{_main}"; }
        void Restore(string kit)
        {
            var k = kit.Split(';'); if (k.Length < 6) return; foreach (var g in _m.Gates.ToList()) if (k[3].Split('|').Contains(g.Zones)) g.Open(_me.transform.position); if (k[4] == "power") _m.TurnPowerOn(); foreach (var p in k[2].Split(',')) if (ZmPerks.TryFind(p, out var perk)) _m.Perks.Grant(perk);
            var n = 0; foreach (var g in k[1].Split(',').Reverse()) { var s = g.Split(':'); if (s.Length < 3) continue; if (n++ == 0) while (_me.Weapons.Current != null) _me.RemoveCurrentWeapon(); var gun = s[0].Split('+'); if (gun.Length > 1) _m.Forged.Add(gun[0]); var temper = gun.Length > 2 ? (Temper)int.Parse(gun[1]) : Temper.None; if (temper != Temper.None) _m.Tempered[gun[0]] = temper; _me.GiveWeapon(Tempering.Forge(WeaponCatalog.Get(gun[0]), temper), gun.Length > 1); var into = SlotOf(gun[0]) ?? _me.Weapons.Current; into.Mag = int.Parse(s[1]); into.Reserve = int.Parse(s[2]); }
            _main = k[5]; var points = int.Parse(k[0]); if (points > _m.Points) _m.Refund(points - _m.Points);
        }

        bool Has(string id) => _me.HasWeapon(id);
        PlayerWeapons.Slot SlotOf(string id) => _me.Weapons.Current?.Def.id == id ? _me.Weapons.Current : _me.Weapons.Other?.Def.id == id ? _me.Weapons.Other : null;
        static float Worth(PlayerWeapons.Slot s) => s == null ? 0f : (s.Def.id switch { "arc" => 9, "lmg" => 7, "inferno" => 6.5f, "ak" => 6, "carbine" => 5.5f, "spx" => 5, "reaper" => 4.8f, "smg9" => 4.6f, "smg45" => 4.4f, "gl6" => 3.6f, "longbow" => 3.5f, "r357" => 3.4f, "warden" => 3.3f, "sawnoff" => 2.2f, _ => 1f }) * (!s.Upgraded ? 1f : s.Def.temper == Temper.None ? 2f : 4f);

        ZmUsable[] _levers = Array.Empty<ZmUsable>(); readonly HashSet<ZmUsable> _thrown = new(); readonly HashSet<string> _reach = new(); float _look;
        IEnumerable<Wish> Wishes()
        {
            var a = _me.Weapons.Current; var b = _me.Weapons.Other; _main = Worth(a) >= Worth(b) ? a?.Def.id : b.Def.id; var main = SlotOf(_main); var spare = main == a ? b : a; var points = _m.Points;
            // Two doors may join the same two parts, one for money and a free one from the inside: either will do.
            Wish Gate(string zones) { var same = _m.Gates.Where(x => x.Zones == zones || _way != null && ZmZones.Split(x.Zones).OrderBy(z => z).SequenceEqual(ZmZones.Split(zones).OrderBy(z => z))).ToArray(); if (same.Any(x => x.IsOpen)) return null; var g = same.OrderBy(x => x.Key != ZmGate.Lock.Money).FirstOrDefault(); return g && !g.IsOpen && g.Key != ZmGate.Lock.Power ? new Wish { What = "door " + zones, Cost = g.Cost, Use = g, Done = () => g.IsOpen } : null; }
            Wish Perk(string id) { var p = _perks.FirstOrDefault(x => x.Perk.Id == id); return p && !_m.Perks.Has(id) && (id != ZmPerks.SecondWind || _m.Perks.SecondWindsSold < ZmPerks.SecondWindLimit) && (_m.PowerOn || id == ZmPerks.SecondWind) ? new Wish { What = p.Perk.Name, Cost = p.Cost, Use = p, Done = () => _m.Perks.Has(id) } : null; }
            Wish Wall(string id) { var w = _walls.FirstOrDefault(x => x.Gun && x.Gun.id == id); return w && !Has(id) ? new Wish { What = w.Gun.displayName, Cost = w.Cost, Use = w, Done = () => Has(id), Hold = b != null ? spare?.Def.id : null } : null; }
            Wish Ammo(PlayerWeapons.Slot s) { if (s == null || s.Mag + s.Reserve > (_m.Round > 5 && !_m.Perks.Has(ZmPerks.HairTrigger) ? 0.25f : 0.4f) * (s.MagSize + s.MaxReserve)) return null; var w = _walls.FirstOrDefault(x => x.Gun && x.Gun.id == s.Def.id); var had = s.Reserve; var name = s.Def.id + (s.Upgraded ? "+" : "") + " ammo"; if (w && (!_locker || StandAt(w).HasValue)) return new Wish { What = name, Cost = w.AmmoPrice, Use = w, Done = () => s.Reserve > had }; return _locker && StandAt(_locker).HasValue ? new Wish { What = name, Cost = _locker.PriceFor(s.Def), Use = _locker, Done = () => s.Reserve > had, Hold = s.Def.id } : null; }
            if (_forging && Time.time > _forgedAt + ZmForge.WorkSeconds + ZmForge.DrawSeconds + _m.Numbers.shop.forgeWaits + 1f) { _forging = false; _bought.Add("LOST in the Forge " + _forged); }      // left too long, the Forge keeps it
            if (_forging) { yield return new Wish { What = "take forged gun", Cost = 0, Use = _forge, Done = () => !_forging }; yield break; }
            Wish Better()
            {
                if (Time.time >= _look) { _look = Time.time + 5f; _reach.Clear(); foreach (var w in _walls) if (w.Gun && StandAt(w).HasValue) _reach.Add(w.Gun.id); }
                var has = main == null ? 0f : Worth(main) / (main.Upgraded ? 2f : 1f); var best = _reach.Where(id => !Has(id)).Select(id => (id, worth: Worth(new PlayerWeapons.Slot { Def = WeaponCatalog.Get(id) }))).Where(w => w.worth > has + (has >= 4f ? 1.4f : 0.4f) && main?.Upgraded != true).OrderByDescending(w => w.worth).FirstOrDefault(); return best.id == null ? null : Wall(best.id);
            }
            if (_way != null)
            {
                // Whoever has jumped off the balcony goes home through the Blue Room.
                if (_news.Zone == "lawn") yield return Gate("hall,lawn"); if (!_m.PowerOn && _lever && StandAt(_lever).HasValue) yield return Power(); yield return Ammo(main); if (_shop != "careless" && _m.Perks.SecondWindsSold > 0 && (_shop == "best" || _m.Perks.Has(ZmPerks.Ironhide))) yield return Perk(ZmPerks.SecondWind); if (_shop is "careless" or "best" ? Worth(main) < 4f : _m.Gates.Any(g => g.IsOpen) || Worth(main) < 3f) yield return Better(); if (_shop != "careless" && _m.Perks.SecondWindsSold == 0) yield return Perk(ZmPerks.SecondWind);
                foreach (var step in _way)
                    if (step.Contains(',')) yield return Gate(step);
                    else if (step == "hairtrigger late") { if (_m.Round >= 12) yield return Perk(ZmPerks.HairTrigger); }
                    else if (step == "power") { }      // above: it costs nothing
                    else if (step == "gun") yield return Better();
                    else if (step == "levers") { foreach (var l in _levers) if (_m.PowerOn && !_thrown.Contains(l) && StandAt(l).HasValue) yield return new Wish { What = l.name, Cost = 0, Use = l, Done = () => { if (l.Prompt(_me) != null) return false; _thrown.Add(l); return true; } }; }
                    else if (step == "box") { if (_m.PowerOn && Mathf.Max(Worth(main), Worth(spare)) < 6.4f && main?.Upgraded != true && _pulls < (_shop == "best" ? 4 : 2)) yield return Box(); }
                    // Rich, and everything else is bought: now for one of the guns that no wall sells, in place of the lesser one.
                    else if (step == "wonder") { if (_m.PowerOn && points > 4000 && !Has("arc") && !Has("inferno")) yield return Box(); }
                    else if (step.StartsWith("forge")) { if (_forge && (_shop == "best" || _m.Round >= 14) && StandAt(_forge).HasValue && (_shop == "best" || main?.Upgraded != true)) yield return Forge(); }
                    else yield return Perk(step);
                yield break;
            }
            yield return Ammo(main); if (main != null && main.Def.id == "p9") { if (main.Mag + main.Reserve < 16) yield return Wall("r357"); yield return Gate("ward,corridor"); yield return Wall("carbine"); yield break; }
            if (main != null && Worth(main) < 4f) yield return Wall("carbine"); if (main != null && main.Mag + main.Reserve < 0.15f * (main.MagSize + main.MaxReserve) && spare != null && spare.Mag + spare.Reserve < 40) { yield return Wall("smg9"); yield return Wall("carbine"); }
            yield return Perk(ZmPerks.SecondWind); yield return Gate("ward,corridor"); yield return Gate("dining,courtyard"); yield return Gate("courtyard,boiler"); if (!_m.PowerOn && _m.Zones.IsOpen("boiler")) yield return new Wish { What = "power", Cost = 0, Use = _lever, Done = () => _m.PowerOn };
            yield return Perk(ZmPerks.Ironhide); yield return Gate("ward,upper"); yield return Perk(ZmPerks.HairTrigger);
            Wish Power() => new Wish { What = "power", Cost = 0, Use = _lever, Done = () => _m.PowerOn };
            Wish Box() => _m.Crates.Active && !_m.Crates.Active.Busy ? new Wish { What = "box", Cost = _m.Crates.CostNow, Use = _m.Crates.Active, Done = () => _m.Crates.Active.Busy, Hold = b != null ? spare?.Def.id : null } : null;
            Wish Forge() { var twice = _m.Numbers.shop; if (_shop == "best" && _m.PowerOn && main != null && twice.forgeAgainFrom > 0 && _m.Round >= twice.forgeAgainFrom && _m.StepOf(main.Def.id) == 1) return new Wish { What = "Forge " + main.Def.id, Cost = twice.forgeAgain, Use = _forge, Late = true, Done = () => _forging, Hold = main.Def.id }; if (!_m.PowerOn || main == null || main.Upgraded) { if (spare == null || spare.Upgraded || !_m.PowerOn) return null; return new Wish { What = "Forge " + spare.Def.id, Cost = 5000, Use = _forge, Late = true, Done = () => _forging, Hold = spare.Def.id }; } return new Wish { What = "Forge " + main.Def.id, Cost = 5000, Use = _forge, Late = true, Done = () => _forging, Hold = main.Def.id }; }
            if (spare != null && Worth(spare) < 4f && _m.PowerOn) yield return Box(); if (main != null && !main.Upgraded) yield return Forge(); yield return Perk(ZmPerks.Quickhands); yield return Forge(); yield return Perk(ZmPerks.Fleetfoot); yield return Perk(ZmPerks.DeadEye);
        }

        /// <summary>Where one stands to use this, null: no way there yet. Looked up once a second: this was half of the time a night took.</summary>
        Vector3? StandAt(ZmUsable u) { var at = _me.transform.position; if (_stands.TryGetValue(u, out var s) && Time.time < s.until && (s.from - at).sqrMagnitude < 16f) return s.at; var found = FindStand(u); _stands[u] = (Time.time + 1f, at, found); return found; }
        readonly Dictionary<ZmUsable, (float until, Vector3 from, Vector3? at)> _stands = new();
        Vector3? FindStand(ZmUsable u)
        {
            var b = u.GetComponent<BoxCollider>(); Vector3? best = null; var d = float.MaxValue; var path = new NavMeshPath(); var at = _me.transform.position; if (!NavMesh.SamplePosition(at, out var me, 2f, NavMesh.AllAreas)) return null;
            foreach (var side in new[] { 1f, -1f }) { var done = false; foreach (var far in new[] { 0.3f, 0.7f, 0f, 1f, 1.7f, 2.4f }) foreach (var across in new[] { 0f, 0.35f, -0.35f })
            {
                if (done || side < 0 && !(u is ZmGate)) continue; var p = u.transform.TransformPoint(new Vector3(across, b.center.y, u is ZmGate ? side * (0.75f + far * 0.5f) : b.center.z + far * b.size.z * 0.5f)); if (!NavMesh.SamplePosition(p, out var h, 2.2f, NavMesh.AllAreas) || new Vector2(h.position.x - p.x, h.position.z - p.z).magnitude > 0.35f) continue;
                if (Physics.CheckCapsule(h.position + Vector3.up * 0.5f, h.position + Vector3.up * 1.5f, 0.3f, Layers.MoveMask, QueryTriggerInteraction.Ignore) || !NavMesh.CalculatePath(me.position, h.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                var l = 0f; for (var i = 1; i < path.corners.Length; i++) l += Vector3.Distance(path.corners[i - 1], path.corners[i]); done = true; if (l < d) { d = l; best = h.position; }
            } }
            return best;
        }

        /// <summary>One errand at a time, and only while it is calm enough. Between errands the planks go back up, as people do in the first rounds.</summary>
        IEnumerator Shop()
        {
            while (true)
            {
                yield return null; if (HudState.DownedLeft > 0f) { _downs++; _bought.Add("DOWN"); while (HudState.DownedLeft > 0f) yield return null; }
                if (Time.time < _hands.Busy) continue; Wish wish = null; foreach (var w in Wishes()) { if (w == null || _later.TryGetValue(w.Use, out var until) && Time.time < until) continue; if (w.Cost <= _m.Points && StandAt(w.Use) == null) { _later[w.Use] = Time.time + 8f; continue; } wish = w; break; }
                var few = _m.Undead.Alive.Count + _m.Undead.Pending <= 3 || _m.Undead.Alive.Count == 0 || _hands.Crowd == 0 && (!_hands.Target || _m.Round > 4) || _hands.Near > (_m.Round > 5 ? 5f : 7f) && !_hands.Running; _hands.Hold = _main;
                // Whoever knows the game lets the last one live while there is something to buy.
                var left = _m.Undead.Alive.Count + _m.Undead.Pending; _hands.Spare = _shop == "best" && !_m.HoundRound && left is 1 or 2 && wish != null && (wish.Cost <= _m.Points && wish.Cost >= 1000 || _forging); if (wish != null && wish.Late && left > 2) { var idle = Time.time + 0.4f; while (Time.time < idle) yield return null; continue; }
                if (wish == null || wish.Cost > _m.Points || !few && wish.Cost > 0 && !wish.What.EndsWith("ammo") || StandAt(wish.Use) is not { } stand) { if (_m.Round <= 4 && few) { var nail = Nail(); while (nail.MoveNext()) yield return null; } else { var idle = Time.time + 0.5f; while (Time.time < idle) yield return null; } continue; }
                var box = wish.Use.GetComponent<BoxCollider>(); _hands.LookAt = wish.Use.transform.TransformPoint(new Vector3(0, wish.Use is ZmWallBuy or ZmTrap ? 0 : box.center.y, wish.Use is ZmGate ? 0 : box.center.z * 0.3f)); _hands.Hold = wish.Hold ?? _main; _hands.Errand = stand; _hands.For = wish.Use; _hands.Trace?.Invoke("wants " + wish.What); var end = Time.time + 45f; var before = _m.Points; var near = 0f;
                while (Time.time < end && !wish.Done() && HudState.DownedLeft <= 0f && _hands.Errand.HasValue)
                {
                    if (_hands.There) near += Time.deltaTime; if (near > (_forging ? 9f : 4f)) break; if (wish.Hold != null && _hands.There && _me.CurrentWeapon && _me.CurrentWeapon.id != wish.Hold && _me.Weapons.Other != null) { _hands.Press = false; yield return null; continue; }
                    _hands.Press = !_hands.Press; for (var i = 0; i < 4 && !wish.Done(); i++) yield return null;
                    if (wish.What.StartsWith("Forge ") && !_forging && !Has(wish.Hold)) { _forging = true; _forged = wish.Hold; _forgedAt = Time.time; }
                    if (_forging && wish.Use == _forge && Has(_forged)) _forging = false;
                }
                _hands.Press = false; if (!wish.Done()) { _later[wish.Use] = Time.time + 12f; _hands.Errand = null; continue; }
                _bought.Add(wish.What + (before > _m.Points ? " " + (before - _m.Points) : ""));
                if (wish.What == "box") { _pulls++; var crate = _m.Crates.Active; end = Time.time + 14f; while (Time.time < end && !crate.Offer && crate.Busy) yield return null; if (crate.Offer) { var gun = crate.Offer; var spare = _main == _me.Weapons.Current?.Def.id ? _me.Weapons.Other : _me.Weapons.Current; var better = Worth(new PlayerWeapons.Slot { Def = gun }) > Worth(spare); _bought.Add((better ? "took " : "left ") + gun.id); while (better && Time.time < end && crate.Offer && !Has(gun.id)) { _hands.Press = !_hands.Press; for (var i = 0; i < 4; i++) yield return null; } _hands.Press = false; } }
                _hands.Errand = null;
            }
        }

        IEnumerator Nail()
        {
            var at = _me.transform.position; var b = _m.Barriers.Where(x => x.PlanksLeft < ZmRules.Planks && x.Waiting == 0 && _m.Zones.IsOpen(x.Zone) && !_walls.Cast<ZmUsable>().Concat(_perks).Any(w => (w.transform.position - x.transform.position).sqrMagnitude < 16f)).OrderBy(x => (x.transform.position - at).sqrMagnitude).FirstOrDefault(); if (!b || (b.transform.position - at).sqrMagnitude > 200f || StandAt(b) is not { } stand) { var idle = Time.time + 0.5f; while (Time.time < idle) yield return null; yield break; }
            _hands.LookAt = b.transform.position + Vector3.up * 0.4f; _hands.Errand = stand; _hands.For = b; _hands.Press = true; var end = Time.time + 9f; _hands.Trace?.Invoke("nails"); while (Time.time < end && b.PlanksLeft < ZmRules.Planks && b.Waiting == 0 && _hands.Near > 5f && _hands.Errand.HasValue) yield return null; _hands.Press = false; _hands.Errand = null;
        }
    }

    /// <summary>
    /// Many nights in one start of the game: on a busy Mac the house takes minutes to load, but only once. -hsNights "normal:1,best:1,careless:1,normal:2" = way of shopping and seed; the rest as ZmNight. Each begins with a line NIGHT in the report.
    /// </summary>
    public class ZmNights : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        public override IEnumerator Run(ScenarioRunner t)
        {
            var list = ScenarioRunner.Arg("-hsNights", "normal:1").Split(','); for (var i = 0; i < list.Length; i++)
            {
                var k = list[i].Split(':'); t.Log($"NIGHT\t{k[0]}\t{ScenarioRunner.Arg("-hsHands", "average")}\t{k[1]}"); yield return new ZmNight { Shops = k[0], Seed = k[1] }.Run(t); t.Log("NIGHT OVER"); if (i == list.Length - 1) break;
                var old = ZombiesMode.Current; GameSession.Restart(); yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current != old && ZombiesMode.Current.Phase == MatchPhase.Playing, 60, "the next night");
            }
        }
    }
}
