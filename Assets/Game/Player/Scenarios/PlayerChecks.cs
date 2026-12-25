using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>The design's numbers, measured on the real prefab with real weapons. Run at --fixed 30, 60, 120 and 240.</summary>
    public class PlayerChecks : Scenario
    {
        public override string Scene => "Dev_Range";
        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h; readonly List<(float at, ShotEvent e)> _shots = new();
        static WaitForSeconds W(float s) => new(s);
        float Dt => Time.deltaTime;

        IEnumerator Reset(Vector3 at, float yaw = 0, string primary = "carbine", string secondary = "p9")
        {
            _h.Rest(); _p.Modifiers.Clear(); _p.SetDowned(false); _p.Spawn(at, yaw, new Loadout { primary = primary, secondary = secondary }); ScriptedInput.Blind(_p); yield return W(1.4f); _shots.Clear();
        }
        void Near(float want, float got, float slack, string what) => _t.Expect(Mathf.Abs(want - got) <= slack, $"{what}: {got:0.000}, want {want:0.000} +- {slack:0.000}");

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; GameSettings.Data.autoSprint = false; GameSettings.Data.quickscopeBuffer = 0.12f; _p = ScriptedInput.Enter(out _h, new Vector3(0, 0, -4), 0); GameEvents.ShotFired += e => { if (e.Shooter == _p) _shots.Add((Time.time, e)); };
            yield return Moves(); yield return Sniping(); yield return Handling(); yield return Extras(); yield return Ammo(); yield return Keys(); yield return Garbage(); GameSettings.Data.autoSprint = true;
        }

        IEnumerator Moves()
        {
            yield return Reset(new Vector3(-10, 0, -20)); _h.Move = Vector2.up; yield return W(0.4f); Near(5.3f * _p.CurrentWeapon.moveScale, _p.Motor.Speed, 0.05f, "run speed"); _h.Sprint = true; yield return W(0.4f); Near(7.4f * _p.CurrentWeapon.moveScale, _p.Motor.Speed, 0.05f, "sprint speed");
            _h.Crouch = true; yield return null; yield return null; _t.Expect(_p.IsSliding, "sprint + crouch slides"); _h.Jump = true; yield return W(0.1f); _t.Expect(!_p.IsGrounded && _p.Motor.Speed > 8.4f * _p.CurrentWeapon.moveScale, $"slide-jump keeps momentum ({_p.Motor.Speed:0.0} m/s)");
            foreach (var (x, h) in new[] { (8f, 0.5f), (11.4f, 0.9f), (14.8f, 1.3f), (18.2f, 1.7f), (21.6f, 2.2f) })
            {
                yield return Reset(new Vector3(x, 0, 20.2f)); _h.Move = Vector2.up; yield return W(0.1f); _h.Jump = true; var start = Time.time; var top = 0f; var took = 0f;
                while (Time.time < start + 1.2f) { yield return null; if (_p.Motor.Position.y > h - 0.03f && _p.IsGrounded && took == 0f) took = Time.time - start; top = Mathf.Max(top, _p.Motor.Position.y); if (took > 0f) _h.Rest(); }
                if (h < 2f) _t.Expect(took > 0f && took <= 0.62f, $"ledge {h:0.0} m climbed in {took:0.00} s"); else _t.Expect(top < 1.4f, $"ledge {h:0.0} m is a wall (reached {top:0.00})");
            }
            yield return Reset(new Vector3(-6, 0, 14)); _h.Move = Vector2.up; _h.Sprint = true; yield return W(0.45f); _h.Crouch = true; yield return W(0.8f); _t.Expect(_p.Motor.Position.z > 20.8f, "slides under the bar"); _h.Rest();
        }

        IEnumerator Sniping()
        {
            yield return Reset(new Vector3(0, 0, -4), 0, "longbow"); var d = _p.CurrentWeapon; var target = Dummy.Place(new Vector3(0, 0, 40)); var accurate = d.accurateAt * d.adsInTime;
            _h.Ads = true; var start = Time.time - Dt; while (_p.Weapons.Spread() > 0f) yield return null; Near(accurate, Time.time - start - Dt, Dt * 1.05f, "ADS press to accurate shot"); _t.Expect(_p.Weapons.Scoped, "scope is up by then"); _h.Ads = false; yield return W(0.5f);

            // Pressed early and the aiming finger already gone: still one clean quickscope, on time.
            Vector3 Chest() => target.transform.position + Vector3.up * 1.25f; Aim(Chest()); _h.Ads = true; start = Time.time; while (Time.time - start < accurate - 0.09f) yield return null; _h.Fire = true; yield return null; _h.Ads = _h.Fire = false; yield return W(0.4f);
            _t.Expect(_shots.Count == 1, "one shot from a buffered quickscope"); if (_shots.Count > 0) { var s = _shots[0]; Near(accurate, s.at - start, Dt * 2.05f, "buffered shot leaves when accurate"); _t.Expect((s.e.Flags & ShotFlags.QuickScope) != 0 && (s.e.Flags & ShotFlags.NoScope) == 0, "flagged QuickScope"); }
            _t.Expect(!target.IsAlive, $"dead centre: target dead ({target.Last.Zone})");
            var bolt = Time.time; while (_p.Weapons.Current.Chamber > 0f) yield return null; Near(d.rechamberTime, Time.time - _shots[0].at, Dt * 1.5f, "bolt cycle");

            _shots.Clear(); _h.Fire = true; yield return W(0.1f); _h.Fire = false; _t.Expect(_shots.Count == 1 && (_shots[0].e.Flags & ShotFlags.NoScope) != 0, $"hip shot is a NoScope ({_shots.Count} shots, {(_shots.Count > 0 ? _shots[0].e.Flags : 0)}, ads {_p.Weapons.Ads:0.00}, chamber {_p.Weapons.Current.Chamber:0.000}, {_p.Weapons.State})"); _t.Expect(_p.Weapons.Spread() > 3f, "and wide"); yield return W(0.2f);
            _h.Slot = 2; yield return W(1f); _h.Slot = 1; yield return W(d.drawTime + 0.4f); _t.Expect(_p.Weapons.CanFire, "swapping away cancels the bolt");

            _shots.Clear(); _h.Turn = new Vector2(400, 0); yield return W(0.95f); _h.Turn = Vector2.zero; _h.Fire = true; yield return W(0.1f); _h.Rest(); _t.Expect(_shots.Count == 1 && (_shots[0].e.Flags & ShotFlags.Spin360) != 0, "a full turn is a 360"); yield return W(1.2f);
            _shots.Clear(); _h.Turn = new Vector2(250, 0); yield return W(0.95f); _h.Turn = Vector2.zero; _h.Fire = true; yield return W(0.1f); _h.Rest(); _t.Expect(_shots.Count == 1 && (_shots[0].e.Flags & ShotFlags.Spin360) == 0, "most of a turn is not"); yield return W(1.2f);
            _shots.Clear(); _h.Jump = true; yield return W(0.05f); _h.Ads = true; yield return W(accurate + 0.03f); _h.Fire = true; yield return W(0.05f); _t.Expect(_shots.Count == 1 && (_shots[0].e.Flags & (ShotFlags.Airborne | ShotFlags.QuickScope)) == (ShotFlags.Airborne | ShotFlags.QuickScope), "jumping quickscope"); _h.Rest(); yield return W(1.2f);

            // Sway: none at first, there later, gone while holding breath.
            _p.Weapons.RefillAmmo(true); _h.Ads = true; yield return W(d.adsInTime + d.swayDelay * 0.8f); _t.Expect(_p.Weapons.Sway.magnitude < 0.01f, "no sway at first"); var most = 0f; for (var u = 0f; u < 3f; u += Dt) { yield return null; most = Mathf.Max(most, _p.Weapons.Sway.magnitude); } _t.Expect(most > d.swayDegrees * 0.4f, $"then it sways ({most:0.00} deg)");
            _h.Sprint = true; yield return W(1f); most = 0f; for (var u = 0f; u < 1f; u += Dt) { yield return null; most = Mathf.Max(most, _p.Weapons.Sway.magnitude); } _t.Expect(most < d.swayDegrees * 0.12f, $"breath steadies it ({most:0.000})"); _t.Expect(HudState.BreathLeft < 0.6f, "breath runs down"); _h.Rest(); Object.Destroy(target.gameObject);
        }

        IEnumerator Handling()
        {
            yield return Reset(new Vector3(0, 0, -4)); var d = _p.CurrentWeapon; var s = _p.Weapons.Current; var from = _p.View.Forward;
            _h.Ads = true; yield return W(0.4f); _h.Fire = true; var burst = d.ShotInterval * 14.5f; yield return W(burst); _h.Fire = false; Near(15f, _shots.Count, 1.01f, "shots in 14.5 intervals"); var climb = Vector3.Angle(from, _p.View.Forward); _t.Expect(climb > 1f, $"recoil climbs {climb:0.0} deg"); yield return W(0.9f); _t.Expect(Vector3.Angle(from, _p.View.Forward) < 0.05f, $"and returns ({Vector3.Angle(from, _p.View.Forward):0.000} deg)");
            // Pulling down against it must not end below the target.
            _h.Fire = true; _h.Turn = new Vector2(0, -8); yield return W(burst); _h.Rest(); _h.Ads = true; yield return W(0.9f); _t.Expect(_p.View.AimPitch > -9f, $"controlled spray leaves aim at {_p.View.AimPitch:0.0} deg after pulling {8 * burst:0.0}"); _h.Rest(); yield return W(0.3f);

            // The same gun under a finger on the trackpad: it finds a level, comes back, and what was pulled too early is not lost when it does.
            var help = GameSettings.Data.trackpadRecoil; GameSettings.Data.trackpadRecoil = 1; yield return Reset(new Vector3(0, 0, -4)); from = _p.View.Forward; _h.Touch = _h.Ads = true; yield return W(0.4f); _h.Fire = true; while (_shots.Count < 21) yield return null; _h.Fire = false; float Up(int n) => Vector3.Angle(from, _shots[n].e.Direction);
            _t.Expect(Up(2) < 0.35f && Up(20) > 0.5f && Up(20) < climb * 0.5f, $"with a finger on the pad: {Up(1):0.00} and {Up(2):0.00} deg off in rounds two and three, {Up(10):0.00} after ten, {Up(20):0.00} after twenty"); yield return W(0.9f); _t.Expect(Vector3.Angle(from, _p.View.Forward) < 0.05f, "and returns");
            yield return Reset(new Vector3(0, 0, -4)); _h.Ads = true; yield return W(0.4f); _h.Fire = true; _h.Turn = new Vector2(0, -6); yield return W(0.35f); _h.Turn = Vector2.zero; while (_shots.Count < 15) yield return null; _h.Fire = false; var stop = _p.View.Forward.y * Mathf.Rad2Deg; var low = 9f; for (var u = 0f; u < 0.9f; u += Dt) { yield return null; low = Mathf.Min(low, _p.View.Forward.y * Mathf.Rad2Deg); }
_t.Expect(low > stop - 0.3f, $"pulled {6f * 0.35f / d.adsZoom:0.0} deg before the gun had climbed: it stands at {stop:0.00} deg when the shooting stops and sinks to {low:0.00} at most"); _h.Rest(); _h.Touch = false; GameSettings.Data.trackpadRecoil = help;

            yield return Reset(new Vector3(0, 0, -4)); s = _p.Weapons.Current; s.Mag = 12; var mag = s.Mag; _h.Reload = true; yield return null; _h.Reload = false; _t.Expect(_p.Weapons.Reloading, "reload starts"); yield return W(d.reloadTime * d.reloadCommit * 0.8f); _h.Fire = true; yield return null; yield return null; _h.Fire = false; _t.Expect(!_p.Weapons.Reloading && s.Mag < mag, "early cancel by firing: old magazine, no wait"); yield return W(0.3f);
            _h.Reload = true; yield return null; _h.Reload = false; yield return W(d.reloadTime * d.reloadCommit + 0.05f); _h.Move = Vector2.up; _h.Sprint = true; yield return W(0.05f); _t.Expect(!_p.Weapons.Reloading && s.Mag == s.MagSize && _p.Motor.Sprinting, "late cancel by sprinting: loaded and moving"); yield return W(0.4f);

            _shots.Clear(); var pressed = Time.time; _h.Fire = true; while (_shots.Count == 0 && Time.time < pressed + 1f) yield return null; _t.Expect(_shots.Count > 0 && _shots[0].at - pressed <= d.sprintOutTime + Dt * 2.05f, $"sprint to shot in {(_shots.Count > 0 ? _shots[0].at - pressed : 9):0.000} s (sprint-out {d.sprintOutTime:0.00})"); _t.Expect(!_p.Motor.Sprinting, "firing stops the sprint"); _h.Rest(); yield return W(0.5f);
            GameSettings.Data.autoSprint = true; _h.Move = Vector2.up; yield return W(0.5f); _t.Expect(_p.Motor.Sprinting, "auto-sprint"); _h.Ads = true; yield return W(0.05f); _t.Expect(!_p.Motor.Sprinting, "never while aiming"); _h.Ads = false; yield return W(0.5f); _h.Sprint = true; yield return W(0.3f); _t.Expect(_p.Motor.TacSprinting, "one press for tactical sprint"); _h.Rest(); GameSettings.Data.autoSprint = false;

            yield return Reset(new Vector3(0, 0, -4)); s = _p.Weapons.Current; s.Mag = 2; _h.Fire = true; yield return W(0.5f); _h.Fire = false; yield return W(d.reloadEmptyTime + 0.4f); _t.Expect(s.Mag == s.MagSize, "empty reloads by itself"); _p.GiveWeapon(d, true); _t.Expect(_p.CurrentUpgraded && _p.Weapons.Current.MagSize == Mathf.RoundToInt(d.magSize * d.forgeMagMul), "Forge magazine");
            yield return Reset(new Vector3(0, 0, -4), 0, "", "p9"); _t.Expect(_p.CurrentWeapon && _p.CurrentWeapon.id == "p9" && !_p.HasWeapon("carbine"), "empty primary means one pistol"); _p.Modifiers.Reload = 2f; _p.Weapons.Current.Mag = 3; _h.Reload = true; var r0 = Time.time; yield return null; _h.Reload = false; while (_p.Weapons.Reloading) yield return null; Near(_p.CurrentWeapon.reloadTime / 2f, Time.time - r0, Dt * 2.1f, "reload at double speed");
        }

        IEnumerator Extras()
        {
            yield return Reset(new Vector3(0, 0, -4)); var a = Dummy.Place(new Vector3(0.2f, 0, -1.8f)); _h.Melee = true; yield return W(0.3f); _t.Expect(!a.IsAlive && a.Last.Type == DamageType.Melee, "melee lunges and kills"); _h.Rest(); Object.Destroy(a.gameObject); yield return W(0.6f);
            yield return Reset(new Vector3(-6, 0, -4)); var b = Dummy.Place(new Vector3(-6, 0, 12)); if (Throwables.Current.Solve(_p.EyePosition, b.transform.position, false, out var v)) { var thrown = Time.time; Throwables.Current.Throw(_p, LethalType.Frag, _p.EyePosition + _p.AimDirection * 0.3f, v); while (b.IsAlive && Time.time < thrown + 5f) yield return null; Near(3.5f, Time.time - thrown, Dt * 2.1f, "frag fuse, and it lands on target"); } Object.Destroy(b.gameObject);
            _p.SetGrenades(LethalType.Frag, 2, TacticalType.Flash, 1); _h.Lethal = true; yield return W(1f); _t.Expect(HudState.LethalCount == 2 && _p.Weapons.Cooking, "cooking"); _h.Lethal = false; yield return W(0.3f); _t.Expect(HudState.LethalCount == 1, "thrown on release"); yield return W(0.6f); _t.Expect(_p.Weapons.CanFire, "gun is back");
            _h.Lethal = true; yield return W(4.2f); _t.Expect(!_p.IsAlive || _p.Health < 100f, "holding a frag too long hurts"); _h.Rest();
            yield return Reset(new Vector3(0, 0, -4)); _p.ApplyDamage(new DamageInfo { Amount = 60, Direction = Vector3.back }); yield return W(3.4f); Near(40, _p.Health, 0.5f, "no healing for 3.5 s"); yield return W(1.6f); Near(100, _p.Health, 0.1f, "then back to full"); _p.ResetHealth(150); _p.ApplyDamage(new DamageInfo { Amount = 60, Direction = Vector3.back }); yield return W(5.2f); Near(150, _p.Health, 0.1f, "heals to MaxHealth"); _p.ResetHealth(100);
            _p.SetDowned(true); _h.Move = Vector2.up; _h.Jump = _h.Sprint = true; yield return W(0.6f); Near(0.8f, _p.Motor.Speed, 0.02f, "downed crawl"); _shots.Clear(); _h.Fire = true; yield return W(0.5f); _t.Expect(_shots.Count > 0, "downed can shoot"); _h.Rest(); _p.SetDowned(false); yield return W(0.1f);
            yield return Reset(new Vector3(0, 0, -4)); var g = new GameObject("Lever") { layer = Layers.Interact }; g.transform.position = new Vector3(0, 1.4f, -2.6f); g.AddComponent<BoxCollider>().isTrigger = true; var lever = g.AddComponent<TestLever>(); Physics.SyncTransforms(); yield return null; yield return null; _t.Expect(HudState.Prompt == "Pull", "prompt"); _h.Use = true; yield return W(0.1f); _h.Use = false; yield return null; _t.Expect(lever.Used == 1, "press to use"); lever.Hold = 0.5f; _h.Use = true; yield return W(0.3f); _t.Expect(lever.Used == 1 && HudState.PromptHold > 0.4f, "hold fills"); yield return W(0.3f); _t.Expect(lever.Used == 2, "hold completes once"); _h.Rest(); Object.Destroy(g);
            yield return Reset(new Vector3(0, 7.5f, 4)); yield return W(0.5f); _t.Expect(_p.Health < 100f && _p.IsAlive, $"a 7.5 m fall hurts ({_p.Health:0} left)");
        }

        /// <summary>What a wall-buy asks before it takes the points, through the interface it uses: only a reserve with room in it needs ammunition.</summary>
        IEnumerator Ammo()
        {
            yield return Reset(new Vector3(0, 0, -4)); var me = Local.Player; var s = _p.Weapons.Current; var id = s.Def.id;
            _t.Expect(!me.NeedsAmmo(id) && !me.NeedsAmmo("p9") && me.NeedsAmmo("longbow"), "full reserves need no ammo, in the hand or on the back; a gun not carried does");
            s.Mag = 1; _t.Expect(!me.NeedsAmmo(id), "an empty magazine over a full reserve has no room either"); _h.Reload = true; yield return W(s.Def.reloadTime + 0.3f); _h.Rest(); var left = s.Reserve; _t.Expect(me.NeedsAmmo(id) && left < s.MaxReserve, $"after a reload there is room ({left} of {s.MaxReserve})");
            me.AddAmmo(id, 1); _t.Expect(me.NeedsAmmo(id) && s.Reserve == left + 1, "one round more is not full yet"); me.AddAmmo(id, 9999); _t.Expect(!me.NeedsAmmo(id) && s.Reserve == s.MaxReserve, $"what is bought fills it and no more ({s.Reserve} of {s.MaxReserve})");
            me.GiveWeapon(s.Def, true); s = _p.Weapons.Current; _t.Expect(!me.NeedsAmmo(id) && s.MaxReserve > s.Def.reserveAmmo, $"a Forge gun comes full ({s.Reserve} of {s.MaxReserve})"); s.Reserve = s.Def.reserveAmmo; _t.Expect(me.NeedsAmmo(id), "and holds more than the plain one");
        }

        /// <summary>The real bindings, through a virtual keyboard.</summary>
        IEnumerator Keys()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return Reset(new Vector3(0, 0, -20)); var saved = GameSettings.Data.bindings; var kb = InputSystem.AddDevice<Keyboard>(); var mouse = InputSystem.AddDevice<Mouse>(); kb.MakeCurrent(); mouse.MakeCurrent(); _p.Source = Controls.Current; void Press(params Key[] k) => InputSystem.QueueStateEvent(kb, new KeyboardState(k)); yield return null;
            Press(Key.W); yield return W(0.3f); _t.Expect(_p.Motor.Velocity.z > 4f, "W walks"); Press(Key.W, Key.LeftShift); yield return W(0.4f); _t.Expect(_p.Motor.Sprinting, "Shift sprints"); Press(Key.W, Key.LeftShift, Key.C); yield return W(0.05f); _t.Expect(_p.IsSliding, "C slides"); Press(); yield return W(0.8f); Press(Key.X); yield return W(1.2f); _t.Expect(_p.CurrentWeapon.id == "p9", "X swaps"); Press(); yield return null; Press(Key.LeftAlt); yield return W(0.4f); _t.Expect(_p.Weapons.Ads > 0.9f, "Option aims"); Press(); yield return W(0.4f);
            var yaw = _p.View.AimYaw; InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(100, 0)); yield return null; yield return null; Near(100 * 0.022f * GameSettings.Data.sensitivity, Mathf.DeltaAngle(yaw, _p.View.AimYaw), 0.02f, "mouse degrees per 100 counts");
            _shots.Clear(); InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left)); yield return W(0.05f); InputSystem.QueueStateEvent(mouse, new MouseState()); yield return W(0.1f); _t.Expect(_shots.Count == 1, "left button fires once");
            var b = Bindings.Current; _t.Expect(b.KeyName("use", false) == "F" && b.KeyName("sprint", false) == "Shift" && b.KeyName("fire", true) == "RT", "key names"); var ok = false; b.StartRebind("jump", false, r => ok = r); yield return null; yield return null; Press(Key.K); yield return null; yield return null; Press(); yield return null; _t.Expect(ok && b.KeyName("jump", false) == "K", "rebinding jump to K"); yield return W(0.5f); Press(Key.K); yield return null; yield return null; yield return null; _t.Expect(!_p.IsGrounded, "K jumps"); Press(); b.StartRebind("jump", false, r => ok = r); yield return null; yield return null; Press(Key.Escape); yield return null; yield return null; yield return null; _t.Expect(!ok && b.KeyName("jump", false) == "K", "Escape keeps it"); Press(); yield return null; if (Time.timeScale == 0f) { Press(Key.Escape); for (var k = 0; k < 90; k++) yield return null; Press(); for (var k = 0; k < 90; k++) yield return null; } _t.Expect(Time.timeScale > 0f, "pause menu opens and closes on Escape"); if (Time.timeScale == 0f) Time.timeScale = 1f; b.ResetAll(); _t.Expect(b.KeyName("jump", false) == "Space", "reset"); GameSettings.Data.bindings = saved; GameSettings.Save();
            _p.SetFrozen(true); yield return W(0.8f); Press(Key.W); yield return W(0.3f); _t.Expect(_p.Motor.Speed < 0.1f, "frozen blocks input"); _p.SetFrozen(false); Press(); yield return null; InputSystem.RemoveDevice(kb); InputSystem.RemoveDevice(mouse); _p.Source = _h;
        }

        IEnumerator Garbage()
        {
            yield return Reset(new Vector3(0, 0, -20)); _p.Modifiers.InfiniteAmmo = true; _h.Move = new Vector2(0.3f, 1f); _h.Turn = new Vector2(40, 0); _h.Fire = _h.Ads = true; yield return W(1f);
            // Our own cost: the whole player update, called by hand on top of the running frame.
            var update = typeof(PlayerActor).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); var tick = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), _p, update); var watch = System.Diagnostics.Stopwatch.StartNew(); for (var k = 0; k < 500; k++) tick(); var ms = watch.Elapsed.TotalMilliseconds / 500; _t.Expect(ms < 0.5, $"player update costs {ms:0.000} ms while running, aiming and firing"); yield return W(0.5f);
            using (var own = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                yield return null; yield return null; for (var k = 0; k < 500; k++) tick(); yield return null; var moving = own.LastValue; _h.Fire = _h.Ads = false; yield return W(0.8f); for (var k = 0; k < 500; k++) tick(); yield return null; _t.Log($"garbage per player update: {moving / 500f:0.0} bytes firing, {own.LastValue / 500f:0.0} running"); _h.Fire = _h.Ads = true; yield return W(0.5f);
            }
            var before = System.GC.GetAllocatedBytesForCurrentThread(); var quiet = 0; var frames = 0; long total = 0; using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            for (; frames < 200; frames++) { yield return null; var got = gc.LastValue; total += got; if (got == 0) quiet++; }
            _t.Log($"garbage while running and firing: {total / frames} bytes per frame, {quiet} of {frames} frames clean, valid {gc.Valid}, thread {(System.GC.GetAllocatedBytesForCurrentThread() - before) / frames}"); _h.Rest();
        }

        void Aim(Vector3 at) { var d = at - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); }
    }
}
