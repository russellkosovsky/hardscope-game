using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Is anybody shot by a bot sniper out of nowhere? The real player stands on a lane of Drydock, looking toward the perch or away from it, and a bot of each level shoots from there. Whoever is hit must have had the
    /// glint of the scope (or, nearer than 15 m, the bot itself) on the screen for a moment, or a bullet past them first. Also takes pictures of the glint. -hsBots Regular tries only that level, about three minutes of game.
    /// </summary>
    public class SniperFair : Scenario
    {
        public override string Scene => "MP_Drydock"; const int Rounds = 24;
        PlayerActor _p; BotActor _b; float _glint, _shotAt, _hitAt; int _shots; bool _warnedByShot;

        public override IEnumerator Run(ScenarioRunner t)
        {
            Random.InitState(5); var w = BotWorld.Instance; var pairs = new List<(Spot perch, Vector3 at)>(); foreach (var p in w.Perches) foreach (var v in p.Views) if (Vector3.Distance(p.Position, v) is > 18f and < 75f) pairs.Add((p, v));
            t.Log($"{w.Perches.Count} perches and {w.Overlooks.Count - w.Perches.Count} overlooking covers; from a perch on average {(w.Perches.Count == 0 ? 0 : pairs.Count / (float)w.Perches.Count):0.0} walked places in view between 18 and 75 m"); t.Expect(pairs.Count > 20, "perches overlook where people walk"); if (pairs.Count == 0) yield break;
            _p = Object.Instantiate(Resources.Load<GameObject>("Player")).GetComponent<PlayerActor>(); _p.Team = Team.Alpha; yield return null; GameEvents.ShotFired += OnShot; GameEvents.ActorDamaged += OnHit;
            var only = ScenarioRunner.Arg("-hsBots", "");
            foreach (BotDifficulty level in System.Enum.GetValues(typeof(BotDifficulty)))
            {
                if (!level.ToString().Contains(only)) continue;
                _b = BotActor.Create(level.ToString(), Team.Bravo, BotTuning.Instance.For(level), BotPersona.Make(level.ToString(), BotStyle.Sniper, 2), null); int hits = 0, unfair = 0, past = 0; var toHit = new List<float>(); var fastest = 99f;
                for (var r = 0; r < Rounds; r++)
                {
                    var (perch, at) = pairs[Random.Range(0, pairs.Count)]; var line = perch.Position - at; var yaw = Mathf.Atan2(line.x, line.z) * Mathf.Rad2Deg; var away = r % 2 == 1; _b.Despawn();
                    _p.Spawn(at, yaw + (away ? Random.Range(100f, 260f) : Random.Range(-25f, 25f)), new Loadout { primary = "longbow", secondary = "p9", lethal = LethalType.None, tactical = TacticalType.None }); _p.SetFrozen(true); _p.Invulnerable = false; yield return null;
                    _b.Spawn(perch.Position, yaw + 180f + Random.Range(-50f, 50f), new Loadout { primary = "longbow", secondary = "p9", lethal = LethalType.None, tactical = TacticalType.None }, 0f); _glint = 0f; _shotAt = _hitAt = -1f; _shots = 0; _warnedByShot = false; var clear = -1f; var start = Time.time; var pictured = false;
                    while (_hitAt < 0f && _p.IsAlive && Time.time - start < 14f)
                    {
                        var open = BotSenses.Clear(_b.EyePosition, _p.EyePosition) || BotSenses.Clear(_b.EyePosition, _p.BodyCenter); if (clear < 0f && open) clear = Time.time;
                        if (open && Local.View && (ScopeGlint.At(_b, _p.EyePosition) > 0.3f || Vector3.Distance(_b.EyePosition, _p.EyePosition) < 15f)) { var v = Local.View.WorldToViewportPoint(_b.EyePosition); if (v.z > 0f && v.x is > 0f and < 1f && v.y is > 0f and < 1f) _glint += Time.deltaTime; }
                        if (_glint > 0.25f && !pictured && level == BotDifficulty.Regular) { pictured = true; t.Shot($"glint_{Vector3.Distance(_b.EyePosition, _p.EyePosition):00}m_{r:00}", null, 1728, 1117); }
                        yield return null;
                    }
                    if (_hitAt < 0f) { if (_shots > 0) past++; continue; }
                    hits++; toHit.Add(_hitAt - clear); fastest = Mathf.Min(fastest, _hitAt - clear); if (_glint < 0.25f && !_warnedByShot) { unfair++; t.Log($"  out of nowhere: {level}, {(away ? "looking away" : "looking toward")}, {Vector3.Distance(_b.EyePosition, _p.EyePosition):0} m, {_hitAt - clear:0.00} s after it could see, glint {_glint:0.00} s, {_shots} shots"); }
                }
                toHit.Sort(); t.Log($"SNIPER {level}: hit {hits} of {Rounds} ({past} only shot past), median {(hits > 0 ? toHit[hits / 2] : 0):0.0} s after it could see, fastest {fastest:0.00} s, out of nowhere {unfair}"); t.Expect(hits >= 4, "it does hit"); t.Expect(unfair == 0, "every hit had a glint or a tracer before it"); Object.Destroy(_b.gameObject); yield return null;
            }
            GameEvents.ShotFired -= OnShot; GameEvents.ActorDamaged -= OnHit;
        }
        void OnShot(ShotEvent e) { if (e.Shooter != _b) return; _shots++; _shotAt = Time.time; }
        void OnHit(DamageEvent e) { if (e.Info.Type == DamageType.Bullet && e.Info.Weapon && e.Info.Weapon.IsSniper && e.Victim == _p && e.Info.Attacker == _b && _hitAt < 0f) { _hitAt = Time.time; _warnedByShot = _shotAt >= 0f && Time.time - _shotAt > 0.4f; } } // damage comes before the event of its own shot
    }
}
