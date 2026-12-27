using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The real player and a friend, with a real key: finds the friend on the floor, holds the key, lets go, holds it again; is down, is out and watches the friend, is back. With pictures.</summary>
    public class ZmHelpUp : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        sealed class Key : ICommandSource { public bool Hold; public void Read(ref PlayerCommand c, float dt) { c.Move = c.Look = Vector2.zero; c.Use.Set(Hold, Hold && !c.Use.Held); } }
        static DamageInfo Blow(Actor who) => new() { Amount = 9999f, Type = DamageType.Melee, Zone = HitZone.Chest, Point = who.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back };

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 30, "the night begins"); var m = ZombiesMode.Current; var me = m ? m.Hero as PlayerActor : null; if (!me) { t.Fail("no real player"); yield break; }
            var key = new Key(); me.Source = key; m.Undead.Hold = true; yield return new WaitForSeconds(1f); var start = me.transform; var ahead = start.position + start.forward * 1.5f; if (Physics.Raycast(ahead + Vector3.up, Vector3.down, out var floor, 3f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) ahead = floor.point;
            var f = ZmTestHero.Create(false, "Anna"); f.Spawn(ahead, start.eulerAngles.y + 90f, new Loadout { primary = "", secondary = "p9" }); var friend = m.Join(f, f); var body = Dress(f); yield return new WaitForSeconds(0.5f); t.Expect(string.IsNullOrEmpty(HudState.Prompt) || !HudState.Prompt.Contains("Anna"), "nothing to do for a friend who stands");

            f.ApplyDamage(Blow(f)); yield return Lies(body, 1.2f); var to = f.transform.position + Vector3.up * 0.4f - me.EyePosition; me.View.SetAim(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg); yield return Lies(body, 0.4f); t.Expect(friend.Down && HudState.Prompt == "Hold to help Anna up", $"the key is offered: \"{HudState.Prompt}\""); t.Shot("help_offered");
            key.Hold = true; yield return Lies(body, 1.5f); t.Expect(friend.Lifter == m.Me && friend.Lifted > 0.35f && friend.Lifted < 0.6f, $"half way after half the time ({friend.Lifted:0.00})"); t.Shot("help_half"); key.Hold = false; yield return Lies(body, 0.3f); t.Expect(friend.Down && friend.Lifted == 0f && friend.Lifter == null, "let go: from the beginning");
            var points = m.Points; var from = Time.time; key.Hold = true; while (friend.Down && Time.time < from + 8f) yield return Lies(body, 0f); t.Expect(friend.Up && Time.time - from < ZmRules.LiftSeconds + 1.5f && m.Points == points + ZmRules.LiftPoints, $"up after {Time.time - from:0.0} s with the key, and it pays once ({m.Points - points})"); key.Hold = false; yield return Lies(body, 0.5f); t.Shot("help_up");

            me.ApplyDamage(Blow(me)); yield return Lies(body, 1.5f); t.Expect(m.Me.Down && me.IsAlive && HudState.DownedLeft > 35f && m.Phase == MatchPhase.Playing, $"I am down for {HudState.DownedLeft:0} s and the night goes on"); t.Shot("me_down"); m.Lift(m.Me, friend, true); yield return Lies(body, 1f); t.Shot("me_helped"); yield return Lies(body, ZmRules.LiftSeconds + 0.5f); t.Expect(m.Me.Up && me.Health == ZmRules.PlayerHealth && HudState.DownedLeft <= 0f, "helped up");
            me.ApplyDamage(Blow(me)); yield return null; m.Me.OutAt = Time.time + 0.5f; yield return Lies(body, 2f); var eye = Local.View.transform.position; t.Expect(m.Me.Out && (eye - f.EyePosition).magnitude is > 0.3f and < 3f, $"out, eyes {(eye - f.EyePosition).magnitude:0.0} m behind the friend"); t.Shot("me_out");
            m.Undead.Hold = false; m.SkipTo(m.Round + 1); var round = m.Round; yield return t.Until(() => m.Round > round, 30, "the next round"); yield return Lies(body, 1.5f); t.Expect(m.Me.Up && me.HasWeapon("p9") && me.Health == ZmRules.PlayerHealth && (Local.View.transform.position - me.EyePosition).magnitude < 0.5f, $"back in my own eyes, with a pistol (up {m.Me.Up}, p9 {me.HasWeapon("p9")}, health {me.Health:0}, eyes {(Local.View.transform.position - me.EyePosition).magnitude:0.00} m from the head, feet {me.transform.position:0.00}, camera {Local.View.transform.position:0.00})"); t.Shot("me_back");
        }

        /// <summary>The friend of the tests has no body of its own: a soldier's, so that there is somebody in the pictures.</summary>
        static SoldierVisual Dress(ZmTestHero f) { var prefab = Resources.Load<SoldierVisual>("Soldier"); if (!prefab) return null; var b = Object.Instantiate(prefab, f.transform, false); b.transform.localPosition = Vector3.zero; return b; }
        static IEnumerator Lies(SoldierVisual b, float seconds)
        {
            var until = Time.time + seconds; do { if (b) { var f = b.GetComponentInParent<ZmTestHero>(); b.SetLocomotion(Vector3.zero, true, f.Downed ? Stance.Prone : Stance.Stand, false, false); b.SetAim(f.transform.forward, 0.3f); } yield return null; } while (Time.time < until);
        }
    }
}
