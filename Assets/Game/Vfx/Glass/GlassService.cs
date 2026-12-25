using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Panes that break. Window glass: a hole with cracks, then it comes down in large sharp pieces along those cracks and leaves teeth in the frame. Safety glass: all of it goes white, stands for a moment, and rains down in
    /// dice. Bullets, blades, blasts, grenades in flight and bodies do it. A pane that is gone is gone for bullets, eyes and ears. A new match loads the map again, and with it every pane.
    /// </summary>
    [DefaultExecutionOrder(-5000)]
    public class GlassService : MonoBehaviour, IGlass
    {
        /// <summary>Further away than this nothing falls: the pane just goes, in a puff of glitter.</summary>
        const float Seen = 60f; const double Budget = 0.0006; /// <summary>Safety glass: so long before it lets go its dice are begun, a few hundred a frame.</summary>
        const float Lead = 0.1f;
        static GlassService _me; static bool _warm; Material _cracks; GlassPieces _pieces; readonly List<GlassPane> _panes = new(); readonly List<GlassPane> _open = new(), _due = new(), _crazed = new(), _shaken = new(); readonly Stack<GlassStar> _stars = new(); readonly Stack<GlassCut> _cuts = new(); readonly List<GlassGround> _grounds = new(); readonly List<Rain> _rain = new(); readonly Sound[] _later = new Sound[24]; int _sound; Transform _root; Vector3 _stood; int _lately; float _latelyAt;
        struct Sound { public string Cue; public Vector3 At; public float When, Loud, Pitch; }
        /// <summary>A pane of safety glass whose dice are being let go, some every frame.</summary>
        sealed class Rain { public GlassPane Pane; public int Next, Count, Burst; public GlassPieces.Fall Fall; public float Whole; public GlassDice Dice; }

        public static IReadOnlyList<GlassPane> Panes => _me ? _me._panes : Array.Empty<GlassPane>();
        /// <summary>Glass that stays whole, by name, with the reason in GlassFinder.</summary>
        public static readonly List<string> StaysWhole = new();
        /// <summary>Milliseconds: finding the panes, the worst single break, the worst frame of dice. For the checks.</summary>
        public static float FindMs, BreakMs, RainMs; /// <summary>All milliseconds spent on glass since somebody set this to 0.</summary>
        public static float SpentMs; /// <summary>The clock for these numbers. A check on a busy Mac sets one that counts only what this thread itself has used.</summary>
        public static Func<double> Clock = () => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;
        public static int PiecesAlive => _me && _me._pieces != null ? _me._pieces.Alive : 0; public static int PiecesMade => _me && _me._pieces != null ? _me._pieces.Made : 0; /// <summary>For measuring what the pieces cost.</summary>
        public static void Show(bool on) { if (_me) _me._pieces.Show(on); }
        /// <summary>Where the pieces that lie about have come to rest.</summary>
        public static void Resting(Action<Vector3> each) { if (_me) _me._pieces.Rests(each); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, "-hsGlass"); var from = i >= 0 && i + 1 < a.Length ? a[i + 1] : null; if (from == "none") return; Material piece = null, crack = null; if (from != null) Bundle(from, ref piece, ref crack);
            if (!piece || !crack) { piece = Resources.Load<Material>("M_GlassPiece"); crack = Resources.Load<Material>("M_GlassCrack"); } if (!piece || !crack) { Debug.LogWarning("No glass materials: panes do not break. Run Hardscope/Effects/Glass"); return; }
            var g = new GameObject("Glass"); DontDestroyOnLoad(g); _me = g.AddComponent<GlassService>(); _me._cracks = crack; _me._pieces = new GlassPieces(piece, g.transform); Glass.Current = _me; SceneManager.sceneLoaded += Loaded; SceneManager.sceneUnloaded += Unloaded; GameEvents.Exploded += Exploded;
        }
        /// <summary>-hsGlass file: takes the two materials from a bundle, to try new shaders in a finished game (Tools/app.py). -hsGlass none: panes as they were before they could break, to compare.</summary>
        static void Bundle(string file, ref Material piece, ref Material crack)
        {
            var b = AssetBundle.LoadFromFile(file); if (!b) return; piece = b.LoadAsset<Material>("M_GlassPiece"); crack = b.LoadAsset<Material>("M_GlassCrack");
        }
        void OnDestroy() { if (_me != this) return; SceneManager.sceneLoaded -= Loaded; SceneManager.sceneUnloaded -= Unloaded; GameEvents.Exploded -= Exploded; Clear(); _pieces?.Dispose(); while (_stars.Count > 0) _stars.Pop().Dispose(); _me = null; Glass.Current = null; }

        // ---- maps come and go
        static void Unloaded(Scene s) { if (_me) _me.Clear(); }
        static void Loaded(Scene s, LoadSceneMode mode) { if (_me && Object.FindAnyObjectByType<MapInfo>()) _me.Take(s); }
        void Clear()
        {
            foreach (var p in _panes) { if (p == null) continue; p.Sheet?.Dispose(); if (p.Star != null) { p.Star.Hide(); _stars.Push(p.Star); p.Star = null; } } _panes.Clear(); _open.Clear(); _due.Clear(); _crazed.Clear(); _shaken.Clear(); _rain.Clear(); _pieces?.Clear(); Array.Clear(_later, 0, _later.Length); _lately = 0; _numbered = Array.Empty<GlassPane>(); StaysWhole.Clear(); if (_root) Destroy(_root.gameObject);
        }
        /// <summary>Finds the panes of a map that has just loaded.</summary>
        void Take(Scene s)
        {
            Clear(); var t = Clock(); _root = new GameObject("GlassPanes").transform; SceneManager.MoveGameObjectToScene(_root.gameObject, s); GlassFinder.Find(s.GetRootGameObjects(), _root, _panes, StaysWhole); foreach (var p in _panes) if (p.Passable) _open.Add(p); Count();
            if (_panes.Count > 0) Warm(); FindMs = Ms(t); if (_panes.Count > 0) Debug.Log($"[HS] glass on {s.name}: {_panes.Count} panes break ({_panes.Count(p => p.Safety)} safety glass, {_open.Count} to go through), found in {FindMs:0} ms; whole stay: {(StaysWhole.Count == 0 ? "none" : string.Join(", ", StaysWhole.GroupBy(n => n).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key)))}");
        }
        /// <summary>For glass that is put up while the map runs: finds the panes in this object too.</summary>
        public static void Hang(GameObject g) { if (!_me || !_me._root) return; var n = _me._panes.Count; GlassFinder.Find(new[] { g }, _me._root, _me._panes, new List<string>()); for (; n < _me._panes.Count; n++) if (_me._panes[n].Passable) _me._open.Add(_me._panes[n]); _me.Count(); }
        /// <summary>Goes once through everything that happens when a pane breaks, far below the map, so that the first real one does not have to wait for the compiler.</summary>
        void Warm()
        {
            if (!_warm) { _warm = true; const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly; foreach (var t in new[] { typeof(GlassService), typeof(GlassPieces), typeof(GlassCut), typeof(GlassCut.Net), typeof(GlassInk), typeof(GlassSheet), typeof(GlassStar), typeof(GlassGround), typeof(GlassPane), typeof(GlassDice) }) foreach (var m in t.GetMethods(all)) if (!m.IsAbstract && !m.ContainsGenericParameters) System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle); }
            var p = _panes[0]; var cut = Cut(); var dice = new GlassDice(1); cut.Whole(0.5f, 0.5f); cut.Hit(Vector2.zero, 0.009f, 0.3f, 0, ref dice); cut.Hit(new Vector2(0.1f, 0.1f), 0.009f, 0.3f, 0, ref dice); cut.Shatter(0.02f, ref dice); cut.LetGo(0.5f, ref dice); var ground = Ground(); ground.Look(p.Fit);
            var f = new GlassPieces.Fall { O = p.Fit.O + Vector3.down * 500f, U = p.Fit.U, V = p.Fit.V, N = p.Fit.N, Half = 0.25f, Thick = 0.004f, Now = Time.time - 100f, Ground = ground, Way = p.Fit.N, Near = 1f, Reach = 0.3f, Id = _pieces.Begin(Color.clear, 0, new Bounds(p.Fit.O + Vector3.down * 500f, Vector3.one), -9999f) };
            for (var c = 0; c < cut.Count; c++) _pieces.Drop(f, cut, c, 0f, ref dice); var net = GlassCut.Net.For(0.5f, 0.5f, 40, 1); for (var i = 0; i < net.X; i++) _pieces.Die(f, net, i, 0, 0f, true, ref dice); var star = Star(); p.Cut = cut; p.Now = GlassPane.State.Cracked; star.Draw(p, _cracks); p.Now = GlassPane.State.Whole; p.Cut = null; star.Hide(); _stars.Push(star); _cuts.Push(cut); _pieces.Work(long.MaxValue); _grounds.Add(ground); _pieces.Clear(); BreakMs = RainMs = 0;
        }
        GlassCut Cut() => _cuts.Count > 0 ? _cuts.Pop() : new GlassCut(); GlassStar Star() => _stars.Count > 0 ? _stars.Pop() : new GlassStar(transform); GlassGround Ground() { for (var i = _grounds.Count - 1; i >= 0; i--) if (_grounds[i].Waits == 0) { var g = _grounds[i]; _grounds.RemoveAt(i); return g; } return new GlassGround(); }
        static float Ms(double since) => (float)(Clock() - since);

        // ---- what hits it
        internal static void Damage(GlassPane p, in DamageInfo i) { if (!_me || !p.IsAlive) return; var t = Clock(); if (i.Type == DamageType.Bullet) _me.Bullet(p, i); else if (i.Type == DamageType.Melee) _me.Blow(p, i.Point, i.Direction * 2.2f, i.Attacker, true); SpentMs += Ms(t); }

        void Bullet(GlassPane p, in DamageInfo i)
        {
            var w = i.Weapon; var power = !w ? 1f : w.pellets > 1 ? 0.42f : w.IsSniper ? 2f : Mathf.Clamp(w.penetrationCm / 30f, 0.65f, 1.5f); var at = p.On(i.Point); var own = i.Attacker && i.Attacker.IsLocalPlayer; p.By = i.Attacker; p.Last = at; p.Push = i.Direction; p.Force = 1.6f + power * 1.3f;
            if ((i.Flags & ShotFlags.Echo) != 0)   // fired on another Mac: holes and cracks as far as it holds, the rest is that Mac's word
            {
                if (p.Going || p.Taken + power * 1.3f + 0.05f >= p.Hits) return; p.Taken += power; Crack(p, at, power); return;
            }
            if (p.Safety)
            {
                p.Taken += power; if (p.Now == GlassPane.State.Crazed) { Hurry(p); return; }   // one more and it does not wait any longer
                if (p.Taken + 0.05f < p.Hits && p.Hits > 1f) { Crack(p, at, power); return; } Craze(p, at, power > 0.5f ? p.Dice.Range(0.3f, 0.75f) : 0.12f); Tell(p); if (own) Felt(0.09f, 0.6f); return;
            }
            var close = 0f; if (p.Cut != null) for (var h = 0; h < p.Cut.HoleCount; h++) close = Mathf.Max(close, 1f - (p.Cut.Holes[h] - at).magnitude / 0.55f); p.Taken += power * (p.Cut == null ? 1f : 0.7f + 0.6f * close);
            if (p.Taken < p.Hits) { Crack(p, at, power); return; } if (!p.Due) { p.Due = true; _due.Add(p); if (p.Cut == null || p.Cut.At(at) >= 0) Hole(p, at, power); p.Box.enabled = false; Tell(p); if (own) Felt(0.06f, 0.8f); }
        }
        /// <summary>A blade, an elbow, a grenade in flight, a body: window glass and safety glass both give way at once.</summary>
        bool Blow(GlassPane p, Vector3 point, Vector3 velocity, Actor by, bool own)
        {
            if (!p.IsAlive || p.Due) return p.Due; if (!Mine(by)) return true; var fresh = !p.Going; var at = p.On(point); p.By = by; p.Last = at; p.Push = velocity.sqrMagnitude > 0.01f ? velocity.normalized : p.Normal; p.Force = Mathf.Clamp(velocity.magnitude, 0.8f, 6f); if (own && by && by.IsLocalPlayer) Felt(0.05f, 0.8f);
            if (p.Safety) { if (p.Now != GlassPane.State.Crazed) Craze(p, at, 0f); else Hurry(p); p.Box.enabled = false; if (fresh) Tell(p); return true; }
            if (p.Cut == null || p.Cut.At(at) >= 0) Hole(p, at, 1f); p.Due = true; _due.Add(p); p.Box.enabled = false; Tell(p); return true;
        }

        // ---- with other people playing: who breaks a pane says so, the others wait for the word
        GlassPane[] _numbered = Array.Empty<GlassPane>(); int IGlass.Count => _numbered.Length;
        static bool Mine(Actor by) => Glass.Mine == null || Glass.Mine(by);
        /// <summary>Numbers by place, to the millimetre: the order in which a map hands out its objects is nobody's promise.</summary>
        void Count()
        {
            _numbered = _panes.ToArray(); static (int, int, int, int, int) Key(GlassPane p) => (Mathf.RoundToInt(p.Fit.O.x * 1000f), Mathf.RoundToInt(p.Fit.O.y * 1000f), Mathf.RoundToInt(p.Fit.O.z * 1000f), Mathf.RoundToInt(p.Fit.W * 1000f), Mathf.RoundToInt(p.Fit.H * 1000f));
            var keys = new (int, int, int, int, int)[_numbered.Length]; for (var i = 0; i < keys.Length; i++) keys[i] = Key(_numbered[i]); Array.Sort(keys, _numbered); for (var i = 0; i < _numbered.Length; i++) _numbered[i].Number = i;
        }
        static void Tell(GlassPane p) => Glass.Broke?.Invoke(new PaneEvent { Pane = p.Number, At = p.At(p.Last), Push = p.Push, Force = p.Force, By = p.By });
        public bool Broken(int n) => n >= 0 && n < _numbered.Length && _numbered[n] && _numbered[n].Going;
        int IGlass.Nearest(Vector3 at) { var best = -1; var far = float.MaxValue; for (var i = 0; i < _numbered.Length; i++) { var d = (_numbered[i].Fit.O - at).sqrMagnitude; if (d < far) { far = d; best = i; } } return best; }
        public void Break(int n, Vector3 point, Vector3 push, float force, Actor by, bool quietly)
        {
            if (n < 0 || n >= _numbered.Length) return; var p = _numbered[n]; if (!p || p.Going) return; var at = p.On(point); p.By = by; p.Last = at; p.Push = push; p.Force = force;
            if (quietly) { if (p.Now == GlassPane.State.Whole) p.Sheet.Remove(p.Fit); p.Box.enabled = false; Done(p); if (p.Cut != null) { _cuts.Push(p.Cut); p.Cut = null; } return; }
            if (p.Safety) { Craze(p, at, 0.12f); if (force < 0f) p.Box.enabled = false; return; }
            if (force >= 0f && (p.Cut == null || p.Cut.At(at) >= 0)) Hole(p, at, 1f); p.Due = true; _due.Add(p); p.Box.enabled = false;
        }
        public bool Strike(Collider c, Vector3 point, Vector3 velocity, float weight, Actor by) => c && c.TryGetComponent<GlassPane>(out var p) && velocity.magnitude * weight > 3.5f && Blow(p, point, velocity * 0.45f, by, false);
        bool IGlass.Clear(Collider c) => c && c.TryGetComponent<GlassPane>(out var p) && p.Clean && p.Now is GlassPane.State.Whole or GlassPane.State.Cracked;

        static void Exploded(ExplosionEvent e) { if (!_me) return; var t = Clock(); _me.Blast(e.Position, Mathf.Min(e.Radius, 14f), e.Source); SpentMs += Ms(t); }
        /// <summary>Near a blast every pane comes in at once, further off they only crack. Walls are shelter, other glass is not.</summary>
        void Blast(Vector3 from, float radius, Actor by)
        {
            var mine = Mine(by); var reach = radius * 1.7f; int due = _due.Count, shaken = _shaken.Count;
            foreach (var p in _panes)
            {
                if (!p.IsAlive || p.Due || (p.Fit.O - from).sqrMagnitude > (reach + 2f) * (reach + 2f)) continue; var at = p.On(from); var near = p.At(at); var d = Vector3.Distance(near, from); if (d > reach || Walled(from + Vector3.up * 0.2f, p.Fit.O, p)) continue;
                p.By = by; p.Last = at; p.Push = (p.Fit.O - from).normalized; if (d > radius) { if (p.Dice.Next() < 0.6f && p.Now == GlassPane.State.Whole && !p.Safety) { p.Last = new Vector2(p.Dice.Range(-0.35f, 0.35f) * p.Fit.W, p.Dice.Range(-0.35f, 0.35f) * p.Fit.H); _shaken.Add(p); } continue; }
                if (!mine) continue; var fresh = !p.Going; p.Force = -Mathf.Lerp(9f, 3f, d / radius); p.Box.enabled = false; if (fresh) Tell(p); if (p.Safety) { if (p.Now != GlassPane.State.Crazed) _shaken.Add(p); else Hurry(p); } else { p.Due = true; _due.Add(p); }
            }
            // A few every frame, the nearest first: a wave that runs outwards.
            _from = from; if (_due.Count > due + 1) _due.Sort(due, _due.Count - due, Nearest); if (_shaken.Count > shaken + 1) _shaken.Sort(shaken, _shaken.Count - shaken, Nearest);
        }
        static Vector3 _from; sealed class Order : IComparer<GlassPane> { public int Compare(GlassPane a, GlassPane b) => (a.Fit.O - _from).sqrMagnitude.CompareTo((b.Fit.O - _from).sqrMagnitude); } static readonly Order Nearest = new();
        static bool Walled(Vector3 a, Vector3 b, GlassPane self) { var way = b - a; var far = way.magnitude - 0.08f; for (var i = 0; i < 4 && far > 0.05f; i++) { if (!Physics.Raycast(a, way.normalized, out var h, far, Layers.SightMask, QueryTriggerInteraction.Ignore)) return false; if (Surface.Of(h.collider) != SurfaceType.Glass) return true; a = h.point + way.normalized * 0.05f; far -= h.distance + 0.05f; } return false; }

        /// <summary>Who runs, slides or jumps at a pane that is meant for it goes through, without losing a step.</summary>
        void Bodies()
        {
            for (var k = _open.Count - 1; k >= 0; k--)
            {
                var p = _open[k]; if (!p || !p.Box.enabled) { _open.RemoveAt(k); continue; }
                for (var i = 0; i < Actor.All.Count; i++)
                {
                    var a = Actor.All[i]; if (!a.IsAlive || !Mine(a)) continue; var v = a.Velocity; var c = a.BodyCenter; var d = c - p.Fit.O; if (d.sqrMagnitude > 16f) continue; var n = Vector3.Dot(d, p.Fit.N); var into = -Vector3.Dot(v, p.Fit.N) * Mathf.Sign(n); if (into < 3.2f || Mathf.Abs(n) > 0.45f + into * 0.06f) continue;
                    if (Mathf.Abs(Vector3.Dot(d, p.Fit.U)) > p.Fit.W / 2 + 0.2f || Mathf.Abs(Vector3.Dot(d, p.Fit.V)) > p.Fit.H / 2 + 0.6f) continue; Blow(p, c, v * 0.8f, a, true); if (a.IsLocalPlayer) CameraShake.Raise(c, 0.12f, 3f); _open.RemoveAt(k); break;
                }
            }
        }

        // ---- what becomes of it
        void Hold(GlassPane p) { if (p.Cut == null) { p.Cut = Cut(); p.Cut.Whole(p.Fit.W, p.Fit.H); } if (p.Ground == null) { p.Ground = Ground(); p.Ground.Look(p.Fit); } if (p.Now == GlassPane.State.Whole) p.Sheet.Remove(p.Fit); }
        void Hole(GlassPane p, Vector2 at, float power, bool blunt = false) { Hold(p); p.Cut.Hit(at, blunt ? 0.0015f : 0.0065f + 0.0025f * power, (0.24f + 0.16f * power) * Mathf.Clamp(Mathf.Min(p.Fit.W, p.Fit.H) * 1.6f, 0.6f, 1.2f), Time.time, ref p.Dice); }

        /// <summary>It holds, with one hole more.</summary>
        void Crack(GlassPane p, Vector2 at, float power, bool blunt = false)
        {
            var t = Clock(); Hole(p, at, power, blunt); p.Now = GlassPane.State.Cracked; p.Star ??= Star(); p.Star.Draw(p, _cracks); Services.Audio.PlayAt(Cue("glass/crack"), p.At(at), 0.8f, UnityEngine.Random.Range(0.93f, 1.07f)); Bits(p); BreakMs = Mathf.Max(BreakMs, Ms(t));
        }
        /// <summary>Splinters that came loose without the whole pane going.</summary>
        void Bits(GlassPane p) { var any = false; for (var c = 0; c < p.Cut.Count && !any; c++) any = p.Cut.Cells[c].Fate == GlassCut.Fate.Falls; if (any) Send(p, 0.4f, p.Force * 0.5f, 0.25f, false); }

        void Craze(GlassPane p, Vector2 at, float stands)
        {
            if (p.Ground == null) { p.Ground = Ground(); p.Ground.Look(p.Fit); } if (p.Now == GlassPane.State.Whole) p.Sheet.Remove(p.Fit); if (Time.time - _latelyAt > 2.5f) _lately = 0; _latelyAt = Time.time; _lately++; Near(p, out var d); var many = _lately == 1 ? d < 6f ? 3600 : 2600 : _lately <= 3 ? 1700 : _lately <= 8 ? 900 : 420; many = Mathf.RoundToInt(many * Mathf.Clamp(p.Fit.W * p.Fit.H / 1.7f, 0.2f, 1.3f));
            p.Net = GlassCut.Net.For(p.Fit.W, p.Fit.H, many, Mathf.RoundToInt(p.Dice.Next() * 1000f)); p.Now = GlassPane.State.Crazed; p.Crazy = Time.time; p.Falls = Time.time + Mathf.Max(stands, Lead); p.Star ??= Star(); p.Star.Draw(p, _cracks); _crazed.Add(p); Services.Audio.PlayAt(Cue("glass/craze"), p.Fit.O, 0.9f, UnityEngine.Random.Range(0.95f, 1.05f));
        }

        /// <summary>It was going to stand a little longer, but now it has had enough.</summary>
        void Hurry(GlassPane p) { if (p.Falls <= Time.time + Lead || !_crazed.Contains(p)) return; p.Falls = Time.time + Lead; p.Star?.Draw(p, _cracks); }

        void Update()
        {
            if (_open.Count > 0) Bodies(); if (_panes.Count > 0) Crunch();
        }
        /// <summary>Broken glass under the player's boots.</summary>
        void Crunch()
        {
            var a = Local.Actor; if (!a || !a.IsAlive || !a.IsGrounded) return; var p = a.transform.position; var d = p - _stood; if (d.x * d.x + d.z * d.z < 1.9f) return; _stood = p; if (_pieces.Under(p)) Services.Audio.PlayAt("foot/glass", p, a.Stance == Stance.Stand ? 0.75f : 0.35f, UnityEngine.Random.Range(0.92f, 1.08f));
        }
        void LateUpdate()
        {
            if (_pieces == null) return; var t = Clock(); var end = Stopwatch.GetTimestamp() + (long)(Budget * Stopwatch.Frequency);
            for (var i = _crazed.Count - 1; i >= 0; i--) { var p = _crazed[i]; if (Time.time < p.Falls - Lead) continue; _crazed.RemoveAt(i); Pour(p); }
            while (_due.Count > 0) { var p = _due[0]; _due.RemoveAt(0); var one = Clock(); Burst(p); BreakMs = Mathf.Max(BreakMs, Ms(one)); if (Stopwatch.GetTimestamp() > end) break; }
            while (_shaken.Count > 0 && Stopwatch.GetTimestamp() < end) { var p = _shaken[0]; _shaken.RemoveAt(0); if (!p.IsAlive || p.Due) continue; if (!p.Safety) { if (p.Now == GlassPane.State.Whole) Crack(p, p.Last, 0.6f, true); } else if (p.Now != GlassPane.State.Crazed) Craze(p, p.Last, 0f); }
            if (_rain.Count > 0) { var one = Clock(); for (var i = 0; i < _rain.Count; i++) { if (!More(_rain[i], end)) break; if (Time.time > _rain[i].Fall.Now + 0.45f) { Done(_rain[i].Pane); _rain.RemoveAt(i--); } } RainMs = Mathf.Max(RainMs, Ms(one)); }
            _pieces.Work(end); _pieces.Tick(); for (var i = 0; i < _later.Length; i++) { ref var s = ref _later[i]; if (s.Cue == null) continue; if (s.When > Time.time) continue; if (s.Loud > 0) Services.Audio.PlayAt(s.Cue, s.At, s.Loud, s.Pitch); else Haptics.Play(HapticKind.Tick, -s.Loud); s.Cue = null; }
            SpentMs += Ms(t);
        }

        bool Near(GlassPane p, out float d) { var view = Local.View; d = view ? Vector3.Distance(view.transform.position, p.Fit.O) : 0f; return d < Seen; }
        /// <summary>Window glass comes down.</summary>
        void Burst(GlassPane p)
        {
            var blast = p.Force < 0f; if (Time.time - _latelyAt > 0.8f) _lately = 0; _latelyAt = Time.time; _lately++; Hold(p); p.Cut.Open(Time.time); if (p.Cut.HoleCount == 0) p.Cut.Hit(p.Last, 0.008f, 0.4f, Time.time, ref p.Dice); var area = p.Fit.W * p.Fit.H;
            if (Near(p, out var d)) { p.Cut.Shatter(Mathf.Max(blast ? 0.012f : 0.03f, area / (_lately > 6 ? 14f : d > 25f ? 20f : 45f)), ref p.Dice); p.Cut.LetGo(blast ? 0.3f : 0.55f, ref p.Dice); Send(p, blast ? 0f : 1f, blast ? 0f : p.Force, blast ? 2f : 0.3f, blast); } else p.Cut.LetGo(0.5f, ref p.Dice);
            Gone(p, area, "glass/burst"); p.Sheet.Keep(p, _cracks); _cuts.Push(p.Cut); p.Cut = null;
        }
        void Send(GlassPane p, float all, float near, float reach, bool blast)
        {
            var f = Common(p); f.All = blast ? -p.Force * 0.8f : all * 0.5f; f.Near = near; f.Reach = reach; if (blast) { f.Radial = true; f.From = p.Fit.O - p.Push * 2.5f; } f.Id = Begin(p);
            for (var c = 0; c < p.Cut.Count; c++) if (p.Cut.Cells[c].Fate == GlassCut.Fate.Falls) { _pieces.Drop(f, p.Cut, c, blast ? 0f : (p.Cut.Cells[c].Mid - p.Last).magnitude / 16f + p.Dice.Next() * 0.05f, ref p.Dice); p.Cut.Cells[c].Fate = GlassCut.Fate.Out; }
        }
        GlassPieces.Fall Common(GlassPane p) => new() { O = p.Fit.O, U = p.Fit.U, V = p.Fit.V, N = p.Fit.N, Half = p.Fit.W * 0.5f, Thick = p.Safety ? Mathf.Clamp(Mathf.Min(p.Fit.T, p.Fit.W / Mathf.Max(1, p.Net.X) * 0.75f), 0.005f, 0.018f) : Mathf.Clamp(p.Fit.T, 0.004f, 0.008f), Now = p.Safety ? p.Falls : Time.time, Ground = p.Ground, Way = p.Push, Hit = p.Last };
        int Begin(GlassPane p) => _pieces.Begin(Colour(p), Smooth(p), new Bounds(p.Fit.O, Vector3.one * Mathf.Max(p.Fit.W, p.Fit.H)), Mathf.Max(p.Ground.At(p.Fit.O + p.Fit.N * 0.4f), p.Ground.At(p.Fit.O - p.Fit.N * 0.4f)));
        static Color Colour(GlassPane p) => p.Look.HasProperty("_BaseColor") ? p.Look.GetColor("_BaseColor") : new Color(0.55f, 0.6f, 0.58f, 0.3f); static float Smooth(GlassPane p) => p.Look.HasProperty("_Smoothness") ? p.Look.GetFloat("_Smoothness") : 0.9f;

        /// <summary>Safety glass has stood long enough. Its dice are worked out over the next few frames, from the hit outwards.</summary>
        void Pour(GlassPane p)
        {
            var area = p.Fit.W * p.Fit.H; if (!Near(p, out _)) { Gone(p, area, "glass/rain"); return; } var blast = p.Force < 0f; var f = Common(p); f.All = blast ? -p.Force * 0.55f : 0.25f; f.Near = blast ? 0f : p.Force * 0.8f; f.Reach = 0.35f; f.Small = Mathf.Clamp(0.03f / (p.Fit.W / p.Net.X), 0.55f, 1f); if (blast) { f.Radial = true; f.From = p.Fit.O - p.Push * 2.5f; }
            f.Id = Begin(p); _rain.Add(new Rain { Pane = p, Fall = f, Count = p.Net.X * p.Net.Y, Burst = f.Id, Dice = p.Dice }); p.Box.enabled = false; Heard(p, area, "glass/rain");
        }
        /// <summary>Seconds after the pane let go at which this die leaves it. HsGlass.hlsl takes the same dice out of the white net.</summary>
        internal static float Leaves(in GlassCut.Net net, int i, int j, Vector2 hit) { var x = (i + 0.5f) / net.X - 0.5f; var y = (j + 0.5f) / net.Y - 0.5f; var d = new Vector2(x * net.W - hit.x, y * net.H - hit.y).magnitude; return 0.05f + d * 0.075f + (GlassCut.Net.Hash(i, j, net.Seed + 7) & 0xFF) / 255f * 0.07f; }
        /// <summary>False: the time of this frame is used up.</summary>
        bool More(Rain r, long end)
        {
            var p = r.Pane; if (!p) return true; var net = p.Net; var f = r.Fall;
            for (var k = 0; r.Next < r.Count; r.Next++) { if ((++k & 31) == 0 && Stopwatch.GetTimestamp() > end) return false; var at = r.Next; int i = at % net.X, j = at / net.X; if ((i == 0 || j == 0 || i == net.X - 1 || j == net.Y - 1) && f.All < 2f && r.Dice.Next() < (j == 0 ? 0.3f : 0.12f)) _pieces.Stay(f, net, i, j, ref r.Dice); else _pieces.Die(f, net, i, j, Leaves(net, i, j, f.Hit), r.Count > 1200 && r.Dice.Next() < 0.16f, ref r.Dice); }
            return true;
        }
        void Done(GlassPane p) { if (!p) return; p.Now = GlassPane.State.Broken; if (p.Star != null) { p.Star.Hide(); _stars.Push(p.Star); p.Star = null; } if (p.Ground != null) { _grounds.Add(p.Ground); p.Ground = null; } if (p.Safety && p.Cut != null) { _cuts.Push(p.Cut); p.Cut = null; } if (p.Passable && p.Shut) p.Shut.enabled = false; }

        void Gone(GlassPane p, float area, string cue) { if (p.Now == GlassPane.State.Whole) p.Sheet.Remove(p.Fit); p.Box.enabled = false; Heard(p, area, cue); Done(p); p.Due = false; }
        void Heard(GlassPane p, float area, string cue)
        {
            var o = p.Fit.O; var size = Mathf.Clamp01(Mathf.Sqrt(area) * 0.75f); Services.Vfx.Dust(SurfaceType.Glass, p.At(p.Last), p.Push.sqrMagnitude > 0 && Vector3.Dot(p.Push, p.Normal) < 0 ? -p.Normal : p.Normal, 1.2f + size); Services.Audio.PlayAt(Cue(cue), o, 0.55f + 0.45f * size, UnityEngine.Random.Range(0.94f, 1.06f) * Mathf.Lerp(1.15f, 0.95f, size)); GameEvents.RaiseNoise(new NoiseEvent { Position = o, Radius = 14f, Source = p.By });
            var low = p.Ground?.At(o) ?? GlassGround.None; if (low > GlassGround.None) Later(Cue("glass/fall"), new Vector3(o.x, low + 0.1f, o.z), Mathf.Sqrt(2f * Mathf.Max(0.1f, o.y - low) / 9.81f), 0.35f + 0.5f * size);
        }
        void Later(string cue, Vector3 at, float seconds, float loud) { _later[_sound] = new Sound { Cue = cue, At = at, When = Time.time + seconds, Loud = loud, Pitch = UnityEngine.Random.Range(0.94f, 1.06f) }; _sound = (_sound + 1) % _later.Length; }
        /// <summary>A tick in the pad when the player's own shot breaks a pane, a moment after the shot so that it is not lost in it.</summary>
        void Felt(float after, float strength) => Later("felt", default, after, -strength);
        static string Cue(string c) => c;
    }
}
