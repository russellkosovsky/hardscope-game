using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// People who are not there, for tests with up to twelve on one Mac: whole guests without a game round them. Each has a session and a socket of its own (127.0.0.1) and does on the wire what a guest does: lobby, map, class, poses 60 times a second,
    /// shots and claims, dying and asking to come back, killstreaks, going away and coming in again. They live in the host's process, because they use its map to walk and to see; the host cannot tell them from anybody else.
    ///   python3 -I Tools/netplay.py out --guests 1 --crowd 10 [--churn 12]
    /// </summary>
    public sealed class NetCrowd : MonoBehaviour
    {
        static readonly string[] Names = { "Zo\u00eb", "WWWWWWWWWWWWWWWW", "\u540d\u524d\u30c6\u30b9\u30c8", "\U0001F600\U0001F600\U0001F600", "Player", "Player", "O'Neil \\n x", "\u0141ukasz <b>", "Jos\u00e9 Mar\u00eda", "iiiiiiiiiiiiiiii" };
        struct Other { public Vector3 At; public float Eye; public double Stamp; }
        sealed class One
        {
            public NetSession S; public int Number; public string Address, Scene; public float MapAt = -1, BackAt = -1, AsleepTill = -1; public bool Alive, Over, Playing, Runs, Told; public Vector3 At, Way; public float Yaw, DeadAt = -1, AskAt, LookAt, FireAt, Longest; public Loadout Kit; public WeaponDef Gun;
            public readonly Dictionary<ushort, Other> World = new(); public readonly Dictionary<ushort, Team> Sides = new(); public readonly bool[] Streak = new bool[4]; public float StreakAt; public Vector3[] Path = Array.Empty<Vector3>(); public int Corner; public ushort Target; public double NextPose; public int Shot, Lives, Shots, Claims, Deaths, Out;
        }
        readonly List<One> _all = new(); NavMeshPath _path; float _churnAt; int _churned; public float Churn; static float Now => Time.realtimeSinceStartup;

        public static NetCrowd Come(int n, string address, float churn)
        {
            var c = new GameObject("Crowd").AddComponent<NetCrowd>(); DontDestroyOnLoad(c.gameObject); c._path = new NavMeshPath(); c.Churn = churn;
            for (var i = 0; i < n; i++) { var o = new One { S = NetDriver.Another(), Number = i, Address = address }; o.S.CallMe(Names[i % Names.Length]); o.S.Enter = k => { o.Scene = k.scene; o.MapAt = Now + UnityEngine.Random.Range(0.3f, 4f); o.Alive = o.Over = o.Playing = o.Runs = false; o.DeadAt = -1; o.World.Clear(); o.Sides.Clear(); Array.Clear(o.Streak, 0, 4); }; c._all.Add(o); }
            return c;
        }
        public int In => _all.Count(o => o.S.State != OnlineState.Off && o.S.Role == NetRole.Guest);
        public string Report() => $"crowd of {_all.Count}: {_all.Sum(o => o.Lives)} lives, {_all.Sum(o => o.Shots)} shots, {_all.Sum(o => o.Claims)} claims, {_all.Sum(o => o.Deaths)} deaths, {_all.Sum(o => o.Out)} times out and in again, longest wait for a place {_all.Max(o => o.Longest):0.0} s; {string.Join(", ", _all.Select(o => $"{o.S.Me} \"{o.S.MySeat?.Name}\" {o.S.State}{(o.S.Trouble == "" ? "" : " (" + o.S.Trouble + ")")}"))}";
        public void GoHome() { foreach (var o in _all) { o.BackAt = float.MaxValue; o.S.Leave(); } }
        void OnDestroy() { foreach (var o in _all) o.S.Leave(); }

        void LateUpdate()
        {
            var match = MultiplayerMatch.Current; if (Churn > 0 && match && match.Phase == MatchPhase.Playing && Now > _churnAt) { if (_churnAt > 0) SendAway(); _churnAt = Now + Churn; }
            foreach (var o in _all)
            {
                if (Now < o.AsleepTill) continue; if (o.AsleepTill > 0) { o.AsleepTill = -1; o.Out++; }
                if (o.S.Role == NetRole.Solo && o.S.State != OnlineState.Connecting && Now > o.BackAt) { o.S.Join(o.Address); o.BackAt = Now + 1; }
                o.S.Poll(); if (o.MapAt > 0 && Now > o.MapAt) { o.MapAt = -1; Listen(o); o.S.MapIn(o.Scene); } if (o.Playing && match && !o.Over) Live(o, Time.unscaledDeltaTime); o.S.Flush();
            }
        }
        /// <summary>In turn: one says goodbye and comes again, the next one's Mac falls silent for twelve seconds.</summary>
        void SendAway() { var o = _all[_churned % _all.Count]; if (_churned++ % 2 == 0) { o.S.Leave(); o.Out++; o.BackAt = Now + 2; } else o.AsleepTill = Now + 12; o.Alive = o.Playing = false; }

        static void Listen(One o)
        {
            var s = o.S; s.On(NetMsg.Roster, (_, r) => { int n = r.Byte(); o.Sides.Clear(); for (var i = 0; i < n && !r.Bad; i++) { var id = r.UShort(); r.Text(); var t = (Team)r.Byte(); r.Byte(); r.Bool(); if (!r.Bad) o.Sides[id] = t; } });
            s.On(NetMsg.Phase, (_, r) => { o.Runs = r.Byte() == (int)MatchPhase.Playing; if (o.Playing) return; o.Playing = true; o.Kit = Classes.Get(o.Number % Classes.Defaults); Want(o); o.DeadAt = -1; });
            s.On(NetMsg.SpawnAt, (_, r) => { var id = r.UShort(); var at = r.Vector(); var yaw = r.Float(); r.Float(); var kit = NetMatch.ReadLoadout(r); if (r.Bad || id != s.Me) return; if (o.DeadAt > 0) o.Longest = Mathf.Max(o.Longest, Now - o.DeadAt); o.DeadAt = -1; o.Alive = true; o.Lives++; o.At = at; o.Yaw = yaw; o.Path = Array.Empty<Vector3>(); o.Gun = Arsenal.Get(kit.primary); o.Target = 0; if (o.Gun) s.Send(s.Begin(NetMsg.Holds).Byte(s.Me).Text(o.Gun.id).Byte(0).Byte(0).Byte(0).Byte(0), Lane.Sure); });
            s.On(NetMsg.World, (_, r) => { var stamp = r.Double(); while (r.Left > 0) { ushort id = r.Byte(); r.Byte(); r.Byte(); if (!NetPoses.Read(r, out var p)) return; o.World[id] = new Other { At = p.At, Eye = p.Eye, Stamp = stamp }; } });
            s.On(NetMsg.Died, (_, r) => { if (!NetHit.Read(r, out var h)) return; o.World.Remove(h.Victim); if (h.Victim != s.Me) return; o.Alive = false; o.Deaths++; o.DeadAt = Now; o.AskAt = Now + 3; });
            s.On(NetMsg.StreakReady, (_, r) => { int i = r.Byte(); if (i < 4) { o.Streak[i] = true; o.StreakAt = Now + 1.5f; } }); s.On(NetMsg.Result, (_, r) => o.Over = true);
        }
        static void Want(One o) { var w = o.S.Begin(NetMsg.WantSpawn).Bool(true); NetMatch.Write(w, o.Kit); o.S.Send(w, Lane.Sure); }

        void Live(One o, float dt)
        {
            var s = o.S; if (!o.Alive)
            {
                if (o.DeadAt < 0) return; if (Now > o.AskAt) { o.AskAt = Now + 1.5f; Want(o); } o.Longest = Mathf.Max(o.Longest, Now - o.DeadAt); if (o.Told || Now - o.DeadAt < 9) return; o.Told = true;
                var m = MultiplayerMatch.Current; var there = m.Everyone.Find(a => a.NetId == s.Me); Debug.LogWarning($"[HS] crowd: {s.Me} has been dead for 9 s and gets no place. The host: {m.Phase}, over {m.Over}, {(there ? $"{there.GetType().Name}, alive {there.IsAlive}, {m.Waits(there)}" : "nobody with this number")}; the session: {s.State}, {s.People.Count} people, {s.Clock - NetBus.Current?.Clock:0.000} s off"); return;
            }
            o.Told = false; if (o.Runs) Walk(o, dt); else o.Way = Vector3.zero; var eye = o.At + Vector3.up * 1.62f; if (Now > o.LookAt) { o.LookAt = Now + 0.25f; o.Target = 0; var far = 60f; foreach (var (id, x) in o.World) { if (id == s.Me || s.Clock - x.Stamp > 0.5 || !Foe(o, id)) continue; var d = Vector3.Distance(x.At, o.At); if (d < far && !Physics.Linecast(eye, x.At + Vector3.up * 1.2f, Layers.SightMask, QueryTriggerInteraction.Ignore)) { far = d; o.Target = id; } } }
            var aim = Quaternion.Euler(0, o.Yaw, 0) * Vector3.forward; var fights = o.Target != 0 && o.World.TryGetValue(o.Target, out var t) && o.Gun; if (fights) aim = (o.World[o.Target].At + Vector3.up * 1.2f - eye).normalized;
            if (s.Clock >= o.NextPose) { var every = NetPoses.Pace(s); o.NextPose = Math.Max(o.NextPose + every, s.Clock - every); var w = s.Begin(NetMsg.MyPose).Double(s.Clock); NetPoses.Write(w, new NetActor.Pose { At = o.At, Aim = aim, Velocity = o.Way, Eye = 1.62f, Ads = fights ? 1 : 0, Up = 1, Grounded = true }); s.Send(w, Lane.Loose); }
            if (fights && o.Runs && Now > o.FireAt) Fire(o, eye, aim); if (o.StreakAt > 0 && Now > o.StreakAt) { o.StreakAt = -1; for (var i = 0; i < 4; i++) if (o.Streak[i]) { o.Streak[i] = false; var at = o.World.Where(x => Foe(o, x.Key)).Select(x => x.Value.At).FirstOrDefault(); s.Send(s.Begin(NetMsg.UseStreak).Byte(i).Vector(at), Lane.Sure); } }
        }
        static bool Foe(One o, ushort id) => id < 200 && id != o.S.Me && o.Sides.TryGetValue(id, out var t) && (t == Team.None || o.Sides.TryGetValue(o.S.Me, out var mine) && t != mine);
        static void Fire(One o, Vector3 eye, Vector3 aim)
        {
            var g = o.Gun; o.FireAt = Now + ClaimCheck.Pace(g, DamageType.Bullet) * 1.2f + (UnityEngine.Random.value < 0.1f ? 1.2f : 0f); o.Shots++; o.Shot++; var s = o.S; s.Send(s.Begin(NetMsg.Shot).UShort(s.Me).Byte(NetGuns.Number(g)).UShort(0).Place(eye).Byte(1).Direction(aim), Lane.Sure); if (UnityEngine.Random.value > 0.2f) return;
            var x = o.World[o.Target]; var far = Vector3.Distance(eye, x.At); var w = s.Begin(NetMsg.Claim); new NetHit { Victim = o.Target, Attacker = s.Me, Amount = g.DamageAt(far) * g.ZoneMul(HitZone.Chest), Distance = far, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = x.At + Vector3.up * 1.2f, Direction = aim, Weapon = NetGuns.Number(g), Shot = s.Me << 20 | o.Shot }.Write(w); s.Send(w.Double(x.Stamp), Lane.Sure); o.Claims++;
        }
        void Walk(One o, float dt)
        {
            o.Way = Vector3.zero; if (o.Corner >= o.Path.Length)
            {
                var area = MapInfo.Current.playArea; var to = o.World.Count > 0 && UnityEngine.Random.value < 0.6f ? o.World.ElementAt(UnityEngine.Random.Range(0, o.World.Count)).Value.At : new Vector3(UnityEngine.Random.Range(area.min.x, area.max.x), o.At.y, UnityEngine.Random.Range(area.min.z, area.max.z));
                if (!NavMesh.SamplePosition(to, out var h, 4f, NavMesh.AllAreas) || !NavMesh.SamplePosition(o.At, out var from, 2f, NavMesh.AllAreas) || !NavMesh.CalculatePath(from.position, h.position, NavMesh.AllAreas, _path)) return; o.Path = _path.corners; o.Corner = 1; return;
            }
            var goal = o.Path[o.Corner]; var way = goal - o.At; var step = 4.6f * dt; if (way.magnitude <= step) { o.At = goal; o.Corner++; return; } o.Way = way.normalized * 4.6f; o.At += way.normalized * step; o.Yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }
    }
}
