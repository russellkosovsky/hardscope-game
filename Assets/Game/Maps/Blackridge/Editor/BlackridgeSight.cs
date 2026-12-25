using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Can you see what is coming for you before the power is on? Puts one undead at the far end of each sight line and measures how much of its outline stands out from what is behind it,
    /// in brightness alone and with colour, how much of the picture and of the body is black (below 8 of 255), and how much brighter the same view gets with the power on. Run it after any change to lamps, bake, exposure or tone curve:
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.BlackridgeSight.Run -- -hsOut dir [-hsOnly ward,hall]
    /// Writes a picture per line and dir/sight.txt. Wanted: outline with colour 60 % or more, black 5 % or less.
    /// </summary>
    public static class BlackridgeSight
    {
        const int W = 1728, H = 1117; const float Eye = 1.68f, Fov = 57, Up = 4, Low = -2.6f;
        // Name, floor height, eye x z, undead x z.
        static readonly (string name, float y, float x, float z, float tx, float tz)[] Lines =
        {
            ("wardE", 0, -14.6f, -6.2f, -2.6f, -7.4f), ("wardW", 0, -2.4f, -6f, -14.2f, -6.7f), ("wardWin1", 0, -4.6f, -4.7f, -12.9f, -11.9f), ("wardWin3", 0, -13.8f, -5.6f, -3.8f, -12f),
            ("hallA_E", 0, -14.9f, -2f, 0.1f, -2.1f), ("hallA_W", 0, 0f, -2f, -14.9f, -2.1f), ("hallB_N", 0, -14f, 3f, -14f, 18f), ("hallB_S", 0, -14f, 12f, -14f, -3f),
            ("dinE", 0, 0.2f, -2.2f, 14.5f, -4.4f), ("dinSE", 0, 0.2f, -12.1f, 13.6f, -11.9f), ("dinW", 0, 14.6f, -3.2f, 0.2f, -5f), ("dinSW", 0, 13.6f, -3.6f, 2.3f, -11.8f),
            ("morgueW", 0, -14.2f, 14.5f, -23f, 14.5f), ("morgueNW", 0, -13.2f, 18.9f, -23.6f, 19.3f), ("morgueE", 0, -23.4f, 18.9f, -13f, 17.4f),
            ("upE", Up, 2.4f, -2f, 17.4f, -2f), ("upW", Up, 0f, -2f, -15f, -2f), ("upMid", Up, -14.8f, -2f, 0.2f, -2f), ("cells", Up, -1.8f, -8.2f, -14.6f, -8.2f), ("dayRoom", Up, 6.8f, -4.6f, 0.3f, -11.9f),
            ("boilerN", Low, -16.8f, 8.2f, -28.2f, 8.2f), ("boilerS", Low, -17f, 1.3f, -29f, 1.5f), ("gallery", Up, 17.5f, 3.2f, 17.5f, 16.8f), ("pit", 0, 10.6f, 10f, 20.4f, 10f),
            ("yardN", 0, -8.6f, 2.8f, -3.6f, 16.8f), ("yardW", 0, 9.6f, 5f, -6.4f, 5.6f), ("closeWard", 0, -10.4f, -4.7f, -9.7f, -5.9f), ("closeStair", 0, -14.9f, -5.3f, -13.7f, -5.9f), ("closeHall", 0, -14f, 6.4f, -14f, 7.8f)
        };

        public static void Run()
        {
            if (EditorSceneManager.GetActiveScene().name != "ZM_Blackridge") EditorSceneManager.OpenScene("Assets/Game/Maps/Blackridge/ZM_Blackridge.unity");
            var cam = new GameObject("SightCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.fieldOfView = Fov; cam.aspect = W / (float)H; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var urp = UniversalRenderPipeline.asset; var scale = urp.renderScale; urp.renderScale = 1; var dir = ScenarioRunner.Arg("-hsOut"); var only = ScenarioRunner.Arg("-hsOnly")?.Split(','); var report = new List<string>(); var seed = 0;
            foreach (var l in Lines)
            {
                seed += 7; if (only != null && !only.Any(l.name.StartsWith)) continue;
                var feet = new Vector3(l.tx, l.y, l.tz); var eye = new Vector3(l.x, l.y + Eye, l.z); if (Physics.Raycast(feet + Vector3.up, Vector3.down, out var ground, 2, 1)) feet = ground.point;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(feet + Vector3.up * 1.2f - eye)); BlackridgeCheck.Power(false); Snap(cam); BlackridgeCheck.Power(true); var lit = Luma(Snap(cam)); BlackridgeCheck.Power(false);
                var z = Object.Instantiate(Resources.Load<UndeadVisual>("Undead_Walker"), feet, Quaternion.LookRotation(Vector3.ProjectOnPlane(eye - feet, Vector3.up))); z.Randomize(seed); z.GetType().GetMethod("Settle").Invoke(z, new object[] { UndeadGait.Walk, seed * 0.13f, true });
                var png = Snap(cam); System.IO.File.WriteAllBytes($"{dir}/{l.name}.png", png); var y = Luma(png); var lab = Lab(png); var mask = Mask(z.gameObject, cam, out var box); var blocked = Physics.Linecast(eye, feet + Vector3.up * 1.2f, 1);
                double body = 0, back = 0; int edge = 0, seen = 0, hue = 0, n = 0, dark = 0; for (var i = 0; i < y.Length; i++) if (mask[i]) { body += y[i]; n++; if (y[i] < 8) dark++; }
                for (var v = 4; v < H - 4; v++) for (var u = 4; u < W - 4; u++)
                    {
                        var i = v * W + u; if (!mask[i] || mask[i - 1] && mask[i + 1] && mask[i - W] && mask[i + W]) continue;
                        float a = 0, b = 0; Vector3 la = default, lb = default; int na = 0, nb = 0; for (var dv = -3; dv <= 3; dv++) for (var du = -3; du <= 3; du++) { var j = i + dv * W + du; if (mask[j]) { a += y[j]; la += lab[j]; na++; } else { b += y[j]; lb += lab[j]; nb++; } }
                        if (nb == 0) continue; edge++; back += b / nb; if (Mathf.Abs(a / na - b / nb) >= 10) seen++; if ((la / na - lb / nb).magnitude >= 5) hue++;
                    }
                var black = 100f * y.Count(v => v < 8) / y.Length; var mean = y.Average(); report.Add($"{l.name,-9} {Vector3.Distance(eye, feet),4:0.0} m  outline {100f * seen / Mathf.Max(1, edge),3:0} %  with colour {100f * hue / Mathf.Max(1, edge),3:0} %  undead {body / Mathf.Max(1, n),3:0}, {100f * dark / Mathf.Max(1, n),2:0} % black  behind {back / Mathf.Max(1, edge),3:0}  black {black,4:0.0} %  mean {mean,3:0}  with power x{lit.Average() / mean:0.0}  box {box.x} {box.y} {box.width} {box.height}{(blocked ? "  BLOCKED" : "")}");
                Object.DestroyImmediate(z.gameObject);
            }
            urp.renderScale = scale; Object.DestroyImmediate(cam.gameObject); System.IO.File.WriteAllLines(dir + "/sight.txt", report); Debug.Log("[HS] SIGHT\n" + string.Join("\n", report));
        }

        static byte[] Snap(Camera cam) { for (var i = 0; i < 6; i++) Capture.Render(cam, 320, 206, false); return Capture.Render(cam, W, H, false); }
        static float[] Luma(byte[] png) { var t = new Texture2D(2, 2); t.LoadImage(png); var p = t.GetPixels32(); Object.DestroyImmediate(t); return p.Select(c => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b).ToArray(); }

        /// <summary>CIELAB, where a distance of 5 is seen at a glance in the dark as well as in the light.</summary>
        static Vector3[] Lab(byte[] png)
        {
            var t = new Texture2D(2, 2); t.LoadImage(png); var p = t.GetPixels32(); Object.DestroyImmediate(t); var lin = Enumerable.Range(0, 256).Select(i => Mathf.GammaToLinearSpace(i / 255f)).ToArray(); static float F(float v) => v > 0.008856f ? Mathf.Pow(v, 1 / 3f) : 7.787f * v + 16 / 116f;
            return p.Select(c => { float r = lin[c.r], g = lin[c.g], b = lin[c.b]; float x = F((0.4124f * r + 0.3576f * g + 0.1805f * b) / 0.9505f), y = F(0.2126f * r + 0.7152f * g + 0.0722f * b), z = F((0.0193f * r + 0.1192f * g + 0.9505f * b) / 1.089f); return new Vector3(116 * y - 16, 500 * (x - y), 200 * (y - z)); }).ToArray();
        }

        /// <summary>The pixels the body covers, from its posed mesh: a picture cannot tell where a black body ends in front of a black wall.</summary>
        static bool[] Mask(GameObject z, Camera cam, out RectInt box)
        {
            var mask = new bool[W * H]; int x0 = W, x1 = 0, y0 = H, y1 = 0; var mesh = new Mesh();
            foreach (var r in z.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!r.enabled) continue; r.BakeMesh(mesh, true); var m = r.transform.localToWorldMatrix; var p = mesh.vertices.Select(v => { var s = cam.WorldToViewportPoint(m.MultiplyPoint3x4(v)); return new Vector2(s.x * W, s.y * H); }).ToArray(); var t = mesh.triangles;
                for (var i = 0; i < t.Length; i += 3)
                {
                    Vector2 a = p[t[i]], b = p[t[i + 1]], c = p[t[i + 2]]; var area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); if (Mathf.Abs(area) < 1e-6f) continue;
                    for (var v = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y))); v <= Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y))); v++) for (var u = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x))); u <= Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x))); u++)
                        {
                            float px = u + 0.5f, py = v + 0.5f, e0 = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) / area, e1 = ((c.x - b.x) * (py - b.y) - (c.y - b.y) * (px - b.x)) / area, e2 = ((a.x - c.x) * (py - c.y) - (a.y - c.y) * (px - c.x)) / area; if (e0 < 0 || e1 < 0 || e2 < 0) continue;
                            mask[v * W + u] = true; x0 = Mathf.Min(x0, u); x1 = Mathf.Max(x1, u); y0 = Mathf.Min(y0, v); y1 = Mathf.Max(y1, v);
                        }
                }
            }
            Object.DestroyImmediate(mesh); box = new RectInt(x0, H - 1 - y1, x1 - x0, y1 - y0); return mask;
        }
    }
}
