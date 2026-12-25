using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// What the White House leaves behind, and what a pause does to it. Parts, all or by -hsParts a,b:
    ///   pause  the picture of a snowy lawn stands still while the game is paused, in an ordinary night and in the storm
    ///   storm  what burns, bursts and is written in the white of the storm: nothing in it is darker than the fog behind it (pictures, to be looked at)
    ///   light  when the house holds its breath, blinks or goes into the storm, no picture is suddenly much brighter or darker than the one before
    ///   trips  away from it in the middle of a storm, a blackout, 1814, a boss: Blackridge, a match and the menu are as if one had never been there
    ///   tiers  quality changed and changed back while one plays: the picture is what it was
    ///   shapes two bosses, the Ember, an announcement and the page of the Zombies maps on screens of every shape (pictures, to be looked at)
    ///   frights every fright, let alone and disturbed (paused, a boss, a blackout, a shot, walking away, the door bought): afterwards everything hangs, stands and burns as before, and it has cost no health
    ///   garbage what a quiet minute and each event leave to be swept up, a picture
    ///   beds   in every part of the house one hears the bed of that part, and in the menu and on other maps none of them
    ///   nights started again ten times in the middle of everything: memory and things do not add up
    ///   python3 -I Tools/app.py play HouseTrips .swarm/trips --seconds 900 -- -hsParts pause,light
    /// </summary>
    public class HouseTrips : ReelStage
    {
        public override MatchConfig Config => On(WhiteHouse);
        ZombiesMode M => ZombiesMode.Current;
        static bool Part(string name) { var p = ScenarioRunner.Arg("-hsParts"); return p == null || Array.IndexOf(p.Split(','), name) >= 0; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; LoadingCard.Install();
            if (new[] { "pause", "storm", "light", "tiers", "shapes", "garbage", "frights" }.Any(Part))
            {
                yield return Night(WhiteHouse); if (Part("garbage")) yield return Garbage(); if (Part("pause")) yield return Pause(); if (Part("storm")) yield return Storms(); if (Part("light")) yield return Light(); if (Part("tiers")) yield return Tiers(); if (Part("frights")) yield return Frights(); if (Part("shapes")) yield return Shapes();
            }
            if (Part("beds")) yield return Rooms();
            if (Part("trips")) yield return Trips();
            if (Part("nights")) yield return Nights();
        }

        // ---- the way there

        IEnumerator Arrive()
        {
            var step = Time.captureDeltaTime; Time.captureDeltaTime = 0f; var from = Time.realtimeSinceStartup; yield return null; while (LoadingCard.Up && Time.realtimeSinceStartup - from < 90f) yield return null; Time.captureDeltaTime = step; if (LoadingCard.Up) T.Fail("the loading card stays");
        }
        /// <summary>A quiet night on this map: nobody comes, the player cannot be hurt.</summary>
        IEnumerator Night(string map)
        {
            var old = M; GameSession.Start(new MatchConfig { mode = GameMode.Zombies, scene = map, friendlyBots = 0, enemyBots = 0, scoreLimit = 0, timeLimit = 0 }); yield return Arrive(); yield return T.Until(() => M && M != old && M.Phase == MatchPhase.Playing && M.Hero, 30, "a night on " + map);
            Me = M.Hero as PlayerActor; Me.Invulnerable = true; Me.Source = Hands = new ScriptedInput(); Cam = Local.View; ZmBosses.Quiet = true; ZmDread.Asleep = true; M.Undead.Hold = true; M.Undead.ClearAll(); yield return null;
        }

        // ---- pictures as numbers

        const int Wide = 192, High = 120;
        Color32[] Snap() { var x = Capture.Take(Local.View, Wide, High, false); var c = x.GetPixels32(); Object.DestroyImmediate(x); return c; }
        static float Lit(byte b) { var c = b / 255f; return c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f); }
        /// <summary>Mean light of the picture, linear.</summary>
        static float Mean(Color32[] p) { var s = 0f; foreach (var c in p) s += 0.2126f * Lit(c.r) + 0.7152f * Lit(c.g) + 0.0722f * Lit(c.b); return s / p.Length; }
        /// <summary>How much two pictures differ, in steps of 255 a point.</summary>
        static float Apart(Color32[] a, Color32[] b) { var s = 0f; for (var i = 0; i < a.Length; i++) s += Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b); return s / (3f * a.Length); }

        IEnumerator Pause()
        {
            GameSettings.Data.filmGrain = false; GameSettings.Save(); // grain is drawn anew in every picture, paused or not
            foreach (var storm in new[] { false, true })
            {
                yield return Stand(new Vector3(1.5f, -1.15f, -46.5f), new Vector3(0, 2f, -20f)); if (storm) { HouseEvent.Begin("whiteout"); yield return W(4.5f); } var name = storm ? "storm" : "night"; Hands.Rest(); yield return null;
                var a = Snap(); T.Shot("pause_" + name + "_0_playing"); yield return null; var b = Snap(); MenuHost.I.Open<PauseMenu>(); for (var i = 0; i < 5; i++) yield return null; T.Expect(Time.timeScale == 0f, "the game stands still"); var c = Snap(); T.Shot("pause_" + name + "_1_paused", Local.View); MenuHost.I.CloseAll(); yield return null; yield return null;
                // Time stands still, so the two must be the same but for what burns on the clock of the Mac. Flakes that are gone count about as much as flakes that have moved on by one picture.
                float moving = Apart(a, b), still = Apart(b, c); T.Expect(still < moving * 0.3f, $"{name}: paused, the picture stays as it was (differs by {still:0.00}, from one picture to the next while playing {moving:0.00})"); if (storm) { HouseEvent.End(); yield return W(6f); }
            }
            GameSettings.Data.filmGrain = true; GameSettings.Save();
        }

        IEnumerator Storms()
        {
            yield return Stand(new Vector3(0, 0.05f, 9.5f), new Vector3(0, 1.4f, -4f)); HouseEvent.Begin("whiteout"); yield return W(4.5f); T.Shot("storm_words", Local.View); yield return Stand(new Vector3(3.6f, 0.05f, 4.2f), new Vector3(4.1f, 0.8f, -1.4f)); T.Shot("storm_words_near", Local.View);
            yield return Stand(new Vector3(1.5f, -1.15f, -46.5f), new Vector3(1.5f, 0.2f, -36f)); var fires = new[] { "fire/large", "fire/small", "zm/fire", "fire/large" }; var made = new List<GameObject>(); for (var i = 0; i < fires.Length; i++) made.Add(Services.Vfx.Play(fires[i], new Vector3(-3.5f + i * 3f, -1.2f, i == 3 ? -28f : -37f), Quaternion.identity)); yield return W(1.6f); T.Shot("storm_fires", Local.View); foreach (var g in made) if (g) g.SetActive(false);
            Services.Vfx.Explosion(new Vector3(1.5f, -1.1f, -36f), 5f); for (var i = 0; i < 3; i++) { yield return W(i == 0 ? 0.08f : 0.22f); T.Shot("storm_frag_" + i, Local.View, 960, 600); } yield return W(1f);
            if (M.Undead.Spawn(UndeadKind.Walker, 1e6f, UndeadGait.Shamble) is { } z) { z.HuntFrom(new Vector3(1.5f, -1.2f, -38f)); z.ApplyDamage(new DamageInfo { Amount = 10f, Type = DamageType.Fire, Zone = HitZone.Chest, Attacker = Me }); yield return W(0.8f); T.Shot("storm_burning", Local.View, 960, 600); M.Undead.ClearAll(); } HouseEvent.End(); yield return W(6f);
        }

        IEnumerator Light()
        {
            yield return Stand(new Vector3(0, 0.05f, 9.5f), new Vector3(0, 1.4f, -4f)); yield return Watch("holds its breath", () => ZmDread.Current.Sink(1.5f, 1.1f), 4f, 1.25f);
            yield return Stand(new Vector3(1.5f, -1.15f, -46.5f), new Vector3(0, 2f, -20f)); yield return Watch("goes into the storm", () => HouseEvent.Begin("whiteout"), 5f, 1.25f); yield return Watch("comes out of it", HouseEvent.End, 7f, 1.25f);
        }
        /// <summary>The light of every picture for some seconds after something has begun.</summary>
        IEnumerator Watch(string what, Action begin, float seconds, float most)
        {
            yield return W(1f); var usual = Mean(Snap()); var before = usual; var worst = 1f; var when = 0f; var low = usual; var row = new List<string>(); begin(); var from = Time.time;
            while (Time.time < from + seconds) { yield return null; var now = Mean(Snap()); var step = Mathf.Max(now, 1e-5f) / Mathf.Max(before, 1e-5f); if (step < 1f) step = 1f / step; if (step > worst) { worst = step; when = Time.time - from; } low = Mathf.Min(low, now); before = now; if (row.Count < 400 && Time.frameCount % 6 == 0) row.Add((now / usual).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)); }
            T.Log($"{what}: light ten times a second, 1 = before: {string.Join(" ", row)}"); T.Expect(worst < most, $"{what}: from one picture to the next the light changes at most by {worst:0.00} times (after {when:0.00} s; darkest {low / usual:0.00} of the usual)");
        }

        // ---- another quality, another screen

        IEnumerator Tiers()
        {
            foreach (var storm in new[] { false, true })
            {
                yield return Stand(new Vector3(0, 0.05f, 9.5f), new Vector3(0, 1.4f, -4f), 2f); if (storm) { HouseEvent.Begin("whiteout"); yield return W(4.5f); } var was = GameSettings.Data.quality; var light = new List<float>(); for (var i = 0; i < 8; i++) { light.Add(Mean(Snap())); yield return W(0.2f); } var usual = light.Average();
                foreach (var tier in new[] { 0, 3, 1, 2, was })
                {
                    GameSettings.Data.quality = tier; GameSettings.Save(); yield return W(1.2f); light.Clear(); for (var i = 0; i < 8; i++) { light.Add(Mean(Snap())); yield return W(0.2f); } var now = light.Average(); T.Shot($"tier_{(storm ? "storm_" : "")}{tier}", Local.View, 960, 600); var ok = Mathf.Abs(now / usual - 1f) < (tier == was ? 0.1f : 0.35f); T.Expect(ok, $"{(storm ? "storm, " : "")}quality {tier}: light {now / usual:0.00} of quality {was}");
                }
                if (storm) { HouseEvent.End(); yield return W(6f); }
            }
        }

        static readonly (string name, int w, int h)[] Screens = { ("4x3", 1440, 1080), ("5x4", 1280, 1024), ("mac", 1728, 1117), ("21x9", 2560, 1080), ("32x9", 3840, 1080), ("tall", 1080, 1920) };
        IEnumerator Shapes()
        {
            yield return Stand(new Vector3(0, 0.05f, 9.5f), new Vector3(0, 1.4f, -4f)); ZmBosses.Summon("butler", new Vector3(-1.5f, 0, 0.5f), Quaternion.identity, 0f, 2); ZmBosses.Beside("gardener", new Vector3(1.5f, 0, 0.5f), Quaternion.identity); yield return W(4f); T.Expect(HudState.Boss.Name != null && HudState.BossBeside.Name != null, "two bosses, two bars");
            foreach (var (name, w, h) in Screens) { HudState.Ember = 1f; GameEvents.Announce("BLACKOUT", "Watch for their eyes", AnnounceKind.Round); yield return W(3.4f); HudState.Ember = 1f; GameEvents.Announce("BACK ON YOUR FEET", "Your oldest tonic has worn off", AnnounceKind.Info); yield return W(0.7f); T.Shot("shape_hud_" + name, Local.View, w, h); yield return W(1f); }
            foreach (var b in ZmBosses.Everybody.ToArray()) b.Withdraw(); GameSession.ToMenu(); yield return Arrive(); yield return W(1.5f); GameSettings.Data.KeepRecord(WhiteHouse, 17, 123456); GameSettings.Data.zmSecrets.Add(WhiteHouse); MenuHost.I.Open<ZombiesScreen>(); yield return W(0.6f); foreach (var (name, w, h) in Screens) T.Shot("shape_maps_" + name, Camera.main, w, h); MenuHost.I.CloseAll(); yield return Night(WhiteHouse);
        }

        // ---- frights, disturbed

        static readonly float[][] Spots = { new[] { 0, .05f, .5f }, new[] { 11, .05f, .5f }, new[] { 0, .05f, 8 }, new[] { 19, .05f, 6 }, new[] { 19, .05f, -8 }, new[] { 10, .05f, -5 }, new[] { 0, .05f, -6 }, new[] { -11, .05f, .5f }, new[] { -19, .05f, -9 }, new[] { -19, .05f, 6 }, new[] { -32, -1.15f, 4.75f }, new[] { -45, -1.15f, 4 }, new[] { -44, -1.15f, -2 }, new[] { -51, -1.15f, -2 }, new[] { -58, -1.15f, -2 }, new[] { -58, -1.15f, -8 }, new[] { -45, -1.15f, -7 }, new[] { -52, -5.55f, -6 }, new[] { -30, -5.55f, -6 }, new[] { 0, -5.55f, 5 }, new[] { 26, -5.55f, -4 }, new[] { 34, -5.55f, -4 }, new[] { 45, -5.55f, -2 }, new[] { 54, -1.15f, 3 }, new[] { 45, -1.15f, 5 }, new[] { 34, -1.15f, 9 }, new[] { 10, 5.45f, 7 }, new[] { -12, 5.45f, .5f }, new[] { 9, 5.45f, .5f }, new[] { 16, 5.45f, .5f }, new[] { 17, 5.45f, -6 } };
        static readonly string[] Breaks = { "let alone", "paused", "a boss", "a blackout", "a shot", "walked away", "the doors bought" };
        IEnumerator Frights()
        {
            var d = ZmDread.Current; if (!d) { T.Fail("no director"); yield break; } M.TurnPowerOn(); yield return W(9f); var todo = d.Kinds.ToDictionary(k => k, _ => 0); var tried = 0; var bad = 0; var last = int.Parse(ScenarioRunner.Arg("-hsBreaks", Breaks.Length.ToString()));
            if (last > 1 || ScenarioRunner.Arg("-hsBreaks") == "1") foreach (var p in DreadPiece.All.Where(p => p.what == DreadPiece.What.Pane)) { var from = p.Middle + p.transform.forward * 3.4f; if (UnityEngine.AI.NavMesh.SamplePosition(from + Vector3.down, out var floor, 1.6f, UnityEngine.AI.NavMesh.AllAreas)) { yield return Stand(floor.position + Vector3.up * 0.05f, p.Middle); T.Shot($"pane_{p.Middle.x:0}_{p.Middle.z:0}", Local.View, 640, 414); } }
            for (var round = 0; round < 5 && todo.Values.Any(n => n < last); round++) foreach (var s in Spots) for (var yaw = 0; yaw < 360; yaw += 45)
            {
                var at = new Vector3(s[0], s[1], s[2]); var way = Quaternion.Euler(0, yaw + round * 20, 0) * Vector3.forward; if (!todo.Values.Any(n => n < last)) break; Hands.Rest(); Me.Teleport(at, 0); Look(Me.EyePosition + way * 5f); yield return null; yield return null;
                foreach (var kind in todo.Keys.ToArray())
                {
                    if (todo[kind] >= last) continue; var how = Breaks[todo[kind]]; if (how == "the doors bought" && todo.Any(p => p.Value < last - 1 && p.Key != kind && round < 4)) continue; var had = Still(); if (!d.Do(kind)) continue; todo[kind]++; tried++; var health = Me.Health; var from = Time.time; var where = d.LastSpot; if (how == "let alone") { for (var i = 0; i < 4; i++) { yield return W(0.55f); if (kind is not ("lamps_behind" or "steps" or "knock" or "moved" or "painting")) Look(d.Guest.Here ? d.Guest.Chest : where); yield return null; T.Shot($"fright_{kind}_{i}", Local.View, 640, 414); } } else yield return W(0.7f);
                    switch (how)
                    {
                        case "paused": MenuHost.I.Open<PauseMenu>(); for (var i = 0; i < 8; i++) yield return null; MenuHost.I.CloseAll(); break;
                        case "a boss": ZmBosses.Summon("butler", M.HeroGround + way * -4f, Quaternion.identity); yield return W(3f); foreach (var b in ZmBosses.Everybody.ToArray()) b.Withdraw(); break;
                        case "a blackout": M.House(true); yield return W(3f); M.House(false); break;
                        case "a shot": GameEvents.RaiseShot(new ShotEvent { Shooter = Me, Weapon = WeaponCatalog.Get("p9"), Origin = Me.EyePosition, Direction = way }); break;
                        case "walked away": Me.Teleport(new Vector3(0, 0.05f, 8f), 0); break;
                        case "the doors bought": foreach (var g in M.Gates.ToArray()) g.Open(M.Hero.transform.position); yield return W(3f); break;
                    }
                    while ((d.Busy || (HudState.Boss.Name != null)) && Time.time < from + 60f) yield return null; yield return W(how == "a blackout" || kind == "candles" ? 14f : 4f); var wrong = d.Busy ? "it never ended" : d.Guest.Here ? "the guest stands there still" : Me.Health < health ? $"it cost {health - Me.Health:0} health" : how == "the doors bought" ? null : Moved(had); if (wrong != null) bad++; T.Expect(wrong == null, $"{kind} at {where:0.0}, {how}, {Time.time - from:0} s{(wrong == null ? "" : ": " + wrong)}"); Me.Teleport(at, 0); Look(Me.EyePosition + way * 5f); yield return null; yield return null;
                }
            }
            // Those that no place of the tour has given: once round each of their pieces, from every spot of floor within reach.
            foreach (var kind in todo.Keys.Where(k => todo[k] == 0).ToArray())
            {
                var what = kind switch { "hands" => DreadPiece.What.Hands, "door" => DreadPiece.What.Door, "chair" => DreadPiece.What.Chair, "moved" => DreadPiece.What.Moves, "sheet_breath" or "sheet_gone" => DreadPiece.What.Body, "coats" => DreadPiece.What.Coats, "pane" => DreadPiece.What.Pane, "candles" => DreadPiece.What.Candles, "painting" => DreadPiece.What.Painting, "front_door" => DreadPiece.What.Planks, _ => DreadPiece.What.Still };
                var goals = kind == "edge" ? DreadPlaces.Holes.Select(h => ("hole", h.at + Vector3.down * 3.8f, h.at)).ToArray() : what == DreadPiece.What.Still ? new (string, Vector3, Vector3)[0] : DreadPiece.All.Where(p => p.what == what).Select(p => (p.name, p.Middle, p.what is DreadPiece.What.Hands or DreadPiece.What.Pane or DreadPiece.What.Door or DreadPiece.What.Painting ? p.Middle + p.transform.forward * 0.25f : p.Over)).ToArray(); if (goals.Length == 0) T.Log($"{kind}: no piece of its kind in this scene");
                foreach (var (name, middle, over) in goals)
                {
                    var secret = MapMarker.Find(MarkerType.ZmQuest).Select(q => (q, far: Vector3.Distance(q.transform.position, middle))).OrderBy(q => q.far).First(); int spots = 0, clear = 0, came = 0; foreach (var away in new[] { false, true }) for (var r = 1.6f; r < 14f && came == 0; r += 1.2f) for (var a = 0; a < 360 && came == 0; a += 20)
                    {
                        var to = middle + Quaternion.Euler(0, a, 0) * Vector3.forward * r; if (!UnityEngine.AI.NavMesh.SamplePosition(to, out var hit, 1.2f, UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(hit.position.y - middle.y) > 2.2f) continue; spots++; Me.Teleport(hit.position + Vector3.up * 0.05f, 0); var eye = Me.EyePosition; Look(away ? eye * 2f - over : over); yield return null; yield return null; if (!Physics.Linecast(Me.EyePosition, over, Layers.SightMask, QueryTriggerInteraction.Ignore)) clear++; if (d.Do(kind)) { came++; todo[kind]++; }
                    }
                    if (came > 0) { var until = Time.time + 60f; while (d.Busy && Time.time < until) yield return null; yield return W(1f); } T.Log($"{kind}: {name} at {middle:0.0}, {spots} spots of floor about it, {clear} see it, {(came > 0 ? "it came" : "it NEVER comes")}; nearest thing of the secret {secret.q.id} {secret.far:0.0} m off");
                }
            }
            T.Log($"{tried} frights, {bad} left something behind; without a place for all of it: {string.Join(", ", todo.Where(p => p.Value < last).Select(p => $"{p.Key} {p.Value}"))}");
        }
        /// <summary>Doors, moving parts of the ruin and steady lamps, as they are now.</summary>
        sealed class Was { public readonly List<DreadPiece> Swing = new(); public readonly List<(Transform t, Vector3 at, Quaternion turn, string name)> Parts = new(); public readonly List<(Light l, float strong, bool on)> Lamps = new(); }
        Light[] _steady;
        Was Still()
        {
            var w = new Was(); foreach (var m in MapMarker.Find(MarkerType.ZmDoor)) foreach (Transform c in m.transform) w.Parts.Add((c, c.localPosition, c.localRotation, "door " + m.zone)); foreach (var p in DreadPiece.All) if (p.mover && p.what is DreadPiece.What.Door or DreadPiece.What.Chair or DreadPiece.What.Coats or DreadPiece.What.Planks) w.Parts.Add((p.mover, p.mover.localPosition, p.mover.localRotation, p.name)); w.Swing.AddRange(DreadPiece.All);
            _steady ??= Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.gameObject.scene == M.gameObject.scene && l.type != LightType.Directional && !l.GetComponentInParent<DreadPiece>() && !l.GetComponentInParent<Actor>() && !l.transform.IsChildOf(M.transform) && l.GetComponentsInParent<MonoBehaviour>().All(x => x.GetType().Name is not ("LampFlicker" or "BlinkLamp"))).ToArray(); foreach (var l in _steady) if (l) w.Lamps.Add((l, l.intensity, l.enabled)); return w;
        }
        static string Moved(Was w)
        {
            // What has been pushed swings on until it hangs still, and rests while nobody looks.
            foreach (var (t, at, turn, name) in w.Parts) if (t && !w.Swing.Exists(p => p && p.mover == t && Mathf.Abs(p.Kick) > 0.01f) && ((t.localPosition - at).magnitude > 0.004f || Quaternion.Angle(t.localRotation, turn) > 0.6f)) return $"{name}/{t.name} is {(t.localPosition - at).magnitude * 100f:0.0} cm and {Quaternion.Angle(t.localRotation, turn):0.0} degrees off";
            foreach (var (l, strong, on) in w.Lamps) if (l && (l.enabled != on || Mathf.Abs(l.intensity - strong) > strong * 0.05f + 0.01f)) return $"lamp {l.transform.parent?.name}/{l.name} at {l.transform.position:0.0} was {(on ? "on" : "off")} {strong:0.00}, is {(l.enabled ? "on" : "off")} {l.intensity:0.00}"; return null;
        }

        // ---- what has to be swept up

        IEnumerator Garbage()
        {
            yield return W(4f);
            // The finished game has no counter for it, so nothing is swept up for a while and the heap is weighed before and after.
            IEnumerator Weigh(string what, float seconds, long most) { yield return W(1f); GC.Collect(); yield return null; UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Disabled; var from = GC.GetTotalMemory(false); var n = 0; for (var end = Time.time + seconds; Time.time < end; n++) yield return null; var each = (GC.GetTotalMemory(false) - from) / (float)Mathf.Max(1, n); UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Enabled; T.Expect(each <= most, $"{what}: {each:0} bytes a picture, {n} pictures"); }
            foreach (var (name, x, y, z) in new[] { ("hall", 0f, 0.05f, 9f), ("lawn", 1.5f, -1.15f, -46.5f), ("tunnel", 20f, -5.55f, -4f), ("upstairs", -9f, 5.45f, 0.5f) }) { yield return Stand(new Vector3(x, y, z), new Vector3(0, y + 1.4f, 0)); yield return Weigh(name, 6f, 400); }
            HouseEvent.Begin("whiteout"); yield return Weigh("the storm", 6f, 400); HouseEvent.End(); M.House(true); yield return Weigh("a blackout", 5f, 400); M.House(false); yield return W(3f); ZmBosses.Summon("butler", M.HeroGround + Vector3.back * 5f, Quaternion.identity); yield return W(3f); yield return Weigh("the Butler", 8f, 700); foreach (var b in ZmBosses.Everybody.ToArray()) b.Withdraw(); ZmEra.Ensure().Go(ZmEra.Era.Then, 0f); yield return Weigh("1814", 6f, 400); ZmEra.Ensure().Go(ZmEra.Era.Now, 0f); yield return W(1f);
        }

        // ---- what is left behind

        static readonly int Storm = Shader.PropertyToID("_HsStorm");
        static Dictionary<string, string> State()
        {
            var s = new Dictionary<string, string> { ["mood"] = $"{HouseMood.Now} {HouseMood.Happening} holding {HouseMood.Holding}", ["event"] = HouseEvent.Now ?? "none", ["era"] = ZmEra.At.ToString(), ["storm"] = Shader.GetGlobalFloat(Storm).ToString("0.00"), ["time"] = Time.timeScale.ToString("0.00"), ["banner"] = BossPlate.Room.ToString("0"), ["boss"] = HudState.Boss.Name ?? "none", ["ember"] = HudState.Ember.ToString("0"), ["downed"] = HudState.DownedLeft.ToString("0.0"), ["dread"] = $"{(ZmDread.Current ? "director" : "none")} {DreadPiece.All.Count} pieces", ["secret"] = ZmSecret.Current ? "secret" : "none", ["bosses"] = ZmBosses.Everybody.Count.ToString() };
            s["sky"] = $"{(RenderSettings.skybox ? RenderSettings.skybox.name : "none")} fog {RenderSettings.fog} {RenderSettings.fogColor} {RenderSettings.fogDensity:0.0000} sky {RenderSettings.ambientSkyColor} {RenderSettings.ambientMode} {RenderSettings.ambientIntensity:0.00}";
            s["volumes"] = string.Join(", ", Object.FindObjectsByType<Volume>(FindObjectsInactive.Exclude).Where(v => v.isActiveAndEnabled && v.weight > 0.004f).Select(v => $"{v.name} {v.priority:0} {v.weight:0.00}").OrderBy(x => x)); s["always there"] = string.Join(", ", Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(x => !x.parent && x.gameObject.scene.name == "DontDestroyOnLoad" && !x.name.StartsWith("Capture")).Select(x => x.name).OrderBy(x => x));
            s["beds of the house"] = Beds(); s["loops"] = string.Join(", ", Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude).Where(a => a.isPlaying && a.loop && a.clip && a.volume > 0.002f).Select(a => $"{(a.gameObject.name.StartsWith("Voice") ? "a voice" : a.gameObject.name)}, {a.clip.length:0.0} s").OrderBy(x => x)); return s;
        }
        /// <summary>Which beds of HouseAmbience sound, and how loud. It keeps that to itself.</summary>
        static string Beds()
        {
            var t = Type.GetType("Hardscope.HouseAmbience, Hardscope.Audio"); var o = t == null ? null : Object.FindAnyObjectByType(t); if (!o) return "none"; const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static; var level = (float[])t.GetField("_level", Own).GetValue(o); var names = (string[])t.GetField("BedCues", Own).GetValue(null);
            var on = Enumerable.Range(0, level.Length).Where(i => level[i] > 0.02f).Select(i => $"{names[i]} {level[i]:0.00}").ToArray(); return on.Length == 0 ? "none" : string.Join(", ", on);
        }
        /// <summary>Every material that is in memory, by name, with a number for all it holds: who paints a shared one and forgets it is found by that.</summary>
        static Dictionary<string, int> Paint() { var d = new Dictionary<string, int>(); foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (m && !m.name.Contains("(Instance)") && !m.name.Contains("Clone") && !m.shader.name.EndsWith("/Character")) d[m.name + "/" + m.shader.name] = m.ComputeCRC(); return d; }
        void Same(string where, Dictionary<string, string> had, Dictionary<string, string> now) { foreach (var (k, v) in had) T.Expect(now[k] == v, now[k] == v ? $"{where}: {k} as in a fresh game" : $"{where}: {k} is \"{now[k]}\", in a fresh game \"{v}\""); }

        IEnumerator Quiet(string map) { yield return Night(map); var at = MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform; yield return Stand(at.position + Vector3.up * 0.05f, at.position + at.forward * 6f + Vector3.up * 1.4f, 9f); }   // the first round lets the light sink for a moment
        float _light; List<float> _looks = new();
        IEnumerator Lights() { _looks.Clear(); for (var i = 0; i < 9; i++) { _looks.Add(Mean(Snap())); yield return W(0.37f); } _looks.Sort(); _light = _looks[4]; }

        IEnumerator Rooms()
        {
            yield return Night(WhiteHouse); foreach (var (at, bed) in new[] { (new Vector3(0, 0.05f, 8f), "amb/wh_state 1.00"), (new Vector3(1.5f, -1.15f, -46.5f), "amb/wh_snow 1.00"), (new Vector3(-45, -1.15f, 4), "amb/wh_west 1.00"), (new Vector3(20, -5.55f, -4), "amb/wh_tunnel 1.00"), (new Vector3(-9, 5.45f, 0.5f), "amb/wh_upstairs 1.00") }) { Me.Teleport(at, 0); yield return W(3f); var now = Beds(); T.Expect(now == bed, $"at {at:0.0} one hears {now}, it should be {bed}"); }
            GameSession.ToMenu(); yield return Arrive(); yield return W(4f); T.Expect(Beds() == "none", "in the menu afterwards: " + Beds()); yield return Night(Blackridge); yield return W(4f); T.Expect(Beds() == "none", "on Blackridge afterwards: " + Beds()); GameSession.ToMenu(); yield return Arrive();
        }

        IEnumerator Trips()
        {
            yield return Quiet(Blackridge); yield return Lights(); var fresh = _light; var state = State(); var paint = Paint(); T.Shot("trip_0_fresh", Local.View); foreach (var (k, v) in state) T.Log($"fresh {k}: {v}"); state["beds of the house"] = "none"; GameSession.ToMenu(); yield return Arrive(); yield return W(8f); var menu = State();
            foreach (var what in new[] { "storm", "blackout", "1814", "dawn", "boss", "breath" })
            {
                yield return Night(WhiteHouse); var hero = M.HeroGround;
                switch (what)
                {
                    case "storm": M.Events.Begin(M.Events.Find("whiteout")); yield return W(4f); break;
                    case "blackout": M.Events.Begin(M.Events.Find("blackout")); yield return W(2f); break;
                    case "1814": case "dawn": ZmEra.Ensure().Go(what == "dawn" ? ZmEra.Era.Dawn : ZmEra.Era.Then, 0f); yield return W(2f); break;
                    case "boss": ZmBosses.Summon("butler", hero + Vector3.back * 3f, Quaternion.identity); yield return W(5f); T.Expect(HudState.Boss.Name != null, "a boss is here"); break;
                    case "breath": HouseMood.Hold(30f); yield return W(1.5f); break;
                }
                T.Shot("trip_" + what, Local.View, 960, 600); yield return Quiet(Blackridge); yield return Lights(); Same("Blackridge after " + what, state, State()); T.Expect(Mathf.Abs(_light / fresh - 1f) < 0.2f, $"Blackridge after {what}: as bright as in a fresh game ({_light / fresh:0.00})"); var changed = Paint().Where(p => paint.TryGetValue(p.Key, out var crc) && crc != p.Value).Select(p => p.Key).ToArray(); T.Log($"materials that differ from a fresh game: {(changed.Length == 0 ? "none" : string.Join(", ", changed.Take(12)))}");
            }
            T.Shot("trip_9_last", Local.View); yield return Night(WhiteHouse); M.Events.Begin(M.Events.Find("whiteout")); ZmBosses.Summon("butler", M.HeroGround + Vector3.back * 3f, Quaternion.identity); yield return W(4f); GameSession.ToMenu(); yield return Arrive(); yield return W(8f); Same("the menu", menu, State());
        }

        IEnumerator Nights()
        {
            int N<X>() where X : Object => Resources.FindObjectsOfTypeAll<X>().Length; var rows = new List<(float native, float managed, int things)>(); var n = int.Parse(ScenarioRunner.Arg("-hsNights", "10")); Dictionary<string, int> second = null;
            for (var i = 0; i < n; i++)
            {
                if (i == 0) yield return Night(WhiteHouse); else { var old = M; GameSession.Restart(); yield return Arrive(); yield return T.Until(() => M && M != old && M.Phase == MatchPhase.Playing && M.Hero, 30, $"night {i + 1}"); Me = M.Hero as PlayerActor; Me.Invulnerable = true; }
                M.TurnPowerOn(); foreach (var g in M.Gates.ToArray()) g.Open(M.Hero.transform.position); for (var k = 0; k < 20; k++) M.Undead.Spawn(k % 7 == 3 ? UndeadKind.Burster : k % 7 == 5 ? UndeadKind.Detail : UndeadKind.Walker, 100, UndeadGait.Walk); yield return W(3f); HouseEvent.Begin("whiteout"); ZmBosses.Summon(i % 2 == 0 ? "butler" : "gardener", M.HeroGround + Vector3.back * 3f, Quaternion.identity); foreach (var kind in new List<string>(ZmDread.Current.Kinds)) ZmDread.Current.Do(kind); yield return W(3f); HouseEvent.End(); if (i % 3 == 1) ZmEra.Ensure().Go(ZmEra.Era.Then, 0f); foreach (var z in M.Undead.Alive.ToArray()) z.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Explosion, Attacker = M.Hero, Direction = Vector3.up, Force = 60f }); yield return W(2f);
                for (var k = 0; k < 4; k++) { Capture.Glimpse(); yield return null; } GC.Collect(); yield return Resources.UnloadUnusedAssets(); yield return null; var by = Resources.FindObjectsOfTypeAll<Object>().Where(x => x).GroupBy(x => x.GetType().Name).ToDictionary(g => g.Key, g => g.Count()); if (i == 1) second = by;
                var native = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576f; var managed = GC.GetTotalMemory(true) / 1048576f; var things = by.Values.Sum(); rows.Add((native, managed, things)); T.Log($"NIGHT {i + 1}: engine {native:0} MB, scripts {managed:0.0} MB, textures {Texture.currentTextureMemory / 1048576f:0} MB, {things} things: {N<GameObject>()} objects, {N<Material>()} materials, {N<Mesh>()} meshes, {N<Texture>()} textures, {N<AudioSource>()} sources, {N<ScriptableObject>()} data");
                if (i == n - 1 && second != null) foreach (var (k, v) in by.Select(p => (p.Key, p.Value - (second.TryGetValue(p.Key, out var was) ? was : 0))).Where(p => Mathf.Abs(p.Item2) > 3).OrderByDescending(p => p.Item2).Take(14)) T.Log($"  since the second night: {v:+0;-0} {k}");
            }
            if (rows.Count > 2) { var a = rows[1]; var b = rows[^1]; T.Expect(b.native - a.native < 40f, $"the engine holds {b.native - a.native:0} MB more after {rows.Count} nights than after two"); T.Expect(b.managed - a.managed < 8f, $"the scripts {b.managed - a.managed:0.0} MB more"); }
            GameSession.ToMenu(); yield return Arrive(); yield return W(2f);
        }
    }
}
