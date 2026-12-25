using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// One bottle of a tonic: clear glass, the tonic in it, the sign's face as its label, a crown cap. It stands at the edge of the machine's shelf until the hand closes round its neck, and ends in pieces on the floor.
    /// Finer than those in the machine, because it is seen from a hand's breadth.
    /// </summary>
    public sealed class ZmBottle : Drink
    {
        const float Height = 0.21f, Radius = 0.0345f, Grip = 0.15f, OnShelf = 0.175f / Height; const int Sides = 36;
        // Radius and height of the outline, as shares of the above: foot, body, shoulder, neck, lip, and a little way back inside. Inside: what the tonic fills, up to the neck.
        static readonly Vector2[] Outline = { new(0f, 0.012f), new(0.7f, 0.006f), new(0.9f, 0f), new(1f, 0.025f), new(1f, 0.535f), new(0.97f, 0.58f), new(0.86f, 0.63f), new(0.62f, 0.69f), new(0.45f, 0.735f), new(0.385f, 0.79f), new(0.37f, 0.9f), new(0.37f, 0.935f), new(0.45f, 0.942f), new(0.46f, 0.985f), new(0.41f, 1f), new(0.3f, 0.99f), new(0.28f, 0.9f) };
        static readonly Vector2[] Inside = { new(0f, 0.035f), new(0.5f, 0.033f), new(0.8f, 0.035f), new(0.89f, 0.05f), new(0.9f, 0.1f), new(0.9f, 0.16f), new(0.9f, 0.22f), new(0.9f, 0.28f), new(0.9f, 0.34f), new(0.9f, 0.4f), new(0.9f, 0.46f), new(0.9f, 0.53f), new(0.87f, 0.575f), new(0.76f, 0.625f), new(0.54f, 0.685f), new(0.37f, 0.735f), new(0.3f, 0.79f), new(0.285f, 0.86f), new(0.28f, 0.93f), new(0f, 0.935f) };
        static readonly Vector2[] Crown = { new(0.53f, 0.955f), new(0.56f, 0.96f), new(0.5f, 1.005f), new(0.42f, 1.018f), new(0f, 1.02f) };
        static readonly string[] Order = { ZmPerks.Ironhide, ZmPerks.Quickhands, ZmPerks.HairTrigger, ZmPerks.SecondWind, ZmPerks.Fleetfoot, ZmPerks.DeadEye };      // as Tools/zombies/signs.py paints them, two in a row
        static Mesh _glass, _label, _cap; static Mesh[] _shards;

        /// <summary>What a bottle is made of, once for the shelf and once for the hand.</summary>
        sealed class Body
        {
            public readonly GameObject Go; public readonly MeshRenderer Cap; readonly MeshRenderer _tonic; readonly Mesh _fill; readonly Vector3[] _at = new Vector3[Inside.Length * (Sides + 1)], _normal = new Vector3[Inside.Length * (Sides + 1)]; readonly Vector2[] _look = new Vector2[Inside.Length * (Sides + 1)]; Vector3 _up = Vector3.up, _run; bool _started;
            public Body(string name, in ZmPerks.Info perk, Material glass, Material tonic, Material sign)
            {
                Go = new GameObject(name); _fill = Turn(Inside, 360f); _fill.MarkDynamic();
                _tonic = Part(Go, "Tonic", _fill, tonic); var b = new MaterialPropertyBlock(); b.SetVector("_BaseColor", (Vector4)(perk.Tonic.linear * 0.12f) + new Vector4(0, 0, 0, 1)); b.SetVector("_EmissionColor", Vector4.one * Glow); b.SetTexture("_EmissionMap", Shine(perk)); b.SetFloat("_Smoothness", 0.7f); _tonic.SetPropertyBlock(b);
                var g = Part(Go, "Glass", _glass, glass); b = new MaterialPropertyBlock(); var tint = Color.Lerp(new Color(0.5f, 0.56f, 0.52f), perk.Tonic.linear, 0.3f); b.SetVector("_BaseColor", new Vector4(tint.r, tint.g, tint.b, 0.2f)); b.SetFloat("_Smoothness", 0.95f); g.SetPropertyBlock(b);
                Cap = Part(Go, "Cap", _cap, ZmArt.Material("Plain")); b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", new Color(0.72f, 0.6f, 0.36f)); b.SetFloat("_Metallic", 0.9f); b.SetFloat("_Smoothness", 0.6f); Cap.SetPropertyBlock(b);
                if (sign) { var i = System.Array.IndexOf(Order, perk.Id); var r = Part(Go, "Label", _label, sign); b = new MaterialPropertyBlock(); b.SetVector("_BaseMap_ST", new Vector4(0.5f, 0.25f, i % 2 * 0.5f, 0.75f - i / 2 * 0.25f)); b.SetColor("_BaseColor", Color.white * 0.9f); b.SetColor("_EmissionColor", Color.black); r.SetPropertyBlock(b); }
            }
            public void Show(bool on) { foreach (var r in Go.GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
            public void Destroy() { if (Go) Object.Destroy(Go); if (_fill) Object.Destroy(_fill); }

            /// <summary>Lets the tonic run to where it is lowest: its surface stays level however the bottle is held, and sloshes a little. Whatever would stand above the surface is drawn in to it, towards the middle of what is left.</summary>
            public void Fill(float left, Transform eye)
            {
                var t = _tonic.transform; _tonic.enabled = left > 0.01f; if (!_tonic.enabled) return; var dt = Mathf.Min(Time.deltaTime, 0.03f); var want = t.InverseTransformDirection(Vector3.up); if (!_started) { _started = true; _up = want; Sample(); }
                _run += ((want - _up) * 420f - _run * 17f) * dt; _up = (_up + _run * dt).normalized;
                for (var i = 0; i < Points.Length; i++) _deep[i] = Vector3.Dot(Points[i], _up); System.Array.Sort(_deep); var k = Mathf.Clamp01(left * 0.93f) * (_deep.Length - 1); var level = Mathf.Lerp(_deep[(int)k], _deep[Mathf.Min((int)k + 1, _deep.Length - 1)], k % 1f);
                var core = Vector3.zero; var n = 0; foreach (var p in Points) if (Vector3.Dot(p, _up) < level) { core += p; n++; } core = n > 0 ? core / n : Points[0]; var under = Mathf.Max(1e-4f, level - Vector3.Dot(core, _up)); var toEye = eye ? Quaternion.Inverse(eye.rotation) * t.rotation : Quaternion.identity; var top = (Vector2)(toEye * _up);
                for (var i = 0; i < _at.Length; i++) _over[i] = Vector3.Dot(Full[i], _up) - level;
                for (var i = 0; i < _at.Length; i++)
                {
                    var p = Full[i]; var o = Out[i]; var above = _over[i]; var wall = above <= 0f;
                    // Right above the surface: down along the glass to it, so that its edge is a clean line. Everything else that is dry goes to the middle.
                    if (!wall) { var j = Wet(i); if (j >= 0) { p = Vector3.Lerp(p, Full[j], above / (above - _over[j])); wall = true; } else { p = core + (p - core) * (under / (under + above)); o = _up; } }
                    _at[i] = p; _normal[i] = o; var v = wall ? (Vector2)(toEye * o) : top * 0.35f + new Vector2(0f, 0.45f); _look[i] = v * 0.49f + new Vector2(0.5f, 0.5f);
                }
                _fill.vertices = _at; _fill.normals = _normal; _fill.uv = _look;
            }
            static Vector3[] Full, Out, Points; static float[] _deep, _over;
            /// <summary>The nearest neighbour under the surface, along the bottle first, then round it. -1: none.</summary>
            static int Wet(int i)
            {
                var n = Inside.Length; var k = i % n; if (k > 0 && _over[i - 1] <= 0f) return i - 1; if (k < n - 1 && _over[i + 1] <= 0f) return i + 1; var last = Sides * n; var back = i >= n ? i - n : i - n + last; var on = i < last ? i + n : i + n - last; return _over[back] <= 0f ? back : _over[on] <= 0f ? on : -1;
            }
            void Sample()
            {
                if (Full != null) return; Full = _fill.vertices; Out = _fill.normals; var l = new List<Vector3>(); var r = new System.Random(3);
                while (l.Count < 240) { var y = (float)r.NextDouble() * 0.93f; var a = (float)r.NextDouble() * Mathf.PI * 2f; var d = Mathf.Sqrt((float)r.NextDouble()) * 0.9f; var wide = 0f; for (var i = 1; i < Inside.Length; i++) if (y >= Inside[i - 1].y && y <= Inside[i].y) wide = Mathf.Lerp(Inside[i - 1].x, Inside[i].x, Mathf.InverseLerp(Inside[i - 1].y, Inside[i].y, y)); if (d < wide) l.Add(new Vector3(Mathf.Sin(a) * d * Radius, y * Height, Mathf.Cos(a) * d * Radius)); }
                Points = l.ToArray(); _deep = new float[Points.Length]; _over = new float[Full.Length];
            }
        }
        const float Glow = 0.45f; static readonly Dictionary<string, Texture2D> Shines = new();
        /// <summary>How light looks after it went through a round bottle of this tonic, by the direction the glass faces: dark where it comes in, bright on the sides and at the bottom where the glass throws it together, a thin dark line at the very edge.</summary>
        static Texture2D Shine(in ZmPerks.Info perk)
        {
            if (Shines.TryGetValue(perk.Id, out var t) && t) return t; const int n = 64; var c = perk.Tonic.linear; var px = new Color[n * n];
            for (var i = 0; i < px.Length; i++)
            {
                var x = (i % n + 0.5f) / n * 2f - 1f; var y = (i / n + 0.5f) / n * 2f - 1f; var r = Mathf.Sqrt(x * x + y * y); var side = Mathf.Pow(Mathf.Clamp01(Mathf.Abs(x)), 2.5f); var low = Mathf.Clamp01(-y); var band = Mathf.Exp(-Mathf.Pow((x + 0.42f) / 0.13f, 2f)) * 0.35f;
                var light = (0.22f + 0.85f * side + 0.6f * low * low + band) * Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(0.93f, 1f, r)); var deep = Mathf.Lerp(1.7f, 0.8f, Mathf.Clamp01(light)); px[i] = new Color(Mathf.Pow(c.r, deep) * light, Mathf.Pow(c.g, deep) * light, Mathf.Pow(c.b, deep) * light, 1f);
            }
            t = new Texture2D(n, n, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, name = "Tonic " + perk.Id }; t.SetPixels(px); t.Apply(false, true); Shines[perk.Id] = t; return t;
        }

        Body _hand, _shelf; Material _clear; Color _drop; float _left = 1f; bool _taken, _thrown; Vector3 _speed, _spin; float _age; readonly List<(Transform T, Vector3 V, Vector3 Spin, float Floor)> _bits = new();
        public override float Lip => Height - Grip;

        /// <summary>machine: the dispenser it comes out of. shelf: where the one that can be seen stands, in the machine's space, or null when nobody could reach it from where the player is.</summary>
        public static ZmBottle Make(in ZmPerks.Info perk, GameObject machine, Vector3? shelf)
        {
            if (!_glass) { _glass = Turn(Outline, 360f); _label = Turn(new[] { new Vector2(1.012f, 0.285f), new Vector2(1.012f, 0.52f) }, 176f); _cap = Turn(Crown, 360f); }
            Material glass = null, tonic = null, sign = null; foreach (var r in machine.GetComponentsInChildren<MeshRenderer>(true)) if (r.name == "Glass") glass = r.sharedMaterial; else if (r.name == "Bottles") tonic = r.sharedMaterial; else if (r.name == "Sign") sign = r.sharedMaterial;
            var plain = ZmArt.Material("Plain"); var b = new GameObject("Bottle").AddComponent<ZmBottle>(); b._clear = glass ? glass : plain; b._drop = perk.Tonic; b._hand = new Body("Body", perk, b._clear, tonic ? tonic : plain, sign); b._hand.Go.transform.SetParent(b.transform, false); b._hand.Go.transform.localPosition = Vector3.down * Grip; b._hand.Show(false);
            if (shelf is { } at) { b._shelf = new Body("Bottle on the shelf", perk, b._clear, tonic ? tonic : plain, sign); var s = b._shelf.Go.transform; s.SetParent(machine.transform, false); s.localPosition = at; s.localScale = Vector3.one * OnShelf; s.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            return b;
        }
        /// <summary>The machine pushes the one on the shelf to the edge, where it knocks against the rail and leans out. 0 to 1.</summary>
        public void Push(float u, float way) { if (_shelf == null) return; var t = _shelf.Go.transform; var p = t.localPosition; p.z = Mathf.LerpUnclamped(_row, _row + way, u); t.localPosition = p; t.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-14f * u, 0f, Mathf.Sin(u * 9f) * 3f); }
        float _row; public void Stand(float z) => _row = z;

        public override bool Stands(out Vector3 neck, out Vector3 up) { neck = up = Vector3.up; if (_shelf == null) return false; var t = _shelf.Go.transform; neck = t.TransformPoint(0f, Grip, 0f); up = t.up; return true; }
        public override void Take() { _taken = true; _shelf?.Destroy(); _shelf = null; _hand.Show(true); }
        public override void Open()
        {
            Services.Audio.Play2D(Cues.ZmBottleOpen); Haptics.Play(HapticKind.ScopeIn, 0.7f); var c = _hand.Cap.transform; var up = transform.up; var view = Local.View ? Local.View.transform : transform; Loose(c); Fly(c, up * 1.7f + view.right * 1.1f + view.forward * 0.5f, new Vector3(1500f, 300f, 700f));
            for (var i = 0; i < 2; i++) Drop(transform.TransformPoint(0f, Lip, 0f), up * (1f + 0.5f * i) + view.right * (0.3f - 0.7f * i));
        }
        public override void Gulp(int number) { Services.Audio.Play2D(Cues.ZmGulp); Haptics.Play(HapticKind.Land, 0.28f); }
        public override void Left(float share) => _left = share;

        /// <summary>Out of the picture of the hands into the world, looking the same.</summary>
        void Loose(Transform t) { var at = ToWorld(t.position); t.SetParent(null, true); t.position = at; foreach (var x in t.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = Layers.Default; foreach (var r in t.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = false; }
        void Fly(Transform t, Vector3 v, Vector3 spin) { var floor = Physics.Raycast(t.position, Vector3.down, out var h, 4f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? h.point.y : t.position.y - 2f; _bits.Add((t, v, spin, floor + 0.003f)); }
        void Drop(Vector3 at, Vector3 v)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); DestroyImmediate(g.GetComponent<Collider>()); g.transform.position = ToWorld(at); g.transform.localScale = Vector3.one * Random.Range(0.004f, 0.008f); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = ZmArt.Material("Plain"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", _drop); b.SetFloat("_Smoothness", 0.95f); r.SetPropertyBlock(b); Fly(g.transform, v, Vector3.zero);
        }

        public override void Throw(Vector3 velocity)
        {
            if (_thrown) return; _thrown = true; var lip = transform.TransformPoint(0f, Lip, 0f); Loose(transform); var m = Local.Actor; _speed = velocity + (m ? m.Velocity : Vector3.zero); _spin = new Vector3(260f, 80f, -620f); _age = 0f; if (_left > 0.05f) return; for (var i = 0; i < 3; i++) Drop(lip, velocity * (0.35f + 0.2f * i) + Vector3.up * 0.4f);
        }

        void LateUpdate()
        {
            var dt = Time.deltaTime; var eye = Local.View ? Local.View.transform : null; if (_shelf != null) _shelf.Fill(1f, eye); if (_taken && _hand != null) _hand.Fill(_left, eye); if (dt <= 0f) return;
            if (_thrown)
            {
                _age += dt; if (_hand != null)
                {
                    _speed += Vector3.down * (9.81f * dt); var step = _speed * dt; var far = step.magnitude; transform.Rotate(_spin * dt, Space.Self);
                    if (Physics.SphereCast(transform.position, 0.03f, step / far, out var hit, far + 0.02f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) Break(hit); else transform.position += step; if (_age > 4f) { Destroy(gameObject); return; }
                }
                else if (_age > 9f) { Destroy(gameObject); return; }
            }
            for (var i = _bits.Count - 1; i >= 0; i--)
            {
                var (t, v, spin, floor) = _bits[i]; if (!t) { _bits.RemoveAt(i); continue; } if (v == Vector3.zero) { if (_age > 8f) t.localScale *= Mathf.Exp(-6f * dt); continue; }
                v += Vector3.down * (9.81f * dt); var p = t.position + v * dt; if (p.y < floor && v.y < 0f) { p.y = floor; v = v.y < -1.2f ? new Vector3(v.x * 0.45f, -v.y * 0.28f, v.z * 0.45f) : Vector3.zero; spin *= 0.4f; if (v == Vector3.zero) t.rotation = Quaternion.Euler(Random.Range(-8f, 8f), t.eulerAngles.y, Random.Range(-8f, 8f)); }
                t.position = p; t.Rotate(spin * dt, Space.Self); _bits[i] = (t, v, spin, floor);
            }
        }
        void OnDestroy() { _shelf?.Destroy(); _hand?.Destroy(); foreach (var b in _bits) if (b.T) Destroy(b.T.gameObject); }

        /// <summary>On the floor or against a wall: it bursts, and the pieces run on for a moment.</summary>
        void Break(in RaycastHit hit)
        {
            Services.Audio.PlayAt(Cues.ZmBottleBreak, hit.point); _hand.Destroy(); _hand = null; _age = 0f; _shards ??= Pieces(); var look = new MaterialPropertyBlock(); look.SetVector("_BaseColor", Vector4.Lerp(new Vector4(0.6f, 0.68f, 0.64f, 0.32f), _drop.linear, 0.2f)); look.SetFloat("_Smoothness", 0.95f); var away = Vector3.Reflect(_speed, hit.normal) * 0.32f;
            foreach (var m in _shards)
            {
                var g = new GameObject("Shard"); g.transform.SetPositionAndRotation(hit.point + hit.normal * 0.035f + Random.insideUnitSphere * 0.03f, Random.rotation); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = _clear; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.SetPropertyBlock(look);
                Fly(g.transform, away + Random.insideUnitSphere * 1.3f + hit.normal * 0.7f, Random.insideUnitSphere * 900f);
            }
        }
        /// <summary>Foot and neck in one piece each, the belly in splinters.</summary>
        static Mesh[] Pieces()
        {
            var l = new List<Mesh>(); void Cut(int from, int to, int parts) { for (var i = 0; i < parts; i++) { var line = new Vector2[to - from + 1]; for (var k = 0; k < line.Length; k++) line[k] = Outline[from + k]; var m = Turn(line, 360f / parts * 0.96f, 8); var p = m.vertices; var mid = Vector3.zero; foreach (var v in p) mid += v; mid /= p.Length; for (var k = 0; k < p.Length; k++) p[k] -= mid; m.vertices = p; var t = m.triangles; var both = new int[t.Length * 2]; t.CopyTo(both, 0); System.Array.Reverse(t); t.CopyTo(both, t.Length); m.triangles = both; m.RecalculateBounds(); l.Add(m); } }
            Cut(0, 3, 2); Cut(3, 4, 7); Cut(4, 7, 4); Cut(8, 14, 1); return l.ToArray();
        }

        static MeshRenderer Part(GameObject to, string name, Mesh mesh, Material look) { var g = new GameObject(name); g.transform.SetParent(to.transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = look; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return r; }

        /// <summary>An outline turned about the upright axis, or a part of the way round, centred on -Z.</summary>
        static Mesh Turn(Vector2[] line, float angle, int sides = Sides)
        {
            var n = line.Length; var p = new Vector3[(sides + 1) * n]; var uv = new Vector2[p.Length]; var t = new int[sides * (n - 1) * 6]; var k = 0;
            for (var s = 0; s <= sides; s++) { var a = (s / (float)sides - 0.5f) * angle * Mathf.Deg2Rad; for (var i = 0; i < n; i++) { p[s * n + i] = new Vector3(Mathf.Sin(a) * line[i].x * Radius, line[i].y * Height, -Mathf.Cos(a) * line[i].x * Radius); uv[s * n + i] = new Vector2(s / (float)sides, i / (n - 1f)); } }
            for (var s = 0; s < sides; s++) for (var i = 0; i < n - 1; i++) { int a = s * n + i, b = a + n; t[k++] = a; t[k++] = a + 1; t[k++] = b; t[k++] = b; t[k++] = a + 1; t[k++] = b + 1; }
            var m = new Mesh { name = "Bottle", vertices = p, uv = uv, triangles = t }; m.RecalculateNormals(); if (angle >= 360f) { var o = m.normals; for (var i = 0; i < n; i++) o[i] = o[sides * n + i] = (o[i] + o[sides * n + i]).normalized; m.normals = o; } m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
    }
}
