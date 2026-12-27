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
        /// <summary>For tests: chance falls the same way in the next night that begins, so that two versions can be laid side by side.</summary>
        public static int? TestSeed;

        /// <summary>Whose screen this is. There from the start, with a body once the world stands.</summary>
        public ZmPerson Me { get; private set; }
        /// <summary>Everybody who plays this night, one to four; alone only Me. Empty until they have bodies.</summary>
        public readonly List<ZmPerson> People = new(4);
        /// <summary>The friends' Macs, null alone.</summary>
        public IZmWire Wire;
        // Short for Me, for everything that is about this screen.
        public IPlayer Player => Me?.Player;
        public Actor Hero => Me?.Actor;
        public Vector3 HeroGround => Me.Ground;
        public float HeroPerch => Me.Perch;
        public bool HeroUp => Me.Up;
        public float HeroSlow => Me.Slow;
        public int Round { get; private set; }
        public int Points => Me.Points;
        public bool HoundRound { get; private set; }
        public bool PowerOn { get; private set; }
        public event Action PowerChanged; public bool ByLever { get; private set; }
        /// <summary>What a machine without power says: also where the power is, if the map tells.</summary>
        public string NeedsPower => _needsPower ??= Numbers.power.where == "" ? "Needs power" : "Needs power. " + Numbers.power.where; string _needsPower;
        public Transform WorldRoot { get; private set; }
        public UndeadDirector Undead { get; private set; }
        /// <summary>What this map does its own way.</summary>
        public ZmSheet Numbers { get; private set; }
        public string HeroZone => Me.Zone;
        public ZmMix Mix { get; private set; }
        public ZmGas Gas { get; private set; }
        public ZmEvents Events { get; private set; }
        /// <summary>What this round is in the map's rhythm.</summary>
        public ZmSlot Slot { get; private set; }
        public ZmZones Zones { get; } = new();
        public ZmPerks Perks => Me?.Perks;
        public ZmPowerUps PowerUps { get; private set; }
        public ZmCrates Crates { get; private set; }
        public ZmGloom Gloom { get; private set; }
        public ZmBosses Bosses { get; private set; }
        public readonly List<ZmSpawnPoint> SpawnPoints = new();
        public readonly List<ZmBarrier> Barriers = new();
        public readonly List<ZmGate> Gates = new();
        public readonly List<ZmForge> Forges = new();
        public HashSet<string> Forged => Me.Forged;
        public Dictionary<string, Temper> Tempered => Me.Tempered;
        public int StepOf(string gun) => Me.StepOf(gun);
        public bool Owns(string gun) => Me.Owns(gun);
        public void GivePlain(WeaponDef gun) => Me.GivePlain(gun);
        /// <summary>How many times its own damage this gun does to the dead here, as the hero carries it.</summary>
        public float Against(WeaponDef gun, ZmPerson who = null) => Numbers.Against(gun) * (gun ? Numbers.shop.Forged(gun, (who ?? Me).StepOf(gun.id)) : 1f);
        public ZmTempers Tempers { get; private set; }
        public int BrokenWindows { get { var n = 0; foreach (var b in Barriers) if (b.PlanksLeft < ZmRules.Planks) n++; return n; } }

        readonly List<Actor> _players = new(); int _nextHounds, _houndRounds, _bruteless, _oldRecord; (int round, int kills, int heads) _banked; bool _ending; readonly ZmFate _fate = new(); ZmHarm _by;

        // ---- IMatch ----
        public GameMode Mode => GameMode.Zombies;
        public MatchPhase Phase { get; private set; } = MatchPhase.Loading;
        public string ModeName => "Zombies";
        public float TimeLeft => 0f;
        public int ScoreLimit => 0;
        public int ScoreOf(Team team) => team == Team.Undead ? 0 : People.Count > 1 ? Total() : Hero ? Hero.Stats.Score : 0;
        public IReadOnlyList<Actor> Players => _players;
        public IReadOnlyList<IObjective> Objectives => Array.Empty<IObjective>();
        public string ResultTitle => Round == 1 ? "YOU SURVIVED 1 ROUND" : $"YOU SURVIVED {Round} ROUNDS";
        public void RequestSpawn(Loadout loadout) { }

        void Awake()
        {
            if (TestSeed is { } same) Random.InitState(same);
            Current = this; Match.Current = this; HudState.Clear(); HudState.Zombies = true; WorldRoot = new GameObject("World").transform; WorldRoot.SetParent(transform, false);
            Numbers = TestNumbers ?? ZmSheet.For(gameObject.scene.name); TestNumbers = null; Tempering.ArcHands = Numbers.shop.arcHands > 0f ? Numbers.shop.arcHands : Tempering.ArcKeeps; Mix = new ZmMix(this); Events = new ZmEvents(this); Gas = new ZmGas(this); Tempers = new ZmTempers(this); Undead = new UndeadDirector(this); PowerUps = new ZmPowerUps(this); Me = new ZmPerson(this, true); Gloom = ZmGloom.Create(transform); _nextHounds = ZmRules.NextHoundRound(0, Random.value);
        }
        void OnDestroy()
        {
            ZmMates.Forget(this); Tempers?.Close(); Tempering.ArcHands = Tempering.ArcKeeps; if (Current == this) { Current = null; Events.End(); HudState.Clear(); }
            if (Match.Current == (IMatch)this) Match.Current = null; if (Hero) { Hero.Died -= OnHeroDied; Hero.DamageFilter = null; }
        }

        IEnumerator Start()
        {
            if (TestSeed is { } same) { TestSeed = null; Random.InitState(same); } BuildWorld(); SpawnHero(); if (!Hero) yield break; if (Online.Active && NetBus.Current != null) NetZombies.Join(this);
            Undead.Warm(); SetPhase(MatchPhase.Playing); Services.Audio.PlayMusic(Cues.MusicZombies, 4f); GameEvents.Announce((MapInfo.Current.displayName ?? "").ToUpperInvariant(), "Survive", AnnounceKind.Info);
            if (Wire != null) { if (Online.Guest) yield break; var late = Time.realtimeSinceStartup + 60f; while (NetBus.Current is { Ready: false } && Time.realtimeSinceStartup < late) yield return null; }
            yield return new WaitForSeconds(3f);
            while (Phase == MatchPhase.Playing) { yield return PlayRound(); if (Phase == MatchPhase.Playing) yield return new WaitForSeconds(ZmRules.Breather(Round)); }
        }

        // ---- What a guest hears from the host (NetZombies): only what is seen and heard of it

        internal IReadOnlyList<ZmUsable> Things => _things;
        internal void HearRound(int round, bool hounds, bool late)
        {
            Round = round; HoundRound = hounds; HudState.QuietRound = hounds; HudState.Round = round; if (late || round < 1) return; if (round > 1) Services.Audio.PlayMusic(round >= 8 ? Cues.MusicZombiesHigh : Cues.MusicZombies, 5f);
            if (hounds) { Services.Audio.Play2D(Cues.ZmHoundRound); GameEvents.Announce("HOUNDS", "Keep your back to a wall", AnnounceKind.Round); } else { Services.Audio.Play2D(Cues.ZmRoundStart); GameEvents.Announce("ROUND " + round, "", AnnounceKind.Round); Gloom.Sink(0.45f, 1f, 0.5f, 1.3f, 1.7f); }
        }
        internal void HearCalm() => RoundOver();
        internal void HearPurse(ZmPerson who, int points, int score, int by, string reason) { who.Points = points; if (who.Actor) who.Actor.Stats.Score = score; if (who.Mine) { HudState.Points = points; if (by < 0) Services.Audio.Play2D(Cues.ZmPurchase); } if (by != 0 && who.Actor) GameEvents.RaiseScore(who.Actor, by, reason); }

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
            Crates = new ZmCrates(MapMarker.Find(MarkerType.ZmBox)); var switches = Each(MarkerType.ZmPower, m => ZmPowerSwitch.Create(m)); gameObject.AddComponent<ZmPowerGrid>(); if (switches == 0) TurnPowerOn(); ZmSecret.Create(this); ZmDread.Create(this); Number();
        }

        // ---- Numbers for the wire: by place, so they are the same on every Mac ----

        readonly List<ZmUsable> _things = new(); readonly List<ZmSpawnPoint> _ways = new();
        void Number() { WorldRoot.GetComponentsInChildren(true, _things); _things.Sort((a, b) => Order(a.transform.position, b.transform.position, a.name, b.name)); _ways.AddRange(SpawnPoints); _ways.Sort((a, b) => Order(a.Position, b.Position, a.Hounds + "" + a.Only, b.Hounds + "" + b.Only)); }
        static int Order(Vector3 a, Vector3 b, string x, string y) { var n = Mathf.RoundToInt(a.x * 100f).CompareTo(Mathf.RoundToInt(b.x * 100f)); if (n == 0) n = Mathf.RoundToInt(a.z * 100f).CompareTo(Mathf.RoundToInt(b.z * 100f)); if (n == 0) n = Mathf.RoundToInt(a.y * 100f).CompareTo(Mathf.RoundToInt(b.y * 100f)); return n != 0 ? n : string.CompareOrdinal(x, y); }
        /// <summary>-1: not one of those that were there when the night began.</summary>
        public int NumberOf(ZmUsable thing) => _things.IndexOf(thing);
        public int NumberOf(ZmSpawnPoint way) => _ways.IndexOf(way);
        /// <summary>Null for a number nobody has.</summary>
        public ZmUsable Thing(int number) => number >= 0 && number < _things.Count ? _things[number] : null;
        public ZmSpawnPoint WayIn(int number) => number >= 0 && number < _ways.Count ? _ways[number] : null;

        // ---- Who ----

        /// <summary>More than one: only then does anything of a night with friends count. Whoever stays behind alone plays as one always did.</summary>
        public bool Together => People.Count > 1;
        int Total() { var n = 0; foreach (var p in People) n += p.Score; return n; }
        /// <summary>One more of the dead at once for every three, when friends are here.</summary>
        public int Crowded(int atOnce) => Together ? Mathf.Max(atOnce, Mathf.Min(ZmRules.MostAlive, atOnce * 4 / 3)) : atOnce;
        /// <summary>Is somebody nearer to this place than that?</summary>
        public bool Beside(Vector3 at, float reach) { foreach (var p in People) if (p.Actor && (at - p.Actor.transform.position).sqrMagnitude < reach * reach) return true; return false; }
        /// <summary>Whoever stands so close to this window that an arm reaches them; those on their feet first.</summary>
        public ZmPerson AtWindow(ZmBarrier w) { ZmPerson found = null; foreach (var p in People) if (p.Actor && w.InReach(p.Actor)) { if (p.Up) return p; found ??= p; } return found; }
        /// <summary>One of the dead has brought his hand down on somebody. Whether it lands is up to that person's own Mac.</summary>
        public void Struck(ZombieActor z, ZmPerson who, in DamageInfo blow) { if (who.Here) who.Actor.ApplyDamage(blow); else Wire.Strikes(z, who, blow); }

        /// <summary>A friend is in the night: this body, these hands. The purse is as full as everybody's at the start.</summary>
        public ZmPerson Join(Actor body, IPlayer hands)
        {
            var p = new ZmPerson(this, false) { Actor = body, Player = hands, Points = ZmRules.StartPoints, Ground = body.transform.position }; body.Stats.Clear(); People.Add(p); _players.Add(body);
            hands?.SetWeaponSlots(2); hands?.SetGrenades(LethalType.Frag, 2, TacticalType.None, 0); if (p.Here) { body.ResetHealth(ZmRules.PlayerHealth); Judge(p); } p.Perks.Apply();
            // Nights with friends have records of their own. Read now: every round that is over is written down at once.
            if (People.Count == 2) { HudState.WithFriends = true; _oldRecord = GameSettings.Data.Record(gameObject.scene.name, true).round; ZmLift.Create(Me, transform); } ZmLift.Create(p, transform); return p;
        }
        /// <summary>The mode has the last word on what hurts them.</summary>
        public void Judge(ZmPerson p) => p.Actor.DamageFilter = p.Here ? LastBreath : null;
        /// <summary>A friend has gone home. The night goes on for the others and gets easier.</summary>
        public void Part(ZmPerson p) { if (p == null || p.Mine || !People.Remove(p)) return; _players.Remove(p.Actor); if (p.Actor) p.Actor.DamageFilter = null; Undead.Forget(p); if (Phase == MatchPhase.Playing && !AnyUp()) Over(); }
        bool AnyUp() { foreach (var p in People) if (p.Up) return true; return false; }

        /// <summary>Whose body this is; null for the dead, bosses, traps and nobody.</summary>
        public ZmPerson Of(Actor body) { if (body) foreach (var p in People) if (p.Actor == body) return p; return null; }
        /// <summary>The same, and whoever plays here if it is nobody: tests use things without a body.</summary>
        public ZmPerson Who(Actor user) => Of(user) ?? Me;
        /// <summary>The nearest of those on their feet; if nobody is, the nearest at all. Never null.</summary>
        public ZmPerson Nearest(Vector3 at)
        {
            if (People.Count < 2) return Me; ZmPerson best = null; var least = float.MaxValue;
            foreach (var p in People) { if (!p.Actor) continue; var d = (p.Actor.transform.position - at).sqrMagnitude + (p.Up ? 0f : 1e8f); if (d < least) { least = d; best = p; } }
            return best ?? Me;
        }

        /// <summary>One broken machine must not cost the player the whole night. Returns how many worked.</summary>
        static int Each(MarkerType type, Action<MapMarker> build)
        {
            var n = 0; foreach (var m in MapMarker.Find(type)) try { build(m); n++; } catch (Exception e) { Debug.LogError($"[Zombies] could not build {type} at {m.name}"); Debug.LogException(e, m); }
            return n;
        }

        /// <summary>One of the places where a night begins.</summary>
        (Vector3 at, float yaw) Place(int seat = -1)
        {
            var marks = MapMarker.Find(MarkerType.ZmPlayerSpawn); if (marks.Count > 0 && seat >= 0) return Apart(marks, seat); if (marks.Count > 0) { var m = marks[Random.Range(0, marks.Count)].transform; return (m.position, m.eulerAngles.y); }
            Debug.LogError("[Zombies] the map has no ZmPlayerSpawn"); return default;
        }
        /// <summary>With friends everybody has a place of their own, the same on every Mac: nobody begins inside somebody else. Where the map has fewer marks than people, two stand side by side.</summary>
        static (Vector3 at, float yaw) Apart(IReadOnlyList<MapMarker> marks, int seat)
        {
            var m = marks[seat % marks.Count].transform; var at = m.position; var yaw = m.eulerAngles.y; if (seat < marks.Count || !NavMesh.SamplePosition(at, out var on, 1f, NavMesh.AllAreas)) return (at, yaw);
            for (int k = 0, free = seat / marks.Count; k < 8; k++) { var to = on.position + Quaternion.Euler(0f, yaw + 90f + k * 135f, 0f) * Vector3.forward * 1.2f; if (!NavMesh.Raycast(on.position, to, out _, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out var there, 0.5f, NavMesh.AllAreas) && --free == 0) return (there.position, yaw); } return (at, yaw);
        }
        /// <summary>Which of those who came to this night somebody is, from 0; -1 without a network.</summary>
        static int Seat(int id) { if (!Online.Active || NetBus.Current == null) return -1; var all = NetBus.Current.People; for (var i = 0; i < all.Count; i++) if (all[i].Id == id) return i; return 0; }
        internal (Vector3 at, float yaw) PlaceOf(byte id) => Place(Seat(id));
        static void Equip(ZmPerson who, Vector3 at, float yaw)
        {
            who.Player?.Spawn(at, yaw, new Loadout { name = "Zombies", primary = "", secondary = "p9", lethal = LethalType.Frag, tactical = TacticalType.None });
            who.Player?.SetWeaponSlots(2); who.Player?.SetGrenades(LethalType.Frag, 2, TacticalType.None, 0); who.Actor.ResetHealth(ZmRules.PlayerHealth);
        }

        void SpawnHero()
        {
            var (at, yaw) = Place(Seat(NetBus.Current?.Me ?? 0));
            if (HeroFactory != null) Me.Player = HeroFactory(); else { var prefab = Resources.Load<GameObject>("Player"); if (prefab) { var go = Instantiate(prefab); Me.Player = go.GetComponentInChildren<IPlayer>() ?? Local.Player; } }
            if (Player == null) { Debug.LogError("[Zombies] no player prefab at Resources/Player"); return; }
            Me.Actor = Player.Actor; Hero.Stats.Clear(); _players.Add(Hero); People.Add(Me); Equip(Me, at, yaw); Hero.DamageFilter = LastBreath; Hero.Died += OnHeroDied; Me.Ground = at; Perks.Apply();
            Me.Points = ZmRules.StartPoints; HudState.Points = Points; _oldRecord = GameSettings.Data.Record(gameObject.scene.name).round;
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
            Round++; foreach (var p in People) p.RepairPaid = 0; if (Together) BringBack(); Slot = Numbers.SlotOf(Round); var e = Numbers.HasRhythm || Events.Next != null ? Events.For(Slot, Round, HasHoundPoints()) : null; HoundRound = e == null && (Numbers.HasRhythm ? Slot == ZmSlot.Hounds : Round == _nextHounds) && HasHoundPoints(); if (Round >= _nextHounds) _nextHounds = ZmRules.NextHoundRound(Round, Random.value);
            HudState.QuietRound = HoundRound; HudState.Round = Round; Wire?.Round(Round, HoundRound); PowerUps.NewRound(); Undead.ResetStats(); if (Round > 1) foreach (var p in People) p.Player?.SetGrenades(LethalType.Frag, Mathf.Min(4, p.Frags + 2), TacticalType.None, 0);
            if (Round > 1) Services.Audio.PlayMusic(Round >= 8 ? Cues.MusicZombiesHigh : Cues.MusicZombies, 5f);
            if (HoundRound && Numbers.HasRhythm) { HouseMood.Hold(4f); Services.Audio.Play2D(WhCues.Dread); yield return new WaitForSeconds(3f); }
            if (e != null) { Events.Begin(e); Gloom.Sink(0.45f, 1f, 0.5f, 1.3f, 1.7f); yield return new WaitForSeconds(4f); yield return Horde(); Events.End(); }
            else if (HoundRound) { _houndRounds++; Services.Audio.Play2D(Cues.ZmHoundRound); GameEvents.Announce("HOUNDS", "Keep your back to a wall", AnnounceKind.Round); yield return new WaitForSeconds(3.5f); yield return Hounds(); }
            else { Services.Audio.Play2D(Cues.ZmRoundStart); GameEvents.Announce("ROUND " + Round, "", AnnounceKind.Round); Gloom.Sink(0.45f, 1f, 0.5f, 1.3f, 1.7f); yield return new WaitForSeconds(ZmRules.LeadIn); yield return Horde(); }
            if (Phase == MatchPhase.Playing) RoundOver();
        }

        /// <summary>The last one is down: the bells, music and light breathe out, and it is quiet.</summary>
        void RoundOver() { Wire?.Calm(); Services.Audio.Play2D(Cues.ZmRoundEnd); Services.Audio.PlayMusic(null, 5f); Gloom.Sink(0.3f, 0.45f, 1.6f, 1.2f, 3.5f); Bank(); if (Round == 1 && !PowerOn && Numbers.power.where != "") StartCoroutine(TellOfPower()); }
        /// <summary>In the first quiet, once: whoever has never played this knows now what the house waits for, and where.</summary>
        IEnumerator TellOfPower() { yield return new WaitForSeconds(2.2f); if (!PowerOn && Phase == MatchPhase.Playing) GameEvents.Announce("THE HOUSE HAS NO POWER", Numbers.power.where, AnnounceKind.Info); }

        bool HasHoundPoints() { foreach (var p in SpawnPoints) if (p.Hounds && Zones.IsOpen(p.Zone)) return true; return false; }

        IEnumerator Horde()
        {
            var e = Events.Now; var total = Undead.Pending = Mathf.Max(1, Mathf.RoundToInt(Numbers.Count(Round) * (e?.Count ?? 1f) * Numbers.Share(Round) * ZmRules.More(People.Count))); var health = Numbers.Health(Round); var delay = Numbers.Gap(Round) * (e?.Gap ?? 1f); var brutes = ZmRules.Brutes(Round, _bruteless, Random.value, Numbers.firstBrute); _bruteless = brutes > 0 ? 0 : _bruteless + 1;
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
            var nth = Numbers.HoundNth(Round, _houndRounds); Undead.Pending = Mathf.RoundToInt(Numbers.HoundCount(nth) * ZmRules.More(People.Count)); var cap = Crowded(Numbers.HoundsAlive(nth)); var health = Numbers.HoundHealth(Round); var next = Time.time;
            while (Phase == MatchPhase.Playing && (Undead.Pending > 0 || Undead.Alive.Count > 0 || Bosses.Holds))
            {
                if (Undead.Pending > 0 && !Undead.Hold && Undead.Alive.Count < Mathf.Min(cap, Undead.Limit) && Time.time >= next && Undead.Spawn(UndeadKind.Hound, health, UndeadGait.Sprint)) { Undead.Pending--; next = Time.time + Mathf.Max(Random.Range(0.8f, 1.8f), Bosses.Every); }
                HudState.ZombiesLeft = Undead.Pending + Undead.Alive.Count + ZmBosses.Everybody.Count; yield return null;
            }
            HudState.ZombiesLeft = 0;
        }

        public void OnUndeadKilled(ZombieActor z, in KillInfo k)
        {
            var d = k.Final; var by = Of(d.Attacker);
            if (by != null)
            {
                if (z.Kind == UndeadKind.Brute) Earn(by, ZmRules.BrutePoints, "Brute");
                else if (z.Special) Earn(by, z.Clean ? ZmRules.CleanPoints : ZmRules.SpecialPoints, z.Kind.ToString());
                else if (d.Type == DamageType.Melee) Earn(by, ZmRules.KnifePoints, "Knife");
                else if (d.Zone == HitZone.Head && d.Type == DamageType.Bullet) Earn(by, ZmRules.HeadshotPoints, "Headshot");
                else Earn(by, ZmRules.KillPoints, "Kill");
            }
            if (Phase != MatchPhase.Playing) return;
            if (HoundRound) { if (z.Kind == UndeadKind.Hound && Undead.Pending == 0 && !Undead.Alive.Exists(o => o.Kind == UndeadKind.Hound)) PowerUps.Drop(ZmPowerUp.Resupply, z.transform.position); }      // the last hound, not whom a boss or the secret has called besides
            else if (z.Kind == UndeadKind.Brute) PowerUps.Drop(Random.value < 0.5f ? ZmPowerUp.Resupply : ZmPowerUp.Deathblow, z.transform.position);
            else if (by != null && z.Inside) PowerUps.Consider(z.transform.position, z.Clean ? ZmRules.CleanDrop : ZmRules.DropChance);
        }

        /// <summary>A Wailer has got her breath out: the lamps around the hero go, the picture shakes, and whoever hears it runs.</summary>
        public void Scream(ZombieActor z) { Services.Vfx.Shake(Hero.EyePosition, 0.7f, 20f); Blackout((Together && z ? Nearest(z.transform.position).Actor : Hero).BodyCenter, ZmRules.DarkFor, ZmRules.DarkReach); foreach (var o in Undead.Alive) o.Frenzy(ZmRules.FrenzyFor); }
        /// <summary>The lamps around a point go out for so long and come back as they were.</summary>
        public void Blackout(Vector3 at, float seconds, float reach) { if (TryGetComponent<ZmPowerGrid>(out var g)) g.Blackout(at, seconds, reach); }
        /// <summary>The whole house without lamps, a little brighter than after a scream, or with them again.</summary>
        public void House(bool dark) { if (!TryGetComponent<ZmPowerGrid>(out var g)) return; if (dark) g.Blackout(Hero.BodyCenter, 1e6f, 500f, 0.72f); else g.Relight(); }
        /// <summary>Something holds somebody's feet. The stronger hold counts, for as long as it is renewed.</summary>
        public void SlowDown(ZmPerson who, float factor, float seconds) { who.SlowUntil = Mathf.Max(who.SlowUntil, Time.time + seconds); if (factor < who.Slow) { who.Slow = factor; who.Perks.Apply(); } }
        public void SlowHero(float factor, float seconds) => SlowDown(Me, factor, seconds);

        /// <summary>The nearest place to this one that whoever is nearest can walk to now: nothing they need may lie behind a shut door, on a ledge or in a wall.</summary>
        public Vector3 Reachable(Vector3 at)
        {
            _way ??= new NavMeshPath(); var ground = Nearest(at).Ground; if (NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas)) at = hit.position;
            if (!NavMesh.CalculatePath(ground, at, NavMesh.AllAreas, _way) || _way.status == NavMeshPathStatus.PathInvalid) return ground;
            if (_way.status == NavMeshPathStatus.PathComplete) return at; var n = _way.GetCornersNonAlloc(_wayCorners); return n > 0 && n < _wayCorners.Length ? _wayCorners[n - 1] : ground;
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
            if (!Online.Guest) foreach (var p in People) Earn(p, ZmRules.NukePoints, "Nuke");
        }

        // ---- Money ----

        public void Earn(int points, string reason) => Earn(Me, points, reason);
        public void Earn(ZmPerson who, int points, string reason)
        {
            if (PowerUps.DoublePay) points *= 2; points *= Events.Now?.Pays ?? 1;
            who.Actor.Stats.Score += points; Purse(who, points, reason);
        }
        void Purse(ZmPerson who, int by, string reason) { who.Points += by; if (who.Mine) HudState.Points = who.Points; if (by != 0) GameEvents.RaiseScore(who.Actor, by, reason); Wire?.Purse(who, by, reason); }

        /// <summary>Takes the money if it is there; otherwise says no.</summary>
        public bool Pay(int cost, string what) => Pay(Me, cost, what);
        public bool Pay(ZmPerson who, int cost, string what)
        {
            if (who.Points < cost) { who.Deny(); return false; }
            Purse(who, -cost, what); if (who.Mine) Services.Audio.Play2D(Cues.ZmPurchase); return true;
        }

        public void Refund(int points) => Refund(Me, points);
        public void Refund(ZmPerson who, int points) => Purse(who, points, "Refund");

        public void PayForRepair(ZmPerson who)
        {
            if (who.RepairPaid >= ZmRules.RepairCap(Round)) return;
            who.RepairPaid += ZmRules.BoardPoints; Earn(who, ZmRules.BoardPoints, "Repair");
        }

        // ---- Life and death ----

        /// <summary>Hurts somebody with something the damage itself does not name: a trap, a cloud, one of a boss's moves.</summary>
        public void Harm(ZmPerson who, in DamageInfo d, ZmHarm by) { _by = by; who.Actor.ApplyDamage(d); _by = ZmHarm.None; }
        public void Harm(in DamageInfo d, ZmHarm by) => Harm(Me, d, by);

        /// <summary>Second Wind catches the blow that would have killed. Falling out of the world hurts nobody: Update puts the hero back.</summary>
        float LastBreath(Actor hero, DamageInfo d)
        {
            var who = Of(hero) ?? Me; if (who.Down || who.Out || Phase != MatchPhase.Playing || d.Type == DamageType.World || d.Amount <= 0f) return 0f;
            if (!who.Mine) { if (d.Amount < hero.Health) return d.Amount; Fell(who); return Mathf.Max(0f, hero.Health - 1f); }
            _fate.Add(_by != ZmHarm.None ? _by : ZmFate.Of(d, hero), d.Attacker ? d.Attacker.Id : 0, Mathf.Min(d.Amount, hero.Health), Time.time); if (d.Amount < hero.Health) return d.Amount;
            HudState.Fate = _fate.Line(HudState.Reloading, About(), Physics.Raycast(hero.EyePosition, Vector3.up, 9f, Layers.SolidMask, QueryTriggerInteraction.Ignore)); _fate.Clear();
            // A guest goes down at once on their own picture. What becomes of it is the host's word (Told).
            if (Online.Guest && Wire != null) { Me.Wind = Perks.Has(ZmPerks.SecondWind); Me.OutAt = Time.time + (Me.Wind ? ZmRules.DownSeconds : ZmRules.BleedSeconds); Floor(Me); Wire.Fell(d.Attacker ? d.Attacker.NetId : 0); return Mathf.Max(0f, hero.Health - 1f); }
            if (!Perks.Has(ZmPerks.SecondWind)) { if (!OthersUp(Me)) return d.Amount; StartCoroutine(Fall(Me)); return Mathf.Max(0f, hero.Health - 1f); }
            StartCoroutine(GoDown(Me)); return Mathf.Max(0f, hero.Health - 1f);
        }

        /// <summary>How many of the dead are after the hero within eight metres and with nothing between.</summary>
        int About() { var n = 0; foreach (var z in Undead.Alive) if (z.IsAlive && z.Prey == Me && z.State is ZombieActor.Mind.Hunting or ZombieActor.Mind.Attacking or ZombieActor.Mind.Swelling && (z.transform.position - Hero.transform.position).sqrMagnitude < 64f && ZombieActor.Clear(z.transform.position, 1.1f, Hero.BodyCenter)) n++; return n; }

        /// <summary>To the floor, whoever it is. Those who were after them are stunned for a moment and then look for somebody else.</summary>
        void Floor(ZmPerson who)
        {
            who.Down = true; who.Lifted = 0f; who.Actor.Invulnerable = true; who.Player?.SetDowned(true); if (who.Mine) Services.Audio.SetMuffle(0.8f);
            if (!Online.Guest) foreach (var z in Undead.Alive) if (z.Prey == who) z.Stun(0.6f);
        }
        void Stand(ZmPerson who, string line)
        {
            who.Player?.SetDowned(false); who.Actor.ResetHealth(who.Perks.Has(ZmPerks.Ironhide) ? Numbers.ironhide : ZmRules.PlayerHealth); if (who.Mine) { HudState.DownedLeft = 0; Services.Audio.SetMuffle(0f); }
            who.Tell("BACK ON YOUR FEET", line, AnnounceKind.Info); Services.Audio.PlayAt(Cues.ZmPerkDrink, who.Actor.BodyCenter);
            // Shove the crowd back so standing up is not dying again.
            if (!Online.Guest) foreach (var z in Undead.Alive) if ((z.transform.position - who.Actor.transform.position).sqrMagnitude < 25f) z.Stun(1.4f);
            Services.Vfx.Shake(who.Actor.transform.position, 0.5f);
        }

        /// <summary>Second Wind: a few seconds on the floor, then up again without anybody's help.</summary>
        IEnumerator GoDown(ZmPerson who)
        {
            who.Wind = true; Floor(who); var up = Time.time + ZmRules.DownSeconds; who.OutAt = up; Wire?.Life(who); while (Time.time < up) { if (who.Mine) HudState.DownedLeft = up - Time.time; yield return null; }
            Stand(who, who.Perks.Wear(Numbers.windTakes)); yield return new WaitForSeconds(0.8f); Up(who);
        }
        void Up(ZmPerson who) { if (!who.Actor) return; who.Down = who.Out = who.Wind = false; who.Lifted = 0f; who.Lifter = null; who.Actor.Invulnerable = false; if (who.Mine) HudState.Fate = null; if (!Online.Guest) Wire?.Life(who); }

        // ---- Only with friends ----

        bool OthersUp(ZmPerson but) { foreach (var p in People) if (p != but && (p.Up || p.Down && p.Wind)) return true; return false; }
        /// <summary>No Second Wind, but somebody is still standing: on the floor until a friend helps them up, or out until the next round when nobody comes in time. When the last one falls the night is over.</summary>
        IEnumerator Fall(ZmPerson who)
        {
            Floor(who); who.OutAt = Time.time + ZmRules.BleedSeconds; Wire?.Life(who); if (!OthersUp(who)) { Over(); yield break; }
            while (Time.time < who.OutAt && who.Lifted < 1f && Phase == MatchPhase.Playing && People.Contains(who)) { Climb(who, Time.deltaTime); if (who.Lifter is { } l && (!l.Up || !People.Contains(l) || !Beside(who, l))) Lift(who, l, false); if (who.Mine) HudState.DownedLeft = who.OutAt - Time.time; yield return null; }
            if (Phase != MatchPhase.Playing || !People.Contains(who)) yield break;
            if (who.Lifted >= 1f) { if (who.Lifter != null) Earn(who.Lifter, ZmRules.LiftPoints, "Helped up"); Stand(who, "Your tonics are still with you"); yield return new WaitForSeconds(0.8f); Up(who); yield break; }
            who.Down = false; who.Out = true; who.Lifter = null; if (who.Mine) { HudState.DownedLeft = 0f; Services.Audio.SetMuffle(0f); } who.Player?.SetDowned(false); Watch(who, true); Wire?.Life(who); if (!AnyUp() && !OthersUp(who)) Over();
        }
        /// <summary>A friend begins to hold the key beside them, or lets go. One pair of hands at a time.</summary>
        public void Lift(ZmPerson who, ZmPerson by, bool on)
        {
            if (who == null || by == null || who == by || !who.Down || who.Wind) return;
            if (on) { if (who.Lifter != null || !by.Up || !Beside(who, by)) return; who.Lifter = by; } else if (who.Lifter == by && who.Lifted < 1f) who.Lifter = null; else return; Wire?.Life(who);
        }
        static bool Beside(ZmPerson who, ZmPerson by) => by.Actor && (who.Actor.transform.position - by.Actor.transform.position).sqrMagnitude < 9f;
        /// <summary>How far somebody has them up, the same sum on every Mac: three seconds, and from the beginning when it is broken off.</summary>
        static void Climb(ZmPerson who, float dt) { if (who.Lifter == null) who.Lifted = 0f; else { who.Lifted = Mathf.Min(1f, who.Lifted + dt / ZmRules.LiftSeconds); who.OutAt += dt; } }
        /// <summary>A friend's last strength is gone, by their own Mac's word. Second Wind, the floor, or the end for everybody: Life tells them. Somebody who is not up is only told again how it stands.</summary>
        public void Fell(ZmPerson who)
        {
            if (who == null) return; if (!who.Up) { Wire?.Life(who); return; }
            StartCoroutine(who.Perks.Has(ZmPerks.SecondWind) ? GoDown(who) : Fall(who));
        }
        /// <summary>On a guest: the host says how it stands with somebody, left seconds before they are up by themselves or out.</summary>
        public void Told(ZmPerson who, bool down, bool wind, bool gone, float left, ZmPerson lifter = null)
        {
            if (who == null || !who.Actor || Phase != MatchPhase.Playing) return; var lay = who.Down; var was = who.Out; var wore = who.Wind; who.OutAt = Time.time + left;
            if (down) { who.Wind = wind; if (!lay) Floor(who); if (who.Lifter != lifter) { who.Lifter = lifter; who.Lifted = 0f; } return; }
            if (gone) { if (was) return; who.Down = false; who.Out = true; who.Lifter = null; who.Player?.SetDowned(false); if (who.Mine) { HudState.DownedLeft = 0f; Services.Audio.SetMuffle(0f); } Watch(who, true); return; }
            if (was) { Watch(who, false); who.Perks.LoseAll(); who.Forged.Clear(); who.Tempered.Clear(); if (who.Mine) { var (at, yaw) = Place(Seat(who.Id)); Equip(who, at, yaw); who.Ground = at; } }
            else if (lay) { if (wore) who.Perks.Wear(Numbers.windTakes); who.Player?.SetDowned(false); who.Actor.ResetHealth(who.Perks.Has(ZmPerks.Ironhide) ? Numbers.ironhide : ZmRules.PlayerHealth); if (who.Mine) { HudState.DownedLeft = 0f; Services.Audio.SetMuffle(0f); } }
            else return; Up(who);
        }
        /// <summary>On a guest: the host says the night is over.</summary>
        public void ToldOver(int round) { Round = round; HudState.Round = round; Over(); }
        /// <summary>Whoever is out does not stand in anybody's way and cannot be hurt.</summary>
        void Watch(ZmPerson who, bool on) { who.Player?.SetFrozen(on, true); who.Player?.SetHidden(on); foreach (var c in who.Actor.GetComponents<Collider>()) c.enabled = !on; if (!on) return; if (who.Here) who.Actor.ResetHealth(ZmRules.PlayerHealth); if (who.Mine) ZmWatch.On(this); }
        /// <summary>The next round: those who were out begin again at the start, with a pistol, the money they had and no tonics.</summary>
        void BringBack()
        {
            foreach (var p in People) if (p.Out)
            {
                Watch(p, false); p.Perks.LoseAll(); p.Forged.Clear(); p.Tempered.Clear(); var (at, yaw) = Place(Seat(p.Id)); if (p.Here) { Equip(p, at, yaw); } p.Ground = at; Up(p); p.Tell("BACK IN THE NIGHT", "With a pistol and your points", AnnounceKind.Good);
            }
        }

        /// <summary>Keeps what the night has earned so far. Runs after every round and at the end, so leaving early costs at most the round being played.</summary>
        void Bank()
        {
            var data = GameSettings.Data; var s = Hero.Stats; data.KeepRecord(gameObject.scene.name, Round, s.Score, HudState.WithFriends);
            data.totalKills += s.Kills - _banked.kills; data.totalHeadshots += s.Headshots - _banked.heads; data.xp += (Round - _banked.round) * 100 + (s.Kills - _banked.kills) * 10; _banked = (Round, s.Kills, s.Headshots); GameSettings.Save();
        }

        void OnHeroDied(Actor hero, KillInfo k) => Over();
        void Over()
        {
            if (_ending) return;
            _ending = true; Bank(); var record = Round > _oldRecord;
            Events.End(); Services.Audio.PlayMusic(null, 1f); Services.Audio.Play2D(Cues.ZmGameOver); GameEvents.Announce("GAME OVER", record ? ResultTitle + ". A NEW BEST" : ResultTitle, AnnounceKind.Defeat); SetPhase(MatchPhase.Ended); if (!Online.Guest) Wire?.Over(Round);
        }

        void Update()
        {
            if (!Hero) return;
            var now = Time.time; var dt = Time.deltaTime; if (dt <= 0f) return; if (Wire != null && !Online.Guest) Wire.Left(HudState.ZombiesLeft);
            foreach (var p in People)
            {
                var body = p.Actor; if (!body) continue; p.Ground = FloorFor(body.transform.position, body.BodyCenter, body.IsGrounded, p.Ground);
                if (body.IsGrounded) p.Perch = Mathf.Clamp(Vector3.Distance(body.transform.position, p.Ground) - 0.6f, 0f, 2f);
                if (p.Here && body.IsAlive && MapInfo.Current && body.transform.position.y < MapInfo.Current.killY) p.Player?.Teleport(p.Ground, body.transform.eulerAngles.y);
                p.Zone = Numbers.ZoneAt(body.transform.position + Vector3.up * 0.1f, p.Zone); if (p.Slow < 1f && now > p.SlowUntil) { p.Slow = 1f; p.Perks.Apply(); }
            }
            if (Online.Guest) foreach (var p in People) if (p.Down) { Climb(p, dt); if (p.Mine) HudState.DownedLeft = Mathf.Max(0.05f, p.OutAt - now); } Undead.Tick(dt, now); Gas.Tick(now); Tempers.Tick(now); if (Phase == MatchPhase.Playing) PowerUps.Tick(dt, now); ZmMates.Show(this);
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Current = null; HeroFactory = null; TestNumbers = null; TestSeed = null; }
    }
}
