using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A gun on the wall for somebody who has never played this kind of game: drawn larger than life with a thick line, the price in chalk above it: below it the prompt would stand in front of it. From eight metres on it begins to glow a little and breathes, so the eye finds it at the edge of the picture.
    /// Pictures: BuildZmChalk (Resources/Zm: Sign_ and the gun, M_Figures = 5 x 2 figures, 0 to 4 in the upper row).
    /// </summary>
    public class ZmSign : MonoBehaviour
    {
        /// <summary>Height of the figures and how far their middle stands above the middle of the gun.</summary>
        const float High = 0.17f, Above = 0.36f;
        /// <summary>From here on it glows, here fully, and so many times as strong as from afar.</summary>
        const float From = 9f, Full = 6f, Strong = 2.4f;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MeshRenderer[] _chalk; Mesh _price; Vector4 _shine; MaterialPropertyBlock _block; float _shown = 1f;

        /// <summary>Returns false when the pictures are not there. board: on a stand of its own, which has room for the price only on the plank below.</summary>
        public static bool Draw(string gun, int cost, Transform wall, bool board)
        {
            var prefab = ZmArt.Find("Sign_" + gun); var figures = ZmArt.Material("Figures"); if (!prefab || !figures) return false;
            var g = Instantiate(prefab, wall, false); g.name = "Sign_" + gun; g.transform.localPosition = new Vector3(0f, board ? 0.09f : 0f, 0.012f); if (board) g.transform.localScale = Vector3.one * 0.86f; var s = g.AddComponent<ZmSign>(); s._price = Price(cost, figures, g.transform, new Vector3(0f, board ? -0.31f : Above, 0.001f), board ? 0.14f : High); s._chalk = g.GetComponentsInChildren<MeshRenderer>(); s._shine = s._chalk[0].sharedMaterial.GetColor(Emission); s._block = new MaterialPropertyBlock(); return true;
        }

        /// <summary>Written by hand: no two figures quite alike. It reads from the front, which is +Z of the wall.</summary>
        static Mesh Price(int cost, Material figures, Transform sign, Vector3 at, float high)
        {
            var text = cost.ToString(); var n = text.Length; var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var nor = new Vector3[n * 4]; var tri = new int[n * 6]; var wide = high * 0.8f; var step = high * 0.66f; float Some(int i, float k) { var s = Mathf.Sin((cost + 7) * 12.9898f + i * 78.233f + k) * 43758.55f; return (s - Mathf.Floor(s)) * 2f - 1f; }
            for (var i = 0; i < n; i++)
            {
                var d = text[i] - '0'; var turn = Quaternion.Euler(0f, 0f, 4.5f * Some(i, 1f)); var c = new Vector3((i - (n - 1) / 2f) * step + 0.03f * high * Some(i, 2f), 0.05f * high * Some(i, 3f), 0f); var size = 1f + 0.06f * Some(i, 4f); var x0 = d % 5 / 5f; var y0 = d < 5 ? 0.5f : 0f;
                for (var q = 0; q < 4; q++) { var right = (q & 1) == 1; var up = q > 1; v[i * 4 + q] = c + turn * new Vector3((right ? 0.5f : -0.5f) * wide, (up ? 0.5f : -0.5f) * high, 0f) * size; uv[i * 4 + q] = new Vector2(x0 + (right ? 0.2f : 0f), y0 + (up ? 0.5f : 0f)); nor[i * 4 + q] = Vector3.back; }
                var o = i * 4; var t = i * 6; tri[t] = o; tri[t + 1] = o + 3; tri[t + 2] = o + 1; tri[t + 3] = o + 3; tri[t + 4] = o; tri[t + 5] = o + 2;
            }
            var m = new Mesh { name = "Price " + cost, vertices = v, uv = uv, normals = nor, triangles = tri }; m.RecalculateBounds(); m.RecalculateTangents(); var g = new GameObject("Price", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(sign, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            g.GetComponent<MeshFilter>().sharedMesh = m; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = figures; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return m;
        }
        void OnDestroy() => Destroy(_price);

        void Update()
        {
            var view = Local.View; if (!view) return; var d = Vector3.Distance(view.transform.position, transform.position); var near = Mathf.InverseLerp(From, Full, d); var k = near <= 0f ? 1f : Mathf.Lerp(1f, Strong, near * near * (3f - 2f * near)) * (1f + 0.16f * near * Mathf.Sin(Time.time * 2.4f)); if (Mathf.Abs(k - _shown) < 0.01f) return;
            _shown = k; if (k == 1f) { foreach (var r in _chalk) r.SetPropertyBlock(null); return; } _block.SetVector(Emission, _shine * k); foreach (var r in _chalk) r.SetPropertyBlock(_block);
        }
    }
}
