using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Is there a place on a Zombies map (-hsMap) where a player stands and nobody gets at them? With every door open the player's own motor walks, jumps, climbs, crouches and crawls through the whole map from where a night begins.
    /// Wherever it comes to rest, the game's own rules say where the dead go for somebody there (ZombiesMode.FloorFor) and whether one who stands at that spot or a step beside it could strike.
    /// Then somebody who does nothing stands in the largest of these places (-hsMany 40) from round -hsFrom 7 on for -hsStay 60 s, each time in a new round, and the blows are counted: only that is the proof, the search is quick and suspicious.
    /// -hsOnly search: only the list. -hsAt "x y z [stand|crouch|prone [x y z]]; ...": only these places, no search; the second point is the floor one has come from, which the dead go to when they find none. -hsOnly plan -hsAt "x y z": what is there, for the eye. -hsLeast 0.15: smaller places (m2) are not worth a line. The White House takes half an hour: --seconds 900 --timeout 7200.
    /// </summary>
    public class ZmCorners : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();

        /// <summary>Somewhere the body can rest. Tall: as high as it can hold its head there. Ground: where the dead go for it.</summary>
        sealed class Spot { public Vector3 At, Ground, Last; public Stance Tall; public Spot From; public string How; public bool Floor; public Stance Safe; public string Why; }
        sealed class Still : ICommandSource
        {
            public PlayerActor Me; public Stance Want;
            public void Read(ref PlayerCommand c, float dt) { c.Crouch.Set(Want == Stance.Crouch, Want == Stance.Crouch && Me.Motor.Stance == Stance.Stand); c.Prone.Set(false, Want == Stance.Prone && Me.Motor.Stance != Stance.Prone); }
        }

        const float Cell = 0.3f, Tick = 1f / 60f; Vector3 _ground; ScenarioRunner _t; ZombiesMode _m; PlayerActor _me; PlayerMotor _b; Vector3 _home; readonly NavMeshPath _path = new(); readonly Dictionary<Vector3Int, (bool whole, Vector3 end)> _ends = new(); readonly List<Spot> _all = new(); int _ticks;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 20, "the night begins"); _m = ZombiesMode.Current; _me = _m.Hero as PlayerActor; if (!_me) { t.Fail("no real player"); yield break; }
            _me.Invulnerable = true; ZmSecret.Asleep = true; ZmKit.OpenEverything(_m); ZmKit.OpenSecretRoom(); yield return new WaitForSeconds(4f); _home = _m.HeroGround; var only = ScenarioRunner.Arg("-hsOnly", ""); var places = Places().ToList();
            if (only == "plan") { foreach (var p in places) Plan(p.at); yield break; }
            if (places.Count == 0) { _m.StopAllCoroutines(); _m.Undead.ClearAll(); _m.Undead.Pending = 0; yield return Search(); places = Groups().Take(int.Parse(ScenarioRunner.Arg("-hsMany", "40"))).ToList(); if (only == "search") yield break; _m.StartCoroutine(Rounds()); }
            foreach (var (at, stance, last) in places) yield return Stay(at, stance, last);
        }

        static IEnumerable<(Vector3 at, Stance stance, Vector3? last)> Places()
        {
            foreach (var p in ScenarioRunner.Arg("-hsAt", "").Split(';', System.StringSplitOptions.RemoveEmptyEntries)) { var n = p.Split(' ', System.StringSplitOptions.RemoveEmptyEntries); float F(int i) => float.Parse(n[i], CultureInfo.InvariantCulture); yield return (new Vector3(F(0), F(1), F(2)), n.Length > 3 ? (Stance)System.Enum.Parse(typeof(Stance), n[3], true) : Stance.Stand, n.Length > 6 ? new Vector3(F(4), F(5), F(6)) : null); }
        }
        /// <summary>The search has stopped the night's own rounds.</summary>
        IEnumerator Rounds() { var round = typeof(ZombiesMode).GetMethod("PlayRound", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); while (true) { yield return round.Invoke(_m, null); yield return new WaitForSeconds(1f); } }

        // ---- The search ----

        IEnumerator Search()
        {
            var body = new GameObject("Walker") { layer = Layers.Player }.AddComponent<CapsuleCollider>(); body.isTrigger = true; _b = new PlayerMotor(_me.Tuning, body, _me); var kill = MapInfo.Current.killY; var seen = new Dictionary<Vector3Int, Stance>(); var todo = new Queue<Spot>(); var clock = System.Diagnostics.Stopwatch.StartNew(); var began = Time.realtimeSinceStartup; var moves = 0; var area = MapInfo.Current.playArea; area.Expand(4f);
            void Add(Vector3 at, Stance tall, Spot from, string how)
            {
                var k = Vector3Int.RoundToInt(at / Cell); if (seen.TryGetValue(k, out var had) && had <= tall) return; seen[k] = tall; var s = new Spot { At = at, Tall = tall, From = from, How = how, Last = _ground }; Judge(s); _all.Add(s); todo.Enqueue(s);
            }
            _b.Teleport(_home); _ground = _home; Add(_b.Position, Stance.Stand, null, "start");
            while (todo.Count > 0)
            {
                var s = todo.Dequeue(); if (clock.ElapsedMilliseconds > 200) { yield return null; clock.Restart(); }
                // In the middle of the floor there is nothing to climb: only walking on.
                var near = !(s.Floor && s.Tall == Stance.Stand && NavMesh.FindClosestEdge(s.At, out var edge, NavMesh.AllAreas) && edge.distance > 0.8f);
                for (var w = 0; w < 8; w++)
                {
                    var yaw = w * 45f; bool Try(Stance how, float seconds, bool jump, float runUp, string name)
                    {
                        moves++; if (!Go(s, how, yaw, seconds, jump, runUp, kill, out var tall)) return false; var at = _b.Position; if (!area.Contains(at)) return false; Add(at, tall, s, name); return Flat(at - s.At) > 0.2f;
                    }
                    // Upright if there is room, else bent, else on the belly.
                    if (s.Tall > Stance.Stand || !Try(Stance.Stand, 0.1f, false, 0f, "walk")) if (s.Tall > Stance.Crouch || !Try(Stance.Crouch, 0.16f, false, 0f, "crouch")) if (near) Try(Stance.Prone, 0.36f, false, 0f, "crawl");
                    if (!near || s.Tall == Stance.Prone) continue; Try(Stance.Stand, 0.12f, true, 0f, "hop"); Try(Stance.Stand, 9f, true, 0f, "jump"); Try(Stance.Stand, 9f, true, 0.3f, "leap"); Try(Stance.Stand, 0.3f, true, 0.3f, "leap");
                }
            }
            Object.Destroy(body.gameObject); _t.Log($"the player can rest at {_all.Count} places ({_all.Count * Cell * Cell:0} m2, {_all.Count(s => !s.Floor)} of them where the dead have no floor), {moves} moves tried in {Time.realtimeSinceStartup - began:0} s; nobody gets at them in {_all.Count(s => s.Why != null)}");
        }

        /// <summary>One move from here until the body rests again: forward for so long, with a jump or without, after a run-up or without. False: it fell out of the world.</summary>
        bool Go(Spot s, Stance how, float yaw, float seconds, bool jump, float runUp, float kill, out Stance tall)
        {
            tall = Stance.Stand; _b.Teleport(s.At); _ground = s.Ground; var i = new MoveInput { Yaw = yaw, Speed = 1f, SprintSpeed = 1f, Aim = 1f, ToggleCrouch = true };
            if (s.Tall > how) how = s.Tall; if (how != Stance.Stand) { i.CrouchDown = how == Stance.Crouch; i.ProneDown = how == Stance.Prone; _b.Tick(i, 0.001f); i.CrouchDown = i.ProneDown = false; }
            i.Move = Vector2.up; i.SprintHeld = runUp > 0f; for (var u = 0f; u < runUp; u += Tick) _b.Tick(i, Tick);
            i.JumpDown = i.JumpHeld = jump; var least = Mathf.Min(seconds, 0.15f);
            for (var u = 0f; u < 5f; u += Tick) { if (u >= seconds) i.Move = Vector2.zero; _b.Tick(i, Tick); i.JumpDown = false; if (_b.Position.y < kill) return false; if (jump && ++_ticks % 4 == 0) _ground = ZombiesMode.FloorFor(_b.Position, _b.Position + Vector3.up * (_b.Height * 0.6f), _b.Grounded, _ground); if (u >= least && _b.Grounded && !_b.Mantling && (jump || u >= seconds)) break; }
            i.Move = Vector2.zero; i.JumpHeld = false; for (var u = 0; u < 6 || u < 200 && !_b.Grounded; u++) _b.Tick(i, Tick); if (!_b.Grounded || _b.Position.y < kill) return false;
            _b.StandUp(); tall = _b.Stance; return true;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>Where the dead go for somebody here, and whether they can strike from there, for every way to hold oneself.</summary>
        void Judge(Spot s)
        {
            s.Floor = NavMesh.SamplePosition(s.At, out var h, 0.3f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - s.At.y) < 0.3f; s.Ground = s.Last;
            for (var stance = Stance.Prone; stance >= s.Tall; stance--)
            {
                var chest = s.At + Vector3.up * (_me.Tuning.Height(stance, false) * 0.6f); var ground = ZombiesMode.FloorFor(s.At, chest, true, s.Last); if (stance == s.Tall) s.Ground = ground; if (Struck(s.At, chest, ground) is { } why) { s.Safe = stance; s.Why = why; }
            }
        }
        string Struck(Vector3 at, Vector3 chest, Vector3 ground)
        {
            var (whole, end) = End(ground); var perch = Perch(at, ground); bool From(Vector3 z) { var d = at - z; return Mathf.Abs(d.y) < 1.7f + perch && Flat(d) < 1.3f + perch && (ZombieActor.Clear(z, 1.1f, chest) || perch > 0.2f && ZombieActor.Clear(z, 2f, chest)); }
            if (From(end)) return null; for (var i = 0; i < 12; i++) for (var r = 0.4f; r < 1.3f; r += 0.4f) if (NavMesh.SamplePosition(end + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * r, out var h, 0.15f, NavMesh.AllAreas) && !NavMesh.Raycast(end, h.position, out _, NavMesh.AllAreas) && From(h.position)) return null;
            return $"{(whole ? "" : "their floor there is an island, ")}they stop {Flat(at - end):0.0} m beside and {end.y - at.y:0.0} m above";
        }
        static float Perch(Vector3 at, Vector3 ground) => Mathf.Clamp(Vector3.Distance(at, ground) - 0.6f, 0f, 2f);
        /// <summary>Whether a way leads to this floor from where the night begins, and where whoever takes it comes to a stop.</summary>
        (bool whole, Vector3 end) End(Vector3 ground)
        {
            var k = Vector3Int.RoundToInt(ground / 0.4f); if (_ends.TryGetValue(k, out var e)) return e; var n = NavMesh.SamplePosition(ground, out var h, 0.5f, NavMesh.AllAreas) && NavMesh.CalculatePath(_home, h.position, NavMesh.AllAreas, _path) ? _path.corners.Length : 0;
            return _ends[k] = n == 0 ? (false, _home) : _path.status == NavMeshPathStatus.PathComplete ? (true, h.position) : (false, _path.corners[n - 1]);
        }
        /// <summary>Metres that are missing between the nearest of them and a blow.</summary>
        float Short(Spot s) => Vector3.Distance(s.At, End(s.Ground).end) - 1.3f - Perch(s.At, s.Ground);

        /// <summary>Safe spots that touch are one place. The largest first; one line each.</summary>
        IEnumerable<(Vector3, Stance, Vector3?)> Groups()
        {
            var left = _all.Where(s => s.Why != null).ToList(); var groups = new List<List<Spot>>(); var least = float.Parse(ScenarioRunner.Arg("-hsLeast", "0.15"), CultureInfo.InvariantCulture);
            while (left.Count > 0) { var g = new List<Spot> { left[^1] }; left.RemoveAt(left.Count - 1); for (var i = 0; i < g.Count; i++) for (var j = left.Count - 1; j >= 0; j--) if (Flat(left[j].At - g[i].At) < 0.6f && Mathf.Abs(left[j].At.y - g[i].At.y) < 0.5f) { g.Add(left[j]); left.RemoveAt(j); } groups.Add(g); }
            float Size(List<Spot> g) => g.Select(s => Vector3Int.RoundToInt(s.At / Cell)).Distinct().Count() * Cell * Cell; var tiny = groups.Where(g => Size(g) < least).ToList(); if (tiny.Count > 0) _t.Log($"{tiny.Count} smaller than {least:0.00} m2: " + string.Join("; ", tiny.Take(20).Select(g => $"{g[0].At:0.0} {g[0].Safe}")));
            foreach (var g in groups.OrderByDescending(g => g.Count))
            {
                var size = Size(g); if (size < least) continue; var best = g.OrderByDescending(s => Short(s) - (int)s.Safe * 0.2f).First(); var way = new List<string>(); var from = best; while (from.From != null && !(from.Floor && from.Why == null)) { if (from.How != "walk" || way.Count == 0 || !way[^1].StartsWith("walk")) way.Add($"{from.How} to {from.At:0.0}"); from = from.From; }
                way.Reverse(); var on = Physics.Raycast(best.At + Vector3.up * 0.3f, Vector3.down, out var h, 1f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? $"{h.collider.name} in {(h.collider.transform.parent ? h.collider.transform.parent.name : "-")}" : "an edge"; var b = new Bounds(best.At, Vector3.zero); foreach (var s in g) b.Encapsulate(s.At);
                _t.Log($"PLACE {size:0.0} m2 at {best.At:0.00} {best.Safe} in {_m.Numbers.ZoneAt(best.At + Vector3.up * 0.1f, "?")}, on {on}, x {b.min.x:0.0} to {b.max.x:0.0}, z {b.min.z:0.0} to {b.max.z:0.0}, y {b.min.y:0.0} to {b.max.y:0.0}: {best.Why}, {Short(best):0.0} m short of a blow; from {from.At:0.0}: {string.Join(", ", way)}"); yield return (best.At, best.Safe, best.Last);
            }
        }

        // ---- The proof ----

        IEnumerator Stay(Vector3 at, Stance stance, Vector3? last)
        {
            var hands = new Still { Me = _me, Want = stance }; var before = _me.Source; _me.Source = hands; var from = int.Parse(ScenarioRunner.Arg("-hsFrom", "7")); var stay = float.Parse(ScenarioRunner.Arg("-hsStay", "60"), CultureInfo.InvariantCulture); _m.SkipTo(from); _me.Invulnerable = false; _me.Heal(1000f); if (last is { } step) { _me.Teleport(step + Vector3.up * 0.03f, 0f); yield return null; yield return null; } _me.Teleport(at + Vector3.up * 0.03f, 0f);
            var blows = 0; var damage = 0f; var first = -1f; var dead = -1f; var came = -1f; var close = 99f; var real = _me.DamageFilter; _me.DamageFilter = (a, d) => { if (came < 0f) return 0f; var take = real(a, d); if (take <= 0f) return 0f; blows++; damage += take; if (first < 0f) first = Time.time - came; if (take < a.Health) return take; if (dead < 0f) dead = Time.time - came; return 0f; };
            // A round that was just beginning goes on under the number before: end it again.
            for (var i = 0; i < 60 && _m.Round != from; i++) { yield return new WaitForSeconds(0.5f); if (_m.Round != from && _m.Undead.Pending + _m.Undead.Alive.Count > 0) _m.SkipTo(from); }
            yield return _t.Until(() => _m.Round == from && _m.Undead.Alive.Any(z => z.State == ZombieActor.Mind.Hunting), 90, $"round {from}: the first of them is in the house"); came = Time.time; var where = _me.transform.position; if (Flat(where - at) > 0.6f || Mathf.Abs(where.y - at.y) > 0.5f) _t.Log($"   (pushed from {at:0.0} to {where:0.0} before anybody came)");
            while (Time.time - came < stay && dead < 0f) { foreach (var z in _m.Undead.Alive) if (z.Inside) close = Mathf.Min(close, Vector3.Distance(z.transform.position, _me.transform.position)); yield return null; }
            var end = _me.transform.position; var crowd = _m.Undead.Alive.Where(z => z.Inside).OrderBy(z => (z.transform.position - end).sqrMagnitude).Take(4).Select(z => $"{z.transform.position:0.0} {z.State}"); var said = $"{at:0.0} {stance} in {_m.HeroZone}: {(dead >= 0f ? $"dead after {dead:0} s" : $"ALIVE after {stay:0} s")}, first blow {(first < 0f ? "never" : $"after {first:0} s")}, {blows} blows, {damage:0} damage, nearest {close:0.0} m, ground {_m.HeroGround:0.0}, perch {_m.HeroPerch:0.0}, ends at {end:0.0} {_me.Motor.Stance}";
            _t.Shot($"stay_{at.x:0}_{at.z:0}"); ZmKit.Watch(_t, $"stay_{at.x:0}_{at.z:0}_from", end, 4f, 1.2f); if (dead < 0f) { _t.Fail(said); _t.Log("   they are at " + string.Join(", ", crowd)); } else _t.Log("pass " + said); _me.DamageFilter = real; _me.Invulnerable = true; _me.Source = before; _me.Heal(1000f);
        }

        // ---- A look ----

        /// <summary>Two plans of 6 x 6 m, north is up: how a player can hold himself (S upright, c bent, p on the belly, # not at all), and where the dead have floor at this height (+), elsewhere above or below (o), or none (.).</summary>
        void Plan(Vector3 at)
        {
            var tune = _me.Tuning; _t.Log($"--- plan around {at:0.00}, each sign 0.2 m, x {at.x - 3f:0.0} to {at.x + 3f:0.0}, z from {at.z + 3f:0.0} down to {at.z - 3f:0.0}");
            for (var z = 15; z >= -15; z--)
            {
                var one = ""; var two = ""; for (var x = -15; x <= 15; x++)
                {
                    var p = at + new Vector3(x * 0.2f, 0f, z * 0.2f); if (Physics.Raycast(p + Vector3.up * 0.7f, Vector3.down, out var h, 1.6f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) p = h.point; bool Fits(float height) { var r = tune.radius - 0.03f; var low = Mathf.Min(tune.stepHeight, height * 0.4f) + r; return !Physics.CheckCapsule(p + Vector3.up * low, p + Vector3.up * Mathf.Max(low + 0.01f, height - r), r, Layers.MoveMask, QueryTriggerInteraction.Ignore); }
                    one += x == 0 && z == 0 ? '@' : Fits(tune.standHeight) ? 'S' : Fits(tune.crouchHeight) ? 'c' : !Physics.CheckSphere(p + Vector3.up * 0.43f, 0.2f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? 'p' : '#';
                    two += !NavMesh.SamplePosition(p, out var n, 1.6f, NavMesh.AllAreas) || Flat(n.position - p) > 0.12f ? '.' : Mathf.Abs(n.position.y - p.y) < 0.35f ? '+' : 'o';
                }
                _t.Log($"{at.z + z * 0.2f,6:0.0} {one}   {two}");
            }
            var chest = at + Vector3.up * 1.08f; var ground = ZombiesMode.FloorFor(at, chest, true, _home); _t.Log($"the dead go to {ground:0.00} for somebody upright here; {Struck(at, chest, ground) ?? "they strike from there"}");
            foreach (var c in Physics.OverlapSphere(at + Vector3.up, 2f, Layers.MoveMask, QueryTriggerInteraction.Ignore).OrderBy(c => c.name)) _t.Log($"   {c.name} in {(c.transform.parent ? c.transform.parent.name : "-")}, layer {c.gameObject.layer}: x {c.bounds.min.x:0.00} to {c.bounds.max.x:0.00}, y {c.bounds.min.y:0.00} to {c.bounds.max.y:0.00}, z {c.bounds.min.z:0.00} to {c.bounds.max.z:0.00}");
            foreach (var o in Object.FindObjectsByType<NavMeshObstacle>(FindObjectsInactive.Exclude)) if ((o.transform.position - at).sqrMagnitude < 9f) _t.Log($"   obstacle {o.name} at {o.transform.position:0.00}, size {o.size:0.00}, carves {o.carving}");
        }
    }
}
