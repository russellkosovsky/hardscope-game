using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Bugs that were found once and must not come back. Each check says what went wrong before it was fixed.</summary>
    public class PlayerRegressions : Scenario
    {
        public override string Scene => "Dev_Range";
        static readonly Vector3 Home = new(-6, 0, 0);
        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h; readonly List<(int frame, float at, WeaponDef gun, bool alive)> _shots = new();
        static WaitForSeconds W(float s) => new(s);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; GameSettings.Data.autoSprint = false; GameSettings.Data.toggleCrouch = true; GameEvents.ShotFired += OnShot; _p = ScriptedInput.Enter(out _h, Home, 0);
            yield return Grenades(); yield return Bolts(); yield return SwapOnKill(); yield return Hands(); yield return Bodies(); yield return FirstPicture(); yield return Flames();
        }
        void OnShot(ShotEvent e) { if (e.Shooter == _p) _shots.Add((Time.frameCount, Time.time, e.Weapon, _p.IsAlive)); }

        IEnumerator Fresh(string gun, float z = 0f)
        {
            _h.Rest(); yield return null; _p.Modifiers.Clear(); _p.SetDowned(false); _p.Spawn(Home + Vector3.forward * z, 0, new Loadout { primary = gun, secondary = "" }); _p.SetWeaponSlots(1); ScriptedInput.Blind(_p); yield return W(1.3f); _shots.Clear();
        }
        void Aim(Vector3 at) { var d = at - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); }

        IEnumerator Grenades()
        {
            // A friend (or your own arm) right in front of a wall used to carry a grenade through the wall behind.
            yield return Fresh("carbine", -14f); var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position = new Vector3(-6, 1.5f, 8f); wall.transform.localScale = new Vector3(6, 3, 0.1f);
            var friend = new GameObject("Friend") { layer = Layers.Actor }.AddComponent<Dummy>(); friend.Team = _p.Team; friend.ResetHealth(100); friend.transform.position = new Vector3(-6, 0, 7.8f);
            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube); arm.layer = Layers.Hitbox; arm.transform.SetParent(friend.transform); arm.transform.position = new Vector3(-6, 1.5f, 7.88f); arm.transform.localScale = new Vector3(5, 3, 0.04f); var box = arm.AddComponent<Hitbox>(); box.Owner = friend; box.Zone = HitZone.Arm; Physics.SyncTransforms();
            for (var k = 0; k < 24; k++) Throwables.Current.Throw(_p, LethalType.Frag, new Vector3(-7.5f + k * 0.12f, 1.6f, 6f + k * 0.013f), Vector3.forward * 21f, 60f);
            yield return W(0.4f); var through = Throwables.Live.Count(g => g && g.position.z > 8.1f); _t.Expect(Throwables.Live.Count == 24 && through == 0, $"grenades stop at a wall behind a friend: {through} of {Throwables.Live.Count} went through");
            foreach (var g in Throwables.Live.ToArray()) g.gameObject.SetActive(false); Object.Destroy(wall); Object.Destroy(friend.gameObject);

            // Buying a gun with a grenade in hand used to leave the grenade arms up and the new gun invisible.
            yield return Fresh("carbine"); _p.SetGrenades(LethalType.Frag, 1, TacticalType.None, 0); _h.Lethal = true; yield return W(0.45f); _p.GiveWeapon(WeaponCatalog.Get("ak")); yield return W(0.9f); _h.Rest(); var rig = _p.GunView.Rig;
            _t.Expect(rig && rig.name.Contains("ak") && !_p.GunView.Throwing && rig.GetComponentsInChildren<Renderer>().Any(r => !r.forceRenderingOff), $"a gun bought with a grenade in hand is in the hands and visible ({(rig ? rig.name : "nothing")})"); yield return W(0.5f);
            yield return Fresh("carbine"); _p.SetWeaponSlots(2); _p.SetGrenades(LethalType.Frag, 1, TacticalType.None, 0); _h.Lethal = true; yield return W(0.45f); _p.GiveWeapon(WeaponCatalog.Get("ak")); yield return W(0.9f); _h.Rest(); _t.Expect(_p.CurrentWeapon && _p.CurrentWeapon.id == "ak" && !_p.GunView.Throwing, $"also when it goes into a free place ({(_p.CurrentWeapon ? _p.CurrentWeapon.id : "nothing")})"); yield return W(0.5f);
        }

        IEnumerator Bolts()
        {
            // Shot, reload, click used to skip the bolt or pump.
            foreach (var id in new[] { "longbow", "spx" })
            {
                yield return Fresh(id); var d = _p.CurrentWeapon; _h.Fire = true; yield return null; yield return null; _h.Fire = false; yield return null; _h.Reload = true; yield return null; yield return null; _h.Reload = false; var end = Time.time + 2.5f; while (_shots.Count < 2 && Time.time < end) { _h.Fire = !_h.Fire; yield return null; }
                var gap = _shots.Count > 1 ? _shots[1].at - _shots[0].at : 9f; _t.Expect(gap >= d.rechamberTime - Time.deltaTime * 1.5f, $"{id}: tapping reload does not skip the {d.rechamberTime:0.00} s cycle (second shot after {gap:0.00} s)");
            }
            // So did a swap taken back at once, 2 and 1 again before the gun is down: a one-shot rifle every third of a second.
            foreach (var id in new[] { "longbow", "spx" })
            {
                yield return Fresh(id); _p.SetWeaponSlots(2); _p.GiveWeapon(WeaponCatalog.Get("p9"), false, false); yield return W(0.2f); var d = WeaponCatalog.Get(id); _shots.Clear(); _h.Fire = true; yield return null; yield return null; _h.Fire = false; yield return null; _h.Slot = 2; yield return null; yield return null; _h.Slot = 1; yield return null; yield return null; _h.Slot = 0; var end = Time.time + 2.5f; while (_shots.Count < 2 && Time.time < end) { _h.Fire = !_h.Fire; yield return null; }
                var gap = _shots.Count > 1 ? _shots[1].at - _shots[0].at : 0f; _h.Rest(); _t.Expect(gap >= d.rechamberTime - Time.deltaTime * 1.5f && gap < d.rechamberTime + 0.6f && _p.CurrentWeapon == d, $"{id}: nor does a swap taken back (second shot after {gap:0.00} s)");
            }
            // A buffered quickscope followed at once by a reload used to raise the rifle by itself afterwards, for good.
            yield return Fresh("longbow"); var gun = _p.CurrentWeapon; _p.Weapons.Current.Mag = 3; _h.Ads = true; yield return W(gun.accurateAt * gun.adsInTime - 0.09f); _h.Fire = true; yield return null; yield return null; _h.Fire = false; _h.Ads = false; _h.Reload = true; yield return null; yield return null; _h.Reload = false; var began = _p.Weapons.Reloading; yield return W(gun.reloadTime + 0.8f);
            _t.Expect(began && !_p.Weapons.Aiming && _p.Weapons.Ads <= 0f, $"after a reload the rifle stays down until asked (reload began {began}, aiming {_p.Weapons.Aiming})");
        }

        IEnumerator SwapOnKill()
        {
            // Gun Game: the kill changes the gun in the middle of the shot. The old one used to fire one more round in that frame, and its fire clip cut off the new gun's draw.
            yield return Fresh("carbine"); var victim = Dummy.Place(Home + new Vector3(0, 0, 10), 20f); var next = WeaponCatalog.Get("smg9"); victim.Died += (a, k) => _p.GiveWeapon(next); Aim(victim.transform.position + Vector3.up * 1.25f); _h.Ads = true; yield return W(0.4f); _h.Fire = true; var end = Time.time + 1f; while (victim.IsAlive && Time.time < end) yield return null;
            var clip = _p.GunView.Playing; _h.Rest(); yield return null; var most = _shots.GroupBy(s => s.frame).Max(g => g.Count()); _t.Expect(!victim.IsAlive && most == 1, $"a kill that changes the gun ends the burst ({most} shots in one frame)"); _t.Expect(clip == VmAction.Draw, $"the new gun is being drawn, not fired ({clip})");
            yield return W(0.8f); _t.Expect(_p.CurrentWeapon == next && _p.Weapons.Current.Mag == _p.Weapons.Current.MagSize, $"and it is full ({_p.Weapons.Current.Mag} of {_p.Weapons.Current.MagSize})"); Object.Destroy(victim.gameObject);
        }

        IEnumerator Hands()
        {
            // Swap, swap back while drawing, knife: the gun used to stay out of sight.
            _h.Rest(); yield return null; _p.Spawn(Home, 0, new Loadout { primary = "carbine", secondary = "p9" }); ScriptedInput.Blind(_p); yield return W(1.3f); _h.Slot = 2; yield return W(_p.CurrentWeapon.holsterTime + 0.12f); _h.Slot = 1; yield return W(0.05f); _h.Melee = true; yield return null; yield return null; _h.Melee = false; yield return W(1f);
            _t.Expect(_p.Weapons.State == PlayerWeapons.Hand.Ready && _p.GunView.Lowered < 0.01f && _p.CurrentWeapon.id == "carbine", $"a knife during a swap leaves the next gun in the hands ({_p.CurrentWeapon.id}, lowered {_p.GunView.Lowered:0.00})");
            // Changing your mind right after pressing swap.
            _h.Slot = 2; yield return null; yield return null; _h.Slot = 1; yield return W(0.2f); _t.Expect(_p.Weapons.State == PlayerWeapons.Hand.Ready && _p.CurrentWeapon.id == "carbine" && _p.GunView.Lowered < 0.01f && _p.GunView.Playing == VmAction.Idle, $"a cancelled swap is over at once ({_p.Weapons.State}, {_p.GunView.Playing}, lowered {_p.GunView.Lowered:0.00})");

            // Resupply while loading shells one by one used to end with one too many.
            yield return Fresh("spx"); var s = _p.Weapons.Current; s.Mag = s.MagSize - 3; _h.Reload = true; yield return null; yield return null; _h.Reload = false; yield return W(s.Def.shellStartTime + s.Def.shellLoopTime * 0.5f); _p.RefillAmmo(true); yield return W(1.6f); _t.Expect(s.Mag == s.MagSize, $"Resupply during a reload fills, not overfills ({s.Mag} of {s.MagSize})");

            // A frag held until it goes off used to leave a fifth of the health.
            yield return Fresh("carbine"); _p.SetGrenades(LethalType.Frag, 1, TacticalType.None, 0); _h.Lethal = true; yield return W(4.3f); _h.Rest(); _t.Expect(!_p.IsAlive, $"holding a live grenade is fatal ({_p.Health:0} health left)");
        }

        IEnumerator FirstPicture()
        {
            // The first picture of a new life used to show a place nobody had been to, through the lens and past the gun of the old one.
            yield return Fresh("longbow"); _h.Ads = true; yield return W(0.9f); _p.ApplyDamage(new DamageInfo { Amount = 9000, Type = DamageType.World, Point = _p.BodyCenter, Direction = Vector3.down }); yield return W(0.15f); _h.Rest(); _t.Expect(!_p.IsAlive, "dead before the respawn");
            _p.Spawn(Home + new Vector3(0, 0, 6), 135, new Loadout { primary = "longbow", secondary = "" }); var eye = _p.View.World.transform; var (at, turn, lens) = (eye.position, eye.eulerAngles.y, _p.View.World.fieldOfView); var gun = _p.GunView.Rig.transform; var (hold, tilt) = (gun.localPosition, gun.localRotation); var body = _p.transform.position; yield return null;
            _t.Expect(new Vector2(at.x - body.x, at.z - body.z).magnitude < 0.05f && at.y - body.y is > 1.4f and < 1.9f && Mathf.Abs(Mathf.DeltaAngle(turn, 135)) < 1f, $"the first picture is taken at the new place (eye at {at - body:0.00} from the feet, looking {turn:0})");
            _t.Expect(Mathf.Abs(lens - _p.View.World.fieldOfView) < 0.5f, $"with the lens of the hip ({lens:0.0}, next picture {_p.View.World.fieldOfView:0.0} degrees)"); _t.Expect(Vector3.Distance(hold, gun.localPosition) < 0.05f && Quaternion.Angle(tilt, gun.localRotation) < 8f, $"and the gun still on its way up ({Vector3.Distance(hold, gun.localPosition) * 100:0} cm, {Quaternion.Angle(tilt, gun.localRotation):0} degrees from the next picture)");
        }

        IEnumerator Bodies()
        {
            // After a self-revive the player used to stay prone.
            yield return Fresh("p9"); _p.SetDowned(true); yield return W(0.6f); _t.Expect(_p.Stance == Stance.Prone, "downed is prone"); _p.SetDowned(false); yield return W(0.5f); _t.Expect(_p.Stance == Stance.Stand, $"back up after a revive ({_p.Stance})");

            // The lunge used to leave its speed behind: gliding on after a knife kill, for metres on the ground and for a whole jump in the air.
            foreach (var air in new[] { false, true })
            {
                yield return Fresh("p9"); var victim = Dummy.Place(Home + new Vector3(0, 0, air ? 3.7f : 2.6f)); _h.Move = Vector2.up; if (air) { yield return W(0.12f); _h.Jump = true; yield return W(0.12f); _h.Jump = false; } _h.Melee = true; yield return W(0.17f); _h.Melee = false; var fast = 0f; for (var u = 0f; u < 0.25f; u += Time.deltaTime) { yield return null; fast = Mathf.Max(fast, _p.Motor.Speed); }
                _t.Expect(!victim.IsAlive && fast < 5.6f, $"{(air ? "air" : "ground")} knife lunge ends with the kill (then {fast:0.0} m/s, victim {(victim.IsAlive ? "alive" : "dead")})"); Object.Destroy(victim.gameObject); _h.Rest(); yield return W(0.6f);
            }

            // Your own arms used to hide the enemy from the crosshair.
            yield return Fresh("carbine"); var target = Dummy.Place(Home + new Vector3(0, 0, 15)); foreach (var ads in new[] { false, true }) { _h.Ads = ads; yield return W(0.5f); var red = 0; for (var k = 0; k < 20; k++) { Aim(target.transform.position + Vector3.up * 1.25f); yield return null; if (HudState.TargetIsEnemy) red++; } _t.Expect(red >= 19, $"crosshair knows an enemy {(ads ? "aiming" : "from the hip")} ({red} of 20 frames)"); }
            Object.Destroy(target.gameObject);

            // A fatal landing with the trigger held could fire one more shot after death. The rate is raised so that a shot is due on every frame, the landing frame too.
            yield return Fresh("carbine"); _p.Modifiers.InfiniteAmmo = true; _p.Modifiers.FireRate = 8f; _p.Teleport(Home + Vector3.up * 16f, 0); _h.Fire = true; var end = Time.time + 3f; while (_p.IsAlive && Time.time < end) yield return null; yield return W(0.3f); _h.Rest(); _t.Expect(!_p.IsAlive && _shots.Count > 0 && _shots.All(s => s.alive), $"the dead do not shoot ({_shots.Count(s => !s.alive)} of {_shots.Count} after death)");
        }

        IEnumerator Flames()
        {
            // The flamethrower used to roar on after death, and to break every frame of the next match when a scene was loaded while it fired.
            bool Roaring() => typeof(SpecialFire).GetField("_roar", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null) != null;
            var victim = Dummy.Place(Home + new Vector3(0, 0, 3), 5000f); yield return Fresh("inferno"); _h.Fire = true; yield return W(0.5f); var before = Roaring(); _p.ApplyDamage(new DamageInfo { Amount = 1000, Direction = Vector3.back }); yield return W(0.4f); _t.Expect(before && !Roaring(), $"the flame dies with its owner (was on {before}, still on {Roaring()})");
            var health = victim.Health; yield return W(1f); _t.Expect(victim.Health < health, "what is burning keeps burning"); yield return W(2.5f); health = victim.Health; yield return W(0.6f); _t.Expect(Mathf.Approximately(victim.Health, health), "and goes out in time"); Object.Destroy(victim.gameObject);

            yield return Fresh("inferno"); _h.Fire = true; yield return W(0.5f); var broken = 0; void Count(string m, string s, LogType l) { if (l == LogType.Exception) broken++; } Application.logMessageReceived += Count;
            yield return SceneManager.LoadSceneAsync(Scene); yield return null; _p = ScriptedInput.Enter(out _h, Home, 0); yield return W(1.2f); _h.Ads = true; yield return W(0.6f); Application.logMessageReceived -= Count;
            _t.Expect(broken == 0 && HudState.AdsProgress > 0.95f, $"a scene loaded while firing plays on ({broken} exceptions, HUD aim {HudState.AdsProgress:0.00})"); _h.Rest();
        }
    }
}
