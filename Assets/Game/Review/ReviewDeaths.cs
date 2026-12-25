using System.Collections;
using System.Runtime.Serialization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>Findings that were only followed on paper at first: what the dead leave behind, the kill cam, rebound streak keys, smoke that outlives its match.</summary>
    public class ReviewDeaths : Scenario
    {
        public override MatchConfig Config => new() { mode = GameMode.TeamDeathmatch, scene = "MP_Drydock", friendlyBots = 0, enemyBots = 3, scoreLimit = 0, timeLimit = 600 };
        static WaitForSeconds W(float s) => new(s);
        static void Hold() { foreach (var b in BotWorld.Instance.Bots) b.Frozen = true; }
        static BotActor Living(BotActor but = null) { foreach (var b in BotWorld.Instance.Bots) if (b.IsAlive && b != but) return b; return null; }
        static void Kill(Actor who, Actor by) { who.Invulnerable = false; who.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Bullet, Attacker = by, Weapon = WeaponCatalog.Get("ak"), Point = who.BodyCenter, Direction = Vector3.forward, Distance = 5f }); }
        static bool Seen(Renderer r) => r && r.enabled && r.gameObject.activeInHierarchy;

        static IEnumerator Begin(ScenarioRunner t, string what)
        {
            yield return t.Until(() => MultiplayerMatch.Current, 10f, what + " exists"); yield return W(0.3f); Match.Current.RequestSpawn(new Loadout()); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 15f, what + " is on");
            var p = (PlayerActor)Local.Player; p.Source = new ScriptedInput(); p.Command = default; Hold();
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            t.Expect(((Actor)FormatterServices.GetUninitializedObject(typeof(RangeDummy))).Skin != SurfaceType.Flesh, "a training dummy does not bleed");
            yield return Begin(t, "match"); var m = MultiplayerMatch.Current; var me = (Actor)Local.Player;

            // A corpse lies for nine seconds, thins out for one, and takes its gun along.
            var dead = Living(); var body = dead.GetComponentInChildren<SoldierVisual>(); var skin = body.GetComponentInChildren<SkinnedMeshRenderer>(true); var gun = body.Muzzle.GetComponentInParent<WorldWeapon>(); Kill(dead, me); var fell = Time.time; yield return null; yield return null;
            var dropped = gun && !gun.transform.IsChildOf(body.transform); while (Time.time - fell < 8.5f) { Hold(); yield return null; } var lies = Seen(skin) && gun && gun.gameObject.activeInHierarchy;
            var thin = 0; while (Time.time - fell < 10.6f) { if (Seen(skin) && skin.sharedMaterial.GetColor("_BaseColor").a is > 0.1f and < 0.9f) thin++; yield return null; }
            t.Expect(lies && dropped && thin > 30, $"the dead lie there, then thin out instead of popping away (there after 8.5 s {lies}, gun on the ground {dropped}, {thin} frames half gone)"); t.Expect(!Seen(skin) && !(gun && gun.gameObject.activeInHierarchy), $"and the gun goes with them (body {Seen(skin)}, gun {gun && gun.gameObject.activeInHierarchy})");

            // Somebody else dies right after the player: the kill cam still shows the player's own death, and the final replay does not wait for it.
            var killer = Living(); var other = Living(killer); Kill(me, killer); yield return null; yield return null; Kill(other, me); var replay = m.GetComponent<Replay>(); var cam = false; for (var i = 0; i < 90 && !cam; i++) { yield return null; cam = replay.Playing; }
            t.Expect(!me.IsAlive && !other.IsAlive && cam, $"the kill cam runs although somebody died after the player ({cam})"); var final = false; void Heard(AnnounceEvent e) => final |= e.Title == "FINAL KILL"; GameEvents.Announced += Heard; m.Win(killer); for (var i = 0; i < 240 && !final; i++) yield return null; GameEvents.Announced -= Heard;
            t.Expect(final && replay.Playing, $"the final replay takes over from a running kill cam (announced {final}, playing {replay.Playing})");

            // Smoke belongs to its match.
            var a = new Vector3(0, 60, 0); var z = a + Vector3.forward * 12f; SmokeVolumes.Add((a + z) * 0.5f, 4f, 300f); yield return W(1.2f); var hid = SmokeVolumes.Blocks(a, z); yield return ReviewAll.Load(GameSession.Restart); t.Expect(hid && !SmokeVolumes.Blocks(a, z), $"smoke does not hide anybody in the next match (hid {hid}, now {SmokeVolumes.Blocks(a, z)})");

            // Streak keys: any key can be bound, and the scope's zoom button calls nothing.
            yield return Begin(t, "next match"); me = (Actor)Local.Player; var s = MultiplayerMatch.Current.Streaks; ReviewMenu.Listen(); var keys = InputSystem.AddDevice<Keyboard>(); keys.MakeCurrent();
            IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null; yield return null; }
            var bound = false; Bindings.Current.StartRebind("streak1", false, ok => bound = ok); yield return null; yield return null; yield return Tap(Key.UpArrow); var name = Bindings.Key("streak1", "?"); s.Grant(me, 0); yield return null; var used = s.Used[0]; yield return Tap(Key.UpArrow);
            t.Expect(bound && s.Used[0] == used + 1, $"a killstreak works on a key that has a name (bound {bound} to {name}, called {s.Used[0] - used} times)"); Bindings.Current.ResetAll(); InputSystem.RemoveDevice(keys);
            var pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent(); s.Grant(me, 0); yield return null; used = s.Used[0]; InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadLeft)); yield return null; yield return null; InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null; yield return null;
            t.Expect(s.Used[0] == used, $"the button that zooms the scope calls no killstreak ({s.Used[0] - used})"); InputSystem.RemoveDevice(pad);
        }
    }
}
