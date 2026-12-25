using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The special kinds of the White House against a hero who does exactly what he is told, in the yard of Blackridge: does the weakness work, does the attack hit who stands there and miss who sees it coming, do lamps and speed come back as they were,
    /// and do the calls for quests and bosses keep their word. How much a person loses to them is measured by ZmMeetings. -hsStrip 1 only photographs their moments, picture after picture.
    /// </summary>
    public class ZmSpecials : Scenario
    {
        /// <summary>All of the map is one part of the White House, known for this kind.</summary>
        public static ZmSheet Sheet(string who, int from = 1) => ZmSheet.Read("{\"runFrom\":8,\"runAll\":18,\"firstBrute\":0,\"firstSecondWind\":0,\"kinds\":[{\"kind\":\"Detail\",\"from\":" + from + ",\"health\":2},{\"kind\":\"Burster\",\"from\":" + from + ",\"health\":0.8},{\"kind\":\"Wailer\",\"from\":" + from + ",\"health\":0.7}],\"areas\":[{\"zone\":\"all\",\"clothes\":\"gala\",\"who\":\"" + who + "\",\"share\":0.3,\"boxes\":[\"-200 200 -200 200 -50 50\"]},{\"zone\":\"b\",\"who\":\"Burster\"},{\"zone\":\"c\",\"who\":\"Wailer\"},{\"zone\":\"d\",\"who\":\"Detail\"}]}");
        public override MatchConfig Config { get { ZombiesMode.TestNumbers = Sheet("Detail"); return ZmKit.Match("ZM_Blackridge"); } }

        ScenarioRunner _t; ZombiesMode _m; ZmTestHero _h; Vector3 _spot, _way, _side; float _lost; int _blows;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 8, "mode running"); _m = ZmKit.Mode; _h = ZmKit.Hero; Random.InitState(5); yield return null; t.Expect(_m.HeroZone == "all" && _m.Numbers.kinds.Length == 3, "the sheet is read, the hero knows where he is");
            var machine = Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude).First(p => p.Perk.Id == ZmPerks.SecondWind); t.Expect(machine.Cost == 0 && machine.Prompt(_h).Contains("free"), $"the first Second Wind is free ({machine.Prompt(_h)})"); var closed = _m.SpawnPoints.Select(p => p.Zone).First(z => !_m.Zones.IsOpen(z));
            if (ScenarioRunner.Arg("-hsStrip", "0") != "1") yield return Mix(closed); _m.StopAllCoroutines(); Clear(); foreach (var g in _m.Gates.ToList()) g.Open(_h.transform.position); _m.TurnPowerOn(); yield return new WaitForSeconds(9f);
            NavMesh.SamplePosition(new Vector3(4.4f, 0, 7.6f), out var spot, 2f, NavMesh.AllAreas); _spot = spot.position; var far = Vector3.zero; for (var a = 0; a < 360; a += 5) { NavMesh.Raycast(_spot, _spot + Quaternion.Euler(0, a, 0) * Vector3.forward * 16f, out var end, NavMesh.AllAreas); if (end.distance > far.magnitude) far = end.position - _spot; } _way = far.normalized; _side = Vector3.Cross(Vector3.up, _way); t.Log($"the lane is {far.magnitude:0.0} m long");
            _h.Damaged += (_, d) => { _lost += d.Amount; _blows++; };
            if (ScenarioRunner.Arg("-hsStrip", "0") == "1") { yield return Strips(); yield break; }
            yield return Detail(); yield return Burster(); yield return Wailer(); yield return Calls(); Clear();
        }

        void Clear() { _m.Undead.ClearAll(); _m.Undead.Pending = 0; _m.Undead.Hold = false; _m.Undead.Limit = int.MaxValue; _m.Undead.Specials = true; _m.Gas.Clear(); }
        void Round(int r) => typeof(ZombiesMode).GetProperty("Round").SetValue(_m, r);
        void Stand() { _h.Teleport(_spot, 0); _h.Invulnerable = false; _h.ResetHealth(1e5f); _h.LookAt(_spot + _way * 5f + Vector3.up * 1.4f); _lost = 0; _blows = 0; }
        ZombieActor Bring(UndeadKind k, float ahead, float aside = 0f, float health = 0f, UndeadGait gait = UndeadGait.Walk)
        {
            var z = _m.Undead.Spawn(k, health > 0f ? health : _m.HealthOf(k), gait); if (!z) { _t.Fail("no " + k + " came"); return null; } if (!NavMesh.SamplePosition(_spot + _way * ahead + _side * aside, out var at, 2f, NavMesh.AllAreas)) _t.Fail("no floor"); z.HuntFrom(at.position); z.transform.rotation = Quaternion.LookRotation(-_way); return z;
        }
        /// <summary>One real bullet out of the hero's eye.</summary>
        void Shoot(ZombieActor z, bool head) { Physics.SyncTransforms(); var at = head ? z.EyePosition : Vector3.Lerp(z.transform.position, z.EyePosition, 0.72f); Ballistics.Fire(new Shot { Shooter = _h, Weapon = WeaponCatalog.Get("carbine"), Origin = _h.EyePosition, Direction = (at - _h.EyePosition).normalized, VisualOrigin = _h.EyePosition, DamageMul = 1f, ShotId = Ballistics.NextShotId() }); }
        IEnumerator Kill(ZombieActor z, bool head, System.Action<int> shots) { var n = 0; while (z.IsAlive && n < 200) { Shoot(z, head); n++; yield return null; yield return null; } shots(n); }

        // ---- the round's own mix: never more than allowed, the first alone, never out of a shut zone
        IEnumerator Mix(string closed)
        {
            _h.Invulnerable = true; _h.Fight = false; _m.SkipTo(6); yield return _t.Until(() => _m.Round == 6 && _m.Undead.Alive.Count > 0, 30, "round 6 with special ones");
            ZombieActor first = null; var company = 0; var after = 0; var most = 0; var seen = new HashSet<(ZombieActor, float)>(); var special = 0; var start = Time.time; var metAt = 0f; var total = _m.Undead.Pending + _m.Undead.Alive.Count; var outside = 0;
            while (Time.time < start + 80f && _m.Undead.Pending + _m.Undead.Alive.Count > 0)
            {
                foreach (var z in _m.Undead.Alive) if (seen.Add((z, z.MaxHealth)) && z.Special) { special++; if (!first) { first = z; metAt = Time.time; company = _m.Undead.Alive.Count - 1; } }
                most = Mathf.Max(most, _m.Undead.Alive.Count(z => z.Special)); if (first && first.IsAlive && Time.time < metAt + 18f) after = Mathf.Max(after, _m.Undead.Alive.Count - 1); outside += _m.Undead.Alive.Count(z => z.Window && !Open(z));
                // Nobody shoots here, and nobody is paid or leaves a Nuke at the hero's feet: ordinary ones fall over after a while, the special ones once the first has been looked at.
                foreach (var z in _m.Undead.Alive.ToList()) if (z.IsAlive && (z.Special ? Time.time > metAt + 19f : !first || Time.time > metAt + 19f) && Random.value < Time.deltaTime * 0.35f) z.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Bullet, Zone = HitZone.Chest });
                yield return null;
            }
            _t.Expect(first && first.Kind == UndeadKind.Detail, "the zone's own kind came"); _t.Expect(company <= _m.Numbers.companyAtFirst, $"the first one comes nearly alone ({company} others)"); _t.Expect(after <= company, $"and nobody joins him while he is new ({after})"); _t.Expect(most <= _m.Numbers.specials, $"never more than two at a time ({most})"); _t.Expect(outside == 0, "nobody at the window of a shut zone"); _t.Log($"{special} special ones among {total}");
            Clear(); _m.Undead.Hold = true; _m.Undead.Call(UndeadKind.Burster, 2, closed); yield return _t.Until(() => _m.Undead.Called == 0, 8, "both called ones are on their way"); _t.Expect(_m.Undead.Alive.Count == 2 && _m.Undead.Alive.All(z => z.Kind == UndeadKind.Burster), $"two were called and two came ({_m.Undead.Alive.Count}, power-ups taken {_m.PowerUps.Collected}, lost {_m.Undead.Requeued})"); _t.Expect(_m.Undead.Alive.All(z => !z.Window || Open(z)), $"called to {closed}, which is shut, they come from an open part");
        }
        bool Open(ZombieActor z) => _m.Zones.IsOpen(_m.SpawnPoints.First(p => p.Window == z.Window).Zone);

        // ---- Detail
        IEnumerator Detail()
        {
            foreach (var r in new[] { 6, 12 })
            {
                Clear(); Stand(); Round(r); var a = Bring(UndeadKind.Detail, 9f); yield return new WaitForSeconds(0.4f); var body = 0; yield return Kill(a, false, n => body = n); var b = Bring(UndeadKind.Detail, 9f); yield return new WaitForSeconds(0.4f); var head = 0; var points = _m.Points; yield return Kill(b, true, n => head = n); points = _m.Points - points; var w = Bring(UndeadKind.Walker, 9f); yield return new WaitForSeconds(0.4f); var plain = 0; yield return Kill(w, false, n => plain = n);
                _t.Log($"Detail, round {r}: {body} hits to the body, {head} to the head; an ordinary one {plain} to the body"); _t.Expect(head * 2.5f <= body, "the head is by far the better way"); _t.Expect(!a.Armoured && b.Armoured, "shot in the body his vest breaks, for the head it need not"); _t.Expect(b.Clean && points >= ZmRules.CleanPoints, $"and the head pays ({points} points)");
            }
            var blows = 0; for (var i = 0; i < 6; i++) { Clear(); Stand(); var z = Bring(UndeadKind.Detail, 4f); var end = Time.time + 6f; while (_blows == 0 && Time.time < end) { _h.LookAt(z.EyePosition); yield return null; } blows += _blows; if (i == 0) ZmKit.Watch(_t, "detail_blow", _h.transform.position, 3f, 0.6f); } _t.Expect(blows == 6 && Mathf.Abs(_lost - ZmRules.DetailDamage) < 1f, $"who stands there is hit ({blows} of 6), for {_lost:0}");
            var missed = 0; var wound = 0f; for (var i = 0; i < 8; i++)
            {
                Clear(); Stand(); var z = Bring(UndeadKind.Detail, 4f); yield return _t.Until(() => z.State == ZombieActor.Mind.Attacking, 8, "he strikes"); var from = Time.time; _h.WalkSpeed = 4.6f; yield return new WaitForSeconds(0.28f); _h.WalkTo(_h.transform.position + _side * (i % 2 == 0 ? 3f : -3f)); while (z.State == ZombieActor.Mind.Attacking && Time.time < from + 3f) yield return null; wound += Time.time - from; if (_blows == 0) missed++;
            }
            _t.Expect(missed >= 7, $"who steps aside 0.28 s after he lifts his arm is not ({missed} of 8 miss; a blow takes {wound / 8:0.00} s)");
            Clear(); Stand(); var fast = 0f; var runs = Bring(UndeadKind.Detail, 14f); for (var u = 0f; u < 3f; u += Time.deltaTime) { fast = Mathf.Max(fast, runs.Velocity.magnitude); yield return null; } _t.Expect(fast is > 1.5f and < 2.6f, $"he walks fast and never runs ({fast:0.0} m/s)"); runs.Frenzy(5f); yield return null; _t.Expect(runs.Gait == UndeadGait.Walk, "not even when somebody screams");
        }

        // ---- Burster
        IEnumerator Burster()
        {
            foreach (var r in new[] { 7, 14 })
            {
                Round(r); Clear(); Stand(); var b = Bring(UndeadKind.Burster, 7.5f); var others = new List<ZombieActor>(); for (var i = 0; i < 6; i++) others.Add(Bring(UndeadKind.Walker, 7.5f + Mathf.Cos(i) * 1.7f, Mathf.Sin(i) * 1.7f)); yield return new WaitForSeconds(0.3f); var points = _m.Points; var shots = 0; yield return Kill(b, false, n => shots = n); yield return new WaitForSeconds(0.15f); ZmKit.Watch(_t, "burst" + r, b.transform.position, 6f, 2f);
                var at = others.Count(z => !z.IsAlive); var by = Time.time + ZmRules.GasFor; while (Time.time < by) { foreach (var z in others) if (z.IsAlive && Vector3.Distance(z.transform.position, _h.transform.position) < 2.6f) z.Stun(1f); yield return null; }
                var dead = others.Count(z => !z.IsAlive); points = _m.Points - points; _t.Log($"Burster, round {r}: {shots} hits; of six around him {at} die at once, {dead} within the cloud; {points} points; the hero loses {_lost:0}"); _t.Expect(dead >= 3, "shot among them he takes at least three with him"); _t.Expect(points >= ZmRules.CloudPoints + 3 * ZmRules.KillPoints, "and all that is paid"); yield return new WaitForSeconds(0.6f); _t.Expect(_m.Gas.Clouds == 0, "the cloud is gone after five seconds");
            }
            Clear(); Stand(); var near = Bring(UndeadKind.Burster, 5f); yield return _t.Until(() => near.State == ZombieActor.Mind.Swelling, 8, "near the hero he swells"); yield return new WaitForSeconds(0.7f); ZmKit.Watch(_t, "swell", _h.transform.position, 3f, 0.6f); yield return _t.Until(() => !near.IsAlive, 2, "and bursts"); yield return new WaitForSeconds(0.1f); _t.Expect(_lost is > 20f and < 60f, $"the burst costs who stands there {_lost:0}");
            yield return new WaitForSeconds(1.2f); _t.Expect(_h.Modifiers.Move < 0.7f, "the gas slows him"); yield return new WaitForSeconds(5f); _t.Expect(_lost < 135f, $"who stays in the cloud to the end loses {_lost:0}, not everything"); _t.Expect(Mathf.Approximately(_h.Modifiers.Move, 1f), "and he walks as before");
            var free = 0; var cost = 0f; for (var i = 0; i < 6; i++) { Clear(); Stand(); _h.WalkSpeed = 4.6f; var z = Bring(UndeadKind.Burster, 5f); yield return _t.Until(() => z.State == ZombieActor.Mind.Swelling, 8, "he swells"); yield return new WaitForSeconds(0.35f); _h.WalkTo(_spot + _side * (i % 2 == 0 ? 6f : -6f) - _way * 2f); yield return new WaitForSeconds(3f); if (_lost <= 0f) free++; cost += _lost; } _t.Expect(free >= 5, $"who walks off when he swells is not touched ({free} of 6, {cost / 6f:0} on average)");
            Clear(); Stand(); var ash = Bring(UndeadKind.Burster, 6f); ash.ApplyDamage(new DamageInfo { Amount = 1e7f, Type = DamageType.Fire, Flags = ShotFlags.Ash, Zone = HitZone.Chest, Attacker = _h, Direction = _way }); yield return new WaitForSeconds(0.2f); _t.Expect(!ash.IsAlive && _m.Gas.Clouds == 0, "burnt by the Nuke he does not burst");
        }

        // ---- Wailer
        /// <summary>The map's lamps that hold still by themselves, so that every one can be compared.</summary>
        static Dictionary<Light, (bool, float, Color)> Lamps() => Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type != LightType.Directional && l.gameObject.scene.name != "DontDestroyOnLoad" && !l.GetComponentsInParent<MonoBehaviour>().Any(h => h.GetType().Name is "LampFlicker" or "ZmMachine" or "FxEffect" or "FxAmbient" or "ZmPowerUpToken")).ToDictionary(l => l, l => (l.enabled, l.intensity, l.color));
        static List<string> Changed(Dictionary<Light, (bool, float, Color)> before) => before.Where(l => l.Key && (l.Key.enabled, l.Key.intensity, l.Key.color) != l.Value).Select(l => $"{l.Key.name}: {l.Value}, now {(l.Key.enabled, l.Key.intensity, l.Key.color)}").ToList();
        IEnumerator Wailer()
        {
            Round(8); var grid = _m.GetComponent<ZmPowerGrid>(); Clear(); Stand(); yield return new WaitForSeconds(1f); var before = Lamps(); var glow = MapMarker.Find(MarkerType.ZmPowerLight).SelectMany(m => m.GetComponentsInChildren<Renderer>()).Distinct().ToDictionary(r => r, r => (r.enabled, r.HasPropertyBlock()));
            var others = new List<ZombieActor>(); for (var i = 0; i < 4; i++) others.Add(Bring(UndeadKind.Walker, 11f, i * 0.8f, 1e6f)); var z = Bring(UndeadKind.Wailer, 13f); var nearest = 99f; void Keep() { nearest = Mathf.Min(nearest, Vector3.Distance(z.transform.position, _h.transform.position)); foreach (var o in others) if (Vector3.Distance(o.transform.position, _h.transform.position) < 3f) o.Stun(0.5f); }
            var end = Time.time + 12f; while (z.State != ZombieActor.Mind.Wailing && Time.time < end) { Keep(); yield return null; } _t.Expect(z.State == ZombieActor.Mind.Wailing, "in sight she breathes in"); var breath = Time.time; ZmKit.Watch(_t, "wailer_breath", z.transform.position, 3f, 0.4f); while (!grid.Dark && Time.time < breath + 4f) { Keep(); yield return null; } _t.Expect(Mathf.Abs(Time.time - breath - ZmRules.BreathFor) < 0.15f, $"for {Time.time - breath:0.00} s, then she screams"); _t.Expect(nearest > 5f, $"she keeps away ({nearest:0.0} m)");
            yield return new WaitForSeconds(1.2f); var off = before.Count(l => l.Key && l.Value.Item1 && !l.Key.enabled); _t.Expect(off > 0, $"{off} of {before.Count} lamps are out"); _t.Expect(others.All(o => o.Gait == UndeadGait.Jog), "the others run"); ZmKit.Watch(_t, "dark", _h.transform.position, 4f, 1.4f); yield return new WaitForSeconds(6.2f); _t.Expect(others.All(o => o.Gait == UndeadGait.Walk), "and walk again before the light is back"); Clear(); yield return new WaitForSeconds(3f); ZmKit.Watch(_t, "light_again", _h.transform.position, 4f, 1.4f);
            var wrong = Changed(before); _t.Expect(!grid.Dark && wrong.Count == 0, $"every one of {before.Count} lamps burns as before {string.Join("; ", wrong.Take(5))}"); _t.Expect(glow.All(g => (g.Key.enabled, g.Key.HasPropertyBlock()) == g.Value), $"and all {glow.Count} shades look as before");
            // One darkness into the middle of another, somewhere else.
            _m.Blackout(_h.BodyCenter, 1f, 16f); yield return new WaitForSeconds(1.3f); _m.Blackout(_h.BodyCenter + _side * 4f, 1.5f, 16f); yield return new WaitForSeconds(6f); wrong = Changed(before); _t.Expect(!grid.Dark && wrong.Count == 0, "also after one darkness in the middle of another " + string.Join("; ", wrong.Take(5)));

            var hushed = 0; for (var i = 0; i < 4; i++)
            {
                Clear(); Stand(); yield return new WaitForSeconds(5f); Bring(UndeadKind.Walker, 12f, 3f, 1e6f).Stun(20f); var w = Bring(UndeadKind.Wailer, 13f, 0f, 1e5f); yield return _t.Until(() => w.State == ZombieActor.Mind.Wailing, 12, "she breathes in"); yield return new WaitForSeconds(0.3f + 0.25f * i); var points = _m.Points; if (i < 3) Shoot(w, false); else w.ApplyDamage(new DamageInfo { Amount = 5f, Type = DamageType.Bullet, Zone = HitZone.Arm, Attacker = _h, Direction = _way }); yield return new WaitForSeconds(2f); if (!grid.Dark && _m.Points - points >= ZmRules.HushPoints) hushed++;
            }
            _t.Expect(hushed == 4, $"any hit in the breath stops her and pays ({hushed} of 4)"); Clear(); Stand(); yield return new WaitForSeconds(5f); Bring(UndeadKind.Walker, 12f, 3f, 1e6f).Stun(20f); var last = Bring(UndeadKind.Wailer, 13f); yield return _t.Until(() => last.State == ZombieActor.Mind.Wailing, 12, "and once more"); last.ApplyDamage(new DamageInfo { Amount = 1e5f, Type = DamageType.Bullet, Zone = HitZone.Chest, Attacker = _h, Direction = _way }); _t.Expect(!last.IsAlive && last.Clean, "killed in the breath is the best way");
            Clear(); Stand(); Bring(UndeadKind.Wailer, 12f); yield return _t.Until(() => _blows > 0, 25, "when nobody else is left she comes herself, the round does not hang on her"); _t.Expect(_lost <= ZmRules.WailerDamage + 1f, $"for {_lost:0}");
        }

        // ---- pictures
        IEnumerator Strip(string name, System.Func<Vector3> at, int count, float every, float far = 4f, float high = 0.7f) { for (var i = 0; i < count; i++) { ZmKit.Watch(_t, $"{name}_{i:00}", at(), far, high); var next = Time.time + every; while (Time.time < next) yield return null; } }
        IEnumerator Strips()
        {
            Round(8); foreach (var k in new[] { UndeadKind.Detail, UndeadKind.Burster, UndeadKind.Wailer }) { Clear(); Stand(); if (k == UndeadKind.Wailer) _m.Undead.Pending = 1; var z = Bring(k, 12f); yield return new WaitForSeconds(1.5f); yield return Strip(k + "_walks", () => z.transform.position, 4, 0.25f, 3f, 0.4f); }
            Clear(); Stand(); var d = Bring(UndeadKind.Detail, 4f); yield return _t.Until(() => d.State == ZombieActor.Mind.Attacking, 8, "he strikes"); yield return Strip("Detail_blow", () => d.transform.position, 8, 0.12f, 3f, 0.4f);
            Clear(); Stand(); d = Bring(UndeadKind.Detail, 9f); yield return new WaitForSeconds(0.5f); while (d.Armoured && d.IsAlive) { Shoot(d, false); yield return null; yield return null; } yield return Strip("Detail_vest", () => d.transform.position, 8, 0.15f, 3f, 0.4f);
            Clear(); Stand(); for (var i = 0; i < 5; i++) Bring(UndeadKind.Walker, 6f + i * 0.5f, (i - 2) * 1.1f); var b = Bring(UndeadKind.Burster, 4f); yield return _t.Until(() => b.State == ZombieActor.Mind.Swelling, 8, "he swells"); var place = b.transform.position; yield return Strip("Burster_bursts", () => place, 14, 0.16f, 5f, 1.6f); yield return Strip("Burster_gas", () => place, 6, 0.8f, 5f, 1.6f);
            Clear(); Stand(); _m.Undead.Pending = 1; var w = Bring(UndeadKind.Wailer, 13f); yield return _t.Until(() => w.State == ZombieActor.Mind.Wailing, 12, "she breathes in"); yield return Strip("Wailer_breath", () => w.transform.position, 14, 0.25f, 3f, 0.4f); yield return Strip("Dark", () => _h.transform.position, 6, 1f, 4f, 1.4f);
            Clear(); Stand(); yield return new WaitForSeconds(5f); _m.Undead.Pending = 1; w = Bring(UndeadKind.Wailer, 13f, 0f, 1e5f); yield return _t.Until(() => w.State == ZombieActor.Mind.Wailing, 12, "she breathes in"); yield return new WaitForSeconds(0.9f); Shoot(w, false); yield return Strip("Wailer_choke", () => w.transform.position, 8, 0.2f, 3f, 0.4f); Clear();
        }

        // ---- calls for quests and bosses, and what all this costs
        IEnumerator Calls()
        {
            Clear(); Stand(); yield return new WaitForSeconds(0.5f); var lure = new GameObject("Lure").transform; lure.position = _spot + _way * 9f; var struck = 0; void Struck(ZombieActor z, Transform l) { if (l == lure) struck++; } _m.Undead.LureStruck += Struck;
            var a = Bring(UndeadKind.Walker, 13f, 0f, 1e5f, UndeadGait.Jog); a.Lure = lure; yield return _t.Until(() => struck > 1, 12, "lured he strikes at the lure"); _t.Expect(Vector3.Distance(a.transform.position, lure.position) < 1.8f && _blows == 0, "and leaves the hero alone"); _h.Teleport(lure.position + _side * 2f, 0); yield return _t.Until(() => _blows > 0, 6, "until the hero is beside him"); _m.Undead.LureStruck -= Struck; Object.Destroy(lure.gameObject); yield return null; yield return null; _t.Expect(!a.Lure, "a lure that is gone is no lure");
            Clear(); Stand(); yield return null; yield return null; var at = _m.Reachable(_spot + Vector3.up * 0.4f); _t.Expect(Vector3.Distance(at, _spot) < 0.6f, "what lies here stays here"); at = _m.Reachable(new Vector3(400f, 0f, 400f)); _t.Expect(Vector3.Distance(at, _m.HeroGround) < 1f, "what falls out of the world comes to the hero's feet");
            _m.Undead.Call(UndeadKind.Walker, 3); yield return _t.Until(() => _m.Undead.Alive.Count > 0, 3, "the first of three called ones"); _m.Undead.Requeue(_m.Undead.Alive[0]); yield return new WaitForSeconds(3f); _t.Expect(_m.Undead.Alive.Count == 3 && _m.Undead.Pending == 0, $"one who got lost is called again, the round owes nobody ({_m.Undead.Alive.Count}, {_m.Undead.Pending})");

            Clear(); Stand(); _h.Invulnerable = true; for (var i = 0; i < 24; i++) { var k = i < 3 ? UndeadKind.Detail : i < 5 ? UndeadKind.Burster : i < 7 ? UndeadKind.Wailer : UndeadKind.Walker; var z = Bring(k, 6f + i % 6 * 1.4f, (i % 5 - 2) * 1.2f, 1e6f, UndeadGait.Jog); if (z && k == UndeadKind.Burster) z.Stun(40f); } _m.Gas.Release(_spot + _way * 6f, _h); yield return new WaitForSeconds(4f);
            using var own = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame"); yield return null; yield return null; var idle = own.LastValue; var watch = System.Diagnostics.Stopwatch.StartNew(); for (var k = 0; k < 300; k++) { _m.Undead.Tick(1e-5f, Time.time); _m.Gas.Tick(Time.time); } var ms = watch.Elapsed.TotalMilliseconds / 300; yield return null; var bytes = (own.LastValue - idle) / 300f;
            _t.Expect(bytes < 40f && ms < 1f, $"24 with seven special ones: {ms:0.00} ms and {bytes:0} bytes a tick"); ZmKit.Watch(_t, "all_kinds", _spot + _way * 6f, 7f, 2.5f);
        }
    }
}
