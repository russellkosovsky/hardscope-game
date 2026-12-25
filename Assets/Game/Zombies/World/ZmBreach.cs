using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The spot where one of the dead comes up, as the ground there allows it: soft ground and paving break open and leave loose earth with the stones thrown aside, floor boards splinter upward round a hole, and in a concrete floor lies the lid of a shaft that he pushes away.
    /// Opens once and stays open for the rest of the night. Only to look at: nobody stumbles over it.
    /// </summary>
    public sealed class ZmBreach : MonoBehaviour
    {
        enum Kind { Earth, Paving, Boards, Lid }
        /// <summary>One loose piece: where it lay, where it ends up, when it is pushed.</summary>
        struct Piece { public int First, Count; public Vector3 From, To; public Quaternion FromTurn, ToTurn; public float At, Time, Toss; }
        const float Opening = 1.5f;
        /// <summary>What the dust and the noise are made of.</summary>
        public SurfaceType Through { get; private set; }

        readonly List<Vector3> _shape = new(); readonly List<int>[] _faces = { new(), new() }; readonly List<Piece> _pieces = new(); Vector3[] _points; Mesh _mesh; MeshRenderer _seen; Kind _kind; float _start = -1f; int _soil;

        public static ZmBreach Create(Vector3 at, Transform parent)
        {
            if (!Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var h, 4f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) return null;
            var ground = Surface.Of(h.collider); var b = new GameObject("Breach").AddComponent<ZmBreach>(); b.transform.SetParent(parent, false); b.transform.SetPositionAndRotation(h.point, Quaternion.Euler(0, at.x * 57f + at.z * 31f, 0));
            b._kind = ground is SurfaceType.Dirt or SurfaceType.Grass or SurfaceType.Sand or SurfaceType.Gravel ? Kind.Earth : ground == SurfaceType.Wood ? Kind.Boards : MapInfo.Current && MapInfo.Current.IsIndoor(h.point + Vector3.up) ? Kind.Lid : Kind.Paving; b.Through = b._kind switch { Kind.Boards => SurfaceType.Wood, Kind.Lid => SurfaceType.Concrete, _ => SurfaceType.Dirt }; b.Build(new System.Random((int)(at.x * 13f + at.z * 71f))); return b;
        }

        public void Open()
        {
            if (_start >= 0f) return; _start = Time.time; _seen.enabled = true; enabled = true; var p = transform.position;
            if (_kind == Kind.Boards) { Services.Audio.PlayAt(Cues.ZmBoardBreak, p, 1f, 0.8f); Services.Vfx.Play("zm/board", p, Quaternion.LookRotation(Vector3.up)); } else if (_kind == Kind.Lid) { Services.Audio.PlayImpact(SurfaceType.Metal, p); Services.Audio.PlayAt(Cues.ZmBruteStep, p, 0.6f, 1.5f); }
        }

        void Build(System.Random r)
        {
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a); Material skin, under;
            if (_kind is Kind.Earth or Kind.Paving)
            {
                skin = Matt(new Color(0.15f, 0.135f, 0.118f), 0.3f); under = Matt(new Color(0.075f, 0.058f, 0.045f), 0.1f); Soil(r);
                for (var i = 0; i < 34; i++)
                {
                    // Paving: the stones over him go first and furthest, those at the edge only tip. Earth: clods.
                    var stone = _kind == Kind.Paving && i < 18; var a = i * 2.39996f + R(-0.2f, 0.2f); var d = stone ? 0.09f + 0.4f * Mathf.Sqrt(i / 18f) : R(0.15f, 0.45f); var size = stone ? new Vector3(R(0.1f, 0.18f), R(0.06f, 0.09f), R(0.08f, 0.13f)) : Vector3.one * R(0.025f, 0.08f); var way = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var far = stone ? d + Mathf.Lerp(0.42f, 0.04f, d / 0.5f) * R(0.55f, 1.5f) : d + R(0.05f, 0.5f);
                    Add(stone ? 0 : 1, size, r, way * d + Vector3.down * (size.y * (stone ? 0.52f : 1.2f)), Quaternion.Euler(0, R(0f, 360f), 0), way * far + Vector3.up * (size.y * R(0.1f, 0.34f) + Mathf.Max(0f, 0.08f - Mathf.Abs(far - 0.36f) * 0.3f)), Quaternion.Euler(R(-38f, 38f), R(0f, 360f), R(-38f, 38f)), R(0f, 1f) * (0.3f + d), R(0.35f, 0.5f), stone ? R(0.06f, 0.2f) * (1f - d) : R(0.1f, 0.35f));
                }
            }
            else if (_kind == Kind.Boards)
            {
                var plank = ZmArt.Find("Plank_1"); skin = plank ? plank.GetComponentInChildren<Renderer>().sharedMaterial : Matt(new Color(0.16f, 0.1f, 0.06f), 0.3f); under = Matt(Color.black, 0f); Hole(r, 0.36f);
                for (var i = 0; i < 12; i++)
                {
                    // Broken off over the hole, bent upward where they still hold. Two lie beside it.
                    var end = i % 2 == 0 ? 1f : -1f; var x = (i / 2 - 2.5f) * 0.135f; var loose = i is 5 or 8; var length = R(0.26f, 0.44f); var edge = 0.24f + 0.12f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / 0.16f)); var tilt = Mathf.Lerp(52f, 14f, Mathf.Abs(x) / 0.4f) * R(0.8f, 1.2f); var up = Quaternion.Euler(tilt * end, 0, R(-7f, 7f)); var from = new Vector3(x, -0.012f, end * edge * 0.5f); var hinge = new Vector3(x, 0f, end * (edge + 0.06f));
                    if (loose) Add(0, new Vector3(0.125f, 0.022f, length), r, from, Quaternion.identity, new Vector3(x * 1.2f + end * 0.5f, 0.02f, end * R(0.45f, 0.62f)), Quaternion.Euler(R(-3f, 3f), R(30f, 140f), R(-4f, 4f)), 0.05f, 0.55f, 0.45f, true); else Add(0, new Vector3(0.125f, 0.022f, length), r, from, Quaternion.identity, hinge + up * new Vector3(0, 0.012f, -end * length * 0.5f), up, R(0f, 0.5f), 0.16f, 0f, true);
                }
            }
            else
            {
                skin = Matt(new Color(0.1f, 0.098f, 0.095f), 0.5f); under = Matt(Color.black, 0f); Hole(r, 0.34f, true); Rim(0.33f, 0.4f, 0.018f); var first = _shape.Count; Disc(0.325f, 0.035f); for (var i = -2; i < 3; i++) for (var k = 0; k < 2; k++) Bar(i * 0.105f, k == 1, Mathf.Sqrt(0.075f - i * i * 0.011f));
                _pieces.Add(new Piece { First = first, Count = _shape.Count - first, From = Vector3.down * 0.012f, FromTurn = Quaternion.identity, To = new Vector3(0.52f, 0.022f, 0.12f), ToTurn = Quaternion.Euler(0, 38f, 4.5f), At = 0.12f, Time = 0.75f, Toss = 0.16f });
            }
            _points = _shape.ToArray(); _mesh = new Mesh { name = "Breach" }; _mesh.subMeshCount = 2; Move(0f); _mesh.SetTriangles(_faces[0], 0); _mesh.SetTriangles(_faces[1], 1); if (_kind == Kind.Boards) _mesh.SetUVs(0, _uv); _mesh.RecalculateNormals(); if (_kind == Kind.Boards) _mesh.RecalculateTangents(); _mesh.bounds = new Bounds(Vector3.zero, new Vector3(2.4f, 1.4f, 2.4f)); gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh; _seen = gameObject.AddComponent<MeshRenderer>(); _seen.sharedMaterials = new[] { skin, under }; _seen.enabled = _kind == Kind.Lid; enabled = false;
        }
        static Material Matt(Color c, float shine) { var m = ZmArt.Tinted(c); m.SetFloat("_Smoothness", shine); return m; }

        // ---- shapes
        readonly List<Vector2> _uv = new();
        int Point(Vector3 p, Vector2 uv = default) { _shape.Add(p); _uv.Add(uv); return _shape.Count - 1; }
        void Quad(int skin, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0 = 0f, float u1 = 0f, float v0 = 0f, float v1 = 0f) { var i = Point(a, new Vector2(u0, v0)); Point(b, new Vector2(u0, v1)); Point(c, new Vector2(u1, v1)); Point(d, new Vector2(u1, v0)); _faces[skin].AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }

        /// <summary>A stone (its top drawn in), a clod or a piece of board, with its middle at zero.</summary>
        void Add(int skin, Vector3 size, System.Random r, Vector3 from, Quaternion fromTurn, Vector3 to, Quaternion toTurn, float at, float time, float toss, bool board = false)
        {
            float J(float k) => 1f + ((float)r.NextDouble() - 0.5f) * k; var first = _shape.Count; var h = size * 0.5f; var draw = board ? 1f : 0.62f + 0.2f * (float)r.NextDouble(); var c = new Vector3[8];
            for (var i = 0; i < 8; i++) { var top = i >= 4; var x = (i & 3) is 1 or 2 ? h.x : -h.x; var z = (i & 3) >= 2 ? h.z : -h.z; c[i] = new Vector3(x * (top ? draw : 1f) * J(board ? 0.04f : 0.42f), (top ? h.y : -h.y) * (board ? 1f : J(0.4f)), z * (top ? draw : 1f) * J(board ? 0.5f : 0.42f)); }
            var u = (float)r.NextDouble() * 0.6f; Quad(skin, c[4], c[7], c[6], c[5], u, u + 0.24f, 0.1f, 0.8f); Quad(skin, c[1], c[2], c[3], c[0], u, u + 0.24f, 0.1f, 0.8f); for (var i = 0; i < 4; i++) { var n = (i + 1) & 3; Quad(skin, c[i], c[i + 4], c[n + 4], c[n], u, u + 0.24f, 0.1f, 0.14f); }
            _pieces.Add(new Piece { First = first, Count = _shape.Count - first, From = from, FromTurn = fromTurn, To = to, ToTurn = toTurn, At = at, Time = time, Toss = toss });
        }

        /// <summary>Loose earth: a low rim round a hollow.</summary>
        void Soil(System.Random r)
        {
            const int n = 32; var ring = new[] { (0f, -0.01f), (0.17f, 0.012f), (0.31f, 0.075f), (0.44f, 0.05f), (0.57f, 0.02f), (0.72f, -0.02f) };
            for (var k = 0; k < ring.Length; k++) for (var i = 0; i < n; i++) { var a = i * Mathf.PI * 2f / n; var d = ring[k].Item1 * (1f + (k > 3 ? 0.4f : 0.2f) * ((float)r.NextDouble() - 0.5f)); Point(new Vector3(Mathf.Sin(a) * d, ring[k].Item2 * (0.6f + 0.9f * (float)r.NextDouble()), Mathf.Cos(a) * d)); }
            for (var k = 0; k + 1 < ring.Length; k++) for (var i = 0; i < n; i++) { var a = k * n + i; var b = k * n + (i + 1) % n; _faces[1].AddRange(new[] { a, a + n, b + n, a, b + n, b }); } _soil = _shape.Count;
        }
        void Hole(System.Random r, float radius, bool round = false) { const int n = 14; var m = Point(Vector3.up * 0.005f); for (var i = 0; i < n; i++) { var a = i * Mathf.PI * 2f / n; var d = radius * (round ? 1f : 0.82f + 0.36f * (float)r.NextDouble()); Point(new Vector3(Mathf.Sin(a) * d, 0.005f, Mathf.Cos(a) * d)); } for (var i = 0; i < n; i++) _faces[1].AddRange(new[] { m, m + 1 + i, m + 1 + (i + 1) % n }); }
        void Rim(float inner, float outer, float high) { const int n = 28; for (var i = 0; i < n; i++) { Vector3 P(int k, float d, float y) { var a = k * Mathf.PI * 2f / n; return new Vector3(Mathf.Sin(a) * d, y, Mathf.Cos(a) * d); } Quad(0, P(i, inner, high), P(i, outer, high * 0.7f), P(i + 1, outer, high * 0.7f), P(i + 1, inner, high)); Quad(0, P(i, outer, high * 0.7f), P(i, outer + 0.01f, 0f), P(i + 1, outer + 0.01f, 0f), P(i + 1, outer, high * 0.7f)); Quad(0, P(i, inner, 0f), P(i, inner, high), P(i + 1, inner, high), P(i + 1, inner, 0f)); } }
        void Disc(float radius, float thick) { const int n = 28; Vector3 P(int k, float d, float y) { var a = k * Mathf.PI * 2f / n; return new Vector3(Mathf.Sin(a) * d, y, Mathf.Cos(a) * d); } for (var i = 0; i < n; i++) { Quad(0, P(i, 0, thick), P(i, radius, thick), P(i + 1, radius, thick), P(i, 0, thick)); Quad(0, P(i, radius, thick), P(i, radius, 0), P(i + 1, radius, 0), P(i + 1, radius, thick)); } }
        void Bar(float across, bool turned, float half) { const float w = 0.012f, y0 = 0.035f, y1 = 0.043f; Vector3 T(float x, float y, float z) => turned ? new Vector3(z, y, -x) : new Vector3(x, y, z); Quad(0, T(across - w, y1, -half), T(across - w, y1, half), T(across + w, y1, half), T(across + w, y1, -half)); Quad(0, T(across - w - 0.004f, y0, -half), T(across - w - 0.004f, y0, half), T(across - w, y1, half), T(across - w, y1, -half)); Quad(0, T(across + w, y1, -half), T(across + w, y1, half), T(across + w + 0.004f, y0, half), T(across + w + 0.004f, y0, -half)); }

        /// <summary>Every piece where it is this long after the first push.</summary>
        void Move(float t)
        {
            var heap = Mathf.SmoothStep(0f, 1f, t / 1.1f); for (var i = 0; i < _soil; i++) { var p = _shape[i]; p.y = Mathf.Lerp(-0.06f, p.y, heap); _points[i] = p; }
            foreach (var p in _pieces)
            {
                var u = Mathf.Clamp01((t - p.At) / p.Time); var e = 1f - (1f - u) * (1f - u); var q = Quaternion.Slerp(p.FromTurn, p.ToTurn, e); var at = Vector3.Lerp(p.From, p.To, e) + Vector3.up * (p.Toss * 4f * u * (1f - u)); for (var i = p.First; i < p.First + p.Count; i++) _points[i] = at + q * _shape[i];
            }
            _mesh.SetVertices(_points);
        }

        void Update() { var t = Time.time - _start; Move(t); _mesh.RecalculateNormals(); if (t > Opening) enabled = false; }
        void OnDestroy() { if (_mesh) Destroy(_mesh); if (!_seen) return; var m = _seen.sharedMaterials; Destroy(m[1]); if (_kind != Kind.Boards || !ZmArt.Find("Plank_1")) Destroy(m[0]); }
    }
}
