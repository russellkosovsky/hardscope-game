using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>
    /// Whether anybody can see that shadows out of sight are at rest (ShadowSight): the eye runs through the whole house at the player's pace, looks round at every place, and every picture is drawn twice in the same moment, once as in the game and once with everything on. They must be equal.
    ///   python3 -I Tools/app.py play SightWalk .swarm/walk --scene ZM_WhiteHouse --fixed 0 --seconds 900 --timeout 2400 -- -force-gfx-jobs native -hsGpuClock $PWD/.swarm/libhsgputime.dylib
    /// -hsZones a,b: only these places. -hsEra Then|Dawn: in another night. -hsDoors 0: with the doors shut and no power (else doors and the power are looked at first). -hsStep 2: every second step only. The worst pictures are kept as pairs, with their difference five times as strong below.
    /// </summary>
    public class SightWalk : HouseCost
    {
        const int Wide = 576; const float Pace = 6f, Turn = 320f, Tick = 1f / 60f;
        class Fault { public float Tile, Share; public string Where, Why; public Color32[] A, B; }
        readonly List<Fault> _worst = new(); Texture2D _read; RenderTexture _small; int _high;

        Color32[] Seen() { Draw(); Graphics.Blit(Rt, _small); RenderTexture.active = _small; _read.ReadPixels(new Rect(0, 0, Wide, _high), 0, 0); RenderTexture.active = null; return _read.GetPixels32(); }
        static int Lum(Color32 c) => (c.r * 77 + c.g * 151 + c.b * 28) >> 8;
        /// <summary>The largest mean difference of a tile of 16 x 16 dots, in steps of 255, and the share of dots that differ by more than 8.</summary>
        (float tile, float share, Vector2 at) Differ(Color32[] a, Color32[] b)
        {
            var most = 0; var many = 0; var at = Vector2.zero; for (var y = 0; y + 16 <= _high; y += 16) for (var x = 0; x + 16 <= Wide; x += 16) { var s = 0; for (var j = 0; j < 16; j++) for (var i = 0; i < 16; i++) { var k = (y + j) * Wide + x + i; var d = Mathf.Abs(Lum(a[k]) - Lum(b[k])); s += d; if (d > 8) many++; } if (s > most) { most = s; at = new Vector2((x + 8f) / Wide, (y + 8f) / _high); } }
            return (most / 256f, (float)many / a.Length, at);
        }
        /// <summary>Which thing at rest should have darkened this spot.</summary>
        string Things((Renderer r, Bounds b)[] rest, Vector2 at)
        {
            if (!Physics.Raycast(Eye.ViewportPointToRay(at), out var h, 90, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) return "nothing there"; var p = h.point + h.normal * 0.03f; var casting = new List<Light>(); ShadowBudget.Casting(casting); var found = new List<string>();
            foreach (var (r, b) in rest) { if (RenderSettings.sun && b.IntersectRay(new Ray(p, -RenderSettings.sun.transform.forward))) found.Add($"{r.transform.parent.name}/{r.name} {b.size:F1} at {b.center:F1} for the moon"); foreach (var l in casting) { var d = l.transform.position - p; if (d.magnitude < l.range && b.IntersectRay(new Ray(p, d.normalized), out var far) && far < d.magnitude) found.Add($"{r.transform.parent.name}/{r.name} {b.size:F1} at {b.center:F1} for {l.transform.parent.name}/{l.name}"); } } return $"on {h.collider.name} at {p:F1}: " + string.Join("; ", found.Take(4));
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Bosses, 40, "a night begins"); ZmBosses.Quiet = true; ZombiesMode.Current.Undead.Specials = false; yield return Begin(t); if (!Ready) yield break; var m = ZombiesMode.Current; m.StopAllCoroutines(); if (Local.Gun) Local.Gun = null;
            ShadowSight.Eye = View; ShadowSight.Off = false; var shade = Object.FindAnyObjectByType<ShadowSight>(); t.Expect(shade, "the map has it"); if (!shade) yield break; var began = Time.realtimeSinceStartup; yield return t.Until(() => shade.Ready, 30, "it is known where all shadows fall");
            t.Log($"{shade.Count} things in {shade.Balls} balls, worked out in {shade.Took:0} ms, {shade.Longest:0.0} in the longest picture");
            m.Undead.ClearAll(); yield return new WaitForSeconds(3); _high = Wide * H / W / 16 * 16; _small = new RenderTexture(Wide, _high, 0, RenderTextureFormat.ARGB32); _read = new Texture2D(Wide, _high, TextureFormat.RGBA32, false);
            var spots = Spots(); var step = int.Parse(ScenarioRunner.Arg("-hsStep", "1")); var pictures = 0; var bad = new List<float>(); var noise = 0f; var throwing = new List<int>(); var turned = 0f; var at = spots[0].at; Look(at + Vector3.up * 1.65f, Quaternion.identity); yield return new WaitForSecondsRealtime(1);
            for (var i = 0; i < 90; i++) { yield return null; Draw(); }
            IEnumerator Step(string where, float lens = 0)
            {
                yield return null; if (lens > 0) View.fieldOfView = Eye.fieldOfView = lens; else Eye.fieldOfView = View.fieldOfView; if (pictures++ % step != 0) { Draw(); yield break; } var rest = shade.Resting().ToArray(); var a = Seen(); shade.Compare(true); var b = Seen(); var (tile, share, spot) = Differ(a, b); bad.Add(tile); throwing.Add(shade.Count - rest.Length); if (pictures % 40 == 1) noise = Mathf.Max(noise, Differ(b, Seen()).tile); var why = tile > 1.5f ? Things(rest, spot) : null; shade.Compare(false);
                if (tile > 1.5f && (_worst.Count < 24 || tile > _worst[^1].Tile)) { if (_worst.FirstOrDefault(f => f.Where == where) is { } same) { if (same.Tile >= tile) yield break; _worst.Remove(same); } _worst.Add(new Fault { Tile = tile, Share = share, Where = where, Why = why, A = a, B = b }); _worst.Sort((x, y) => y.Tile.CompareTo(x.Tile)); if (_worst.Count > 24) _worst.RemoveAt(24); }
            }
            // Doors that open and the power that comes on, seen from close by, with time running.
            if (ScenarioRunner.Arg("-hsDoors") != "0")
            {
                Time.captureDeltaTime = Tick; foreach (var g in m.Gates.Where(g => g.Key == ZmGate.Lock.Money).Take(7).ToList()) { var f = g.transform; Vector3 from; Look(from = f.position + f.forward * 2.8f + Vector3.up * 1.65f, Quaternion.LookRotation(f.position + Vector3.up * 1.3f - from)); for (var i = 0; i < 40; i++) { yield return null; Draw(); } g.Open(from); for (var i = 0; i < 75; i++) yield return Step($"door_{g.name}"); }
                Look(at + Vector3.up * 1.65f, Quaternion.Euler(3, 180, 0)); for (var i = 0; i < 40; i++) { yield return null; Draw(); } m.TurnPowerOn(); for (var i = 0; i < 150; i++) yield return Step("power"); Time.captureDeltaTime = 0; ZmKit.OpenEverything(m); yield return new WaitForSeconds(15);
            } if (ScenarioRunner.Arg("-hsEra") is { } era && ZmEra.Current) { ZmEra.Current.Go(System.Enum.Parse<ZmEra.Era>(era), 0); yield return new WaitForSeconds(2); yield return t.Until(() => shade.Ready, 30, "and where they fall in that night"); }
            Time.timeScale = 0; for (var i = 0; i < 60; i++) { yield return null; Draw(); }
            var way = new NavMeshPath(); foreach (var (zone, to) in spots)
            {
                var name = $"{zone}_{to.x:0}_{to.z:0}"; var corners = NavMesh.CalculatePath(at, to, NavMesh.AllAreas, way) && way.status == NavMeshPathStatus.PathComplete ? way.corners : new[] { to, to }; if ((corners[0] - at).magnitude > 3) at = corners[0];
                // To the place at a run, looking where one goes and a little to the sides.
                for (var c = 1; c < corners.Length; c++) while ((corners[c] - at).magnitude > Pace * Tick)
                {
                    var d = corners[c] - at; at += d.normalized * (Pace * Tick); var want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + Mathf.Sin(pictures * Tick * 2.2f) * 35; turned = Mathf.MoveTowardsAngle(turned, want, Turn * Tick); Look(at + Vector3.up * 1.65f, Quaternion.Euler(3, turned, 0)); yield return Step("way_to_" + name);
                }
                // There once round, quickly, then slowly a quarter.
                for (var i = 0; i < 360 / (Turn * Tick); i++) { turned += Turn * Tick; Look(at + Vector3.up * 1.65f, Quaternion.Euler(3, turned, 0)); yield return Step("round_" + name); } for (var i = 0; i < 45; i++) { turned += 2; Look(at + Vector3.up * 1.65f, Quaternion.Euler(-6, turned, 0)); yield return Step("slow_" + name); } var lens = View.fieldOfView; for (var i = 0; i < 40; i++) { turned += 1.5f; View.fieldOfView = lens / 4; Look(at + Vector3.up * 1.65f, Quaternion.Euler(1, turned, 0)); yield return Step("scope_" + name, lens / 4); } View.fieldOfView = lens;
            }
            bad.Sort(); t.Log($"{bad.Count} pictures compared in {Time.realtimeSinceStartup - began:0} s, worst tile of each: middle {Q(bad, .5f):0.00}, 90% {Q(bad, .9f):0.00}, 99% {Q(bad, .99f):0.00}, most {bad[^1]:0.0} of 255, {bad.Count(x => x > 3)} pictures over 3; the same picture twice differs by {noise:0.00}; things that throw: middle {Q(throwing.Select(x => (float)x).ToList(), .5f):0} of {shade.Count}");
            foreach (var f in _worst) { t.Log($"differs {f.Where,-34} worst tile {f.Tile:0.0}, {f.Share * 100:0.00} % of the picture: {f.Why}"); Keep(t, f); } t.Expect(Q(bad, .99f) < 2 && bad.Count(x => x > 6) < bad.Count / 400, "nobody can see that a shadow is at rest"); Time.timeScale = 1; GraphicsApplier.Preview(-1);
        }
        /// <summary>As in the game, with everything on, and five times their difference.</summary>
        void Keep(ScenarioRunner t, Fault f)
        {
            var x = new Texture2D(Wide, _high * 3, TextureFormat.RGB24, false); x.SetPixels32(0, _high * 2, Wide, _high, f.A); x.SetPixels32(0, _high, Wide, _high, f.B); x.SetPixels32(0, 0, Wide, _high, f.A.Select((a, i) => { var d = (byte)Mathf.Min(255, Mathf.Abs(Lum(a) - Lum(f.B[i])) * 5); return new Color32(d, d, d, 255); }).ToArray());
            File.WriteAllBytes(Path.Combine(t.OutDir, $"{_worst.IndexOf(f):00}_{f.Where}.jpg"), x.EncodeToJPG(86)); Object.Destroy(x);
        }
    }
}
