using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// One multiplayer match from class select to the end screen: fills the teams, runs the phases, brings people back, keeps score and hands out medals and streaks.
    /// The rules of the mode live in MatchRules.
    /// Runs in three ways: alone; as the host of a match with other people, where it decides for everybody and says so through NetMatch; as a guest, where it only does what the host says (Follow, ComeAlive, Decide) and everything that concerns this Mac's own player.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class MultiplayerMatch : MonoBehaviour, IMatch
    {
        public const float ClassSelectSeconds = 25f, CountdownSeconds = 5f, RespawnSeconds = 3f, EarlyRespawnAfter = 1f, Protection = 1f, KillPoints = 100f;
        struct Waiting { public Actor Actor; public float Since, Ready, Next; /// <summary>Somebody on another Mac wants to come back now.</summary>
            public bool Asked; }

        public static MultiplayerMatch Current { get; private set; }
        public MatchConfig Config { get; private set; }
        public MatchRules Rules { get; private set; }
        public SpawnDirector Spawns { get; private set; }
        public MedalBook Medals { get; private set; }
        public Streaks Streaks { get; private set; }
        public readonly List<Actor> Everyone = new(16);
        /// <summary>The link to the other Macs, or null: nobody else is playing.</summary>
        public NetMatch Net { get; private set; }
        /// <summary>This Mac plays in somebody else's match and decides nothing.</summary>
        public bool Guest { get; private set; }
        /// <summary>The player on this Mac, once it has a body.</summary>
        public Actor Me => _player?.Actor;
        /// <summary>The deciding kill has been made.</summary>
        public bool Over => _finale >= 0f || Phase == MatchPhase.Ended;
        /// <summary>Whose colours are "ours" on this screen.</summary>
        public Team LocalTeam => Local.Actor ? Local.Actor.Team : Config.playerTeam;

        // IMatch
        public GameMode Mode => Config.mode; public MatchPhase Phase { get; private set; } = MatchPhase.Loading; public string ModeName => Rules.Name; public float TimeLeft => Mathf.Max(0f, _timer); public int ScoreLimit => Rules.Limit;
        public int ScoreOf(Team team) => Rules.ScoreOf(team); public IReadOnlyList<Actor> Players => Everyone; public IReadOnlyList<IObjective> Objectives => Rules.Objectives; public string ResultTitle { get; private set; } = "";

        float _timer, _age, _protectUntil, _finale = -1f; int _lastTick; bool _picked, _wantSpawn, _timed; IPlayer _player; SpectatorCamera _spectator; Replay _replay; readonly List<Waiting> _waiting = new(16); readonly Dictionary<Actor, Loadout> _classes = new();

        void Awake()
        {
            Current = this; Match.Current = this; Config = GameSession.Config; HudState.Clear(); // nothing of the last match may show through, least of all being alive: the class picker would not open
            Rules = MatchRules.For(Config.mode); Rules.Bind(this); if (Online.Active && NetBus.Current != null) { Guest = Online.Guest; Net = NetGame.Make(this).Game; if (Rules.Teams) Config.playerTeam = Net.MyTeam; Config.spectate = false; }
            if (!Guest) Spawns = new SpawnDirector(!Rules.Teams); _ = BotWorld.Instance; Medals = new MedalBook(this); Streaks = gameObject.AddComponent<Streaks>(); Streaks.Bind(this); _replay = gameObject.AddComponent<Replay>();
            GameEvents.ActorKilled += OnKilled; Rules.Begin(); if (Config.seed != 0) Random.InitState(Config.seed); Enlist(); _spectator = SpectatorCamera.Create(); _timed = Config.timeLimit > 0;
        }
        // The finale slows time down, and a match can be left in the middle of one.
        void Start() { Time.timeScale = 1f; _timer = ClassSelectSeconds; Enter(MatchPhase.Loading); }
        void OnDestroy()
        {
            GameEvents.ActorKilled -= OnKilled; if (Match.Current == (IMatch)this) Match.Current = null; if (Current == this) Current = null; HudState.Recon = false; HudState.Streaks.Clear(); GameSettings.Save();
        }
        void Enter(MatchPhase p) { Phase = p; GameEvents.RaisePhase(p); }

        // ---------------------------------------------------------------- the two sides
        void Enlist()
        {
            if (Net != null) { if (!Guest) Net.Enlist(); return; }
            var solo = !Rules.Teams; var mine = solo ? Team.None : Config.playerTeam; var theirs = solo ? Team.None : mine == Team.Alpha ? Team.Bravo : Team.Alpha; var names = BotPersona.Roster(Config.friendlyBots + Config.enemyBots); var skill = BotTuning.Instance.For(Config.difficulty); var ours = new List<Loadout>();
            for (var i = 0; i < Config.friendlyBots + Config.enemyBots; i++)
            {
                var friend = i < Config.friendlyBots; var seat = friend ? i : i - Config.friendlyBots; var style = BotKit.StyleFor(Config.mode, seat); var b = BotActor.Create(names[i], friend ? mine : theirs, skill, BotPersona.Make(names[i], style, i), transform);
                // The other side gets the same classes, seat for seat. A class lasts the whole match, so a draw for each side decided matches before they began: the same draw won 75-29 from one end of the map and 75-30 from the other.
                var kit = friend || solo || seat >= ours.Count ? BotKit.For(style, Config.difficulty) : BotKit.Twin(ours[seat], Config.difficulty); if (friend) ours.Add(kit = solo ? kit : Rules.Fit(b, kit)); _classes[b] = kit; Everyone.Add(b);
                if (!friend && !solo && !Config.spectate && seat == Config.friendlyBots) _opposite = b;
            }
        }
        /// <summary>The player has the seat after the last bot of their side. The man in that seat on the other side carries what the player has picked, from his next life on.</summary>
        BotActor _opposite; void Mirror() { if (_opposite && _player != null && Arsenal.Get(GameSession.Loadout.primary)) _classes[_opposite] = BotKit.Twin(Rules.Fit(_player.Actor, GameSession.Loadout), Config.difficulty); }
        /// <summary>Host: one more bot, with a class of its own or the class of its twin on the other side.</summary>
        public BotActor Recruit(string name, Team team, int seat, int skin, Loadout twin)
        {
            var style = BotKit.StyleFor(Config.mode, seat); var b = BotActor.Create(name, team, BotTuning.Instance.For(Config.difficulty), BotPersona.Make(name, style, skin), transform);
            _classes[b] = twin != null ? BotKit.Twin(twin, Config.difficulty) : Rules.Fit(b, BotKit.For(style, Config.difficulty)); Everyone.Add(b); return b;
        }
        public Loadout ClassOf(Actor a) => _classes.TryGetValue(a, out var l) ? l : null;
        /// <summary>Host: this bot goes on for somebody who has left.</summary>
        public void StandIn(NetActor gone, BotActor b) { _waiting.RemoveAll(w => w.Actor == gone); if (Phase == MatchPhase.Warmup) Deploy(b, true); else if (Phase == MatchPhase.Playing) { if (Over) b.Frozen = true; else _waiting.Add(new Waiting { Actor = b, Since = Time.time }); } }
        bool Deploy(Actor a, bool opening, float waited = 0f)
        {
            Vector3 at; float yaw; if (opening) Spawns.Opening(a, out at, out yaw); else if (!Spawns.Pick(a, waited, out at, out yaw)) return false;
            if (a is BotActor b) { var kit = Rules.Fit(b, _classes[b]); b.Frozen = Phase != MatchPhase.Playing; b.Spawn(at, yaw, kit, Protection); Net?.Spawned(b, at, yaw, kit, Protection); }
            else if (a is NetActor n) Bring(n, at, yaw);
            else SpawnLocal(at, yaw);
            return true;
        }
        void Bring(NetActor n, Vector3 at, float yaw) { var kit = Rules.Fit(n, ClassOf(n) ?? new Loadout()); n.Spawn(at, yaw, kit, Protection); Net.Spawned(n, at, yaw, kit, Protection); }
        /// <summary>The body and the eyes of the player on this Mac, not yet alive. False when there is none to be had.</summary>
        bool Embody()
        {
            if (_player != null) return true; var prefab = Resources.Load<GameObject>("Player"); if (!prefab || prefab.GetComponent<IPlayer>() == null) { Debug.LogWarning("No player prefab yet: spectating."); return false; }
            _player = Instantiate(prefab).GetComponent<IPlayer>(); var a = _player.Actor; a.Team = Rules.Teams ? Config.playerTeam : Team.None; if (string.IsNullOrEmpty(a.DisplayName) || a.DisplayName == "Actor") a.DisplayName = "You"; Net?.Own(a); if (Guest) a.Absent(); Everyone.Insert(0, a); return true;
        }
        void DeployLocal(bool opening)
        {
            if (Embody()) Deploy(_player.Actor, opening);
        }
        /// <summary>kit: what the host has made of the class; null = this Mac decides.</summary>
        void SpawnLocal(Vector3 at, float yaw, Loadout kit = null)
        {
            _spectator.gameObject.SetActive(false); _replay.Stop(); HudState.LastDeath = null; HudState.RespawnIn = 0f; _wantSpawn = false; if (Mode == GameMode.GunGame) _player.SetWeaponSlots(1);
            kit ??= Rules.Fit(_player.Actor, GameSession.Loadout); Perks(kit); _player.Spawn(at, yaw, kit); if (_player.Camera) Local.View = _player.Camera; _player.SetFrozen(Phase != MatchPhase.Playing, true); _player.Actor.Invulnerable = true; _protectUntil = Time.time + Protection;
            if (Net != null) { _classes[_player.Actor] = kit; Net.Spawned(_player.Actor, at, yaw, kit, Protection); }
        }
        /// <summary>Class perks, as modifiers the player's movement and weapons already read. Ghost is asked for by the radar and scavenger by kills.</summary>
        void Perks(Loadout kit)
        {
            var m = _player.Modifiers; m.Clear(); var p = kit.perks; if (p.Contains("swift")) m.Move = m.Sprint = 1.07f; if (p.Contains("sleight")) m.Reload = 1.7f; if (p.Contains("steady")) { m.AdsSpeed = 1.3f; m.Sway = 0.5f; }
            if (p.Contains("padded")) m.ExplosiveTaken = 0.55f; m.Ghost = p.Contains("ghost"); if (m.Ghost) m.Footsteps = 0.5f; _scavenger = p.Contains("scavenger");
        }
        bool _scavenger;
        /// <summary>Gun Game: a new gun in the same hands.</summary>
        public void Rearm(Actor a, string weapon)
        {
            var w = Arsenal.Get(weapon); if (a is BotActor b) b.Rearm(w); else if (_player != null && a == _player.Actor && a.IsAlive) { _player.RemoveCurrentWeapon(); _player.GiveWeapon(w); }
        }
        public void RequestSpawn(Loadout loadout) { if (loadout != null) GameSession.Loadout = loadout; Mirror(); _picked = _wantSpawn = true; if (Guest) { if (Phase != MatchPhase.Playing) Net.Want(true); return; } if (Phase == MatchPhase.Warmup && _player != null && _player.Actor.IsAlive) { var t = _player.Actor.transform; SpawnLocal(t.position, t.eulerAngles.y); } }

        // ---------------------------------------------------------------- with other people
        /// <summary>A class has been picked here, or there is no menu on screen to pick one with.</summary>
        public bool Chosen => _picked || _age > 1f && !UiState.MenuOpen;
        /// <summary>Host: somebody on another Mac wants this class. now: at once, else for the next life.</summary>
        public void Wants(NetActor a, Loadout kit, bool now)
        {
            _classes[a] = kit; if (!now || Over) return;
            if (Phase == MatchPhase.Warmup) { if (a.IsAlive) Bring(a, a.transform.position, a.transform.eulerAngles.y); else Deploy(a, true); }
            else if (Phase == MatchPhase.Playing && !a.IsAlive) { var i = _waiting.FindIndex(w => w.Actor == a); var x = i < 0 ? new Waiting { Actor = a, Since = -99f } : _waiting[i]; x.Asked = true; if (i < 0) _waiting.Add(x); else _waiting[i] = x; }
        }
        /// <summary>For the tests: how it stands with somebody who wants to come back.</summary>
        public string Waits(Actor a) { var i = _waiting.FindIndex(w => w.Actor == a); return i < 0 ? "not in the line" : $"in the line for {Time.time - _waiting[i].Since:0.0} s, asked {_waiting[i].Asked}, no place for {(_waiting[i].Ready > 0 ? Time.time - _waiting[i].Ready : 0):0.0} s"; }
        /// <summary>Guest: the host is in this phase.</summary>
        public void Follow(MatchPhase p)
        {
            if (!Guest || Over) return; if (p >= MatchPhase.Warmup && Phase == MatchPhase.Loading) Muster(); if (p == MatchPhase.Playing && Phase == MatchPhase.Warmup) Go();
        }
        /// <summary>Guest: the host brings this Mac's player to life here.</summary>
        public void ComeAlive(Vector3 at, float yaw, Loadout kit) { if (Over || !Embody()) return; _waiting.Clear(); SpawnLocal(at, yaw, kit); }
        /// <summary>Guest: who has won.</summary>
        public void Decide(Team team, Actor actor) { if (!Guest || Over) return; if (Phase != MatchPhase.Playing) { Embody(); Enter(MatchPhase.Playing); } End(team, actor); }
        /// <summary>Points for the player on this Mac: shown, and counted for good.</summary>
        public void Earn(Actor a, int points, string reason) { GameEvents.RaiseScore(a, points, reason); if (a.IsLocalPlayer) GameSettings.Data.xp += points; }

        // ---------------------------------------------------------------- the clock
        void Update()
        {
            var dt = Time.deltaTime; _age += dt; if (_finale < 0f && (Phase != MatchPhase.Playing || _timed && !Streaks.NukeComing)) _timer = Net == null ? _timer - dt : Net.Left; else if (Net != null && _finale < 0f && _timed) Net.Hold();
            switch (Phase)
            {
                case MatchPhase.Loading when Guest: if (!_told && Chosen) { _told = true; Net.Want(true); } break;
                case MatchPhase.Loading when Net != null: if (Chosen && Net.Everybody || _timer <= 0f) Muster(); break;
                case MatchPhase.Loading:
                    // Nobody to ask, or no menu on screen to ask with: get on with it. Gun Game asks nothing, but it must not run behind the loading card while a new Mac still prepares the map.
                    if (Config.spectate || _picked || _timer <= 0f || Mode == GameMode.GunGame && (GameSession.Preparing is not { } share || share(Config.scene) >= 1f || _age > 10f) || _age > 1f && !UiState.MenuOpen) Muster(); break;
                case MatchPhase.Warmup:
                    var left = Mathf.CeilToInt(_timer); if (left != _lastTick && left is > 0 and <= 3) Services.Audio.Play2D(Cues.Countdown); _lastTick = left; if (_timer <= 0f) { Net?.Runs(Config.timeLimit); Go(); } break;
                case MatchPhase.Playing: if (_finale >= 0f) Finale(); else if (Guest) Wait(); else Play(dt); break;
            }
            if (_player != null && _protectUntil > 0f && (Time.time > _protectUntil || HudState.Weapon && HudState.Mag < HudState.MagSize && Time.time > _protectUntil - 0.5f)) { _player.Actor.Invulnerable = false; _protectUntil = 0f; }
        }
        bool _told;
        void Muster()
        {
            _timer = CountdownSeconds; Enter(MatchPhase.Warmup); if (Guest) { Embody(); GameEvents.Announce(Rules.Name, Rules.Brief); return; } Net?.Starts(CountdownSeconds); if (!Config.spectate) DeployLocal(true); Mirror(); foreach (var a in Everyone) if (a is BotActor || a is NetActor n && Net.Here(n)) Deploy(a, true);
            GameEvents.Announce(Rules.Name, Rules.Brief);
        }
        void Go()
        {
            _timer = Net == null ? Config.timeLimit : Net.Left; Enter(MatchPhase.Playing); foreach (var a in Everyone) if (a is BotActor b) b.Frozen = false; if (_player != null) _player.SetFrozen(false);
            Services.Audio.Play2D(Cues.MatchStart); _replay.Begin(this); if (!Guest) Net?.SendPhase();
            else if (_player != null && !_player.Actor.IsAlive && _waiting.Count == 0) _waiting.Add(new Waiting { Actor = _player.Actor, Since = -99f });   // it came in the middle
        }
        void Play(float dt)
        {
            Rules.Tick(dt); var now = Time.time;
            for (var i = _waiting.Count - 1; i >= 0; i--)
            {
                var w = _waiting[i]; var gone = now - w.Since; var ready = gone >= RespawnSeconds;
                if (w.Actor.IsLocalPlayer) { Watch(w.Actor, gone); ready &= _replay.Left < 0.03f; ready = !UiState.MenuOpen && (ready || gone >= EarlyRespawnAfter && (_wantSpawn || Bindings.Down("use"))); }
                else if (w.Actor is NetActor) ready = w.Asked;
                if (!ready || now < w.Next) continue; if (w.Ready == 0f) w.Ready = now;
                if (Deploy(w.Actor, false, now - w.Ready)) { _waiting.RemoveAt(i); continue; }
                w.Next = Rules.Teams ? now + 0.15f : now - w.Ready > 0.45f ? now : now + 0.05f; if (w.Actor.IsLocalPlayer) _wantSpawn = true; _waiting[i] = w;
            }
            var killY = MapInfo.Current.killY; foreach (var a in Everyone) if (a.IsAlive && a.transform.position.y < killY) a.ApplyDamage(new DamageInfo { Amount = 1e5f, Type = DamageType.World, Attacker = null, Direction = Vector3.down });
            if (Rules.Decided || _timed && _timer <= 0f) Finish();
        }

        /// <summary>The player on this Mac is dead: the kill cam, which one press ends. Not in the first moment, when the finger may still be firing.</summary>
        void Watch(Actor me, float gone)
        {
            if (HudState.SkipAt > Time.time - gone + 0.6f && !_wantSpawn) { _wantSpawn = true; _replay.Stop(); } if (gone > 0.35f && gone < 1.2f && !_replay.Playing && !_wantSpawn) _replay.KillCam(me); HudState.RespawnIn = Mathf.Max(0f, RespawnSeconds - gone, _replay.Left);
        }

        /// <summary>Guest: dead and waiting. When it is time, or the player cannot wait, the host is asked for a place, again if it does not answer.</summary>
        void Wait()
        {
            if (_waiting.Count == 0) return; var w = _waiting[0]; var now = Time.time; var gone = now - w.Since; Watch(w.Actor, gone);
            if (UiState.MenuOpen || now < w.Next || (gone < RespawnSeconds || _replay.Left > 0.03f) && (gone < EarlyRespawnAfter || !_wantSpawn && !Bindings.Down("use"))) return; _wantSpawn = true; w.Next = now + 1.5f; _waiting[0] = w; Net.Want(true);
        }

        // ---------------------------------------------------------------- kills and the end
        void OnKilled(KillInfo k)
        {
            if (Guest) { Seen(k); return; }
            if (Phase != MatchPhase.Playing || k.Victim is GunshipActor) return;
            if (!Everyone.Contains(k.Victim)) return;
            _waiting.Add(new Waiting { Actor = k.Victim, Since = Time.time }); if (k.Victim.IsLocalPlayer) { HudState.LastDeath = k; HudState.RespawnIn = RespawnSeconds; _wantSpawn = false; }
            if (_finale >= 0f) return;
            Scavenge(k); Rules.OnKill(k); Medals.OnKill(k); Streaks.OnKill(k); _replay.Mark(k);
        }
        void Scavenge(in KillInfo k) { if (_scavenger && k.Killer && k.Killer.IsLocalPlayer && k.Killer.IsAlive && _player.CurrentWeapon) _player.AddAmmo(_player.CurrentWeapon.id, _player.CurrentWeapon.magSize); }
        /// <summary>Guest: a death the host has told about. Points and score come by themselves.</summary>
        void Seen(in KillInfo k)
        {
            if (Phase != MatchPhase.Playing || !Everyone.Contains(k.Victim)) return; if (k.Victim.IsLocalPlayer) { _waiting.Clear(); _waiting.Add(new Waiting { Actor = k.Victim, Since = Time.time }); HudState.LastDeath = k; HudState.RespawnIn = RespawnSeconds; HudState.StreakKills = 0; _wantSpawn = false; }
            if (_finale >= 0f) return; Scavenge(k); Medals.Count(k); _replay.Mark(k);
        }
        public void Score(Actor a, int points, string reason) { if (!a) return; a.Stats.Score += points; Earn(a, points, reason); Net?.Points(a, points, reason); }

        /// <summary>Ends the match now, for this team (or this actor when there are no teams).</summary>
        public void Win(Actor by) { if (Phase == MatchPhase.Playing && _finale < 0f) { _decided = by; Finish(); } }
        Actor _decided;
        void Finish()
        {
            var actor = _decided ? _decided : Rules.WinningActor; var team = _decided ? _decided.Team : Rules.Winner; Net?.Decide(team, actor); End(team, actor);
        }
        void End(Team team, Actor actor)
        {
            var human = Local.Actor; _finale = 0f; _finaleAt = Time.unscaledTime; _protectUntil = 0f;
            var draw = Rules.Teams && team == Team.None; var won = human && (Rules.Teams ? team == human.Team : actor == human);
            ResultTitle = draw ? "DRAW" : human ? won ? "VICTORY" : "DEFEAT" : Rules.Teams ? $"{team.ToString().ToUpperInvariant()} WINS" : $"{(actor ? actor.DisplayName.ToUpperInvariant() : "NOBODY")} WINS";
            _result = draw ? AnnounceKind.Info : won || !human ? AnnounceKind.Victory : AnnounceKind.Defeat; foreach (var a in Everyone) { if (a is NetActor n) n.EndProtection(); a.Invulnerable = true; if (a is BotActor b) b.Frozen = true; } if (_player != null) _player.SetFrozen(true);
            Streaks.Clear(); HudState.RespawnIn = 0f; Time.timeScale = 0.35f; GameEvents.Announce(ResultTitle, Rules.Name, _result);
        }
        AnnounceKind _result; float _finaleAt; bool _replayed;
        /// <summary>A beat of slow motion on the last kill, the replay of it, then the end screen.</summary>
        void Finale()
        {
            if (Time.timeScale == 0f) { _finaleAt += Time.unscaledDeltaTime; return; } // paused
            var t = Time.unscaledTime - _finaleAt; var fixedStep = Time.captureDeltaTime > 0f; if (fixedStep) { _finale += Time.captureDeltaTime; t = _finale; }
            if (t < 1.2f) return; if (!_replayed) { _replayed = true; Time.timeScale = 1f; _replay.FinalKill(); }
            if (_replay.Playing && t < 12f) return;
            _replay.Stop(); Time.timeScale = 1f; _timer = 0f; if (_result != AnnounceKind.Info) Services.Audio.Play2D(_result == AnnounceKind.Defeat ? Cues.Defeat : Cues.Victory); GameSettings.Save(); Enter(MatchPhase.Ended);
        }
    }
}
