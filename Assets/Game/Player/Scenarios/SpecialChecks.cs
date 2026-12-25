using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>The odd weapons, every grenade, the gamepad, and dying.</summary>
    public class SpecialChecks : Scenario
    {
        public override string Scene => "Dev_Range";
        static WaitForSeconds W(float s) => new(s);

        public override IEnumerator Run(ScenarioRunner t)
        {
            GameSettings.Data.autoSprint = false; var home = new Vector3(-6, 0, 0); var p = ScriptedInput.Enter(out var h, home, 0); yield return W(1f); p.SetWeaponSlots(1); var crowd = new List<Dummy>();
            void Crowd(float z, float health = 100f) { foreach (var d in crowd) if (d) Object.Destroy(d.gameObject); crowd.Clear(); for (var k = 0; k < 6; k++) crowd.Add(Dummy.Place(home + new Vector3((k - 2.5f) * 1.6f, 0, z + k % 2), health)); }
            int Dead() { var n = 0; foreach (var d in crowd) if (!d.IsAlive) n++; return n; }
            IEnumerator Take(string id) { h.Rest(); p.GiveWeapon(WeaponCatalog.Get(id)); p.Teleport(home, 0); yield return W(1.3f); }

            Crowd(10, 150); yield return Take("arc"); p.View.SetAim(0, -2); h.Fire = true; yield return null; yield return null; t.Shot("arc"); yield return W(0.1f); var hurt = 0; foreach (var d in crowd) if (d.Health < 150f) hurt++; t.Expect(hurt >= 4, $"arc chains to {hurt} of 6"); h.Rest();
            p.Teleport(home, 180); p.View.SetAim(180, 3); h.Ads = true; yield return W(0.6f); h.Fire = true; yield return null; yield return null; yield return null; t.Shot("arc_miss"); h.Rest(); p.Teleport(home, 0);
            Crowd(4); yield return Take("inferno"); h.Fire = true; yield return W(0.6f); t.Shot("inferno"); yield return W(1.4f); h.Rest(); t.Expect(Dead() >= 2, $"flames kill {Dead()}"); yield return W(0.5f);
            Crowd(14); yield return Take("gl6"); p.View.SetAim(3.2f, 0); h.Ads = true; yield return W(0.5f); h.Fire = true; yield return W(0.15f); h.Rest(); yield return W(0.8f); t.Expect(Dead() >= 1, $"launcher round kills {Dead()}");
            Crowd(12); var service = Throwables.Current; service.Throw(p, LethalType.Sticky, p.EyePosition + Vector3.forward, Vector3.forward * 20f); yield return W(0.3f); t.Expect(Throwables.Live.Count == 1, "bots can see it"); yield return W(2.6f); t.Expect(Throwables.Live.Count == 0, "sticky went off");
            Crowd(30); service.Throw(p, TacticalType.Flash, p.EyePosition + Vector3.forward * 5f, Vector3.zero); yield return W(1.45f); t.Expect(HudState.FlashAmount > 0.7f, $"flash whites out ({HudState.FlashAmount:0.00})"); t.Shot("flash"); yield return W(3.6f); t.Expect(HudState.FlashAmount <= 0f, "and clears");
            service.Throw(p, TacticalType.Smoke, p.EyePosition + Vector3.forward, new Vector3(0, 2, 8)); yield return W(3.5f); t.Shot("smoke");
            yield return Take("carbine"); p.SetGrenades(LethalType.Frag, 1, TacticalType.Smoke, 1); h.Lethal = true; yield return W(0.3f); t.Shot("frag_held"); h.Lethal = false; yield return W(0.13f); t.Shot("frag_thrown"); yield return W(1f);

            // Gamepad.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent(); p.Source = Controls.Current; void Pad(Vector2 left, Vector2 right, float rt = 0, float lt = 0, params GamepadButton[] b) { var s = new GamepadState { leftStick = left, rightStick = right, rightTrigger = rt, leftTrigger = lt }; foreach (var k in b) s = s.WithButton(k); InputSystem.QueueStateEvent(pad, s); }
            p.Teleport(new Vector3(-6, 0, -20), 0); yield return null; Pad(Vector2.up, Vector2.zero); yield return W(0.4f); t.Expect(p.Motor.Velocity.z > 4.5f, "stick runs"); Pad(Vector2.up, Vector2.zero, 0, 0, GamepadButton.LeftStick); yield return null; yield return null; Pad(Vector2.up, Vector2.zero); yield return W(0.4f); t.Expect(p.Motor.Sprinting, "stick click keeps sprinting"); Pad(Vector2.up, Vector2.zero, 0, 0, GamepadButton.East); yield return W(0.1f); t.Expect(p.IsSliding, "B slides"); Pad(Vector2.zero, Vector2.zero); yield return W(1f);
            var yaw = p.View.AimYaw; Pad(Vector2.zero, Vector2.right); yield return W(0.5f); t.Expect(Mathf.DeltaAngle(yaw, p.View.AimYaw) > 70f, $"right stick turns {Mathf.DeltaAngle(yaw, p.View.AimYaw):0} deg in half a second"); Pad(Vector2.zero, Vector2.zero, 0, 1); yield return W(0.5f); t.Expect(p.Weapons.Ads > 0.95f, "left trigger aims"); var mag = p.Weapons.Current.Mag; Pad(Vector2.zero, Vector2.zero, 1, 1); yield return W(0.2f); t.Expect(p.Weapons.Current.Mag < mag, "right trigger fires"); Pad(Vector2.zero, Vector2.zero); yield return null; InputSystem.RemoveDevice(pad); p.Source = h;

            Crowd(12); p.Teleport(home, 0); yield return W(0.5f); h.Move = new Vector2(0.4f, 1); yield return W(0.4f); t.Shot("shadow"); {
                var spy = new GameObject("Spy").AddComponent<Camera>(); spy.transform.position = p.transform.position + new Vector3(1.6f, 1.6f, 2.2f); spy.transform.LookAt(p.transform.position + Vector3.up); var body = GameObject.Find("PlayerBody"); foreach (var r in body.GetComponentsInChildren<Renderer>()) { t.Log($"{r.name} on {r.enabled} {r.shadowCastingMode} layer {r.gameObject.layer} mats {r.sharedMaterials.Length} mesh {(r as SkinnedMeshRenderer)?.sharedMesh?.subMeshCount}"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; } t.Shot("body_alive", spy); Object.Destroy(spy.gameObject); } p.ApplyDamage(new DamageInfo { Amount = 1000, Direction = Vector3.back, Attacker = crowd[2], Point = p.EyePosition - Vector3.up * 0.4f, Force = 90, Type = DamageType.Bullet }); h.Rest(); for (var k = 0; k < 5; k++) { yield return W(k == 0 ? 0.12f : 0.4f); t.Shot("death" + k); }
            p.Spawn(home, 0, new Loadout()); yield return W(1.2f); t.Expect(p.IsAlive && p.CurrentWeapon.id == "carbine" && HudState.LastDeath == null, "back in"); t.Shot("respawned"); GameSettings.Data.autoSprint = true;
        }
    }
}
