using UnityEngine;

namespace Hardscope
{
    /// <summary>A waiter whom the Butler has rung for: a white cloth over the left forearm, carried before him, and eyes that flare when the bell sounds.</summary>
    public partial class UndeadBody
    {
        static Mesh _linen; static Material _white; MeshRenderer _cloth; float _serves, _flareFrom = -9f, _flareFor = 1f; bool _flares; Color _glow;
        static readonly int Glow = Shader.PropertyToID("_GlowColor");
        /// <summary>How much brighter, at the peak.</summary>
        const float Flares = 5f;

        public override void Flare(float seconds) { if (_dead) return; if (!_flares) _glow = rig.Material.GetColor(Glow); _flares = true; _flareFrom = Time.time; _flareFor = Mathf.Max(0.1f, seconds); }
        public override void Serve()
        {
            if (Heavy || _dead) return; if (!_linen) { _linen = Linen(); _white = new Material(Resources.Load<Material>("Zm/M_Plain")) { name = "Linen", color = new Color(0.74f, 0.72f, 0.66f) }; }
            if (!_cloth) { var g = new GameObject("Cloth") { layer = rig.lods[0].gameObject.layer }; g.transform.SetParent(rig[Bone.L_Forearm], false); g.AddComponent<MeshFilter>().sharedMesh = _linen; _cloth = g.AddComponent<MeshRenderer>(); _cloth.sharedMaterial = _white; _cloth.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes; }
            _cloth.enabled = true; _serves = 1f; if (!rig.Extra.Contains(_cloth)) rig.Extra.Add(_cloth);
        }
        /// <summary>With the next life all of this is gone.</summary>
        void Dismiss() { _flares = false; _serves = 0f; _flareFrom = -9f; _flareFor = 1f; _glow = default; if (!_cloth) return; rig.Extra.Remove(_cloth); Destroy(_cloth.gameObject); _cloth = null; }

        /// <summary>After the clip and before the flinch: the arm across his belly, stiff, whatever the rest of him does. It comes down only for a blow.</summary>
        void Service(float dt)
        {
            if (_flares) { var t = (Time.time - _flareFrom) / _flareFor; var k = t >= 1f ? 0f : Mathf.Min(1f, t / 0.12f) * Mathf.Pow(1f - t, 1.6f); rig.Material.SetColor(Glow, _glow * (1f + Flares * k)); if (t >= 1f) _flares = false; }
            if (_serves <= 0f || !_cloth) return; if ((_gone & 1 << 2) != 0) { _cloth.enabled = false; return; } var free = !_player.Busy(false) && !_player.Busy(true) && Gait != UndeadGait.Crawl && !_vault.Active && !_unearth.Active; _serves = Mathf.MoveTowards(_serves, free ? 1f : 0.001f, dt / 0.2f); var root = rig.Root;
            if (_serves > 0.01f) Poser.Hand(rig, true, root.TransformPoint(0.02f, 1.10f, 0.27f), root.TransformDirection(0.96f, 0.08f, 0.26f), root.TransformDirection(0f, 1f, 0.15f), Mathf.SmoothStep(0f, 1f, _serves)); Drape();
        }
        /// <summary>It hangs straight down from wherever the arm is.</summary>
        void Drape()
        {
            var a = rig[Bone.L_Forearm].position; var along = rig[Bone.L_Hand].position - a; var level = new Vector3(along.x, 0f, along.z); if (level.sqrMagnitude < 1e-4f) level = transform.right; _cloth.transform.SetPositionAndRotation(a + along * 0.52f, Quaternion.LookRotation(Vector3.Cross(level, Vector3.up), Vector3.up));
        }

        /// <summary>His body dissolves or burns; the linen cannot, so it dwindles meanwhile. As one of the loose things it would turn white first.</summary>
        void Dwindle(float left) { if (!_cloth) return; _cloth.SetPropertyBlock(null); _cloth.transform.localScale = Vector3.one * Mathf.Clamp01(left); }

        /// <summary>A folded napkin over an arm that runs along x: 24 cm wide, a longer flap in front, both sides.</summary>
        static Mesh Linen()
        {
            const int Along = 9, Down = 15; var v = new Vector3[Along * Down * 2]; var tri = new int[(Along - 1) * (Down - 1) * 12]; var k = 0;
            for (var side = 0; side < 2; side++) for (var i = 0; i < Down; i++) for (var j = 0; j < Along; j++)
            {
                var x = (j / (Along - 1f) - 0.5f) * 0.24f; var u = i / (Down - 1f); float y, z; var r = side == 0 ? 0.062f : 0.056f; const float Front = 0.30f, Bow = 0.20f, Back = 0.24f; var s = u * (Front + Bow + Back);      // up the front, over the arm, down behind
                if (s < Front) { y = -(Front - s); z = r; } else if (s < Front + Bow) { var a = (s - Front) / Bow * Mathf.PI; y = Mathf.Sin(a) * r; z = Mathf.Cos(a) * r; } else { y = -(s - Front - Bow); z = -r; }
                var hang = Mathf.Clamp01(-y / 0.28f); z += Mathf.Sign(z) * hang * (0.016f + 0.014f * Mathf.Sin(x * 52f + (z > 0f ? 0f : 1.4f))); x *= 1f - 0.10f * hang; v[side * Along * Down + i * Along + j] = new Vector3(x, y + 0.008f * Mathf.Sin(x * 31f) * hang, z);
            }
            for (var side = 0; side < 2; side++) for (var i = 0; i < Down - 1; i++) for (var j = 0; j < Along - 1; j++)
            {
                var a = side * Along * Down + i * Along + j; var (p, q) = side == 0 ? (a + 1, a + Along) : (a + Along, a + 1); tri[k++] = a; tri[k++] = p; tri[k++] = q; tri[k++] = q; tri[k++] = p; tri[k++] = a + Along + 1;
            }
            var m = new Mesh { name = "Linen", vertices = v, triangles = tri }; m.RecalculateNormals(); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }
    }
}
