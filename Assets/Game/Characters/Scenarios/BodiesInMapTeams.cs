using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// teams: a friend beside an enemy in the sun, in the shade and indoors at 5, 20 and 40 m, from the front, the side and behind, as large as on a screen 3456 pixels wide.
    /// cloth: uniforms in the sun at 1, 3 and 15 m. The spots are the same every time, so pictures from before and after a change can be laid side by side.
    /// -hsTry "name:1.1,1,0.75:0.2:0.5;..." takes the front and back views again with another colour of the enemy's cloth (times red, green, blue), strength of the light on the outline, share of its own hue and lift of dark places.
    /// </summary>
    public partial class BodiesInMap
    {
        const float Fov = 51f, Apart = 0.55f; const int ScreenHeight = 2234;
        enum Lit { Sun, Shade, Indoors }

        static readonly float[] Heights = { 0.3f, 1.0f, 1.7f };
        static bool Clear(Vector3 a, Vector3 b) => !Physics.SphereCast(a, 0.22f, b - a, out _, Vector3.Distance(a, b), Layers.SightMask | Layers.MoveMask, QueryTriggerInteraction.Ignore);
        static Lit? LightAt(Vector3[] feet, Vector3 toSun)
        {
            var open = feet.Sum(f => Heights.Count(h => Clear(f + Vector3.up * h, f + Vector3.up * h + toSun * 300f))); if (open == feet.Length * Heights.Length) return Lit.Sun; if (open > 0) return null;
            var roofs = feet.Count(f => !Clear(f + Vector3.up * 1.9f, f + Vector3.up * 14f)); return roofs == feet.Length ? Lit.Indoors : roofs == 0 ? Lit.Shade : null;
        }

        /// <summary>A place for two in this light, seen freely from d metres away: sets the stage there. sunFront: with the sun behind the viewer.</summary>
        bool Find(Lit want, float d, bool sunFront = false)
        {
            var nav = NavMesh.CalculateTriangulation(); var r = new System.Random(11); var v = nav.vertices; var tri = nav.indices; var size = new float[tri.Length / 3]; var sum = 0f; for (var i = 0; i < size.Length; i++) size[i] = sum += Vector3.Cross(v[tri[i * 3 + 1]] - v[tri[i * 3]], v[tri[i * 3 + 2]] - v[tri[i * 3]]).magnitude;
            var sun = -UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type == LightType.Directional).OrderByDescending(l => l.intensity).First().transform.forward;
            for (var n = 0; n < 12000; n++)
            {
                var k = Array.BinarySearch(size, (float)r.NextDouble() * sum); k = Mathf.Min(k < 0 ? ~k : k, size.Length - 1) * 3; float a = (float)r.NextDouble(), b = (float)r.NextDouble(); if (a + b > 1) { a = 1 - a; b = 1 - b; } var face = Quaternion.Euler(0, r.Next(16) * 22.5f, 0);
                if (!Floor(v[tri[k]] + (v[tri[k + 1]] - v[tri[k]]) * a + (v[tri[k + 2]] - v[tri[k]]) * b + Vector3.up * 0.5f, out var p) || p.y > 5f || !NavMesh.SamplePosition(p - face * Vector3.forward * d, out var hit, 0.8f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - p.y) > 0.9f || sunFront && Vector3.Dot(face * Vector3.forward, sun) > -0.45f) continue;
                var feet = new[] { p, p + face * new Vector3(-Apart, 0, 0), p + face * new Vector3(Apart, 0, 0) }; if (feet.Any(f => !Floor(f + Vector3.up * 0.5f, out var g) || Mathf.Abs(g.y - p.y) > 0.12f || Physics.CheckCapsule(f + Vector3.up * 0.5f, f + Vector3.up * 1.6f, 0.35f, Layers.MoveMask))) continue;
                var eye = hit.position + Vector3.up * 1.62f; if (feet.Any(f => Heights.Any(h => !Clear(eye, f + Vector3.up * h))) || LightAt(feet, sun) != want) continue;
                if (Seen(eye, p) < 0.9f || want == Lit.Sun && Seen(p + Vector3.up + sun * 150f, p, true) < 0.95f) continue;
                _o = hit.position; var flat = p - _o; flat.y = 0; _face = Quaternion.LookRotation(flat); _far = flat.magnitude; return true;
            }
            return false;
        }
        float _far;

        /// <summary>How much of a place for two can be seen from here. Decoration without a collider stops no ray, so this looks: a board stands in for the two, black and then shining, and counts where the picture changes with it.</summary>
        float Seen(Vector3 from, Vector3 place, bool parallel = false)
        {
            const int n = 64; const float w = 0.85f, h = 0.75f; var at = place + Vector3.up * (0.3f + h); var look = Quaternion.LookRotation(at - from); 
            var mesh = new Mesh { vertices = new[] { new Vector3(-w, -h), new Vector3(-w, h), new Vector3(w, h), new Vector3(w, -h) }, normals = Enumerable.Repeat(Vector3.back, 4).ToArray(), tangents = Enumerable.Repeat(new Vector4(1, 0, 0, -1), 4).ToArray(), uv = new Vector2[4], colors32 = new Color32[4], triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            var board = new GameObject("Board"); board.transform.SetPositionAndRotation(at, look); board.AddComponent<MeshFilter>().sharedMesh = mesh; var m = new Material(UnityEngine.Shader.Find("Hardscope/Character")); board.AddComponent<MeshRenderer>().sharedMaterial = m; m.SetFloat("_Cull", 0);
            var rt = RenderTexture.GetTemporary(n, n, 24, RenderTextureFormat.ARGB32); var px = new Texture2D(n, n, TextureFormat.RGBA32, false); var was = (_cam.orthographic, _cam.fieldOfView, _cam.farClipPlane); var data = _cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false;
            _cam.transform.SetPositionAndRotation(from, look); _cam.orthographic = parallel; _cam.orthographicSize = 1f; _cam.fieldOfView = 2 * Mathf.Atan(1f / Vector3.Distance(from, at)) * Mathf.Rad2Deg; _cam.farClipPlane = 400f; _cam.targetTexture = rt;
            Color32[] Shoot(float shine) { m.SetColor("_GlowColor", Color.white * shine); m.SetColor("_BaseColor", shine > 0 ? Color.white : Color.black); _cam.Render(); RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, n, n), 0, 0); RenderTexture.active = null; return px.GetPixels32(); }
            var dark = Shoot(0f); var lit = Shoot(30f); var changed = 0; for (var i = 0; i < dark.Length; i++) if (lit[i].r + lit[i].g + lit[i].b - dark[i].r - dark[i].g - dark[i].b > 45) changed++;
            _cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); (_cam.orthographic, _cam.fieldOfView, _cam.farClipPlane) = was; data.renderPostProcessing = true; UnityEngine.Object.DestroyImmediate(board); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(m); UnityEngine.Object.Destroy(px); return changed / (n * n * w * h);
        }

        /// <summary>The middle of the screen, w x h metres of it at distance d, with the pixels and the level of detail it has in play.</summary>
        void Cut(string name, float side, float up, float d, float w, float h, float from = 0)
        {
            var perMetre = ScreenHeight / (2 * d * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad)); var lod = QualitySettings.lodBias; QualitySettings.lodBias = lod * h * perMetre / ScreenHeight;
            Eye(side, 1.62f, from, side, up, from + d, 2 * Mathf.Atan(h * 0.5f / d) * Mathf.Rad2Deg); _t.Shot(name, _cam, Mathf.CeilToInt(w * perMetre), Mathf.CeilToInt(h * perMetre)); QualitySettings.lodBias = lod;
        }
        DummyActor Man(float side, float ahead, float yaw, Team team, int skin) { var a = Put("Soldier", side, ahead, yaw, skin, team); a.Soldier.SetWeapon(WeaponCatalog.Get(skin % 2 == 0 ? "carbine" : "ak")); return a; }

        IEnumerator Teams()
        {
            var tries = (ScenarioRunner.Arg("-hsTry") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':')).ToArray(); var n = 0; float F(string x) => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
            var onlyLit = ScenarioRunner.Arg("-hsLit"); foreach (Lit lit in Enum.GetValues(typeof(Lit))) { if (onlyLit != null && lit.ToString() != onlyLit) continue; foreach (var want in new[] { 5f, 20f, 40f })
            {
                var d = want; while (d > want * 0.5f && !Find(lit, d)) d -= 2f; if (d <= want * 0.5f) { _t.Log($"no place {lit} at {want} m in {_map}"); continue; }
                _t.Log($"{_map} {lit} {want} m: seen from {_o} looking {_face.eulerAngles.y:0}, {_far:0.0} m");
                for (var view = 0; view < 3; view++, n++)
                {
                    UnityEngine.Random.InitState(n); var left = n * 5 % 7 % 2 == 0 ? -1 : 1; var both = new[] { Man(left * Apart, _far, view * 90, Team.Alpha, n), Man(-left * Apart, _far, view * 90, Team.Bravo, n + n / 4) }; yield return new WaitForSeconds(0.4f);
                    var name = $"{_map}_{lit}_{want:00}_{view}_{(left < 0 ? "FE" : "EF")}"; Cut(name, 0, 0.95f, _far, 2.4f, 2.2f);
                    if (view != 1) foreach (var x in tries) { var m = both[1].Soldier.Rig.Material; var c = x[1].Split(',').Select(F).ToArray(); m.SetColor("_ClothTint", new Color(c[0], c[1], c[2]).gamma); m.SetFloat("_Fill", F(x[2])); if (x.Length > 3) m.SetFloat("_Own", F(x[3])); if (x.Length > 4) m.SetFloat("_Lift", F(x[4])); Cut($"{name}_{x[0]}", 0, 0.95f, _far, 2.4f, 2.2f); }
                    Clear(); yield return null;
                }
            } }
        }

        /// <summary>line: all four enemies beside each other, front and back, and one of each side at 5 and 15 m, in the darkest place under a roof (the shed of Drydock), in the shade and in the sun. -hsTry works here too.</summary>
        IEnumerator Line()
        {
            foreach (Lit lit in new[] { Lit.Indoors, Lit.Shade, Lit.Sun })
            {
                if (!(lit == Lit.Indoors && Darkest()) && !Find(lit, 8f)) { _t.Log($"no place {lit} in {_map}"); continue; }
                _t.Log($"{_map} line {lit}: from {_o} looking {_face.eulerAngles.y:0}, {_far:0.0} m");
                for (var pair = 0; pair < 2; pair++) foreach (var back in new[] { 0, 180 })
                {
                    var men = new[] { Man(-Apart, _far, back + 15, Team.Bravo, pair * 2), Man(Apart, _far, back - 15, Team.Bravo, pair * 2 + 1) }; yield return new WaitForSeconds(0.4f); Cut($"{_map}_{lit}_line{pair}_{(back == 0 ? "front" : "back")}", 0, 0.95f, 5f, 2.3f, 2.1f, _far - 5f);
                    if (back == 0 && pair == 0) Tried(men, $"{_map}_{lit}_line{pair}_front", 5f); Clear(); yield return null;
                }
                var two = new[] { Man(-Apart, _far, 20, Team.Alpha, 0), Man(Apart, _far, -160, Team.Bravo, 0) }; yield return new WaitForSeconds(0.4f); foreach (var d in new[] { 5f, 15f }) Cut($"{_map}_{lit}_two_{d:00}", 0, 0.95f, d, 2.3f, 2.1f, _far - d); Clear(); yield return null;
            }
        }
        void Tried(DummyActor[] men, string name, float d)
        {
            float F(string x) => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
            foreach (var x in (ScenarioRunner.Arg("-hsTry") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':'))) { foreach (var a in men) { var m = a.Soldier.Rig.Material; m.SetFloat("_Fill", F(x[2])); if (x.Length > 3) m.SetFloat("_Own", F(x[3])); if (x.Length > 4) m.SetFloat("_Lift", F(x[4])); } Cut($"{name}_{x[0]}", 0, 0.95f, d, 2.3f, 2.1f, _far - d); }
        }
        /// <summary>Where the bots of film A29 fought: the aisle of the shed, away from its doors.</summary>
        bool Darkest() { if (_map != "MP_Drydock") return false; _o = new Vector3(-19.2f, 0, 19.85f); _face = Quaternion.Euler(0, 90, 0); _far = 16f; return true; }

        IEnumerator Cloth()
        {
            if (!Find(Lit.Sun, 15f, true)) { _t.Log("no sunny place in " + _map); yield break; } var ahead = _far;
            for (var i = 0; i < 9; i += 2) { for (var k = 0; k < 2; k++) Man(k - 0.5f, ahead, -20, i + k < 5 ? Team.Alpha : Team.Bravo, i + k < 5 ? i + k : i + k - 5); yield return new WaitForSeconds(0.4f); Cut($"{_map}_cloth{i}_03", 0, 0.95f, 3f, 2.2f, 2.0f, ahead - 3f); if (i is 0 or 4 or 6) Cut($"{_map}_cloth{i}_15", 0, 0.95f, 15f, 2.2f, 2.0f, ahead - 15f); foreach (var k in new[] { -0.5f, 0.5f }) Cut($"{_map}_cloth{i}_01{(k < 0 ? "a" : "b")}", k, 1.05f, 1f, 0.5f, 0.5f, ahead - 1f); Clear(); yield return null; }
        }
    }
}
