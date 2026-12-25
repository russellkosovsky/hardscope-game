using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>Attachments in the hands of bots, in numbers: who carries what and keeps it, what a minimap gives away of quiet and loud guns, how far bots hear them, and whether a silent kill tells the next bot where it came from.</summary>
    public class GearBots : Scenario
    {
        public override MatchConfig Config => Plan(GameMode.TeamDeathmatch, 0, 2, BotDifficulty.Regular, false);
        static MatchConfig Plan(GameMode mode, int friends, int foes, BotDifficulty level, bool watch) => new() { mode = mode, scene = ScenarioRunner.Arg("-hsScene", "MP_Drydock"), friendlyBots = friends, enemyBots = foes, difficulty = level, scoreLimit = 0, timeLimit = 0, spectate = watch, seed = 11 };
        static IEnumerator Load(MatchConfig c) { GameSession.Config = c; yield return SceneManager.LoadSceneAsync(c.scene); yield return null; while (Match.Current.Phase != MatchPhase.Playing) yield return null; }
        static List<BotActor> Bots => BotWorld.Instance.Bots;
        static GunSetup With(string muzzle, string sight = "", string magazine = "") => new() { muzzle = muzzle, sight = sight, magazine = magazine };
        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; Kits(); yield return t.Until(() => Match.Current != null, 10f, "a match"); yield return new WaitForSeconds(0.4f); Match.Current.RequestSpawn(new Loadout()); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 20f, "with a player in it"); if (Local.Player == null) yield break;
            _p = (PlayerActor)Local.Player; _p.Source = _h = new ScriptedInput();
            yield return Dots(); Ears(); yield return SilentKill(); yield return Keeps(); yield return Modes();
        }

        // ---------------------------------------------------------------- 1: who carries what
        void Kits()
        {
            var shares = new List<float>(); int wrong = 0, goldBelow = 0;
            foreach (BotDifficulty level in Enum.GetValues(typeof(BotDifficulty)))
            {
                int n = 0, any = 0, paint = 0, gold = 0; var liked = new Dictionary<BotStyle, Dictionary<string, int>>();
                for (var i = 0; i < 6000; i++)
                {
                    var style = BotKit.StyleFor(GameMode.TeamDeathmatch, i); var l = BotKit.For(style, level); n++; if (!liked.TryGetValue(style, out var count)) liked[style] = count = new();
                    foreach (var (id, on) in new[] { (l.primary, l.primaryGear), (l.secondary, l.secondaryGear) }) foreach (GearSlot s in Enum.GetValues(typeof(GearSlot))) if (on[s] != "") { if (Gear.On(WeaponCatalog.Get(id), on, s) == null) wrong++; if (id == l.primary) { count.TryGetValue(on[s], out var k); count[on[s]] = k + 1; } }
                    if (!l.primaryGear.Bare || !l.secondaryGear.Bare) any++; if (l.primaryGear.camo != "") paint++; if (l.primaryGear.camo == "gold") gold++;
                }
                shares.Add((float)any / n); if (level != BotDifficulty.Veteran) goldBelow += gold; string First(BotStyle s) => liked[s].OrderByDescending(x => x.Value).First().Key;
                _t.Log($"{level}: {(float)any / n:P0} with a part, {(float)paint / n:P0} painted, {(float)gold / n:P1} gold; first choice: " + string.Join(", ", liked.Keys.Select(s => $"{s} {First(s)}"))); _t.Expect(Mathf.Abs((float)paint / n - 1f / 3f) < 0.03f, $"{level}: one in three painted"); if (level == BotDifficulty.Veteran) _t.Expect((float)gold / n is > 0.005f and < 0.06f, "gold on a few veterans");
                _t.Expect(First(BotStyle.Flanker) == "suppressor" && First(BotStyle.Rusher) is "brake" or "extended" && First(BotStyle.Anchor) == "3x" && !liked[BotStyle.Sniper].ContainsKey("3x"), $"{level}: flankers quiet, rushers with brake or magazine, marksmen with the 3x");
            }
            _t.Expect(shares[0] < 0.25f && shares[1] is > 0.42f and < 0.58f && shares[3] > 0.6f && shares.Average() is > 0.42f and < 0.58f, $"about half with a part ({shares.Average():P0} over the four levels), recruits mostly bare"); _t.Expect(wrong == 0, "no part on a gun that does not take it"); _t.Expect(goldBelow == 0, "no gold below Veteran");
        }

        /// <summary>A whole fight: every bot comes back with what it had, and what it has is what it fires.</summary>
        IEnumerator Keeps()
        {
            yield return Load(Plan(GameMode.TeamDeathmatch, 6, 6, BotDifficulty.Veteran, true)); var first = new Dictionary<BotActor, string>(); int lives = 0, changed = 0, shots = 0, lies = 0, kills = 0, feed = 0; var alive = new HashSet<BotActor>(); string Say(BotActor b) => $"{b.Loadout.primary} {JsonUtility.ToJson(b.Loadout.primaryGear)} {b.Loadout.secondary} {JsonUtility.ToJson(b.Loadout.secondaryGear)}";
            void Shot(ShotEvent e) { shots++; if (e.Weapon.quiet == Radar.LeavesDot(e) || e.Shooter is BotActor b && e.Weapon != b.CurrentWeapon) lies++; } void Kill(KillInfo k) { if (k.Final.Type != DamageType.Bullet || k.Killer is not BotActor b || Streaks.Owns(k.Final.Weapon)) return; kills++; if (k.Final.Weapon == b.CurrentWeapon) feed++; }
            GameEvents.ShotFired += Shot; GameEvents.ActorKilled += Kill; var end = Time.time + 75f;
            while (Time.time < end) { foreach (var b in Bots) { if (!b.IsAlive) { alive.Remove(b); continue; } if (!alive.Add(b)) continue; lives++; var now = Say(b); if (!first.TryGetValue(b, out var was)) first[b] = now; else if (was != now) changed++; } yield return null; }
            GameEvents.ShotFired -= Shot; GameEvents.ActorKilled -= Kill; var parts = Bots.Count(b => !b.Loadout.primaryGear.Bare || !b.Loadout.secondaryGear.Bare); _t.Log("in the match: " + string.Join("; ", first.Select(x => $"{x.Key.Persona.Style} {x.Key.Loadout.primary} [{string.Join(" ", new[] { x.Key.Loadout.primaryGear.sight, x.Key.Loadout.primaryGear.muzzle, x.Key.Loadout.primaryGear.magazine, x.Key.Loadout.primaryGear.camo }.Where(s => s != ""))}]")));
            _t.Expect(lives > 20 && changed == 0, $"{lives} lives of {first.Count} bots, kit changed {changed} times; {parts} carry parts"); _t.Expect(shots > 100 && lies == 0, $"{shots} shots, quiet ones flagged quiet, all others leave a dot"); _t.Expect(kills > 5 && feed >= kills - 1, $"{feed} of {kills} kills name the gun with its parts"); yield return Dropped();
        }
        /// <summary>A dead bot's gun on the ground still has its parts, as far as somebody has made models of them.</summary>
        IEnumerator Dropped()
        {
            var b = Bots.First(x => x.IsAlive); b.Frozen = true; var gun = Gear.Fit(WeaponCatalog.Get("ak"), With("suppressor", "holo", "extended")); b.Gun.Equip(gun, null); yield return null; b.Invulnerable = false; b.ApplyDamage(new DamageInfo { Amount = 1e4f, Type = DamageType.Bullet, Point = b.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back, Zone = HitZone.Chest }); var at = b.transform.position; yield return new WaitForSeconds(0.3f);
            var fallen = UnityEngine.Object.FindObjectsByType<WorldWeapon>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(w => w.gameObject.layer == Layers.Debris).OrderBy(w => (w.transform.position - at).sqrMagnitude).FirstOrDefault(); if (!fallen) { _t.Fail("the dead bot dropped nothing"); yield break; } int made = 0, there = 0;
            foreach (GearSlot s in Enum.GetValues(typeof(GearSlot))) if (GearModels.Of(Gear.On(gun, gun.parts, s), gun) is { } model && model) { made++; if (fallen.GetComponentsInChildren<Transform>().Any(x => x.name == model.name)) there++; }
            _t.Expect(there == made, $"dropped gun carries {there} of the {made} parts that have a model");
        }

        /// <summary>Gun Game hands out guns as they come, Snipers Only leaves the scope alone.</summary>
        IEnumerator Modes()
        {
            yield return Load(Plan(GameMode.GunGame, 6, 6, BotDifficulty.Veteran, true)); yield return new WaitForSeconds(1f); _t.Expect(Bots.Count == 12 && Bots.All(b => b.Loadout.primaryGear.Bare && b.CurrentWeapon.parts == null), "Gun Game: twelve bare guns");
            yield return Load(Plan(GameMode.SnipersOnly, 6, 6, BotDifficulty.Veteran, true)); yield return new WaitForSeconds(1f); var own = Bots.Count(b => !b.Loadout.primaryGear.Bare); _t.Expect(Bots.Count == 12 && own > 0 && Bots.All(b => b.CurrentWeapon.IsSniper && b.CurrentWeapon.scopeOverlay && b.Loadout.primaryGear.sight == ""), $"Snipers Only: twelve scopes, {own} with muzzle or magazine");
        }

        // ---------------------------------------------------------------- 2: the minimap
        static int Red() => UnityEngine.Object.FindAnyObjectByType<MapBlips>().Blips.Count(b => !b.Arrow && b.C.a > 0.05f);
        IEnumerator Still(float s) { for (var end = Time.time + s; Time.time < end;) { _p.Invulnerable = true; foreach (var b in Bots) b.Frozen = true; yield return null; } }
        IEnumerator Fire(BotActor b, string muzzle) { b.Gun.Equip(Gear.Fit(WeaponCatalog.Get("ak"), With(muzzle)), null); for (var i = 0; i < 3; i++) { yield return Still(0.12f); b.Gun.Fire(Time.time); } yield return Still(0.1f); }
        IEnumerator Dots()
        {
            yield return Still(1.5f); var me = _p.transform.position; var near = BotWorld.Instance.Lanes.Concat(BotWorld.Instance.Covers).Select(s => s.Position).Where(s => (s - me).magnitude is > 6f and < 24f).OrderBy(s => (s - me).magnitude).ToList(); if (near.Count < 2) { _t.Fail("no two places near the player"); yield break; }
            Bots[0].Motor.Place(near[0]); Bots[1].Motor.Place(near[^1]); yield return Still(0.3f); _t.Expect(Red() == 0, "nobody fired: no dot"); yield return Fire(Bots[0], "suppressor"); _t.Expect(Red() == 0, $"a suppressed gun {(near[0] - me).magnitude:0} m away: no dot"); _t.Shot("map_1_quiet");
            yield return Fire(Bots[1], ""); _t.Expect(Red() == 1, $"a bare gun {(near[^1] - me).magnitude:0} m away: a dot"); _t.Shot("map_2_loud"); yield return Fire(Bots[0], "brake"); _t.Expect(Red() == 2, "and one with a brake"); yield return Still(2.6f); _t.Expect(Red() == 0, "gone after 2.4 s");
            yield return Fire(Bots[0], "suppressor"); var m = MultiplayerMatch.Current; m.Streaks.Grant(_p, 0); m.Streaks.Use(_p, 0, null); yield return Still(0.2f); _t.Expect(HudState.Recon && Red() == 2, $"a recon sweep shows both, quiet or not ({Red()})"); _t.Shot("map_3_recon");
        }

        // ---------------------------------------------------------------- 3: ears
        /// <summary>The farthest shot a bot takes notice of, fired away from it.</summary>
        static float Hears(BotActor b, Actor by, WeaponDef gun) { var far = 0f; for (var d = 1f; d < 200f; d += 0.5f) { b.Senses.Reset(); b.Senses.OnShot(new ShotEvent { Shooter = by, Weapon = gun, Origin = b.EyePosition + Vector3.forward * d, Direction = Vector3.forward, Flags = gun.quiet ? ShotFlags.Suppressed : ShotFlags.None }, Time.time); if (b.Senses.Get(by).LastInfo > 0f) far = d; } b.Senses.Reset(); return far; }
        void Ears()
        {
            var b = Bots[0]; var k = b.Skill.hearing; var bad = 0;
            foreach (var id in new[] { "carbine", "ak", "smg45", "smg9", "lmg", "longbow", "p9" })
            {
                var gun = WeaponCatalog.Get(id); float bare = Hears(b, _p, gun), brake = Hears(b, _p, Gear.Fit(gun, With("brake"))), quiet = Hears(b, _p, Gear.Fit(gun, With("suppressor"))); _t.Log($"{id}: a Regular bot hears it at {bare:0} m bare, {brake:0} m with a brake, {quiet:0} m suppressed");
                if (Mathf.Abs(bare - Mathf.Max(gun.loudness * k, Radar.Reach)) > 1f || Mathf.Abs(brake - gun.loudness * 1.25f * k) > 1f || Mathf.Abs(quiet - gun.loudness * 0.35f * k) > 1f) bad++;
            }
            _t.Expect(bad == 0, "ears as docs/GEAR.md says: 35 % of the distance suppressed, a quarter farther with a brake");

            // A bullet past the head, from beyond earshot: the way it came, not the place.
            var heard = new List<(float Turn, float Blur, float Off)>[] { new(), new() };
            for (var q = 0; q < 2; q++) for (var i = 0; i < 360; i++)
            {
                var dir = Quaternion.Euler(0, i, 0) * Vector3.forward; var from = b.EyePosition - dir * 45f; if (!BotSenses.Clear(from, b.EyePosition)) continue; b.Senses.Reset(); var gun = Gear.Fit(WeaponCatalog.Get("carbine"), With(q == 1 ? "suppressor" : "")); _p.transform.position = from + Vector3.down * 1.6f;
                b.Senses.OnShot(new ShotEvent { Shooter = _p, Weapon = gun, Origin = from + Vector3.up * 0.5f, Direction = dir, Flags = gun.quiet ? ShotFlags.Suppressed : ShotFlags.None }, Time.time); var c = b.Senses.Get(_p); if (c.LastInfo > 0f) heard[q].Add((Vector3.Angle(Flat(c.Position - b.transform.position), -dir), c.Blur, Flat(c.Position - from).magnitude));
            }
            b.Senses.Reset(); if (heard[0].Count == 0 || heard[1].Count == 0) { _t.Log("no open line of 45 m from where the bot stands: near misses not measured"); return; }
            for (var q = 0; q < 2; q++) _t.Log($"a {(q == 0 ? "loud" : "quiet")} bullet past the head from 45 m: {heard[q].Count} noticed, guess {heard[q].Average(x => x.Off):0} m from the truth, {heard[q].Average(x => x.Turn):0} degrees off, blur {heard[q].Average(x => x.Blur):0.0}");
            _t.Expect(heard[1].Average(x => x.Turn) < 45f && heard[1].Average(x => x.Off) > 2f * heard[0].Average(x => x.Off) && heard[1].All(x => x.Blur > 3f), "from a quiet gun it learns the way, not the place, and throws no grenade there");
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        /// <summary>Two bots 30 m apart, the player shoots one of them out of the other's sight. With a bare gun the other one knows where that came from, with a suppressor it does not.</summary>
        IEnumerator SilentKill()
        {
            var places = Scenes(6); _t.Expect(places.Count >= 3, $"{places.Count} places for two bots 30 m apart and a player only one of them could see"); var knew = new int[2]; var tried = new int[2]; var seen = 0; var turned = new List<float>[] { new(), new() };
            for (var q = 1; q >= 0; q--) foreach (var (me, foe, other) in places)   // quiet ones first: a loud shot from the same place would still be remembered
            {
                BotActor a = Bots[0], b = Bots[1]; for (var i = 0; i < 900 && !(a.IsAlive && b.IsAlive); i++) yield return Still(0.02f); if (!a.IsAlive || !b.IsAlive) { _t.Fail("a bot did not come back"); yield break; }
                _h.Rest(); _p.Spawn(me, 0, new Loadout { primary = "carbine", secondary = "p9", primaryGear = With(q == 1 ? "suppressor" : "") }); a.Motor.Place(foe); b.Motor.Place(other); b.Aim.Reset(Quaternion.LookRotation(Flat(other - me)).eulerAngles.y); yield return Still(1.2f); b.Senses.Reset(); b.Brain.Reset(); a.ResetHealth(100f); a.Invulnerable = false; Physics.SyncTransforms();
                void Aim() { var to = a.BodyCenter - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Atan2(to.y, Flat(to).magnitude) * Mathf.Rad2Deg); } _h.Ads = true; for (var i = 0; i < 30; i++) { Aim(); yield return Still(0.01f); } b.Frozen = false; BotWorld.Instance.CallOut(a, _p); var t0 = Time.time; var end = t0 + 5f; float sum = 0f, n = 0f; var c = b.Senses.Get(_p); var info = false; var sight = false; var dead = false;
                while (Time.time < end) { if (!dead && !a.IsAlive) { dead = true; end = Time.time + 2.8f; } _h.Fire = !dead; if (!dead) Aim(); _p.Invulnerable = true; b.Invulnerable = true; if (c.LastSeen > t0) { sight = true; break; } info |= c.LastInfo > t0; if (dead && end - Time.time < 1.5f) { sum += Vector3.Angle(Flat(b.AimDirection), Flat(_p.transform.position - b.transform.position)); n++; } yield return null; }
                _h.Rest(); if (!dead && !sight) { _t.Fail($"the first bot is still alive, {Vector3.Distance(me, foe):0} m away"); continue; } if (sight && !info) seen++; tried[q]++; if (info) knew[q]++; if (n > 0f) turned[q].Add(sum / n);
            }
            _t.Log($"where the other bot looks one to three seconds after the kill, degrees away from the player: bare {string.Join(" ", turned[0].Select(x => $"{x:0}"))}; suppressed {string.Join(" ", turned[1].Select(x => $"{x:0}"))}; it walked into the player's view by itself {seen} times");
            _t.Expect(tried[0] >= 3 && knew[0] == tried[0], $"bare gun: the other bot knew in {knew[0]} of {tried[0]} kills"); _t.Expect(tried[1] >= 3 && knew[1] == 0, $"suppressor: in {knew[1]} of {tried[1]}");
        }
        static List<(Vector3, Vector3, Vector3)> Scenes(int want)
        {
            var all = BotWorld.Instance.Lanes.Concat(BotWorld.Instance.Covers).Concat(BotWorld.Instance.Perches).Select(s => s.Position).OrderBy(_ => Random.value).ToList(); var found = new List<(Vector3, Vector3, Vector3)>(); bool Open(Vector3 a, Vector3 b, float h) => BotSenses.Clear(a + Vector3.up * 1.6f, b + Vector3.up * h);
            foreach (var a in all) { if (found.Count >= want) break; foreach (var b in all) { if (Vector3.Distance(a, b) is < 27f or > 33f) continue; var hit = false; foreach (var p in all) { if (Vector3.Distance(p, a) is < 8f or > 24f || Vector3.Distance(p, b) is < 20f or > 36f || !Open(p, a, 1.1f) || !Open(p, a, 1.5f) || !Open(p, a, 0.6f) || Open(p, b, 1.6f) || Open(p, b, 0.8f)) continue; found.Add((p, a, b)); hit = true; break; } if (hit) break; } }
            return found;
        }
    }
}
