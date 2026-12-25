using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Film strips of the moments where code moves a body by hand: tearing a board, climbing in, rising from the ground, striking.</summary>
    public class ZmMotion : Scenario
    {
        public override MatchConfig Config => ZmKit.Match("Dev_Zombies");
        Camera _c; ScenarioRunner _t;
        void Look(Vector3 from, Vector3 at) => _c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        IEnumerator Strip(string name, int frames, float gap) { for (var i = 0; i < frames; i++) { _t.Shot($"{name}_{i}", _c, 640, 480); yield return new WaitForSeconds(gap); } }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 5, "mode running"); var m = ZmKit.Mode; var h = ZmKit.Hero; h.Invulnerable = true; m.Undead.Pending = 0; _c = new GameObject("Film").AddComponent<Camera>(); _c.enabled = false; _c.fieldOfView = 52; _c.nearClipPlane = 0.05f; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(_c).renderPostProcessing = true;
            h.Teleport(new Vector3(5, 0, 3), 180); yield return new WaitForSeconds(5f); m.Undead.ClearAll(); m.Undead.Pending = 0; ZombieActor z = null; for (var i = 0; i < 20 && !z; i++) { var s = m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Walk); if (s && s.Window) z = s; }
            if (!z) { t.Fail("nobody came to a window"); yield break; } var w = z.Window.transform; foreach (var other in m.Undead.Alive.Where(o => o != z).ToList()) m.Undead.Requeue(other); m.Undead.Pending = 0;
            yield return t.Until(() => z.State == ZombieActor.Mind.AtWindow, 30, "reached the window"); Look(w.TransformPoint(1.5f, 0.7f, 2.4f), w.TransformPoint(0, 0.5f, 0)); yield return Strip("tear", 6, 0.3f);
            yield return t.Until(() => z.State == ZombieActor.Mind.Climbing, 30, "climbs"); yield return Strip("climb", 10, 0.2f); yield return new WaitForSeconds(1f);
            yield return t.Until(() => z.State == ZombieActor.Mind.Attacking, 20, "attacks"); var a = h.transform.position; Look(z.transform.position + z.transform.right * 2.6f + Vector3.up * 1.5f, (z.transform.position + a) / 2 + Vector3.up); yield return Strip("attack", 6, 0.15f);
            m.Undead.ClearAll(); foreach (var g in m.Gates.ToList()) g.Open(a); m.TurnPowerOn(); yield return new WaitForSeconds(3f); h.Teleport(new Vector3(8, 0, 18), 180); z = null; for (var i = 0; i < 30 && !z; i++) { var s = m.Undead.Spawn(i % 2 == 0 ? UndeadKind.Brute : UndeadKind.Walker, 1e5f, UndeadGait.Walk); if (s && s.State == ZombieActor.Mind.Rising) z = s; }
            if (z) { Look(z.transform.position + z.transform.forward * 2.8f + z.transform.right * 1.2f + Vector3.up * 1.5f, z.transform.position + Vector3.up * 0.7f); yield return Strip("rise", 8, 0.32f); }
            m.Undead.ClearAll(); for (var i = 0; i < 4; i++) m.Undead.Spawn(UndeadKind.Hound, 1e5f, UndeadGait.Sprint); yield return new WaitForSeconds(1.4f); Look(a = h.transform.position + new Vector3(2.4f, 1.6f, -2.8f), h.transform.position + Vector3.up * 0.6f); yield return Strip("hounds", 4, 0.3f);
        }
    }
}
