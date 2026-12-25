using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// How soldiers walk, run and sprint, in numbers: slip of the standing foot per step, cadence, lean, how much hips, chest and head move, in eight directions at the speeds of the game. Each man runs for some strides over empty space, so no floor helps.
    /// Every pose goes to poses.bin for strips. -hsGait census: what speeds and directions bots really use in a match instead.
    /// </summary>
    public class GaitCheck : Scenario
    {
        public override string Scene => "MP_Drydock";
        struct Case { public string Name; public float Speed, Aim; public bool Sprint; public Stance Pose; public int[] Ways; }
        static readonly int[] All = { 0, 1, 2, 3, 4, 5, 6, 7 }, Ahead = { 0, 1, 7 }; static readonly string[] Way = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        static readonly Case[] Cases =
        {
            new() { Name = "aimed", Speed = 1.9f, Aim = 1, Ways = All }, new() { Name = "walk", Speed = 2.9f, Aim = 1, Ways = All }, new() { Name = "between", Speed = 4.1f, Aim = 1, Ways = All }, new() { Name = "run", Speed = 5.3f, Aim = 1, Ways = All }, new() { Name = "lowrun", Speed = 5.3f, Aim = 0.2f, Ways = Ahead },
            new() { Name = "crouch", Speed = 2.9f, Aim = 1, Pose = Stance.Crouch, Ways = All }, new() { Name = "sprint", Speed = 7.4f, Sprint = true, Ways = Ahead }, new() { Name = "tac", Speed = 8.8f, Sprint = true, Ways = Ahead }
        };

        class Man
        {
            public DummyActor A; public string Name; public float Speed; public int Way, Air; public readonly Foot L = new(), R = new(); public readonly List<Vector3> Hip = new(), Chest = new(), Head = new(); public readonly List<float> Lean = new(), Twist = new(); public readonly List<float[]> Poses = new();
        }
        class Foot { public bool On; public Vector3 Heel, Ball; public bool Fresh = true; public int Steps, Down; public float Slip, Worst, Now, Front, Back; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            if (ScenarioRunner.Arg("-hsGait") == "census") { yield return Census(t); yield break; } Seen.All = true;
            var men = new List<Man>(); var cam = new GameObject("Eye").AddComponent<Camera>(); cam.transform.position = new Vector3(0, 300, 0); Local.View = cam; var gun = ScenarioRunner.Arg("-hsGun", "carbine");
            foreach (var c in Cases) foreach (var w in c.Ways)
            {
                Random.InitState(men.Count + 5); var a = DummyActor.Make("Soldier", new Vector3(men.Count * 3f, 200, 0), 0, 1, Team.Alpha); a.Soldier.SetWeapon(WeaponCatalog.Get(gun)); a.Pose = c.Pose; a.AimWeight = c.Aim; a.Sprint = c.Sprint;
                a.Move = Quaternion.Euler(0, w * 45, 0) * Vector3.forward * c.Speed; men.Add(new Man { A = a, Name = c.Name, Speed = c.Speed, Way = w });
            }
            var after = new GameObject("After").AddComponent<AfterPose>(); yield return new WaitForSeconds(1.5f); var frames = 0; after.Do = () => { frames++; foreach (var m in men) Look(m); }; yield return new WaitForSeconds(6f); after.Do = null;
            t.Log("case speed way | steps/s, metres a step | slip a step cm, worst | feet down %, in the air % | strikes ahead of the hip cm, leaves behind | lean, sway of the shoulders deg | up-down cm: hip, chest, head | side: head | fore-aft: head");
            foreach (var m in men) t.Log(Line(m, frames)); Write(t.OutDir + "/poses.bin", men); foreach (var m in men) Object.Destroy(m.A.gameObject); yield return null; Seen.All = false;
        }

        static void Look(Man m)
        {
            var rig = m.A.Soldier.Rig; var at = m.A.transform.position; var l = Step(m.L, rig, Bone.L_Foot, at.y); var r = Step(m.R, rig, Bone.R_Foot, at.y); if (!l && !r) m.Air++;
            var q = Quaternion.Inverse(m.A.transform.rotation); var hip = q * (rig[Bone.Hips].position - at); var chest = q * (rig[Bone.Spine2].position - at); var head = q * (rig[Bone.Head].position - at); m.Hip.Add(hip); m.Chest.Add(chest); m.Head.Add(head);
            var up = q * (rig[Bone.Neck].position - rig[Bone.Hips].position); m.Lean.Add(Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg); var s = q * (rig[Bone.R_UpperArm].position - rig[Bone.L_UpperArm].position); m.Twist.Add(Mathf.Atan2(-s.z, s.x) * Mathf.Rad2Deg);
            if (m.Poses.Count < 90) { var f = new List<float>(); var o = m.A.transform.position; for (var b = 0; b < 23; b++) { var p = rig[(Bone)b].position - o; var u = rig[(Bone)b].rotation; f.AddRange(new[] { p.x, p.y, p.z, u.x, u.y, u.z, u.w }); } f.Add(o.x); f.Add(o.z); m.Poses.Add(f.ToArray()); }
        }

        /// <summary>The point of the sole that touches must not move: heel or ball, whichever is lower, as long as it is within 1.5 cm of the floor. A step ends when the sole is 3 cm up.</summary>
        static bool Step(Foot f, BodyRig rig, Bone foot, float floor)
        {
            var size = rig.Root.localScale.x; var j = rig.Body.joints; var a = rig[foot]; var b = rig[foot + 1]; var heel = a.position + a.rotation * new Vector3(0, -j[(int)foot].y, -0.055f) * size; var ball = b.position + b.rotation * new Vector3(0, -j[(int)foot + 1].y, 0) * size;
            var low = Mathf.Min(heel.y, ball.y) - floor; var on = low < (f.On ? 0.03f : 0.015f); if (on) f.Down++;
            if (!f.Fresh && on && f.On && low < 0.015f) { var d = heel.y < ball.y ? heel - f.Heel : ball - f.Ball; d.y = 0; f.Now += d.magnitude; }
            var ahead = Vector3.Dot(a.position - rig[Bone.Hips].position, rig.Root.forward);
            if (on && !f.On && !f.Fresh) { f.Steps++; f.Now = 0; f.Front += ahead; } if (!on && f.On && f.Steps > 0) { f.Slip += f.Now; f.Worst = Mathf.Max(f.Worst, f.Now); f.Back += ahead; }
            f.On = on; f.Heel = heel; f.Ball = ball; f.Fresh = false; return on;
        }

        static string Line(Man m, int frames)
        {
            var steps = m.L.Steps + m.R.Steps; var time = frames / 60f; float Range(IEnumerable<float> v) { var s = v.OrderBy(x => x).ToList(); return s[s.Count - 1 - s.Count / 50] - s[s.Count / 50]; } var n = Mathf.Max(1, steps);
            return $"GAIT {m.Name,-8} {m.Speed:0.0} {Way[m.Way],-2} | {steps / time:0.00} {m.Speed * time / n:0.00} | {(m.L.Slip + m.R.Slip) / n * 100:0.0} {Mathf.Max(m.L.Worst, m.R.Worst) * 100:0.0} | {(m.L.Down + m.R.Down) * 50f / frames:0} {m.Air * 100f / frames:0} | {(m.L.Front + m.R.Front) / n * 100:0} {(m.L.Back + m.R.Back) / n * 100:0} | {m.Lean.Average():0.0} {Range(m.Twist):0.0} | {Range(m.Hip.Select(p => p.y)) * 100:0.0} {Range(m.Chest.Select(p => p.y)) * 100:0.0} {Range(m.Head.Select(p => p.y)) * 100:0.0} | {Range(m.Head.Select(p => p.x)) * 100:0.0} | {Range(m.Head.Select(p => p.z)) * 100:0.0}";
        }

        static void Write(string path, List<Man> men)
        {
            using var w = new BinaryWriter(File.Create(path)); w.Write(men.Count); foreach (var m in men) { w.Write($"{m.Name}_{m.Speed:0.0}_{Way[m.Way]}"); w.Write(m.Poses.Count); w.Write(m.Poses[0].Length); foreach (var p in m.Poses) foreach (var x in p) w.Write(x); }
        }

        /// <summary>A match among bots: how long they move how fast, which way, in which state.</summary>
        static IEnumerator Census(ScenarioRunner t)
        {
            GameSession.Config = new MatchConfig { scene = "MP_Drydock", friendlyBots = 6, enemyBots = 6, difficulty = BotDifficulty.Hardened, scoreLimit = 500, spectate = true, seed = 7 }; Random.InitState(7); yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("MP_Drydock"); yield return new WaitForSeconds(6f);
            var count = new Dictionary<string, int>(); var all = 0; var starts = 0; var was = new Dictionary<Actor, float>(); var end = Time.time + t.Seconds;
            while (Time.time < end)
            {
                foreach (var a in Actor.All)
                {
                    if (!a.IsAlive) continue; var v = a.Velocity; v.y = 0; var s = v.magnitude; all++; was.TryGetValue(a, out var before); if (s > 1f && before <= 1f) starts++; was[a] = s; var body = a.GetComponentInChildren<SoldierBody>(); if (!body) continue;
                    var way = s < 0.3f ? "-" : Way[Mathf.RoundToInt(Mathf.Repeat(Vector3.SignedAngle(a.transform.forward, v, Vector3.up), 360f) / 45f) % 8]; var low = body.Rig[Bone.Hips].position.y - a.transform.position.y < 0.75f; var key = $"{(s < 0.3f ? "stand" : s < 1.5f ? "0.3-1.5" : s < 2.4f ? "1.5-2.4" : s < 3.3f ? "2.4-3.3" : s < 4.2f ? "3.3-4.2" : s < 5f ? "4.2-5.0" : s < 6f ? "5.0-6.0" : "over 6")}{(low ? " low" : "")} {way}";
                    count.TryGetValue(key, out var c); count[key] = c + 1;
                }
                yield return null;
            }
            t.Log($"CENSUS {all} looks, {starts} starts from standing"); foreach (var k in count.OrderByDescending(k => k.Value).Take(60)) t.Log($"CENSUS {k.Key}: {k.Value * 100f / all:0.0} %");
        }
    }
}
