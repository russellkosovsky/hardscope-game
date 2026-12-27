using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the screen says about friends in a real night, four people without any network: points, down, helped, up again, out, back, the same for the player, and when all have gone home.  python3 -I Tools/app.py play ZmFriendsHud .swarm/fh --seconds 300</summary>
    public class ZmFriendsHud : Scenario
    {
        public override MatchConfig Config => ZmKit.Match(ScenarioRunner.Arg("-hsMap", "ZM_Blackridge"));
        ScenarioRunner _t; ZombiesMode _m; int _told;
        static DamageInfo Blow(Actor who) => new() { Amount = 1000f, Type = DamageType.Melee, Zone = HitZone.Chest, Point = who.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back };
        HudState.Mate Of(ZmPerson p) => HudState.Mates.FirstOrDefault(x => x.Body == p.Actor);
        void See() { HudState.Visible = HudState.Alive = true; ZmMates.Show(_m); } // the test hands do not draw their own HUD
        void Shot(string name) { _t.Shot(name + "_1728"); _t.Shot(name + "_1280", w: 1280, h: 800); }
        IEnumerator Wait(float s) { var end = Time.time + s; while (Time.time < end) { See(); yield return null; } }
        IEnumerator Until(System.Func<bool> ok, float s, string what) { var end = Time.time + s; while (!ok() && Time.time < end) { See(); yield return null; } _t.Expect(ok(), what); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 30, "the night begins"); _m = ZombiesMode.Current; if (!_m) yield break; var me = _m.Me; me.Actor.Invulnerable = true; _m.Player.Teleport(me.Actor.transform.position, me.Actor.transform.eulerAngles.y + 180f); yield return Wait(5f);
            t.Expect(HudState.Mates.Count == 0 && !HudState.WithFriends, "alone the screen knows no friends"); void News(AnnounceEvent e) { if (e.Title.Contains(" is down") || e.Title.Contains(" is out")) _told++; } GameEvents.Announced += News;
            var names = new[] { "Anna", "Ben", "Käthe" }; var cam = _m.Player.Camera.transform; for (var i = 0; i < 3; i++) { var f = ZmTestHero.Create(false, names[i]); f.Spawn(me.Actor.transform.position + Vector3.ProjectOnPlane(cam.rotation * new[] { new Vector3(-1.6f, 0, 5), new Vector3(2.4f, 0, 7), new Vector3(1, 0, -4) }[i], Vector3.up), 0f, new Loadout { primary = "", secondary = "p9" }); _m.Join(f, f).Actor.Invulnerable = true; }
            var anna = _m.People[1]; var ben = _m.People[2]; _m.Refund(ben, 3210); yield return Wait(1f); t.Expect(HudState.Mates.Count == 3 && HudState.WithFriends && Of(anna).Points == ZmRules.StartPoints && Of(ben).Points == ZmRules.StartPoints + 3210, "three friends with their points"); Shot("60_friends");
            void Fell(ZmPerson p) { p.Actor.Invulnerable = false; p.Actor.ApplyDamage(Blow(p.Actor)); }
            var left = anna.Actor.Stats.Deaths; Fell(anna); yield return Wait(1f); var a = Of(anna); t.Expect(a.Down && !a.Alone && a.Left > 30f && a.Full >= a.Left && _told == 1 && anna.Actor.Stats.Deaths == left + 1, $"Anna is down, said once: left {a.Left:0.0} of {a.Full:0.0}, told {_told}"); Shot("61_anna_down");
            me.Actor.GetComponent<ZmTestHero>().Teleport(anna.Actor.transform.position - cam.forward * 1.6f, me.Actor.transform.eulerAngles.y); _m.Lift(anna, me, true); yield return Wait(ZmRules.LiftSeconds * 0.5f); t.Shot("62_anna_helped"); yield return Wait(ZmRules.LiftSeconds * 0.5f + 0.2f); t.Expect(!Of(anna).Down, "helped up: at once no more a sign over her"); yield return Wait(1.5f); t.Expect(anna.Up && _told == 1, "and she is up"); anna.Actor.Invulnerable = true;
            Fell(ben); yield return Wait(1f); ben.OutAt = Time.time + 0.5f; yield return Until(() => Of(ben).Out, 3f, "nobody came: Ben is out"); yield return Wait(0.5f); t.Expect(_told == 3, "which is said too"); Shot("63_ben_out");
            Fell(me); yield return Wait(1f); t.Expect(HudState.NeedsHelp && HudState.DownedLeft > 30f && HudState.Helper == null, $"I am down and need help: {HudState.DownedLeft:0}"); Shot("64_i_am_down"); anna.Actor.GetComponent<ZmTestHero>().Teleport(me.Actor.transform.position + cam.right, 0f); _m.Lift(me, anna, true); yield return Wait(ZmRules.LiftSeconds * 0.6f); t.Expect(HudState.Helper == "Anna" && HudState.Lifted is > 0.5f and < 0.7f, "Anna helps me: " + HudState.Helper); t.Shot("65_anna_helps_me"); _m.Lift(me, anna, false); me.OutAt = Time.time + 0.3f; yield return Until(() => HudState.Out, 3f, "I am out"); yield return Wait(0.5f); t.Expect(!HudState.NeedsHelp, "and nobody can help any more"); Shot("66_i_am_out");
            _m.SkipTo(5); yield return Until(() => _m.Round == 5, 40f, "the next round"); yield return Wait(1f); t.Expect(!HudState.Out && !Of(ben).Out && me.Up && ben.Up, "everybody is back"); foreach (var p in _m.People) p.Actor.Invulnerable = true; Shot("67_back");
            foreach (var p in _m.People.Where(p => p != me).ToArray()) _m.Part(p); yield return Wait(0.3f); t.Expect(HudState.Mates.Count == 0 && HudState.WithFriends, "they have gone home; the night still counts as one with friends"); t.Shot("68_alone_again"); GameEvents.Announced -= News;
        }
    }
}
