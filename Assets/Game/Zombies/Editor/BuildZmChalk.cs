using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Draws every buyable gun in chalk: photographs the world model side-on, traces its outline and main edges with an uneven stroke on a patch of wall rubbed dark, and saves a quad prefab at life size (Chalk_).
    /// Signs does the same for the guns on the walls of a map with ZmShop.signs, larger than life and with a thick line (Sign_), and writes the figures for their prices.
    /// </summary>
    public static class BuildZmChalk
    {
        const string Dir = "Assets/Game/Zombies/Art/Chalk", Out = "Assets/Game/Zombies/Resources/Zm"; const int W = 1024, H = 384; const float Metres = 1.35f;

        [MenuItem("Hardscope/Zombies/Build Chalk")]
        public static void Build()
        {
            Directory.CreateDirectory(Dir); Directory.CreateDirectory(Out); AssetDatabase.Refresh(); var n = 0; var c = WeaponCatalog.Instance; if (!c) { Debug.Log("[HS] no weapon catalog yet, no chalk"); return; }
            foreach (var w in c.weapons) if (w && w.worldPrefab && w.weaponClass != WeaponClass.Melee) { Draw(w.id, w.worldPrefab, Quaternion.LookRotation(Vector3.right), 1f); n++; }
            var frag = WeaponCatalog.Get("frag"); if (frag && frag.worldPrefab) { Draw("frag", frag.worldPrefab, Quaternion.identity, 2.4f, 2.4f); n++; Frags(frag.worldPrefab); }
            AssetDatabase.SaveAssets(); Debug.Log($"[HS] chalk outlines: {n}"); Signs();
        }

        /// <summary>The guns that hang on a wall somewhere, as signs.</summary>
        [MenuItem("Hardscope/Zombies/Build Chalk Signs")]
        public static void Signs()
        {
            AssetDatabase.Refresh(); var guns = new HashSet<string>(); foreach (var f in Directory.GetFiles(Out, "Rules_*.json")) { var shop = ZmSheet.Read(File.ReadAllText(f)).shop; if (shop.signs) foreach (var w in shop.walls) if (w.look != "cage") guns.Add(w.gun); }
            foreach (var id in guns) { var w = WeaponCatalog.Get(id); if (w && w.worldPrefab) Draw(id, w.worldPrefab, id == "frag" ? Quaternion.identity : Quaternion.LookRotation(Vector3.right), 1f, 1f, true); } Figures(); AssetDatabase.SaveAssets(); Debug.Log($"[HS] chalk signs: {string.Join(", ", guns)}");
        }

        /// <summary>size: 1 = as big as the real thing. A grenade that small is a white dot from across the room, so it is drawn larger.</summary>
        static void Draw(string id, GameObject prefab, Quaternion turn, float zoom, float size = 1f, bool sign = false)
        {
            var stage = new Vector3(0, 500, 0); var g = Object.Instantiate(prefab, stage, turn); foreach (var l in g.GetComponentsInChildren<LODGroup>()) l.ForceLOD(0); var first = true; var b = new Bounds(); foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            // Two looks: a flat white one for the silhouette, a depth-shaded one for the lines inside it.
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = Metres * H / W / 2f / zoom;
            // A sign: 1.6 times the gun, a revolver a little more and a long rifle a little less, and the picture ends close around it. px: pixels of the picture on a metre of wall.
            var wide = Metres / zoom * size; if (sign) { var times = Mathf.Clamp(b.size.x * 1.6f, id == "frag" ? 0.34f : 0.74f, 1.3f) / b.size.x; wide = Mathf.Max(b.size.x * times / 0.86f, b.size.y * times / 0.82f * W / H); cam.orthographicSize = wide / times * H / W / 2f; } var px1 = sign ? W / wide : W / Metres; var fine = W / Metres / px1; cam.transform.SetPositionAndRotation(b.center + Vector3.forward * 3f, Quaternion.LookRotation(Vector3.back)); cam.nearClipPlane = 0.1f; cam.farClipPlane = 6f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowHDR = false;
            var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.transform.rotation = Quaternion.Euler(50, 200, 0); key.intensity = 2.4f; key.shadows = LightShadows.None; var lit = Read(cam); var flat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); foreach (var r in g.GetComponentsInChildren<Renderer>()) { var m = new Material[r.sharedMaterials.Length]; for (var i = 0; i < m.Length; i++) m[i] = flat; r.sharedMaterials = m; } var mask = Read(cam);
            Object.DestroyImmediate(g); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(key.gameObject);

            var px = new Color32[W * H]; var seed = 0; foreach (var ch in id) seed = (seed * 31 + ch) % 97; float M(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? 0f : mask[y * W + x].r; float L(int x, int y) => lit[Mathf.Clamp(y, 0, H - 1) * W + Mathf.Clamp(x, 0, W - 1)].grayscale;
            for (var y = 0; y < H; y++)
                for (var x = 0; x < W; x++)
                {
                    // The hand wobbles: sample a little off, by slow noise.
                    float gx = x * fine, gy = y * fine; var wx = x + (int)((Mathf.PerlinNoise(gx * 0.012f + seed, gy * 0.012f) - 0.5f) * 9f / fine); var wy = y + (int)((Mathf.PerlinNoise(gx * 0.012f, gy * 0.012f + seed) - 0.5f) * 9f / fine); var here = M(wx, wy); var near = 0f; var r = (sign ? 0.0125f * px1 : 4f) + (sign ? 0.004f * px1 : 2.6f) * Mathf.PerlinNoise(gx * 0.03f, gy * 0.03f + seed);
                    bool Around(float far) { for (var a = 0; a < 8; a++) if (M(wx + (int)(Mathf.Cos(a * Mathf.PI / 4f) * far), wy + (int)(Mathf.Sin(a * Mathf.PI / 4f) * far)) > 0.5f) return true; return false; }
                    for (var a = 0; a < 12; a++) { var t = a * Mathf.PI / 6f; near = Mathf.Max(near, Mathf.Abs(M(wx + (int)(Mathf.Cos(t) * r), wy + (int)(Mathf.Sin(t) * r)) - here)); }
                    var line = near > 0.5f ? 1f : 0f; var e = sign ? 4 : 2; if (here > 0.5f) { var edge = Mathf.Abs(L(wx + e, wy) - L(wx - e, wy)) + Mathf.Abs(L(wx, wy + e) - L(wx, wy - e)); line = Mathf.Max(line, Mathf.Clamp01((edge - 0.16f) * 4f) * 0.62f); }
                    // Chalk skips over the grain of the wall and leaves a little dust around the line. The wall is rubbed dark inside the outline and a finger's breadth around it: that keeps the gun readable on pale plaster and white tiles.
                    var grain = Grain(gx, gy, seed); var chalk = Mathf.Clamp01(line * Mathf.Clamp01((grain - 0.2f) * 3.4f) + (near > 0.2f ? 0.05f : 0f) * grain); var rubbed = here > 0.5f ? 0.55f + 0.25f * grain : Around(sign ? r + 0.006f * px1 : 9f) ? 0.3f + 0.25f * grain : Around(sign ? r + 0.02f * px1 : 16f) ? 0.22f * grain : 0f; var alpha = chalk + rubbed * (1f - chalk); var tone = alpha > 0f ? Mathf.Lerp(0.07f, 1f, chalk / alpha) : 1f; px[y * W + x] = new Color(tone, tone, tone, alpha);
                }
            var name = sign ? "Sign_" + id : "Chalk_" + id; Quad(name, Chalked(name, px, W, H, $"{Dir}/M_{name}.mat"), wide);
        }

        /// <summary>Chalk skips over the grain of the wall. In steps of a drawing at life size.</summary>
        static float Grain(float x, float y, float seed) => Mathf.PerlinNoise(x * 0.55f, y * 0.55f + seed) * 0.6f + Mathf.PerlinNoise(x * 0.13f + 9f, y * 0.17f) * 0.55f;

        /// <summary>Saves the picture and a material that shows it: lit, see-through, with a faint glow of its own.</summary>
        static Material Chalked(string name, Color32[] px, int w, int h, string mp)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply(); var path = $"{Dir}/T_{name}.png"; File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex); AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path); if (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 6; ti.SaveAndReimport(); }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp); if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
            var drawing = AssetDatabase.LoadAssetAtPath<Texture2D>(path); mat.SetTexture("_BaseMap", drawing); mat.SetColor("_BaseColor", new Color(0.93f, 0.91f, 0.85f, 1f)); mat.SetFloat("_Smoothness", 0.05f); mat.SetFloat("_Surface", 1); mat.SetOverrideTag("RenderType", "Transparent"); mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); mat.SetFloat("_ZWrite", 0); mat.SetFloat("_BlendModePreserveSpecular", 0); mat.DisableKeyword("_ALPHAPREMULTIPLY_ON"); mat.SetFloat("_SpecularHighlights", 0); mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); mat.SetFloat("_EnvironmentReflections", 0); mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); mat.renderQueue = (int)RenderQueue.Transparent - 10; mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.SetShaderPassEnabled("ShadowCaster", false);
            // A faint glow of its own, so a wall-buy can be found in a dark ward.
            mat.Glow(new Color(0.26f, 0.25f, 0.22f), drawing);
            return mat;
        }

        static void Quad(string name, Material mat, float wide)
        {
            var root = new GameObject(name); var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "Drawing"; q.transform.SetParent(root.transform, false); q.transform.localRotation = Quaternion.Euler(0, 180, 0); q.transform.localScale = new Vector3(wide, wide * H / W, 1); var qr = q.GetComponent<MeshRenderer>(); qr.sharedMaterial = mat; qr.shadowCastingMode = ShadowCastingMode.Off;
            PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{name}.prefab"); Object.DestroyImmediate(root);
        }

        // ---- figures: strokes of a hand in a box of 1 x 1, y up. One stroke is one array; where two meet there is a corner.
        static readonly float[][][] Strokes =
        {
            new[] { new[] { .56f, .88f, .36f, .80f, .26f, .52f, .33f, .22f, .50f, .12f, .68f, .22f, .75f, .50f, .68f, .78f, .52f, .89f } },
            new[] { new[] { .34f, .70f, .54f, .88f }, new[] { .54f, .88f, .53f, .50f, .51f, .11f } },
            new[] { new[] { .27f, .70f, .36f, .84f, .54f, .88f, .71f, .77f, .68f, .56f, .48f, .33f, .26f, .13f }, new[] { .26f, .13f, .50f, .15f, .77f, .13f } },
            new[] { new[] { .28f, .82f, .50f, .88f, .70f, .75f, .62f, .57f, .44f, .52f }, new[] { .44f, .52f, .67f, .47f, .74f, .29f, .58f, .13f, .27f, .17f } },
            new[] { new[] { .56f, .88f, .40f, .62f, .23f, .38f }, new[] { .23f, .38f, .50f, .37f, .79f, .39f }, new[] { .63f, .64f, .61f, .38f, .60f, .11f } },
            new[] { new[] { .73f, .87f, .54f, .86f, .35f, .87f }, new[] { .35f, .87f, .32f, .70f, .31f, .54f }, new[] { .31f, .54f, .54f, .58f, .73f, .42f, .69f, .21f, .49f, .12f, .26f, .18f } },
            new[] { new[] { .67f, .87f, .44f, .70f, .29f, .44f, .32f, .20f, .52f, .12f, .71f, .24f, .69f, .43f, .51f, .50f, .32f, .39f } },
            new[] { new[] { .24f, .85f, .50f, .86f, .77f, .87f }, new[] { .77f, .87f, .60f, .52f, .45f, .11f } },
            new[] { new[] { .67f, .76f, .50f, .88f, .33f, .75f, .41f, .58f, .60f, .45f, .71f, .28f, .51f, .12f, .29f, .26f, .38f, .45f, .60f, .59f, .67f, .76f } },
            new[] { new[] { .69f, .66f, .52f, .51f, .32f, .62f, .35f, .82f, .54f, .89f, .69f, .78f, .69f, .62f }, new[] { .69f, .66f, .67f, .40f, .58f, .11f } },
        };
        /// <summary>The ten figures in one picture, 5 beside each other, 0 to 4 in the upper row (ZmSign.Price).</summary>
        static void Figures()
        {
            const int Fw = 1024, Fh = 512; var px = new Color32[Fw * Fh]; const float cw = Fw / 5f, ch = Fh / 2f, thick = 12.5f; for (var i = 0; i < px.Length; i++) px[i] = new Color(1, 1, 1, 0);
            for (var d = 0; d < 10; d++)
            {
                // The box is as wide as 0.8 of its height, as ZmSign lays them out.
                var lines = new List<Vector2[]>(); foreach (var s in Strokes[d]) { var p = Enumerable.Range(0, s.Length / 2).Select(i => new Vector2(s[i * 2] * cw, s[i * 2 + 1] * ch)).ToArray(); var l = new List<Vector2>(); for (var i = 0; i + 1 < p.Length; i++) for (var u = 0; u < 8; u++) l.Add(Curve(p[Mathf.Max(0, i - 1)], p[i], p[i + 1], p[Mathf.Min(p.Length - 1, i + 2)], u / 8f)); l.Add(p[^1]); lines.Add(l.ToArray()); }
                var x0 = Mathf.RoundToInt(d % 5 * cw); var y0 = d < 5 ? Fh / 2 : 0; for (var y = 2; y < ch - 2; y++) for (var x = 2; x < cw - 2; x++)
                {
                    float gx = (x + x0) * 0.62f, gy = (y + y0) * 0.62f; var at = new Vector2(x + (Mathf.PerlinNoise(gx * 0.05f, gy * 0.05f + d) - 0.5f) * 7f, y + (Mathf.PerlinNoise(gx * 0.05f + 5f, gy * 0.05f) - 0.5f) * 7f); var far = float.MaxValue; foreach (var l in lines) for (var i = 0; i + 1 < l.Length; i++) { var ab = l[i + 1] - l[i]; var t = Mathf.Clamp01(Vector2.Dot(at - l[i], ab) / Mathf.Max(0.001f, ab.sqrMagnitude)); far = Mathf.Min(far, (l[i] + ab * t - at).sqrMagnitude); } far = Mathf.Sqrt(far);
                    var r = thick * (0.8f + 0.4f * Mathf.PerlinNoise(gx * 0.03f, gy * 0.03f + d)); var grain = Grain(gx, gy, d); var chalk = Mathf.Clamp01(Mathf.Clamp01((r - far) / 1.6f) * Mathf.Clamp01((grain - 0.2f) * 3.4f) + (far < r * 1.4f ? 0.05f : 0f) * grain); var rubbed = far < r + 7f ? 0.3f + 0.25f * grain : far < r + 20f ? 0.22f * grain : 0f; var alpha = chalk + rubbed * (1f - chalk); var tone = alpha > 0f ? Mathf.Lerp(0.07f, 1f, chalk / alpha) : 1f; px[(y + y0) * Fw + x + x0] = new Color(tone, tone, tone, alpha);
                }
            }
            Chalked("Figures", px, Fw, Fh, Out + "/M_Figures.mat");
        }
        static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        /// <summary>Four grenades hung on nails, in a row under the drawing.</summary>
        static void Frags(GameObject one)
        {
            var root = new GameObject("Frags"); for (var i = 0; i < 4; i++) { var g = (GameObject)PrefabUtility.InstantiatePrefab(one, root.transform); foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false; g.transform.localPosition = new Vector3(-0.165f + i * 0.11f, (i & 1) * 0.02f - 0.25f, 0.01f); g.transform.localRotation = Quaternion.Euler(0, i * 47f, (i - 1.5f) * 4f); }
            PrefabUtility.SaveAsPrefabAsset(root, Out + "/Frags.prefab"); Object.DestroyImmediate(root);
        }

        static Color[] Read(Camera cam)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; for (var i = 0; i < 3; i++) cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = old; cam.targetTexture = null; var c = t.GetPixels(); Object.DestroyImmediate(t); rt.Release(); return c;
        }
    }
}
