using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>Spent casings, and the links a belt falls apart into. Simple flight with a ray per step instead of rigidbodies: cheap, and they always come to rest. All links together are one mesh and one draw call; only those in flight are written again.</summary>
    public class FxShells
    {
        struct Piece { public Vector3 P, V, Spin; public Quaternion R; public float Born, Scale; public int Bounces; public bool Live, Resting, Big, Quiet; }
        [StructLayout(LayoutKind.Sequential)] struct Vertex { public Vector3 P, N; }
        struct Body { public Transform T; public GameObject G; public MeshFilter F; public MeshRenderer R; }

        const float Life = 9f; const int MaxLinks = 32;
        const MeshUpdateFlags Quietly = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
        readonly Piece[] _s, _links = new Piece[MaxLinks]; readonly Body[] _b; int _next, _live, _nextLink, _liveLinks;
        readonly Vertex[] _link; readonly Mesh _mesh; readonly NativeArray<Vertex> _v; readonly MeshRenderer _all; readonly Material _dark;

        public FxShells(int count, Transform root, Material metal)
        {
            _s = new Piece[count]; _b = new Body[count];
            for (var i = 0; i < count; i++) { var g = new GameObject("Shell", typeof(MeshFilter), typeof(MeshRenderer)) { layer = Layers.Debris }; g.transform.SetParent(root, false); g.SetActive(false); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; _b[i] = new Body { G = g, T = g.transform, F = g.GetComponent<MeshFilter>(), R = r }; }
            if (!metal) return;
            _link = Shape(out var idx); var n = _link.Length; var all = new int[idx.Length * MaxLinks]; for (var i = 0; i < all.Length; i++) all[i] = idx[i % idx.Length] + i / idx.Length * n;
            _v = new NativeArray<Vertex>(n * MaxLinks, Allocator.Persistent); _mesh = new Mesh { name = "Links" }; _mesh.MarkDynamic(); _mesh.SetVertexBufferParams(_v.Length, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal)); _mesh.SetVertexBufferData(_v, 0, 0, _v.Length, 0, Quietly); _mesh.SetIndices(all, MeshTopology.Triangles, 0, false); _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            _dark = new Material(metal) { name = "Link", color = new Color(0.07f, 0.07f, 0.075f) }; _dark.SetFloat("_Smoothness", 0.5f); var o = new GameObject("Links", typeof(MeshFilter), typeof(MeshRenderer)) { layer = Layers.Debris }; o.transform.SetParent(root, false); o.GetComponent<MeshFilter>().sharedMesh = _mesh; _all = o.GetComponent<MeshRenderer>(); _all.sharedMaterial = _dark; _all.shadowCastingMode = ShadowCastingMode.Off; _all.enabled = false;
        }
        public void Dispose() { if (_v.IsCreated) _v.Dispose(); if (_mesh) Object.Destroy(_mesh); if (_dark) Object.Destroy(_dark); }

        /// <summary>One link of a belt: a wide clip and a narrow one beside it, open rings of sheet steel. Four faces round the sheet: outside, inside and the two edges.</summary>
        static Vertex[] Shape(out int[] idx)
        {
            const int cuts = 5; var v = new Vertex[2 * 4 * 2 * (cuts + 1)]; var t = new int[2 * 4 * cuts * 6]; int a = 0, b = 0;
            for (var clip = 0; clip < 2; clip++) for (var face = 0; face < 4; face++)
            {
                float x = clip * 0.0128f, half = clip == 0 ? 0.0058f : 0.0028f, turn = clip == 0 ? 0f : Mathf.PI; const float wide = 0.0066f, thin = 0.0053f; var from = a;
                for (var c = 0; c <= cuts; c++)
                {
                    var w = turn + Mathf.Lerp(-2.2f, 2.2f, c / (float)cuts); var n = new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0f); var z = Vector3.forward * half; var at = new Vector3(x, 0f, 0f); Vector3 p = at + n * wide, q = at + n * thin;
                    var (one, two, way) = face switch { 0 => (p - z, p + z, n), 1 => (q + z, q - z, -n), 2 => (p + z, q + z, Vector3.forward), _ => (q - z, p - z, Vector3.back) }; v[a++] = new Vertex { P = one, N = way }; v[a++] = new Vertex { P = two, N = way };
                }
                for (var c = 0; c < cuts; c++) { var q = from + c * 2; t[b++] = q; t[b++] = q + 2; t[b++] = q + 1; t[b++] = q + 1; t[b++] = q + 2; t[b++] = q + 3; }
            }
            idx = t; return v;
        }

        static Piece New(Vector3 p, Quaternion r, Vector3 v, float scale) => new() { P = p, R = r, V = v, Scale = scale, Live = true, Born = Time.time, Spin = new Vector3(Random.Range(-900f, 900f), Random.Range(-300f, 300f), Random.Range(-1400f, 1400f)) };
        public void Add(in VfxLibrary.ShellKind kind, Vector3 p, Quaternion r, Vector3 v, float scale)
        {
            ref var s = ref _s[_next]; ref var b = ref _b[_next]; _next = (_next + 1) % _s.Length; if (!s.Live) _live++; s = New(p, r, v, scale); s.Big = kind.shotgun;
            b.F.sharedMesh = kind.mesh; b.R.sharedMaterial = kind.material; b.T.SetPositionAndRotation(p, r); b.T.localScale = Vector3.one * scale; b.G.SetActive(true);
        }
        public void AddLink(Vector3 p, Quaternion r, Vector3 v) { if (!_all) return; ref var s = ref _links[_nextLink]; if (!s.Live) _liveLinks++; s = New(p, r, v, 1f); s.Quiet = _nextLink % 3 != 0; Write(_nextLink); _nextLink = (_nextLink + 1) % MaxLinks; _all.enabled = true; }

        /// <summary>Another scene: nothing lies about any more.</summary>
        public void Clear()
        {
            for (var i = 0; i < _s.Length; i++) { _s[i].Live = false; if (_b[i].G) _b[i].G.SetActive(false); } _live = 0; if (!_all) return;
            for (var i = 0; i < MaxLinks; i++) { ref var s = ref _links[i]; if (!s.Live) continue; s.Live = false; s.Scale = 0f; Write(i); } _liveLinks = 0; _all.enabled = false;
        }

        public void Tick(float dt)
        {
            for (var i = 0; _live > 0 && i < _s.Length; i++)
            {
                ref var s = ref _s[i]; if (!s.Live) continue; ref var b = ref _b[i]; var age = Time.time - s.Born;
                if (age > Life) { s.Live = false; _live--; b.G.SetActive(false); continue; }
                if (age > Life - 0.5f) b.T.localScale = Vector3.one * (s.Scale * (Life - age) * 2f);
                if (s.Resting) continue; Fly(ref s, dt); b.T.SetPositionAndRotation(s.P, s.R);
            }
            if (_liveLinks == 0) return; var view = Local.View; if (view) _all.probeAnchor = view.transform;
            for (var i = 0; i < MaxLinks; i++)
            {
                ref var s = ref _links[i]; if (!s.Live) continue; var age = Time.time - s.Born; if (age > Life) { s.Live = false; _liveLinks--; }
                var going = age > Life - 0.5f; if (going) s.Scale = Mathf.Max(0f, (Life - age) * 2f); if (s.Resting && !going) continue; if (!s.Resting) Fly(ref s, dt); Write(i);
            }
            _all.enabled = _liveLinks > 0;
        }

        static void Fly(ref Piece s, float dt)
        {
            s.V += Physics.gravity * dt; var step = s.V * dt; var d = step.magnitude;
            if (d > 1e-5f && Physics.Raycast(s.P, step / d, out var h, d + 0.012f, 1 << Layers.Default, QueryTriggerInteraction.Ignore))
            {
                s.P = h.point + h.normal * 0.008f; var hit = Mathf.Abs(Vector3.Dot(s.V, h.normal)); s.V = Vector3.Reflect(s.V, h.normal) * 0.36f + new Vector3(Random.Range(-.25f, .25f), 0, Random.Range(-.25f, .25f)); s.Spin *= 0.55f;
                if (s.Bounces++ == 0 && !s.Quiet) Services.Audio.PlayAt(s.Big ? Cues.ShellDropShotgun : Cues.ShellDrop, s.P, Mathf.Clamp01(hit * 0.15f), Random.Range(0.92f, 1.08f));
                if (s.Bounces > 5 || s.V.sqrMagnitude < 0.12f && h.normal.y > 0.6f) { s.Resting = true; s.R = Quaternion.LookRotation(Vector3.ProjectOnPlane(s.R * Vector3.forward, h.normal).normalized + h.normal * 0.001f, h.normal); return; }
            }
            else s.P += step;
            s.R *= Quaternion.Euler(s.Spin * dt);
        }
        void Write(int i)
        {
            ref var s = ref _links[i]; var n = _link.Length; var v = _v; var x = s.R * Vector3.right; var y = s.R * Vector3.up; var z = s.R * Vector3.forward;
            for (var k = 0; k < n; k++) { ref var a = ref _link[k]; v[i * n + k] = new Vertex { P = s.P + (x * a.P.x + y * a.P.y + z * a.P.z) * s.Scale, N = x * a.N.x + y * a.N.y + z * a.N.z }; }
            _mesh.SetVertexBufferData(_v, i * n, i * n, n, 0, Quietly);
        }
    }
}
