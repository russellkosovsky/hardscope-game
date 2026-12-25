using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The White House by ear, without the map: every wing's ambience, the warnings of enemies and bosses against a horde, the music and who chooses it, and house_mix.wav, a tape for a person to listen to, with its list of times in house_mix.txt.
    ///   python3 -I Tools/u.py play HouseSound .swarm/house --seconds 900       then Tools/audio/check.py horde .swarm/house
    /// </summary>
    public class HouseSound : TapeScenario
    {
        public override string Scene => "Dev_Range";
        /// <summary>What must cut through, and how far away it is when it matters.</summary>
        static readonly (string cue, float metres, float seconds)[] Warnings =
        {
            (WhCues.WailerBreath, 18f, 1.5f), (WhCues.BursterFuse, 4f, 1.2f), (WhCues.BursterHiss, 7f, 1.5f), (WhCues.ButlerWarn, 3.5f, 0.7f), (WhCues.TrayThrow, 9f, 0.7f), (WhCues.TrayFly, 7f, 0.8f), (WhCues.ButlerBell, 10f, 1.2f), (WhCues.GardenerWarn, 3.5f, 0.7f), (WhCues.RootsWarn, 2f, 0.8f),
            (WhCues.GeneralWarn, 3.5f, 0.7f), (WhCues.BossAppear, 9f, 0.9f), (WhCues.BrazierDying, 6f, 1.5f), (WhCues.FountainGurgle, 9f, 1.5f), (WhCues.DetailBreak, 8f, 0.6f), (WhCues.PhoneRing, 25f, 2f), (WhCues.Right, 0f, 1f), (WhCues.Wrong, 3f, 1.5f), (WhCues.BossNears, 9f, 6f), (WhCues.GardenerHedge, 7f, 1.2f), (WhCues.Wave, 0f, 2.5f),
        };
        Transform _cam; IAudioService _a; HouseAmbience _house; readonly List<string> _list = new(); float _next, _shot;
        Vector3 Off(float metres, float degrees) => _cam.position + Quaternion.Euler(0, degrees, 0) * _cam.forward * metres;

        public override IEnumerator Run(ScenarioRunner t)
        {
            Runner = t; var bank = SoundBank.Instance; _a = Services.Audio; _cam = new GameObject("Ears").AddComponent<Camera>().transform; Local.View = _cam.GetComponent<Camera>(); MapInfo.Current.ambienceCue = WhCues.Ambience; HouseMood.Now = HouseMood.Kind.Gala; HudState.Boss = default;
            var ids = typeof(WhCues).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(string) && f.Name != nameof(WhCues.Ambience)).Select(f => (string)f.GetRawConstantValue()).Concat(Enumerable.Range(0, 12).SelectMany(i => new[] { WhCues.Bell(i), WhCues.BellOnTheLine(i) })).ToList();
            var none = ids.Where(id => !bank.Has(id)).ToList(); t.Expect(none.Count == 0, $"all {ids.Count} sounds of the house are there: missing " + string.Join(" ", none));
            foreach (var (id, s) in new[] { (WhCues.WailerBreath, WhCues.BreathIn), (WhCues.BursterFuse, WhCues.Fuse), (WhCues.ButlerWarn, WhCues.BlowWarning), (WhCues.GardenerWarn, WhCues.BlowWarning), (WhCues.GeneralWarn, WhCues.BlowWarning), (WhCues.RootsWarn, WhCues.RootsWarning) })
                t.Expect(bank.Find(id).clips.All(c => Mathf.Abs(c.length - s) < 0.03f), $"{id} lasts {s} s ({string.Join(" ", bank.Find(id).clips.Select(c => c.length.ToString("0.00")))})");
            t.Expect(AudioService.Tape(true), "recording instead of playing out loud"); _house = AudioService.Instance.GetComponent<HouseAmbience>(); _house.Restart(); yield return Pump();
            yield return Wings(t); yield return Events(t); yield return Scares(t); yield return Choking(t); yield return Horde(); yield return Music(t); yield return ForAPerson(t); AudioService.Tape(false);
        }

        static readonly (string name, Vector3 at, HouseAmbience.Zone zone)[] Places =
        {
            ("state", new Vector3(0, 1.7f, 6), HouseAmbience.Zone.State), ("lawn", new Vector3(4, 0.5f, -30), HouseAmbience.Zone.Snow), ("west", new Vector3(-50, 0.5f, 0), HouseAmbience.Zone.West), ("east", new Vector3(48, 0.5f, 2), HouseAmbience.Zone.East),
            ("bunker", new Vector3(48, -3.9f, 0), HouseAmbience.Zone.Bunker), ("tunnel", new Vector3(10, -3.9f, 5), HouseAmbience.Zone.Tunnel), ("upstairs", new Vector3(0, 7.1f, 0), HouseAmbience.Zone.Upstairs),
        };
        IEnumerator Wings(ScenarioRunner t)
        {
            foreach (var (at, zone) in new[] { (new Vector3(0, 1.7f, -7), HouseAmbience.Zone.State), (new Vector3(0, 1.7f, -14), HouseAmbience.Zone.Snow), (new Vector3(-32, 0.5f, 5), HouseAmbience.Zone.Snow), (new Vector3(-45, 0.5f, -9), HouseAmbience.Zone.West), (new Vector3(34, 0.5f, 10), HouseAmbience.Zone.East), (new Vector3(-55, -3.9f, -7), HouseAmbience.Zone.Bunker), (new Vector3(0, -3.9f, -3), HouseAmbience.Zone.Tunnel), (new Vector3(0, 7.1f, -14), HouseAmbience.Zone.Snow), (new Vector3(17, 7.1f, -6), HouseAmbience.Zone.Upstairs) })
                t.Expect(HouseAmbience.ZoneAt(at) == zone, $"{at} is {zone} ({HouseAmbience.ZoneAt(at)})");
            foreach (var (name, at, zone) in Places) { _cam.position = at; yield return Record("wing_" + name, 9f, _ => { }); t.Expect(_house.At == zone && _house.BedNow != null && Loud is > -52f and < -20f, $"{name}: {_house.BedNow}, {Loud:0.0} dB"); }
            _cam.position = new Vector3(0, -3.9f, -15); yield return Record("wing_walled_in", 7f, _ => { }); t.Expect(_house.BedNow == "amb/wh_1814_in", $"the walled-in room: {_house.BedNow}, {Loud:0.0} dB");
            GameEvents.RaiseMoment(WorldMoment.PowerOn, Vector3.zero); foreach (var n in new[] { 2, 4 }) { _cam.position = Places[n].at; yield return Record("wing_" + Places[n].name + "_power", 7f, _ => { }); t.Expect(_house.BedNow.EndsWith("_on"), $"{Places[n].name} wakes with the power: {_house.BedNow}, {Loud:0.0} dB"); }
            HouseMood.Now = HouseMood.Kind.Fire1814; foreach (var n in new[] { 1, 0 }) { _cam.position = Places[n].at; yield return Record("wing_1814_" + Places[n].name, 8f, _ => { }); t.Expect(_house.BedNow.Contains("1814"), $"the night of the fire, {Places[n].name}: {_house.BedNow}, {Loud:0.0} dB"); }
            HouseMood.Now = HouseMood.Kind.Morning; _cam.position = Places[1].at; yield return Record("wing_morning", 7f, _ => { }); t.Expect(_house.BedNow == "amb/wh_morning", $"morning: {_house.BedNow}, {Loud:0.0} dB"); HouseMood.Now = HouseMood.Kind.Gala; _a.PlayMusic(null, 0.1f); yield return Record("settle", 3f, _ => { });
        }

        IEnumerator Events(ScenarioRunner t)
        {
            _cam.position = Places[0].at; yield return Record("settle", 3f, _ => { });
            foreach (var id in new[] { "blackout", "siege", "whiteout", "dinnerbell" })
            {
                HouseEvent.Begin(id); yield return Record("event_" + id, 10f, _ => { }); var on = _house.EventLevel; if (id == "blackout") { HouseEvent.RaiseWave(2); yield return Record("event_wave", 3f, _ => { }); }
                HouseEvent.End(); yield return Record("event_" + id + "_over", 6f, _ => { }); t.Expect(on > 0.9f && _house.EventLevel == 0f, $"{id}: its loop goes through the house ({on:0.0}) and ends with it ({_house.EventLevel:0.0})");
            }
            yield return Record("breath_before", 4f, _ => { }); var before = Loud; HouseMood.Hold(4f); yield return Record("settle", 1.2f, _ => { }); yield return Record("breath_held", 2.5f, _ => { }); t.Expect(Loud < before - 15f, $"the house holds its breath ({before:0.0} dB, {Loud:0.0} dB)"); yield return Record("settle", 4f, _ => { });
        }

        /// <summary>Four minutes alone in the entrance hall. Scares come, never one twice in a row, never close together, and none while a boss is here. soft_*.wav: how loud each is where the player stands.</summary>
        IEnumerator Scares(ScenarioRunner t)
        {
            var heard = new List<(string id, float at)>(); void Note(string id) => heard.Add((id, Time.time)); _house.Frightened += Note; yield return Record("hall_alone", 240f, _ => { }); var twice = false; var close = false; for (var i = 1; i < heard.Count; i++) { twice |= heard[i].id == heard[i - 1].id; close |= heard[i].at - heard[i - 1].at < 12f; }
            t.Expect(heard.Count is >= 2 and <= 7 && !twice && !close, $"{heard.Count} scares in four minutes, none twice in a row, none close together: {string.Join(" ", heard.Select(h => h.id))}");
            heard.Clear(); HudState.Boss = new HudState.BossBar { Name = "THE BUTLER", Health = 1, MaxHealth = 1 }; yield return Record("settle", 100f, _ => { }); t.Expect(heard.Count == 0, "nothing else frightens while a boss is here"); HudState.Boss = default; _house.Frightened -= Note; yield return Record("settle", 2f, _ => { });
            foreach (var id in new[] { WhCues.ScareShadow, WhCues.ScareHands, WhCues.ScareDoor, WhCues.ScareKnock, WhCues.ScareBreath, WhCues.ScareScratch, WhCues.ScareRun, WhCues.ScareFall }) { yield return Record("soft_" + id.Substring(3), 3.5f, Once(() => _a.PlayAt(id, Off(7f, 160f)))); }
        }
        static Action<float> Once(Action go) { var done = false; return _ => { if (!done) { done = true; go(); } }; }

        IEnumerator Choking(ScenarioRunner t)
        {
            var s = AudioService.Instance; var bank = SoundBank.Instance;
            foreach (var (first, then) in new[] { (WhCues.WailerBreath, WhCues.WailerChoke), (WhCues.BursterFuse, WhCues.BursterBurst) })
            {
                var near = s.Play(bank.Find(first), Off(8, 0)); var far = s.Play(bank.Find(first), Off(20, 120)); yield return Record("cut", 0.4f, _ => { }); s.Play(bank.Find(then), Off(8, 2)); yield return Record("cut", 0.2f, _ => { });
                t.Expect(near.Cue != bank.Find(first) && far.Cue == bank.Find(first), $"{then} ends the {first} beside it and no other"); yield return Record("settle", 2f, _ => { });
            }
        }

        /// <summary>Fourteen of the dead between 2.5 and 13 metres, the way they sound in a round, and the hero shooting now and then.</summary>
        void Dead(float s, WeaponDef gun)
        {
            if (s >= _next) { _next = s + UnityEngine.Random.Range(0.09f, 0.26f); var k = UnityEngine.Random.value; _a.PlayAt(k < 0.5f ? Cues.ZmChase : k < 0.72f ? Cues.ZmAttack : k < 0.86f ? Cues.ZmIdle : Cues.ZmPain, Off(UnityEngine.Random.Range(2.5f, 13f), UnityEngine.Random.Range(-170f, 170f))); _a.PlayFootstep(SurfaceType.Wood, Off(UnityEngine.Random.Range(2.5f, 9f), UnityEngine.Random.Range(0f, 360f)), 1f, false); }
            if (gun && s >= _shot && s % 1.7f < 0.55f) { _shot = s + gun.ShotInterval; _a.PlayShot(gun, Vector3.zero, true); }
        }
        /// <summary>The same horde every time, or one run cannot be compared with the next.</summary>
        void From0() { _next = _shot = 0f; UnityEngine.Random.InitState(1814); }
        IEnumerator Horde()
        {
            _cam.position = Places[0].at; From0(); yield return Record("horde", 40f, s => Dead(s, null)); var gun = WeaponCatalog.Get("carbine"); From0(); yield return Record("horde_gun", 10f, s => Dead(s, gun)); yield return Record("settle", 3f, _ => { });
            foreach (var (cue, metres, seconds) in Warnings)
            {
                IAudioLoop loop = null; var done = false; void Go() { if (done) return; done = true; var c = SoundBank.Instance.Find(cue); if (c.loop) loop = _a.PlayLoop(cue, Off(metres, 25)); else if (c.far <= 0) _a.Play2D(cue); else _a.PlayAt(cue, Off(metres, 25)); }
                var id = cue.Replace('/', '_'); yield return Record("alone_" + id, seconds, _ => Go()); loop?.Stop(0.05f); yield return Record("settle", 2.2f, _ => { });
                done = false; From0(); yield return Record("in_" + id, seconds + 1.5f, s => { Dead(s, null); if (s > 1f) Go(); }); loop?.Stop(0.05f); yield return Record("settle", 2f, _ => { });
            }
        }

        IEnumerator Music(ScenarioRunner t)
        {
            var m = AudioService.Instance.Music; string Now() => m.Current ?? "nothing"; HudState.Zombies = true; HudState.Round = 3; _a.PlayMusic(Cues.MusicZombies, 0.5f); yield return Record("music_house_calm", 14f, _ => { }); t.Expect(Now() == WhCues.MusicHouse, "a round here has the music of the house: " + Now()); var calm = Loud;
            HudState.Round = 18; yield return Record("music_house_fight", 14f, _ => { }); t.Expect(Loud > calm + 2f, $"late rounds are denser ({calm:0.0} dB, {Loud:0.0} dB)");
            foreach (var (name, cue) in new[] { ("THE BUTLER", WhCues.MusicButler), ("THE GARDENER", WhCues.MusicGardener), ("THE GENERAL", WhCues.MusicGeneral) })
            {
                HudState.Boss = new HudState.BossBar { Name = name, Health = 1000, MaxHealth = 1000 }; yield return Record("music_" + cue.Substring(9) + "_full", 10f, _ => { }); t.Expect(Now() == cue, $"{name} brings {Now()}");
                _a.PlayMusic(null, 1f); HudState.Boss.Health = 150; yield return Record("music_" + cue.Substring(9) + "_low", 10f, _ => { }); t.Expect(Now() == cue, $"{name}: a round that ends does not stop his music ({Now()})"); _a.PlayMusic(Cues.MusicZombiesHigh, 1f);
                HudState.Boss = default; yield return Record("settle", 2f, _ => { }); t.Expect(Now() == WhCues.MusicHouse, "and after him the house again: " + Now());
            }
            HouseMood.Now = HouseMood.Kind.Fire1814; yield return Record("music_finale", 12f, _ => { }); t.Expect(Now() == WhCues.MusicFinale, "1814: " + Now()); HouseMood.Now = HouseMood.Kind.Morning; yield return Record("music_morning", 12f, _ => { }); t.Expect(Now() == WhCues.MusicMorning, "the morning after: " + Now()); yield return Record("music_morning_rest", 37f, _ => { }); t.Expect(Now() == WhCues.MusicHouse, "and the night goes on: " + Now());
            HouseMood.Now = HouseMood.Kind.Gala; HudState.Zombies = false; HudState.Round = 0; _a.PlayMusic(null, 0.5f); yield return Record("settle", 2f, _ => { });
        }

        // ---- a tape for a person ------------------------------------------------------------------
        IEnumerator ForAPerson(ScenarioRunner t)
        {
            var plan = new List<(float at, Action go)>(); var clock = 0f; IAudioLoop loop = null; var horde = false; var gun = WeaponCatalog.Get("carbine"); var place = 0;
            void At(string what, float seconds, params (float after, Action go)[] acts) { _list.Add($"{(int)clock / 60}:{(int)clock % 60:00}  {what}"); foreach (var (after, go) in acts) plan.Add((clock + after, go)); clock += seconds; }
            Action Play(string cue, float metres = 6f, float angle = 20f) => () => { if (SoundBank.Instance.Find(cue).far <= 0f) _a.Play2D(cue); else _a.PlayAt(cue, Off(metres, angle)); };
            Action Loop(string cue, float metres = 4f) => () => { loop?.Stop(0.2f); loop = _a.PlayLoop(cue, Off(metres, 15)); }; Action Faster(float pitch) => () => loop?.Set(1f, pitch); Action Stop = () => { loop?.Stop(0.3f); loop = null; }; Action Go(int n) => () => place = n;
            var w = new[] { "State rooms, an empty shell: wind without panes, cloth, water", "South Lawn: snow and wind", "West Wing before the power: humming telephone lines", "East Wing", "Bunker before the power", "Tunnel: drops and pipes", "Upstairs: boards, wind" };
            for (var i = 0; i < w.Length; i++) At(w[i], 9f, (0f, Go(i))); At("Bunker with the power on: the generator", 8f, (0f, () => { place = 4; GameEvents.RaiseMoment(WorldMoment.PowerOn, Vector3.zero); })); At("West Wing with the power on: air and tubes", 8f, (0f, Go(2)));
            At("The tune of the house, far off; it breaks off", 15f, (0f, Go(0)), (1f, Play("amb/wh_waltz", 24f))); At("The city: shots, a burst, a scream, an explosion", 26f, (1f, Play("amb/wh_city", 50f)), (6f, Play("amb/wh_city", 50f, 90f)), (11f, Play("amb/wh_city", 50f, 200f)), (16f, Play("amb/wh_city", 50f, 300f)), (21f, Play("amb/wh_city", 50f)));
            At("Things of the ruin, 4 s each: broken pane, curtain, leak, fire in a drum, swinging lamp; then sparks, plaster falls", 26f, (0.2f, Loop(WhCues.PaneWind, 2.5f)), (4.2f, Loop(WhCues.Curtain, 2.5f)), (8.2f, Loop(WhCues.Drip, 2.5f)), (12.2f, Loop(WhCues.BarrelFire, 2.5f)), (16.2f, Loop(WhCues.LampSwing, 2.5f)), (20f, Stop), (20.5f, Play(WhCues.Sparks, 5f)), (22.5f, Play(WhCues.PlasterFall, 5f)));
            At("Scares, 5 s apart: shadow, hands at a gap, door far off, knocking, breathing in the wall, scratching, feet above, something falls", 42f, (0.5f, Play(WhCues.ScareShadow)), (5f, Play(WhCues.ScareHands, 7f, 160f)), (10f, Play(WhCues.ScareDoor, 9f, 200f)), (15f, Play(WhCues.ScareKnock, 7f, 170f)), (20f, Play(WhCues.ScareBreath, 6f, 150f)), (25f, Play(WhCues.ScareScratch, 6f, 210f)), (30f, Play(WhCues.ScareRun, 7f, 180f)), (35f, Play(WhCues.ScareFall, 8f, 190f))); At("Music box in the nursery", 16f, (0f, Go(6)), (1f, Play("amb/wh_musicbox", 9f)));
            At("Right (twice), then wrong (twice)", 13f, (0f, Go(0)), (0.5f, Play(WhCues.Right)), (3.5f, Play(WhCues.Right)), (6.5f, Play(WhCues.Wrong)), (9.5f, Play(WhCues.Wrong))); At("The hands of a clock, three times; then it ticks; then it strikes", 13f, (0.5f, Play(WhCues.ClockTurn, 1.5f)), (1.5f, Play(WhCues.ClockTurn, 1.5f)), (2.5f, Play(WhCues.ClockTurn, 1.5f)), (4f, Loop(WhCues.ClockTick, 2f)), (8.5f, Stop), (9f, Play(WhCues.ClockStrike, 4f)));
            At("All four clocks strike together", 11f, (0.3f, Play(WhCues.ClocksTogether))); At("The portrait burns", 6f, (0.3f, Loop(WhCues.PortraitBurn, 3f)), (5.5f, Stop)); At("Lantern: full flame, then small, then a kill feeds it, then out", 15f, (0.3f, Loop(WhCues.LanternFlame, 1f)), (4.5f, Loop(WhCues.LanternLow, 1f)), (9f, Play(WhCues.LanternFeed, 2f)), (11.5f, Stop), (12f, Play(WhCues.LanternOut, 1.5f)));
            At("A hearth takes the flame; a whole step is done", 10f, (0.3f, Play(WhCues.HearthLight, 3f)), (4f, Play(WhCues.StepDone))); At("The telephone across the West Wing (25 m), then beside it", 14f, (0f, Go(2)), (0.5f, Loop(WhCues.PhoneRing, 25f)), (6.5f, Loop(WhCues.PhoneRing, 2f)), (13f, Stop));
            var bells = new[] { "church", "ship", "sleigh", "bicycle", "cow", "shop door", "school", "long case clock", "fire engine", "hotel desk", "boxing ring", "wind chimes" };
            for (var i = 0; i < 12; i++) At("Bell: " + bells[i], 3f, (0.2f, Play(WhCues.Bell(i), 2f))); At("Four bells on the telephone line: ship, cow, clock, chimes. Can you tell them?", 12f, (0f, Loop(WhCues.PhoneStatic, 0.5f)), (1f, Play(WhCues.BellOnTheLine(1), 0.5f)), (3.6f, Play(WhCues.BellOnTheLine(4), 0.5f)), (6.2f, Play(WhCues.BellOnTheLine(7), 0.5f)), (8.8f, Play(WhCues.BellOnTheLine(11), 0.5f)), (11.5f, Stop)); At("Plug in, plug out, the line opens", 9f, (0.3f, Play(WhCues.PlugIn, 1.5f)), (1.8f, Play(WhCues.PlugOut, 1.5f)), (3.5f, Play(WhCues.LineOpen)));
            At("Eagle: wakes, eats three times, wings, full", 17f, (0f, Go(0)), (0.3f, Play(WhCues.EagleWake, 5f)), (4f, Play(WhCues.EagleFeed, 5f)), (5.3f, Play(WhCues.EagleFeed, 5f)), (6.6f, Play(WhCues.EagleFeed, 5f)), (8.3f, Play(WhCues.EagleWings, 5f)), (11f, Play(WhCues.EagleFull, 5f))); At("Desk opens, a feather goes into its slot, the wall grinds open", 15f, (0.3f, Play(WhCues.DeskOpen, 2f)), (3.5f, Play(WhCues.DeskSlot, 2f)), (5.5f, Play(WhCues.WallGrind)));
            At("Lever, blast door", 12f, (0f, Go(5)), (0.3f, Play(WhCues.Lever, 3f)), (3.5f, Play(WhCues.BlastDoor, 8f))); At("Brazier: lit, burning, dying (the warning), out", 16f, (0.3f, Play(WhCues.BrazierLight, 4f)), (1.5f, Loop(WhCues.BrazierBurn, 4f)), (6f, Loop(WhCues.BrazierDying, 4f)), (11.5f, Stop), (11.7f, Play(WhCues.BrazierOut, 4f)));
            At("Eyes in a painting: move twice, one bursts; the sixth painting opens", 9f, (0f, Go(0)), (0.5f, Play(WhCues.EyeMove, 2.5f)), (2f, Play(WhCues.EyeMove, 2.5f)), (3.5f, Play(WhCues.EyeBurst, 5f)), (5.5f, Play(WhCues.PaintingOpens, 3f)));
            At("Good Boy: collar, bowl, he comes, barks, growls, bites, digs, whines, lies down", 27f, (0.3f, Play(WhCues.CollarTake, 2f)), (2.5f, Play(WhCues.BowlSet, 2f)), (4.5f, Play(WhCues.BoyComes, 8f)), (8f, Play(WhCues.BoyBark, 5f)), (10f, Play(WhCues.BoyGrowl, 4f)), (12.5f, Play(WhCues.BoyBite, 5f)), (14.5f, Play(WhCues.BoyDig, 4f)), (18f, Play(WhCues.BoyWhine, 3f)), (21f, Play(WhCues.BoySleep, 3f)));
            At("Music boxes: the first is wound, then box 1, 2, 3 alone", 29f, (0.3f, Play(WhCues.BoxWind, 1.5f)), (2.5f, Loop(WhCues.Box1, 2.5f)), (11f, Loop(WhCues.Box2, 2.5f)), (19.5f, Loop(WhCues.Box3, 2.5f)), (28f, Stop)); At("The Last Dance: all three, and the ball room answers", 64f, (0.3f, Play(WhCues.Waltz)));
            At("The Forge the second time; the effect is drawn; fire, lightning, frost, burst, a frozen one breaks", 16f, (0.3f, Play(WhCues.ForgeAgain, 3f)), (6f, Play(WhCues.ForgeDraw, 3f)), (9f, Play(WhCues.ShotFire, 7f)), (10f, Play(WhCues.ShotLightning, 7f)), (11f, Play(WhCues.ShotFrost, 7f)), (12f, Play(WhCues.ShotBurst, 7f)), (13.5f, Play(WhCues.FrostBreak, 6f)));
            foreach (var (id, what) in new[] { ("blackout", "BLACKOUT, and its next wave at 9 s"), ("siege", "SIEGE"), ("whiteout", "WHITEOUT"), ("dinnerbell", "THE DINNER BELL") }) At("Event: " + what + "; over after 14 s", 20f, (0.3f, () => HouseEvent.Begin(id)), (9f, () => { if (id == "blackout") HouseEvent.RaiseWave(2); }), (14f, HouseEvent.End));
            At("The house holds its breath, then hounds would come; then a boss nears (bell in the wall, glass, breath); then his sign: Butler, Gardener, General", 32f, (0.5f, () => { HouseMood.Hold(4f); _a.Play2D(WhCues.Dread); }), (7f, Play(WhCues.BossNears, 9f)), (16f, Play(WhCues.ButlerNear)), (21f, Play(WhCues.GardenerNear)), (26f, Play(WhCues.GeneralNear)));
            At("Detail: steps, radio, bullets in the vest, the vest breaks", 11f, (0f, Go(2)), (0.3f, Play(WhCues.DetailStep)), (0.9f, Play(WhCues.DetailStep)), (1.5f, Play(WhCues.DetailRadio, 8f)), (4.6f, Play(WhCues.DetailPlate)), (5f, Play(WhCues.DetailPlate)), (5.4f, Play(WhCues.DetailPlate)), (6.2f, Play(WhCues.DetailBreak)));
            At("Burster: hiss, faster, fuse, burst, gas", 14f, (0f, Go(4)), (0.3f, Loop(WhCues.BursterHiss, 5f)), (3f, Faster(1.35f)), (5f, Faster(1.8f)), (6.8f, Stop), (6.8f, Play(WhCues.BursterFuse, 4f)), (8f, Play(WhCues.BursterBurst, 4f)), (8.4f, Loop(WhCues.BursterGas, 4f)), (13f, Stop));
            At("Wailer: hums, breathes in, screams, lamps burst; then she is stopped in time", 19f, (0f, Go(6)), (0.3f, Play(WhCues.WailerHum, 14f)), (6f, Play(WhCues.WailerBreath, 14f)), (7.5f, Play(WhCues.WailerScream, 14f)), (7.9f, Play(WhCues.LampBurst, 6f)), (8.1f, Play(WhCues.LampBurst, 9f, 200f)), (12f, Play(WhCues.LampsBack, 6f)), (14.5f, Play(WhCues.WailerBreath, 14f)), (15.5f, Play(WhCues.WailerChoke, 14f)));
            At("THE BUTLER alone: comes, warns and hits twice, tray rings, tray flies, knocked away, bell, dies", 38f, (0f, Go(0)), (0.3f, Play(WhCues.ButlerComes, 9f)), (6.5f, Play(WhCues.ButlerWarn, 3f)), (7.2f, Play(WhCues.ButlerBlow, 3f)), (9f, Play(WhCues.ButlerWarn, 3f)), (9.7f, Play(WhCues.ButlerBlow, 3f)), (11.5f, Play(WhCues.TrayBlock, 7f)), (11.9f, Play(WhCues.TrayBlock, 7f)), (13.5f, Play(WhCues.TrayThrow, 9f)), (13.7f, Loop(WhCues.TrayFly, 6f)), (15.2f, Stop), (15.2f, Play(WhCues.TrayCatch, 9f)), (17f, Play(WhCues.TrayKnocked, 7f)), (18f, Play(WhCues.ButlerOpen, 7f)), (21f, Play(WhCues.ButlerBell, 9f)), (24.5f, Play(WhCues.ButlerPart, 8f)), (28.5f, Play(WhCues.ButlerDeath, 8f)));
            At("THE GARDENER alone: comes, sack, shears twice, roots twice, furrow, dies", 36f, (0f, Go(1)), (0.3f, Play(WhCues.GardenerComes, 9f)), (6f, Loop(WhCues.GardenerDrag, 6f)), (9f, Stop), (9.5f, Play(WhCues.GardenerWarn, 3f)), (10.2f, Play(WhCues.GardenerShears, 3f)), (12f, Play(WhCues.GardenerWarn, 3f)), (12.7f, Play(WhCues.GardenerShears, 3f)), (15f, Play(WhCues.RootsWarn, 2f)), (15.8f, Play(WhCues.Roots, 2f)), (17.5f, Play(WhCues.RootsWarn, 3f, 100f)), (18.3f, Play(WhCues.Roots, 3f, 100f)), (20.5f, Play(WhCues.GardenerGround, 7f)), (21.2f, Play(WhCues.GardenerFurrow, 6f)), (23.5f, Play(WhCues.GardenerPart, 8f)), (27.5f, Play(WhCues.GardenerDeath, 8f)));
            At("The night turns back to 1814", 14f, (0f, Go(0)), (0.3f, Play(WhCues.Era1814)), (3.7f, () => { HouseMood.Now = HouseMood.Kind.Fire1814; place = 1; }));
            At("THE GENERAL alone: comes, coat of fire, sabre twice, valve gurgles, water, open, takes fire again, brand, standard, burnt out, dies", 58f, (0.3f, Play(WhCues.GeneralComes, 10f)), (7f, Loop(WhCues.GeneralFire, 6f)), (10f, Play(WhCues.GeneralDeflect, 6f)), (10.5f, Play(WhCues.GeneralDeflect, 6f)), (12f, Play(WhCues.GeneralWarn, 3f)), (12.7f, Play(WhCues.GeneralSabre, 3f)), (14.5f, Play(WhCues.GeneralWarn, 3f)), (15.2f, Play(WhCues.GeneralSabre, 3f)), (17.5f, Loop(WhCues.FountainGurgle, 9f)), (21.5f, Stop), (21.5f, Play(WhCues.FountainBurst, 9f)), (22.3f, Play(WhCues.Douse, 7f)), (22.5f, Play(WhCues.GeneralDoused, 7f)), (27f, Play(WhCues.GeneralRelight, 7f)), (31f, Play(WhCues.GeneralBrand, 8f)), (31.9f, Play(WhCues.BrandLands, 4f)), (34f, Play(WhCues.StandardPlant, 9f)), (36f, Loop(WhCues.StandardBurn, 4f)), (39.5f, Stop), (39.5f, Play(WhCues.StandardPull, 3f)), (42f, Play(WhCues.GeneralBurnt, 7f)), (47f, Play(WhCues.GeneralDeath, 7f)));
            At("The sky clears", 14f, (0f, () => { HouseMood.Now = HouseMood.Kind.Morning; _a.PlayMusic(null, 0.1f); }), (0.2f, Play(WhCues.SkyClears)));
            At("THE TEST: a horde and your gun, and in it, 4 s apart: Wailer breathes in, Burster's fuse, Butler, shears, roots under you, sabre, a dying brazier, the valve. Is every one of them clear at once?", 38f, (0f, () => { HouseMood.Now = HouseMood.Kind.Gala; place = 0; horde = true; }), (4f, Play(WhCues.WailerBreath, 18f)), (8f, Play(WhCues.BursterFuse, 4f)), (12f, Play(WhCues.ButlerWarn, 3.5f)), (16f, Play(WhCues.GardenerWarn, 3.5f)), (20f, Play(WhCues.RootsWarn, 2f)), (24f, Play(WhCues.GeneralWarn, 3.5f)), (28f, Loop(WhCues.BrazierDying, 6f)), (31f, Stop), (32f, Loop(WhCues.FountainGurgle, 9f)), (35f, Stop), (36f, () => horde = false));
            void Boss(string name, float share) => HudState.Boss = name == null ? default : new HudState.BossBar { Name = name, MaxHealth = 100, Health = 100 * share };
            At("Music, early round, calm", 26f, (0f, () => { HudState.Zombies = true; HudState.Round = 2; _a.PlayMusic(Cues.MusicZombies, 1f); })); At("Music, late round", 26f, (0f, () => HudState.Round = 20)); At("Music, THE BUTLER, first full health, then almost beaten", 30f, (0f, () => Boss("THE BUTLER", 1f)), (14f, () => Boss("THE BUTLER", 0.1f))); At("Music, THE GARDENER, the same", 30f, (0f, () => Boss("THE GARDENER", 1f)), (14f, () => Boss("THE GARDENER", 0.1f))); At("Music, THE GENERAL, the same", 34f, (0f, () => Boss("THE GENERAL", 1f)), (16f, () => Boss("THE GENERAL", 0.1f)));
            At("Music, the finale before he comes", 26f, (0f, () => { Boss(null, 0); HouseMood.Now = HouseMood.Kind.Fire1814; })); At("Music, the morning after", 44f, (0f, () => { HouseMood.Now = HouseMood.Kind.Morning; place = 1; }));
            var k = 0; plan.Sort((a, b) => a.at.CompareTo(b.at)); From0(); _house.Restart(); yield return Record("house_mix", clock, s => { _cam.position = Places[place].at; while (k < plan.Count && s >= plan[k].at) plan[k++].go(); if (horde) Dead(s, gun); });
            loop?.Stop(0.1f); _a.PlayMusic(null, 0.1f); HudState.Zombies = false; HudState.Boss = default; HouseMood.Now = HouseMood.Kind.Gala; File.WriteAllLines(Path.Combine(t.OutDir, "house_mix.txt"), _list); t.Expect(k == plan.Count, $"the tape for a person: {clock / 60:0.0} minutes, {_list.Count} entries"); yield return Record("end", 1f, _ => { });
        }
    }
}
