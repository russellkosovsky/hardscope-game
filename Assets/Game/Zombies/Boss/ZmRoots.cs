using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The Gardener's roots. The ground stirs at a place, a moment later they break out of it, seize what they find, and sink back. What they have torn open stays for a while. Everything is made once and used again.
    /// The model is Zm/Boss_Root (Tools/zombies/roots.py): three tangles, Root0 to Root2, of which each place has one, and the Ring of torn earth.
    /// </summary>
    public class ZmRoots : MonoBehaviour
    {
        const int N = 36; const float Stands = 0.9f, Sinks = 0.45f, Height = 1.7f, TornFor = 10f, HedgeStands = 7f, HedgeHalf = 4.6f, Behind = 3.4f, Gap = 1.9f;
        struct Patch { public Vector3 At; public float Falls, Wide; public bool On, Out, Told, Hedge; public Transform Body, Ring; public BoxCollider Wall; public Quaternion Lies, Turn; }
        readonly Patch[] _all = new Patch[N]; ZmGardener _by; ZombiesMode _mode; int _next; bool _ebbs;

        public static ZmRoots Create(ZmGardener by, ZombiesMode mode)
        {
            var r = new GameObject("Roots").AddComponent<ZmRoots>(); r.transform.SetParent(mode.WorldRoot, false); r._by = by; r._mode = mode; var prefab = ZmArt.Find("Boss_Root"); Mesh mesh = null; Material bark = null; if (!prefab) { mesh = Tangle(); bark = ZmArt.Tinted(new Color(0.13f, 0.095f, 0.07f)); }
            for (var i = 0; i < N; i++)
            {
                ref var p = ref r._all[i]; if (prefab) Dress(ref p, Instantiate(prefab, r.transform, false), i); else { var g = new GameObject("Root", typeof(MeshFilter), typeof(MeshRenderer)); g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<MeshRenderer>().sharedMaterial = bark; g.transform.SetParent(r.transform, false); g.SetActive(false); p.Body = g.transform; }
                var wall = new GameObject("Wall") { layer = Layers.PlayerClip }; wall.transform.SetParent(r.transform, false); var box = wall.AddComponent<BoxCollider>(); box.size = new Vector3(1f, 1.8f, 0.5f); box.center = Vector3.up * 0.9f; box.enabled = false; p.Wall = box;
            }
            return r;
        }

        /// <summary>Each place gets the next of the three tangles, and its ring of earth.</summary>
        static void Dress(ref Patch p, GameObject model, int i)
        {
            var kinds = 0; foreach (Transform t in model.transform) if (t.name.StartsWith("Root")) kinds++; foreach (Transform t in model.transform) { if (t.name == "Ring") p.Ring = t; else if (t.name == "Root" + i % Mathf.Max(1, kinds)) p.Body = t; else if (t.name.StartsWith("Root")) Destroy(t.gameObject); }
            if (!p.Body) p.Body = model.transform; else p.Body.gameObject.SetActive(false); if (p.Ring) p.Ring.gameObject.SetActive(false);
        }

        /// <summary>For tests: pieces of a hedge that stop somebody now.</summary>
        public int Standing { get { var n = 0; foreach (var p in _all) if (p.On && p.Wall.enabled) n++; return n; } }
        /// <summary>Under this place, so many seconds from now, so wide.</summary>
        public void Grow(Vector3 at, float seconds, float wide) => Sow(at, seconds, wide);
        int Sow(Vector3 at, float seconds, float wide)
        {
            if (!Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out var h, 3f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) return -1; var mine = _next; ref var p = ref _all[mine]; _next = (_next + 1) % N; if (p.On) End(ref p);
            p.At = h.point; p.Falls = Time.time + seconds; p.Wide = wide; p.On = true; p.Out = p.Told = p.Hedge = false; p.Lies = Quaternion.FromToRotation(Vector3.up, h.normal.y > 0.7f ? h.normal : Vector3.up); if (p.Ring) p.Ring.gameObject.SetActive(false); Services.Vfx.Play("boss/root_stirs", p.At, Quaternion.identity, null, wide); return mine;
        }

        /// <summary>A hedge across the way behind the hero, a second from now, for seven seconds. It stops people, not bullets and not the dead, and leaves a way round on the side where there is more room.</summary>
        public void Hedge(Vector3 hero, Vector3 way)
        {
            var mid = hero + way * Behind; var side = Vector3.Cross(Vector3.up, way); if (NavMesh.Raycast(hero, mid, out var stop, NavMesh.AllAreas)) mid = hero + way * Mathf.Max(1.6f, stop.distance - 0.6f); if (!NavMesh.SamplePosition(mid, out var floor, 1.5f, NavMesh.AllAreas)) return; mid = floor.position;
            float Room(Vector3 d) => NavMesh.Raycast(mid, mid + d * (HedgeHalf + Gap), out var end, NavMesh.AllAreas) ? end.distance + 0.35f : HedgeHalf + Gap;
            var right = Room(side); var left = Room(-side); var tight = right < HedgeHalf + Gap && left < HedgeHalf + Gap; var from = -Mathf.Min(left, HedgeHalf); var to = Mathf.Min(right, HedgeHalf); if (tight) { if (right > left) to = right - Gap; else from = -left + Gap; }
            for (var x = from + 0.4f; x < to; x += 0.92f) { var i = Sow(mid + side * x, 1.1f, 0.72f); if (i < 0) continue; _all[i].Hedge = true; _all[i].Wall.transform.SetPositionAndRotation(_all[i].At, Quaternion.LookRotation(way)); }
        }
        static void End(ref Patch p) { p.On = false; p.Wall.enabled = false; if (p.Body) p.Body.gameObject.SetActive(false); if (p.Ring) p.Ring.gameObject.SetActive(false); }

        public void Tick(float now)
        {
            _ebbs = false;
            for (var i = 0; i < N; i++)
            {
                ref var p = ref _all[i]; if (!p.On) continue; var t = now - p.Falls; var loud = i % 3 == 0 || p.Wide > 1.1f; if (!p.Told && t > -WhCues.RootsWarning) { p.Told = true; if (loud) Services.Audio.PlayAt(WhCues.RootsWarn, p.At, 0.9f, Random.Range(0.94f, 1.06f)); }
                if (t < 0f) continue;
                if (!p.Out)
                {
                    p.Out = true; p.Turn = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f); p.Body.SetPositionAndRotation(p.At, p.Turn); p.Body.gameObject.SetActive(true); if (p.Ring) { p.Ring.SetPositionAndRotation(p.At, p.Lies * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)); p.Ring.gameObject.SetActive(true); } Services.Vfx.Play("boss/root_breaks", p.At, Quaternion.identity, null, p.Wide); Services.Vfx.Shake(p.At, 0.35f, 12f); if (loud) Services.Audio.PlayAt(WhCues.Roots, p.At, 1f, Random.Range(0.92f, 1.08f));
                    if (p.Hedge) { var gap = _mode.Hero.transform.position - p.At; gap.y = 0f; p.Wall.enabled = gap.magnitude > 1.05f; }      // nobody is walled in: where they stand it stays open
                    if (Under(p, _mode.Hero.transform.position, p.Hedge ? 0f : 0.25f)) _by.Hurt(BossRules.Grasp, p.At, 30f, by: ZmHarm.Roots);
                }
                var stands = p.Hedge ? HedgeStands : Stands; if (p.Hedge && t > stands) p.Wall.enabled = false; Shape(ref p, t, t - stands); if (t > Last(p, stands)) End(ref p);
            }
        }
        /// <summary>They shoot up out of the ground a little too far, shake, stand, and are drawn back down. The earth around them bursts up with them, stays, and settles at the end.</summary>
        static void Shape(ref Patch p, float t, float over)
        {
            var up = Mathf.SmoothStep(0f, 1f, t / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, over / Sinks));
            if (over > Sinks) { if (p.Body.gameObject.activeSelf) p.Body.gameObject.SetActive(false); }
            else if (!p.Ring) { var wide = p.Wide * (0.7f + 0.3f * up); p.Body.localScale = new Vector3(wide, Height * Mathf.Max(0.01f, up), wide); }
            else
            {
                var shake = Mathf.Exp(-6f * t) * Mathf.Sin(t * 42f); var wide = p.Wide * (0.86f + 0.14f * up); p.Body.localScale = new Vector3(wide, Height, wide);
                p.Body.SetPositionAndRotation(p.At + Vector3.down * ((1f - up) * (Height + 0.1f) - 0.07f * Mathf.Exp(-9f * t)), Quaternion.Euler(shake * 5f, 0f, Mathf.Exp(-6f * t) * Mathf.Cos(t * 37f) * 4f) * p.Turn);
            }
            if (p.Ring) { var high = Mathf.SmoothStep(0f, 1f, t / 0.10f) * (1f + 0.5f * Mathf.Exp(-10f * t)) * (1f - Mathf.SmoothStep(0f, 1f, (t - Last(p, t - over) + 1.5f) / 1.4f)); var w = p.Wide * Mathf.Lerp(0.75f, 1.06f, Mathf.Clamp01(t / 0.1f)); p.Ring.localScale = new Vector3(w, Mathf.Max(0.01f, high) * Mathf.Lerp(1f, p.Wide, 0.5f), w); }
        }
        /// <summary>Who jumps at the right moment is not there.</summary>
        static bool Under(in Patch p, Vector3 feet, float more) { var d = feet - p.At; var up = d.y; d.y = 0f; return d.magnitude < p.Wide + more && up is > -1f and < 0.55f; }
        public bool Threatens(Vector3 at) { for (var i = 0; i < N; i++) if (_all[i].On && !_all[i].Out && Under(_all[i], at, 0.5f)) return true; return false; }
        /// <summary>Gone at once. slain: what stands sinks back, what was still to come does not come, and the torn earth stays its time.</summary>
        public void Clear(bool slain = false)
        {
            for (var i = 0; i < N; i++) { ref var p = ref _all[i]; if (!p.On || !p.Wall) continue; if (!slain || !p.Out) { End(ref p); continue; } var stands = p.Hedge ? HedgeStands : Stands; p.Wall.enabled = false; if (Time.time - p.Falls < stands) p.Falls = Time.time - stands; _ebbs = true; }
        }
        /// <summary>He is dead and ticks them no more.</summary>
        void Update()
        {
            if (!_ebbs) return; _ebbs = false; for (var i = 0; i < N; i++) { ref var p = ref _all[i]; if (!p.On) continue; var t = Time.time - p.Falls; var stands = p.Hedge ? HedgeStands : Stands; Shape(ref p, t, t - stands); if (t > Last(p, stands)) End(ref p); else _ebbs = true; }
        }
        static float Last(in Patch p, float stands) => p.Ring ? Mathf.Max(TornFor, stands + 3f) : stands + Sinks + 0.05f;

        /// <summary>Nine bent thorns around a middle, one metre high and wide. Stands in for the model Zm/Boss_Root.</summary>
        static Mesh Tangle()
        {
            const int Thorns = 9, Rings = 7, Sides = 6; var v = new Vector3[Thorns * Rings * Sides]; var tri = new int[Thorns * (Rings - 1) * Sides * 6]; var k = 0; var n = 0; var luck = new System.Random(4); float R(float a, float b) => Mathf.Lerp(a, b, (float)luck.NextDouble());
            for (var s = 0; s < Thorns; s++)
            {
                var turn = Quaternion.Euler(0f, s * 40f + R(-14f, 14f), 0f); var foot = turn * Vector3.forward * (s == 0 ? 0f : R(0.35f, 0.85f)); var tall = R(0.55f, 1f); var bend = turn * Vector3.back * R(0.25f, 0.6f); var side = turn * Vector3.right * R(-0.25f, 0.25f); var thick = R(0.05f, 0.095f); var first = n;
                for (var r = 0; r < Rings; r++) { var t = r / (Rings - 1f); var mid = foot + Vector3.up * (tall * t - 0.08f) + bend * (t * t) + side * Mathf.Sin(t * Mathf.PI); for (var q = 0; q < Sides; q++) { var a = q * Mathf.PI * 2f / Sides + r * 0.35f; v[n++] = mid + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (thick * (1f - 0.96f * t) * (1f + 0.25f * Mathf.Sin(r * 2.3f + s))); } }
                for (var r = 0; r < Rings - 1; r++) for (var q = 0; q < Sides; q++) { var a = first + r * Sides + q; var b = first + r * Sides + (q + 1) % Sides; tri[k++] = a; tri[k++] = a + Sides; tri[k++] = b; tri[k++] = b; tri[k++] = a + Sides; tri[k++] = b + Sides; }
            }
            var m = new Mesh { name = "Roots", vertices = v, triangles = tri }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
    }
}
