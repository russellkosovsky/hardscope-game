using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>
    /// Somebody who wants to break a night (-hsMap ZM_WhiteHouse, else Blackridge), with the real player. Parts, picked with -hsParts:
    /// marks, bosses: a body used again must be, field by field, what it was in its first life; dark: screams, the Blackout and the breaker into each other; breath: a Wailer knocked out of her breath;
    /// guns: every gun of the game twice forged with every effect, fired by the finger; again: leaving in the middle of everything, by death, restart and menu, leaves nothing static behind; monkey: a night of random things at random moments, watched every frame.
    /// </summary>
    public partial class ZmOdds : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, Shared = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        ScenarioRunner _t; ZombiesMode _m; PlayerActor _me;
        static WaitForSeconds W(float s) => new(s);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return Begins();
            foreach (var p in ScenarioRunner.Arg("-hsParts", "marks,bosses,breath,dark,guns,deals,siege,again,other,monkey").Split(',')) { t.Log("--- " + p); switch (p) { case "marks": yield return Marks(); break; case "bosses": yield return Bosses(); break; case "breath": yield return Breath(); break; case "dark": yield return Dark(); break; case "again": yield return Again(); break; case "guns": yield return Guns(); break; case "monkey": yield return Monkey(); break; case "deals": yield return Deals(); break; case "siege": yield return Sieges(); break; case "waste": yield return Waste(); break; case "other": yield return Other(); break; } }
        }
        IEnumerator Begins(ZombiesMode old = null)
        {
            yield return _t.Until(() => ZombiesMode.Current && ZombiesMode.Current != old && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 40, "the night begins"); _m = ZombiesMode.Current; _me = _m ? _m.Hero as PlayerActor : null;
        }
        /// <summary>Nobody comes, nobody is there, the round does not end.</summary>
        void Quiet() { ZmBosses.Quiet = true; _me.Invulnerable = true; _m.Undead.Hold = true; _m.Undead.ClearAll(); _m.Undead.Pending = Mathf.Max(1, _m.Undead.Pending); _m.Gas.Clear(); }
        static object Do(object on, string method, params object[] with) { for (var t = on.GetType(); t != null; t = t.BaseType) if (t.GetMethod(method, Own) is { } f) return f.Invoke(on, with); throw new MissingMethodException(on.GetType().Name, method); }
        static DamageInfo Hit(Actor to, float amount, DamageType type, HitZone zone, Actor by = null, ShotFlags flags = 0) => new() { Amount = amount, Type = type, Zone = zone, Point = zone == HitZone.Head ? to.EyePosition : to.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back, Attacker = by, Flags = flags, ShotId = Ballistics.NextShotId(), Force = 60f };

        // ---- what a thing looks like from inside

        /// <summary>Everything in it, by name. A number stands there with the moment at which it was read: it may be a moment itself, see Plain.</summary>
        static void Say(SortedDictionary<string, string> to, string name, object v, float now, int deep, HashSet<object> seen, Func<object, bool> stop)
        {
            switch (v)
            {
                case null: to[name] = "null"; return;
                case string s: to[name] = s; return;
                case float f: to[name] = $"~{f:R}~{now:R}"; return;
                case double f: to[name] = f.ToString("0.###"); return;
                case Vector3 p: to[name] = p.ToString("0.00"); return;
                case Quaternion q: to[name] = q.eulerAngles.ToString("0"); return;
                case Color c: to[name] = c.ToString("0.00"); return;
                case Object o: to[name] = !o ? "DESTROYED" : "there"; return;
                case Delegate d: var all = d.GetInvocationList(); to[name] = $"{all.Length} told"; foreach (var x in all) if (x.Target is Object gone && !gone) to[name + " tells the dead " + x.Method.DeclaringType?.Name + "." + x.Method.Name] = "DESTROYED"; return;
            }
            var t = v.GetType(); if (t.IsPrimitive || t.IsEnum) { to[name] = v.ToString(); return; }
            if (v is IEnumerable many) { var n = 0; var dead = 0; foreach (var x in many) { n++; var item = x is DictionaryEntry e ? e.Value : x; if (item is Object o && !o) dead++; else if (n <= 40 && deep > 0 && item != null && (item.GetType().IsValueType || item is string) && many is Array) Say(to, name + "[" + (n - 1) + "]", item, now, deep - 1, seen, stop); } to[name + ".n"] = n + (dead > 0 ? $", {dead} DESTROYED" : ""); return; }
            if (deep <= 0 || stop != null && stop(v) || t.Namespace is not nameof(Hardscope) || !t.IsValueType && !seen.Add(v)) return;
            for (var b = t; b != null && b != typeof(object) && b != typeof(ValueType); b = b.BaseType) foreach (var f in b.GetFields(Own)) Say(to, name + "." + Name(f.Name), f.GetValue(v), now, deep - 1, seen, stop);
        }
        static string Name(string field) => field.StartsWith("<") ? field[1..field.IndexOf('>')] : field;

        SortedDictionary<string, string> Body(Actor z)
        {
            var d = new SortedDictionary<string, string>(StringComparer.Ordinal); var now = Time.time; var seen = new HashSet<object>(); bool Stop(object o) => o is ZombiesMode or UndeadDirector or ZmPerson;
            foreach (var c in z.GetComponentsInChildren<Component>(true))
            {
                if (!c) continue; var way = c.name; for (var p = c.transform; p != z.transform && p.parent && p.parent != z.transform; p = p.parent) way = p.parent.name + "/" + way; way += ":" + c.GetType().Name;
                switch (c)
                {
                    case Transform x when x != z.transform: d[way] = $"{x.localPosition:0.00} {x.localEulerAngles:0} {x.localScale:0.00} {(x.gameObject.activeSelf ? "on" : "off")}"; break;
                    case Renderer r: d[way] = $"{r.enabled} {r.HasPropertyBlock()} {r.forceRenderingOff} {r.shadowCastingMode} layer {r.gameObject.layer}"; if (r is SkinnedMeshRenderer skin && skin.sharedMesh) for (var i = 0; i < skin.sharedMesh.blendShapeCount; i++) d[way + " shape" + i] = skin.GetBlendShapeWeight(i).ToString("0.0"); foreach (var m in r.sharedMaterials) if (m) Paint(d, way + " " + m.name, m); break;
                    case Collider k: d[way] = $"{k.enabled} {k.isTrigger} {(k is CapsuleCollider q ? $"{q.height:0.00} {q.radius:0.00} {q.center:0.00}" : "")}"; break;
                    case Rigidbody b: d[way] = $"{b.isKinematic} {b.useGravity} {b.detectCollisions} {b.interpolation}"; break;
                    case Joint j: d[way] = $"{j.enableCollision}"; break;
                    case Animator a: d[way] = $"{a.enabled} {a.cullingMode} {a.speed:0.00}"; break;
                    case NavMeshAgent a: d[way] = $"{a.enabled} acc {a.acceleration:0.0} r {a.radius:0.00} h {a.height:0.00} {a.obstacleAvoidanceType}"; break;
                    case MonoBehaviour b: for (var t = b.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType) foreach (var f in t.GetFields(Own)) Say(d, way + "." + Name(f.Name), f.GetValue(b), now, 2, seen, Stop); break;
                }
            }
            return d;
        }
        static void Paint(SortedDictionary<string, string> d, string name, Material m)
        {
            var s = m.shader; for (var i = 0; i < s.GetPropertyCount(); i++) { var id = s.GetPropertyNameId(i); switch (s.GetPropertyType(i)) { case UnityEngine.Rendering.ShaderPropertyType.Float or UnityEngine.Rendering.ShaderPropertyType.Range: d[$"{name} {s.GetPropertyName(i)}"] = m.GetFloat(id).ToString("0.00"); break; case UnityEngine.Rendering.ShaderPropertyType.Color or UnityEngine.Rendering.ShaderPropertyType.Vector: d[$"{name} {s.GetPropertyName(i)}"] = m.GetVector(id).ToString("0.00"); break; } }
        }
        /// <summary>The same? For numbers also: as far from now, or both a moment that is over.</summary>
        static bool Alike(string a, string b)
        {
            if (a == b) return true; if (!a.StartsWith("~") || !b.StartsWith("~")) return false; float N(string s, int i) => float.Parse(s.Split('~')[i], System.Globalization.CultureInfo.InvariantCulture); var (x, t, y, u) = (N(a, 1), N(a, 2), N(b, 1), N(b, 2));
            return Mathf.Abs(x - y) < 0.002f || Mathf.Abs(x - t - y + u) < 0.02f || (x == 0f || x > 20f) && x < t && (y == 0f || y > 20f) && y < u;
        }
        static string Plain(string v) => v.StartsWith("~") ? v.Split('~')[1] : v;
        static List<string> Differ(SortedDictionary<string, string> a, SortedDictionary<string, string> b, Func<string, bool> free = null) => a.Keys.Union(b.Keys).Where(k => (free == null || !free(k)) && !Alike(a.GetValueOrDefault(k, "-"), b.GetValueOrDefault(k, "-"))).Select(k => $"{k}: {Plain(a.GetValueOrDefault(k, "-"))} -> {Plain(b.GetValueOrDefault(k, "-"))}").ToList();

        // ---- marks of the last life

        IEnumerator Marks()
        {
            Quiet(); yield return W(1f); var at = _me.transform.position; if (Time.time < 85f) yield return W(85f - Time.time);
            foreach (var kind in new[] { UndeadKind.Walker, UndeadKind.Hound, UndeadKind.Brute, UndeadKind.Detail, UndeadKind.Burster, UndeadKind.Wailer })
            {
                if (kind > UndeadKind.Brute && !_m.Numbers.Has(kind) || kind == UndeadKind.Brute && _m.Numbers.firstBrute <= 0) continue; var z = (ZombieActor)Do(_m.Undead, "Create", kind);
                var point = _m.SpawnPoints.First(p => !p.Window && p.Takes(kind)); var window = _m.SpawnPoints.FirstOrDefault(p => p.Window && p.Takes(kind)); var ways = kind == UndeadKind.Hound || window == null ? new[] { point } : new[] { point, window };
                foreach (var way in ways)
                {
                    SortedDictionary<string, string> Fresh() { z.gameObject.SetActive(true); _m.Undead.Alive.Add(z); Random.InitState(11); z.Begin(way, 1000f, UndeadGait.Walk, 4711); return Body(z); }
                    var first = Fresh();
                    for (var life = 0; life < 6; life++)
                    {
                        yield return Lives(z, kind, life, at); if (z.IsAlive) { _t.Fail($"{kind} would not die in life {life}"); z.ApplyDamage(Hit(z, 1e7f, DamageType.Bullet, HitZone.Chest)); }
                        yield return W(8.6f); var free = ((Stack<ZombieActor>[])typeof(UndeadDirector).GetField("_free", Own).GetValue(_m.Undead))[(int)kind]; if (free.Count == 0 || free.Pop() != z) { _t.Fail($"{kind}: the body did not come back to the pool"); yield break; }
                        var again = Fresh(); var left = Differ(first, again, Same); _t.Expect(left.Count == 0, $"{kind} {(way.Window ? "at a window" : "out of the ground")}, after {How[life]}: nothing of the last life{(left.Count > 0 ? $" but {left.Count}: " + string.Join("; ", left.Take(60)) : "")}");
                    }
                    _m.Undead.Requeue(z); _m.Undead.Pending = 1; ((Stack<ZombieActor>[])typeof(UndeadDirector).GetField("_free", Own).GetValue(_m.Undead))[(int)kind].Pop();
                }
            }
        }
        static readonly string[] How = { "a leg lost, cold, on fire, lured and called", "the Nuke while it is stunned", "a shot in the head in the middle of its own move", "a blast on the way in", "a dance and lightning", "being pulled back while it runs from a scream" };
        /// <summary>What the helpers of a body remember (feet, physics, a turn on the spot) counts only from their next start on; places and moments are written anew before anybody reads them.</summary>
        static bool Same(string k) => Counts.Any(k.EndsWith) || Helpers.Any(k.Contains) || k.EndsWith(":NavMeshAgent");
        static readonly string[] Counts = { ".Id", "_lastPos", ".LastDamageTime", "Stats.Deaths", "ClearAt", "_GlowColor", "_anchor", "_until", "_nextLook", "_nextPath", "_aim", "_leapAt", "_leapHeight", "_led", "_flight", "_side", "_struck", "_slide", "_headLook", "_lastStep", "_lastAttack", "_moving", "_rate", "_swellRate", "_waltzUntil", "_dance", "_gaze", "_prey", "_preyAt", "_turn" },
            Helpers = { "_corners", "_feet.", "_round.", "_dance.", "_unearth.", "_vault.", "_prone.", "_player.", "_wave.", "_lastHit.", "_run.", "_ash._rig", "_hiss.", "Ragdoll." };

        /// <summary>The same for the three great ones: their second visit begins as the first.</summary>
        IEnumerator Bosses()
        {
            if (MapMarker.Find(MarkerType.ZmBoss).Count == 0) yield break; Quiet(); ZmKit.OpenEverything(_m); yield return W(1f); var at = _me.transform.position; for (var i = 0; i < 24; i++) if (NavMesh.SamplePosition(at + Quaternion.Euler(0, i * 15f, 0) * Vector3.forward * 8f, out var h, 1f, NavMesh.AllAreas) && ZombieActor.Clear(h.position, 1.6f, _me.EyePosition)) { at = h.position; break; } var to = Quaternion.LookRotation(Vector3.ProjectOnPlane(_me.transform.position - at, Vector3.up));
            foreach (var id in new[] { "butler", "gardener", "general" })
            {
                SortedDictionary<string, string> first = null; foreach (var end in new[] { "taken away in the middle of a move", "slain", "the last time" })
                {
                    Random.InitState(11); var b = ZmBosses.Summon(id, at, to, 0f, 3); if (!b) { _t.Fail($"no {id}"); break; } var now = Body(b); if (first == null) first = now; else { var left = Differ(first, now, k => Same(k) || Anew.Any(k.Contains)); _t.Expect(left.Count == 0, $"{id} comes again as he came first{(left.Count > 0 ? $", but {left.Count}: " + string.Join("; ", left.Take(60)) : "")}"); }
                    for (var until = Time.time + 25f; Time.time < until && b.Doing == 0;) yield return null; yield return W(0.4f); if (end.StartsWith("taken")) b.Withdraw(); else { for (var until = Time.time + 90f; Time.time < until && b.IsAlive; ) { if (!b.Proof) b.ApplyDamage(Hit(b, b.MaxHealth * 0.05f, DamageType.Explosion, HitZone.Chest, _me)); if (b is ZmGeneral g && g.CoatOn) g.Douse(8f); yield return W(0.1f); } if (b.IsAlive) { _t.Fail($"{id} would not fall (part {b.Part}, {b.State}, {b.Health:0} of {b.MaxHealth:0})"); b.Withdraw(); } }
                    yield return W(10.5f); _m.Undead.ClearAll(); _m.Undead.Pending = 1;
                }
            }
        }

        /// <summary>A boss reads these anew before anybody asks: where the hero is, where he looks, what his hands hold; whether a blow has fallen counts only while he is at one.</summary>
        static readonly string[] Anew = { ".Far", ".Sees", ".To", ".Fallen", ".Fell", "_stride", "_look", "_speedScale", "_watch", "_tools.", "_drag.", "/shears", "/sack", "_serial", ".Stamp" };

        IEnumerator Lives(ZombieActor z, UndeadKind kind, int how, Vector3 hero)
        {
            Vector3 Near(float far) => NavMesh.SamplePosition(hero + Quaternion.Euler(0, Random.value * 360f, 0) * Vector3.forward * far, out var h, 3f, NavMesh.AllAreas) ? h.position : hero;
            switch (how)
            {
                case 0:
                    z.HuntFrom(Near(6f)); yield return W(0.4f); z.Frenzy(5f); z.Chill(6f); z.Extra = true; z.Lure = _me.transform; z.ApplyDamage(Hit(z, 5f, DamageType.Fire, HitZone.Chest, _me)); yield return W(0.3f); for (var i = 0; i < 4 && z.IsAlive; i++) { z.ApplyDamage(Hit(z, z.MaxHealth * 0.2f, DamageType.Bullet, i < 3 ? HitZone.Leg : HitZone.Arm, _me)); yield return W(0.25f); } yield return W(0.6f); z.ApplyDamage(Hit(z, 1e6f, DamageType.Fire, HitZone.Chest, _me)); break;
                case 1: z.HuntFrom(Near(5f)); yield return W(0.5f); z.Chill(5f); z.Stun(2f); yield return W(0.2f); z.ApplyDamage(Hit(z, 1e7f, DamageType.Fire, HitZone.Chest, null, ShotFlags.Ash)); if (z.IsAlive) { yield return W(0.8f); z.ApplyDamage(Hit(z, 1e7f, DamageType.Fire, HitZone.Chest, null, ShotFlags.Ash)); } break;
                case 2:
                    z.HuntFrom(Near(kind == UndeadKind.Wailer ? 12f : 3f)); for (var end = Time.time + 9f; Time.time < end && z.State is not (ZombieActor.Mind.Attacking or ZombieActor.Mind.Swelling or ZombieActor.Mind.Wailing);) { _m.Undead.Pending = 1; yield return null; } yield return W(0.35f); while (z.IsAlive) { z.ApplyDamage(Hit(z, z.MaxHealth, DamageType.Bullet, HitZone.Head, _me)); yield return null; } break;
                case 3: yield return W(0.5f); z.ApplyDamage(Hit(z, z.MaxHealth * 0.35f, DamageType.Explosion, HitZone.Chest, _me)); yield return W(0.3f); while (z.IsAlive) { z.ApplyDamage(Hit(z, z.MaxHealth * 2f, DamageType.Explosion, HitZone.Leg, _me)); yield return null; } break;
                case 4: z.HuntFrom(Near(7f)); yield return W(0.5f); z.Stun(4f); z.Visual.PlayAct("waltz", 4f); yield return W(1f); z.ApplyDamage(Hit(z, 1e6f, DamageType.Electric, HitZone.Chest)); break;
                default: z.HuntFrom(Near(9f)); yield return W(0.4f); z.Frenzy(4f); z.Chill(4f); yield return W(0.2f); _m.Undead.Requeue(z); _m.Undead.Pending = 1; { var free = ((Stack<ZombieActor>[])typeof(UndeadDirector).GetField("_free", Own).GetValue(_m.Undead))[(int)kind]; if (free.Peek() == z) free.Pop(); } z.gameObject.SetActive(true); _m.Undead.Alive.Add(z); z.Begin(_m.SpawnPoints.First(p => !p.Window && p.Takes(kind)), 100f, UndeadGait.Walk, 3); yield return W(0.1f); z.ApplyDamage(Hit(z, 1e6f, DamageType.Bullet, HitZone.Chest, _me)); break;
            }
        }

        // ---- the breath

        /// <summary>Knocked out of it by something that is no hit (somebody gets up again, a boss falls): the breath is over, a shot long after it is no shot into it.</summary>
        IEnumerator Breath()
        {
            Quiet(); if (!_m.Numbers.Has(UndeadKind.Wailer)) yield break; yield return W(0.5f); var z = _m.Undead.Spawn(UndeadKind.Wailer, 1e5f, UndeadGait.Walk); if (!z) { _t.Fail("no Wailer"); yield break; } _m.Undead.Pending = 1;
            var spot = _me.transform.position; for (var i = 0; i < 24; i++) if (NavMesh.SamplePosition(spot + Quaternion.Euler(0, i * 15f, 0) * Vector3.forward * 11f, out var h, 2f, NavMesh.AllAreas) && ZombieActor.Clear(h.position, 1.6f, _me.EyePosition)) { spot = h.position; break; } z.HuntFrom(spot);
            for (var end = Time.time + 25f; Time.time < end && z.State != ZombieActor.Mind.Wailing;) { _m.Undead.Pending = 1; yield return null; } _t.Expect(z.State == ZombieActor.Mind.Wailing, "she breathes in"); yield return W(0.4f); z.Stun(0.6f); yield return W(1f); _t.Expect(z.State != ZombieActor.Mind.Wailing, "knocked out of her breath");
            var points = _m.Points; z.ApplyDamage(Hit(z, 10f, DamageType.Bullet, HitZone.Chest, _me)); _t.Expect(_m.Points - points == ZmRules.HitPoints, $"a hit a second later is a hit like any other ({_m.Points - points} points)"); _m.Undead.ClearAll();
        }

        // ---- darkness

        static string Where(Light l) => $"{l.transform.parent?.parent?.name}/{l.transform.parent?.name}/{l.name}";
        /// <summary>The map's lamps that hold still by themselves.</summary>
        Dictionary<Light, (bool, float, Color)> Lamps() => Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type != LightType.Directional && l.gameObject.scene == _m.gameObject.scene && !l.transform.IsChildOf(_m.transform) && !l.GetComponentInParent<Actor>() && !l.GetComponentsInParent<Transform>().Any(p => p.name.StartsWith("Fire")) && !l.GetComponentsInParent<MonoBehaviour>().Any(h => h.GetType().Name is "LampFlicker" or "ZmMachine" or "DreadPiece" or "FxEffect" or "BlinkLamp")).ToDictionary(l => l, l => (l.enabled, l.intensity, l.color));
        /// <summary>How much light the darkness leaves of the picture at this place, 1 = all.</summary>
        float Night(Vector3 at)
        {
            var least = 1f; foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Exclude)) { if (v.name != "Dark" || !v.enabled || !v.TryGetComponent<SphereCollider>(out var ball)) continue; var out_ = Mathf.Max(0f, Vector3.Distance(at, ball.transform.position) - ball.radius); if (out_ < v.blendDistance) least = 1f - v.weight * (1f - out_ / v.blendDistance); } return least;
        }
        IEnumerator Settled(string what) { var grid = _m.GetComponent<ZmPowerGrid>(); yield return _t.Until(() => !grid.enabled && !grid.Dark, 25, what); yield return W(1f); }

        IEnumerator Dark()
        {
            Quiet(); var grid = _m.GetComponent<ZmPowerGrid>(); ZmKit.OpenEverything(_m); yield return W(1f); yield return Settled("every lamp has settled"); var before = Lamps(); var here = _me.transform.position; var away = here + new Vector3(0, 0, 45f);
            void Back(string what) { var wrong = before.Where(l => l.Key && (l.Key.enabled, l.Key.intensity, l.Key.color) != l.Value).Select(l => $"{Where(l.Key)} {l.Value} now {(l.Key.enabled, l.Key.intensity)}").ToList(); _t.Expect(wrong.Count == 0, $"{what}: all {before.Count} lamps burn as before {string.Join("; ", wrong.Take(5))}"); }
            // A scream in the middle of a Blackout.
            _m.House(true); yield return W(3f); var near = Night(here); var far = Night(away); var lit = before.Where(l => l.Key && l.Value.Item1 && l.Key.enabled).Select(l => Where(l.Key)).ToList(); _t.Expect(near < 0.5f && far < 0.5f && lit.Count == 0, $"Blackout: dark here ({near:0.00}) and 45 m away ({far:0.00}), {lit.Count} lamps burn {string.Join(", ", lit.Take(12))}"); _t.Shot("blackout");
            _m.Scream(null); yield return W(2f); _t.Log($"scream in it: here {Night(here):0.00}, 45 m away {Night(away):0.00}"); yield return W(7f); _t.Expect(Mathf.Abs(Night(here) - near) < 0.02f && Mathf.Abs(Night(away) - far) < 0.02f && before.All(l => !l.Key || !l.Value.Item1 || !l.Key.enabled), $"after a scream in it the whole house is as dark as before (here {Night(here):0.00}, 45 m away {Night(away):0.00})"); _t.Shot("blackout_after_scream");
            _m.House(false); yield return Settled("it ends"); Back("after the Blackout with a scream");
            // The round is over while a scream's darkness lasts.
            _m.Scream(null); yield return W(1f); _m.House(true); yield return W(1.5f); _t.Expect(Night(away) < 0.5f, $"a Blackout that begins in a scream's darkness is one ({Night(away):0.00})"); _m.House(false); yield return W(0.2f); _m.Scream(null); yield return Settled("and ends"); Back("one after another");
            // Now a night in which the breaker is thrown in the dark.
            foreach (var wait in new[] { 3f, -2f })
            {
                var old = _m; GameSession.Restart(); yield return Begins(old); Quiet(); yield return W(1f); grid = _m.GetComponent<ZmPowerGrid>(); if (wait > 0f) { _m.House(true); yield return W(wait); _m.TurnPowerOn(); } else { _m.TurnPowerOn(); yield return W(-wait); _m.House(true); }
                yield return W(12f); var lamps = Lamps(); var on = lamps.Count(l => l.Value.Item1); _t.Log($"the breaker thrown {(wait > 0f ? "in" : "just before")} a Blackout: {on} of {lamps.Count} lamps burn, light {Night(_me.transform.position):0.00}"); _t.Shot(wait > 0f ? "breaker_in_blackout" : "blackout_in_waking"); _m.House(false); yield return Settled("over"); var now = Lamps(); var off = now.Where(l => !l.Value.Item1).Select(l => Where(l.Key)).ToList(); _t.Expect(Mathf.Abs(now.Count(l => l.Value.Item1) - before.Count(l => l.Value.Item1)) <= 0, $"afterwards as many lamps burn as in any night with power ({now.Count(l => l.Value.Item1)} of {before.Count(l => l.Value.Item1)}; {string.Join(", ", off.Take(6))})");
            }
        }

        // ---- every gun, forged twice

        sealed class Finger : ICommandSource { public bool Down; public void Read(ref PlayerCommand c, float dt) { var was = c; c = default; c.Fire = was.Fire; c.Fire.Set(Down, Down && !was.Fire.Held); } }

        IEnumerator Guns()
        {
            Quiet(); ZmKit.OpenEverything(_m); var finger = new Finger(); var hands = _me.Source; _me.Source = finger; var spot = _me.transform.position; var way = Vector3.forward; var far = 0f;
            for (var i = 0; i < 24; i++) { var d = Quaternion.Euler(0, i * 15f, 0) * Vector3.forward; NavMesh.Raycast(spot, spot + d * 14f, out var end, NavMesh.AllAreas); if (end.distance > far) { far = end.distance; way = d; } } var side = Vector3.Cross(Vector3.up, way); typeof(ZmPowerUps).GetField("_dropsThisRound", Own).SetValue(_m.PowerUps, 99);
            foreach (var g in WeaponCatalog.Instance.weapons.Where(w => w.weaponClass != WeaponClass.Melee && (w.inCrate || w.id == "p9")))
            {
                var said = new List<string>(); foreach (var t in new[] { Temper.Fire, Temper.Lightning, Temper.Frost, Temper.Burst })
                {
                    _m.Undead.ClearAll(); yield return null; _m.Undead.Pending = 1; while (_me.Weapons.Current != null) _me.RemoveCurrentWeapon(); var gun = Tempering.Forge(g, t); _m.Forged.Add(g.id); _m.Tempered[g.id] = t; _me.GiveWeapon(gun, true); _me.Teleport(spot, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); yield return W(g.drawTime + 0.4f);
                    var all = new List<ZombieActor>(); for (var i = 0; i < 6; i++) { var z = _m.Undead.Spawn(UndeadKind.Walker, t == Temper.Burst ? 60f : 1e5f, UndeadGait.Shamble); if (!z) continue; z.HuntFrom(NavMesh.SamplePosition(spot + way * (5.5f + i / 3 * 1.2f) + side * ((i % 3 - 1) * 1.1f), out var h, 1.5f, NavMesh.AllAreas) ? h.position : spot + way * 6f); all.Add(z); }
                    var before = _m.Tempers.Struck[(int)t]; var shots = 0; void Shot(ShotEvent e) { if (e.Shooter == _me) shots++; } GameEvents.ShotFired += Shot; yield return W(0.2f);      // until the physics knows where they stand
                    // From the hip a shot may miss all six of them, which says nothing about the effect: filled up and once more.
                    for (var go = 0; go < 4 && (shots == 0 || all.TrueForAll(z => z.IsAlive && z.Health > z.MaxHealth - 0.5f)); go++)      // hurt before a shot: they stand in what the last gun has set alight
                    {
                        if (go > 0) { finger.Down = false; yield return W(0.1f); _me.RefillAmmo(true); }
                        var click = 0f; for (var end = Time.time + 2.2f; Time.time < end;) { var z = _m.Undead.Alive.FirstOrDefault(a => a.IsAlive); if (!z) break; var d = z.BodyCenter - _me.EyePosition; _me.View.SetAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg); if (Time.time > click) { click = Time.time + 0.09f; finger.Down = !finger.Down; } if (g.fireMode is FireMode.Auto or FireMode.Stream) finger.Down = true; yield return null; }
                    }
                    finger.Down = false; GameEvents.ShotFired -= Shot; yield return W(0.4f); var struck = _m.Tempers.Struck[(int)t] - before; var hurt = all.Count(z => !z.IsAlive || z.Health < z.MaxHealth - 0.5f); if (shots == 0 || struck == 0 || hurt == 0) said.Add($"{t}: {shots} shots, {struck} strikes, {hurt} of {all.Count} hurt"); if (HudState.Weapon != gun || !HudState.Upgraded || HudState.Weapon.forgeName != Tempering.Name(g)) said.Add($"{t}: the HUD shows {(HudState.Weapon ? HudState.Weapon.forgeName : "nothing")}");
                }
                _t.Expect(said.Count == 0, $"{g.id}: four effects strike when it is fired {string.Join("; ", said)}");
            }
            _me.Source = hands; _m.Undead.ClearAll(); while (_me.Weapons.Current != null) _me.RemoveCurrentWeapon(); _m.GivePlain(WeaponCatalog.Get("p9"));
        }

        // ---- leaving in the middle

        static readonly string[] Counters = { "_shotId", "_nextId", "Buffer", "_seed", "Near" };
        /// <summary>Every static field of the game.</summary>
        static SortedDictionary<string, string> Statics()
        {
            var d = new SortedDictionary<string, string>(StringComparer.Ordinal); var seen = new HashSet<object>();
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("Hardscope") && !a.GetName().Name.Contains("Scenarios") && !a.GetName().Name.Contains("Harness"))) foreach (var t in a.GetTypes())
                {
                    if (t.ContainsGenericParameters || t.Name.Contains('<')) continue;
                    foreach (var f in t.GetFields(Shared)) { if (f.IsLiteral || Counters.Contains(f.Name)) continue; object v; try { v = f.GetValue(null); } catch { continue; } Say(d, t.Name + "." + Name(f.Name), v, Time.time, v is Object ? 0 : 1, seen, null); }
                }
            return d;
        }
        /// <summary>Loops that sound, and effects that run, by name.</summary>
        static string Running()
        {
            var loops = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude).Where(s => s.isPlaying && s.loop && s.clip).Select(s => s.clip.name).OrderBy(s => s).ToList(); var fx = GameObject.Find("Vfx") is { } root ? root.GetComponentsInChildren<Transform>().Where(x => x.parent == root.transform && x.name.Contains("(Clone)")).Select(x => x.name).OrderBy(s => s).ToList() : new List<string>(); return $"loops {string.Join(", ", loops)}; effects {string.Join(", ", fx)}";
        }

        IEnumerator Again()
        {
            var old = _m; GameSession.Restart(); yield return Begins(old); yield return Mess(); old = _m; GameSession.Restart(); yield return Begins(old); yield return W(2.5f); var first = Statics(); var sounds = Running(); _t.Log("a fresh night: " + sounds);
            foreach (var how in new[] { "death", "restart", "menu" })
            {
                yield return Mess(); old = _m; _t.Log($"in the middle of it: {Running()}");
                if (how == "death") { _me.Invulnerable = false; _m.Perks.LoseAll(); _me.DamageFilter = null; for (var i = 0; i < 200 && _me.IsAlive; i++) { _me.Invulnerable = false; _me.ApplyDamage(Hit(_me, 1e6f, DamageType.Melee, HitZone.Chest)); yield return null; } _t.Expect(!_me.IsAlive && _m.Phase == MatchPhase.Ended, "dead"); _t.Expect(HouseEvent.Now == null && _m.Events.Now == null, "with the night the event ends"); yield return W(4f); }
                if (how == "menu") { GameSession.ToMenu(); yield return _t.Until(() => !ZombiesMode.Current, 40, "in the menu"); yield return W(3f); _t.Log("menu: " + Running()); _t.Expect(HudState.Boss.Name == null && HudState.Perks.Count == 0 && !HudState.Zombies && HouseEvent.Now == null, "nothing of the night on the HUD"); GameSession.Start(ZmKit.Real()); } else GameSession.Restart();
                yield return Begins(old); yield return W(2.5f); var now = Statics(); var left = Differ(first, now, k => k.Contains("Log") || k.Contains("_rng")); _t.Log($"after {how}: {left.Count} static things differ: " + string.Join(" | ", left.Take(60))); var gone = now.Where(x => x.Value.Contains("DESTROYED") && !first.GetValueOrDefault(x.Key, "").Contains("DESTROYED")).Select(x => x.Key + " " + x.Value).ToList(); _t.Expect(gone.Count == 0, $"after {how} nothing static holds on to the last night {string.Join("; ", gone.Take(8))}");
                _t.Expect(_m.Points == ZmRules.StartPoints && _m.Round <= 1 && _m.Perks.Count == 0 && _me.Health == ZmRules.PlayerHealth && _me.MaxHealth == ZmRules.PlayerHealth && _m.HeroSlow == 1f && _me.Modifiers.Move == 1f && _me.Modifiers.Damage == 1f && !_me.Downed && !_me.Invulnerable && _m.Undead.Limit == int.MaxValue && ZmBosses.Everybody.Count == 0 && Time.timeScale == 1f, "a fresh night"); _t.Log("again fresh: " + Running());
            }
        }

        /// <summary>All of it at once: event, boss, trap, crate, Forge, Nuke in the air, gas, fire, cold, the hero on his knees.</summary>
        IEnumerator Mess()
        {
            _me.Invulnerable = true; ZmKit.OpenEverything(_m); _m.Refund(90000); yield return W(1f); yield return _t.Until(() => _m.Undead.Alive.Count > 0, 45, "somebody is here"); _m.Events.Next = _m.Numbers.HasRhythm ? "blackout" : null; _m.SkipTo(9); yield return _t.Until(() => _m.Round == 9 && _m.Undead.Alive.Count > 4, 45, "round 9 runs"); foreach (var p in ZmPerks.All) if (!_m.Perks.Has(p.Id)) _m.Perks.Grant(p);
            foreach (var u in Object.FindObjectsByType<ZmUsable>(FindObjectsInactive.Exclude)) if (u is ZmTrap or ZmForge || u is ZmCrate { Here: true } || u is ZmPerkMachine { Perk: { Id: ZmPerks.SecondWind } }) u.Interact(_me); if (_m.Numbers.HasRhythm) ZmBosses.SummonAtMarker("butler"); _m.Undead.Call(UndeadKind.Walker, 3);
            foreach (var z in _m.Undead.Alive.ToList()) { z.Chill(3f); z.ApplyDamage(Hit(z, 5f, DamageType.Fire, HitZone.Chest, _me)); z.Frenzy(4f); } _m.Gas.Release(_me.transform.position, null); if (_m.Numbers.HasRhythm) _m.Scream(null); yield return W(1f);
            _me.Invulnerable = false; _me.ApplyDamage(Hit(_me, 1e6f, DamageType.Melee, HitZone.Chest)); _m.PowerUps.Collect(ZmPowerUp.DoublePay, _me.transform.position); _m.PowerUps.Collect(ZmPowerUp.Nuke, _me.transform.position); yield return W(SmallBomb.Breath + 0.15f); _t.Expect(_me.IsAlive && _me.Downed, "down, with everything about him");
        }

        // ---- the monkey

        IEnumerator Monkey()
        {
            var old = _m; GameSession.Restart(); yield return Begins(old); var seed = int.Parse(ScenarioRunner.Arg("-hsSeed", "1")); Random.InitState(seed); var until = Time.time + float.Parse(ScenarioRunner.Arg("-hsMonkey", "600"), System.Globalization.CultureInfo.InvariantCulture);
            var hands = new NightHands(); _me.Source = hands; _me.DamageFilter = Healed(_me.DamageFilter); var next = Time.time + 2f; var did = new List<string>(); var idle = 0f; var round = 0; var roundAt = Time.time; var said = new HashSet<string>(); var rounds = 0; var acts = 0; void Bad(string what) { if (said.Add(what[..Mathf.Min(28, what.Length)])) _t.Fail($"{what}, round {_m.Round}, at {Time.time:0}; before it: {string.Join(", ", did.TakeLast(8))}"); }
            while (Time.time < until && _m && _m.Phase == MatchPhase.Playing)
            {
                if (_m.Round != round) { round = _m.Round; roundAt = Time.time; rounds++; } if (_m.Bosses.Holds) roundAt = Mathf.Max(roundAt, Time.time - 100f); Watch(Bad); var nobody = _m.Undead.Alive.Count == 0 && _m.Undead.Pending == 0 && _m.Undead.Called == 0 && !_m.Bosses.Holds; idle = nobody ? idle + Time.deltaTime : 0f; if (idle > 20f) { Bad("nobody is left and the round does not end"); idle = -1e6f; }
                if (Time.time - roundAt > 150f && !_m.Bosses.Holds) { if (Time.time - roundAt > 200f) { Bad($"the round lasts {Time.time - roundAt:0} s: {_m.Undead.Pending} to come, {_m.Undead.Called} called, hold {_m.Undead.Hold}, " + string.Join(", ", _m.Undead.Alive.Select(z => $"{z.Kind} {z.State} {z.transform.position:0} stuck {z.StuckFor:0}"))); roundAt = Time.time; _m.Undead.ClearAll(); _m.Undead.Pending = 0; } else foreach (var z in _m.Undead.Alive.ToList()) if (Random.value < Time.deltaTime) z.ApplyDamage(Hit(z, 1e7f, DamageType.Bullet, HitZone.Chest, _me)); }
                if (Time.time > next) { next = Time.time + Random.Range(0.3f, 4f); var what = Act(); acts++; did.Add($"{Time.time:0} {what}"); if (did.Count > 40) did.RemoveAt(0); }
                yield return null;
            }
            _t.Expect(_m && _m.Phase == MatchPhase.Playing, $"the night goes on after {acts} odd things in {rounds} rounds (seed {seed})"); if (!_m) yield break;
            // Everything over: is it quiet?
            _me.Source = null; Quiet(); foreach (var b in ZmBosses.Everybody.ToArray()) b.Withdraw(); foreach (var x in _m.PowerUps.Live) x.Expire(); _m.Events.End(); yield return W(75f); _t.Log($"a minute after the monkey: {_m.Undead.BodyCount} bodies, {(GameObject.Find("Vfx") is { } fx ? fx.transform.childCount : 0)} effects made; " + Running()); yield return Settled("the lamps are back"); _t.Expect(_m.Tempers.Burning == 0 && _m.Gas.Clouds == 0 && _m.HeroSlow == 1f, "nothing burns, nothing reeks, he walks as he should");
        }
        Func<Actor, DamageInfo, float> Healed(Func<Actor, DamageInfo, float> own) => (a, d) => { var left = own(a, d); if (left < a.Health) return left; a.Heal(1e4f); return 0f; };

        string Act()
        {
            var roll = Random.value; var all = Object.FindObjectsByType<ZmUsable>(FindObjectsInactive.Exclude);
            if (roll < 0.42f) { var u = all[Random.Range(0, all.Length)]; if (u is ZmPowerSwitch && Random.value < 0.7f) return "looks at the breaker"; if (NavMesh.SamplePosition(u.transform.position + u.transform.forward * 1.2f, out var h, 2.5f, NavMesh.AllAreas) && !_me.Downed) _me.Teleport(h.position + Vector3.up * 0.05f, Random.value * 360f); if (Random.value < 0.6f) _m.Refund(Random.Range(0, 20000)); if (_me.Downed) return "crawls"; var prompt = u.Prompt(_me); if (string.IsNullOrEmpty(prompt)) return "wants " + u.name; u.Interact(_me); return $"uses {u.name} ({prompt})"; }
            if (roll < 0.52f) { var p = (ZmPowerUp)Random.Range(0, 6); _m.PowerUps.Collect(p, _me.transform.position); return "takes " + p; }
            if (roll < 0.60f) { _me.ApplyDamage(Hit(_me, Random.value < 0.5f ? 1e5f : 90f, DamageType.Melee, HitZone.Chest)); return _me.Downed ? "goes down" : "is hit"; }
            if (roll < 0.66f && _m.Numbers.HasRhythm) { _m.Events.Next = new[] { "dinnerbell", "siege", "blackout", "whiteout" }[Random.Range(0, 4)]; return "next " + _m.Events.Next; }
            if (roll < 0.69f) { var r = Random.Range(2, 34); foreach (var b in ZmBosses.Everybody.ToArray()) b.Withdraw(); _m.SkipTo(r); return "skips to " + r; }
            if (roll < 0.75f && _m.Numbers.HasRhythm) { var id = new[] { "butler", "gardener" }[Random.Range(0, 2)]; var b = ZmBosses.SummonAtMarker(id, Random.Range(1, 4)); return b ? "calls the " + id : "calls nobody"; }
            if (roll < 0.80f) { foreach (var b in ZmBosses.Everybody.ToArray()) if (Random.value < 0.6f) b.Withdraw(); else for (var i = 0; i < 30 && b.IsAlive; i++) b.ApplyDamage(Hit(b, b.MaxHealth * 0.05f, DamageType.Explosion, HitZone.Chest, _me)); return "is rid of bosses"; }
            if (roll < 0.90f) { var type = new[] { DamageType.Bullet, DamageType.Melee, DamageType.Explosion, DamageType.Fire, DamageType.Electric, DamageType.Gas }[Random.Range(0, 6)]; var by = Random.value < 0.7f ? _me : null; var n = 0; foreach (var z in _m.Undead.Alive.ToList()) if (Random.value < 0.5f && z.IsAlive) { n++; var zone = (HitZone)Random.Range(0, 6); z.ApplyDamage(Hit(z, z.MaxHealth * Random.Range(0.1f, 3f), type, zone, by, Random.value < 0.1f ? ShotFlags.Ash : 0)); } return $"{type} on {n}"; }
            if (roll < 0.94f) { _m.Undead.Call((UndeadKind)Random.Range(0, 6) is var k && (k <= UndeadKind.Walker || k > UndeadKind.Brute && _m.Numbers.Has(k)) ? k : UndeadKind.Walker, Random.Range(1, 5), Random.value < 0.5f ? _m.SpawnPoints[Random.Range(0, _m.SpawnPoints.Count)].Zone : null); return "calls some"; }
            if (roll < 0.97f) { foreach (var z in _m.Undead.Alive) if (Random.value < 0.4f) { if (Random.value < 0.5f) z.Stun(Random.Range(0.2f, 2f)); else z.Chill(2f); } return "stuns and chills"; }
            var guns = WeaponCatalog.Instance.weapons.Where(w => w.weaponClass != WeaponClass.Melee).ToArray(); var gun = guns[Random.Range(0, guns.Length)]; if (_me.HasWeapon(gun.id)) return "has " + gun.id; _m.GivePlain(gun); return "finds " + gun.id;
        }

        /// <summary>What must always be true.</summary>
        void Watch(Action<string> bad)
        {
            var u = _m.Undead; if (u.Pending < 0) { bad($"{u.Pending} to come"); u.Pending = 0; } var seen = new HashSet<ZombieActor>();
            foreach (var z in u.Alive)
            {
                if (!seen.Add(z)) bad($"{z.Kind} is here twice"); if (!z.IsAlive || z.State == ZombieActor.Mind.Dead) bad($"{z.Kind} {z.State} with {z.Health:0} health counts as alive"); if (!z.gameObject.activeInHierarchy) bad($"{z.Kind} is in the pool and here"); if (z.Invulnerable) bad($"{z.Kind} {z.State} cannot be hurt");
                var p = z.transform.position; if (float.IsNaN(p.x + p.y + p.z) || Mathf.Abs(p.x) > 300f || p.y < -30f || p.y > 40f) bad($"{z.Kind} {z.State} is at {p}"); if (z.State is ZombieActor.Mind.Hunting or ZombieActor.Mind.Attacking or ZombieActor.Mind.Wailing or ZombieActor.Mind.Swelling && !z.OnFoot) bad($"{z.Kind} {z.State} has no feet on the ground");
            }
            var perks = _m.Perks; var mods = _me.Modifiers; var most = perks.Has(ZmPerks.Ironhide) ? _m.Numbers.ironhide : ZmRules.PlayerHealth; if (!_me.Downed && Mathf.Abs(_me.MaxHealth - most) > 0.5f) bad($"at most {_me.MaxHealth:0} health, should be {most:0}"); if (_me.Health > _me.MaxHealth + 0.5f) bad("more health than there is");
            if (mods.FireRate > 1f != perks.Has(ZmPerks.HairTrigger) || mods.Reload > 1f != perks.Has(ZmPerks.Quickhands) || mods.Sprint > 1f != perks.Has(ZmPerks.Fleetfoot) || mods.AdsSpeed > 1f != perks.Has(ZmPerks.DeadEye)) bad($"the tonics do not do what is on the bottle: {string.Join(",", HudState.Perks)}"); if (HudState.Perks.Count != perks.Count) bad("the HUD counts other tonics"); if (HudState.Points != _m.Points) bad("the HUD shows other points"); if (_m.Points < 0) bad("less than nothing in the pocket");
            foreach (var gun in Slots()) { var step = _m.StepOf(gun.Def.id); var has = !gun.Upgraded ? 0 : gun.Def.temper == Temper.None ? 1 : 2; if (step != has) bad($"{gun.Def.id} has been in the Forge {has} times, the books say {step}"); }
            if (_m.Events.Now == null != (HouseEvent.Now == null)) bad("the event of the mode and that of the house differ"); if (_m.Events.Now == null && (u.Way != null || u.Loud != 1f)) bad("an event is over and still chooses the ways"); if (ZmBosses.Everybody.Count == 0 && (u.Limit != int.MaxValue || !u.Specials)) bad("no boss is here and the round still makes room for one");
            foreach (var b in ZmBosses.Everybody) if (!b.gameObject.activeSelf || !b.IsAlive) bad($"{b.Kind} is dead or gone and still here"); if (_m.Slot != ZmSlot.Boss && HudState.Boss.Name != null && ZmBosses.Everybody.Count == 0 && _barFor++ > 120) bad("a bar without a boss"); if (HudState.Boss.Name == null) _barFor = 0;
        }
        int _barFor;
        IEnumerable<PlayerWeapons.Slot> Slots() { var w = _me.Weapons; if (w.Current != null) yield return w.Current; if (w.Other != null) yield return w.Other; }
    }
}
