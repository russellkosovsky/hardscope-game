using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>The real player shoots their way up the whole Gun Game ladder and finishes with the knife. After every kill the next gun must be in hand, full, and able to fire.</summary>
    public class GunGameWalk : Scenario
    {
        public override MatchConfig Config => new() { mode = GameMode.GunGame, scene = "MP_Drydock", friendlyBots = 0, enemyBots = 5, scoreLimit = 0, timeLimit = 0 };
        PlayerActor _p; ScriptedInput _h;
        IEnumerator Wait(float s) { for (var end = Time.time + s; Time.time < end;) { Calm(); yield return null; } }

        public override IEnumerator Run(ScenarioRunner t)
        {
            var m = MultiplayerMatch.Current; yield return t.Until(() => m.Phase == MatchPhase.Playing && Local.Player != null, 15f, "gun game is on"); if (Local.Player == null) yield break; _p = (PlayerActor)Local.Player; _p.Source = _h = new ScriptedInput(); var steps = m.ScoreLimit; string before = null; yield return Wait(1.5f);
            for (var k = 0; k < steps; k++)
            {
                var gun = _p.CurrentWeapon; if (!gun) { t.Fail($"step {k}: empty hands"); yield break; } if (gun.id == before) { t.Fail($"step {k}: still holding the {gun.id}"); yield break; }
                var fresh = _p.Weapons.Current.Mag; if (gun.weaponClass != WeaponClass.Melee && fresh != gun.magSize) t.Fail($"step {k}: the {gun.id} arrives with {fresh} of {gun.magSize} rounds"); before = gun.id; yield return Wait(gun.drawTime + 0.35f);
                var knife = gun.weaponClass == WeaponClass.Melee; BotActor b = null; for (var i = 0; i < 300 && !(b = BotWorld.Instance.Bots.Find(x => x.IsAlive)); i++) { Calm(); yield return null; } if (!b || !Spot(knife ? 1.3f : 5f, out var at)) { t.Fail("nobody, or nowhere, to shoot"); yield break; }
                b.Motor.Place(at); b.Invulnerable = false; b.ResetHealth(30f); Calm(); yield return null; yield return null; Physics.SyncTransforms(); var to = b.BodyCenter - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg); _h.Ads = !knife; for (var i = 0; i < 40; i++) { Calm(); yield return null; }
                var score = m.ScoreOf(Team.None); var shots = 0; void Shot(ShotEvent e) { if (e.Shooter == _p) shots++; } GameEvents.ShotFired += Shot; var start = Time.time;
                while (m.ScoreOf(Team.None) == score && Time.time - start < 4f) { var on = Time.frameCount % 14 < 9; if (knife) _h.Melee = on; else _h.Fire = on || gun.fireMode == FireMode.Auto; Calm(); yield return null; }
                GameEvents.ShotFired -= Shot; _h.Rest(); var ok = m.ScoreOf(Team.None) == score + 1; if (!ok) { t.Fail($"step {k}: no kill with the {gun.id}: {shots} shots, victim at {Vector3.Distance(b.transform.position, _p.transform.position):0.0} m with {b.Health:0} health"); t.Shot("stuck_" + gun.id, null, 1280, 720); yield break; }
                t.Log($"step {k + 1} of {steps}: {gun.id}, {shots} shots"); for (var i = 0; i < 6; i++) { Calm(); yield return null; }
            }
            t.Expect(m.ScoreOf(Team.None) == steps, "all the way up the ladder"); yield return t.Until(() => m.Phase == MatchPhase.Ended, 20f, "the knife ends the match"); t.Expect(m.ResultTitle == "VICTORY", "with a victory: " + m.ResultTitle);
        }
        /// <summary>Nobody shoots back: this is about the hands.</summary>
        void Calm() { _p.Invulnerable = true; foreach (var b in BotWorld.Instance.Bots) b.Frozen = true; }
        bool Spot(float metres, out Vector3 at)
        {
            var eye = _p.EyePosition; for (var a = 0; a < 360; a += 20) { var p = _p.transform.position + Quaternion.Euler(0, _p.View.AimYaw + a, 0) * Vector3.forward * metres; if (NavMesh.SamplePosition(p, out var h, 0.6f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - _p.transform.position.y) < 0.6f && BotSenses.Clear(eye, h.position + Vector3.up * 1.1f) && BotSenses.Clear(eye, h.position + Vector3.up * 1.5f)) { at = h.position; return true; } }
            at = default; return false;
        }
    }
}
