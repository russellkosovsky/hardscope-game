using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Proves the sound engine without ears: every cue resolves and plays, plays allocate nothing, and the real mix is recorded to WAV files (never to the speakers) for Tools/audio/check.py.
    ///   python3 -I Tools/u.py play SoundCheck .swarm/sound --seconds 90
    /// </summary>
    public class SoundCheck : TapeScenario
    {
        public override string Scene => "Dev_Range";
        public static readonly string[] Weapons = { "carbine", "ak", "smg45", "smg9", "longbow", "warden", "reaper", "spx", "sawnoff", "lmg", "p9", "r357", "gl6", "inferno", "arc", "knife" };
        static readonly string[] Moments = { "fire", "reload", "reload_empty", "magout", "magin", "bolt", "shell", "draw", "holster", "dry" };
        Transform _cam;

        public override IEnumerator Run(ScenarioRunner t)
        {
            Runner = t; var bank = SoundBank.Instance; t.Expect(bank && Services.Audio is AudioService, "audio service installed"); if (!bank) yield break;
            _cam = new GameObject("Ears").AddComponent<Camera>().transform; _cam.position = new Vector3(0, 1.7f, 10); Local.View = _cam.GetComponent<Camera>();
            var missing = typeof(Cues).GetFields().Concat(typeof(WhCues).GetFields()).Where(f => f.IsLiteral && f.FieldType == typeof(string) && f.Name != nameof(WhCues.Ambience)).Select(f => (string)f.GetRawConstantValue()).Where(id => id != Cues.MusicZombiesHigh && !bank.Has(id)).ToList(); t.Expect(missing.Count == 0, "every cue in Core has a sound: missing " + string.Join(" ", missing));
            var guns = Weapons.Where(w => w != "knife" && !bank.Has($"weapon/{w}/fire")).ToList(); t.Expect(guns.Count == 0, "every gun has its own shot: missing " + string.Join(" ", guns));
            var unresolved = Weapons.Where(w => w != "knife").SelectMany(w => Moments.Select(m => $"weapon/{w}/{m}")).Where(id => bank.Find(id) == null).ToList(); t.Expect(unresolved.Count == 0, "every weapon moment resolves: missing " + string.Join(" ", unresolved));
            var asked = new HashSet<string>(); var catalog = WeaponCatalog.Instance;
            if (catalog) foreach (var w in catalog.weapons.Concat(catalog.grenades)) if (w && w.viewmodelPrefab && w.viewmodelPrefab.TryGetComponent<ViewmodelRig>(out var rig)) foreach (var clip in rig.clips) if (clip.moments != null) foreach (var m in clip.moments) { asked.Add($"weapon/{w.audioId}/{m.name}"); if (m.name == "pin") foreach (var held in catalog.weapons) asked.Add($"weapon/{held.audioId}/pin"); }
            var silent = asked.Where(id => bank.Find(id) == null).ToList(); t.Expect(catalog && silent.Count == 0, $"all {asked.Count} clip moments in the weapon catalog have a sound: missing " + string.Join(" ", silent));
            var surfaces = ((SurfaceType[])Enum.GetValues(typeof(SurfaceType))).Select(s => s.ToString().ToLowerInvariant()).Where(s => !bank.Has("impact/" + s) || !bank.Has($"foot/{s}/run") || !bank.Has($"foot/{s}/walk")).ToList(); t.Expect(surfaces.Count == 0, "every surface has impacts and steps: missing " + string.Join(" ", surfaces));

            t.Expect(AudioService.Tape(true), "recording instead of playing out loud"); yield return null; var a = Services.Audio; var none = Vector3.zero;
            var defs = Weapons.Select(Weapon).ToDictionary(w => w.id); yield return Record("quiet", 1f, _ => { });
            foreach (var w in Weapons.Where(w => w is not ("knife" or "inferno"))) { var d = defs[w]; var next = 0f; yield return Record("fp_" + w, 2.6f, s => { if (s >= next && s < 1.2f) { a.PlayShot(d, none, true); next = s + Mathf.Max(d.ShotInterval, 0.02f); } }); }
            foreach (var m in new[] { 6f, 25f, 45f, 90f }) { var n = 0; yield return Record($"tp_carbine_{m:0}m", 2.2f, s => { if (n < 3 && s >= n * 0.3f) { n++; a.PlayShot(defs["carbine"], _cam.position + new Vector3(0.7f, 0, 0.7f) * m, false); } }); n = 0; yield return Record($"tp_longbow_{m:0}m", 2.8f, s => { if (n++ == 0) a.PlayShot(defs["longbow"], _cam.position + new Vector3(-0.7f, 0, 0.7f) * m, false); }); }

            // Twelve people emptying magazines around the player, who is firing too.
            var names = new[] { "carbine", "ak", "smg9", "lmg", "smg45", "carbine", "ak", "longbow", "spx", "p9", "reaper", "lmg" }; var due = new float[13]; var worst = 0; AudioService.Instance.Limiter.WorstReduction.ToString();
            yield return Record("twelve_guns", 6f, s =>
            {
                for (var i = 0; i < 12; i++) if (s >= due[i] && s % 1.6f < 1.1f) { var d = defs[names[i]]; due[i] = s + d.ShotInterval; var q = i * 30f * Mathf.Deg2Rad; a.PlayShot(d, _cam.position + new Vector3(Mathf.Sin(q), 0, Mathf.Cos(q)) * (5f + i * 3f), false); }
                if (s >= due[12]) { due[12] = s + defs["carbine"].ShotInterval; a.PlayShot(defs["carbine"], none, true); if (UnityEngine.Random.value < 0.3f) a.Play2D(Cues.HitMarker); }
                worst = Mathf.Max(worst, AudioService.Instance.ActiveVoices);
            });
            // The worst single instant, which varies by a decibel or so between runs. It was 9 to 10 when every gun played at full level.
            var pulled = AudioService.Instance.Limiter.WorstReduction; t.Expect(pulled < 8f, $"twelve guns leave the player's own gun its weight (limiter pulled {pulled:0.0} dB, {worst} voices)"); t.Expect(worst <= 60, "voice pool holds");
            { var n = 0; yield return Record("feedback", 4f, s => { if (n < 6 && s >= n * 0.6f) { a.PlayShot(defs["carbine"], none, true); a.Play2D(n < 3 ? Cues.HitMarker : n == 3 ? Cues.HitMarkerHead : Cues.HitMarkerKill); if (n == 5) a.Play2D(Cues.Medal); n++; } }); }
            { var n = 0; yield return Record("footsteps", 4f, s => { if (n < 12 && s >= n * 0.32f) { a.PlayFootstep((SurfaceType)(n / 3 % 4), none, n % 2 == 0 ? 1f : 0.4f, true); n++; } }); }
            a.SetMuffle(1f); { var n = 0; yield return Record("muffled", 2f, s => { if (n < 4 && s >= 0.4f + n * 0.3f) { n++; a.PlayShot(defs["carbine"], none, true); } }); } a.SetMuffle(0f); yield return Record("settle", 1f, _ => { });

            // A storm: rain outside and under the roof of the range's room, a close strike and a distant one.
            var amb = AudioService.Instance.GetComponent<Ambience>(); amb.Switch(Cues.AmbBlackridge); yield return Record("settle_storm", 2.5f, _ => { }); yield return Record("storm_outside", 4f, _ => { }); var outside = Loud;
            { var hit = false; yield return Record("thunder_close", 5f, s => { if (!hit) { hit = true; Weather.RaiseThunder(0.7f); } }); } var close = Loud; { var hit = false; yield return Record("thunder_far", 7f, s => { if (!hit) { hit = true; Weather.RaiseThunder(3f); } }); }
            _cam.position = new Vector3(-18, 1.7f, 8); yield return Record("settle_roof", 3f, _ => { }); t.Expect(AudioService.Instance.Room.Indoor > 0.9f, "a roof counts as indoors"); yield return Record("storm_inside", 4f, _ => { }); t.Expect(Loud < outside - 2f, $"rain is quieter under a roof ({outside:0.0} dB outside, {Loud:0.0} inside)"); t.Expect(close > outside + 6f, $"a close strike stands out of the rain ({close:0.0} dB)");
            // Under that roof a far siren is dulled. In the open it bends around the room's walls, while a voice behind them does not.
            var behind = new Vector3(-27f, 2f, 8f); var siren = bank.Find(Cues.AmbHighline + "_far"); var voice = bank.Find("voice/soldier_hurt");
            float Dull(SoundCue c) { var v = AudioService.Instance.Play(c, behind); var o = v?.Occlusion ?? -1f; v?.FadeOut(0.02f); return o; }
            t.Expect(Dull(siren) > 0.9f, "a roof dulls far-off sounds"); amb.Switch(Cues.AmbHighline); yield return Record("highline_slab", 14f, _ => { });
            _cam.position = new Vector3(0, 1.7f, 10); amb.Switch(Cues.AmbHighline); yield return Record("settle_open", 1.5f, _ => { }); var open = Dull(siren); var wall = Dull(voice); t.Expect(open == 0f && wall == 1f, $"walls dull a voice ({wall}) but not a far-off siren ({open})");
            yield return Record("highline_deck", 24f, _ => { }); amb.Switch(null);

            // Everything once, watching for silence.
            var dead = new List<string>();
            foreach (var c in bank.cues)
            {
                if (c.bus == AudioBus.Music || c.id.StartsWith("amb/") && c.far <= 0f) continue; if (c.clips.Length == 0 || c.clips.Any(x => !x)) { dead.Add(c.id + "(no clip)"); continue; }
                var v = AudioService.Instance.Play(c, _cam.position + _cam.forward * Mathf.Max(2f, c.near)); if (v == null || !v.Src.isPlaying) dead.Add(c.id); v?.FadeOut(0.02f); if (UnityEngine.Random.value < 0.5f) yield return Pump();
            }
            t.Expect(dead.Count == 0, $"all {bank.cues.Length} cues start: failed " + string.Join(" ", dead));

            // Steady play must not feed the garbage collector.
            for (var i = 0; i < 30; i++) { Burst(a, defs, i); yield return Pump(); }
            var before = GC.GetAllocatedBytesForCurrentThread(); for (var i = 0; i < 200; i++) Burst(a, defs, i); var bytes = GC.GetAllocatedBytesForCurrentThread() - before; t.Expect(bytes == 0, $"playing allocates nothing ({bytes} bytes for 1000 plays)");
            var clock = System.Diagnostics.Stopwatch.StartNew(); for (var i = 0; i < 200; i++) Burst(a, defs, i); t.Log($"a play costs {clock.Elapsed.TotalMilliseconds:0.000} us on average");
            foreach (var id in new[] { Cues.MenuMusic, Cues.MusicZombies, Cues.Victory, Cues.Defeat }) { if (!bank.Has(id)) continue; a.PlayMusic(id, 0.5f); if (id == Cues.MusicZombies) AudioService.Instance.Music.Intensity = 1f; yield return Record(id.Replace('/', '_'), id == Cues.MusicZombies ? 16f : 9f, _ => { }); }
            a.PlayMusic(null, 0.2f); yield return Record("end", 0.5f, _ => { }); AudioService.Tape(false);
        }

        static void Burst(IAudioService a, Dictionary<string, WeaponDef> defs, int i)
        {
            a.PlayShot(defs["ak"], new Vector3(i % 40, 1, 20), false); a.PlayShot(defs["carbine"], Vector3.zero, true); a.PlayFootstep(SurfaceType.Metal, new Vector3(3, 0, i % 9), 1f, false); a.PlayImpact(SurfaceType.Wood, new Vector3(i % 7, 1, 5)); a.Play2D(Cues.HitMarker);
        }

        static WeaponDef Weapon(string id)
        {
            var real = WeaponCatalog.Get(id); if (real) return real; var w = ScriptableObject.CreateInstance<WeaponDef>(); w.id = w.audioId = id;
            w.weaponClass = id switch { "longbow" or "warden" or "reaper" => WeaponClass.Sniper, "spx" or "sawnoff" => WeaponClass.Shotgun, "smg9" or "smg45" => WeaponClass.Smg, "p9" or "r357" => WeaponClass.Pistol, "lmg" => WeaponClass.Lmg, "gl6" => WeaponClass.Launcher, "arc" or "inferno" => WeaponClass.Special, "knife" => WeaponClass.Melee, _ => WeaponClass.AssaultRifle };
            w.rpm = id switch { "carbine" => 780, "ak" => 640, "smg45" => 720, "smg9" => 950, "lmg" => 650, "longbow" or "warden" => 60, "reaper" => 150, "spx" or "sawnoff" => 80, "r357" => 170, "p9" => 400, _ => 120 }; return w;
        }
    }
}
