using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>The whole chain a trackpad player uses, on a real map: synthetic fingers and force, the trackpad service, the live bindings on a virtual keyboard, the player, real guns. Also writes down every haptic.</summary>
    public class PadPlay : Scenario
    {
        public override string Scene => "MP_Drydock";
        ScenarioRunner _t; PlayerActor _p; HandDriver _d; Keyboard _kb; Vector3 _at; float _yaw; readonly List<(float at, ShotEvent e)> _shots = new(); readonly HapticTape _tape = new();
        static WaitForSeconds W(float s) => new(s);
        SyntheticHand Hand => _d.Hand;
        void Keys(params Key[] k) => InputSystem.QueueStateEvent(_kb, new KeyboardState(k));

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; var data = GameSettings.Data; var (scheme, assist, weights, buffer, auto) = (data.trackpadScheme, data.trackpadAssist, data.trackpadWeaponTriggers, data.quickscopeBuffer, data.autoSprint); data.trackpadWeaponTriggers = true; data.trackpadAssist = 2; data.quickscopeBuffer = 0.12f; data.autoSprint = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _kb = InputSystem.AddDevice<Keyboard>(); _kb.MakeCurrent(); Physics.SyncTransforms(); if (!Lane(out _at, out _yaw)) { t.Fail("no clear lane on the map"); yield break; }
            _p = Object.Instantiate(Resources.Load<GameObject>("Player")).GetComponent<PlayerActor>(); _p.Team = Team.Alpha; GameEvents.ShotFired += e => { if (e.Shooter == _p) _shots.Add((Time.time, e)); }; yield return null; _d = HandDriver.Attach(5); Haptics.Current = _tape;

            // Until the armoury gives every gun its own trigger, try a spread of weights here (in memory only).
            var before = new List<(WeaponDef gun, float weight)>(); foreach (var w in WeaponCatalog.Instance.weapons) before.Add((w, w.triggerWeight));
            if (before.TrueForAll(b => Mathf.Approximately(b.weight, 1f))) { t.Log("all trigger weights are 1: using trial weights"); foreach (var (id, weight) in new[] { ("p9", 0.85f), ("r357", 1.5f), ("longbow", 1.2f) }) WeaponCatalog.Get(id).triggerWeight = weight; }

            foreach (var s in new[] { TrackpadScheme.TwoFinger, TrackpadScheme.Squeeze }) { data.trackpadScheme = s; GameSettings.Save(); yield return Weights(s); yield return Shooting(s); yield return Moving(s); }
            yield return Feel(); foreach (var (gun, weight) in before) gun.triggerWeight = weight; data.trackpadScheme = scheme; data.trackpadAssist = assist; data.trackpadWeaponTriggers = weights; data.quickscopeBuffer = buffer; data.autoSprint = auto; GameSettings.Save();
        }

        /// <summary>A spawn with 45 m of flat, open ground ahead, so targets, slides and jumps all fit.</summary>
        static bool Lane(out Vector3 at, out float yaw)
        {
            at = default; yaw = 0; var best = 0f;
            foreach (var type in new[] { MarkerType.SpawnAlpha, MarkerType.SpawnBravo, MarkerType.SpawnAny, MarkerType.Lane, MarkerType.Snipe })
                foreach (var m in MapMarker.Find(type))
                    for (var a = 0; a < 360; a += 10)
                    {
                        var p = m.transform.position + Vector3.up; var dir = Quaternion.Euler(0, a, 0) * Vector3.forward; var free = Physics.CapsuleCast(p, p + Vector3.up * 0.6f, 0.4f, dir, out var hit, 46f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? hit.distance : 46f; var flat = 0f;
                        while (flat < free && Physics.Raycast(p + dir * flat, Vector3.down, out var g, 1.6f, Layers.MoveMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(g.point.y - m.transform.position.y) < 0.35f) flat += 1f;
                        if (flat > best) { best = flat; at = m.transform.position; yaw = a; }
                    }
            return best >= 26f;
        }

        IEnumerator Ready(string gun)
        {
            Keys(); Hand.LiftAll(); _d.Target = null; _p.Spawn(_at, _yaw, new Loadout { primary = gun, secondary = "p9" }); ScriptedInput.Blind(_p); _d.Man = new Marksman(Hand, TrackpadService.Instance.Aim, 7); yield return W(1.3f); _shots.Clear(); _tape.Clear();
        }
        Vector3 Ahead(float metres) => _at + Quaternion.Euler(0, _yaw, 0) * Vector3.forward * metres;
        static Transform Chest(Dummy d) { var c = new GameObject("Chest").transform; c.SetParent(d.transform, false); c.localPosition = Vector3.up * 1.25f; return c; }

        IEnumerator Shooting(TrackpadScheme scheme)
        {
            // Quickscopes by a person-like marksman, or for the two-stage trigger by one squeeze.
            yield return Ready("longbow"); int hits = 0, quick = 0; const int rounds = 12; var times = new List<float>(); var r = new System.Random(4);
            for (var k = 0; k < rounds; k++)
            {
                _p.RefillAmmo(true); var far = Mathf.Min(24f, 14f + k); var dummy = Dummy.Place(Ahead(far)); var chest = Chest(dummy); _p.Teleport(_at, _yaw + (k % 2 == 0 ? 1 : -1) * Mathf.Lerp(5, 18, (float)r.NextDouble())); _shots.Clear(); yield return W(0.15f); var start = Time.time;
                if (scheme == TrackpadScheme.TwoFinger)
                {
                    Hand.LiftAll(); _d.Man = new Marksman(Hand, TrackpadService.Instance.Aim, r.Next(1000)); _d.Man.Begin(Hand.Now); _d.Target = () => chest; while (Time.time - start < 2.5f && !_d.Man.Idle) yield return null; _d.Target = null;
                }
                else
                {
                    var d = chest.position - _p.EyePosition; Hand.LiftAll(); yield return W(0.08f); _p.View.SetAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); var f = Hand.Land(new Vector2(78, 50)); yield return W(0.12f); start = Time.time; Hand.Press(f); yield return W(0.35f); Hand.Release(); yield return W(0.15f); Hand.LiftAll();
                }
                if (!dummy.IsAlive) hits++; if (_shots.Count > 0) { if ((_shots[0].e.Flags & ShotFlags.QuickScope) != 0) quick++; times.Add(_shots[0].at - start); } Object.Destroy(dummy.gameObject); yield return W(1.1f); if (k == 3) _t.Shot(scheme + "_after_quickscope");
            }
            times.Sort(); _t.Expect(quick >= rounds - 2 && hits >= rounds * 2 / 3, $"{scheme}: {hits} of {rounds} quickscopes hit, {quick} counted as quickscopes, median {(times.Count > 0 ? times[times.Count / 2] : 0):0.00} s from start to shot");

            // Holding the trigger: the rate is the gun's, and the press does not drag the aim.
            yield return Ready("carbine"); var finger = Hand.Land(new Vector2(78, 50)); yield return W(0.15f); var aim = _p.View.AimYaw; Hand.Press(finger); yield return W(1.2f); Hand.Release(); yield return W(0.1f); var n = _shots.Count; var gun = _p.CurrentWeapon; var want = 1.2f / gun.ShotInterval;
            _t.Expect(n > want * 0.8f && n < want + 2.5f, $"{scheme}: automatic, {n} shots in 1.2 s (gun allows {want:0.0})"); _t.Expect(Mathf.Abs(Mathf.DeltaAngle(aim, _p.View.AimYaw)) < 1.5f, $"{scheme}: aim drift while holding {Mathf.DeltaAngle(aim, _p.View.AimYaw):0.00} deg"); yield return W(0.5f); _t.Expect(_shots.Count == n, $"{scheme}: letting go stops it"); _t.Expect(_tape.Count(HapticKind.Shot) + _tape.Count(HapticKind.ShotHeavy) == n, $"{scheme}: {_tape.Count(HapticKind.Shot) + _tape.Count(HapticKind.ShotHeavy)} shots felt for {n} fired"); Hand.LiftAll();

            // Tapping a semi-automatic, easing off only part way as a person does.
            foreach (var id in new[] { "p9", "r357" })
            {
                yield return Ready(id); finger = Hand.Land(new Vector2(78, 50)); yield return W(0.15f); const int taps = 6; var gap = Mathf.Max(0.19f, _p.CurrentWeapon.ShotInterval + 0.03f); for (var k = 0; k < taps; k++) { Hand.Press(finger, TrackpadService.Instance.Aim.Trigger.FirePoint * 1.8f); yield return W(gap * 0.5f); Hand.Release(k == taps - 1 ? 0f : 12f); yield return W(gap * 0.5f); }
                yield return W(0.3f); _t.Expect(_shots.Count == taps, $"{scheme}: {id} fired {_shots.Count} times for {taps} taps {gap * 1000:0} ms apart (trigger weight {_p.CurrentWeapon.triggerWeight:0.00})"); Hand.LiftAll();
            }
        }

        /// <summary>Just short of this gun's trigger point nothing happens; just past it, one shot. Heavier guns really need more.</summary>
        IEnumerator Weights(TrackpadScheme scheme)
        {
            var points = new Dictionary<string, float>(); var trigger = TrackpadService.Instance.Aim.Trigger;
            foreach (var id in new[] { "p9", "carbine", "longbow", "r357" })
            {
                yield return Ready(id); var f = Hand.Land(new Vector2(78, 50)); yield return W(0.4f); var point = points[id] = trigger.FirePoint; Hand.Press(f, point * 0.82f); yield return W(0.4f); var early = _shots.Count; Hand.Release(); yield return W(0.4f); Hand.Press(f, point * 1.25f); yield return W(0.12f); Hand.Release(); yield return W(0.4f);
                _t.Expect(early == 0 && _shots.Count >= 1 && (_shots.Count == 1 || _p.CurrentWeapon.fireMode == FireMode.Auto), $"{scheme}: {id} (weight {_p.CurrentWeapon.triggerWeight:0.00}) breaks at force {point:0}: {early} shots at 82 %, {_shots.Count - early} at 125 %"); Hand.LiftAll(); yield return W(0.1f);
            }
            var light = WeaponCatalog.Get("p9").triggerWeight; var heavy = WeaponCatalog.Get("r357").triggerWeight; _t.Expect(Mathf.Abs(points["r357"] / points["p9"] - heavy / light) < 0.12f, $"{scheme}: revolver needs {points["r357"] / points["p9"]:0.00} times the pistol's force, weights say {heavy / light:0.00}");
        }

        IEnumerator Moving(TrackpadScheme scheme)
        {
            foreach (var slide in new[] { false, true })
            {
                yield return Ready("longbow"); var finger = Hand.Land(new Vector2(70, 50)); Keys(Key.W); yield return W(0.5f); _t.Expect(_p.Motor.Sprinting, $"{scheme}: auto-sprint"); _tape.Clear(); Keys(Key.W, slide ? Key.C : Key.Space); yield return W(0.05f); var second = 0; var from = Time.time;
                if (scheme == TrackpadScheme.TwoFinger) { second = Hand.Land(new Vector2(92, 54)); yield return W(0.1f); } Hand.Press(finger); yield return W(0.2f); Keys(); yield return W(0.12f); Hand.Release(); if (second > 0) Hand.Lift(second); yield return W(0.6f);
                var flag = slide ? ShotFlags.Sliding : ShotFlags.Airborne; var got = _shots.Count > 0 ? _shots[0].e.Flags : 0; _t.Expect(_shots.Count == 1 && (got & flag) != 0 && (got & ShotFlags.QuickScope) != 0, $"{scheme}: {(slide ? "slide" : "jump")} quickscope: {_shots.Count} shot, {got}, {(_shots.Count > 0 ? _shots[0].at - from : 0):0.00} s"); _t.Log($"{scheme} {(slide ? "slide" : "jump")} shot felt as: {_tape}"); Hand.LiftAll();
            }
        }

        /// <summary>Everything the player can do, and what each action feels like.</summary>
        IEnumerator Feel()
        {
            void Felt(string what, HapticKind kind, int least = 1) => _t.Expect(_tape.Count(kind) >= least, $"{what}: {_tape}");
            IEnumerator Tap(Key k, float after) { _tape.Clear(); Keys(k); yield return null; yield return null; Keys(); yield return W(after); }
            yield return Ready("carbine"); Hand.Land(new Vector2(78, 50)); yield return W(0.2f); _p.SetGrenades(LethalType.Frag, 2, TacticalType.Flash, 1); _p.Weapons.Current.Mag = 5;
            yield return Tap(Key.R, 2.4f); Felt("reload", HapticKind.Reload, 2); yield return Tap(Key.X, 1.3f); Felt("swap", HapticKind.Swap); yield return Tap(Key.V, 0.8f); Felt("melee", HapticKind.Melee); yield return Tap(Key.G, 1.2f); Felt("grenade", HapticKind.PinPull); Felt("grenade", HapticKind.Throw); yield return Tap(Key.Space, 1f); Felt("jump and land", HapticKind.Land);
            _p.Weapons.Current.Mag = 0; _p.Weapons.Current.Reserve = 0; Hand.LiftAll(); yield return W(0.1f); var f = Hand.Land(new Vector2(78, 50)); yield return W(0.15f); _tape.Clear(); Hand.Press(f); yield return W(0.2f); Hand.Release(); yield return W(0.2f); Felt("empty", HapticKind.DryFire);
            yield return Ready("longbow"); f = Hand.Land(new Vector2(78, 50)); yield return W(0.15f); Hand.Press(f); yield return W(0.15f); Hand.Release(); yield return W(1.2f); Felt("bolt", HapticKind.Rechamber, 2); Felt("sniper shot", HapticKind.ShotHeavy);
            yield return Ready("longbow"); GameSettings.Data.trackpadScheme = TrackpadScheme.TwoFinger; GameSettings.Save(); Hand.LiftAll(); yield return W(0.1f); Hand.Land(new Vector2(70, 50)); yield return W(0.1f); Hand.Land(new Vector2(92, 54)); yield return W(1.2f); _tape.Clear(); Keys(Key.LeftShift); yield return W(3f); Keys(); Felt("holding breath", HapticKind.Heartbeat, 2);
            foreach (var up in new[] { false, true }) { yield return Ready("carbine"); _p.SetWeaponSlots(1); _p.GiveWeapon(WeaponCatalog.Get("inferno"), up); yield return W(1.2f); Hand.LiftAll(); yield return W(0.1f); f = Hand.Land(new Vector2(78, 50)); yield return W(0.15f); _tape.Clear(); Hand.Press(f); yield return W(0.8f); Hand.Release(); yield return W(0.4f); _t.Expect(_tape.Held.ContainsKey(RumbleLane.Weapon) && _tape.Count(HapticKind.Shot) == 0, $"flamethrower{(up ? ", forged" : "")}: {_tape}"); }
            _p.ApplyDamage(new DamageInfo { Amount = 80, Direction = Vector3.forward }); _tape.Clear(); yield return W(2f); Felt("low health", HapticKind.Heartbeat, 2);
        }
    }
}
