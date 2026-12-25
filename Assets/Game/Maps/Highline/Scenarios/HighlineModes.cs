using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Every mode with bots only on HIGHLINE: does each match reach its end, does nobody get stuck or fall. -hsModes TeamDeathmatch,Domination runs only those.
    /// Says where people die and where a bot stands still although it wants to move, and takes a picture over somebody's shoulder every 30 seconds.
    /// </summary>
    public class HighlineModes : MatchSuite
    {
        readonly Dictionary<string, int> _deaths = new(); int _fell;

        protected override IEnumerable<Game> Games()
        {
            var only = ScenarioRunner.Arg("-hsModes", ""); foreach (var (mode, limit, minutes) in new[] { (GameMode.TeamDeathmatch, 75, 8f), (GameMode.Domination, 200, 9f), (GameMode.SnipersOnly, 50, 8f), (GameMode.FreeForAll, 30, 8f), (GameMode.GunGame, 0, 8f) })
                if (only.Length == 0 || only.Contains(mode.ToString())) yield return new Game { Mode = mode, Map = "MP_Highline", Level = BotDifficulty.Regular, Limit = limit, Minutes = minutes };
        }
        public override IEnumerator Run(ScenarioRunner t) { GameEvents.ActorKilled += Died; var eyes = t.StartCoroutine(Watch(t)); yield return base.Run(t); t.StopCoroutine(eyes); GameEvents.ActorKilled -= Died; }
        protected override void Done(ScenarioRunner t, Game g, MatchWatch w)
        {
            base.Done(t, g, w); var all = Mathf.Max(1, _deaths.Values.Sum()); t.Log("deaths by place: " + string.Join(", ", _deaths.OrderByDescending(d => d.Value).Select(d => $"{d.Key} {100f * d.Value / all:0} %"))); t.Expect(_fell == 0, $"{_fell} fell off"); _deaths.Clear(); _fell = 0;
        }
        void Died(KillInfo k) { var p = k.Victim.transform.position; if (k.Final.Type == DamageType.Fall || p.y < -6) _fell++; var n = Place(p); _deaths.TryGetValue(n, out var c); _deaths[n] = c + 1; }
        static string Place(Vector3 p) => (p.y > 2 ? "up" : p.y < -1.5f ? "under" : "floor") + (Mathf.Abs(p.x) < 13 ? p.z < -7 ? " south walk" : p.z > 7 ? " north" : " middle" : (p.x < 0 ? " west" : " east") + (Mathf.Abs(p.x) > 26.5f ? " hall" : ""));

        static IEnumerator Watch(ScenarioRunner t)
        {
            var cam = new GameObject("ShoulderCam").AddComponent<Camera>(); Object.DontDestroyOnLoad(cam.gameObject); cam.enabled = false; cam.fieldOfView = 62; cam.nearClipPlane = 0.05f; var since = new Dictionary<BotActor, (Vector3 at, float time)>(); float next = 0; int shots = 0, stands = 0;
            void Look(BotActor b, string name) { var e = b.EyePosition; var f = b.transform.forward; var back = -f * 2.6f + Vector3.Cross(Vector3.up, f) * 0.7f + Vector3.up * 0.4f; var d = Physics.SphereCast(e, 0.15f, back.normalized, out var h, back.magnitude, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance : back.magnitude; cam.transform.SetPositionAndRotation(e + back.normalized * d, Quaternion.LookRotation(f + Vector3.down * 0.06f)); t.Shot(name, cam); }
            while (true)
            {
                yield return new WaitForSeconds(0.5f); if (!BotWorld.Exists || Match.Current == null || Match.Current.Phase != MatchPhase.Playing) { since.Clear(); next = Time.time + 25; continue; }
                foreach (var b in BotWorld.Instance.Bots)
                {
                    var p = b.transform.position; if (!b.IsAlive || !(b.Motor.Going || b.Motor.Blocked) || !since.TryGetValue(b, out var s) || (p - s.at).sqrMagnitude > 1f) { since[b] = (p, Time.time); continue; }
                    if (Time.time - s.time > 6f) { t.Log($"STANDS {b.DisplayName} at {p:0.0}, {b.Brain.Goal}"); if (stands++ < 4) Look(b, $"stands{stands}"); since[b] = (p, Time.time); }
                }
                if (Time.time < next || shots >= 14) continue; next = Time.time + 30; var hero = BotWorld.Instance.Bots.Where(b => b.IsAlive).OrderBy(b => b.Brain.Goal == Goal.Fight ? 0 : 1).ThenBy(_ => Random.value).FirstOrDefault(); if (hero) Look(hero, $"match{++shots:00}");
            }
        }
    }

    /// <summary>The walk and then a match, in one launch of Unity.</summary>
    public class HighlineAll : Scenario
    {
        public override string Scene => "MP_Highline";
        public override IEnumerator Run(ScenarioRunner t) { yield return new HighlineWalk().Run(t); yield return new HighlineModes().Run(t); }
    }
}
