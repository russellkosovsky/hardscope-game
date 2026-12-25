using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The hound's teeth. The body it was made from has none, and it leaps at the player's face with its mouth open. Two rows of bone, one on the skull and one on the jaw, the same for every hound, in the skin's own shader.</summary>
    static class HoundTeeth
    {
        // Along the lip on one side, front to back: x, y and z where the tooth grows out of the gum, its length, its radius. Of the body as it was built, before it is scaled to its size.
        static readonly float[] Upper = { 0.0045f, 0.608f, 0.706f, 0.0105f, 0.0034f, 0.0125f, 0.607f, 0.702f, 0.0125f, 0.0037f, 0.0225f, 0.606f, 0.688f, 0.033f, 0.0062f, 0.0325f, 0.600f, 0.660f, 0.0125f, 0.005f, 0.0385f, 0.604f, 0.641f, 0.0165f, 0.006f, 0.0425f, 0.611f, 0.619f, 0.0185f, 0.0068f, 0.0455f, 0.617f, 0.596f, 0.0135f, 0.0066f };
        static readonly float[] Lower = { 0.0045f, 0.598f, 0.664f, 0.0105f, 0.0031f, 0.0110f, 0.598f, 0.660f, 0.0115f, 0.0033f, 0.0185f, 0.599f, 0.650f, 0.0265f, 0.0055f, 0.0265f, 0.603f, 0.630f, 0.0120f, 0.005f, 0.0325f, 0.607f, 0.611f, 0.0140f, 0.0058f, 0.0365f, 0.612f, 0.590f, 0.0120f, 0.0060f };
        static Mesh _upper, _lower; static Texture2D _dull; static MaterialPropertyBlock _look;

        /// <summary>head, jaw: the bones, whose own turn is none in the pose the body was built in. at: where they lie in it.</summary>
        public static Renderer[] Give(Transform head, Vector3 headAt, Transform jaw, Vector3 jawAt, Material skin)
        {
            if (!_upper) { _upper = Row(Upper, headAt, -1f); _lower = Row(Lower, jawAt, 1f); _dull = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { name = "Teeth" }; _dull.SetPixel(0, 0, new Color(0f, 1f, 0f, 0.72f)); _dull.Apply(false, true); }
            _look ??= new MaterialPropertyBlock(); _look.SetTexture("_BaseMap", Texture2D.whiteTexture); _look.SetTexture("_BumpMap", Texture2D.normalTexture); _look.SetTexture("_MasMap", _dull); _look.SetColor("_SkinTint", new Color(0.78f, 0.7f, 0.52f)); _look.SetFloat("_Blood", 0.42f); _look.SetFloat("_Dirt", 0.3f); return new[] { Hang(head, _upper, skin), Hang(jaw, _lower, skin) };
        }
        static Renderer Hang(Transform bone, Mesh mesh, Material skin)
        {
            var g = new GameObject("Teeth") { layer = bone.gameObject.layer }; g.transform.SetParent(bone, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = skin; r.SetPropertyBlock(_look); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return r;
        }

        static Mesh Row(float[] teeth, Vector3 bone, float way)
        {
            const int sides = 7, rings = 4; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (var k = 0; k < teeth.Length; k += 5)
                for (var side = -1; side <= 1; side += 2)
                {
                    var root = new Vector3(teeth[k] * side, teeth[k + 1] - way * 0.004f, teeth[k + 2]) - bone; var length = teeth[k + 3] + 0.004f; var radius = teeth[k + 4]; var from = v.Count;
                    for (var r = 0; r <= rings; r++)
                    {
                        // Tapers to a point and leans back into the mouth, the more the longer it is.
                        var u = r / (float)rings; var wide = radius * Mathf.Pow(1f - u * 0.985f, 0.75f); var middle = root + new Vector3(-side * 0.12f * u * length, way * u * length, -0.3f * u * u * length);
                        for (var s = 0; s < sides; s++) { var a = s * Mathf.PI * 2f / sides; v.Add(middle + new Vector3(Mathf.Cos(a) * wide, 0f, Mathf.Sin(a) * wide * 1.25f)); uv.Add(new Vector2(k * 0.031f + side * 0.21f + s * 0.004f, u * 0.09f)); }
                        for (var s = 0; r > 0 && s < sides; s++) { int a = from + (r - 1) * sides + s, b = from + (r - 1) * sides + (s + 1) % sides, c = a + sides, d = b + sides; t.AddRange(way < 0f ? new[] { a, b, c, b, d, c } : new[] { a, c, b, b, c, d }); }
                    }
                }
            var m = new Mesh { name = "HoundTeeth" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.colors32 = new Color32[v.Count]; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
    }
}
