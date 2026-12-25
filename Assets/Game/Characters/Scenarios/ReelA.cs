using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>
    /// Reel A: soldiers seen from outside, on the real maps. The numbers and their titles are listed in docs/REVIEW_REEL.md, how reels work too.
    /// The staged ones move with the bots' own speeds (BotMotor) and are hit by real bullets; the two fights at the end are real matches.
    /// </summary>
    public class ReelA : Scenario
    {
        public override string Scene => Dock;
        const string Dock = "MP_Drydock", Sand = "MP_Outpost";
        const float Walking = 2.9f, Running = 5.3f, Sideways = 4.9f, Backwards = 4.6f, Sprinting = 7.4f, Crouched = 2.9f, Gravity = 21f, Leap = 6.64f;

        /// <summary>A stage: he starts at At and faces Yaw; the camera stands on his Side, 1 = right, -1 = left.</summary>
        readonly struct Stage { public readonly Vector3 At; public readonly float Yaw; public readonly int Side; public Stage(float x, float y, float z, float yaw, int side) { At = new Vector3(x, y, z); Yaw = yaw; Side = side; } public Vector3 Go(float ahead, float right = 0, float up = 0) => At + Quaternion.Euler(0, Yaw, 0) * new Vector3(right * Side, up, ahead); }

        static readonly Stage Roof = new(5, 6.67f, 10.1f, 90, 1), Yard = new(26, 0, 7.4f, 45, 1), Stairs = new(-16, 0.2f, -17.9f, 90, 1), Outside = new(35.1f, 0.22f, -30.9f, 0, 1), Open = new(-9.9f, 0.33f, 6.7f, 0, 1), Block = new(10.6f, 0.21f, 4.2f, 270, -1);
        /// <summary>The same place, but he faces the other way and starts so far along it: the camera sees his left hand.</summary>
        static Stage Turned(Stage s, float ahead) { var p = s.Go(ahead); return new Stage(p.x, p.y, p.z, s.Yaw + 180, -s.Side); }

        ScenarioRunner _t; Camera _cam; DummyActor _a; Vector3 _want; bool _stay; readonly List<GameObject> _cast = new();
        static WaitForSeconds W(float s) => new(s);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return On(Dock, Drydock()); yield return On(Sand, Outpost()); yield return Fight("A29", "Bots fighting on Drydock", Dock, 11); yield return Fight("A30", "Bots fighting on Outpost", Sand, 12);
        }

        // ------------------------------------------------------------ stagecraft
        IEnumerator On(string map, IEnumerator what)
        {
            if (SceneManager.GetActiveScene().name != map) { yield return SceneManager.LoadSceneAsync(map); yield return null; } _cam = Reel.Eye(Vector3.up * 2, Vector3.forward, 45); yield return W(0.5f); yield return what;
        }
        /// <summary>The ground under the feet, felt and followed as bots do it.</summary>
        static float Feet(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.9f, Vector3.down, out var h, 1.9f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? Smooth.Damp(p.y, h.point.y, 0.025f, Time.deltaTime) : p.y;
        DummyActor Man(Vector3 at, float yaw, int body, Team team, string gun, float aim = 1f)
        {
            var a = DummyActor.Make("Soldier", at, yaw, body, team); a.Soldier.SetWeapon(WeaponCatalog.Get(gun)); a.Ground = Feet; a.AimWeight = aim; _cast.Add(a.gameObject); return a;
        }
        void Clear() { foreach (var g in _cast) if (g) Object.Destroy(g); _cast.Clear(); _done.Clear(); _want = Vector3.zero; _stay = false; }

        /// <summary>Films one man. each(seconds) sets what he wants; the camera keeps its distance to where he is, or looks at one spot when still.</summary>
        IEnumerator Film(string number, string title, string look, float seconds, Stage s, Vector3 eye, Action<float> each, bool follow = true, float height = 0.95f, float fov = 42)
        {
            var k = 0f; var spot = _a.transform.position; Aim(); yield return W(0.5f); var film = _t.Film(number, title, seconds, _cam, look: look);
            while (!film.Done) { each?.Invoke(k); if (_a.IsAlive) _a.Move = Vector3.MoveTowards(_a.Move, _want, 46f * Time.deltaTime); Aim(); yield return null; k += Time.deltaTime; } Clear(); yield return null;
            void Aim() { if (_a.IsAlive) spot = _a.transform.position; else if (!_stay) { var h = _a.Soldier.Rig[Bone.Hips].position; spot = Smooth.Damp(spot, new Vector3(h.x, spot.y, h.z), 0.12f, Time.deltaTime); } var o = follow ? spot : s.At; var q = Quaternion.Euler(0, s.Yaw, 0); _cam.Aim(o + q * new Vector3(eye.x * s.Side, eye.y, eye.z), o + Vector3.up * height, fov); }
        }

        /// <summary>One round from his gun as a bot fires it: bullet, flash, shell, kick.</summary>
        void Fire(DummyActor a, string gun, Vector3? at = null)
        {
            var d = WeaponCatalog.Get(gun); var eye = a.transform.position + Vector3.up * 1.62f; var way = at is { } to ? (to - eye).normalized : a.AimDirection; var port = a.GetComponentInChildren<WorldWeapon>(); var id = Ballistics.NextShotId();
            for (var i = 0; i < Mathf.Max(1, d.pellets); i++) Ballistics.Fire(new Shot { Shooter = a, Weapon = d, Origin = eye, Direction = d.pellets > 1 ? Ballistics.Spread(way, d.pelletSpread) : way, VisualOrigin = a.Soldier.Muzzle.position, DamageMul = 1f, ShotId = id, ShowTracer = d.IsSniper || i == 0 });
            GameEvents.RaiseShot(new ShotEvent { Shooter = a, Weapon = d, Origin = eye, Direction = way }); Services.Vfx.MuzzleFlash(a.Soldier.Muzzle, d, false); if (port && port.ejectPort) Services.Vfx.Shell(port.ejectPort, d, a.Velocity, false); a.Soldier.PlayFire();
        }
        static Vector3 Part(DummyActor a, HitZone zone) { Physics.SyncTransforms(); return a.GetComponentsInChildren<Hitbox>().First(h => h.Zone == zone).GetComponent<Collider>().bounds.center; }
        /// <summary>True once, as soon as the clock has passed the moment.</summary>
        readonly HashSet<string> _done = new(); bool At(float now, float moment, string what) => now >= moment && _done.Add(what);

        // ------------------------------------------------------------ the maps
        static readonly Vector3 Near = new(2.7f, 1.45f, 1.9f), Mid = new(3.9f, 1.4f, 1.6f); const string rifle = "carbine";

        IEnumerator Drydock()
        {
            if (_t.Wants("A03")) { _a = Man(Roof.At, Roof.Yaw, 0, Team.Bravo, rifle); yield return Film("A03", "Running", "Do his feet push him forward, or does he glide?", 3.2f, Roof, new Vector3(3.6f, 1.45f, 2.2f), k => _want = Vector3.forward * (k < 2.6f ? Running : 0)); }
            if (_t.Wants("A04")) { _a = Man(Roof.At, Roof.Yaw, 1, Team.Bravo, rifle); yield return Film("A04", "Sprinting", "Does he look fast and heavy?", 2.8f, Roof, new Vector3(3.9f, 1.4f, 2.4f), k => { _a.Sprint = k < 1.9f; _want = Vector3.forward * (k < 1.9f ? Sprinting : 0); }); }
            if (_t.Wants("A05")) { _a = Man(Roof.Go(4), Roof.Yaw + 90 * Roof.Side, 2, Team.Alpha, rifle); yield return Film("A05", "Strafing right and left, gun up", "Do the legs cross like a man's, and does the gun stay on its target?", 5f, Roof, new Vector3(4f, 1.4f, 1.6f), k => _want = Vector3.right * Roof.Side * (k < 1.6f ? -Sideways : k < 3.4f ? Sideways : k < 4.2f ? -Sideways : 0)); }
            if (_t.Wants("A08")) { _a = Man(Roof.At, Roof.Yaw, 0, Team.Alpha, rifle); _done.Clear(); yield return Film("A08", "Sprint, slide, up again", "Is he on the ground, and does he get up well?", 3f, Roof, new Vector3(3.9f, 1.2f, 2.2f), k => { var slide = k is > 0.8f and < 1.5f; _a.Sprint = k < 0.8f; _a.Slide = slide; _want = Vector3.forward * (k < 0.8f ? Sprinting : slide ? Mathf.Lerp(10f, 4.5f, (k - 0.8f) / 0.7f) : k < 2.1f ? Running : 0); if (slide) _a.Move = _want; }, height: 0.75f); }
            if (_t.Wants("A11")) { var c = Stairs; _a = Man(c.At, c.Yaw, 2, Team.Alpha, rifle, 0.25f); yield return Film("A11", "Stairs, up and down again", "Do the feet meet the steps?", 6.2f, c, new Vector3(3.8f, 1.5f, 1f), k => { _want = Vector3.forward * (k < 2.2f ? Running : k is > 2.9f and < 5.6f ? Walking : 0); _a.Turn = k is > 2.3f and < 2.8f ? 360 : 0; }); }
            if (_t.Wants("A14")) { _a = Man(Yard.Go(5), Yard.Yaw, 0, Team.Alpha, "ak"); yield return Film("A14", "Firing a rifle", "Does the shoulder take the kick?", 3f, Yard, Near, k => Burst(k, "ak", 0.5f, 6), height: 1.15f); }
            if (_t.Wants("A15")) { _a = Man(Yard.Go(5), Yard.Yaw, 1, Team.Alpha, "p9"); yield return Film("A15", "Firing a pistol", "Are the hands right?", 3f, Yard, Near, k => { for (var i = 0; i < 4; i++) Shoot(k, "p9", 0.5f + i * 0.4f); }, height: 1.15f); }
            if (_t.Wants("A26")) { _a = Man(Yard.Go(4), Yard.Yaw, 1, Team.Alpha, "smg45"); var f = Foe(Yard, "spx", 6.6f, 0); yield return Film("A26", "Killed: shotgun from two steps away", "Is there enough force in it?", 3.4f, Yard, new Vector3(4.6f, 1.4f, 1.4f), k => Hit(k, 0.7f, f, "spx", HitZone.Chest), height: 0.9f); }
            if (_t.Wants("A27")) { _a = Man(Yard.Go(4), Yard.Yaw + 90 * Yard.Side, 0, Team.Alpha, "longbow"); var f = Foe(Yard, "longbow", 15); yield return Film("A27", "Killed: sniper, from the side", "Does it look like a heavy bullet?", 3.4f, Yard, Mid, k => Hit(k, 0.7f, f, "longbow", HitZone.Chest), height: 0.8f); }
            if (_t.Wants("A28"))
            {
                _stay = true; _a = Man(Yard.Go(1), Yard.Yaw, 4, Team.Alpha, "carbine"); var f = Foe(Yard, "carbine", 15); yield return Film("A28", "Killed: a grenade at his feet", "Is he thrown, and does he land like a body?", 4f, Yard, new Vector3(5f, 1.5f, 1.8f), k => { _want = Vector3.forward * (_a.IsAlive ? Running : 0); if (At(k, 0.3f, "frag")) Throwables.Current?.Throw(f, LethalType.Frag, Yard.Go(1 + Running * 0.8f + 0.9f, -0.8f, 0.3f), Vector3.zero, 0.5f); }, height: 0.8f);
            }
        }
        IEnumerator Outpost()
        {
            if (_t.Wants("A01")) { _a = Man(Outside.At, Outside.Yaw, 1, Team.Alpha, "carbine", 0.25f); yield return Film("A01", "Soldier: walk, sprint, stop", "Do the feet slide? Does he look heavy?", 4.6f, Outside, new Vector3(3.8f, 1.45f, 2f), k => { _a.Sprint = k is > 1.8f and < 3.1f; _want = Vector3.forward * (k < 1.8f ? Walking : k < 3.1f ? Sprinting : 0); }); }
            if (_t.Wants("A06")) { _a = Man(Outside.Go(10), Outside.Yaw, 3, Team.Alpha, rifle); yield return Film("A06", "Walking backwards, gun up", "Does he feel his way back, or moonwalk?", 3.4f, Outside, new Vector3(3.6f, 1.4f, 2.4f), k => _want = Vector3.back * (k < 1.6f ? Backwards : k < 2.8f ? Walking : 0)); }
            if (_t.Wants("A07")) { _a = Man(Outside.Go(2), Outside.Yaw, 1, Team.Alpha, rifle); yield return Film("A07", "Crouching down, sneaking, standing up", "Do the knees and the back bend like a man's?", 5.2f, Outside, new Vector3(3.3f, 1.25f, 2.1f), k => { _a.Pose = k is > 0.6f and < 4.2f ? Stance.Crouch : Stance.Stand; _want = Vector3.forward * (k is > 1.3f and < 3.7f ? Crouched : 0); }, height: 0.8f); }
            if (_t.Wants("A09")) { _a = Man(Outside.At, Outside.Yaw, 2, Team.Bravo, rifle); _done.Clear(); yield return Film("A09", "Running jump and landing", "Does he gather himself before, and take the weight after?", 3f, Outside, new Vector3(4.1f, 1.4f, 2.2f), k => { _want = Vector3.forward * (k < 2.2f ? Running : 0); Hop(k, 0.9f); }); }
            if (_t.Wants("A10"))
            {
                var c = Block; _a = Man(c.At, c.Yaw, 0, Team.Bravo, rifle); yield return Film("A10", "Climbing over sandbags", "Do hands and knees help, or does he float up?", 3.4f, c, new Vector3(3.9f, 1.6f, 1.6f), k => { _want = Vector3.forward * (k < 0.5f ? Running : k is > 1.3f and < 2.4f ? Walking : 0); Mount(k, 0.5f, 3.1f + 0.3f); Edge(); });
            }
            if (_t.Wants("A12")) { _a = Man(Open.Go(8), Open.Yaw + 60 * Open.Side, 1, Team.Bravo, rifle); yield return Film("A12", "Turning on the spot", "Do the feet follow the shoulders the way they should?", 5f, Open, new Vector3(3.4f, 1.4f, 1.8f), k => _a.Turn = k < 0.5f ? 0 : k < 2f ? 90 : k < 2.5f ? 0 : k < 3.1f ? -220 : 0); }
            if (_t.Wants("A13")) { _a = Man(Open.Go(8), Open.Yaw + 20 * Open.Side, 3, Team.Bravo, rifle); yield return Film("A13", "Aiming high and low", "Does the whole back work, or only the arms?", 4.6f, Open, new Vector3(3.2f, 1.4f, 1.6f), k => _a.AimUp = k < 0.5f ? 0 : k < 1.9f ? Mathf.SmoothStep(0, 55, (k - 0.5f) / 0.8f) : Mathf.SmoothStep(55, -50, (k - 1.9f) / 1.2f)); }
            if (_t.Wants("A16")) { _a = Man(Open.Go(8), Open.Yaw, 1, Team.Bravo, "spx"); yield return Film("A16", "Firing a pump shotgun", "Should his left hand work the pump?", 3f, Open, Near, k => { Shoot(k, "spx", 0.5f); Shoot(k, "spx", 1.3f); }, height: 1.15f); }
            if (_t.Wants("A17")) { _a = Man(Open.Go(8), Open.Yaw, 2, Team.Bravo, "longbow"); yield return Film("A17", "Firing a bolt-action rifle", "Should his right hand work the bolt?", 3.6f, Open, Near, k => { Shoot(k, "longbow", 0.5f); Shoot(k, "longbow", 2f); }, height: 1.15f); }
            var back = Turned(Open, 8);
            if (_t.Wants("A18")) { _a = Man(back.At, back.Yaw, 3, Team.Alpha, rifle, 0.25f); yield return Film("A18", "Reloading, a magazine", "Can you see what his hands do?", 3f, back, Near, k => { if (At(k, 0.4f, "reload")) _a.Soldier.PlayReload(WeaponCatalog.Get(rifle).reloadEmptyTime); }, height: 1.15f); }
            if (_t.Wants("A19")) { _a = Man(back.At, back.Yaw, 0, Team.Bravo, "spx", 0.25f); yield return Film("A19", "Reloading, shells", "Shell by shell, or a magazine that is not there?", 5f, back, Near, k => { if (At(k, 0.4f, "reload")) _a.Soldier.PlayReload(WeaponCatalog.Get("spx").reloadTime); }, height: 1.15f); }
            if (_t.Wants("A20")) { _a = Man(back.At, back.Yaw, 4, Team.Alpha, rifle, 0.25f); yield return Film("A20", "Throwing a grenade", "Is there a real throw in it?", 3f, back, new Vector3(3.2f, 1.45f, 1.8f), k => { if (At(k, 0.4f, "throw")) _a.Soldier.PlayThrow(); if (At(k, 0.9f, "gone")) Throwables.Current?.Throw(_a, LethalType.Frag, _a.transform.position + Vector3.up * 1.62f + _a.transform.forward * 0.35f, _a.transform.forward * 13 + Vector3.up * 5); }, height: 1.1f); yield return W(2.5f); }
            if (_t.Wants("A21")) yield return Melee("A21", "Knife stab, seen from the side", "Does the stab reach him, and does he feel it?", "knife", Open);
            if (_t.Wants("A40")) yield return Melee("A40", "A blow with the rifle in the hands", "Is there weight in it?", rifle, Turned(Open, 16.4f));
            if (_t.Wants("A22")) { _a = Man(Outside.Go(4), Outside.Yaw, 1, Team.Bravo, "carbine"); _a.ResetHealth(1000); var f = Foe(Outside, "carbine", 14); yield return Film("A22", "Hit by three bullets, still standing", "Do you see that it hurt?", 3f, Outside, Near, k => { Hit(k, 0.6f, f, "carbine", HitZone.Chest); Hit(k, 1.1f, f, "carbine", HitZone.Arm); Hit(k, 1.7f, f, "carbine", HitZone.Stomach); }, height: 1.1f); }
            if (_t.Wants("A23")) { _a = Man(Outside.Go(1), Outside.Yaw, 2, Team.Bravo, "carbine"); _a.ResetHealth(20); var f = Foe(Outside, "carbine", 15); yield return Film("A23", "Killed: shot in the head", "Does the hit go through him?", 3.6f, Outside, Mid, k => { _want = Vector3.forward * (_a.IsAlive ? Walking : 0); Hit(k, 0.7f, f, "carbine", HitZone.Head); }, height: 0.8f); }
            if (_t.Wants("A24")) { _a = Man(Outside.At, Outside.Yaw, 0, Team.Bravo, "ak"); var f = Foe(Outside, "ak", 16); yield return Film("A24", "Killed: a burst in the chest while running", "Do speed and bullets both show in the fall?", 3.8f, Outside, Mid, k => { _want = Vector3.forward * Running; for (var i = 0; i < 5; i++) Hit(k, 0.7f + i * 0.094f, f, "ak", HitZone.Chest); }, height: 0.8f); }
            if (_t.Wants("A25")) { _a = Man(Outside.At, Outside.Yaw, 1, Team.Bravo, "smg9"); _a.ResetHealth(45); var f = Foe(Outside, "smg9", 14); yield return Film("A25", "Killed: shot in the legs while sprinting", "Do the legs go first?", 3.6f, Outside, Mid, k => { _a.Sprint = true; _want = Vector3.forward * Sprinting; for (var i = 0; i < 5; i++) Hit(k, 0.7f + i * 0.063f, f, "smg9", HitZone.Leg); }, height: 0.7f); }
            // Portraits, in the sun.
            var o = Open; IEnumerator Settle() { _cam.Aim(o.Go(8, 3.6f, 1.15f), o.Go(8, 0, 0.93f), 34); yield return W(0.8f); }
            if (_t.Wants("A02")) { for (var i = 0; i < 6; i++) Man(o.Go(8.5f - i * 0.95f + 2.4f), o.Yaw + 90, i % 3, i < 3 ? Team.Alpha : Team.Bravo, i % 2 == 0 ? "carbine" : "longbow", 0.25f); _cam.Aim(o.Go(8.5f, 5.2f, 1.45f), o.Go(8.5f, 0, 0.95f), 42); yield return W(0.8f); yield return _t.Still("A02", "Both teams side by side", look: "Can you tell friend from foe at a glance?"); Clear(); yield return null; }
            for (var i = 0; i < 9; i++)
            {
                var n = "A" + (31 + i); if (!_t.Wants(n)) continue; var team = i < 5 ? Team.Alpha : Team.Bravo; var body = i < 5 ? i : i - 5; Man(o.Go(8.5f), o.Yaw + 90, body, team, "carbine", 0.25f); Man(o.Go(7.5f), o.Yaw - 90, body, team, "carbine", 0.25f); yield return Settle(); yield return _t.Still(n, $"{(i < 5 ? "Alpha" : "Bravo")}, body {body + 1}: front and back", look: "Face, hands, gear: would you believe him?"); Clear(); yield return null;
            }
        }

        /// <summary>As bots do it (BotGun): the order at 1.9 m, where they begin, the blow 0.14 s later.</summary>
        IEnumerator Melee(string number, string title, string look, string with, Stage s)
        {
            const float Far = 1.9f; var m = s.Go(8.1f); var middle = new Stage(m.x, m.y, m.z, s.Yaw, s.Side); _a = Man(s.Go(8.7f - Far), s.Yaw, 2, Team.Alpha, with, 0.5f); var foe = Man(s.Go(8.7f), s.Yaw + 180 - 30 * s.Side, 2, Team.Bravo, "ak", 0.25f);
            yield return Film(number, title, look, 3.4f, middle, new Vector3(4.3f, 1.4f, 0.6f), k =>
            {
                if (At(k, 0.6f, "stab")) _a.Soldier.PlayMelee(foe); if (!At(k, 0.74f, "hit")) return; var way = _a.transform.forward; Services.Vfx.Stab(foe.BodyCenter + new Vector3(-way.x * 0.15f, 0.12f, -way.z * 0.15f), -way);
                foe.ApplyDamage(new DamageInfo { Amount = 135, Type = DamageType.Melee, Zone = HitZone.Chest, Point = foe.BodyCenter, Direction = way, Normal = -way, Attacker = _a, Weapon = WeaponCatalog.Get("knife"), Distance = Far, ShotId = Ballistics.NextShotId(), Force = 90 });
            }, follow: false, height: 0.85f);
        }

        // ------------------------------------------------------------ what they need
        void Shoot(float now, string gun, float when) { if (At(now, when, gun + when)) Fire(_a, gun); }
        void Burst(float now, string gun, float when, int rounds) { for (var i = 0; i < rounds; i++) Shoot(now, gun, when + i * 60f / WeaponCatalog.Get(gun).rpm); }
        /// <summary>A jump as bots make it.</summary>
        void Hop(float now, float when) { if (At(now, when, "hop")) { _a.Lift = true; _a.Rise = Leap; } else if (_a.Lift) { _a.Rise -= Gravity * Time.deltaTime; if (_a.Rise < 0 && Physics.Raycast(_a.transform.position + Vector3.up * 0.9f, Vector3.down, out var h, 0.9f - _a.Rise * Time.deltaTime, Layers.MoveMask, QueryTriggerInteraction.Ignore)) { _a.transform.position = h.point; _a.Lift = false; _a.Rise = 0; } } }

        /// <summary>Whoever shoots at him stands out of the picture, in front of him.</summary>
        DummyActor Foe(Stage s, string gun, float ahead, float side = -0.6f) => Man(s.Go(ahead, side), s.Yaw + 180, 1, _a.Team == Team.Alpha ? Team.Bravo : Team.Alpha, gun);
        void Hit(float now, float when, DummyActor by, string gun, HitZone zone) { if (_a.IsAlive && At(now, when, gun + when)) Fire(by, gun, Part(_a, zone)); }
        /// <summary>A climb as bots make it: up first, then forward (BotMotor.StepLink).</summary>
        void Mount(float now, float when, float ahead)
        {
            if (now < when) return; var c = Block; if (At(now, when, "mount")) { _from = _a.transform.position; _top = c.Go(ahead); _top.y = Physics.Raycast(_top + Vector3.up * 3, Vector3.down, out var h, 4, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? h.point.y : _from.y; _a.Lift = true; _a.Soldier.PlayClimb(_from, _top, 0.3f + 0.14f * (_top.y - _from.y)); }
            var time = 0.3f + 0.14f * (_top.y - _from.y); var u = (now - when + Time.deltaTime) / time; if (u >= 1f + Time.deltaTime / time) { if (At(now, when, "up")) { _a.transform.position = _top; _a.Lift = false; _a.Rise = 0; _a.Move = Vector3.zero; } return; }
            var p = Vector3.Lerp(_from, _top, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1f, u))); p.y = Mathf.Lerp(_from.y, _top.y, Mathf.SmoothStep(0, 1, u / 0.7f)); var v = (p - _a.transform.position) / Time.deltaTime; _a.Rise = v.y; _a.Move = _want = Quaternion.Inverse(_a.transform.rotation) * new Vector3(v.x, 0, v.z);
        }
        Vector3 _from, _top;
        /// <summary>Nothing under the feet: he falls, and lands.</summary>
        void Edge() { if (!_a.Lift && _done.Contains("up") && !Physics.Raycast(_a.transform.position + Vector3.up * 0.5f, Vector3.down, 0.9f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) { _a.Lift = true; _a.Rise = 1.5f; _done.Add("hop"); } if (_done.Contains("hop")) Hop(0, 1); }

        // ------------------------------------------------------------ real fights
        Actor _hero, _foe, _killer;
        void OnShot(ShotEvent e)
        {
            if (_hero || Time.timeSinceLevelLoad < 9f || !e.Shooter) return; _foe = Seen(e.Shooter, e.Direction, 14f); if (_foe && Vector3.Distance(_foe.BodyCenter, e.Origin) > 6f) _hero = e.Shooter;
        }
        void OnKill(KillInfo k) { if (k.Victim == _hero) _killer = k.Killer; }
        static Actor Seen(Actor by, Vector3 way, float angle) => Actor.All.Where(a => a.IsAlive && a.IsHostileTo(by) && Vector3.Distance(a.BodyCenter, by.EyePosition) < 30f && Vector3.Angle(way, a.BodyCenter - by.EyePosition) < angle && !Physics.Linecast(by.EyePosition, a.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore)).OrderBy(a => Vector3.Distance(a.BodyCenter, by.EyePosition)).FirstOrDefault();

        /// <summary>A match of bots. The camera goes behind the first who has an enemy in front of his gun; when he falls it stays a moment and goes on with the one who shot him.</summary>
        IEnumerator Fight(string number, string title, string map, int seed)
        {
            if (!_t.Wants(number)) yield break; var before = GameSession.Config; GameSession.Config = new MatchConfig { scene = map, friendlyBots = 6, enemyBots = 6, difficulty = BotDifficulty.Hardened, scoreLimit = 200, spectate = true }; Random.InitState(seed); _hero = _foe = _killer = null; GameEvents.ShotFired += OnShot; GameEvents.ActorKilled += OnKill;
            yield return SceneManager.LoadSceneAsync(map); yield return null; _cam = Reel.Eye(Vector3.up * 3, Vector3.forward, 60); yield return _t.Until(() => _hero, 90f, "somebody fights"); GameEvents.ShotFired -= OnShot; if (!_hero) yield break;
            var way = (_foe.BodyCenter - _hero.BodyCenter).normalized; var fell = 0f; Aim(1f); var film = _t.Film(number, title, 9, _cam, look: "Does it all hold together: feet, guns, hits, falls?");
            while (!film.Done)
            {
                Local.View = _cam; if (!_hero.IsAlive) { fell += Time.deltaTime; if (fell > 1.3f && _killer && _killer.IsAlive) { _hero = _killer; _killer = _foe = null; fell = 0; } } else if (!_foe || !_foe.IsAlive) _foe = Seen(_hero, _hero.AimDirection, 50f); Aim(Time.deltaTime); yield return null;
            }
            GameEvents.ActorKilled -= OnKill; GameSession.Config = before;
            void Aim(float dt)
            {
                var to = _foe && _foe.IsAlive && _hero.IsAlive ? _foe.BodyCenter - _hero.BodyCenter : _hero.AimDirection; to.y = 0; way = Vector3.Slerp(way, to.normalized, 1f - Mathf.Pow(2f, -dt / 0.25f)); way.y = 0; way.Normalize(); var head = _hero.transform.position + Vector3.up * 1.6f; var back = head - way * 3.1f + Vector3.Cross(Vector3.up, way) * 1.3f + Vector3.up * 0.2f; var d = back - head;
                if (Physics.SphereCast(head, 0.2f, d.normalized, out var h, d.magnitude, Layers.SightMask, QueryTriggerInteraction.Ignore)) back = head + d.normalized * Mathf.Max(0.6f, h.distance); _cam.Aim(back, head + way * 7f - Vector3.up * 0.7f, 58);
            }
        }
    }
}
