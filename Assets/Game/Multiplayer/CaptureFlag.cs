using UnityEngine;

namespace Hardscope
{
    /// <summary>One Domination flag: stand near it to take it. More people take it faster; both sides present stops the clock. A side that already holds two needs longer for the third, so whoever is behind can come back.</summary>
    public class CaptureFlag : MonoBehaviour, IObjective
    {
        const float Fast = 3f, Slow = 5f;
        public string Label { get; private set; } public Vector3 Position => transform.position; public Team Owner { get; private set; } public Team Capturing { get; private set; } public float Progress { get; private set; } public bool Contested { get; private set; }
        MultiplayerMatch _m; float _radius, _tick; Transform _cloth; Material _metal, _mat; Mesh _mesh;

        public static CaptureFlag Create(string label, Vector3 at, float radius, MultiplayerMatch m)
        {
            var f = new GameObject("Flag_" + label).AddComponent<CaptureFlag>(); f.transform.position = at; f.Label = label; f._radius = radius; f._m = m; f.Build(); return f;
        }
        public bool Contains(Actor a) { var d = a.transform.position - transform.position; return Mathf.Abs(d.y) < 2.5f && d.x * d.x + d.z * d.z < _radius * _radius; }

        void Update()
        {
            if (_m.Phase == MatchPhase.Playing) Contest(Time.deltaTime);
            Wave();
        }
        void Contest(float dt)
        {
            int alpha = 0, bravo = 0; foreach (var a in _m.Everyone) if (a.IsAlive && Contains(a)) { if (a.Team == Team.Alpha) alpha++; else bravo++; }
            Contested = alpha > 0 && bravo > 0; if (Contested) return;
            var who = alpha > 0 ? Team.Alpha : bravo > 0 ? Team.Bravo : Team.None; var many = Mathf.Min(3, alpha + bravo);
            if (who == Team.None || who == Owner) { Progress = Mathf.MoveTowards(Progress, 0f, dt * 0.3f); if (Progress <= 0f) Capturing = Team.None; return; }
            if (Capturing != who) { Capturing = who; Progress = 0f; }
            Progress += dt / (Held(who) > 1 ? Slow : Fast) * (0.5f + 0.5f * many); if ((_tick -= dt) <= 0f) { _tick = 0.6f; Services.Audio.PlayAt(Cues.CaptureTick, Position + Vector3.up, 0.6f, 1f + Progress * 0.3f); }
            if (Progress < 1f) return;
            if (Owner != Team.None) { Owner = Team.None; Progress = 0f; return; } // first pull theirs down, then raise ours
            Owner = who; Progress = 0f; Capturing = Team.None;
            foreach (var a in _m.Everyone) if (a.IsAlive && a.Team == who && Contains(a)) { a.Stats.Captures++; _m.Medals.Award(a, "capture"); }
            var ours = who == _m.LocalTeam; Services.Audio.Play2D(ours ? Cues.FlagTaken : Cues.FlagLost, 0.8f); GameEvents.Announce(ours ? $"WE HAVE {Label}" : $"THEY TOOK {Label}", "", ours ? AnnounceKind.Good : AnnounceKind.Bad);
        }

        int Held(Team who) { var n = 0; var all = _m.Objectives; for (var i = 0; i < all.Count; i++) if (all[i].Owner == who) n++; return n; }

        // ---------------------------------------------------------------- the flag itself
        const float Long = 1.5f, High = 1f; const int Nx = 31, Ny = 21, Pictures = 240;   // as Tools/bots/flag.py has simulated it
        // The HUD's blue and red (Style.Friend, Style.Foe) as dyed cloth; undyed while nobody holds it.
        static readonly Color Plain = new(0.35f, 0.35f, 0.335f), Ours = new(0.13f, 0.37f, 0.58f), Theirs = new(0.66f, 0.16f, 0.09f);
        static readonly int Old = Shader.PropertyToID("_Old"), New = Shader.PropertyToID("_New"), SideOld = Shader.PropertyToID("_SideOld"), SideNew = Shader.PropertyToID("_SideNew"), Fill = Shader.PropertyToID("_Fill");
        static Texture3D _flight; static int _flying; (Team, Team, Team) _shown = ((Team)(-1), 0, 0); float _fill = -1f, _drop = 1f, _top = 3.5f, _size = 1f; bool _bare;   // _bare: today's code in a build from before this flag (Tools/app.py), one colour and no wind

        void Build()
        {
            _metal = Resources.Load<Material>("Flag/M_FlagPole");
            // Under a roof (Outpost's A) the pole ends below it and carries a smaller flag.
            if (Physics.Raycast(Position + Vector3.up * 1.2f, Vector3.up, out var roof, 2.5f, Layers.SightMask, QueryTriggerInteraction.Ignore)) { _top = Mathf.Max(2.2f, roof.point.y - Position.y - 0.12f); _size = Mathf.Clamp01((_top - 0.35f) / 3.15f); }
            Bar("Pole", new Vector3(0, _top / 2, 0), new Vector3(0.05f, _top / 2, 0.05f), PrimitiveType.Cylinder); Bar("Base", new Vector3(0, 0.04f, 0), new Vector3(0.55f, 0.04f, 0.55f), PrimitiveType.Cylinder); Bar("Cap", new Vector3(0, _top + 0.02f, 0), Vector3.one * 0.09f, PrimitiveType.Sphere);
            var wind = Resources.Load<TextAsset>("Flag/FlagWind"); _bare = !wind; if (_flying++ == 0 && wind) { _flight = new Texture3D(Nx, Ny, Pictures, TextureFormat.RGBAHalf, false) { name = "Flight", filterMode = FilterMode.Trilinear, wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Clamp, wrapModeW = TextureWrapMode.Repeat }; _flight.SetPixelData(wind.bytes, 0); _flight.Apply(false, true); }
            var v = new Vector3[Nx * Ny]; var uv = new Vector2[v.Length]; var n = new Vector3[v.Length]; var tri = new int[(Nx - 1) * (Ny - 1) * 6]; for (var i = 0; i < v.Length; i++) { uv[i] = new Vector2(i % Nx / (Nx - 1f), i / Nx / (Ny - 1f)); v[i] = new Vector3(uv[i].x * Long, uv[i].y * High); n[i] = Vector3.back; }
            for (int y = 0, t = 0; y < Ny - 1; y++) for (var x = 0; x < Nx - 1; x++) { var i = y * Nx + x; tri[t++] = i; tri[t++] = i + Nx; tri[t++] = i + 1; tri[t++] = i + 1; tri[t++] = i + Nx; tri[t++] = i + Nx + 1; }
            _mesh = new Mesh { name = "Flag", vertices = v, uv = uv, normals = n, triangles = tri, bounds = new Bounds(new Vector3(0.7f, 0.4f, 0), new Vector3(1.8f, 1.8f, 2f)) }; _mesh.UploadMeshData(true);
            _mat = new Material(Resources.Load<Material>("Flag/M_FlagCloth")); if (!_bare) { _mat.SetTexture("_Wind", _flight); _mat.SetVector("_Letter", Label == "A" ? new Vector4(1, 0, 0) : Label == "B" ? new Vector4(0, 1, 0) : new Vector4(0, 0, 1)); _mat.SetFloat("_Phase", Random.value); _mat.SetFloat("_Pace", 30f / Pictures * Random.Range(0.94f, 1.06f)); }
            _cloth = new GameObject("Cloth").transform; _cloth.SetParent(transform, false); _cloth.gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh; _cloth.gameObject.AddComponent<MeshRenderer>().sharedMaterial = _mat; _cloth.localRotation = Quaternion.Euler(0, Lee(25f), 0); _cloth.localScale = Vector3.one * _size; Wave();
        }
        /// <summary>The wind blows the same way on all flags, unless a wall is there.</summary>
        float Lee(float wind)
        {
            for (var i = 0; i < 24; i++) { var yaw = wind + (i + 1) / 2 * (i % 2 == 0 ? 15f : -15f); var way = Quaternion.Euler(0, yaw, 0) * Vector3.right; var mid = Position + Vector3.up * (_top - 0.62f * _size); if (!Physics.CheckCapsule(mid + way * 0.5f, mid + way * 1.25f * _size, 0.4f * _size, Layers.SightMask, QueryTriggerInteraction.Ignore)) return yaw; }
            return wind;
        }
        void Bar(string n, Vector3 at, Vector3 size, PrimitiveType type) { var g = GameObject.CreatePrimitive(type); g.name = n; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(transform, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = _metal; }
        /// <summary>As the HUD's ring shows it: first their colour runs out of the cloth and it comes down, then ours rises in it while it goes up.</summary>
        void Wave()
        {
            var us = _m.LocalTeam; var next = Owner == Team.None ? Capturing : Team.None; if (_shown != (Owner, next, us)) { _shown = (Owner, next, us); Dye(Old, SideOld, Owner, us); Dye(New, SideNew, next, us); }
            if (!_bare && _fill != Progress) _mat.SetFloat(Fill, _fill = Progress);
            var drop = Owner == Team.None ? Mathf.Lerp(1f, 0.3f, Progress) : Mathf.Lerp(0f, 0.9f, Progress); _drop = Mathf.MoveTowards(_drop, drop, Time.deltaTime * 0.9f); _cloth.localPosition = new Vector3(0.03f, _top - (1.06f + _drop) * _size, 0);
        }
        void Dye(int colour, int side, Team t, Team us) { if (_bare) { if (colour == Old) _mat.color = t == Team.None ? Plain : t == us ? Ours : Theirs; return; } _mat.SetColor(colour, t == Team.None ? Plain : t == us ? Ours : Theirs); _mat.SetVector(side, t == Team.Alpha ? new Vector4(1, 0) : t == Team.Bravo ? new Vector4(0, 1) : Vector4.zero); }
        void OnDestroy() { Destroy(_mat); Destroy(_mesh); if (--_flying == 0 && _flight) Destroy(_flight); }
    }
}
