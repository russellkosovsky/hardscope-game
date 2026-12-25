using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Reel W, the White House: W01 to W19 its rooms and the grounds, W20 to W29 the special undead, W30 to W39 the bosses, W40 to W49 machines, traps and the blast door, W50 and up furniture and portraits.
    /// The secret stays a secret: no number here shows a step of it, its last boss or the end. How reels work: docs/REVIEW_REEL.md
    /// </summary>
    public class ReelW : ReelStage
    {
        public override MatchConfig Config => On(WhiteHouse);
        ZombiesMode _m;
        static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude).OrderBy(x => x.name, StringComparer.Ordinal).ThenBy(x => x.transform.position.x).ToArray();
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        /// <summary>A slow walk of six seconds: floor under the feet from here to there (height = which storey), eyes at a person's height, looking from one point to another.</summary>
        sealed class Room { public string N, Title, Ask; public Vector3 From, To, See, ToSee; public float Fov = 62; }
        static readonly Room[] Dark =
        {
            new() { N = "W01", Title = "The house from the lawn: a shell has gone through the wall, brick and laths show", Ask = "Do you know at once which house this is?", From = V(3, -1.2f, -47), To = V(1.5f, -1.2f, -41), See = V(0, 4.5f, -12), ToSee = V(0, 5, -12), Fov = 55 },
            new() { N = "W02", Title = "Entrance Hall: where the night begins", Ask = "Grand and wrong at the same time?", From = V(0, 0, 10), To = V(0, 0, 6.5f), See = V(0, 1.9f, 0), ToSee = V(0, 2.1f, -2) },
            new() { N = "W03", Title = "Cross Hall: down the red carpet", Ask = "Would you walk down here alone?", From = V(-13, 0, 0.5f), To = V(-7, 0, 0.5f), See = V(6, 1.7f, 0.5f), ToSee = V(12, 1.8f, 0.5f) },
            new() { N = "W04", Title = "Blue Room: eleven camp beds, all turned to the windows", Ask = "Who slept here, and what were they waiting for?", From = V(0, 0, -2.6f), To = V(0, 0, -5), See = V(0, 1.8f, -12), ToSee = V(0, 1.7f, -13) },
            new() { N = "W05", Title = "State Dining Room: the table for forty became a sick bay, and somebody still lies on it", Ask = "Do you see what happened here without being told?", From = V(-15.6f, 0, 0), To = V(-16.4f, 0, -3.5f), See = V(-20, 1.1f, -7), ToSee = V(-20.5f, 1.1f, -7.4f) },
            new() { N = "W06", Title = "Red Room: they burned the house to stay warm", Ask = "Would you sit down there?", From = V(-9.6f, 0, -2.5f), To = V(-10f, 0, -4.4f), See = V(-13, 1.4f, -9), ToSee = V(-13.5f, 1.4f, -9.5f) },
            new() { N = "W07", Title = "East Room: the ceiling of the ball room is down", Ask = "Room enough to run in circles?", From = V(15.2f, 0, 9.6f), To = V(16.5f, 0, 5), See = V(20, 1.8f, -4), ToSee = V(20.5f, 1.8f, -10) },
            new() { N = "W08", Title = "Green Room: the wall of the missing, now with their faces", Ask = "Do you want to read who they were?", From = V(9.8f, 0, -6.4f), To = V(8.6f, 0, -4.1f), See = V(8.3f, 1.55f, -1.6f), ToSee = V(7.7f, 1.5f, -1.6f) },
            new() { N = "W09", Title = "Rose Garden: the graves, and one that is empty", Ask = "Does it feel cold out here?", From = V(-25.4f, -1.2f, 4.9f), To = V(-26.4f, -1.2f, 2.7f), See = V(-34, -0.9f, -2.5f), ToSee = V(-32.5f, -1.1f, -3.2f) },
            new() { N = "W10", Title = "West Wing: the corridor", Ask = "Offices that people have run out of?", From = V(-40.8f, -1.2f, -1.975f), To = V(-46, -1.2f, -1.975f), See = V(-53f, 0.3f, -1.975f), ToSee = V(-54f, 0.4f, -1.975f) },
            new() { N = "W11", Title = "Oval Office", Ask = "Right shape, right room?", From = V(-45, -1.2f, -5.4f), To = V(-44, -1.2f, -7), See = V(-45, 0.2f, -12), ToSee = V(-46, 0.2f, -13) },
            new() { N = "W12", Title = "East Wing: colonnade and cloakroom", From = V(26, -1.2f, 4.7f), To = V(32, -1.2f, 4.7f), See = V(40, 0.3f, 4.7f), ToSee = V(48, 0.3f, 4) },
            new() { N = "W13", Title = "The small cinema: the audience is still here", Ask = "Would you walk past them?", From = V(39, -1.2f, 7.4f), To = V(37.5f, -1.2f, 8.2f), See = V(31, 0.2f, 11), ToSee = V(29, 0.3f, 10.5f) },
            new() { N = "W14", Title = "The bunker, before the power", From = V(42, -5.6f, 4.5f), To = V(45, -5.6f, 2.5f), See = V(52, -4.3f, -3), ToSee = V(55, -4.3f, -5) },
            new() { N = "W19", Title = "From the balcony over the lawn", Ask = "Would you jump down?", From = V(1.6f, 5.4f, -12.9f), To = V(3.7f, 5.4f, -13.5f), See = V(8, 0, -34), ToSee = V(13, -0.5f, -30) },
            new() { N = "W51", Title = "The lawn: somebody laid them in a row and covered them", Ask = "Do you see at once what lies there?", From = V(-17.2f, -1.2f, -25.6f), To = V(-19.7f, -1.2f, -24.9f), See = V(-21, -0.9f, -22.4f), ToSee = V(-21.1f, -1.05f, -22.5f) }
        }, Lit =
        {
            new() { N = "W15", Title = "Situation room: the ones who stayed seated", Ask = "Does it still seem to be waiting for somebody?", From = V(-50.6f, -5.6f, -2.6f), To = V(-52.8f, -5.6f, -4.7f), See = V(-60.5f, -4.4f, -3.9f), ToSee = V(-61, -4.6f, -6.2f) } /* never the map on the south wall: it gives a step of the secret away */,
            new() { N = "W16", Title = "The tunnel under the house: one of them got this far", Ask = "How far would you go in?", From = V(34, -5.6f, -4), To = V(28, -5.6f, -4), See = V(18, -4.2f, -4), ToSee = V(12, -4.2f, -4) },
            new() { N = "W17", Title = "The vault: soot, brick and the Forge", From = V(1.9f, -5.6f, 2.4f), To = V(1.2f, -5.6f, 0.9f), See = V(0, -4.5f, -3.4f), ToSee = V(0, -4.5f, -3.4f) },
            new() { N = "W18", Title = "Upstairs: the long hall, its worn carpet and the covered ones", Ask = "Different from downstairs, or the same again?", From = V(18, 5.4f, 0.5f), To = V(12, 5.4f, 0.5f), See = V(0, 7, 0.5f), ToSee = V(-10, 7, 0.5f) },
            new() { N = "W50", Title = "Situation room: he never left his screens", Ask = "Do you see him before he scares you?", From = V(-51.2f, -5.6f, -4.9f), To = V(-52.9f, -5.6f, -5.6f), See = V(-54.1f, -4.5f, -9.7f), ToSee = V(-54.1f, -4.4f, -9.7f), Fov = 52 }
        };

        IEnumerator Walk(Room r)
        {
            // From the floor that is really there: steps and thresholds are not in these numbers.
            Vector3 Eyes(Vector3 p) => Ground(p + Vector3.up * 0.2f) + Vector3.up * 1.68f;
            // -hsCheck 1: no film, three small pictures of the way and what the camera would go through. For a look after the rooms have changed.
            if (ScenarioRunner.Arg("-hsCheck") == "1")
            {
                var met = new HashSet<string>(); for (var u = 0f; u <= 1f; u += 0.05f) foreach (var c in Physics.OverlapSphere(Vector3.Lerp(Eyes(r.From), Eyes(r.To), u), 0.25f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) met.Add($"{c.name} at {u:0.00}"); if (met.Count > 0) T.Fail($"{r.N}: the camera goes through {string.Join(", ", met.Take(6))}");
                foreach (var u in new[] { 0f, 0.5f, 1f }) { Eye(Vector3.Lerp(Eyes(r.From), Eyes(r.To), u), Vector3.Lerp(r.See, r.ToSee, u), r.Fov); yield return W(u == 0f ? 1.2f : 0.3f); for (var i = 0; i < 6; i++) Capture.Render(Cam, 640, 414, false); T.Shot($"{r.N}_{u * 2:0}", Cam, 800, 517); } yield break;
            }
            if (Physics.CheckSphere(Eyes(r.From), 0.2f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) T.Fail($"{r.N}: something stands where the camera begins"); Eye(Eyes(r.From), r.See, r.Fov); yield return W(1.5f); var film = T.Film(r.N, r.Title, 6, Cam, look: r.Ask ?? "Does the room feel real? What looks wrong?");
            for (var u = 0f; !film.Done; u = Mathf.Min(1, u + Time.deltaTime / 6)) { var k = Mathf.SmoothStep(0, 1, u); Cam.Aim(Vector3.Lerp(Eyes(r.From), Eyes(r.To), k), Vector3.Lerp(r.See, r.ToSee, k)); yield return null; }
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; yield return Enter(WhiteHouse); _m = ZombiesMode.Current; yield return W(0.5f);
            // Two things of the secret would tell a step of it: the burnt watch under glass in the Entrance Hall and the map in the situation room. They are not there while we film.
            foreach (var x in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude)) if (x && x.name is "Quest watch" or "Quest wallmap") x.gameObject.SetActive(false);
            Me.GiveWeapon(WeaponCatalog.Get("carbine")); var perks = All<ZmPerkMachine>(); var forge = All<ZmForge>().FirstOrDefault(); var breaker = All<ZmPowerSwitch>().FirstOrDefault(); foreach (var x in All<ZmMachine>()) x.flicker = 0;
            foreach (var r in Dark) yield return Try(r.N, Walk(r));
            if (perks.Length > 0) yield return Try("W40", Machine("W40", $"{perks[0].Perk.Name} without power", perks[0].transform, 2.6f, 1.6f, 1.15f, "Would you find it in the dark?"));
            yield return Try("W45", Sign());
            foreach (var g in _m.Gates.ToList()) if (g.Key != ZmGate.Lock.Power) g.Open(Me.transform.position);
            if (breaker) yield return Try("W41", Power(breaker)); _m.TurnPowerOn(); yield return Try("W44", Blast()); ZmBlastDoor.OpenNow(); yield return W(14); // nine seconds after the power the HUD says that a telephone rings: a word of the secret, in no film
            foreach (var r in Lit) yield return Try(r.N, Walk(r));
            if (forge) yield return Try("W42", Machine("W42", "The Forge in the vault", forge.transform, 3, 1.6f, 1.15f, "Worth the way down here?"));
            if (_m.Crates.Active) yield return Try("W43", Machine("W43", "The crate in the ball room", _m.Crates.Active.transform, 2.4f, 1.6f, 0.5f));
            yield return Specials(); yield return Bosses();
        }

        // ---- the special undead, each in the part of the house it is known for
        /// <summary>The longest free way over the floor from here: actors come along it.</summary>
        void Lane(Vector3 at)
        {
            if (!NavMesh.SamplePosition(at, out var here, 3, NavMesh.AllAreas)) { T.Fail($"no floor at {at}"); here.position = at; } var far = Vector3.forward; for (var a = 0; a < 360; a += 5) { NavMesh.Raycast(here.position, here.position + Quaternion.Euler(0, a, 0) * Vector3.forward * 16, out var end, NavMesh.AllAreas); if ((end.position - here.position).sqrMagnitude > far.sqrMagnitude) far = end.position - here.position; }
            Spot = here.position; Ahead = Vector3.ProjectOnPlane(far, Vector3.up).normalized; _long = far.magnitude;
        }
        float _long;
        void Clear() { _m.Undead.ClearAll(); _m.Undead.Pending = 0; _m.Gas.Clear(); foreach (var z in Object.FindObjectsByType<ZombieActor>(FindObjectsInactive.Exclude)) if (!z.IsAlive) z.ClearAt = 0; foreach (var x in _m.PowerUps.Live) x.Expire(); }
        ZombieActor Come(UndeadKind kind, float ahead, float right = 0, float health = 1e5f, UndeadGait gait = UndeadGait.Walk)
        {
            var z = _m.Undead.Spawn(kind, health, gait); if (!z) { T.Fail("nobody came: " + kind); return null; } z.HuntFrom(NavMesh.SamplePosition(G(Mathf.Min(ahead, _long - 0.6f), right), out var f, 2, NavMesh.AllAreas) ? f.position : G(ahead, right)); z.transform.rotation = Quaternion.LookRotation(-Ahead); return z;
        }
        /// <summary>The player's own eyes follow somebody, a little late.</summary>
        IEnumerator Watch(FilmClip film, ZombieActor z, Action each = null) { while (!film.Done) { if (z) Look(Vector3.Lerp(Me.EyePosition + Me.View.Forward * 3, z.EyePosition + Vector3.down * 0.2f, 0.12f)); each?.Invoke(); yield return null; } }

        IEnumerator Specials()
        {
            if (!Any("W20 W21 W22 W23 W24 W25 W26 W27 W28 W29")) yield break; _m.SkipTo(9); _m.StopAllCoroutines(); Clear();
            Vector3 west = V(-41.6f, -1.2f, -2) /* in the door from the corridor to the garden: the longest way leads out */, tunnel = V(33.5f, -5.6f, -4), bunker = V(44, -5.6f, 1), hall = V(15, 5.4f, 0.5f);
            Lane(west);
            yield return Try("W20", Comes("W20", "The man in the dark suit comes through the rose garden", UndeadKind.Detail, 3.3f, "Do you see at once that he is not like the others?", 12));
            yield return Try("W21", Strikes("W21", "He strikes", UndeadKind.Detail, 5, "Do you see the blow coming in time?"));
            yield return Try("W22", Vest());
            Lane(tunnel);
            yield return Try("W23", Comes("W23", "The swollen suit comes down the tunnel", UndeadKind.Burster, 5, "Do you want to be far away from this one?", 11.5f));
            Lane(bunker);
            yield return Try("W24", Among());
            yield return Try("W25", Strikes("W25", "It bursts beside you", UndeadKind.Burster, 6, "Do you know why you are slow now, and where to go?"));
            Lane(hall);
            yield return Try("W26", Comes("W26", "The woman at the end of the hall upstairs", UndeadKind.Wailer, 4, "Does she scare you before she has done anything?", 11.5f));
            yield return Try("W27", Scream("W27", "She breathes in and screams: the lamps go out", false, "Is the dark frightening, or just annoying?"));
            yield return Try("W28", Scream("W28", "One shot while she breathes in, and there is no scream", true, "Would you have found that out by yourself?"));
            Lane(V(-9, 0, 0.5f)); yield return Try("W29", Three());
        }
        IEnumerator Comes(string n, string title, UndeadKind kind, float seconds, string look, float from = 9)
        {
            Clear(); Me.Teleport(G(0), 0); var z = Come(kind, from); if (!z) yield break; yield return W(0.5f); Eye(G(3.2f, 0.9f, 1.55f), z.BodyCenter, 46, false); Me.Teleport(G(0), 0); var film = T.Film(n, title, seconds, Cam, look: look);
            while (!film.Done) { var at = z.BodyCenter + Vector3.up * 0.15f; Cam.Aim(Cam.transform.position, Vector3.Lerp(Cam.transform.position + Cam.transform.forward * Vector3.Distance(Cam.transform.position, at), at, Time.deltaTime * 6)); yield return null; } Clear();
        }
        IEnumerator Strikes(string n, string title, UndeadKind kind, float seconds, string look)
        {
            Clear(); yield return Stand(Spot, G(5, 0, 1.4f)); var z = Come(kind, 5); Me.Invulnerable = false; var film = T.Film(n, title, seconds, hud: true, look: look); yield return Watch(film, z, () => { if (Me.Health < Me.MaxHealth * 0.4f) Me.Heal(Me.MaxHealth * 0.3f); }); Me.Invulnerable = true; Me.Heal(1e4f); Clear(); yield return W(1);
        }
        IEnumerator Vest()
        {
            Clear(); yield return Stand(Spot, G(5, 0, 1.4f)); var z = Come(UndeadKind.Detail, 9, 0, _m.HealthOf(UndeadKind.Detail)); if (!z) yield break; var film = T.Film("W22", "Shot in the body: the vest holds, then breaks; the head is open", 7, hud: true, look: "Do you understand without words that the body is the wrong place?"); var next = Time.time + 0.6f; var t0 = Time.time;
            yield return Watch(film, z, () => { if (Time.time < next || !z.IsAlive) return; next = Time.time + 0.22f; var head = Time.time > t0 + 4.4f || !z.Armoured && Time.time > t0 + 3; Bullet(Me.EyePosition, head ? z.EyePosition : z.BodyCenter + Vector3.up * 0.2f, head ? 200 : 60, tracer: true); }); Clear();
        }
        IEnumerator Among()
        {
            Clear(); yield return Stand(Spot, G(6, 0, 1.2f)); var b = Come(UndeadKind.Burster, 7.5f, 0, 100); for (var i = 0; i < 5; i++) Come(UndeadKind.Walker, 7.5f + Mathf.Cos(i * 1.3f) * 1.5f, Mathf.Sin(i * 1.3f) * 1.5f, _m.HealthOf(UndeadKind.Walker)); yield return W(0.4f); var film = T.Film("W24", "Shot among the others, it takes them with it", 6, look: "Satisfying? Would you wait for this moment?"); yield return W(1);
            for (var i = 0; i < 4 && b && b.IsAlive; i++) { Bullet(Me.EyePosition, b.BodyCenter, 60, tracer: true); yield return W(0.15f); } yield return film; Clear();
        }
        IEnumerator Scream(string n, string title, bool stopped, string look)
        {
            Clear(); yield return Stand(Spot, G(10, 0, 1.4f)); for (var i = 0; i < 3; i++) Come(UndeadKind.Walker, 11, i - 1); var z = Come(UndeadKind.Wailer, 13); if (!z) yield break; for (var end = Time.time + 12; z.State != ZombieActor.Mind.Wailing && Time.time < end;) { Look(z.EyePosition); yield return null; } var film = T.Film(n, title, stopped ? 4 : 8, hud: true, look: look); var t0 = Time.time; var shot = false;
            yield return Watch(film, z, () => { if (!stopped || shot || Time.time < t0 + 0.7f) return; shot = true; Bullet(Me.EyePosition, z.BodyCenter, 30, tracer: true); }); Clear(); yield return W(5);
        }
        // ---- the two who come by themselves. The third belongs to the secret and is not shown here.
        const int Swipe = 1, Throw = 3, Bell = 4, Shears = 1, Roots = 2;
        IEnumerator Bosses()
        {
            if (!Any("W30 W31 W32 W33 W34 W35 W36 W37 W38 W39")) yield break; _m.SkipTo(9); _m.StopAllCoroutines(); Clear(); Me.GiveWeapon(WeaponCatalog.Get("carbine")); yield return W(1); var entrance = V(0, 0, 8.8f); var lawn = V(-13, -1.2f, -22);
            Lane(entrance);
            yield return Try("W30", Enters("W30", "The Butler enters", "butler", "Do you know at once that this is somebody special? Is the bar easy to read?"));
            yield return Try("W31", Fight("W31", "He holds the silver tray before him: from the front nothing gets through", "butler", 7, 0, 5, "Do you see that the tray is what stops you?", true));
            yield return Try("W32", Fight("W32", "He throws the tray, and while it flies he is open", "butler", 8, Throw, 5, "Would you see your chance?", true));
            yield return Try("W33", Fight("W33", "He strikes", "butler", 2, Swipe, 4, "Is there time to step aside?"));
            yield return Try("W34", Fight("W34", "He rings for the waiters", "butler", 8, Bell, 6, "Is it clear that he has called them?"));
            yield return Try("W35", Falls("W35", "The Butler goes down on his knees and falls, his tray rolls away", "butler"));
            Lane(lawn);
            yield return Try("W36", Enters("W36", "The Gardener comes out of the snow", "gardener", "Would you rather go back into the house?"));
            yield return Try("W37", Fight("W37", "Shears as long as a man", "gardener", 2.4f, Shears, 4, "Is there time to get out of the way?"));
            yield return Try("W38", Fight("W38", "Roots break out of the ground where you stood", "gardener", 7, Roots, 6, "Do you see early enough where they come up?", away: true));
            yield return Try("W39", Falls("W39", "The Gardener goes down on his knees and falls, the shears stay standing", "gardener"));
        }
        ZmBoss Call(string id, float ahead, float health = 0) { if (ZmBosses.Here) ZmBosses.Here.Withdraw(); Clear(); var b = ZmBosses.Summon(id, G(Mathf.Min(ahead, _long - 1)), Quaternion.LookRotation(-Ahead), health); if (!b) T.Fail(id + " did not come"); return b; }
        IEnumerator Gone() { if (ZmBosses.Here) ZmBosses.Here.Withdraw(); Clear(); yield return W(2.5f); }
        IEnumerator Enters(string n, string title, string id, string look)
        {
            yield return Gone(); yield return Stand(Spot, G(8, 0, 1.4f)); var film = T.Film(n, title, id == "gardener" ? 6.6f : 7 /* then his roots come up beside the player */, hud: true, look: look); yield return W(0.4f); var b = Call(id, 7.5f); while (!film.Done) { if (b) Look(Vector3.Lerp(Me.EyePosition + Me.View.Forward * 5, b.BodyCenter + Vector3.up * 0.4f, 0.1f)); yield return null; } yield return Gone();
        }
        /// <summary>One move, from the moment it begins to show; 0 = whatever comes. The player stands where the boss likes to do it, and shoots if told.</summary>
        IEnumerator Fight(string n, string title, string id, float far, int move, float seconds, string look, bool shoots = false, bool away = false)
        {
            yield return Gone(); yield return Stand(Spot, G(8, 0, 1.4f)); var b = Call(id, 9); if (!b) yield break; void See() => Look(Vector3.Lerp(Me.EyePosition + Me.View.Forward * 5, b.BodyCenter + Vector3.up * 0.3f, 0.2f));
            for (var end = Time.time + 25; Time.time < end && !(b.State == ZmBoss.Mind.Fighting && (move == 0 || b.Doing == move && Time.time < b.FallsAt));)
            {
                See(); var to = Vector3.ProjectOnPlane(Me.transform.position - b.transform.position, Vector3.up); var off = to.magnitude; if (off < far - 1.2f || off > far + 2.5f) { var at = b.transform.position + (off < 0.1f ? -Ahead : to.normalized) * far; // Over the floor of the same room, never through a wall or a window.
                    NavMesh.Raycast(b.transform.position, at, out var f, NavMesh.AllAreas); if (f.distance > 1.2f) Me.Teleport(f.position + (b.transform.position - f.position).normalized * 0.4f, Me.View.AimYaw); } yield return null;
            }
            if (move != 0 && b.Doing != move) T.Fail($"{n}: he never did it"); var film = T.Film(n, title, seconds, hud: true, look: look); var next = Time.time + 0.4f; var stood = Me.transform.position; while (!film.Done)
            {
                // Walks backwards and keeps his eyes on the ground he has just left, with the boss behind it.
                if (away) { var from = Vector3.ProjectOnPlane(Me.transform.position - b.transform.position, Vector3.up).normalized; Hands.Move = new Vector2(0, -0.55f); stood = Vector3.Lerp(stood, Me.transform.position - from * 3.2f, Time.deltaTime * 3f); Look(stood + Vector3.up * 0.3f); } else See(); if (shoots && Time.time > next && b.IsAlive) { next = Time.time + 0.14f; Bullet(Me.EyePosition, b.BodyCenter, 20, tracer: true); } if (Me.Health < Me.MaxHealth * 0.5f) Me.Heal(Me.MaxHealth); yield return null; } Hands.Rest(); yield return Gone();
        }
        /// <summary>Its last seconds, whatever tricks it still has, with the player's eyes on it the whole time, and what it leaves.</summary>
        IEnumerator Falls(string n, string title, string id)
        {
            yield return Gone(); yield return Stand(Spot, G(6, 0, 1.4f)); var b = Call(id, 7); if (!b) yield break; var few = b.MaxHealth * 0.1f; yield return Gone(); yield return Stand(Spot, G(6, 0, 1.4f)); b = Call(id, 6, few); if (!b) yield break; void See() => Look(Vector3.Lerp(Me.EyePosition + Me.View.Forward * 5, b.transform.position + Vector3.up * (b.IsAlive ? 1.5f : 0.7f), 0.2f)); void Hit() { if (b.IsAlive) b.ApplyDamage(new DamageInfo { Amount = b.MaxHealth * 0.2f, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = b.BodyCenter, Direction = Ahead, Normal = -Ahead, Attacker = Me, Force = 80 }); }
            // It comes with its last bit of health; that goes with bullets one sees. (Whittling it down takes minutes by the rules.)
            var next = 0f; for (var end = Time.time + 12; Time.time < end && b.State != ZmBoss.Mind.Fighting;) { See(); yield return null; } Clear(); var film = T.Film(n, title, hud: true, look: "Does the end feel earned? Do you see what is left behind?"); var began = Time.time; var fell = 0f; next = began + 0.5f;
            while (Time.time < began + 14 && (fell == 0f || Time.time < fell + 4)) { See(); if (Me.Health < Me.MaxHealth * 0.5f) Me.Heal(Me.MaxHealth); if (!b.IsAlive && fell == 0f) fell = Time.time; if (Time.time > next && b.IsAlive) { next = Time.time + 0.12f; Bullet(Me.EyePosition, b.BodyCenter, 60, tracer: true); Hit(); } yield return null; }
            film.Cut(); T.Expect(fell > 0f, $"{n}: {id} is dead at the end"); yield return Gone();
        }
        IEnumerator Three()
        {
            Clear(); var kinds = new[] { UndeadKind.Detail, UndeadKind.Wailer, UndeadKind.Burster }; Me.Teleport(G(0), 0); var l = new List<ZombieActor>(); for (var i = 0; i < 3; i++) if (Come(kinds[i], 6.4f, (i - 1) * 1.25f) is { } z) { z.Stun(30); l.Add(z); } yield return W(0.8f); Eye(G(2.4f, 0, 1.6f), G(6.4f, 0, 1.05f), 44, false); yield return W(0.4f); yield return T.Still("W29", "The three special ones side by side", Cam, look: "Can you tell them apart in a dark corridor?"); Clear();
        }

        /// <summary>The leaves part, seen from the tunnel.</summary>
        IEnumerator Blast()
        {
            var door = ZmBlastDoor.Current; if (!door) yield break; var m = door.Door.transform; var side = Vector3.Dot(V(0, 0, 8) - m.position, m.forward) > 0 ? 1 : -1; yield return W(6); Eye(Ground(m.position + m.forward * (2.5f * side) + m.right * 1.9f) + Vector3.up * 1.6f, m.position + Vector3.up * 1.3f, 68); yield return W(1); var film = T.Film("W44", "Both levers are thrown: the blast door to the vault opens", 8, Cam, look: "Heavy enough? Do you see why it was shut?"); foreach (var l in door.Levers) { yield return W(0.8f); l.Interact(Me); } yield return film;
        }
        IEnumerator Machine(string n, string title, Transform m, float back, float eye, float at, string look = "Clear what it is, and worth a look?") { Eye(m.position + m.forward * back + m.right * 0.5f + Vector3.up * eye, m.position + Vector3.up * at, 55); yield return W(1.2f); yield return T.Still(n, title, Cam, look: look); }
        /// <summary>Through the player's own eyes: across the Entrance Hall to the first gun on a wall, until the hand could take it.</summary>
        IEnumerator Sign()
        {
            var w = All<ZmWallBuy>().OrderBy(x => (x.transform.position - V(4, 1.5f, 8)).sqrMagnitude).FirstOrDefault(); if (!w) yield break; var at = w.transform.position + Vector3.up * 0.15f; yield return Stand(Ground(V(-2.6f, 0.2f, 7.4f)), at, 1.6f); var film = T.Film("W45", "A gun on the wall: chalk, the price and a candle", 6, hud: true, look: "Would you have seen it from the door, and do you know what it costs?"); yield return W(1.2f);
            while (!film.Done) { var off = Vector3.ProjectOnPlane(at - Me.transform.position, Vector3.up).magnitude; Hands.Move = new Vector2(0, off > 1.9f ? 0.6f : 0f); Look(at); yield return null; } Hands.Rest();
        }
        /// <summary>Through the player's own eyes: the lever, black, the dials beside it, and then he turns round and sees the hall wake.</summary>
        IEnumerator Power(ZmPowerSwitch b)
        {
            var m = b.transform; var yaw = m.eulerAngles.y + 180f; yield return Stand(Ground(m.position + m.forward * 1.6f), m.position + Vector3.up * 1.25f, 1.6f); var film = T.Film("W41", "The generator: dark, the dials, lamp after lamp, the engine", 10 /* a second later a telephone rings: a word of the secret */, hud: true, look: "Is it the moment you came down for?"); yield return W(0.9f); b.Interact(Me); var began = Time.time;
            while (!film.Done) { var t = Time.time - began; Me.View.SetAim(yaw - 48f * Mathf.SmoothStep(0, 1, (t - 1.5f) / 0.9f) - 92f * Mathf.SmoothStep(0, 1, (t - 2.9f) / 1.2f), Mathf.Lerp(-12f, 1f, (t - 1.3f) / 1.2f)); yield return null; }
        }
    }
}
