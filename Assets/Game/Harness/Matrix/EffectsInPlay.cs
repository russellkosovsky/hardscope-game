using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Every big effect staged on a real map in front of the real player, photographed at fixed moments after it starts. Names: group_what_milliseconds.png.
    /// -hsMap o, d or z (Outpost, Drydock, Blackridge), -hsTier 0 to 3, -hsOnly hits,blood,frag,smoke,flash,hurt,arc,fire,gore,nuke picks groups. The nuke ends the match, so it comes last.
    /// -hsOnly cost takes no pictures: it says what the particles cost the GPU at the size of a 16-inch MacBook Pro when they fill the screen.
    /// </summary>
    public class EffectsInPlay : Scenario
    {
        static string Map => ScenarioRunner.Arg("-hsMap", "o"); static bool Night => Map == "z";
        public override MatchConfig Config
        {
            get
            {
                if (Night) { ZombiesMode.HeroFactory = null; return new MatchConfig { mode = GameMode.Zombies, scene = "ZM_Blackridge" }; }
                return new MatchConfig { mode = GameMode.TeamDeathmatch, scene = Map == "d" ? "MP_Drydock" : "MP_Outpost", friendlyBots = 1, enemyBots = 3, difficulty = BotDifficulty.Regular, scoreLimit = 400, timeLimit = 900 };
            }
        }

        class Hands : ICommandSource { public bool Fire; public void Read(ref PlayerCommand c, float dt) => c.Fire.Set(Fire, Fire && !c.Fire.Held); }
        ScenarioRunner _t; PlayerActor _me; readonly Hands _hands = new(); Vector3 _spot, _ahead; Vector3? _shooter;
        static WaitForSeconds W(float s) => new(s);
        static bool Do(string g) { var only = ScenarioRunner.Arg("-hsOnly"); return only == null || only.Split(',').Contains(g); }
        static bool Ray(Vector3 from, Vector3 dir, out RaycastHit h, float far) => Physics.Raycast(from, dir, out h, far, 1 << Layers.Default, QueryTriggerInteraction.Ignore);
        IEnumerator Shots(string name, params float[] at) { var t0 = Time.time; foreach (var a in at) { while (Time.time - t0 < a - 0.001f) yield return null; _t.Shot($"{name}_{a * 1000:00000}"); } }

        void Aim(Vector3 at) { var d = Quaternion.LookRotation(at - _me.EyePosition).eulerAngles; _me.View.SetAim(d.y, -Mathf.DeltaAngle(0, d.x)); }
        IEnumerator Stand(Vector3 p, Vector3 at) { _me.Teleport(p, Quaternion.LookRotation(at - p).eulerAngles.y); yield return null; Aim(at); yield return W(0.6f); Aim(at); yield return null; }
        /// <summary>A point on the ground, so far ahead of the spot and so far to its right.</summary>
        Vector3 G(float ahead, float right = 0) { var p = _spot + _ahead * ahead + Vector3.Cross(Vector3.up, _ahead) * right; return Ray(p + Vector3.up * 1.5f, Vector3.down, out var h, 4f) ? h.point : p; }
        void Bullet(Vector3 at, float damage)
        {
            var from = _shooter ?? _me.EyePosition; var gun = WeaponCatalog.Get("carbine");
            Ballistics.Fire(new Shot { Shooter = _me, Weapon = gun, Origin = from, Direction = (at - from).normalized, VisualOrigin = from + Vector3.down * 0.1f, DamageMul = damage / gun.DamageAt(4f), ShotId = Ballistics.NextShotId() });
        }

        static IEnumerable<Vector3> Spots() => Night ? ZombiesMode.Current.SpawnPoints.Where(p => p.At).Select(p => p.At.position).Concat(Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude).Select(p => p.transform.position + p.transform.forward * 3f))
            : BotWorld.Instance.Lanes.Concat(BotWorld.Instance.Covers).Select(l => l.Position);
        /// <summary>Somewhere to stand with the most free, level ground ahead.</summary>
        bool Open(float ahead)
        {
            var best = 0f;
            foreach (var p in Spots()) for (var a = 0; a < 360; a += 30)
            {
                var d = Quaternion.Euler(0, a, 0) * Vector3.forward; var eye = p + Vector3.up * 1.6f; if (!Ray(eye, Vector3.down, out var floor, 3f)) continue; var free = 40f; var level = true;
                for (var s = -1; s <= 1; s++) { var w = Quaternion.Euler(0, s * 14, 0) * d; free = Mathf.Min(free, Ray(eye, w, out var h, 40f) ? h.distance : 40f); for (var r = 3f; r <= ahead && level; r += 3f) level = Ray(eye + w * r, Vector3.down, out h, 3f) && Mathf.Abs(h.point.y - floor.point.y) < 0.35f; }
                if (!level || free < ahead + 1f || free <= best) continue; best = free; _spot = floor.point; _ahead = d;
            }
            _t.Log($"open spot {_spot} towards {_ahead}, {best:0} m free"); return best > 0;
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; GameSettings.Data.bloodAndGore = true;
            if (Night) yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 15, "mode running");
            else { yield return W(0.3f); Match.Current.RequestSpawn(new Loadout { primary = "carbine", secondary = "p9" }); yield return t.Until(() => MultiplayerMatch.Current && MultiplayerMatch.Current.Phase == MatchPhase.Playing, 15, "play begins"); }
            _me = Local.Actor as PlayerActor; if (!_me) { t.Fail("no player"); yield break; }
            _me.Source = _hands; _me.Invulnerable = true; if (Night) ZombiesMode.Current.Undead.ClearAll(); else foreach (var b in BotWorld.Instance.Bots) b.Frozen = true;
            yield return W(1.5f); if (!Open(12f) && !Open(8f)) { t.Fail("no open spot"); yield break; }
            var eyes = Vector3.up * 1.2f;

            if (ScenarioRunner.Arg("-hsOnly") == "cost")
            {
                yield return Stand(_spot, G(5f) + eyes); Ballistics.Explode(G(5f) + Vector3.up * 0.1f, 6f, 0f, null, null); yield return W(0.3f); yield return Cost("frag at 5 m, 0.3 s"); yield return W(5f);
                if (!Night)
                {
                    var foe = BotWorld.Instance.Bots.First(b => b.IsHostileTo(_me)); foe.Spawn(G(2.5f), Quaternion.LookRotation(-_ahead).eulerAngles.y, new Loadout { primary = "ak" }, 0f); foe.Frozen = true; foe.ResetHealth(1000);
                    yield return Stand(_spot, G(2.5f) + eyes); Random.InitState(1); yield return Three(foe); yield return Cost("three hits in a body at 2.5 m"); foe.Motor.Place(Vector3.down * 60f); yield return W(1f);
                }
                yield return Stand(_spot, G(1.5f)); Random.InitState(1); for (var i = 0; i < 6; i++) { Bullet(G(1.5f, i * 0.05f), 4f); yield return W(0.085f); } yield return Cost("six hits in the ground at 1.5 m"); yield return W(3f);
                Services.Vfx.Play("grenade/smoke", G(10f), Quaternion.identity); yield return W(3f); yield return Stand(G(9f), G(20f) + eyes); yield return Cost("inside smoke"); yield return W(9f);
                yield return Stand(_spot, G(20f) + eyes); Services.Vfx.Play("explosion/nuke_wave", _me.EyePosition, Quaternion.LookRotation(-_ahead)); yield return W(0.7f); yield return Cost("shock wave of the nuke, 0.7 s"); yield break;
            }
            if (Do("hits")) yield return Hits();
            if (Do("blood") && !Night)
            {
                var foe = BotWorld.Instance.Bots.First(b => b.IsHostileTo(_me)); foe.Spawn(G(4f), Quaternion.LookRotation(-_ahead).eulerAngles.y, new Loadout { primary = "ak" }, 0f); foe.Frozen = true; foe.ResetHealth(1000);
                yield return Stand(_spot, G(4f) + eyes); yield return Three(foe); yield return Shots("blood_front", 0f, 0.1f, 0.3f, 1f);
                _shooter = _spot + Vector3.up * 1.6f; yield return Stand(G(4.6f, 2.6f), G(4.6f) + eyes); yield return Three(foe); yield return Shots("blood_side", 0f, 0.1f, 0.3f);
                foe.ResetHealth(30); Bullet(foe.EyePosition, 200f); yield return Shots("blood_head", 0.034f, 0.12f, 0.3f, 1.2f); _shooter = null;
            }
            if (Do("frag")) foreach (var d in new[] { 5f, 11f }) { yield return Stand(_spot, G(d) + Vector3.up * 0.9f); Ballistics.Explode(G(d) + Vector3.up * 0.1f, 6f, 0f, null, null); yield return Shots($"frag_{d:00}m", 0.017f, 0.05f, 0.15f, 0.4f, 1f, 3f); yield return W(4f); }
            if (Do("smoke"))
            {
                yield return Stand(_spot, G(10f) + eyes); Services.Vfx.Play("grenade/smoke", G(10f), Quaternion.identity); yield return Shots("smoke_a_outside", 0.4f, 1.2f, 3f);
                yield return Stand(G(6.6f), G(10f) + eyes); yield return Shots("smoke_b_edge", 0f); yield return Stand(G(9f), G(20f) + eyes); yield return Shots("smoke_c_inside", 0f, 0.6f); yield return Stand(_spot, G(10f) + eyes); yield return Shots("smoke_d_late", 1.3f, 3.2f, 4.6f, 6f); yield return W(4f);
            }
            if (Do("flash"))
            {
                yield return Stand(_spot, G(9f) + eyes); Services.Vfx.Play("grenade/flash", G(9f) + Vector3.up * 0.4f, Quaternion.identity); yield return Shots("flash_seen", 0.017f, 0.05f, 0.15f, 0.4f); yield return W(2f);
                _me.Flash(1f, 3.2f); yield return Shots("flash_me", 0.02f, 0.5f, 1f, 1.4f, 1.8f, 2.2f, 2.6f, 3f); yield return W(1f);
            }
            if (Do("hurt"))
            {
                yield return Stand(_spot, G(9f) + eyes); _me.Invulnerable = false;
                foreach (var share in new[] { 0.7f, 0.45f, 0.25f, 0.1f }) { _me.ApplyDamage(new DamageInfo { Amount = Mathf.Max(0, _me.Health - _me.MaxHealth * share), Type = DamageType.Bullet, Point = _me.BodyCenter, Direction = -_ahead }); yield return null; yield return Shots($"hurt_{share * 100:00}", 0f, 0.5f); }
                _me.Heal(1000); yield return Shots("hurt_back", 0.1f, 0.3f, 0.6f, 1.2f); _me.Invulnerable = true;
            }
            if (Night) { yield return Undead(); yield break; }
            if (!Do("nuke")) yield break;
            yield return Stand(_spot, G(20f) + eyes * 2f); MultiplayerMatch.Current.Streaks.Use(_me, 3, null); yield return W(2.6f); t.Shot("nuke_00count"); yield return t.Until(() => HudState.FlashAmount > 0.1f, 15f, "the nuke goes off"); yield return Shots("nuke", 0f, 0.15f, 0.4f, 1f, 1.6f, 2.2f, 3f, 4f, 5.5f, 7f, 9f);
        }

        /// <summary>The same still view with and without particles, turn by turn, so that whatever else the Mac is doing falls out.</summary>
        IEnumerator Cost(string name)
        {
            var cam = Local.View; var urp = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline; var scale = urp.renderScale; urp.renderScale = GraphicsApplier.Scale(GameSettings.Data.quality, 3456, 2234, 1f);
            var rt = Capture.Target(3456, 2234); var px = new Texture2D(1, 1); var parts = Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Exclude); var ms = new[] { new List<double>(), new List<double>() }; var clock = new System.Diagnostics.Stopwatch(); Time.timeScale = 0f;
            for (var i = 0; i < 84; i++)
            {
                foreach (var p in parts) p.enabled = i % 2 == 1; clock.Restart(); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old; RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; if (i > 3) ms[i % 2].Add(clock.Elapsed.TotalMilliseconds); yield return null;
            }
            foreach (var l in ms) l.Sort(); _t.Log($"cost, {name}: {ms[1][20] - ms[0][20]:0.00} ms ({ms[0][20]:0.0} ms without, {ms[1][20]:0.0} with, middle of 40 each, load {FrameMeter.Load:0})"); Time.timeScale = 1f; urp.renderScale = scale; rt.Release();
        }
        IEnumerator Three(Actor a) { for (var i = 0; i < 3; i++) { Bullet(a.BodyCenter + Vector3.up * (0.12f * i - 0.1f), 4f); yield return W(0.085f); } }
        IEnumerator Undead()
        {
            var m = ZombiesMode.Current; IEnumerator Gun(string id) { _me.GiveWeapon(WeaponCatalog.Get(id)); yield return W(1.6f); }
            List<ZombieActor> Crowd(int n, float near) { m.Undead.ClearAll(); var l = new List<ZombieActor>(); for (var i = 0; i < n; i++) { var z = m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Walk); if (!z) continue; z.HuntFrom(G(near + i / 3 * 1.6f, (i % 3 - 1) * 1.7f + i / 3 % 2 * 0.6f)); l.Add(z); } return l; }
            if (Do("arc")) { yield return Stand(_spot, G(8f) + Vector3.up); yield return Gun("arc"); Crowd(9, 6f); yield return W(0.7f); Aim(G(6f) + Vector3.up * 1.2f); yield return null; _hands.Fire = true; yield return null; yield return null; _hands.Fire = false; yield return Shots("arc", 0f, 0.034f, 0.067f, 0.1f, 0.15f, 0.25f, 0.5f); }
            if (Do("fire")) { yield return Stand(_spot, G(8f) + Vector3.up); yield return Gun("inferno"); Crowd(6, 6f); yield return W(0.7f); Aim(G(6f) + Vector3.up * 1.2f); yield return null; _hands.Fire = true; yield return Shots("fire_a_stream", 0.1f, 0.4f, 0.9f); _hands.Fire = false; yield return Shots("fire_b_burning", 0.15f, 0.8f, 1.8f); }
            if (Do("gore"))
            {
                yield return Stand(_spot, G(4f) + Vector3.up); yield return Gun("carbine"); var c = Crowd(1, 3.4f); yield return W(0.5f); if (c.Count == 0) yield break; var z = c[0]; Aim(z.BodyCenter); yield return Three(z); yield return Shots("gore_body", 0f, 0.1f, 0.3f);
                z.ResetHealth(10); Bullet(z.EyePosition, 500f); yield return Shots("gore_head", 0.034f, 0.12f, 0.3f, 1.2f);
            }
            if (Do("nuke")) { yield return Stand(_spot, G(12f) + Vector3.up); Crowd(9, 7f); yield return W(0.8f); m.PowerUps.Collect(ZmPowerUp.Nuke, _me.transform.position); yield return Shots("znuke", 0.017f, 0.05f, 0.15f, 0.4f, 0.8f, 1.4f, 2.4f, 4f); }
        }

        /// <summary>Three real bullets into one of each surface the map has, from 2 to 7 m.</summary>
        IEnumerator Hits()
        {
            var found = new Dictionary<SurfaceType, (float score, Vector3 eye, RaycastHit h)>();
            foreach (var p in Spots()) for (var a = 0; a < 360; a += 15) foreach (var pitch in new[] { 0f, 8f, 26f })
            {
                var eye = p + Vector3.up * 1.65f; var d = Quaternion.Euler(pitch, a, 0) * Vector3.forward; if (!Ray(eye, d, out var h, 7f) || h.distance < 2f || !Ray(eye, Vector3.down, out _, 2.2f)) continue; var facing = -Vector3.Dot(d, h.normal); if (pitch < 20f && facing < 0.75f) continue;
                var s = Surface.Of(h.collider); var score = facing - Mathf.Abs(h.distance - 3.6f) * 0.25f; if (!found.TryGetValue(s, out var old) || score > old.score) found[s] = (score, p, h);
            }
            foreach (var (s, f) in found.OrderBy(f => f.Key))
            {
                yield return Stand(f.eye, f.h.point); _t.Log($"{s} at {f.h.point}, {f.h.collider.name}"); var right = Vector3.Cross(Vector3.up, (f.h.point - _me.EyePosition).normalized);
                for (var i = 0; i < 3; i++) { Bullet(f.h.point + right * (0.28f * (i - 1)) + Vector3.up * (0.05f * (i % 2)), 4f); yield return W(0.085f); }
                yield return Shots("hits_" + s, 0f, 0.1f, 0.35f, 1.4f);
            }
        }
    }
}
