using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The same guns before and after the Forge in a trackpad player's hand, from the finger to the haptics call: heavier to pull, one harder kick, and a swap between the two while the finger holds on is no event.</summary>
    public class ForgePlay : Scenario
    {
        public override string Scene => "Dev_Range";
        ScenarioRunner _t; PlayerActor _p; HandDriver _d; int _shots; System.Action _onShot; readonly HapticTape _tape = new();
        static WaitForSeconds W(float s) => new(s);
        SyntheticHand Hand => _d.Hand; static TrackpadService Pad => TrackpadService.Instance; static ForceTrigger Trigger => Pad.Aim.Trigger;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; HandDriver.FactorySettings(); var data = GameSettings.Data; (data.trackpadWeaponTriggers, data.trackpadFirmness) = (true, 2);
            _p = Object.Instantiate(Resources.Load<GameObject>("Player")).GetComponent<PlayerActor>(); _p.Team = Team.Alpha; void Count(ShotEvent e) { if (e.Shooter != _p) return; _shots++; var then = _onShot; _onShot = null; then?.Invoke(); } GameEvents.ShotFired += Count; yield return null; _d = HandDriver.Attach(5); Hand.ClickAt = 9999; var engine = _tape.Inner = Haptics.Current; Haptics.Current = _tape;

            data.trackpadScheme = TrackpadScheme.TwoFinger; GameSettings.Save(); foreach (var id in new[] { "p9", "ak", "longbow", "r357" }) yield return PlainAndForged(id);
            foreach (var (s, firing) in new[] { (TrackpadScheme.TwoFinger, true), (TrackpadScheme.Squeeze, true), (TrackpadScheme.Squeeze, false) })
            {
                data.trackpadScheme = s; GameSettings.Save(); foreach (var (from, to, forge) in new[] { ("ak", "ak", true), ("ak", "ak", false), ("ak", "lmg", true), ("r357", "smg9", false), ("smg9", "r357", true), ("lmg", "warden", false) }) yield return Swap(s, firing, from, to, forge);
            }
            Haptics.Current = engine; GameEvents.ShotFired -= Count; HandDriver.FactorySettings();
        }

        IEnumerator Ready(string id, bool forged)
        {
            Hand.LiftAll(); _p.Spawn(new Vector3(0, 0, -4), 0f, new Loadout { primary = id, secondary = "p9" }); ScriptedInput.Blind(_p); if (forged) _p.GiveWeapon(_p.CurrentWeapon, true); yield return W(1.4f); _shots = 0; _tape.Clear();
        }

        IEnumerator PlainAndForged(string id)
        {
            var gun = WeaponCatalog.Get(id); float[] point = new float[2], asked = new float[2];
            for (var k = 0; k < 2; k++)
            {
                yield return Ready(id, k == 1); var f = Hand.Land(new Vector2(78, 50)); yield return W(0.4f); point[k] = Trigger.FirePoint; Hand.Press(f, point[k] * 1.4f); yield return W(0.12f); Hand.Release(); yield return W(0.4f);
                asked[k] = _tape.Played.Where(p => p.kind is HapticKind.Shot or HapticKind.ShotHeavy).Select(p => p.strength).DefaultIfEmpty().Max(); _t.Expect(_p.CurrentUpgraded == (k == 1) && _shots > 0, $"{id}{(k == 1 ? " forged" : "")}: {_shots} shots");
            }
            var heavier = gun.Feel(true).Weight / gun.Feel().Weight; _t.Expect(Mathf.Abs(point[1] / point[0] - heavier) < 0.01f, $"{id}: fires at {point[0]:0.0}, forged at {point[1]:0.0}, {point[1] / point[0]:0.000} times (its feel says {heavier:0.000})");
            _t.Expect(asked[0] > 0f && Mathf.Approximately(asked[0], asked[1]), $"{id}: the shot asks for {asked[0]:0.00}, forged for {asked[1]:0.00}; what the Forge adds comes from the engine alone");
        }

        /// <summary>One press that outlasts the swap. forge: from a plain gun to a forged one, otherwise the other way round. While firing, another gun comes with the first shot, in the middle of the player's own frame, as Gun Game and the Forge do it.</summary>
        IEnumerator Swap(TrackpadScheme scheme, bool firing, string from, string to, bool forge)
        {
            var name = $"{scheme}, {(firing ? "firing" : "aiming")}: {(forge ? "" : "forged ")}{from} to {(forge ? "forged " : "")}{to}"; bool Holds() => firing ? Pad.FireHeld : Pad.AimHeld && !Pad.FireHeld;
            yield return Ready(from, !forge); var f = Hand.Land(new Vector2(78, 50)); yield return W(0.4f); var gun = WeaponCatalog.Get(to); float a = _p.CurrentWeapon.Feel(!forge).Weight, b = gun.Feel(forge).Weight;
            int lost = 0, presses = 0, strange = 0; var began = false; void Look() { if (Holds()) began = true; else if (began) lost++; if (Pad.FirePressed) presses++; var w = Trigger.GunWeight; if (Mathf.Abs(w - a) > 1e-3f && Mathf.Abs(w - b) > 1e-3f) strange++; }
            void Give() { _p.GiveWeapon(gun, forge); _shots = 0; } var onShot = firing && from != to; if (onShot) _onShot = Give;
            Hand.Press(f, firing ? Trigger.FirePoint * 1.4f : (Trigger.AimPoint + Trigger.FireRelease) * 0.5f); for (var end = Time.time + 0.3f; Time.time < end;) { yield return null; Look(); } if (!onShot) Give(); for (var end = Time.time + gun.drawTime + 0.7f; Time.time < end;) { yield return null; Look(); }
            var goesOn = firing && gun.fireMode == FireMode.Auto; var given = _onShot == null && _p.CurrentWeapon == gun && _p.CurrentUpgraded == forge; _onShot = null;
            _t.Expect(given && began && lost == 0 && presses == (firing ? 1 : 0) && strange == 0 && (goesOn ? _shots > 3 : _shots == 0), $"{name}: {(given ? "" : "NOT SWAPPED, ")}{(began ? "" : "NEVER PRESSED, ")}let go in {lost} frames, {presses} presses, neither gun's weight in {strange} frames, {_shots} shots from the new gun");
            if (!firing) { Hand.Release(Trigger.BasePoint * Mathf.Min(0.69f, 0.6f * b) * 1.1f, 0.2f); yield return W(0.4f); _t.Expect(Holds() && Mathf.Abs(Trigger.FirePoint / Trigger.BasePoint - b) < 0.01f, $"{name}: sights still up, fires at {Trigger.FirePoint:0.0} like any {to}"); }
            Hand.Release(); yield return W(0.15f); var left = Pad.FireHeld || Pad.AimHeld; var n = _shots; yield return W(0.4f); _t.Expect(!left && _shots == n && Mathf.Abs(Trigger.FirePoint / Trigger.BasePoint - b) < 0.01f, $"{name}: lets go, next press at {Trigger.FirePoint:0.0}");
        }
    }
}
