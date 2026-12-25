using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Reel M: maps. Per map one flight at eye height with bots, eight stills of the empty place, one with the gun in the hand. How reels work: docs/REVIEW_REEL.md
    /// M01-10 Drydock, M11-20 Outpost, M21-30 Blackridge without and M31-35 with power, M41-50 Highline, M51-57 practice range.</summary>
    public class ReelM : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        /// <summary>One still: from this eye, this way.</summary>
        readonly struct Spot { public readonly string N, Title, Look; public readonly Vector3 At; public readonly float Yaw, Pitch, Fov; public Spot(string n, string title, Vector3 at, float yaw, float pitch, float fov, string look = "") { N = n; Title = title; At = at; Yaw = yaw; Pitch = pitch; Fov = fov; Look = look; } }
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        Camera _cam;

        /// <summary>The map with bots only, or without anybody. The mode of the last map is gone with its scene.</summary>
        IEnumerator Enter(string map, bool bots)
        {
            UnityEngine.Random.InitState(7); GameSession.Config = new MatchConfig { scene = map, mode = map.StartsWith("ZM") ? GameMode.Zombies : GameMode.TeamDeathmatch, friendlyBots = bots ? 6 : 0, enemyBots = bots ? 6 : 0, spectate = true, scoreLimit = 500 };
            yield return SceneManager.LoadSceneAsync(map); yield return new WaitForSeconds(0.6f); if (!bots) { if (Match.Current is MonoBehaviour mode) mode.enabled = false; Hide(); }
            _cam = Reel.Eye(Vector3.up * 3, Vector3.forward, 60); yield return new WaitForSeconds(bots ? 14 : 0.5f);
        }
        static void Hide() { foreach (var a in Actor.All.ToArray()) a.gameObject.SetActive(false); }
        static bool Any(ScenarioRunner t, IEnumerable<string> numbers) => numbers.Any(t.Wants);
        /// <summary>Where the player starts and what they look at then: the spawn nearest to a place, because the order of the markers changes from run to run.</summary>
        static Vector3 First(MarkerType side, float x, float z, out float yaw) { var m = MapMarker.Find(side).Select(m => m.transform).OrderBy(m => Vector2.Distance(new Vector2(m.position.x, m.position.z), new Vector2(x, z))).First(); yaw = m.eulerAngles.y; return m.position + Vector3.up * 1.68f; }

        IEnumerator Stills(ScenarioRunner t, params Spot[] spots)
        {
            foreach (var s in spots.Where(s => t.Wants(s.N))) { Local.View = _cam; _cam.transform.SetPositionAndRotation(s.At, Quaternion.Euler(s.Pitch, s.Yaw, 0)); _cam.fieldOfView = s.Fov; yield return new WaitForSeconds(0.5f); yield return t.Still(s.N, s.Title, _cam, look: s.Look); }
        }

        /// <summary>A calm flight through the places, looking at the marks: the same number of both, even speed, soft start and end.</summary>
        IEnumerator Fly(ScenarioRunner t, string n, string title, float seconds, string look, Vector3[] way, Vector3[] marks, float fov = 62)
        {
            if (!t.Wants(n)) yield break; const int S = 240; var length = new float[S + 1]; for (var i = 1; i <= S; i++) length[i] = length[i - 1] + Vector3.Distance(Curve(way, (i - 1f) / S), Curve(way, i / (float)S));
            for (var i = 0; i <= S; i += 4) if (Physics.CheckSphere(Curve(way, i / (float)S), 0.2f, Layers.SightMask, QueryTriggerInteraction.Ignore)) t.Log($"careful, {n} flies through something at {Curve(way, i / (float)S):F1}");
            var film = t.Film(n, title, seconds, _cam, look: look); var from = Time.time;
            while (!film.Done)
            {
                var p = Mathf.Clamp01((Time.time - from) / seconds); p = Mathf.Lerp(p, Mathf.SmoothStep(0, 1, p), 0.7f); var far = p * length[S]; var k = Array.BinarySearch(length, far); if (k < 0) k = Mathf.Clamp(~k, 1, S); else k = Mathf.Max(k, 1); var u = (k - 1 + Mathf.InverseLerp(length[k - 1], length[k], far)) / S;
                Local.View = _cam; _cam.Aim(Curve(way, u), Curve(marks, u), fov); yield return null;
            }
        }
        /// <summary>Catmull-Rom through all points, 0 to 1.</summary>
        static Vector3 Curve(Vector3[] p, float u)
        {
            var x = Mathf.Clamp01(u) * (p.Length - 1); var i = Mathf.Min((int)x, p.Length - 2); x -= i; var a = p[Mathf.Max(i - 1, 0)]; var b = p[i]; var c = p[i + 1]; var d = p[Mathf.Min(i + 2, p.Length - 1)];
            return 0.5f * (2 * b + (c - a) * x + (2 * a - 5 * b + 4 * c - d) * (x * x) + (3 * b - a - 3 * c + d) * (x * x * x));
        }

        /// <summary>What the player sees with the gun in the hand, alone in the map.</summary>
        IEnumerator Gun(ScenarioRunner t, string n, string title, string map, Loadout with, Vector3 feet, float yaw, string look = "Does the gun belong into this light?")
        {
            if (!t.Wants(n)) yield break; UnityEngine.Random.InitState(7); GameSession.Config = new MatchConfig { scene = map, mode = map.StartsWith("ZM") ? GameMode.Zombies : GameMode.TeamDeathmatch, friendlyBots = 0, enemyBots = 0 };
            yield return SceneManager.LoadSceneAsync(map); yield return new WaitForSeconds(0.6f); if (map.StartsWith("MP")) Match.Current?.RequestSpawn(with);
            yield return t.Until(() => Local.Player != null && Local.Actor && Local.Actor.IsAlive && (Match.Current == null || Match.Current.Phase == MatchPhase.Playing), 25, n + ": the player is in"); if (Local.Player == null) yield break;
            Local.Actor.Invulnerable = true; Local.Player.Teleport(feet, yaw); yield return new WaitForSeconds(2.5f); foreach (var a in Actor.All.Where(a => a != Local.Actor).ToArray()) a.gameObject.SetActive(false); yield return t.Still(n, title, look: look);
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            foreach (var place in new Func<ScenarioRunner, IEnumerator>[] { Drydock, Outpost, Blackridge, Highline, Range }) yield return place(t);
        }

        IEnumerator Drydock(ScenarioRunner t)
        {
            const string map = "MP_Drydock"; if (t.Wants("M01")) { yield return Enter(map, true); yield return Fly(t, "M01", "Drydock: along the quay, under the crane, to the shed", 15, "Does the place feel real? Where does the light look wrong?", new[] { V(-30, 2.1f, -22.8f), V(-20, 2.1f, -22.4f), V(-9, 2.1f, -21), V(-2.4f, 2.1f, -17), V(0, 2.1f, -14.4f), V(-0.2f, 2.2f, -10.5f), V(-0.9f, 2.2f, -5.5f), V(-0.2f, 2.2f, 1), V(1, 2.2f, 7) }, new[] { V(-10, 2.6f, -21), V(2, 4, -20), V(4, 4, -12), V(1.5f, 3.6f, -6), V(0.3f, 3.6f, 0), V(0, 3.4f, 5), V(0, 3, 10), V(2, 2.4f, 16), V(4, 2, 20) }); }
            var close = new[] { "M02", "M03", "M04", "M05", "M06", "M07", "M08", "M09" }; if (Any(t, close))
            {
                yield return Enter(map, false); var a = First(MarkerType.SpawnAlpha, -35.6f, 8.6f, out var ya); var b = First(MarkerType.SpawnBravo, 31.4f, 18.8f, out var yb);
                yield return Stills(t, new Spot("M02", "Drydock: first look after the spawn", a, ya, 0, 60, "Do you know at once where to go?"), new Spot("M03", "Drydock: first look from the other side", b, yb, 0, 60, "Do you know at once where to go?"),
                    new Spot("M04", "Drydock: the plaza under the crane, flag B", V(-0.6f, 1.68f, -11.9f), 8, -8, 62, "Is this the place you want to fight over?"), new Spot("M05", "Drydock: flag C between the containers", V(32.6f, 1.8f, 3.9f), 180, 3, 60), new Spot("M06", "Drydock: the view from the crane", V(-3.5f, 9.68f, -8), 262, 14, 62, "Too golden, or just right?"),
                    new Spot("M07", "Drydock: between the racks in the shed", V(-15.5f, 1.68f, 19.9f), 90, -1, 60), new Spot("M08", "Drydock: container door at arm's length", V(-17.75f, 1.55f, 2.36f), 243, 4, 60, "Real steel, or a picture of steel?"), new Spot("M09", "Drydock: hiding in an open container", V(-20.6f, 1.6f, -3.5f), 90, 0, 62));
            }
            yield return Gun(t, "M10", "Drydock: carbine in the hand on the quay", map, new Loadout { primary = "carbine", secondary = "p9" }, V(-24, 0.05f, -22.4f), 86);
        }

        IEnumerator Outpost(ScenarioRunner t)
        {
            const string map = "MP_Outpost"; if (t.Wants("M11")) { yield return Enter(map, true); yield return Fly(t, "M11", "Outpost: from the gate to the crashed helicopter", 15, "Does it feel hot and dusty? Does anything look like plastic?", new[] { V(-22, 2.4f, -27), V(-17, 2.4f, -23), V(-11.9f, 2.4f, -18.3f), V(-8.6f, 2.5f, -13), V(-3, 2.7f, -10.2f), V(4, 2.9f, -9.4f), V(9.6f, 3, -5.5f) }, new[] { V(-12, 2.5f, -15), V(-8, 2.5f, -10), V(-2, 2.2f, -5), V(1, 2, -2.5f), V(2, 1.7f, -2), V(2.2f, 1.6f, -2), V(1.6f, 1.6f, -1.5f) }); }
            var close = new[] { "M12", "M13", "M14", "M15", "M16", "M17", "M18", "M19" }; if (Any(t, close))
            {
                yield return Enter(map, false); var a = First(MarkerType.SpawnAlpha, -29.2f, -20.8f, out var ya); var b = First(MarkerType.SpawnBravo, 29.2f, 17.6f, out var yb);
                yield return Stills(t, new Spot("M12", "Outpost: first look after the spawn", a, ya, 0, 60, "Do you know at once where to go?"), new Spot("M13", "Outpost: first look from the other side", b, yb, 0, 60, "Do you know at once where to go?"),
                    new Spot("M14", "Outpost: the crashed helicopter, flag B", V(-11.2f, 1.75f, -9.6f), 60, 0, 62, "Is this the place you want to fight over?"), new Spot("M15", "Outpost: flag C at the vehicle shed", V(18.6f, 1.84f, 5.5f), 180, 3, 60), new Spot("M16", "Outpost: the view from the watchtower", V(-26.9f, 6.8f, -5), 112, 13, 62, "Milky, or just hot?"),
                    new Spot("M17", "Outpost: the operations room in the bunker", V(-14.2f, 2.3f, 9.8f), 320, 0, 75), new Spot("M18", "Outpost: sand wall at arm's length", V(-17.53f, 1.85f, -9.6f), 8, 10, 60, "Wire and cloth, or straw bales?"), new Spot("M19", "Outpost: hiding in the trench", V(9, 0.07f, -29.7f), 90, 2, 62));
            }
            yield return Gun(t, "M20", "Outpost: KR-74 in the hand by the gate", map, new Loadout { primary = "ak", secondary = "p9" }, V(-24, 0.3f, -23), 38);
        }

        static readonly Vector3[] Ward = { V(-2.6f, 1.75f, -1.85f), V(-6.5f, 1.75f, -1.9f), V(-10.5f, 1.75f, -1.9f), V(-13.6f, 1.75f, -0.9f), V(-14, 1.75f, 3), V(-14, 1.75f, 7.5f) }, WardMarks = { V(-12, 1.6f, -2), V(-14, 1.6f, -2), V(-15, 1.6f, -0.5f), V(-14.2f, 1.6f, 6), V(-14, 1.5f, 12), V(-14, 1.4f, 16) };
        IEnumerator Blackridge(ScenarioRunner t)
        {
            const string map = "ZM_Blackridge"; var dark = Enumerable.Range(21, 9).Select(i => "M" + i).ToArray(); var lit = Enumerable.Range(31, 5).Select(i => "M" + i).ToArray(); if (Any(t, dark.Concat(lit)))
            {
                yield return Enter(map, false); yield return Fly(t, "M21", "Blackstone without power: down the ward corridor", 14, "Dark enough to be afraid, light enough to see what comes?", Ward, WardMarks); var s = MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform;
                yield return Stills(t, new Spot("M22", "Blackstone: first look when the game starts", s.position + Vector3.up * 1.68f, s.eulerAngles.y, 0, 60, "Do you know at once what to do?"), new Spot("M23", "Blackstone without power: the ward of the first rounds", V(-14.6f, 1.68f, -6.2f), 95.7f, 2, 60, "Is this the place you want to fight in?"), new Spot("M24", "Blackstone without power: the dining room", V(0.2f, 1.68f, -2.2f), 98.7f, 2, 60),
                    new Spot("M25", "Blackstone without power: the house from the courtyard", V(3.4f, 1.6f, 13.5f), 186, -9, 60), new Spot("M26", "Blackstone without power: moon in the upper corridor", V(-5.5f, 5.68f, -1.9f), 270, -2, 62), new Spot("M27", "Blackstone without power: a corner upstairs", V(12.6f, 5.68f, -1.6f), 115, 8, 60),
                    new Spot("M28", "Blackstone: peeling wall at arm's length", V(-9.6f, 1.5f, -10.6f), 180, 6, 60, "Old paint, or a picture of old paint?"), new Spot("M29", "Blackstone without power: the day room, a place to hold out", V(3.2f, 5.68f, -4.6f), 180, -2, 70));
                if (Any(t, lit)) { if (Match.Current is MonoBehaviour mode) mode.SendMessage("TurnPowerOn", false); yield return new WaitForSeconds(6); Hide(); }
                yield return Fly(t, "M31", "Blackstone with power: down the ward corridor", 14, "Is the step from dark to light big enough?", Ward, WardMarks);
                yield return Stills(t, new Spot("M32", "Blackstone with power: the ward of the first rounds", V(-14.6f, 1.68f, -6.2f), 95.7f, 2, 60), new Spot("M33", "Blackstone with power: the dining room", V(0.2f, 1.68f, -2.2f), 98.7f, 2, 60), new Spot("M34", "Blackstone with power: the house from the courtyard", V(3.4f, 1.6f, 13.5f), 186, -9, 60), new Spot("M35", "Blackstone with power: the corridor from the other end", V(-14.9f, 1.68f, -2), 90.4f, 2, 60));
            }
            yield return Gun(t, "M30", "Blackstone without power: P9 in the hand in the corridor", map, null, V(-3, 0.05f, -1.8f), 268);
        }

        IEnumerator Highline(ScenarioRunner t)
        {
            const string map = "MP_Highline"; if (!Application.CanStreamedLevelBeLoaded(map)) { t.Log(map + " is not in this build"); yield break; }
            if (t.Wants("M41")) { yield return Enter(map, true); yield return Fly(t, "M41", "Highline: over the open bridge, the city below", 15, "Do you feel the height?", new[] { V(-17, 6.1f, 11.9f), V(-10, 6.1f, 11.8f), V(-3, 6.3f, 11.6f), V(3.4f, 6.4f, 11.6f), V(10, 6.4f, 11.3f), V(17, 6.2f, 11) }, new[] { V(-4, 5, 11.6f), V(3, 3.4f, 11), V(4, 3, 6), V(1, 5, -3), V(-2, 6, -4), V(-10, 6, -3) }); }
            var close = new[] { "M42", "M43", "M44", "M45", "M46", "M47", "M48", "M49" }; if (Any(t, close))
            {
                yield return Enter(map, false); var a = First(MarkerType.SpawnAlpha, -32.8f, 7, out var ya); var b = First(MarkerType.SpawnBravo, 32.8f, 2, out var yb);
                yield return Stills(t, new Spot("M42", "Highline: first look after the spawn", a, ya, 0, 60, "Do you know at once where to go?"), new Spot("M43", "Highline: first look from the other side", b, yb, 0, 60, "Do you know at once where to go?"),
                    new Spot("M44", "Highline: the deck round the crane mast, flag B", V(-7.4f, 1.68f, 2.4f), 100, 3, 60, "Is this the place you want to fight over?"), new Spot("M45", "Highline: flag A by the containers", V(-17.8f, 1.8f, -4.3f), 195, 3, 60), new Spot("M46", "Highline: the view from the cabin roof", V(24.2f, 4.27f, -11.4f), 292, 3, 60, "Is this the best picture of the map?"),
                    new Spot("M47", "Highline: the passage through the concrete core", V(-26.6f, 1.68f, -2.2f), 90, 0, 60), new Spot("M48", "Highline: concrete at arm's length", V(-25.7f, 1.6f, -1.05f), 90, 4, 60, "Real concrete, or a picture of it?"), new Spot("M49", "Highline: hiding on the hung deck below", V(-7, -2.32f, 1), 96, 0, 62));
            }
            yield return Gun(t, "M50", "Highline: MX-9 in the hand on the bridge", map, new Loadout { primary = "smg9", secondary = "p9" }, V(-14.4f, 4.05f, 11.8f), 92);
        }

        IEnumerator Range(ScenarioRunner t)
        {
            var map = MenuHooks.PracticeScene; var all = Enumerable.Range(51, 6).Select(i => "M" + i).ToArray(); if (Any(t, all))
            {
                yield return Enter(map, false); yield return Fly(t, "M51", "Practice range: past the trigger wall and out to the targets", 13, "Does it make you want to pick up a gun?", new[] { V(-11, 1.8f, -3.7f), V(-6, 1.8f, -3.5f), V(-1.5f, 1.85f, -2.9f), V(0.3f, 2, -0.8f), V(0.4f, 2.2f, 3.5f), V(0.6f, 2.6f, 9) }, new[] { V(-2, 1.6f, -5.5f), V(1, 1.6f, -5.5f), V(5, 1.6f, -3), V(5, 1.6f, 8), V(2, 1.8f, 25), V(1, 1.8f, 40) }, 60);
                yield return Stills(t, new Spot("M52", "Practice range: first look at the lanes", V(0, 1.75f, -1.6f), 0, 2, 60, "Do you know at once what to do?"), new Spot("M53", "Practice range: the trigger wall", V(0, 1.75f, -1.6f), 180, 2, 60), new Spot("M54", "Practice range: the corner where you try the trigger", V(8.7f, 1.75f, -3.2f), 180, 0, 60),
                    new Spot("M55", "Practice range: guns on the wall at arm's length", V(0, 1.7f, -4.9f), 180, 4, 55, "Real guns, or toys?"), new Spot("M56", "Practice range: along the benches", V(-11, 1.75f, -3.8f), 82, 4, 60));
            }
            yield return Gun(t, "M57", "Practice range: what you hold when you arrive", map, null, V(0, 0.05f, -1.6f), 0);
        }
    }
}
