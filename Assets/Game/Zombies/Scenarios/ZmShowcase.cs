using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Every machine, drawing and power-up in Blackridge at night, before and after the power, from where a customer stands and from across the room, then the machines at work. For judging glow and exposure:
    ///   python3 -I Tools/u.py play ZmShowcase .swarm/show --seconds 300 -- -hsTier 2     then     Tools/zombies/sheet.py .swarm/show .swarm/n   (contact sheets, and a list of what burns out or drowns in the dark)
    /// </summary>
    public class ZmShowcase : Scenario
    {
        const int Wide = 1200, High = 900;
        static readonly float[] Sides = { 12, -12, 30, -30, 48, -48 }, Around = { 0, 40, -40, 80, -80, 120, -120, 160, -160 };
        public override MatchConfig Config => ZmKit.Match("ZM_Blackridge");
        Camera _c; ScenarioRunner _t; ZombiesMode _m; ZmTestHero _h; readonly StringBuilder _where = new();

        static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude).OrderBy(x => x.name).ToArray();
        /// <summary>Always in the same order: the list of markers is not.</summary>
        static Transform[] Places(MarkerType type, string zone) => MapMarker.Find(type).Where(m => m.zone == zone).Select(m => m.transform).OrderBy(m => m.position.x).ToArray();
        static WaitForSeconds Wait(float s) => new(s);
        void Quiet() { _m.Undead.ClearAll(); _m.Undead.Pending = 0; HudState.Visible = false; }

        /// <summary>One picture, and where in it the thing is: the sheet tool cuts that part out and measures it.</summary>
        void Snap(string name, Transform thing, Vector3 eye, Vector3 at)
        {
            Quiet(); _c.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); for (var i = 0; i < 3; i++) Capture.Render(_c, 240, 180, false); _t.Shot(name, _c, Wide, High);
            Vector2 min = Vector2.one, max = Vector2.zero;
            foreach (var r in thing.GetComponentsInChildren<MeshRenderer>()) if (r.name != "Shaft") for (var i = 0; i < 8; i++)
            {
                var b = r.bounds; var p = _c.WorldToViewportPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))); if (p.z > 0) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            }
            _where.AppendLine(FormattableString.Invariant($"{name} {min.x:0.000} {1 - max.y:0.000} {max.x:0.000} {1 - min.y:0.000}"));
        }
        /// <summary>The fog and the lights settle where the player is, so the hero walks along.</summary>
        IEnumerator Go(Vector3 to) { _h.Teleport(to, 0); yield return Wait(0.5f); }
        void Close(string name, Transform t, float back, float eye, float at, Transform thing = null, float side = 0.5f) => Snap(name, thing ? thing : t, t.position + t.forward * back + t.right * side + Vector3.up * eye, t.position + Vector3.up * at);

        /// <summary>The farthest spot in the same room that sees the whole width of it, at most eight metres away.</summary>
        static bool Across(Vector3 foot, Vector3 forward, Vector3 aim, float half, float[] sides, out Vector3 stand)
        {
            var way = new NavMeshPath(); var home = NavMesh.SamplePosition(foot + forward * 1.4f, out var h, 1f, NavMesh.AllAreas) ? h.position : foot;
            for (var d = 8f; d >= 3f; d -= 0.5f) foreach (var a in sides)
            {
                if (!NavMesh.SamplePosition(foot + Quaternion.Euler(0, a, 0) * forward * d, out var hit, 0.6f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - foot.y) > 0.7f) continue;
                stand = hit.position; var eye = stand + Vector3.up * 1.65f; if (Physics.CheckSphere(eye, 0.3f, Layers.SightMask) || !NavMesh.CalculatePath(home, stand, NavMesh.AllAreas, way) || way.status != NavMeshPathStatus.PathComplete || Length(way) > d * 1.5f + 1f) continue;
                var right = Vector3.Cross(Vector3.up, aim - eye).normalized * half; if (Sees(eye, aim) && Sees(eye, aim + right) && Sees(eye, aim - right)) return true;
            }
            stand = default; return false;
        }
        static bool Sees(Vector3 eye, Vector3 at) => !Physics.Linecast(eye, at, Layers.SightMask, QueryTriggerInteraction.Ignore);
        static float Length(NavMeshPath p) { var c = p.corners; var l = 0f; for (var i = 1; i < c.Length; i++) l += Vector3.Distance(c[i - 1], c[i]); return l; }

        /// <summary>Close up and from across the room. up = how high above the floor the thing's origin hangs.</summary>
        IEnumerator Pair(string name, Transform t, float back, float eye, float at, float front, float up = 0, Transform thing = null)
        {
            yield return Go(t.position + t.forward * back + Vector3.down * up); Close(name + "_near", t, back, eye, at, thing); var aim = t.position + t.forward * front + Vector3.up * at;
            if (!Across(t.position + Vector3.down * up, t.forward, aim, 0.5f, Sides, out var stand)) { _t.Log("no far view of " + name); yield break; }
            yield return Go(stand); Snap(name + "_far", thing ? thing : t, stand + Vector3.up * 1.65f, aim);
        }

        IEnumerator Everything(string tag)
        {
            yield return Pair("breaker_" + tag, All<ZmPowerSwitch>()[0].transform, 1.9f, 1.6f, 1.15f, 0.5f);
            foreach (var p in All<ZmPerkMachine>()) yield return Pair($"perk {p.Perk.Id}_{tag}", p.transform, 2.6f, 1.6f, 1.15f, 1.1f);
            yield return Pair("forge_" + tag, All<ZmForge>()[0].transform, 3f, 1.6f, 1.15f, 1.4f); yield return Pair("crate_" + tag, _m.Crates.Active.transform, 2.4f, 1.6f, 0.5f, 0.6f);
            var trap = All<ZmTrap>()[0].transform; yield return Pair("trap switch_" + tag, trap, 1.3f, 0.2f, 0f, 0.2f, 1.3f, trap.Find("TrapSwitch"));
            foreach (var w in All<ZmWallBuy>()) yield return Pair($"wall {(w.Gun ? w.Gun.id : "frag")}_{tag}", w.transform, 1.9f, 0.2f, 0f, 0.1f, 1.4f);
        }

        IEnumerator Tokens(string tag, Transform place)
        {
            for (var i = 0; i < 6; i++)
            {
                _h.Teleport(place.position - place.forward * 6f, 0); var token = _m.PowerUps.Drop((ZmPowerUp)i, place.position); yield return Wait(0.8f); var at = token.transform.position; var name = $"token {(ZmPowerUp)i}_{tag}";
                Snap(name + "_near", token.transform, at - place.forward * 1.9f + Vector3.up * 0.45f, at); if (Across(place.position, -place.forward, at, 0.2f, Around, out var stand)) Snap(name + "_far", token.transform, stand + Vector3.up * 1.65f, at); token.Expire(); yield return Wait(0.15f);
            }
        }

        IEnumerator AtWork()
        {
            _m.Refund(50000); var forge = All<ZmForge>()[0]; yield return Go(forge.transform.position + forge.transform.forward * 2.6f); _h.GiveWeapon(WeaponCatalog.Get("carbine")); forge.Interact(_h); yield return Wait(1.2f); Close("work forge weld", forge.transform, 2.6f, 1.6f, 1.2f); yield return Wait(2f); Close("work forge press", forge.transform, 2.6f, 1.6f, 1.2f);
            yield return _t.Until(() => forge.Ready, 6, "forged"); yield return Wait(2f); Close("work forge ready", forge.transform, 2.2f, 1.6f, 1.25f); forge.Interact(_h);
            var crate = _m.Crates.Active; yield return Go(crate.transform.position + crate.transform.forward * 2.2f); crate.Interact(_h); yield return Wait(0.5f); Close("work crate open", crate.transform, 2.2f, 1.6f, 0.8f); yield return Wait(1f); Close("work crate spin", crate.transform, 2.2f, 1.6f, 0.8f); yield return _t.Until(() => crate.Offer, 6, "an offer"); yield return Wait(0.6f); Close("work crate offer", crate.transform, 2.2f, 1.6f, 0.9f);
            var perk = All<ZmPerkMachine>()[0]; yield return Go(perk.transform.position + perk.transform.forward * 2.4f); perk.Interact(_h); yield return Wait(0.25f); Close("work perk bottle", perk.transform, 2.4f, 1.6f, 1.05f);
            foreach (var w in All<ZmWallBuy>().Where(w => !w.Gun || w.Gun.id is "smg45" or "lmg")) { yield return Go(w.transform.position + w.transform.forward * 1.8f + Vector3.down * 1.4f); HudState.LethalCount = 0; w.Interact(_h); yield return Wait(1.6f); Close("work bought " + (w.Gun ? w.Gun.id : "frag"), w.transform, 1.7f, 0.2f, 0f); }
            var trap = All<ZmTrap>()[0]; var mark = MapMarker.Find(MarkerType.ZmTrap)[0].transform; yield return Go(trap.transform.position + trap.transform.forward * 1.2f + Vector3.down * 1.3f); trap.Interact(_h); yield return Wait(0.6f);
            foreach (var side in new[] { -1, 1 }) Snap("work trap " + (side < 0 ? "a" : "b"), trap.transform, mark.position + mark.forward * (3.6f * side) + Vector3.up * 1.6f, mark.position + Vector3.up * 1.15f);
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 15, "mode running"); _m = ZmKit.Mode; _h = ZmKit.Hero; _h.Invulnerable = true;
            _c = new GameObject("Showcase").AddComponent<Camera>(); _c.enabled = false; _c.nearClipPlane = 0.05f; _c.fieldOfView = 55; _c.aspect = (float)Wide / High; _c.GetUniversalAdditionalCameraData().renderPostProcessing = true; Local.View = _c;
            // The same light in every run: no lightning, no flicker.
            foreach (var x in All<MonoBehaviour>()) if (x.GetType().Name == "BlackridgeStorm") x.enabled = false; foreach (var x in All<ZmMachine>()) x.flicker = 0;
            foreach (var g in _m.Gates.ToList()) g.Open(_h.transform.position); yield return Wait(4f);

            yield return Everything("off"); yield return Tokens("ward_off", Places(MarkerType.ZmPlayerSpawn, "ward")[0]); var power = All<ZmPowerSwitch>()[0]; yield return Go(power.transform.position + power.transform.forward * 1.8f); power.Interact(_h); yield return Wait(0.5f); Close("work breaker thrown", power.transform, 1.9f, 1.6f, 1.15f); yield return Wait(5f);
            yield return Everything("on"); var yard = Places(MarkerType.ZmRiser, "courtyard"); yield return Tokens("yard_on", yard[0]); yield return Tokens("yard2_on", yard[^1]); yield return AtWork();
            File.WriteAllText(Path.Combine(t.OutDir, "where.txt"), _where.ToString());
        }
    }
}
