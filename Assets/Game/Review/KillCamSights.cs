using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Is a replay what the killer saw? The player kills through every sight and the replay of the last kill has to show the same picture: a_ aimed in play, b_ that moment in the replay, d_ and e_ the same pair a tenth of a second into the burst.
    /// Then a bot kills the player with the same gun, parts and paint: c_ is the kill cam at the shot.
    ///   python3 -I Tools/app.py play KillCamSights .swarm/kc --seconds 900 [-- -hsGuns "ak+dot+tiger,longbow" -hsParts mine]
    /// </summary>
    public class KillCamSights : Scenario
    {
        const string All = "carbine+woodland,smg9+suppressor+desert,ak+dot+suppressor+extended+tiger,smg45+dot+digital,lmg+dot+brake+urban,carbine+holo+gold,ak+holo+extended+rust,smg9+3x+winter,lmg+3x+carbon,longbow+suppressor+tiger,warden+extended+woodland,reaper+brake+desert,ak,p9";
        public override MatchConfig Config => new() { mode = GameMode.TeamDeathmatch, scene = "MP_Drydock", friendlyBots = 0, enemyBots = 1, difficulty = BotDifficulty.Hardened, scoreLimit = 0, timeLimit = 0, seed = 7 };
        const int Wide = 1280, High = 828; const float Yaw = 4f; static readonly Vector3 Here = new(-0.6f, 0.05f, -11.9f), There = new(-1f, 0f, -2.8f);
        static WaitForSeconds W(float s) => new(s);
        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h; BotActor _foe; Replay _replay; KillInfo _last; bool _killed;

        static (WeaponDef gun, Loadout kit) Read(string s)
        {
            var w = s.Split('+'); var g = new GunSetup(); foreach (var x in w.Skip(1)) if (Gear.Part(x) is { } part) g[part.Slot] = x; else g.camo = x; return (Gear.Fit(WeaponCatalog.Get(w[0]), g), new Loadout { primary = w[0], primaryGear = g, lethal = LethalType.None, tactical = TacticalType.None });
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => MultiplayerMatch.Current, 10f, "a match"); yield return W(0.4f); Match.Current.RequestSpawn(new Loadout()); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 15f, "play");
            _p = (PlayerActor)Local.Player; _p.Source = _h = new ScriptedInput(); _replay = MultiplayerMatch.Current.GetComponent<Replay>(); _foe = BotWorld.Instance.Bots[0]; void Heard(KillInfo k) { _last = k; _killed = true; } GameEvents.ActorKilled += Heard;
            var parts = ScenarioRunner.Arg("-hsParts", "mine,theirs"); var n = 0;
            foreach (var s in ScenarioRunner.Arg("-hsGuns", All).Split(','))
            {
                var (gun, kit) = Read(s); var name = $"{n++:00}_{s.Replace('+', '-')}";
                if (parts.Contains("mine")) yield return Mine(name, gun); if (parts.Contains("theirs")) yield return Theirs(name, kit);
            }
            GameEvents.ActorKilled -= Heard;
        }

        IEnumerator Stand(Loadout his)
        {
            for (var end = Time.time + 12f; (!_p.IsAlive || !_foe.IsAlive || _replay.Playing) && Time.time < end;) yield return null; _h.Rest(); _p.Invulnerable = true; _p.ResetHealth(100f); _p.Teleport(Here, Yaw); _foe.Frozen = true; _foe.Spawn(There, Yaw + 180f, his, 0f); yield return null; Physics.SyncTransforms();
        }

        /// <summary>Saves the picture and returns it without the soldiers: how they hold their guns is not what is compared.</summary>
        Color32[] Picture(string name)
        {
            var x = Capture.Take(Local.View, Wide, High, true); File.WriteAllBytes(Path.Combine(_t.OutDir, name + ".png"), x.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(x); var men = UnityEngine.Object.FindObjectsByType<SoldierVisual>(FindObjectsInactive.Exclude).SelectMany(s => s.GetComponentsInChildren<Renderer>()).Where(r => !r.forceRenderingOff).ToArray();
            foreach (var r in men) r.forceRenderingOff = true; x = Capture.Take(Local.View, Wide, High, true); foreach (var r in men) r.forceRenderingOff = false; var px = x.GetPixels32(); UnityEngine.Object.DestroyImmediate(x); return px;
        }
        /// <summary>How much of the picture is different, 0 to 1. Compared is what counts: the middle, a dot sight and what is seen in it; for a sniper the edge of the scope.</summary>
        static float Different(Color32[] a, Color32[] b, bool scope)
        {
            int all = 0, off = 0, r = (int)((scope ? 0.49f : 0.13f) * High), hole = scope ? (int)(0.4f * High) : 0; for (var y = -r; y <= r; y++) for (var x = -r; x <= r; x++) { if (x * x + y * y > r * r || x * x + y * y < hole * hole) continue; var i = (High / 2 + y) * Wide + Wide / 2 + x; all++; if (Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b)) > 40) off++; }
            return (float)off / all;
        }

        /// <summary>The player kills the bot; the replay of the last kill is played right after it.</summary>
        IEnumerator Mine(string name, WeaponDef gun)
        {
            yield return Stand(new Loadout()); _p.GiveWeapon(gun); yield return W(1.2f); _h.Ads = true; Aim(); yield return W(0.6f); _h.Zoom = gun.id == "reaper"; /* its second magnification */ yield return null; _h.Zoom = false; yield return W(0.5f); Aim(); yield return null; Aim();
            var at = new List<float>(); var seen = new List<Color32[]>(); void Snap(string tag) => _t.AtFrameEnd(() => { at.Add(Time.time); seen.Add(Picture(tag + name)); });
            Snap("a_"); yield return null; _killed = false; _h.Fire = true; var from = Time.time; var burst = false; for (; Time.time < from + 2f && !(_killed && burst);) { yield return null; if (!burst && Time.time >= from + 0.1f) { burst = true; Snap("d_"); } if (gun.fireMode is not FireMode.Auto) _h.Fire = !_h.Fire; } _h.Fire = false; if (!_killed) { _t.Fail(name + ": the player did not kill"); yield break; }
            yield return W(0.3f); _h.Ads = false; _replay.FinalKill(); if (!_replay.Playing) { _t.Fail(name + ": no replay"); yield break; } var clock = _last.Time - 2f; var differ = new float[2];
            for (var i = 0; i < 2; i++) { while (_replay.Playing && clock < at[i] - 0.002f) { yield return null; clock += Time.deltaTime; } var k = i; _t.AtFrameEnd(() => differ[k] = Different(seen[k], Picture((k == 0 ? "b_" : "e_") + name), gun.scopeOverlay)); yield return null; clock += Time.deltaTime; }
            _t.Expect(differ[0] < 0.1f, $"{name}: the replay shows what the player saw ({differ[0] * 100f:0} % is different before the shot, {differ[1] * 100f:0} % while firing)"); _replay.Stop();
            void Aim() { var to = _foe.BodyCenter + Vector3.up * 0.2f - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg); }
        }

        static bool Lies => GameObject.Find("PlayerBody") is { } b && b.GetComponentsInChildren<Renderer>().Any(r => r.enabled);
        /// <summary>The bot kills the player for real; the kill cam comes by itself.</summary>
        IEnumerator Theirs(string name, Loadout kit)
        {
            yield return Stand(kit); yield return W(0.8f); _killed = false; _p.Invulnerable = false; _foe.Frozen = false; for (var end = Time.time + 30f; !(_killed && _last.Victim == _p) && Time.time < end;) yield return null; if (_p.IsAlive) { _t.Fail(name + ": the bot did not kill"); yield break; }
            var k = _last; _foe.Frozen = true; for (var end = Time.time + 2f; !_replay.Playing && Time.time < end;) yield return null; if (!_replay.Playing) { _t.Fail(name + ": no kill cam"); yield break; }
            var clock = k.Time - 1.7f; while (_replay.Playing && clock < k.Time - 0.02f) { yield return null; clock += Time.deltaTime; } _t.Expect(!Lies, $"{name}: killed by {k.Killer.DisplayName} from {k.Final.Distance:0} m, {k.Final.Flags}, and the player's body does not lie there yet"); _t.AtFrameEnd(() => Picture("c_" + name)); yield return null; while (_replay.Playing) yield return null; if (!_p.IsAlive && !Lies) _t.Fail(name + ": the body is gone after the kill cam");
        }
    }
}
