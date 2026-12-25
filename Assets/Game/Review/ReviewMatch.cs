using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>Regressions found by reading the multiplayer, bot and menu code.</summary>
    public class ReviewMatch : Scenario
    {
        static MatchConfig Plan(GameMode mode) => new() { mode = mode, scene = "MP_Drydock", friendlyBots = 0, enemyBots = 5, scoreLimit = 0, timeLimit = 600 };
        public override MatchConfig Config => Plan(GameMode.GunGame);
        static WaitForSeconds W(float s) => new(s);
        PlayerActor _p; ScriptedInput _h;

        IEnumerator Begin(ScenarioRunner t, string what)
        {
            yield return t.Until(() => MultiplayerMatch.Current, 10f, what + " exists"); yield return W(0.3f); Match.Current.RequestSpawn(new Loadout()); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 15f, what + " is on"); _p = (PlayerActor)Local.Player; _p.Source = _h = new ScriptedInput(); _p.Command = default;
            foreach (var b in BotWorld.Instance.Bots) b.Frozen = true; _p.Invulnerable = false;
        }

        /// <summary>Somewhere to stand in plain view, straight ahead if possible. The first spawn on Drydock looks at a parked car: the walkable ground nearest to that can be behind it.</summary>
        Vector3 InView(float metres)
        {
            var from = _p.transform.position; var eye = _p.EyePosition;
            for (var a = 0; a < 360; a += 20) if (NavMesh.SamplePosition(from + Quaternion.Euler(0, _p.View.AimYaw + a, 0) * Vector3.forward * metres, out var h, 0.5f, NavMesh.AllAreas) && BotSenses.Clear(eye, h.position + Vector3.up * 1.2f) && BotSenses.Clear(eye, h.position + Vector3.up * 0.7f)) return h.position;
            return from + _p.transform.forward * metres;
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            // Gun Game: the kill swaps the gun while the trigger is still being served.
            yield return Begin(t, "gun game"); var me = (Actor)_p; var frames = new List<int>(); GameEvents.ShotFired += e => { if (e.Shooter == me) frames.Add(Time.frameCount); };
            foreach (var id in new[] { "smg9", "ak", "lmg" })
            {
                MultiplayerMatch.Current.Rearm(me, id); yield return W(1.3f); BotActor b = null; foreach (var x in BotWorld.Instance.Bots) if (x.IsAlive) { b = x; break; } if (!b) { yield return W(3f); continue; }
                b.Frozen = true; b.Motor.Place(InView(3f)); b.Invulnerable = false; /* whoever has died comes back free to walk off */ b.ResetHealth(5f); yield return null; Physics.SyncTransforms(); var to = b.BodyCenter - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg); _h.Ads = true; yield return W(0.5f);
                frames.Clear(); var kill = -1; void Dead(KillInfo k) { if (k.Killer == me) kill = Time.frameCount; } GameEvents.ActorKilled += Dead; _h.Fire = true; for (var i = 0; i < 60 && kill < 0; i++) yield return null; yield return null; _h.Rest(); GameEvents.ActorKilled -= Dead; var n = 0; foreach (var f in frames) if (f == kill) n++;
                t.Expect(kill >= 0 && n == 1, $"gun game, {id}: the shot that kills is the only one in its frame ({n}, killed {kill >= 0})"); yield return W(0.3f);
            }

            // Free for all: your own gunship is on your side.
            yield return ReviewAll.Load(() => GameSession.Start(Plan(GameMode.FreeForAll))); yield return Begin(t, "free for all"); me = _p; MultiplayerMatch.Current.Streaks.Use(me, 2, null); yield return null; var ship = Object.FindAnyObjectByType<GunshipActor>(); t.Expect(ship && !me.IsHostileTo(ship) && !ship.IsHostileTo(me), "your gunship is not your enemy"); t.Expect(ship && ship.Skin != SurfaceType.Flesh, "and it does not bleed"); if (ship) Object.Destroy(ship.gameObject);

            // The button the HUD names for a streak is the one that calls it.
            ReviewMenu.Listen(); var pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent(); var s = MultiplayerMatch.Current.Streaks; var used = (int[])s.Used.Clone(); s.Grant(me, 0); s.Grant(me, 2); yield return null; var named = Bindings.Key("streak1", "?", true);
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadRight)); yield return null; yield return null; InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null; yield return null;
            t.Expect(named == "D-Pad Right" && s.Used[0] == used[0] + 1 && s.Used[2] == used[2], $"D-pad right calls Recon as the HUD says ({named}; Recon {s.Used[0] - used[0]}, gunship {s.Used[2] - used[2]})"); InputSystem.RemoveDevice(pad); foreach (var g in Object.FindObjectsByType<GunshipActor>(FindObjectsInactive.Exclude)) Object.Destroy(g.gameObject);

            // A blast tells a bot that it was hit, not where the thrower is.
            var bot = BotWorld.Instance.Bots.Find(b => b.IsAlive); bot.Invulnerable = false; bot.ResetHealth(1e6f); bot.Senses.Reset(); var far = me.transform.position; var contact = bot.Senses.Get(me); contact.Forget(); bot.ApplyDamage(new DamageInfo { Amount = 20, Type = DamageType.Explosion, Attacker = me, Point = bot.BodyCenter, Direction = Vector3.up, Distance = Vector3.Distance(far, bot.transform.position) });
            t.Expect(Time.time - contact.LastInfo > 1f || (contact.Position - bot.transform.position).magnitude < 8f, $"a grenade does not give its thrower away ({Vector3.Distance(far, bot.transform.position):0} m off, bot believes within {Vector3.Distance(contact.Position, far):0.0} m)");

            // The nuke shares its button on the pad with the scope's zoom.
            pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent(); named = Bindings.Key("streak4", "none", true); s.Grant(me, 3); var called = s.Used[3]; _p.GiveWeapon(WeaponCatalog.Get("longbow")); yield return W(1.2f); _h.Ads = true; yield return W(1f); var scoped = HudState.ScopeOverlay;
            IEnumerator Left() { InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadLeft)); yield return null; yield return null; InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null; yield return null; }
            yield return Left(); var inScope = s.Used[3] - called; _h.Rest(); yield return W(0.6f); yield return Left(); t.Expect(named == "D-Pad Left" && scoped && inScope == 0 && s.Used[3] == called + 1, $"the nuke has a button on the pad ({named}), which only zooms with a scope at the eye (scope {scoped}, called {inScope}) and calls without one ({s.Used[3] - called - inScope})"); InputSystem.RemoveDevice(pad);

            // Pause in the slow motion of the last kill, then start again.
            MultiplayerMatch.Current.Win(me); yield return null; yield return null; t.Log($"finale runs at {Time.timeScale:0.00}"); MenuHost.I.Open<PauseMenu>(); MenuHost.I.Pause(true); yield return new WaitForSecondsRealtime(0.2f); yield return ReviewAll.Load(GameSession.Restart); t.Expect(Mathf.Approximately(Time.timeScale, 1f), $"a match started from a pause in slow motion runs at full speed ({Time.timeScale:0.00})"); Time.timeScale = 1f;
            Census(t);
        }

        /// <summary>Is a blast's list of colliders long enough here, and does any wall get skipped because a bullet meets the same collider twice?</summary>
        public static void Census(ScenarioRunner t)
        {
            var tri = NavMesh.CalculateTriangulation().vertices; var most = 0; var at = Vector3.zero; var over = 0; var buf = new Collider[2048]; var mask = 1 << Layers.Hitbox | 1 << Layers.Default | 1 << Layers.Ragdoll | 1 << Layers.Debris; var step = Mathf.Max(1, tri.Length / 600); var tried = 0;
            for (var i = 0; i < tri.Length; i += step) { var n = Physics.OverlapSphereNonAlloc(tri[i] + Vector3.up * 0.15f, 9f, buf, mask, QueryTriggerInteraction.Ignore); tried++; if (n > 256) over++; if (n > most) { most = n; at = tri[i]; } }
            t.Expect(over == 0, $"every collider near a blast is considered: at most {most} within 9 m (at {at}), over 256 at {over} of {tried} spots");
            var twice = new Dictionary<string, int>(); var rays = 0; Random.InitState(3); var line = new RaycastHit[1024]; var longest = 0; var tooMany = 0;
            for (var i = 0; i < tri.Length; i += step) for (var k = 0; k < 24; k++)
            {
                var o = tri[i] + Vector3.up * 1.6f; var d = Quaternion.Euler(Random.Range(-6f, 6f), k * 15f, 0) * Vector3.forward; if (!Physics.Raycast(o, d, out var h, 120f, Layers.BulletMask, QueryTriggerInteraction.Ignore)) continue; rays++; var along = Physics.RaycastNonAlloc(o, d, line, 400f, Layers.BulletMask, QueryTriggerInteraction.Ignore); longest = Mathf.Max(longest, along); if (along > 64) tooMany++; var cost = Surface.Resistance(Surface.Of(h.collider)); if (float.IsInfinity(cost)) continue; var reach = 55f / cost * 0.01f;
                if (!h.collider.Raycast(new Ray(h.point + d * (reach + 0.01f), -d), out var exit, reach + 0.01f)) continue; if (h.collider.Raycast(new Ray(exit.point + d * 0.02f, d), out _, 100f)) { var name = h.collider.name; twice[name] = twice.TryGetValue(name, out var c) ? c + 1 : 1; }
            }
            t.Expect(tooMany == 0, $"a bullet's list of hits is long enough: at most {longest} on one line, over 64 on {tooMany} of {rays}");
            var all = 0; var text = ""; foreach (var (n, c) in twice) { all += c; if (text.Length < 400) text += $" {n} x{c}"; } t.Log($"bullets that pass one side of a collider and meet its other side: {all} of {rays}{text}");
        }
    }
}
