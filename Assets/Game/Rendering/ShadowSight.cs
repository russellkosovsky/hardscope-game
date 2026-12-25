using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>
    /// A thing throws its shadow only while it, or the place its shadow falls on, can be seen. The baked occlusion hides what stands behind walls, but the shadow maps do not know where a shadow ends: a suitcase upstairs was drawn for the moon because its shadow would reach the hall if there were no floor.
    /// Worked out in the first second of a map, a little in every picture: from each thing rays follow the light (moon, and every lamp with a shadow in reach) to the first wall or floor, and mark the air on their way in cells. A cell is one ball for the engine to look for. LampSight brings this along, so a map has it only when its builder asked for that.
    /// Whatever is large (walls, floors), moves, or belongs to the game (doors, machines, the secret) always throws its shadow, and so does everything while it is being worked out, for the first moment after a cut, and for every other camera than the player's.
    /// </summary>
    public class ShadowSight : MonoBehaviour
    {
        /// <summary>Everything throws its shadow: for measurements and comparisons.</summary>
        public static bool Off;
        /// <summary>The camera that draws, when that is not Local.View (measurements draw by hand).</summary>
        public static Camera Eye;
        const float Linger = 0.4f, Large = 7f, Piece = 0.9f, Cell = 1.5f, Reach = 60f; const int Hits = 8, Batch = 240;
        class Thing { public Renderer[] R; public ShadowCastingMode[] Kind; public Bounds B; public int Seen; public float Until; public bool On = true; }
        struct Beam { public int Thing; public Vector3 At, Way; public Vector3 Half; public float Back, Far, Wider; }
        class Spot { public Vector3 Sum; public int N; public readonly List<Vector4> Points = new(); public readonly HashSet<int> Of = new(); }
        readonly List<Thing> _things = new(); readonly List<(Light l, Vector3 at, float range)> _lamps = new(); readonly HashSet<Collider> _solid = new(); readonly List<Light> _casting = new();
        BoundingSphere[] _balls; int[][] _of; CullingGroup _group; Camera _view; bool _all = true, _others; Vector3 _sun; float _look; int _drawn = -9; NativeArray<RaycastCommand> _ask; NativeArray<RaycastHit> _got; JobHandle _job;
        public int Count => _things.Count; public int Balls => _balls?.Length ?? 0; public int Throwing { get { var n = 0; foreach (var t in _things) if (t.On || _all) n++; return n; } }
        /// <summary>Worked out and at work; what that took of the main thread, in milliseconds, all together and in the longest picture.</summary>
        public bool Ready => _balls != null; public float Took { get; private set; } public float Longest { get; private set; }

        /// <summary>Before ShadowBudget takes the shadows of all lamps into its own hands.</summary>
        void Awake() { foreach (var l in transform.root.GetComponentsInChildren<Light>(true)) if (l.type is LightType.Point or LightType.Spot && l.shadows != LightShadows.None && l.bakingOutput.lightmapBakeType != LightmapBakeType.Baked) _lamps.Add((l, l.transform.position, l.range)); }
        void OnEnable() { GraphicsApplier.Rooms = true; RenderPipelineManager.beginCameraRendering += Before; RenderPipelineManager.endCameraRendering += After; if (_things.Count > 0) StartCoroutine(Trace()); }
        void OnDisable() { GraphicsApplier.Rooms = false; RenderPipelineManager.beginCameraRendering -= Before; RenderPipelineManager.endCameraRendering -= After; StopAllCoroutines(); Rest(); }
        void Start()
        {
            var root = transform.root; var taken = new HashSet<Renderer>(); var moves = new Dictionary<Transform, bool>();
            foreach (var g in root.GetComponentsInChildren<LODGroup>()) { var all = g.GetLODs().SelectMany(l => l.renderers).Where(r => r).ToArray(); Solid(g, all); Add(all); }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) { Solid(r, new Renderer[] { r }); Add(new Renderer[] { r }); } StartCoroutine(Trace());

            bool Moves(Transform t)
            {
                if (!t || t == root) return false; if (moves.TryGetValue(t, out var yes)) return yes;
                yes = t.TryGetComponent<MapMarker>(out _) || t.TryGetComponent<LampFlicker>(out _) || t.TryGetComponent<Animator>(out _) || t.TryGetComponent<Rigidbody>(out _) || t.name.StartsWith("P_Dread") || Moves(t.parent); moves[t] = yes; return yes;
            }
            // What stops light: walls, floors, large solid furniture. Whatever moves, throws no shadow of its own or lets light through does not count, so a shadow may be thought longer than it is, never shorter.
            void Solid(Component of, Renderer[] all)
            {
                if (all.Length == 0 || Moves(of.transform) || !all.All(r => r is MeshRenderer && r.enabled && r.shadowCastingMode is ShadowCastingMode.On or ShadowCastingMode.TwoSided && r.sharedMaterials.All(m => m && m.renderQueue < 2450))) return; var b = all[0].bounds; if (b.size.magnitude < 2.5f) return;
                foreach (var r in all) foreach (var c in r.GetComponents<Collider>()) if (c is MeshCollider { convex: false } or TerrainCollider || c is BoxCollider && Boxy(r)) _solid.Add(c);
            }
            bool Boxy(Renderer r) => r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.vertexCount <= 24;
            void Add(Renderer[] all)
            {
                all = all.Where(r => r is MeshRenderer && r.enabled && r.shadowCastingMode is ShadowCastingMode.On or ShadowCastingMode.TwoSided && taken.Add(r)).ToArray(); if (all.Length == 0 || Moves(all[0].transform)) return;
                var b = all[0].bounds; foreach (var r in all) b.Encapsulate(r.bounds); if (b.size.magnitude > Large) return; _things.Add(new Thing { R = all, Kind = all.Select(r => r.shadowCastingMode).ToArray(), B = b });
            }
        }

        /// <summary>Everything throws, nobody watches.</summary>
        void Rest() { _group?.Dispose(); _group = null; _view = null; All(true); if (!_ask.IsCreated) return; _job.Complete(); _ask.Dispose(); _got.Dispose(); }

        /// <summary>Works for at most so long in one picture.</summary>
        const float Slice = 4; readonly System.Diagnostics.Stopwatch _clock = new(); bool Enough => _clock.Elapsed.TotalMilliseconds > Slice;
        IEnumerator Trace() { Took = Longest = 0; var work = Work(); while (true) { _clock.Restart(); var more = work.MoveNext(); var ms = (float)_clock.Elapsed.TotalMilliseconds; Took += ms; Longest = Mathf.Max(Longest, ms); if (!more) yield break; yield return null; } }
        IEnumerator Work()
        {
            Rest(); _balls = null; var sun = RenderSettings.sun; _sun = sun ? sun.transform.forward : Vector3.zero; var beams = new List<Beam>(); var spots = new Dictionary<Vector3Int, Spot>();
            for (var i = 0; i < _things.Count; i++)
            {
                var b = _things[i].B; var n = Vector3Int.Max(Vector3Int.one, Vector3Int.CeilToInt(b.size / Piece)); var size = new Vector3(b.size.x / n.x, b.size.y / n.y, b.size.z / n.z); var half = size / 2; var r = half.magnitude;
                for (var x = 0; x < n.x; x++) for (var y = 0; y < n.y; y++) for (var z = 0; z < n.z; z++)
                {
                    var at = b.min + Vector3.Scale(size, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f)); Mark(at, r + 0.2f, i); if (sun && sun.shadows != LightShadows.None) beams.Add(new Beam { Thing = i, At = at, Way = _sun, Half = half, Back = Reach, Far = Reach });
                    // The shadow of a lamp grows with the way. What stands right at the lamp darkens everything around it.
                    foreach (var (l, from, range) in _lamps) { if (!l) continue; var d = at - from; var far = range - d.magnitude; if (far < -r) continue; if (d.magnitude < r + 0.25f) Mark(from, range, i); else beams.Add(new Beam { Thing = i, At = at, Way = d.normalized, Half = half, Back = d.magnitude, Far = Mathf.Max(0.1f, far), Wider = r / d.magnitude }); }
                }
                if (Enough) yield return null;
            }
            // Rays from each piece of a thing, from four corners and the middle: first back to the light, for what stands in the shade of a wall all over has no shadow of its own, then on to where the light ends. The furthest one counts.
            _ask = new NativeArray<RaycastCommand>(Batch * 5, Allocator.Persistent); _got = new NativeArray<RaycastHit>(Batch * 5 * Hits, Allocator.Persistent); var how = new QueryParameters(1 << Layers.Default, false, QueryTriggerInteraction.Ignore, false); var lit = new List<Beam>(beams.Count);
            for (var turn = 0; turn < 2; turn++)
            {
                var all = turn == 0 ? beams : lit; for (var from = 0; from < all.Count; from += Batch)
                {
                    for (var i = 0; i < Batch; i++) for (var k = 0; k < 5; k++)
                        {
                            if (from + i >= all.Count) { _ask[i * 5 + k] = new RaycastCommand(Vector3.zero, Vector3.up, how, 0.001f); continue; } var b = all[from + i];
                            _ask[i * 5 + k] = new RaycastCommand(b.At + (k == 4 ? Vector3.zero : Vector3.Scale(b.Half, new Vector3((k & 1) * 1.8f - 0.9f, (k & 2) * 0.9f - 0.9f, k is 0 or 3 ? 0.9f : -0.9f))), turn == 0 ? -b.Way : b.Way, how, turn == 0 ? b.Back : b.Far);
                        }
                    _job = RaycastCommand.ScheduleBatch(_ask, _got, 32, Hits); yield return null; _job.Complete();
                    for (var i = 0; i < Batch && from + i < all.Count; i++)
                    {
                        var b = all[from + i]; var most = 0f; for (var k = 0; k < 5; k++) { var way = turn == 0 ? b.Back : b.Far; for (var h = 0; h < Hits; h++) { var hit = _got[(i * 5 + k) * Hits + h]; var c = hit.collider; if (!c) break; if (hit.distance < way && _solid.Contains(c) && !Mine(_things[b.Thing], c)) way = hit.distance; } most = Mathf.Max(most, way); }
                        if (turn == 0) { if (most > b.Back - 0.1f) lit.Add(b); continue; } var r = b.Half.magnitude; for (var w = 0f; w < most;) { w = Mathf.Min(most, w + 0.7f); Mark(b.At + b.Way * w, r + b.Wider * w + 0.2f, b.Thing); }
                    }
                }
            }
            _ask.Dispose(); _got.Dispose();
            var balls = new List<BoundingSphere>(spots.Count); var of = new List<int[]>(spots.Count); foreach (var s in spots.Values) { var m = s.Sum / s.N; var r = 0f; foreach (var p in s.Points) r = Mathf.Max(r, Vector3.Distance(p, m) + p.w); balls.Add(new BoundingSphere(m, r)); of.Add(s.Of.ToArray()); if (Enough) yield return null; }
            _of = of.ToArray(); _balls = balls.ToArray();

            void Mark(Vector3 p, float r, int i) { var c = Vector3Int.FloorToInt(p / Cell); if (!spots.TryGetValue(c, out var s)) spots[c] = s = new Spot(); s.Sum += p; s.N++; s.Points.Add(new Vector4(p.x, p.y, p.z, r)); s.Of.Add(i); }
            static bool Mine(Thing t, Collider c) { foreach (var r in t.R) if (r && c.transform == r.transform) return true; return false; }
        }

        void Changed(CullingGroupEvent e) { if (e.isVisible == e.wasVisible) return; foreach (var i in _of[e.index]) { var t = _things[i]; t.Seen += e.isVisible ? 1 : -1; if (t.Seen == 0) t.Until = Time.unscaledTime + Linger; else Set(t, true); } }

        void LateUpdate()
        {
            if (_balls == null || _balls.Length == 0) return; var sun = RenderSettings.sun; if (sun && _sun != Vector3.zero && Vector3.Angle(sun.transform.forward, _sun) > 0.3f) { StopAllCoroutines(); StartCoroutine(Trace()); return; }
            if (Off) { if (_view) Rest(); return; } var view = Eye ? Eye : Local.View; if (!view) return; var now = Time.unscaledTime;
            if (view != _view) { Rest(); _view = view; foreach (var t in _things) { t.Seen = 0; t.On = true; t.Until = now + Linger; } _group = new CullingGroup { onStateChanged = Changed, targetCamera = view }; _group.SetBoundingSpheres(_balls); _group.SetBoundingSphereCount(_balls.Length); }
            // A lamp nobody knew of when the map was loaded, or one that hangs elsewhere now: whatever stands in its light throws its shadow.
            if (now > _look) { _look = now + 0.2f; ShadowBudget.Casting(_casting); foreach (var l in _casting) if (!Known(l)) { var p = l.transform.position; var r = l.range * l.range; foreach (var t in _things) if (t.B.SqrDistance(p) < r) { t.Until = now + 0.5f; Set(t, true); } } }
            if (Time.frameCount - _drawn > 2) return; // nobody has looked
            foreach (var t in _things) if (t.On && t.Seen == 0 && now > t.Until) Set(t, false); else if (!t.On && t.Seen > 0) Set(t, true); All(false);
        }
        bool Known(Light l) { foreach (var (k, at, range) in _lamps) if (k == l) return (l.transform.position - at).sqrMagnitude < 0.04f && l.range < range + 0.1f; return false; }

        /// <summary>Everything throws, whatever can be seen; false: back to how it was.</summary>
        void All(bool on) { if (on == _all) return; _all = on; foreach (var t in _things) if (!t.On) Show(t, on); }
        void Set(Thing t, bool on) { if (t.On == on) return; t.On = on; if (!_all) Show(t, on); }
        static void Show(Thing t, bool on) { for (var i = 0; i < t.R.Length; i++) if (t.R[i]) t.R[i].shadowCastingMode = on ? t.Kind[i] : ShadowCastingMode.Off; }

        /// <summary>A film camera, a mirror, a picture on a wall, a comparison in a test: they look at what the player does not see.</summary>
        void Before(ScriptableRenderContext c, Camera cam) { if (cam == _view) _drawn = Time.frameCount; if (_all || !_view || cam == _view || (cam.cullingMask & 1) == 0) return; _others = true; All(true); }
        void After(ScriptableRenderContext c, Camera cam) { if (!_others || cam == _view) return; _others = false; All(false); }
        /// <summary>The things that throw no shadow just now.</summary>
        public IEnumerable<(Renderer r, Bounds b)> Resting() { foreach (var t in _things) if (!t.On && t.R[0]) yield return (t.R[0], t.B); }
        /// <summary>For comparisons: the very same moment with every shadow, and back.</summary>
        public void Compare(bool all) { if (_view) All(all); }
    }
}
