using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>Reel G: guns in the hand, on the real maps. The numbers and their titles are listed in docs/REVIEW_REEL.md, how reels work too.</summary>
    public class ReelG : Scenario
    {
        public override string Scene => Dock;
        const string Dock = "MP_Drydock", Sand = "MP_Outpost", Night = "ZM_Blackridge";

        /// <summary>Where the player stands and looks. Pitch: up is positive.</summary>
        readonly struct Spot { public readonly Vector3 At; public readonly float Yaw, Pitch; public Spot(float x, float y, float z, float yaw, float pitch = 0) { At = new Vector3(x, y, z); Yaw = yaw; Pitch = pitch; } }
        static readonly Spot DockLane = new(-13, 6.67f, 10.1f, 90), DockWall = new(34, 0, 17.1f, 90), DockCartons = new(30, 0, -4.9f, 0, -10), SandLane = new(-9.9f, 0.33f, 6.7f, 0), SandOver = new(10.6f, 0.21f, 4.1f, 270, -10), SandThrow = new(-9.9f, 0.33f, 6.7f, 0, -12), SandLong = new(35.1f, 0.22f, -30.9f, 0), NightLane = new(1.2f, 0, 11.7f, 315);

        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h;
        static WaitForSeconds W(float s) => new(s);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; GameSettings.Data.autoSprint = false; GameSettings.Data.trackpadRecoil = int.Parse(ScenarioRunner.Arg("-hsRecoil", "1"));   // 0: as with a mouse
            yield return On(Dock, Drydock()); yield return On(Sand, Outpost()); yield return On(Night, Blackridge());
            GameSettings.Data.autoSprint = true;
        }

        // ------------------------------------------------------------ hands
        IEnumerator On(string map, IEnumerator what)
        {
            if (SceneManager.GetActiveScene().name != map) { yield return SceneManager.LoadSceneAsync(map); yield return null; }
            _p = ScriptedInput.Enter(out _h, Vector3.zero, 0); _p.Invulnerable = true; _h.Touch = true; yield return W(0.5f); yield return what;   // Touch: the owner plays on the trackpad
        }
        /// <summary>The gun is in the hand and everything has settled, or, with raise, it is just coming up.</summary>
        IEnumerator Take(Spot s, string gun, string other = null, GunSetup gear = null, bool raise = false)
        {
            void Spawn() { _h.Rest(); Random.InitState(7); _p.Spawn(s.At, s.Yaw, new Loadout { primary = gun, secondary = other ?? (gun == "p9" ? "carbine" : "p9"), primaryGear = gear ?? new GunSetup(), tactical = TacticalType.Smoke }); _p.View.SetAim(s.Yaw, s.Pitch); HudState.Visible = false; }
            Spawn(); yield return W(_p.CurrentWeapon.drawTime + 0.8f); if (raise) Spawn();
        }
        IEnumerator Tap(Action<bool> key) { key(true); yield return W(0.05f); key(false); }
        IEnumerator Reload() { yield return Tap(b => _h.Reload = b); while (_p.Weapons.Reloading) yield return null; yield return W(0.35f); }
        /// <summary>Eight rounds from an automatic, two or three from what needs a finger for each, one where the bolt has to be worked.</summary>
        IEnumerator Shoot()
        {
            var w = _p.CurrentWeapon; if (w.weaponClass == WeaponClass.Melee) { for (var i = 0; i < 2; i++) { yield return Tap(b => _h.Fire = b); yield return W(0.6f); } yield break; }
            if (w.fireMode is FireMode.Auto or FireMode.Stream) { _h.Fire = true; yield return W(w.fireMode == FireMode.Stream ? 1f : 480f / w.rpm - 0.03f); _h.Fire = false; yield return W(0.35f); yield break; }
            var n = w.IsSniper ? 1 : w.magSize <= 2 ? 2 : w.rechamberTime > 0 ? 2 : 3; for (var i = 0; i < n; i++) { yield return Tap(b => _h.Fire = b); yield return W(Mathf.Max(0.3f, w.rechamberTime + 0.15f, 60f / w.rpm)); }
        }

        /// <summary>Where gun and hands are in every picture of a film, as number.csv with the report. Tools/review/jumps.py finds what is choppy in it.</summary>
        IEnumerator Trace(string number, FilmClip film)
        {
            var b = new StringBuilder("clip,ads,part,x,y,z,qx,qy,qz,qw,right,up\n"); var c = CultureInfo.InvariantCulture; var g = _p.GunView; var cam = _p.View.Gun; ViewmodelRig gun = null, arm = null; var parts = Array.Empty<(string name, Transform t)>();
            while (true)
            {
                yield return null; if (film.Done) break;
                if (g.Rig != gun || g.Throwing != arm)
                {
                    gun = g.Rig; arm = g.Throwing; parts = gun.GetComponentsInChildren<Transform>(true).Where(x => x.name is "gun_base" or "gun_knife" or "L_wrist" or "R_wrist").Select(x => (x.name == "gun_knife" ? "gun_base" : x.name, x)).Append(("sight", gun.sight)).ToArray();
                    if (arm) parts = parts.Append(("throw", arm.GetComponentsInChildren<Transform>(true).First(x => x.name == "L_wrist"))).ToArray();
                }
                foreach (var (name, x) in parts)
                {
                    var at = cam.transform.InverseTransformPoint(x.position); var q = Quaternion.Inverse(cam.transform.rotation) * x.rotation; var on = cam.WorldToViewportPoint(x.position);
                    b.Append(g.Playing).Append(',').Append(_p.Weapons.Ads.ToString("0.00", c)).Append(',').Append(name); foreach (var v in new[] { at.x, at.y, at.z, q.x, q.y, q.z, q.w, on.x, on.y }) b.Append(',').Append(v.ToString("0.00000", c)); b.Append('\n');
                }
            }
            File.WriteAllText(Path.Combine(_t.OutDir, number + ".csv"), b.ToString());
        }

        /// <summary>The same for every gun: raise, stand, walk, sprint, stop, aim, fire, lower, reload.</summary>
        IEnumerator Course(string number, string gun, Spot s, string look)
        {
            if (!_t.Wants(number)) yield break; yield return Take(s, gun, raise: true); var w = _p.CurrentWeapon; var film = _t.Film(number, w.displayName + (w.weaponClass == WeaponClass.Melee ? ": raise, walk, sprint, stab, slash" : ": raise, walk, sprint, aim, fire, reload"), hud: w.scopeOverlay, look: look); _t.StartCoroutine(Trace(number, film));
            yield return W(w.drawTime + 0.9f); _h.Move = Vector2.up; yield return W(0.9f); _h.Sprint = true; yield return W(1f); _h.Rest(); yield return W(0.45f);
            if (w.weaponClass != WeaponClass.Melee) { _h.Ads = true; yield return W(w.adsInTime + 0.4f); } yield return Shoot(); _h.Ads = false; yield return W(0.4f); if (w.weaponClass != WeaponClass.Melee) yield return Reload(); film.Cut();
        }
        /// <summary>Sights up, about twenty rounds, and what the gun does when it stops. Nobody pulls.</summary>
        IEnumerator Burst(string number, string gun, float seconds, string title, string look)
        {
            if (!_t.Wants(number)) yield break; yield return Take(DockLane, gun); _h.Ads = true; yield return W(Mathf.Max(0.6f, _p.CurrentWeapon.adsInTime + 0.3f)); var film = _t.Film(number, title, look: look); yield return W(0.3f); _h.Fire = true; yield return W(seconds); _h.Fire = false; yield return W(0.9f); film.Cut();
        }
        /// <summary>The last round leaves the gun, then it is loaded from empty.</summary>
        IEnumerator Empty(string number, string gun, Spot s, string look, int rounds = 1)
        {
            if (!_t.Wants(number)) yield break; yield return Take(s, gun); _p.Weapons.Current.Mag = rounds; var film = _t.Film(number, _p.CurrentWeapon.displayName + (rounds > 1 ? ": a burst to the last round, reload from empty" : ": last round, reload from empty"), look: look); yield return W(0.4f); if (rounds > 1) { _h.Fire = true; while (_p.Weapons.Current.Mag > 0) yield return null; _h.Fire = false; } else yield return Tap(b => _h.Fire = b); yield return W(Mathf.Max(0.4f, _p.CurrentWeapon.rechamberTime)); if (!_p.Weapons.Reloading) yield return Tap(b => _h.Reload = b);
            while (_p.Weapons.Reloading) yield return null; yield return W(0.5f); film.Cut();
        }

        /// <summary>A still of what he sees with the gun up.</summary>
        IEnumerator Aimed(string number, string title, string gun, Spot s, string look, string sight = "")
        {
            if (!_t.Wants(number)) yield break; yield return Take(s, gun, gear: new GunSetup { sight = sight }); var foe = _p.CurrentWeapon.scopeOverlay ? Dummy.Soldier(Ahead(s, 38, 0.6f), s.Yaw + 150, 1, "ak") : null; _h.Ads = true; yield return W(0.9f); yield return _t.Still(number, title, hud: _p.CurrentWeapon.scopeOverlay, look: look); if (foe) Object.Destroy(foe.gameObject); _h.Rest(); yield return W(0.3f);
        }
        /// <summary>A still in the middle of a reload, when the gun lies across the picture, enlarged: x and y say which spot (0 to 1, from the left and from below).</summary>
        IEnumerator Close(string number, string title, string gun, Spot s, float after, float x, float y, float times, string look, bool grenade = false)
        {
            if (!_t.Wants(number)) yield break; yield return Take(s, gun); if (grenade) _h.Lethal = true; else { _p.Weapons.Current.Mag = Mathf.Max(1, _p.Weapons.Current.MagSize / 2); yield return Tap(b => _h.Reload = b); } yield return W(after);
            var cams = _p.Camera.GetUniversalAdditionalCameraData().cameraStack.Where(c => c).Prepend(_p.Camera).ToArray(); foreach (var c in cams) { c.ResetProjectionMatrix(); c.aspect = Reel.StillWidth / (float)Reel.StillHeight; c.projectionMatrix = Matrix4x4.Scale(new Vector3(times, times, 1)) * Matrix4x4.Translate(new Vector3(1 - 2 * x, 1 - 2 * y, 0)) * c.projectionMatrix; }
            yield return _t.Still(number, title, look: look); foreach (var c in cams) { c.ResetProjectionMatrix(); c.ResetAspect(); } _h.Rest(); yield return W(0.6f);
        }

        // ------------------------------------------------------------ the maps
        IEnumerator Drydock()
        {
            yield return Course("G01", "p9", DockLane, "Does the slide follow every shot, and is the hand on the magazine when it goes in?");
            yield return Course("G04", "r357", DockLane, "Is the kick big enough for a revolver, and can you follow the rounds going in?");
            yield return Course("G05", "smg9", DockLane, "Light and quick, or a toy?");
            yield return Course("G07", "carbine", DockLane, "The gun you see most: does anything in it bother you?");
            yield return Course("G11", "sawnoff", DockLane, "Does it break open and load like a double barrel?");
            yield return Course("G13", "warden", DockLane, "Does the hand really work the bolt?");
            yield return Course("G18", "knife", DockLane, "Do the stabs have weight?");
            yield return Empty("G19", "p9", DockLane, "Does the slide stay back when it is empty?");
            yield return Burst("G03", "carbine", 1.8f, "Carbine: a long burst through the sight", "Does the gun kick like a rifle, and does everything on it stay in its place?"); yield return Burst("G48", "ak", 1.9f, "KR-74: a long burst through the sights", "Can you hold it on one spot, and does it still feel heavy?");
            yield return Burst("G49", "smg45", 1.7f, "SMG-45: a long burst through the sights", "Easy enough for a finger?"); yield return Burst("G50", "lmg", 2.4f, "HMG-60: a long burst through the sights", "Heavy, but still on the spot you look at?");
            if (_t.Wants("G25")) { yield return Take(DockLane, "carbine"); var film = _t.Film("G25", "Sprint and slide", look: "Does it feel like a slide on the ground, gun ready?"); _h.Move = Vector2.up; _h.Sprint = true; yield return W(0.9f); yield return Tap(b => _h.Crouch = b); yield return W(0.9f); _h.Sprint = false; yield return W(0.5f); _h.Rest(); yield return W(0.6f); film.Cut(); }
            if (_t.Wants("G28")) { yield return Take(DockLane, "carbine", "p9"); var film = _t.Film("G28", "Swapping: carbine, pistol, carbine", look: "Fast enough, and does each gun come up with its own weight?"); _t.StartCoroutine(Trace("G28", film)); yield return W(0.3f); yield return Tap(b => _h.Swap = b); yield return W(1.3f); yield return Tap(b => _h.Swap = b); yield return W(1.4f); film.Cut(); }
            if (_t.Wants("G32")) { yield return Take(DockWall, "ak"); _h.Move = Vector2.up; var film = _t.Film("G32", "Walking up to a wall and along it", look: "Does the gun move out of the way like a person would do it?"); yield return W(1.4f); _h.Move = new Vector2(1, 0.3f); yield return W(0.9f); _h.Move = Vector2.zero; _h.Turn = new Vector2(120, 0); yield return W(0.6f); _h.Turn = Vector2.zero; yield return W(0.5f); film.Cut(); }
            if (_t.Wants("G44")) { yield return Take(DockCartons, "smg9"); var film = _t.Film("G44", "Climbing onto a stack and jumping down", look: "Do you feel your weight going up, and coming down?"); _h.Move = Vector2.up; yield return W(0.75f); yield return Tap(b => _h.Jump = b); yield return W(2f); _h.Rest(); yield return W(0.6f); film.Cut(); }
            yield return Empty("G47", "warden", DockLane, "Can you follow every step: bolt, old magazine, new one, tap, bolt?");
            yield return Quickscope("G24", "warden", DockLane, 26, "The quicker one: do you see your hit?");
            yield return _t.Wants("G02") ? Take(DockLane, "carbine") : null; yield return _t.Still("G02", "Carbine, from the hip", look: "Metal, plastic, gloves: does it look real this close?");
            yield return Aimed("G34", "Pistol, iron sights", "p9", DockLane, "Sharp where your eye looks, and out of the way elsewhere?");
            yield return Aimed("G36", "Carbine, its own sight", "carbine", DockLane, "Enough to see around it?");
            yield return Close("G41", "R-357, close", "r357", DockLane, 1.4f, 0.47f, 0.5f, 2.4f, "Is this steel?");
        }
        IEnumerator Outpost()
        {
            yield return Course("G06", "smg45", SandLane, "Does it feel old and solid?");
            yield return Course("G08", "ak", SandLane, "Does the rifle feel heavy, and is the magazine change easy to follow?");
            yield return Course("G09", "lmg", SandLane, "Is the belt believable, and is the weight there?");
            yield return Course("G10", "spx", SandLane, "Do pump and shells go where they should?");
            yield return Course("G12", "longbow", SandLane, "The bolt, the sprint, the scope: does it feel like a real rifle?");
            yield return Course("G14", "reaper", SandLane, "Does a .50 look like a .50?");
            yield return Course("G15", "gl6", SandLane, "Can you follow how it is loaded?");
            yield return Empty("G20", "carbine", SandLane, "Do you see that it was empty: bolt back, bolt forward?");
            yield return Empty("G21", "ak", SandLane, "Is the hand on the charging handle?");
            yield return Empty("G46", "lmg", SandLane, "Does the belt run through the gun, and do you see it end?", 24);
            yield return Empty("G22", "longbow", SandLane, "Is the order right: magazine, then bolt?");
            if (_t.Wants("G26")) { yield return Take(SandLane, "ak"); var film = _t.Film("G26", "Jump and landing, standing and running", look: "Do you feel the ground when you land?"); yield return W(0.2f); yield return Tap(b => _h.Jump = b); yield return W(1.1f); _h.Move = Vector2.up; _h.Sprint = true; yield return W(0.5f); yield return Tap(b => _h.Jump = b); yield return W(1f); _h.Rest(); yield return W(0.6f); film.Cut(); }
            if (_t.Wants("G27")) { yield return Take(SandOver, "carbine"); var film = _t.Film("G27", "Climbing over sandbags", look: "Do the hands help, and does the view move the way a body would?"); _h.Move = Vector2.up; yield return W(0.42f); yield return Tap(b => _h.Jump = b); yield return W(0.8f); _h.Rest(); yield return W(0.8f); film.Cut(); }
            if (_t.Wants("G29")) { yield return Take(SandLane, "carbine"); var foe = Dummy.Soldier(Ahead(SandLane, 3.4f), SandLane.Yaw + 180, 1, "ak"); yield return W(0.4f); var film = _t.Film("G29", "A blow with the rifle in the hands", look: "Does it land on him, and is the rifle back quickly?"); _h.Move = Vector2.up; yield return W(0.35f); _h.Move = Vector2.zero; yield return Tap(b => _h.Melee = b); yield return W(0.3f); _h.Turn = new Vector2(0, -60); yield return W(0.45f); _h.Turn = Vector2.zero; yield return W(1.4f); film.Cut(); Object.Destroy(foe.gameObject); }
            yield return Close("G43", "Glove with a grenade, close", "carbine", SandLane, 0.18f, 0.53f, 0.27f, 2f, "Does the glove look worn, and are the fingers right?", true);
            if (_t.Wants("G30")) { yield return Take(SandThrow, "ak"); var film = _t.Film("G30", "Throwing a frag grenade", look: "Does the arm throw it, and is the blast worth it?"); _t.StartCoroutine(Trace("G30", film)); yield return W(0.3f); _h.Lethal = true; yield return W(0.7f); _h.Lethal = false; yield return W(4.2f); film.Cut(); }
            if (_t.Wants("G31")) { yield return Take(SandThrow, "smg9"); var film = _t.Film("G31", "Throwing a smoke grenade", look: "Does the arm throw it, and does the smoke grow well?"); _t.StartCoroutine(Trace("G31", film)); yield return W(0.3f); _h.Tactical = true; yield return W(0.5f); _h.Tactical = false; yield return W(6f); film.Cut(); }
            yield return Quickscope("G23", "longbow", SandLong, 30, "Is this the feeling: up, crack, down?");
            if (_t.Wants("G33")) { yield return Take(SandLong, "longbow"); var foe = Dummy.Soldier(Ahead(SandLong, 35), SandLong.Yaw + 160, 2, "ak"); Look(foe.transform.position + Vector3.up * 1.5f); _h.Ads = true; yield return W(0.7f); var film = _t.Film("G33", "Holding your breath in the scope", hud: true, look: "Do you notice when it gets quiet, and when he has to breathe again?"); yield return W(2f); _h.Sprint = true; yield return W(2.6f); _h.Sprint = false; yield return W(1.6f); film.Cut(); Object.Destroy(foe.gameObject); }
            yield return Aimed("G35", "Rifle, iron sights", "ak", SandLane, "Sharp where your eye looks, and out of the way elsewhere?");
            yield return Aimed("G37", "Carbine with the holo sight", "carbine", SandLane, "Is the ring clear on sand?", "holo");
            yield return Aimed("G38", "MX-9 with the 3x scope", "smg9", SandLane, "Is it a scope you would pick?", "3x");
            yield return Aimed("G45", "KR-74 with the dot sight", "ak", SandLane, "Does the glass look like glass?", "dot");
            yield return Aimed("G39", "Longbow, through the scope", "longbow", SandLong, "Do you like the scope's picture: cross, edge, blur?");
            yield return Close("G40", "KR-74, close", "ak", SandLane, 1.45f, 0.74f, 0.36f, 2f, "Is this wood and steel?"); yield return Close("G42", "Longbow, close", "longbow", SandLane, 1.35f, 0.66f, 0.34f, 2f, "Is this painted metal?");
        }
        IEnumerator Blackridge()
        {
            yield return Course("G16", "arc", NightLane, "Does it look like it could do harm?"); yield return Course("G17", "inferno", NightLane, "Is the fire hot enough at night?");
        }

        Vector3 Ahead(Spot s, float metres, float right = 0) { var p = s.At + Quaternion.Euler(0, s.Yaw, 0) * new Vector3(right, 0, metres); return Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var h, 6, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? h.point : p; }
        void Look(Vector3 at) { var d = at - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg); }
        /// <summary>Scope up, shot at once, scope down, the bolt; then the same again on the next one. The enemies stand where the rifle points.</summary>
        IEnumerator Quickscope(string number, string gun, Spot s, float metres, string look)
        {
            if (!_t.Wants(number)) yield break; yield return Take(s, gun); var w = _p.CurrentWeapon; var foes = new[] { Dummy.Soldier(Ahead(s, metres, -1f), s.Yaw + 180, 0, "ak"), Dummy.Soldier(Ahead(s, metres + 2, 2.5f), s.Yaw + 170, 2, "smg9") }; yield return W(0.3f); Look(foes[0].transform.position + Vector3.up * 1.3f); HudState.Visible = true; yield return W(0.5f);
            var film = _t.Film(number, w.displayName + ": two quickscopes", hud: true, look: look); yield return W(0.4f);
            foreach (var f in foes)
            {
                var from = _p.View.AimYaw; Vector3 To() => f.transform.position + Vector3.up * 1.3f; for (var k = 0f; k < 0.18f; k += Time.deltaTime) { Look(Vector3.Lerp(_p.EyePosition + _p.View.Forward * metres, To(), 0.25f)); yield return null; } Look(To()); _h.Ads = true; while (_p.Weapons.Ads < w.accurateAt) yield return null; yield return W(0.03f); Look(To()); yield return Tap(b => _h.Fire = b); _h.Ads = false; yield return W(w.rechamberTime + 0.45f);
            }
            film.Cut(); HudState.Visible = false; foreach (var f in foes) Object.Destroy(f.gameObject);
        }
    }
}
