using UnityEngine;

namespace Hardscope
{
    /// <summary>One pane of a map, made while the map loads: its collider, what it has taken so far, what is left of it. GlassService does the breaking.</summary>
    public class GlassPane : MonoBehaviour, IDamageable
    {
        public enum State { Whole, Cracked, Crazed, Broken }
        internal GlassFit Fit; internal GlassSheet Sheet; internal BoxCollider Box; /// <summary>What keeps bodies out of the opening.</summary>
        internal BoxCollider Shut; internal Material Look; internal GlassCut Cut; internal GlassStar Star; internal GlassDice Dice; internal GlassCut.Net Net; internal GlassGround Ground;
        internal float Taken, Falls, Crazy; internal Vector2 Last; internal Vector3 Push; internal float Force; internal Actor By; internal bool Due; internal int Number = -1;
        public State Now { get; internal set; } public bool Safety { get; private set; } public bool Passable { get; internal set; } /// <summary>Rifle hits it takes.</summary>
        public float Hits { get; private set; }
        public bool PiecesFall => !Box.enabled; public bool Clear => Clean; public Material Material => Look;
        public Vector3 Centre => Fit.O; public Vector3 Normal => Fit.N; public float Width => Fit.W; public float Height => Fit.H;
        public bool IsAlive => Now != State.Broken; /// <summary>Broken, or about to be: nothing can stop it any more.</summary>
        public bool Going => Due || Now is State.Crazed or State.Broken || !Box.enabled;
        /// <summary>Clean enough to see somebody through it.</summary>
        internal bool Clean;

        internal void Set(GlassSheet sheet, in GlassFit fit, BoxCollider box, Material look, bool safety, int hits)
        {
            Sheet = sheet; Fit = fit; Box = box; Look = look; Safety = safety; var area = fit.W * fit.H; Hits = hits > 0 ? hits : safety ? 1f : area < 0.4f ? 1.8f : area < 2f ? 2.5f : 3.2f; Clean = look.HasProperty("_BaseColor") && look.GetColor("_BaseColor").a < 0.4f;
            Dice = new GlassDice(Mathf.RoundToInt(fit.O.x * 97f) * 31 + Mathf.RoundToInt(fit.O.y * 89f) * 17 + Mathf.RoundToInt(fit.O.z * 83f)); Now = State.Whole;
        }
        public Vector2 On(Vector3 p) { var d = p - Fit.O; return new Vector2(Mathf.Clamp(Vector3.Dot(d, Fit.U), -Fit.W / 2 + 0.002f, Fit.W / 2 - 0.002f), Mathf.Clamp(Vector3.Dot(d, Fit.V), -Fit.H / 2 + 0.002f, Fit.H / 2 - 0.002f)); }
        public Vector3 At(Vector2 p) => Fit.O + Fit.U * p.x + Fit.V * p.y;
        public void ApplyDamage(in DamageInfo info) => GlassService.Damage(this, info);
    }

    /// <summary>Where falling glass lands: the ground on both sides of a pane, sampled once when it is first hit, and how far the way is clear.</summary>
    sealed class GlassGround
    {
        const int Along = 5, Out = 5; static readonly float[] Far = { 0.12f, 0.5f, 1.1f, 2f, 3.4f }; readonly float[] _y = new float[Along * Out * 2]; readonly float[] _clear = new float[2]; /// <summary>How far the ledge of the window reaches on each side, and how high it is. A wall is thicker than its glass.</summary>
        readonly float[] _deep = new float[2], _ledge = new float[2]; readonly bool[] _level = new bool[2]; Vector3 _o, _u, _n; float _w; public float Sill, SillDeep; public const float None = -1e6f; /// <summary>So many pieces still have to land on it: it belongs to them until then.</summary>
        public int Waits;
        public void Look(in GlassFit f)
        {
            _o = f.O; _n = Mathf.Abs(f.N.y) > 0.7f ? Vector3.Cross(f.U, Vector3.up) : new Vector3(f.N.x, 0, f.N.z).normalized; _u = f.U; _w = f.W; var bottom = f.O.y - f.H * 0.5f * Mathf.Abs(f.V.y); Sill = Mathf.Abs(f.N.y) > 0.7f ? None : bottom; SillDeep = Mathf.Max(0.03f, f.T * 0.5f + 0.03f);
            for (var s = 0; s < 2; s++)
            {
                var way = s == 0 ? _n : -_n; _clear[s] = Physics.Raycast(f.O + way * 0.08f, way, out var wall, 5f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? wall.distance : 5f; if (bottom < f.O.y - 0.3f && Physics.Raycast(new Vector3(f.O.x, bottom + 0.05f, f.O.z) + way * 0.12f, way, out wall, _clear[s], 1 << Layers.Default, QueryTriggerInteraction.Ignore)) _clear[s] = Mathf.Max(0.15f, wall.distance);
                for (var j = 0; j < Out; j++) for (var i = 0; i < Along; i++)
                {
                    var at = j > 0 && Far[j] > _clear[s] ? None * 2 : 0f; var k = (s * Out + j) * Along + i; if (at < 0) { _y[k] = _y[k - Along]; continue; }
                    var p = f.O + _u * ((i / (Along - 1f) - 0.5f) * _w * 0.96f) + way * Far[j]; _y[k] = Under(p);
                }
                float top = None * 2, under = -top; for (var i = 0; i < Out * Along; i++) { top = Mathf.Max(top, _y[s * Out * Along + i]); under = Mathf.Min(under, _y[s * Out * Along + i]); } _level[s] = top - under < 0.03f;
                // Higher close to the pane than further out: a ledge. Where does it end?
                var mid = s * Out * Along + Along / 2; float high = _y[mid], low = _y[mid + Along]; _deep[s] = 0f; _ledge[s] = high; if (high <= None || low > high - 0.25f) continue; float a = Far[0], b = Far[1]; for (var i = 0; i < 4; i++) { var m = (a + b) * 0.5f; if (Under(f.O + way * m) > high - 0.1f) a = m; else b = m; }
                _deep[s] = a; for (var i = 0; i < Along; i++) _y[s * Out * Along + i] = Mathf.Min(_y[s * Out * Along + i], _y[(s * Out + 1) * Along + i]);
            }
        }
        /// <summary>The first thing below that glass can lie on. Rails, posts and pipes are not.</summary>
        public static float Under(Vector3 p)
        {
            for (var i = 0; i < 4; i++) { if (!Physics.Raycast(p, Vector3.down, out var h, 30f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) break; var s = h.collider.bounds.size; if (Mathf.Min(s.x, s.z) > 0.17f && h.normal.y > 0.35f) return h.point.y; p = h.point + Vector3.down * 0.02f; }
            return None;
        }
        public float Clear(float n) => _clear[n >= 0 ? 0 : 1]; /// <summary>The same height everywhere on that side.</summary>
        public bool Level(float n) => _level[n >= 0 ? 0 : 1];
        /// <summary>All samples round this place have one height: then it needs no ray.</summary>
        public bool Even(Vector3 p)
        {
            var d = p - _o; float n = Vector3.Dot(d, _n), u = Vector3.Dot(d, _u), a = Mathf.Abs(n); if (Mathf.Abs(u) > _w * 0.5f + 0.4f || a > Far[Out - 1] + 0.5f || Ledge(p)) return false; var i = Mathf.Clamp(Mathf.RoundToInt((u / Mathf.Max(0.1f, _w * 0.96f) + 0.5f) * (Along - 1)), 0, Along - 1); var j = 0; while (j < Out - 1 && a > (Far[j] + Far[j + 1]) * 0.5f) j++;
            var k = ((n >= 0 ? 0 : Out) + j) * Along + i; var y = _y[k]; bool Same(int q) => Mathf.Abs(_y[q] - y) < 0.03f; return (i == 0 || Same(k - 1)) && (i == Along - 1 || Same(k + 1)) && (j == 0 || Same(k - Along)) && (j == Out - 1 || Same(k + Along));
        }
        /// <summary>On the ledge beside the pane?</summary>
        public bool Ledge(Vector3 p) { var n = Vector3.Dot(p - _o, _n); return Mathf.Abs(n) < _deep[n >= 0 ? 0 : 1]; }
        public float At(Vector3 p)
        {
            var d = p - _o; var n = Vector3.Dot(d, _n); if (Ledge(p)) return _ledge[n >= 0 ? 0 : 1]; var i = Mathf.Clamp(Mathf.RoundToInt((Vector3.Dot(d, _u) / Mathf.Max(0.1f, _w * 0.96f) + 0.5f) * (Along - 1)), 0, Along - 1); var a = Mathf.Abs(n); var j = 0; while (j < Out - 1 && a > (Far[j] + Far[j + 1]) * 0.5f) j++; return _y[((n >= 0 ? 0 : Out) + j) * Along + i];
        }
    }
}
