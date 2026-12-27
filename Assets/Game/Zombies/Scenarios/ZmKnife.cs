using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The melee key on the undead, as strips of every second picture and in numbers: does he fall or stagger, is he held up long enough to get away? -hsCases "dies;stands" picks. See also KnifeLab.</summary>
    public class ZmKnife : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        sealed class Key : ICommandSource { public bool Melee; public void Read(ref PlayerCommand c, float dt) { var held = c.Melee.Held; c = default; c.Melee.Set(Melee, Melee && !held); } }
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 25, "mode running"); var m = ZombiesMode.Current; var p = m.Hero as PlayerActor; if (!p) { t.Fail("no real player"); yield break; }
            var h = new Key(); p.Source = h; p.Invulnerable = true; m.StopAllCoroutines(); var auto = GameSettings.Data.autoSprint; GameSettings.Data.autoSprint = false; var home = p.transform.position; var yaw = p.View.AimYaw; var best = 0f;
            for (var k = 0; k < 16; k++) { var d = Physics.SphereCast(home + Vector3.up, 0.4f, Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward, out var w, 12f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? w.distance : 12f; if (d > best) { best = d; yaw = k * 22.5f; } } var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var pick = ScenarioRunner.Arg("-hsCases", "").Split(';').Where(x => x.Length > 0).ToArray();
            foreach (var (name, gun, kind, health, far, two) in new[] { ("dies", "p9", UndeadKind.Walker, 150f, 1.8f, false), ("stands", "p9", UndeadKind.Walker, 600f, 1.8f, false), ("rifle", "carbine", UndeadKind.Walker, 600f, 2.4f, false), ("knife", "knife", UndeadKind.Walker, 600f, 1.8f, false), ("two", "carbine", UndeadKind.Walker, 150f, 1.8f, true), ("hound", "carbine", UndeadKind.Hound, 400f, 2f, false) })
            {
                if (pick.Length > 0 && !pick.Contains(name)) continue; m.Undead.ClearAll(); m.Undead.Pending = 0; h.Melee = false; p.GiveWeapon(WeaponCatalog.Get(gun)); p.Teleport(home, yaw); yield return new WaitForSeconds(1.6f); m.Undead.ClearAll();
                ZombieActor Come(float side) { var z = m.Undead.Spawn(kind, health, UndeadGait.Walk); if (z) { z.HuntFrom(home + ahead * (far + 0.5f) + Vector3.Cross(Vector3.up, ahead) * side); z.transform.rotation = Quaternion.LookRotation(-ahead); } return z; }
                var foe = Come(two ? -0.3f : 0f); var other = two ? Come(0.35f) : null; if (!foe) { t.Fail(name + ": he did not come"); continue; }
                for (var i = 0; i < 90 && Curve.Flat(foe.transform.position - p.transform.position).magnitude > far; i++) yield return null;
                p.Teleport(home, yaw); p.View.SetAim(yaw, kind == UndeadKind.Hound ? -22f : -4f); yield return null; var hp = foe.Health; var hp2 = other ? other.Health : 0f; var t0 = Time.time; var at = -1f; var held = 0f; var shot = 0; var path = "";
                for (var i = 0; i < 78; i++)
                {
                    h.Melee = i is 1 or 2; yield return null; if (i == 1) t0 = Time.time - Time.deltaTime; if (at < 0f && (foe.Health < hp || other && other.Health < hp2)) at = Time.time - t0; if (at >= 0f && foe.IsAlive && foe.State == ZombieActor.Mind.Stunned) held += Time.deltaTime;
                    if (i % 4 == 0) { t.Shot($"{name}_{shot++:00}", null, 640, 400); path += $" {Curve.Flat(foe.transform.position - p.transform.position).magnitude:0.00}"; }
                }
                t.Expect(at is >= 0f and < 0.17f, $"{name}: lands after {at:0.000} s, took {hp - foe.Health:0}{(other ? $" and {hp2 - other.Health:0}" : "")}, alive {foe.IsAlive}, held up {held:0.00} s, gap every 4th picture{path}");
            }
            GameSettings.Data.autoSprint = auto; m.Undead.ClearAll();
        }
    }
}
