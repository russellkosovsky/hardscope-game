using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Reel H: HUD and menus, all of it with the HUD on top. How reels work: docs/REVIEW_REEL.md
    /// H01-02 Outpost with a sniper rifle and its flags, H03-06 and H17-18 Drydock with bots that stand still, H07 a flag, H08 and H19 the end, H09 and H20-21 Zombies, H10-16 and H22-23 the menus.</summary>
    public class ReelH : Scenario
    {
        public override string Scene => "Dev_Range";
        static WaitForSeconds W(float s) => new(s); static bool Any(ScenarioRunner t, params string[] n) => n.Any(t.Wants); static Vector3 V(float x, float y, float z) => new(x, y, z);
        PlayerActor _p; ScriptedInput _h; float _yaw, _pitch; static readonly Vector3 Plaza = V(-0.6f, 0.05f, -11.9f);

        public override IEnumerator Run(ScenarioRunner t)
        {
            InputHints.Forced = Device.Trackpad; if (t.Wants("H01")) yield return Marksman(t); if (t.Wants("H02")) yield return Flags(t);
            if (Any(t, "H03", "H04", "H05", "H06", "H17", "H18")) yield return Fight(t);
            if (t.Wants("H07")) yield return Flag(t); if (Any(t, "H08", "H19")) yield return End(t); if (Any(t, "H09", "H20", "H21")) yield return Undead(t); if (Any(t, "H10", "H11", "H12", "H13", "H14", "H15", "H16", "H22", "H23")) yield return Menus(t);
        }

        /// <summary>Can a man stand there, on level ground and in plain sight of these eyes?</summary>
        static bool Stands(Vector3 eye, Vector3 at, out Vector3 feet)
        {
            feet = at; if (!Physics.Raycast(at + Vector3.up * 1.7f, Vector3.down, out var h, 3, Layers.MoveMask, QueryTriggerInteraction.Ignore) || h.normal.y < 0.96f || Mathf.Abs(h.point.y - eye.y + 1.65f) > 0.8f || Physics.CheckCapsule(h.point + Vector3.up * 0.5f, h.point + Vector3.up * 1.5f, 0.35f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) return false;
            feet = h.point; return !Physics.Linecast(eye, feet + Vector3.up * 1.65f, Layers.SightMask, QueryTriggerInteraction.Ignore) && !Physics.Linecast(eye, feet + Vector3.up * 0.6f, Layers.SightMask, QueryTriggerInteraction.Ignore);
        }
        /// <summary>For each wish (metres ahead, degrees to the side) the nearest place that is free and in sight, no two of them in one line: a bullet of the Longbow goes through.</summary>
        Vector3[] Ahead(params (float far, float side)[] wish)
        {
            var free = new System.Collections.Generic.List<(float far, float side, Vector3 at)>(); for (var side = -16f; side <= 16; side += 1.5f) for (var far = 12f; far < 32; far++) if (Stands(_p.EyePosition, _p.transform.position + Quaternion.Euler(0, _yaw + side, 0) * Vector3.forward * far, out var at)) free.Add((far, side, at));
            var got = new System.Collections.Generic.List<(float far, float side, Vector3 at)>(); foreach (var w in wish) got.Add(free.Where(f => got.All(g => Mathf.Abs(g.side - f.side) > 4)).OrderBy(f => Mathf.Abs(f.far - w.far) + Mathf.Abs(f.side - w.side)).DefaultIfEmpty((w.far, w.side, _p.transform.position)).First()); return got.Select(g => g.at).ToArray();
        }
        /// <summary>Whoever comes back from the dead during a film stands still too: a new life thaws him.</summary>
        static IEnumerator Hush(FilmClip film) { while (!film.Done) { Still(); yield return null; } }
        /// <summary>Scope up, one shot, scope down: the way a quickscope is played.</summary>
        IEnumerator Snipe(Func<Vector3> at, float turn = 0.34f) { _h.Ads = true; yield return Turn(at, turn); for (var until = Time.time + 1; HudState.AdsProgress < 0.995f && Time.time < until;) yield return null; yield return Turn(at, 0.04f); yield return Fire(0.05f); yield return W(0.12f); _h.Ads = false; yield return W(1.05f); }

        IEnumerator Marksman(ScenarioRunner t)
        {
            yield return Into(t, new MatchConfig { scene = "MP_Outpost", friendlyBots = 5, enemyBots = 6, scoreLimit = 75 }, new Loadout { primary = "longbow", secondary = "p9" }, V(14, 0.2f, 5), 285); if (_p == null) yield break;
            Still(); var behind = 0; foreach (var b in BotWorld.Instance.Bots) if (b.IsAlive) b.Motor.Place(_p.transform.position - Quaternion.Euler(0, _yaw, 0) * new Vector3(behind++ * 1.2f - 6, 0, 8)); Physics.SyncTransforms(); // nobody in the picture who has no part in it
            var first = BotWorld.Instance.Bots.Last(b => b.IsAlive && b.IsHostileTo(_p)); first.Invulnerable = false; first.ApplyDamage(new DamageInfo { Amount = 900, Attacker = BotWorld.Instance.Bots.First(b => !b.IsHostileTo(_p)), Type = DamageType.Bullet, Zone = HitZone.Chest, Point = first.BodyCenter, Direction = Vector3.forward }); yield return W(3.5f); // somebody else draws first blood
            var f = Line(Ahead((17, -5), (20, 2), (24, 9))); var kills = 0; void Count(KillInfo k) { if (k.Killer == _p) kills++; } GameEvents.ActorKilled += Count; foreach (var b in f) b.ResetHealth(60); f[0].ResetHealth(400); yield return Turn(() => f[0].BodyCenter + Vector3.up * 0.5f, 0.2f); yield return W(1.2f); var film = t.Film("H01", "Hits, a headshot, medals, then you are hurt", 9.5f, hud: true, look: "Is everything readable at a glance, and is anything in the way of the target?"); t.StartCoroutine(Hush(film));
            yield return W(0.5f); yield return Snipe(() => f[0].BodyCenter); f[0].ResetHealth(60); foreach (var b in f) yield return Snipe(() => b.EyePosition); GameEvents.ActorKilled -= Count; t.Expect(kills == 3, $"H01: three of them fall ({kills})"); yield return W(0.5f);
            _p.Invulnerable = false; var by = BotWorld.Instance.Bots.Where(b => b.IsAlive && b.IsHostileTo(_p)).Take(2).ToArray(); if (by.Length > 1) { by[0].Motor.Place(_p.transform.position + _p.transform.right * 9); by[1].Motor.Place(_p.transform.position - _p.transform.right * 9); Hurt(by[0], 45); yield return W(0.8f); Hurt(by[1], 38); } yield return film; _p.Invulnerable = true;
        }
        IEnumerator Flags(ScenarioRunner t)
        {
            yield return Into(t, new MatchConfig { scene = "MP_Outpost", mode = GameMode.Domination, friendlyBots = 5, enemyBots = 6, scoreLimit = 200 }, new Loadout { primary = "carbine", secondary = "p9" }, V(-11.2f, 0.05f, -9.6f), 60); if (_p == null) yield break; Still(false);
            yield return t.Until(() => Match.Current.ScoreOf(Team.Alpha) + Match.Current.ScoreOf(Team.Bravo) > 60 && Match.Current.Objectives.Select(o => o.Owner).Distinct().Count() > 1, 90, "H02: both sides have a flag"); Still(); yield return t.Until(() => _p.IsAlive, 10, "alive for the flags"); _p.Teleport(V(-11.2f, 0.05f, -9.6f), 60); _p.View.SetAim(60, 0); yield return W(3.5f); yield return t.Still("H02", "Domination: flags, score, map", hud: true, look: "Do you see at once which flag is yours?");
        }

        /// <summary>A real match with the real player in it, moved to a place of our choice.</summary>
        IEnumerator Into(ScenarioRunner t, MatchConfig c, Loadout l, Vector3 feet, float yaw)
        {
            UnityEngine.Random.InitState(7); GameSession.Config = c; yield return SceneManager.LoadSceneAsync(c.scene); yield return W(0.5f); Match.Current?.RequestSpawn(l); yield return t.Until(() => Match.Current is { Phase: MatchPhase.Playing } && Local.Player != null && Local.Actor && Local.Actor.IsAlive, 30, c.mode + " plays"); if (Local.Player == null) yield break;
            _p = (PlayerActor)Local.Player; _p.Source = _h = new ScriptedInput(); _p.Invulnerable = true; if (feet != default) { _p.Teleport(feet, yaw); _yaw = yaw; _pitch = 0; _p.View.SetAim(yaw, 0); } Still(); yield return W(2.5f);
        }
        static void Still(bool still = true) { if (BotWorld.Instance) foreach (var b in BotWorld.Instance.Bots) b.Frozen = still; }
        BotActor[] Line(params Vector3[] at)
        {
            Still(); var foes = BotWorld.Instance.Bots.Where(b => b.IsAlive && b.IsHostileTo(_p)).Take(at.Length).ToArray();
            for (var i = 0; i < foes.Length; i++) { foes[i].Motor.Place(at[i]); foes[i].Aim.Reset(Quaternion.LookRotation(_p.transform.position - at[i]).eulerAngles.y); foes[i].Invulnerable = false; foes[i].ResetHealth(100); } Physics.SyncTransforms(); return foes;
        }
        IEnumerator Turn(Func<Vector3> at, float seconds)
        {
            var (y0, p0) = (_yaw, _pitch); for (var f = 0f; f < 1f;) { f = Mathf.Min(1, f + Time.deltaTime / seconds); var to = at() - _p.EyePosition; var k = Mathf.SmoothStep(0, 1, f); _yaw = Mathf.LerpAngle(y0, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, k); _pitch = Mathf.Lerp(p0, Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, k); _p.View.SetAim(_yaw, _pitch); yield return null; }
        }
        /// <summary>Aims at somebody and fires until they fall, four bursts at most.</summary>
        IEnumerator Shoot(BotActor who, Func<Vector3> at, float burst) { for (var i = 0; i < 4 && who.IsAlive; i++) { yield return Turn(at, i == 0 ? 0.42f : 0.12f); yield return W(0.08f); yield return Fire(burst); yield return W(0.22f); } }
        IEnumerator Fire(float seconds) { _h.Fire = true; yield return W(seconds); _h.Fire = false; }
        void Hurt(Actor by, float amount) { var way = (_p.EyePosition - by.EyePosition).normalized; _p.ApplyDamage(new DamageInfo { Amount = amount, Attacker = by, Weapon = by.CurrentWeapon, Type = DamageType.Bullet, Zone = HitZone.Chest, Distance = Vector3.Distance(_p.EyePosition, by.EyePosition), Point = _p.EyePosition - way * 0.2f, Direction = way, Force = 20 }); }

        IEnumerator Fight(ScenarioRunner t)
        {
            yield return Into(t, new MatchConfig { scene = "MP_Drydock", friendlyBots = 5, enemyBots = 6, scoreLimit = 75 }, new Loadout { primary = "carbine", secondary = "p9" }, Plaza, 4); if (_p == null) yield break;
            if (t.Wants("H03"))
            {
                var f = Line(V(-2.6f, 0, 0), V(2.2f, 0, 1.5f), V(-1, 0, -2.8f)); yield return W(0.6f); var film = t.Film("H03", "Hit, kill, headshot, triple kill", 8, hud: true, look: "Do you feel every hit and every kill?"); yield return W(0.4f); _h.Ads = true; yield return Shoot(f[0], () => f[0].BodyCenter, 0.5f);
                foreach (var b in f.Skip(1)) { b.ResetHealth(40); yield return Shoot(b, () => b.EyePosition, 0.16f); } t.Expect(f.All(b => !b.IsAlive), "H03: three of them fall"); yield return W(0.8f); _h.Ads = false; yield return film;
            }
            if (t.Wants("H04"))
            {
                yield return W(4); Line(V(-3.4f, 0, 5), V(2.6f, 0, 6), V(0.5f, 0, 8)); yield return W(0.5f); var film = t.Film("H04", "Earning a mortar strike and calling it", 12, hud: true, look: "Is it clear what you got and how to use it?"); yield return W(0.5f); MultiplayerMatch.Current.Streaks.Grant(_p, 1); yield return W(1.6f); yield return Turn(() => V(0, 0.2f, 5), 0.5f); yield return W(0.4f); MultiplayerMatch.Current.Streaks.Use(_p, 1, null); yield return film;
            }
            if (t.Wants("H05"))
            {
                yield return W(5); var f = Line(V(8, 0, -11), V(-8, 0, -10), V(0, 0, -20)); yield return Turn(() => V(0, 1.6f, 6), 0.2f); yield return W(0.4f); _p.Invulnerable = false; var film = t.Film("H05", "Shot at from the right, the left and behind, down to your last health", 10, hud: true, look: "Do you know where it comes from? Is the red too much?");
                yield return W(0.6f); Hurt(f[0], 30); yield return W(0.9f); Hurt(f[1], 30); yield return W(0.9f); Hurt(f[2], 28); yield return film; _p.Invulnerable = true;
            }
            if (t.Wants("H17")) { Still(false); yield return W(12); Still(); var h = MenuHost.I; h.Open<PauseMenu>(); h.Pause(true); yield return MenuGallery.Wait(0.6f); yield return t.Still("H17", "Pause", hud: true); h.Back(); yield return W(0.3f); }
            if (t.Wants("H18")) { Still(false); yield return W(45); Still(); yield return W(0.5f); UiRoot.I.Board.Forced = true; yield return MenuGallery.Wait(0.5f); yield return t.Still("H18", "Scoreboard in the middle of a match", hud: true, look: "Do you find yourself at once?"); UiRoot.I.Board.Forced = false; }
            if (t.Wants("H06"))
            {
                yield return t.Until(() => _p.IsAlive, 10, "alive for the death"); _p.Teleport(Plaza, 4); _p.View.SetAim(4, 0); var f = Line(V(1.4f, 0, 6)); yield return W(1.5f); _p.Invulnerable = false; var film = t.Film("H06", "Death, kill cam and back in the fight", 0, hud: true, look: "Do you understand how you died?"); yield return W(1); Hurt(f[0], 900); yield return W(1);
                for (var until = Time.time + 14; Time.time < until && !_p.IsAlive;) yield return null; yield return W(1.8f); film.Cut(); yield return film;
            }
        }

        IEnumerator Flag(ScenarioRunner t)
        {
            yield return Into(t, new MatchConfig { scene = "MP_Drydock", mode = GameMode.Domination, friendlyBots = 5, enemyBots = 6, scoreLimit = 200 }, new Loadout { primary = "ak", secondary = "p9" }, Plaza, 0); if (_p == null) yield break;
            var film = t.Film("H07", "Taking flag B", 0, hud: true, look: "Do you see how long it still takes?"); _h.Move = Vector2.up; for (var end = Time.time + 4; _p.transform.position.z < -9.4f && Time.time < end;) yield return null; _h.Move = Vector2.zero; var b = Match.Current.Objectives.OrderBy(o => (o.Position - _p.transform.position).sqrMagnitude).First(); yield return Turn(() => b.Position + new Vector3(0.5f, 2.3f, 0), 0.5f); var until = Time.time + 14; while (b.Owner != _p.Team && Time.time < until) yield return null; t.Expect(b.Owner == _p.Team, "H07: the flag was taken on film"); yield return W(2); film.Cut(); yield return film;
        }

        IEnumerator End(ScenarioRunner t)
        {
            yield return Into(t, new MatchConfig { scene = "MP_Drydock", friendlyBots = 5, enemyBots = 6, scoreLimit = 12 }, new Loadout { primary = "carbine", secondary = "p9" }, Plaza, 4); if (_p == null) yield break; Still(false); yield return t.Until(() => Mathf.Max(Match.Current.ScoreOf(Team.Alpha), Match.Current.ScoreOf(Team.Bravo)) >= 9 || Match.Current.Phase == MatchPhase.Ended, 120, "H08: the match is nearly over"); Still(); var left = Match.Current.ScoreLimit - Match.Current.ScoreOf(Team.Alpha);
            for (var i = 0; i < left - 1; i++) { var x = BotWorld.Instance.Bots.FirstOrDefault(b => b.IsAlive && b.IsHostileTo(_p)); if (!x) { yield return W(4); x = BotWorld.Instance.Bots.FirstOrDefault(b => b.IsAlive && b.IsHostileTo(_p)); if (!x) break; } Kill(x); yield return W(0.4f); }
            yield return t.Until(() => _p.IsAlive, 10, "alive for the end"); _p.Teleport(Plaza, 4); _p.View.SetAim(4, 0); yield return W(4.5f); var f = Line(V(-0.8f, 0, 2)); if (f.Length == 0) { t.Fail("H08: nobody left to shoot"); yield break; } yield return W(0.8f);
            var film = t.Film("H08", "The last kill, the result and the scoreboard", 12, hud: true, look: "Does winning feel like winning?"); yield return W(0.4f); _h.Ads = true; yield return Turn(() => f[0].BodyCenter, 0.4f); yield return Fire(0.7f); yield return W(0.3f); if (Match.Current.Phase != MatchPhase.Ended) Kill(f[0]); yield return film; t.Expect(Match.Current.Phase == MatchPhase.Ended, "H08: the match ended on film"); yield return new WaitForSecondsRealtime(1); yield return MenuGallery.Wait(2); yield return t.Still("H19", "End screen after a victory", hud: true); MenuHost.I.CloseAll(); Time.timeScale = 1;
        }
        void Kill(BotActor b) { b.Invulnerable = false; b.ApplyDamage(new DamageInfo { Amount = 900, Attacker = _p, Weapon = _p.CurrentWeapon, Type = DamageType.Bullet, Zone = HitZone.Chest, Distance = 14, Point = b.BodyCenter, Direction = (b.BodyCenter - _p.EyePosition).normalized, Force = 40 }); }

        IEnumerator Undead(ScenarioRunner t)
        {
            yield return Into(t, new MatchConfig { scene = "ZM_Blackridge", mode = GameMode.Zombies }, null, default, 0); if (_p == null) yield break; var mode = (MonoBehaviour)Match.Current; Actor Near() => Actor.All.Where(a => a.IsAlive && a != _p && a.IsHostileTo(_p)).OrderBy(a => (a.transform.position - _p.transform.position).sqrMagnitude).FirstOrDefault();
            bool Sees(Vector3 at) => !Physics.Linecast(_p.EyePosition, at, Layers.SightMask, QueryTriggerInteraction.Ignore); Actor Seen() { var z = Near(); return z && Sees(z.EyePosition) && Vector3.Distance(z.transform.position, _p.transform.position) < 4.8f ? z : null; }
            var buy = MapMarker.Find(MarkerType.ZmWallBuy).Select(m => m.transform).Where(m => Sees(m.position + m.forward * 0.3f)).OrderBy(m => (m.position - _p.transform.position).sqrMagnitude).FirstOrDefault(); if (!buy) { t.Fail("H09: no gun on a wall of the first room"); yield break; } var stand = buy.position + buy.forward * 1.15f; if (Physics.Raycast(stand, Vector3.down, out var h, 3, Layers.MoveMask, QueryTriggerInteraction.Ignore)) stand.y = h.point.y + 0.05f;
            _yaw = Quaternion.LookRotation(buy.forward).eulerAngles.y; _pitch = 0; _p.Teleport(stand, _yaw); _p.View.SetAim(_yaw, 0); mode.SendMessage("Refund", 1500); yield return t.Until(() => Seen(), 120, "H09: somebody comes into the room"); var foe = Seen(); if (!foe) yield break; yield return Turn(() => foe.EyePosition, 0.3f);
            if (t.Wants("H21")) yield return t.Still("H21", "Zombies: round, points, ammunition", hud: true, look: "Do you see at once what you can afford?");
            if (t.Wants("H09"))
            {
                var film = t.Film("H09", "Zombies: shots for points, a gun off the wall, the next round", 15, hud: true, look: "Do you see your points go up and down?"); yield return W(0.3f); _h.Ads = true;
                for (var until = Time.time + 4; Time.time < until && foe && foe.IsAlive;) { yield return Turn(() => foe.EyePosition, 0.15f); yield return Fire(0.06f); yield return W(0.2f); }
                t.Expect(!foe || !foe.IsAlive, "H09: one of them falls"); yield return W(0.5f); _h.Ads = false; mode.SendMessage("SkipTo", 2); yield return Turn(() => buy.position, 0.6f); _h.Use = true; yield return W(0.9f); _h.Use = false; yield return W(0.8f); yield return Turn(() => buy.position + buy.forward * 6, 0.8f); yield return film;
            }
            if (t.Wants("H20")) { _p.Invulnerable = false; yield return W(1); foe = Near() ? Near() : _p; for (var i = 0; i < 5 && _p.IsAlive; i++) { _p.ApplyDamage(new DamageInfo { Amount = 900, Attacker = foe, Type = DamageType.Melee, Zone = HitZone.Chest, Direction = Vector3.forward }); yield return W(0.3f); } yield return t.Until(() => Match.Current == null || Match.Current.Phase == MatchPhase.Ended, 12, "H20: game over"); yield return W(4); yield return MenuGallery.Wait(3); yield return t.Still("H20", "End screen of a Zombies game", hud: true); MenuHost.I.CloseAll(); Time.timeScale = 1; }
            HudState.Clear();
        }

        static IEnumerator Steps(int n, MoveDirection d, float pause) { for (var i = 0; i < n; i++) { MenuGallery.Move(d); yield return MenuGallery.Wait(pause); } }
        IEnumerator Menus(ScenarioRunner t)
        {
            Match.Current = null; Local.Player = null; Local.View = null; HudState.Clear(); GameSession.Config = new MatchConfig(); GameSettings.Data.xp = 5200; yield return SceneManager.LoadSceneAsync(GameSession.MenuScene); yield return W(1); var h = MenuHost.I; h.CloseAll(); var first = h.Page<MainMenu>(); first.Forget(); GameSettings.Data.trackpadIntroDone = false; h.Open<MainMenu>(); yield return MenuGallery.Wait(0.5f); first.Begin(); yield return MenuGallery.Wait(1);
            if (h.Showing<IntroOffer>()) { yield return t.Still("H23", "The very first start: an offer to practise", hud: true, look: "Would you press it?"); h.Back(); yield return MenuGallery.Wait(0.8f); } GameSettings.Data.trackpadIntroDone = true; t.Expect(h.Showing<MainMenu>(), "H13: the main menu is on top");
            yield return t.Still("H13", "Main menu", hud: true, look: "Does it make you want to play?");
            if (t.Wants("H14")) { h.Open<PlayScreen>(); yield return MenuGallery.Wait(0.8f); yield return t.Still("H14", "Choosing map and mode", hud: true); h.Back(); yield return MenuGallery.Wait(0.4f); }
            if (Any(t, "H11", "H15"))
            {
                h.Open<ClassEditor>(); yield return MenuGallery.Wait(1.4f); yield return t.Still("H15", "Class editor", hud: true, look: "Do you understand it without help?");
                if (t.Wants("H11")) { var film = t.Film("H11", "Choosing a class", 9, hud: true, look: "Quick enough? Anything in the way?"); yield return MenuGallery.Wait(0.5f); yield return Steps(2, MoveDirection.Right, 0.7f); yield return Steps(1, MoveDirection.Down, 0.8f); yield return Steps(3, MoveDirection.Right, 0.8f); yield return Steps(2, MoveDirection.Down, 0.7f); yield return film; } h.Back(); yield return MenuGallery.Wait(0.4f);
            }
            if (Any(t, "H12", "H16"))
            {
                Haptics.SystemClick ??= new MenuGallery.PretendClick(); var from = 0f; var (force, calibrate, scheme) = (MenuHooks.TrackpadForce, MenuHooks.TrackpadCalibrate, GameSettings.Data.trackpadScheme); MenuHooks.TrackpadCalibrate ??= done => done(); GameSettings.Data.trackpadScheme = TrackpadScheme.Squeeze; MenuHooks.TrackpadForce = () => { var x = from > 0 ? Mathf.Repeat(Time.time - from, 2.4f) : 1.1f; return new Vector2(x < 1.2f ? 0.08f + 0.72f * Mathf.Sin(x / 1.2f * Mathf.PI) : 0.08f, 0.45f); };
                h.Page<SettingsScreen>().Forget(); h.Open<SettingsScreen>(); yield return MenuGallery.Wait(1); h.Page<SettingsScreen>().Go("Trackpad", true); yield return MenuGallery.Wait(0.8f); yield return t.Still("H16", "Settings: the trackpad", hud: true, look: "Do you understand it without help?");
                if (t.Wants("H12")) { from = Time.time; h.Page<SettingsScreen>().ScrollTo(330); var film = t.Film("H12", "Trackpad settings: the gauge follows your finger", 8, hud: true, look: "Does the gauge explain the trigger?"); yield return film; } (MenuHooks.TrackpadForce, MenuHooks.TrackpadCalibrate) = (force, calibrate); GameSettings.Data.trackpadScheme = scheme; h.Back(); yield return MenuGallery.Wait(0.4f);
            }
            if (!Any(t, "H10", "H22")) yield break; LoadingCard.Install(); var c = Play.Last; c.mode = GameMode.TeamDeathmatch; c.scene = "MP_Outpost"; c.friendlyBots = 5; c.enemyBots = 6; c.scoreLimit = 75;
            var way = t.Wants("H10") ? t.Film("H10", "From the main menu into the match", 0, hud: true, look: "Is it quick and calm enough?") : null; yield return MenuGallery.Wait(0.8f); h.Open<PlayScreen>(); yield return MenuGallery.Wait(1.2f); MenuGallery.Press(); yield return MenuGallery.Loaded(); yield return t.Until(() => h.Showing<ClassPicker>(), 15, "H10: the class picker opens"); yield return MenuGallery.Wait(1.2f);
            if (t.Wants("H22")) yield return t.Still("H22", "Choosing a class before the match", hud: true); MenuGallery.Press(); if (way != null) { yield return t.Until(() => Match.Current is { Phase: MatchPhase.Playing }, 15, "H10: the match starts"); yield return W(2); way.Cut(); yield return way; }
        }
    }
}
