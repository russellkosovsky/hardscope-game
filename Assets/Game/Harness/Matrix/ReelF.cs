using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Reel F: effects, on the four maps, F01 to F32. The places were picked by eye and stay as they are, so that before and after can be compared. How reels work: docs/REVIEW_REEL.md</summary>
    public class ReelF : ReelStage
    {
        public override MatchConfig Config => On(Outpost);

        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; yield return Enter(Outpost); Stage(-10.9f, 0.2f, -25.4f, 15); // open sand, clear sky
            yield return Try("F05", Burst("F05", "Bullet hits in sand", G(5), Vector3.up, G(4.5f, 1.3f, 0.5f))); // before the grenades scorch the place
            yield return Try("F01", Frag("F01", "Frag grenade at 15 metres", 15)); yield return Try("F14", Frag("F14", "Frag grenade at 5 metres", 5)); yield return Try("F08", Flashes("F08", "Muzzle flash by day: pistol, SMG, carbine, machine gun, shotgun, sniper"));
            yield return Try("F12", Blood()); yield return Try("F13", Head()); yield return Try("F15", Smoke()); yield return Try("F16", Inside()); yield return Try("F18", Sticky()); yield return Try("F19", Launcher()); yield return Try("F22", Mortar()); yield return Try("F23", Gunship());
            yield return Try("F26", Quiet("F26", "Outpost: the burning wreck, embers, dust and heat", new(-8.5f, 1.7f, -5.5f), new(-1.5f, 2.2f, 3), new(1.2f, 0, -0.6f)));

            if (Any("F03 F10 F11 F17 F24 F27 F30"))
            {
                yield return Enter(Drydock); Stage(31.4f, 0, 3.4f, 0); // the yard between the trailers
                yield return Try("F03", Burst("F03", "Bullet hits on metal", new(-27.82f, 1.60f, -16.07f), new(-1, 0, 0), new(-28.77f, 1.72f, -15.02f)));
                yield return Try("F30", Glazing("F30", "Drydock: a window of the shed: one round, a second, a burst, a load of shot", 4.6f, new(-24.4f, 1.6f, 22f), new(-22.7f, 2.25f, 23.05f), new(-20.15f, 2.62f, 22.3f), 46,
                    (0.2f, "carbine", new(-20.15f, 2.32f, 21.63f)), (1.1f, "carbine", new(-20.15f, 2.36f, 21.70f)), (1.9f, "carbine", new(-20.15f, 2.70f, 21.9f)), (1.98f, "carbine", new(-20.15f, 2.74f, 22.0f)), (2.06f, "carbine", new(-20.15f, 2.72f, 22.3f)), (2.14f, "carbine", new(-20.15f, 2.76f, 22.6f)), (2.22f, "carbine", new(-20.15f, 2.70f, 22.75f)), (3.1f, "spx", new(-20.15f, 2.5f, 22.9f))));
                yield return Try("F10", Tracers()); yield return Try("F11", Shells()); yield return Try("F17", Flash()); yield return Try("F27", Quiet("F27", "Drydock: evening haze and water at the quay", new(-24.6f, 1.75f, -21.2f), new(-10, 2.4f, -25), new(1.2f, 0, 0)));
                Stage(-31.8f, 0, -9.8f, 180); yield return Try("F24", Nuke()); // it ends the match, so it comes last
            }
            if (Any("F02 F04 F07 F25 F28 F31"))
            {
                yield return Enter(Highline); Stage(0, 0, 7.4f, 180);
                yield return Try("F02", Burst("F02", "Bullet hits on concrete", new(-27.86f, 1.60f, 13.80f), new(0, 0, -1), new(-28.91f, 1.72f, 12.85f))); yield return Try("F04", Burst("F04", "Bullet hits on wood", new(-23.85f, 5.64f, 13.97f), new(0, 0, -1), new(-24.90f, 5.76f, 13.02f))); yield return Try("F07", Burst("F07", "Bullet hits on glass", new(12.85f, -2.44f, 1.76f), new(-1, 0, 0), new(11.90f, -2.32f, 2.81f)));
                yield return Try("F31", Glazing("F31", "Highline: a frag grenade in front of the glazing", 4, default, new(-29.4f, 1.9f, -10.4f), new(-34.31f, 1.5f, -12.6f), 60, (0.25f, "frag", new(-31.6f, 0.15f, -13.0f))));
                yield return Try("F25", Hurt()); yield return Try("F28", Quiet("F28", "Highline: dusk over the city", new(30.2f, 1.75f, 11.8f), new(32.8f, 2.3f, 2.1f), new(-0.9f, 0, 0.2f)));
            }
            if (Any("F06 F09 F20 F21 F29 F32"))
            {
                yield return Enter(Blackridge); var m = ZombiesMode.Current; foreach (var g in m.Gates.ToList()) g.Open(Me.transform.position); m.TurnPowerOn(); yield return W(4); Stage(4.4f, 0, 7.6f, 0); // the courtyard
                yield return Try("F06", Tiles()); yield return Try("F32", Glazing("F32", "Blackstone: an old sash window at night", 4.4f, new(-5f, 1.6f, -3.6f), new(-5.3f, 1.62f, -2.1f), new(-4.6f, 1.62f, -0.15f), 48,
                    (0.2f, "p9", new(-4.6f, 1.49f, -0.15f)), (1f, "p9", new(-4.56f, 1.53f, -0.15f)), (1.12f, "p9", new(-4.64f, 1.44f, -0.15f)), (1.9f, "smg45", new(-4.9f, 1.8f, -0.15f)), (1.98f, "smg45", new(-4.82f, 1.86f, -0.15f)), (2.06f, "smg45", new(-4.62f, 1.9f, -0.15f)), (2.14f, "smg45", new(-4.5f, 1.84f, -0.15f)), (2.22f, "smg45", new(-4.3f, 1.8f, -0.15f)), (2.3f, "smg45", new(-4.34f, 1.5f, -0.15f)), (2.38f, "smg45", new(-4.3f, 1.44f, -0.15f)), (2.46f, "smg45", new(-4.88f, 1.46f, -0.15f)))); yield return Try("F09", Flashes("F09", "Muzzle flash by night: the same six")); yield return Try("F20", Flames()); yield return Try("F21", Lightning());
                yield return Try("F29", Quiet("F29", "Blackstone: rain and fog in the yard", new(-6.5f, 1.7f, 4.6f), new(6, 2.6f, 5), new(1.2f, 0, 0)));
            }
        }

        // ---- hits
        /// <summary>Eight rounds of a carbine from two metres, seen from the side: the hits, the dust, the holes that stay.</summary>
        IEnumerator Burst(string n, string title, Vector3 at, Vector3 normal, Vector3 cam)
        {
            var floor = normal.y > 0.5f; var up = floor ? Ahead : Vector3.up; var side = floor ? Right : Vector3.Cross(normal, up); var from = floor ? G(2.6f, 0, 1.55f) : at + normal * 2 + up * 0.1f; Eye(cam, at, 46); yield return W(1); Random.InitState(5); var film = T.Film(n, title, 3, Cam, look: "Can you tell with your eyes half shut what was hit?"); yield return W(0.15f);
            for (var i = 0; i < 8; i++) { Bullet(from, at + side * (Random.Range(-0.2f, 0.2f)) + up * (i * 0.035f - 0.14f + Random.Range(-0.05f, 0.05f))); yield return W(0.077f); } yield return film;
        }
        /// <summary>What a window does when it is shot at: each shot has its time, its gun and its place. "frag" goes off there instead, "spx" is a whole load of shot.</summary>
        IEnumerator Glazing(string n, string title, float seconds, Vector3 from, Vector3 cam, Vector3 look, float fov, params (float when, string gun, Vector3 at)[] shots)
        {
            Eye(cam, look, fov); yield return W(1); Random.InitState(9); var film = T.Film(n, title, seconds, Cam, look: "Does it break like glass? Look at the cracks and at where the pieces land, at 1/4."); var t0 = Time.time;
            foreach (var (when, gun, at) in shots)
            {
                while (Time.time < t0 + when) yield return null; if (gun == "frag") { Ballistics.Explode(at, 6, 0, null, null); continue; }
                var w = WeaponCatalog.Get(gun); if (w.pellets < 2) { Bullet(from, at, 4, gun); continue; } var id = Ballistics.NextShotId(); for (var i = 0; i < w.pellets; i++) Ballistics.Fire(new Shot { Shooter = Me, Weapon = w, Origin = from, Direction = Ballistics.Spread((at - from).normalized, w.pelletSpread), VisualOrigin = from, DamageMul = 0.1f, ShotId = id });
            }
            yield return film;
        }
        /// <summary>The tiled south wall of the morgue, at the first bare spot from its middle outwards.</summary>
        IEnumerator Tiles()
        {
            var wall = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude).First(c => c.name == "Morgue_S").bounds; for (var i = 0; i < 24; i++)
            {
                var from = new Vector3(wall.center.x + (i % 2 == 0 ? 1 : -1) * 0.3f * (i / 2), 1.55f, wall.max.z + 2.2f); var bare = true; for (var k = -2; k <= 2; k++) bare &= Hit(from + Vector3.right * (0.35f * k), Vector3.back, 3, out var h) && h.collider.name == "Morgue_S"; var at = new Vector3(from.x, 1.55f, wall.max.z); var cam = at + new Vector3(1, 0.1f, 0.95f);
                if (!bare || Physics.CheckSphere(cam, 0.2f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) continue; T.Log($"tiles at {at}"); yield return Burst("F06", "Bullet hits on tiles", at, Vector3.forward, cam); yield break;
            }
            T.Fail("F06: no bare tiles");
        }
        BotActor Victim(out Vector3 from) { var foe = Soldier(0, G(8), G(4), "ak"); from = G(4.5f, 0, 1.5f); foe.ResetHealth(1000); Eye(G(7.4f, 2.7f, 1.5f), G(8, 0, 1.2f), 40); return foe; }
        IEnumerator Blood() { var foe = Victim(out var from); yield return W(0.6f); var film = T.Film("F12", "Blood: three hits in the body, from the side", 3, Cam, look: "Too much, too little, the right red?"); yield return W(0.15f); for (var i = 0; i < 3; i++) { Bullet(from, foe.BodyCenter + Vector3.up * (0.13f * i - 0.1f), 30f); yield return W(0.3f); } yield return film; Away(foe); }
        IEnumerator Head()
        {
            var foe = Victim(out var from); yield return W(0.6f); foe.ResetHealth(30); var head = foe.Body.Head; var film = T.Film("F13", "Blood: headshot, from the side", 3, Cam, look: "Does it feel like the shot that ends it?"); yield return W(0.15f); Bullet(from, foe.EyePosition + Vector3.up * 0.04f, 300, "longbow"); yield return null; T.Expect(!foe.IsAlive, "the headshot hits");
            var look = G(8, 0, 1.2f); while (!film.Done) { if (head) look = Vector3.Lerp(look, head.position, Time.deltaTime * 5); Cam.Aim(Cam.transform.position, look); yield return null; } yield return W(1.5f);
        }

        // ---- guns
        IEnumerator Flashes(string n, string title)
        {
            yield return Stand(Spot, G(14, 0, 1.5f)); var film = T.Film(n, title, look: "Shape, size and light of each? Step through with the arrow keys."); film.Hold = true;
            foreach (var (gun, shots, gap, after) in new[] { ("p9", 3, 0.2f, 0.25f), ("smg45", 1, 0.45f, 0.25f), ("carbine", 1, 0.5f, 0.25f), ("lmg", 1, 0.7f, 0.3f), ("spx", 1, 0.1f, 0.8f), ("longbow", 1, 0.1f, 1.1f) })
            {
                yield return Hold(gun); Look(G(14, 0, 1.5f)); yield return null; film.Hold = false; yield return W(0.15f); for (var i = 0; i < shots; i++) { Hands.Fire = true; yield return W(gap * 0.5f); Hands.Fire = shots == 1; yield return W(gap * 0.5f); Hands.Fire = false; } yield return W(after); film.Hold = true;
            }
            film.Cut(); yield return Hold("carbine");
        }
        static Transform Port(Component who) => who.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name.ToLowerInvariant().Contains("eject"));
        /// <summary>A soldier's gun goes off: flash, shell, kick, and a bullet towards that point.</summary>
        void Fire(BotActor who, Vector3 at, bool tracer) { var gun = who.CurrentWeapon; Services.Vfx.MuzzleFlash(who.Body.Muzzle, gun, false); if (Port(who) is { } port) Services.Vfx.Shell(port, gun, Vector3.zero, false); who.Body.PlayFire(); Bullet(who.Body.Muzzle.position, at, 0.01f, gun.id, tracer); }
        IEnumerator Tracers()
        {
            var a = Soldier(0, G(10, -4.6f), G(11, 9), "lmg"); var b = Soldier(0, G(12, 8), G(10, -4.6f), "ak", true); a.Invulnerable = b.Invulnerable = true; Eye(G(0, 0, 1.7f), G(10, 0.2f, 1.5f), 40); yield return W(0.5f); var film = T.Film("F10", "Tracers across the yard, from the side", 4, Cam, look: "Do you see where the fire comes from?");
            yield return W(0.1f); for (var i = 0; i < 26; i++) { Fire(a, b.BodyCenter + new Vector3(0, Mathf.Sin(i * 2.4f) * 0.5f, Mathf.Cos(i * 1.7f) * 0.9f + 1.2f), i % 2 == 0); if (i % 4 == 1) Fire(b, a.BodyCenter + new Vector3(0, 0.5f, 0.7f), true); yield return W(0.1f); } yield return film; Away(a); Away(b);
        }
        IEnumerator Shells()
        {
            var a = Soldier(0, G(8), G(8, 9), "ak"); a.Invulnerable = true; yield return W(0.5f); var port = Port(a); var r = a.transform.right; var f = a.transform.forward; Eye(port.position + r * 1.25f + f * 0.35f + Vector3.up * 0.15f, port.position + r * 0.15f + Vector3.up * 0.05f, 30); yield return W(0.3f); var film = T.Film("F11", "Shells flying out of an AK", 3, Cam, look: "Speed, spin and size? Look at 1/4.");
            yield return W(0.1f); for (var i = 0; i < 9; i++) { Fire(a, a.EyePosition + f * 20, false); yield return W(0.1f); } yield return film; Away(a);
        }
        IEnumerator Launcher() { yield return Stand(Spot, G(15, 0, 1)); yield return Hold("gl6"); Look(G(12)); var film = T.Film("F19", "GL6: two shells at 12 metres", 4, look: "Weight of the launch, size of the blast?"); yield return W(0.1f); for (var i = 0; i < 2; i++) { yield return Press(() => Hands.Fire = true); yield return W(0.7f); } yield return film; yield return W(2); yield return Hold("carbine"); }
        IEnumerator Flames() { yield return Stand(Spot, G(8, 0, 1)); yield return Hold("inferno"); Crowd(6, 6, 100); yield return W(0.6f); Look(G(6, 0, 1.2f)); var film = T.Film("F20", "Inferno: the flame jet, and what it leaves burning", 6, look: "Is it hot, is it liquid?"); yield return W(0.1f); Hands.Fire = true; yield return W(2); Hands.Fire = false; yield return film; ZombiesMode.Current.Undead.ClearAll(); }
        IEnumerator Lightning() { yield return Stand(Spot, G(8, 0, 1)); yield return Hold("arc"); Crowd(9, 7, 200); yield return W(0.6f); Look(G(6, 0, 1.2f)); var film = T.Film("F21", "ARC-9: lightning jumps from one to the next", 3, look: "Do you see it jump?"); yield return W(0.2f); yield return Press(() => Hands.Fire = true); yield return film; ZombiesMode.Current.Undead.ClearAll(); }
        void Crowd(int n, float near, int seed) { var m = ZombiesMode.Current; m.Undead.ClearAll(); Random.InitState(seed); for (var i = 0; i < n; i++) if (m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Walk) is { } z) z.HuntFrom(G(near + i / 3 * 1.6f, (i % 3 - 1) * 1.7f + i / 3 % 2 * 0.6f)); }

        // ---- grenades
        IEnumerator Press(System.Action button) { button(); yield return W(0.05f); Hands.Rest(); }
        IEnumerator Frag(string n, string title, float far) { yield return Stand(Spot, G(far, 0, 0.9f)); var film = T.Film(n, title, 4, look: "Does it hit hard enough? Look at the first tenth of a second at 1/4."); yield return W(0.25f); Ballistics.Explode(G(far, 0, 0.1f), 6, 0, null, null); yield return film; yield return W(3); }
        IEnumerator Smoke() { yield return Stand(Spot, G(10, 0, 1.2f)); var film = T.Film("F15", "Smoke grenade from outside", 8, look: "Dense enough to hide in? Does it move like smoke?"); yield return W(0.2f); Services.Vfx.Play("grenade/smoke", G(9), Quaternion.identity); yield return film; yield return W(6); }
        IEnumerator Inside() { Services.Vfx.Play("grenade/smoke", G(9), Quaternion.identity); yield return Stand(G(3.6f), G(20, 0, 1.4f), 2.2f); Hands.Move = new Vector2(0, 0.4f); var film = T.Film("F16", "Walking through the smoke", 5, look: "Can you still find your way? Does the edge look right?"); yield return film; Hands.Rest(); yield return W(6); }
        /// <summary>From six metres at the wall of sand baskets on the left.</summary>
        IEnumerator Sticky()
        {
            if (!Hit(Spot + Vector3.up * 1.5f, Quaternion.Euler(0, -24, 0) * Ahead, 25, out var wall)) { T.Fail("F18: no wall"); yield break; }
            var way = Vector3.ProjectOnPlane(Spot - wall.point, Vector3.up).normalized; Me.SetGrenades(LethalType.Sticky, 2, TacticalType.None, 0); yield return Stand(Ground(wall.point + way * 6), wall.point + Vector3.up * 0.4f, 1); var film = T.Film("F18", "Sticky: thrown, sticks, blows", 5, look: "Do you see where it sticks?"); yield return Press(() => Hands.Lethal = true); yield return film; yield return W(2);
        }
        IEnumerator Flash() { yield return Stand(Spot, G(9, 0, 1.4f), 1); var film = T.Film("F17", "Flash bang: looking straight at it", 5, hud: true, look: "Blinding, and does the sight come back in a good way?"); yield return W(0.3f); Services.Vfx.Play("grenade/flash", G(8, 0, 1), Quaternion.identity); Me.Flash(1f, 3.2f); yield return film; yield return W(1); }

        // ---- from the sky
        IEnumerator Mortar() { Random.InitState(4); yield return Stand(Spot, G(20, 0, 1.6f)); MultiplayerMatch.Current.Streaks.Use(Me, 1, G(20)); yield return W(1.9f); var film = T.Film("F22", "Mortar strike at 20 metres", 6.5f, look: "Would you run?"); yield return film; yield return W(3); }
        IEnumerator Gunship()
        {
            Random.InitState(7); var foes = Enumerable.Range(0, 3).Select(i => Soldier(i, G(15 + i * 2, i * 2.5f - 2.5f), G(4), "ak")).ToArray(); foreach (var f in foes) f.ResetHealth(4000); Eye(G(0, 0, 1.7f), G(18, 0, 6), 50); MultiplayerMatch.Current.Streaks.Use(Me, 2, null); yield return T.Until(() => Object.FindAnyObjectByType<GunshipActor>(), 8, "a gunship"); var ship = Object.FindAnyObjectByType<GunshipActor>();
            yield return T.Until(() => (ship.transform.position - Spot).magnitude < 60, 20, "it is near"); yield return W(2); var film = T.Film("F23", "Gunship: in the sky, then what it does to three soldiers on the ground", 9, Cam, look: "Is it a threat? Watch the tracers and where they land."); var t0 = Time.time;
            while (Time.time < t0 + 5) { if (ship) Cam.Aim(Cam.transform.position, ship.transform.position, 26); yield return null; } film.Hold = true; Eye(G(9, 3, 1.7f), G(17, 0, 0.9f), 42); yield return null; film.Hold = false; yield return film; foreach (var f in foes) Away(f); if (ship) ship.Leave(); yield return W(1);
        }
        IEnumerator Nuke() { yield return Stand(Spot, G(20, 0, 3.4f)); MultiplayerMatch.Current.Streaks.Use(Me, 3, null); yield return W(9.2f); var film = T.Film("F24", "The nuke, from the last second to the end", 8.5f, hud: true, look: "Is it the biggest thing in the game?"); yield return film; }

        // ---- the player and the air
        IEnumerator Hurt()
        {
            yield return Stand(Spot, G(12, 0, 1.6f), 1); Me.Invulnerable = false; var film = T.Film("F25", "Three hits, nearly dead, and back again", 8, hud: true, look: "Do you feel in danger, and can you still see enough?");
            yield return W(0.3f); foreach (var share in new[] { 0.7f, 0.4f, 0.12f }) { Me.ApplyDamage(new DamageInfo { Amount = Me.Health - Me.MaxHealth * share, Type = DamageType.Bullet, Point = Me.BodyCenter, Direction = Quaternion.Euler(0, 200 * share, 0) * -Ahead, Force = 40 }); yield return W(0.35f); } yield return film; Me.Invulnerable = true; Me.Heal(1000);
        }
        IEnumerator Quiet(string n, string title, Vector3 from, Vector3 at, Vector3 drift) { Eye(from, at, 58); yield return W(3); var film = T.Film(n, title, 6, Cam, look: "Is the air alive, without getting in the way?"); var t0 = Time.time; while (!film.Done) { Cam.Aim(from + drift * ((Time.time - t0) / 6), at); yield return null; } }
    }
}
