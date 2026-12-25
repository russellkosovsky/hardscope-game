using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Would an ordinary player see them in time? Four ordinary dead come at the player in the darkest places of the White House, from 8 m and from 15 m, without power, and in the Entrance Hall with it. What the player sees, gun in hand; the report says how far they really stand, because some rooms are shorter.
    /// python3 -I Tools/app.py play HouseSight .swarm/sight --seconds 200     --only red_room,cinema,power for some of them, -- -hsTier 0 for the lowest quality
    /// </summary>
    public class HouseSight : ReelStage
    {
        public override MatchConfig Config => On(WhiteHouse);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        /// <summary>Where one stands, and which way they come from.</summary>
        static readonly (string name, Vector3 at, Vector3 from)[] Dark =
        {
            ("upstairs", V(18.5f, 5.4f, 0.5f), V(0, 5.4f, 0.5f)), ("blue_room", V(0, 0, -2.4f), V(0, 0, -11.6f)), ("green_room", V(6.3f, 0, -2.3f), V(13.4f, 0, -10.4f)), ("old_tunnel", V(13, -5.6f, 5), V(-13, -5.6f, 5)), ("vault", V(6.8f, -5.6f, 1.8f), V(-6.8f, -5.6f, -1.2f)),
            ("centre_hall_middle", V(3, 5.4f, 0.5f), V(-14, 5.4f, 0.5f)), ("situation", V(-50, -5.6f, -2.6f), V(-61.4f, -5.6f, -11.6f)), ("tunnel_northwest", V(-14, -5.6f, 4.8f), V(-14, -5.6f, -6)), ("tunnel_west", V(-17, -5.6f, -6), V(-34, -5.6f, -6)), ("cross_hall", V(-13, 0, 0.5f), V(6, 0, 0.5f))
        };
        /// <summary>Rooms full of furniture: from corner to corner there is no way, so the longest free one is looked for.</summary>
        static readonly (string name, Vector3 low, Vector3 high)[] Full = { ("red_room", V(-13.7f, 0, -10.7f), V(-5.8f, 0, -1.8f)), ("cinema", V(28.4f, -1.2f, 6.9f), V(39.6f, -1.2f, 12.6f)), ("cloakroom", V(40.4f, -1.2f, 1.4f), V(47.6f, -1.2f, 9.6f)), ("dining", V(-23.6f, 0, -10.6f), V(-14.4f, 0, 0.6f)) };
        static (Vector3 at, Vector3 from) Longest(Vector3 low, Vector3 high)
        {
            var best = (low, high); var most = 0f; for (var x = low.x; x <= high.x; x += 0.4f) for (var z = low.z; z <= high.z; z += 0.4f)
                    if (NavMesh.SamplePosition(new Vector3(x, low.y, z), out var h, 0.25f, NavMesh.AllAreas)) for (var a = 0; a < 360; a += 10)
                        { var d = Quaternion.Euler(0, a, 0) * Vector3.forward; var far = Mathf.Min(d.x > 0.01f ? (high.x - x) / d.x : d.x < -0.01f ? (low.x - x) / d.x : 99, d.z > 0.01f ? (high.z - z) / d.z : d.z < -0.01f ? (low.z - z) / d.z : 99); NavMesh.Raycast(h.position, h.position + d * far, out var end, NavMesh.AllAreas); if (end.distance > most) { most = end.distance; best = (h.position, end.position); } }
            return best;
        }
        ZombiesMode _m;

        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; yield return Enter(WhiteHouse); _m = ZombiesMode.Current; Me.GiveWeapon(WeaponCatalog.Get("carbine")); yield return W(1.5f); HudState.Visible = false;
            var places = Dark.ToList(); foreach (var r in Full) { var (at, from) = Longest(r.low, r.high); places.Add((r.name, at, from)); T.Log($"{r.name}: the longest free way is {Vector3.Distance(at, from):0.0} m, from {at:0.0} to {from:0.0}"); }
            foreach (var p in places) if (T.Wants(p.name)) foreach (var far in new[] { 8f, 15f }) yield return Try("dark_" + p.name, p.at, p.from, far); if (!T.Wants("power")) yield break;
            _m.TurnPowerOn(); yield return W(8); foreach (var far in new[] { 8f, 15f }) yield return Try("power_entrance_hall", V(0, 0, 10), V(0, 0, -8), far);
        }

        IEnumerator Try(string name, Vector3 at, Vector3 from, float far)
        {
            _m.Undead.ClearAll(); _m.Undead.Pending = 0; if (!NavMesh.SamplePosition(at, out var here, 2f, NavMesh.AllAreas)) { T.Fail($"{name}: no floor to stand on at {at:0.0}"); yield break; }
            // Along the floor as far as it goes: furniture and walls shorten the way.
            var way = Vector3.ProjectOnPlane(from - at, Vector3.up).normalized; var side = Vector3.Cross(Vector3.up, way); NavMesh.Raycast(here.position, here.position + way * (far + 0.8f), out var end, NavMesh.AllAreas); var room = Mathf.Min(far, end.distance - 0.4f);
            if (room < 4f) { T.Fail($"{name}: only {end.distance:0.0} m free from {here.position:0.0}, something stands in the way"); yield break; }
            yield return Stand(here.position, here.position + way * room + Vector3.up * 1.2f, 0.3f); Random.InitState(11); var n = 0;
            for (var i = 0; i < 4; i++)
            {
                if (!NavMesh.SamplePosition(here.position + way * (room + 0.6f * (i % 2)) + side * ((i - 1.5f) * 1f), out var spot, 1.2f, NavMesh.AllAreas) || _m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Walk) is not { } z) continue; z.HuntFrom(spot.position); z.transform.rotation = Quaternion.LookRotation(-way); n++;
            }
            yield return W(0.7f); Look(here.position + way * room + Vector3.up * 1.2f); yield return null; var near = 99f; foreach (var z in _m.Undead.Alive) near = Mathf.Min(near, Vector3.Distance(z.transform.position, Me.transform.position));
            T.Log($"SIGHT\t{name}\tasked {far:0} m\tnearest {near:0.0} m\t{n} of 4"); for (var i = 0; i < 6; i++) Capture.Render(Me.View.World, 640, 414, false); /* light probes and fog come in over the first pictures */ Look(here.position + way * room + Vector3.up * 1.2f); T.Shot($"{name}_{far:00}m");
        }
    }
}
