using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>Single-player survival: the rounds, the money, the player's life and death. Machines, windows and the undead all talk to each other through it.</summary>
    [DefaultExecutionOrder(-40)]
    public class ZombiesMode : MonoBehaviour, IMatch
    {
        public static ZombiesMode Current { get; private set; }
        /// <summary>Tests put their own hero here. Null means the real player prefab.</summary>
        public static Func<IPlayer> HeroFactory;
        /// <summary>Tests put other numbers here before a map loads; the next night takes them, once.</summary>
        public static ZmSheet TestNumbers;

        public IPlayer Player { get; private set; }
        public Actor Hero { get; private set; }
        /// <summary>Where the hero's feet are on the NavMesh; the last good place while they are in the air or on furniture.</summary>
        public Vector3 HeroGround { get; private set; }
        /// <summary>How far the hero stands from the nearest floor the undead can walk on, on top of a table for example. They reach that much further, so no furniture is a safe place.</summary>
        public float HeroPerch { get; private set; }
        /// <summary>Alive, on their feet and worth hunting.</summary>
        public bool HeroUp => Phase == MatchPhase.Playing && Hero && Hero.IsAlive && !_down;
        public int Round { get; private set; }
        public int Points { get; private set; }
        public bool HoundRound { get; private set; }
        public bool PowerOn { get; private set; }
        public event Action PowerChanged; public bool ByLever { get; private set; }
        /// <summary>What a machine without power says: also where the power is, if the map tells.</summary>
        public string NeedsPower => _needsPower ??= Numbers.power.where == "" ? "Needs power" : "Needs power. " + Numbers.power.where; string _needsPower;
        public Transform WorldRoot { get; private set; }
        public UndeadDirector Undead { get; private set; }
        /// <summary>What this map does its own way.</summary>
        public ZmSheet Numbers { get; private set; }
        /// <summary>The part of the map the hero is in, "" where the map has not said (ZmSheet.areas).</summary>
        public string HeroZone { get; private set; } = "";
        public ZmMix Mix { get; private set; }
        public ZmGas Gas { get; private set; }
        public ZmEvents Events { get; private set; }
        /// <summary>What this round is in the map's rhythm.</summary>
        public ZmSlot Slot { get; private set; }
        /// <summary>How fast the hero still walks: 1, less in gas or roots.</summary>
        public float HeroSlow { get; private set; } = 1f;
        public ZmZones Zones { get; } = new();
        public ZmPerks Perks { get; private set; }
        public ZmPowerUps PowerUps { get; private set; }
        public ZmCrates Crates { get; private set; }
        public ZmGloom Gloom { get; private set; }
        public ZmBosses Bosses { get; private set; }
        public readonly List<ZmSpawnPoint> SpawnPoints = new();
        public readonly List<ZmBarrier> Barriers = new();
        public readonly List<ZmGate> Gates = new();
        public readonly List<ZmForge> Forges = new();
        /// <summary>Weapon ids the player has had forged, for ammo prices.</summary>
        public readonly HashSet<string> Forged = new();
        /// <summary>The effect of those that were in it twice.</summary>
        public readonly Dictionary<string, Temper> Tempered = new();
        /// <summary>How often the hero's gun of this kind has been in the Forge: 0, 1, 2.</summary>
        public int StepOf(string gun) => Tempered.ContainsKey(gun) ? 2 : Forged.Contains(gun) ? 1 : 0;
        /// <summary>He carries it, or it lies in the Forge and waits for him.</summary>
        public bool Owns(string gun) { if (Player.HasWeapon(gun)) return true; foreach (var f in Forges) if (f.Inside && f.Inside.id == gun) return true; return false; }
        /// <summary>How many times its own damage this gun does to the dead here, as the hero carries it.</summary>
        public float Against(WeaponDef gun) => Numbers.Against(gun) * (gun ? Numbers.shop.Forged(gun, StepOf(gun.id)) : 1f);
        /// <summary>A gun fresh from a wall or the crate.</summary>
        public void GivePlain(WeaponDef gun) { Forged.Remove(gun.id); Tempered.Remove(gun.id); Player.GiveWeapon(gun); }
        public ZmTempers Tempers { get; private set; }
        public int BrokenWindows { get { var n = 0; foreach (var b in Barriers) if (b.PlanksLeft < ZmRules.Planks) n++; return n; } }

        readonly List<Actor> _players = new(); int _repairPaid, _nextHounds, _houndRounds, _bruteless, _oldRecord; (int round, int kills, int heads) _banked; bool _down, _ending; float _slowUntil; readonly ZmFate _fate = new(); ZmHarm _by;

        // ---- IMatch ----
        public GameMode Mode => GameMode.Zombies;
        public MatchPhase Phase { get; private set; } = MatchPhase.Loading;
        public string ModeName => "Zombies";
        public float TimeLeft => 0f;
        public int ScoreLimit => 0;
        public int ScoreOf(Team team) => team == Team.Undead ? 0 : Hero ? Hero.Stats.Score : 0;
        public IReadOnlyList<Actor> Players => _players;
        public IReadOnlyList<IObjective> Objectives => Array.Empty<IObjective>();
        public string ResultTitle => Round == 1 ? "YOU SURVIVED 1 ROUND" : $"YOU SURVIVED {Round} ROUNDS";
        public void RequestSpawn(Loadout loadout) { }

        void Awake()
        {
            Current = this; Match.Current = this; HudState.Clear(); HudState.Zombies = true; WorldRoot = new GameObject("World").transform; WorldRoot.SetParent(transform, false);
            Numbers = TestNumbers ?? ZmSheet.For(gameObject.scene.name); TestNumbers = null; Tempering.ArcHands = Numbers.shop.arcHands > 0f ? Numbers.shop.arcHands : Tempering.ArcKeeps; Mix = new ZmMix(this); Events = new ZmEvents(this); Gas = new ZmGas(this); Tempers = new ZmTempers(this); Undead = new UndeadDirector(this); PowerUps = new ZmPowerUps(this); Perks = new ZmPerks(this); Gloom = ZmGloom.Create(transform); _nextHounds = ZmRules.NextHoundRound(0, Random.value);
        }
        void OnDestroy()
        {
            Tempers?.Close(); Tempering.ArcHands = Tempering.ArcKeeps; if (Current == this) { Current = null; Events.End(); HudState.Clear(); }
            if (Match.Current == (IMatch)this) Match.Current = null; if (Hero) { Hero.Died -= OnHeroDied; Hero.DamageFilter = null; }
        }

        IEnumerator Start()
        {
            BuildWorld(); SpawnHero(); if (!Hero) yield break;
            Undead.Warm(); SetPhase(MatchPhase.Playing); Services.Audio.PlayMusic(Cues.MusicZombies, 4f); GameEvents.Announce((MapInfo.Current.displayName ?? "").ToUpperInvariant(), "Survive", AnnounceKind.Info);
            yield return new WaitForSeconds(3f);
            while (Phase == MatchPhase.Playing) { yield return PlayRound(); if (Phase == MatchPhase.Playing) yield return new WaitForSeconds(ZmRules.Breather(Round)); }
        }

        void SetPhase(MatchPhase p) { Phase = p; GameEvents.RaisePhase(p); }

        // ---- The world ----

        void BuildWorld()
        {
            Bosses = gameObject.AddComponent<ZmBosses>();
            foreach (var m in MapMarker.Find(MarkerType.ZmPlayerSpawn)) Zones.Open(m.zone);
            Each(MarkerType.ZmBarrier, m => { var b = ZmBarrier.Create(m); Barriers.Add(b); SpawnPoints.Add(new ZmSpawnPoint { Zone = m.zone, Window = b }); });
            Each(MarkerType.ZmRiser, m => { var only = ZmSpawnPoint.Read(m.param); SpawnPoints.Add(new ZmSpawnPoint { Zone = m.zone, At = m.transform, Only = only, Breach = only != 0 ? null : ZmBreach.Create(m.transform.position, WorldRoot) }); });
            Each(MarkerType.ZmHoundSpawn, m => SpawnPoints.Add(new ZmSpawnPoint { Zone = m.zone, At = m.transform, Hounds = true }));
            Each(MarkerType.ZmDoor, m => { var g = ZmGate.Create(m); if (g) Gates.Add(g); });
            ZmWallBuy.Place(Numbers.shop, WorldRoot); Each(MarkerType.ZmWallBuy, m => ZmWallBuy.Create(m)); if (Numbers.shop.locker != "") ZmAmmoLocker.Create(Numbers.shop, WorldRoot); Each(MarkerType.ZmPerk, m => ZmPerkMachine.Create(m)); Each(MarkerType.ZmForge, m => Forges.Add(ZmForge.Create(m))); Each(MarkerType.ZmTrap, m => ZmTrap.Create(m));
            Crates = new ZmCrates(MapMarker.Find(MarkerType.ZmBox)); var switches = Each(MarkerType.ZmPower, m => ZmPowerSwitch.Create(m)); gameObject.AddComponent<ZmPowerGrid>(); if (switches == 0) TurnPowerOn(); ZmSecret.Create(this); ZmDread.Create(this);
        }

        /// <summary>One broken machine must not cost the player the whole night. Returns how many worked.</summary>
        static int Each(MarkerType type, Action<MapMarker> build)
        {
            var n = 0; foreach (var m in MapMarker.Find(type)) try { build(m); n++; } catch (Exception e) { Debug.LogError($"[Zombies] could not build {type} at {m.name}"); Debug.LogException(e, m); }
            return n;
        }

        void SpawnHero()
        {
            var marks = MapMarker.Find(MarkerType.ZmPlayerSpawn); Vector3 at = Vector3.zero; var yaw = 0f; if (marks.Count > 0) { var m = marks[Random.Range(0, marks.Count)].transform; at = m.position; yaw = m.eulerAngles.y; } else Debug.LogError("[Zombies] the map has no ZmPlayerSpawn");
            if (HeroFactory != null) Player = HeroFactory(); else { var prefab = Resources.Load<GameObject>("Player"); if (prefab) { var go = Instantiate(prefab); Player = go.GetComponentInChildren<IPlayer>() ?? Local.Player; } }
            if (Player == null) { Debug.LogError("[Zombies] no player prefab at Resources/Player"); return; }
            Hero = Player.Actor; Hero.Stats.Clear(); _players.Add(Hero); Player.Spawn(at, yaw, new Loadout { name = "Zombies", primary = "", secondary = "p9", lethal = LethalType.Frag, tactical = TacticalType.None });
            Player.SetWeaponSlots(2); Player.SetGrenades(LethalType.Frag, 2, TacticalType.None, 0); Hero.ResetHealth(ZmRules.PlayerHealth); Hero.DamageFilter = LastBreath; Hero.Died += OnHeroDied; HeroGround = at; Perks.Apply();
            Points = ZmRules.StartPoints; HudState.Points = Points; _oldRecord = GameSettings.Data.Record(gameObject.scene.name).round;
        }

        /// <summary>lever: somebody has thrown the breaker, and the map shows what it has for that. A test that only wants light does not wait for a generator to start.</summary>
        public void TurnPowerOn(bool lever = false)
        {
            if (PowerOn) return;
            PowerOn = true; ByLever = lever; PowerChanged?.Invoke();
        }

        // ---- Rounds ----

        /// <summary>For tests: ends the running round now; the next one will be this.</summary>
        public void SkipTo(int round) { Undead.ClearAll(); Gas.Clear(); Events.End(); Undead.Pending = 0; Round = round - 1; _nextHounds = ZmRules.NextHoundRound(Mathf.Max(0, round - 1), 1f); }

        IEnumerator PlayRound()
        {
            Round++; _repairPaid = 0; Slot = Numbers.SlotOf(Round); var e = Numbers.HasRhythm || Events.Next != null ? Events.For(Slot, Round, HasHoundPoints()) : null; HoundRound = e == null && (Numbers.HasRhythm ? Slot == ZmSlot.Hounds : Round == _nextHounds) && HasHoundPoints(); if (Round >= _nextHounds) _nextHounds = ZmRules.NextHoundRound(Round, Random.value);
            HudState.QuietRound = HoundRound; HudState.Round = Round; PowerUps.NewRound(); Undead.ResetStats(); if (Round > 1) Player.SetGrenades(LethalType.Frag, Mathf.Min(4, HudState.LethalCount + 2), TacticalType.None, 0);
            if (Round > 1) Services.Audio.PlayMusic(Round >= 8 ? Cues.MusicZombiesHigh : Cues.MusicZombies, 5f);
            if (HoundRound && Numbers.HasRhythm) { HouseMood.Hold(4f); Services.Audio.Play2D(WhCues.Dread); yield return new WaitForSeconds(3f); }
            if (e != null) { Events.Begin(e); Gloom.Sink(0.45f, 1f, 0.5f, 1.3f, 1.7f); yield return new WaitForSeconds(4f); yield return Horde(); Events.End(); }
            else if (HoundRound) { _houndRounds++; Services.Audio.Play2D(Cues.ZmHoundRound); GameEvents.Announce("HOUNDS", "Keep your back to a wall", AnnounceKind.Round); yield return new WaitForSeconds(3.5f); yield return Hounds(); }
            else { Services.Audio.Play2D(Cues.ZmRoundStart); GameEvents.Announce("ROUND " + Round, "", AnnounceKind.Round); Gloom.Sink(0.45f, 1f, 0.5f, 1.3f, 1.7f); yield return new WaitForSeconds(ZmRules.LeadIn); yield return Horde(); }
            if (Phase == MatchPhase.Playing) RoundOver();
        }

        /// <summary>The last one is down: the bells, music and light breathe out, and it is quiet.</summary>
        void RoundOver() { Services.Audio.Play2D(Cues.ZmRoundEnd); Services.Audio.PlayMusic(null, 5f); Gloom.Sink(0.3f, 0.45f, 1.6f, 1.2f, 3.5f); Bank(); if (Round == 1 && !PowerOn && Numbers.power.where != "") StartCoroutine(TellOfPower()); }
        /// <summary>In the first quiet, once: whoever has never played this knows now what the house waits for, and where.</summary>
        IEnumerator TellOfPower() { yield return new WaitForSeconds(2.2f); if (!PowerOn && Phase == MatchPhase.Playing) GameEvents.Announce("THE HOUSE HAS NO POWER", Numbers.power.where, AnnounceKind.Info); }

        bool HasHoundPoints() { foreach (var p in SpawnPoints) if (p.Hounds && Zones.IsOpen(p.Zone)) return true; return false; }

        IEnumerator Horde()
        {
            var e = Events.Now; var total = Undead.Pending = Mathf.Max(1, Mathf.RoundToInt(Numbers.Count(Round) * (e?.Count ?? 1f) * Numbers.Share(Round))); var health = Numbers.Health(Round); var delay = Numbers.Gap(Round) * (e?.Gap ?? 1f); var brutes = ZmRules.Brutes(Round, _bruteless, Random.value, Numbers.firstBrute); _bruteless = brutes > 0 ? 0 : _bruteless + 1;
            Undead.Far = ZmRules.FromAfar; var next = Time.time; var nextBrute = Time.time + Random.Range(8f, 16f);
            while (Phase == MatchPhase.Playing && (Undead.Pending > 0 || Undead.Alive.Count > 0 || Undead.Called > 0 || Bosses.Holds))
            {
                var now = Time.time;
                if (brutes > 0 && now >= nextBrute && !Undead.Hold) { nextBrute = now + 12f; brutes--; Undead.Spawn(UndeadKind.Brute, ZmRules.BruteHealth(Round), UndeadGait.Walk); }
                if (Undead.Pending > 0 && !Undead.Hold && Undead.Alive.Count < Undead.Cap && now >= next && (e == null || Events.Now != e || e.Ready(now, total - Undead.Pending, total)))
                {
                    if (Mix.Takes(now)) next = now + 0.4f;
                    else if (Undead.Spawn(UndeadKind.Walker, health, GaitOf(UndeadKind.Walker))) { Undead.Pending--; next = now + Mathf.Max(delay, Bosses.Every) * Random.Range(0.8f, 1.2f); } else next = now + 0.2f;
                }
                HudState.ZombiesLeft = Undead.Pending + Undead.Called + Undead.Alive.Count + ZmBosses.Everybody.Count; yield return null;
            }
            HudState.ZombiesLeft = 0;
        }

        /// <summary>What one of this kind has and how it comes, in the round that runs.</summary>
        public float HealthOf(UndeadKind k) { var r = Mathf.Max(1, Round); return k switch { UndeadKind.Brute => ZmRules.BruteHealth(r), UndeadKind.Hound => Numbers.HoundHealth(r), _ => Numbers.Health(r) * (Numbers.Of(k)?.health ?? 1f) }; }
        public UndeadGait GaitOf(UndeadKind k) => k switch { UndeadKind.Walker => Events.Now is { } e ? e.Gait(Numbers.Gait(Mathf.Max(1, Round), Random.value)) : Numbers.Gait(Mathf.Max(1, Round), Random.value), UndeadKind.Hound => UndeadGait.Sprint, _ => UndeadGait.Walk };

        IEnumerator Hounds()
        {
            var nth = Numbers.HoundNth(Round, _houndRounds); Undead.Pending = Numbers.HoundCount(nth); var cap = Numbers.HoundsAlive(nth); var health = Numbers.HoundHealth(Round); var next = Time.time;
            while (Phase == MatchPhase.Playing && (Undead.Pending > 0 || Undead.Alive.Count > 0 || Bosses.Holds))
            {
                if (Undead.Pending > 0 && !Undead.Hold && Undead.Alive.Count < Mathf.Min(cap, Undead.Limit) && Time.time >= next && Undead.Spawn(UndeadKind.Hound, health, UndeadGait.Sprint)) { Undead.Pending--; next = Time.time + Mathf.Max(Random.Range(0.8f, 1.8f), Bosses.Every); }
                HudState.ZombiesLeft = Undead.Pending + Undead.Alive.Count + ZmBosses.Everybody.Count; yield return null;
            }
            HudState.ZombiesLeft = 0;
        }

        public void OnUndeadKilled(ZombieActor z, in KillInfo k)
        {
            var d = k.Final; var byHero = d.Attacker && d.Attacker == Hero;
            if (byHero)
            {
                if (z.Kind == UndeadKind.Brute) Earn(ZmRules.BrutePoints, "Brute");
                else if (z.Special) Earn(z.Clean ? ZmRules.CleanPoints : ZmRules.SpecialPoints, z.Kind.ToString());
                else if (d.Type == DamageType.Melee) Earn(ZmRules.KnifePoints, "Knife");
                else if (d.Zone == HitZone.Head && d.Type == DamageType.Bullet) Earn(ZmRules.HeadshotPoints, "Headshot");
                else Earn(ZmRules.KillPoints, "Kill");
            }
            if (Phase != MatchPhase.Playing) return;
            if (HoundRound) { if (z.Kind == UndeadKind.Hound && Undead.Pending == 0 && !Undead.Alive.Exists(o => o.Kind == UndeadKind.Hound)) PowerUps.Drop(ZmPowerUp.Resupply, z.transform.position); }      // the last hound, not whom a boss or the secret has called besides
            else if (z.Kind == UndeadKind.Brute) PowerUps.Drop(Random.value < 0.5f ? ZmPowerUp.Resupply : ZmPowerUp.Deathblow, z.transform.position);
            else if (byHero && z.Inside) PowerUps.Consider(z.transform.position, z.Clean ? ZmRules.CleanDrop : ZmRules.DropChance);
        }

        /// <summary>A Wailer has got her breath out: the lamps around the hero go, the picture shakes, and whoever hears it runs.</summary>
        public void Scream(ZombieActor z) { Services.Vfx.Shake(Hero.EyePosition, 0.7f, 20f); Blackout(Hero.BodyCenter, ZmRules.DarkFor, ZmRules.DarkReach); foreach (var o in Undead.Alive) o.Frenzy(ZmRules.FrenzyFor); }
        /// <summary>The lamps around a point go out for so long and come back as they were.</summary>
        public void Blackout(Vector3 at, float seconds, float reach) { if (TryGetComponent<ZmPowerGrid>(out var g)) g.Blackout(at, seconds, reach); }
        /// <summary>The whole house without lamps, a little brighter than after a scream, or with them again.</summary>
        public void House(bool dark) { if (!TryGetComponent<ZmPowerGrid>(out var g)) return; if (dark) g.Blackout(Hero.BodyCenter, 1e6f, 500f, 0.72f); else g.Relight(); }
        /// <summary>Something holds the hero's feet. The stronger hold counts, for as long as it is renewed.</summary>
        public void SlowHero(float factor, float seconds) { _slowUntil = Mathf.Max(_slowUntil, Time.time + seconds); if (factor < HeroSlow) { HeroSlow = factor; Perks.Apply(); } }

        /// <summary>The nearest place to this one that the hero can walk to now: nothing he needs may lie behind a shut door, on a ledge or in a wall.</summary>
        public Vector3 Reachable(Vector3 at)
        {
            _way ??= new NavMeshPath(); if (NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas)) at = hit.position;
            if (!NavMesh.CalculatePath(HeroGround, at, NavMesh.AllAreas, _way) || _way.status == NavMeshPathStatus.PathInvalid) return HeroGround;
            if (_way.status == NavMeshPathStatus.PathComplete) return at; var n = _way.GetCornersNonAlloc(_wayCorners); return n > 0 && n < _wayCorners.Length ? _wayCorners[n - 1] : HeroGround;
        }
        NavMeshPath _way; readonly Vector3[] _wayCorners = new Vector3[64];

        /// <summary>The Nuke: a click, a breath, then a wave that runs through the house and takes everyone who is up when it goes off, each at the moment it gets there (SmallBomb). No points per body, one sum for all.</summary>
        public void Detonate(Vector3 at) => StartCoroutine(Nuke(at));
        IEnumerator Nuke(Vector3 at)
        {
            Services.Vfx.Play("zm/nuke_breath", at, Quaternion.identity); GameEvents.RaiseMoment(WorldMoment.Nuke, at); Services.Audio.Play2D(Cues.GrenadePin, 1f, 0.8f); Services.Audio.Hush(SmallBomb.Breath); var start = Time.time;
            while (Time.time < start + SmallBomb.Breath) yield return null;
            Services.Vfx.Play("zm/nuke", at, Quaternion.identity); Services.Audio.Play2D(Cues.ZmNuke); Player.Flash(0.4f, 0.4f); var middle = at + Vector3.up * 1.1f; var rolled = false; var doomed = new List<ZombieActor>(Undead.Alive); var bosses = new List<ZmBoss>(ZmBosses.Everybody);
            while (doomed.Count + bosses.Count > 0 && Time.time < start + 4f)
            {
                var reach = SmallBomb.Radius(Time.time - start); if (!rolled && reach > 24f) { rolled = true; Services.Audio.PlayAt(Cues.ThunderFar, at + Vector3.up * 40f, 1f, 0.7f); }
                for (var i = bosses.Count - 1; i >= 0; i--) { var boss = bosses[i]; var way = boss ? boss.BodyCenter - middle : Vector3.zero; if (boss && boss.IsAlive && way.magnitude > reach) continue; bosses.RemoveAt(i); if (boss) boss.ApplyDamage(new DamageInfo { Amount = 1f, Type = DamageType.Fire, Flags = ShotFlags.Ash, Zone = HitZone.Chest, Point = boss.BodyCenter, Direction = way.normalized, Normal = -way.normalized, Force = 60f }); }
                for (var i = doomed.Count - 1; i >= 0; i--)
                {
                    var z = doomed[i]; if (!z.IsAlive || !z.gameObject.activeSelf) { doomed.RemoveAt(i); continue; }
                    var away = z.BodyCenter - middle; var far = away.magnitude; if (far > reach) continue;
                    doomed.RemoveAt(i); z.ApplyDamage(new DamageInfo { Amount = z.Kind == UndeadKind.Brute ? z.MaxHealth * 0.5f : 1e7f, Type = DamageType.Fire, Flags = ShotFlags.Ash, Zone = HitZone.Chest, Point = z.BodyCenter, Direction = away.normalized, Normal = -away.normalized, Force = Mathf.Lerp(185f, 125f, far / 25f) });
                }
                yield return null;
            }
            Earn(ZmRules.NukePoints, "Nuke");
        }

        // ---- Money ----

        public void Earn(int points, string reason)
        {
            if (PowerUps.DoublePay) points *= 2; points *= Events.Now?.Pays ?? 1;
            Points += points; HudState.Points = Points; Hero.Stats.Score += points; GameEvents.RaiseScore(Hero, points, reason);
        }

        /// <summary>Takes the money if it is there; otherwise says no.</summary>
        public bool Pay(int cost, string what)
        {
            if (Points < cost) { Services.Audio.Play2D(Cues.UiDeny); return false; }
            Points -= cost; HudState.Points = Points; if (cost > 0) GameEvents.RaiseScore(Hero, -cost, what); Services.Audio.Play2D(Cues.ZmPurchase); return true;
        }

        public void Refund(int points) { Points += points; HudState.Points = Points; GameEvents.RaiseScore(Hero, points, "Refund"); }

        public void PayForRepair()
        {
            if (_repairPaid >= ZmRules.RepairCap(Round)) return;
            _repairPaid += ZmRules.BoardPoints; Earn(ZmRules.BoardPoints, "Repair");
        }

        // ---- Life and death ----

        /// <summary>Hurts the hero with something the damage itself does not name: a trap, a cloud, one of a boss's moves.</summary>
        public void Harm(in DamageInfo d, ZmHarm by) { _by = by; Hero.ApplyDamage(d); _by = ZmHarm.None; }

        /// <summary>Second Wind catches the blow that would have killed. Falling out of the world hurts nobody: Update puts the hero back.</summary>
        float LastBreath(Actor hero, DamageInfo d)
        {
            if (_down || Phase != MatchPhase.Playing || d.Type == DamageType.World || d.Amount <= 0f) return 0f;
            _fate.Add(_by != ZmHarm.None ? _by : ZmFate.Of(d, hero), d.Attacker ? d.Attacker.Id : 0, Mathf.Min(d.Amount, hero.Health), Time.time); if (d.Amount < hero.Health) return d.Amount;
            HudState.Fate = _fate.Line(HudState.Reloading, About(), Physics.Raycast(hero.EyePosition, Vector3.up, 9f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)); _fate.Clear(); if (!Perks.Has(ZmPerks.SecondWind)) return d.Amount;
            StartCoroutine(GoDown()); return Mathf.Max(0f, hero.Health - 1f);
        }

        /// <summary>How many of the dead are after the hero within eight metres and with nothing between.</summary>
        int About() { var n = 0; foreach (var z in Undead.Alive) if (z.IsAlive && z.State is ZombieActor.Mind.Hunting or ZombieActor.Mind.Attacking or ZombieActor.Mind.Swelling && (z.transform.position - Hero.transform.position).sqrMagnitude < 64f && ZombieActor.Clear(z.transform.position, 1.1f, Hero.BodyCenter)) n++; return n; }

        IEnumerator GoDown()
        {
            _down = true; Hero.Invulnerable = true; Player.SetDowned(true); Services.Audio.SetMuffle(0.8f); foreach (var z in Undead.Alive) z.Stun(0.6f);
            var up = Time.time + ZmRules.DownSeconds; while (Time.time < up) { HudState.DownedLeft = up - Time.time; yield return null; }
            HudState.DownedLeft = 0; GameEvents.Announce("BACK ON YOUR FEET", Perks.Wear(Numbers.windTakes), AnnounceKind.Info); Player.SetDowned(false); Hero.ResetHealth(Perks.Has(ZmPerks.Ironhide) ? Numbers.ironhide : ZmRules.PlayerHealth); Services.Audio.SetMuffle(0f); Services.Audio.PlayAt(Cues.ZmPerkDrink, Hero.BodyCenter);
            // Shove the crowd back so standing up is not dying again.
            foreach (var z in Undead.Alive) if ((z.transform.position - Hero.transform.position).sqrMagnitude < 25f) z.Stun(1.4f);
            Services.Vfx.Shake(Hero.transform.position, 0.5f); yield return new WaitForSeconds(0.8f); _down = false; Hero.Invulnerable = false; HudState.Fate = null;
        }

        /// <summary>Keeps what the night has earned so far. Runs after every round and at the end, so leaving early costs at most the round being played.</summary>
        void Bank()
        {
            var data = GameSettings.Data; var s = Hero.Stats; data.KeepRecord(gameObject.scene.name, Round, s.Score);
            data.totalKills += s.Kills - _banked.kills; data.totalHeadshots += s.Headshots - _banked.heads; data.xp += (Round - _banked.round) * 100 + (s.Kills - _banked.kills) * 10; _banked = (Round, s.Kills, s.Headshots); GameSettings.Save();
        }

        void OnHeroDied(Actor hero, KillInfo k)
        {
            if (_ending) return;
            _ending = true; Bank(); var record = Round > _oldRecord;
            Events.End(); Services.Audio.PlayMusic(null, 1f); Services.Audio.Play2D(Cues.ZmGameOver); GameEvents.Announce("GAME OVER", record ? ResultTitle + ". A NEW BEST" : ResultTitle, AnnounceKind.Defeat); SetPhase(MatchPhase.Ended);
        }

        void Update()
        {
            if (!Hero) return;
            var now = Time.time; var dt = Time.deltaTime; if (dt <= 0f) return;
            HeroGround = FloorFor(Hero.transform.position, Hero.BodyCenter, Hero.IsGrounded, HeroGround);
            if (Hero.IsGrounded) HeroPerch = Mathf.Clamp(Vector3.Distance(Hero.transform.position, HeroGround) - 0.6f, 0f, 2f);
            if (Hero.IsAlive && MapInfo.Current && Hero.transform.position.y < MapInfo.Current.killY) { Player.Teleport(HeroGround, Hero.transform.eulerAngles.y); }
            HeroZone = Numbers.ZoneAt(Hero.transform.position + Vector3.up * 0.1f, HeroZone); if (HeroSlow < 1f && now > _slowUntil) { HeroSlow = 1f; Perks.Apply(); }
            Undead.Tick(dt, now); Gas.Tick(now); Tempers.Tick(now); if (Phase == MatchPhase.Playing) PowerUps.Tick(dt, now);
        }

        /// <summary>The floor from which the dead get at somebody who stands here. On furniture it is beside it, for somebody up on a cupboard a storey's height further down; with none about, the last one stays.</summary>
        public static Vector3 FloorFor(Vector3 feet, Vector3 chest, bool grounded, Vector3 last)
        {
            if (Reaches(feet, feet, chest, last, out var floor)) return floor;
            if (!grounded) return last;
            var best = float.MaxValue; var beside = last; void Round(float far, float down) { for (var i = 0; i < 8; i++) if (Reaches(feet + Quaternion.Euler(0, i * 45f, 0) * new Vector3(0, -down, far), feet, chest, last, out floor) && (floor - feet).sqrMagnitude < best) { best = (floor - feet).sqrMagnitude; beside = floor; } }
            Round(1.5f, 0f); if (best == float.MaxValue) Round(2.2f, 2f); return beside;
        }
        /// <summary>Unity looks straight up and down before it looks around: on a table it may name the storey above. Floor behind a wall or a ceiling does not count, nor does floor the dead have no way to.</summary>
        static bool Reaches(Vector3 near, Vector3 feet, Vector3 chest, Vector3 last, out Vector3 floor)
        {
            var found = NavMesh.SamplePosition(near, out var hit, 1.6f, NavMesh.AllAreas); floor = hit.position;
            return found && ((floor - feet).sqrMagnitude < 0.25f || ZombieActor.Clear(floor, 1.1f, chest) || ZombieActor.Clear(floor, 2f, chest)) && (!Current || Current.Joined(floor, last));
        }

        readonly Dictionary<Vector3Int, (bool yes, float until)> _joined = new();
        /// <summary>
        /// Navigation also covers what is flat and large enough without a way to it: the basin of a fountain, the top of a boiler, the inside of a cupboard. Whoever stood there had floor under the feet to which nobody could come, and was safe.
        /// Asked from the small piece the search has seen all of it at once, so this costs nothing. What stretches over six metres is a room, whatever door is shut.
        /// </summary>
        bool Joined(Vector3 floor, Vector3 last)
        {
            if (!NavMesh.Raycast(last, floor, out var hit, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - floor.y) < 0.5f) return true;
            var key = Vector3Int.RoundToInt(floor * 2f); if (_joined.TryGetValue(key, out var known) && Time.time < known.until) return known.yes;
            var yes = Leads(floor, last); for (var i = 0; i < 8 && !yes; i++) yes = !NavMesh.Raycast(floor, floor + Quaternion.Euler(0, i * 45f, 0) * Vector3.forward * 6f, out _, NavMesh.AllAreas);
            foreach (var p in SpawnPoints) { if (yes) break; yes = Zones.IsOpen(p.Zone) && NavMesh.SamplePosition(p.Inside, out var inside, 1.5f, NavMesh.AllAreas) && Leads(floor, inside.position); }
            if (_joined.Count > 500) _joined.Clear(); yes = yes || Leads(last, floor); _joined[key] = (yes, Time.time + (yes ? 20f : 5f)); return yes;
        }
        bool Leads(Vector3 from, Vector3 to) { _way ??= new NavMeshPath(); return NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _way) && _way.status == NavMeshPathStatus.PathComplete; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Current = null; HeroFactory = null; TestNumbers = null; }
    }
}
