using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>What the reels of effects (F) and of the dead (Z) share: a real map with nobody moving in it, the real player as a puppet, a camera beside it and marks on the ground. docs/REVIEW_REEL.md</summary>
    public abstract class ReelStage : Scenario
    {
        protected const string Outpost = "MP_Outpost", Drydock = "MP_Drydock", Highline = "MP_Highline", Blackridge = "ZM_Blackridge", WhiteHouse = "ZM_WhiteHouse";
        protected ScenarioRunner T; protected PlayerActor Me; protected ScriptedInput Hands; protected Camera Cam; protected Vector3 Spot, Ahead; protected Vector3 Right => Vector3.Cross(Vector3.up, Ahead);

        protected static MatchConfig On(string map)
        {
            if (!map.StartsWith("ZM_")) return new MatchConfig { mode = GameMode.TeamDeathmatch, scene = map, friendlyBots = 1, enemyBots = 3, difficulty = BotDifficulty.Regular, scoreLimit = 900, timeLimit = 3600 };
            ZombiesMode.HeroFactory = null; return new MatchConfig { mode = GameMode.Zombies, scene = map };
        }
        protected bool Any(string numbers) => numbers.Split(' ').Any(n => T.Wants(n));
        protected static WaitForSeconds W(float s) => new(s);
        /// <summary>Shoots one number if it is wanted. When it breaks, the others still get their turn.</summary>
        protected IEnumerator Try(string number, IEnumerator shot)
        {
            if (!T.Wants(number)) yield break; if (!ZombiesMode.Current) foreach (var b in BotWorld.Instance.Bots) if (b.IsAlive) Away(b); var stack = new Stack<IEnumerator>(); stack.Push(shot);
            while (stack.Count > 0)
            {
                object now; try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } now = stack.Peek().Current; } catch (Exception e) { Debug.LogException(e); T.Fail($"{number}: {e.Message}"); FilmClip.CutAll(); Hands.Rest(); yield break; }
                if (now is IEnumerator inner) stack.Push(inner); else yield return now;
            }
        }

        /// <summary>Goes to a map and takes the player's place there. Bots stand far below the ground, the dead stay away and no round begins, until somebody is called.</summary>
        protected IEnumerator Enter(string map)
        {
            if (SceneManager.GetActiveScene().name != map || Me)
            {
                var there = false; void Loaded(Scene s, LoadSceneMode m) => there = true; SceneManager.sceneLoaded += Loaded; GameSession.Start(On(map)); while (!there) yield return null; SceneManager.sceneLoaded -= Loaded; yield return null; yield return null;
            }
            GameSettings.Data.bloodAndGore = true;
            if (map.StartsWith("ZM_")) { yield return T.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && Local.Player != null, 25, map + " plays"); ZombiesMode.Current.StopAllCoroutines(); ZombiesMode.Current.Undead.Pending = 0; ZombiesMode.Current.Undead.ClearAll(); }
            else
            {
                yield return T.Until(() => MultiplayerMatch.Current, 15, map + " exists"); yield return W(0.4f); Match.Current.RequestSpawn(new Loadout { primary = "carbine", secondary = "p9" });
                yield return T.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 20, map + " plays"); yield return W(1.2f); foreach (var b in BotWorld.Instance.Bots) Away(b);
            }
            Me = (PlayerActor)Local.Actor; Me.Invulnerable = true; Me.Source = Hands = new ScriptedInput(); Mine();
        }

        // ---- places
        protected static bool Hit(Vector3 from, Vector3 way, float far, out RaycastHit h) => Physics.Raycast(from, way, out h, far, 1 << Layers.Default, QueryTriggerInteraction.Ignore);
        protected static Vector3 Ground(Vector3 p) => Hit(p + Vector3.up * 1.2f, Vector3.down, 4f, out var h) ? h.point : p;
        /// <summary>Where the player stands and which way the open ground lies.</summary>
        protected void Stage(float x, float y, float z, float yaw) { Spot = Ground(new Vector3(x, y, z)); Ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward; }
        /// <summary>A point so far ahead on the stage, so far to its right and so far above its ground.</summary>
        protected Vector3 G(float ahead, float right = 0, float up = 0) => Ground(Spot + Ahead * ahead + Right * right) + Vector3.up * up;

        /// <summary>The first wall or crate at such a distance, looking round to the right from straight ahead.</summary>
        protected static bool Near(Vector3 eye, Vector3 ahead, float min, float max, out RaycastHit h) { for (var a = 0; a < 360; a += 5) if (Hit(eye, Quaternion.Euler(0, a, 0) * ahead, max, out h) && h.distance > min && Mathf.Abs(h.normal.y) < 0.3f && Vector3.Dot(h.normal, Quaternion.Euler(0, a, 0) * -ahead) > 0.8f) return true; h = default; return false; }

        // ---- the player and the camera
        protected void Look(Vector3 at) { var d = at - Me.EyePosition; Me.View.SetAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); }
        /// <summary>The player stands here, looks there, and we see what they see.</summary>
        protected IEnumerator Stand(Vector3 p, Vector3 at, float settle = 0.5f) { Mine(); Hands.Rest(); Me.Teleport(p, 0); yield return null; Look(at); yield return W(settle); Look(at); yield return null; }
        protected Camera Mine() { Me.GunView.SetHidden(false); return Local.View = Me.View.World; }
        /// <summary>A camera of our own. The player goes out of the picture: behind it, facing the same way.</summary>
        protected Camera Eye(Vector3 from, Vector3 at, float fov = 50, bool leave = true)
        {
            if (Cam) Cam.Aim(from, at, fov); else Cam = Reel.Eye(from, at, fov); Me.GunView.SetHidden(true); if (leave) { var back = Vector3.ProjectOnPlane(at - from, Vector3.up).normalized; Me.Teleport(Ground(from - back * 2.5f), 0); Look(at); } return Local.View = Cam;
        }
        protected IEnumerator Hold(string gun, bool forged = false) { var w = WeaponCatalog.Get(gun); Me.GiveWeapon(w, forged); yield return W(w.drawTime + 0.9f); }

        // ---- others
        protected static void Away(BotActor b) { b.Frozen = b.Invulnerable = true; b.Motor.Place(new Vector3(0, -60, 0)); }
        /// <summary>A soldier who stands where he is told and takes what comes.</summary>
        protected BotActor Soldier(int i, Vector3 at, Vector3 facing, string gun, bool friend = false)
        {
            var b = BotWorld.Instance.Bots.Where(x => x.IsHostileTo(Me) != friend).OrderBy(x => x.name, StringComparer.Ordinal).ElementAt(i); b.Spawn(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(facing - at, Vector3.up)).eulerAngles.y, new Loadout { primary = gun }, 0f); b.Frozen = true; b.Invulnerable = false; return b;
        }
        /// <summary>One bullet from there to there. damage: what it does to a body.</summary>
        protected ShotResult Bullet(Vector3 from, Vector3 at, float damage = 4f, string gun = "carbine", bool tracer = false, ShotFlags flags = 0)
        {
            var w = WeaponCatalog.Get(gun); return Ballistics.Fire(new Shot { Shooter = Me, Weapon = w, Origin = from, Direction = (at - from).normalized, VisualOrigin = from, DamageMul = damage / Mathf.Max(1f, w.DamageAt(Vector3.Distance(from, at)) * (ZombiesMode.Current ? w.zombiesDamageMul : 1f)), ShowTracer = tracer, Flags = flags, ShotId = Ballistics.NextShotId() });
        }
    }
}
