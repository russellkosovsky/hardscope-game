using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// skin: three faces side by side under a grey card, in the lights of this map (Spots). Every face is drawn twice in the same moment, as it is and with a base colour of 18 % grey: the grey one shows the light alone,
    /// so the log tells what the light does (card, light), what the skin itself is (skin = face / light, linear; the last look must be that of a living man) and what arrives on the screen (picture).
    /// -hsFaces "Alpha_2,Alpha_1,Undead_Groundsman;Bravo_1,Bravo_4,Alpha_5" picks other bodies; every group after the first stands only in the first place of a map. -hsLooks "before=dir;after=dir" draws them again with the T_name_BC files of those folders, same pose, same light. -hsWide 3200: larger pictures.
    /// </summary>
    public partial class BodiesInMap
    {
        /// <summary>Where the middle one stands, which way the viewer looks (degrees) and from how far.</summary>
        IEnumerable<(string name, Vector3 at, float yaw, float back)> Spots()
        {
            var own = (ScenarioRunner.Arg("-hsSpots") ?? "").Split(';').Select(x => x.Split(':')).Where(x => x[0] == _map).ToArray(); foreach (var s in own) { var f = s[2].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); yield return (s[1], new Vector3(f[0], f[1], f[2]), f[3], f[4]); }
            if (own.Length > 0) yield break;
            if (_map == "MainMenu") { yield return ("Room", new Vector3(3.4f, 0, 0.4f), 0, 2.9f); yield break; }
            if (_map == "ZM_Blackridge") { foreach (var (name, at, yaw) in Lights()) yield return (name, at, yaw + 180f, 3.4f); yield break; }
            if (_map == "MP_Outpost") yield return ("Tent", new Vector3(16.43f, 0.06f, -7.8f), 270f, 3.4f);
            foreach (var lit in new[] { Lit.Sun, Lit.Shade, Lit.Indoors }) if (Find(lit, 4f, lit == Lit.Sun)) yield return (lit.ToString(), _o + _face * Vector3.forward * _far, _face.eulerAngles.y, 3.4f);
        }

        static readonly string[] Bare = { "Alpha_1", "Alpha_2", "Alpha_3", "Alpha_4" };      // the others wear a mask over the part that is measured

        static Texture2D Plain(Color c) { var t = new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true); t.SetPixel(0, 0, c); t.Apply(); return t; }
        DummyActor Face(string body, float side)
        {
            for (var seed = 0; ; seed++)
            {
                var dead = body.StartsWith("Undead_"); var a = Put(dead ? "Undead_Walker" : "Soldier", side, 0, 0, seed, body.StartsWith("Bravo") ? Team.Bravo : Team.Alpha); if ((dead ? ((UndeadBody)a.Undead).Rig : a.Soldier.Rig).Body.name != body && seed < 200) { _made.Remove(a.gameObject); a.gameObject.SetActive(false); UnityEngine.Object.Destroy(a.gameObject); continue; }
                var p = a.transform.position; p.y = _o.y; a.transform.position = p; a.AimWeight = 0.3f; if (!dead) a.Soldier.SetWeapon(WeaponCatalog.Get("carbine")); return a;
            }
        }

        /// <summary>The light itself, before exposure, grade and tone curve.</summary>
        Color[] Light(int w, int h)
        {
            var urp = UniversalRenderPipeline.asset; var depth = urp.hdrColorBufferPrecision; urp.hdrColorBufferPrecision = HDRColorBufferPrecision._64Bits; var data = _cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; var rt = Capture.Target(w, h); var old = _cam.targetTexture; _cam.targetTexture = rt; Capture.Draw(_cam); _cam.targetTexture = old; data.renderPostProcessing = true; urp.hdrColorBufferPrecision = depth;
            var flat = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); Graphics.Blit(rt, flat); var was = RenderTexture.active; RenderTexture.active = flat; var tex = new Texture2D(w, h, TextureFormat.RGBAHalf, false, true); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = was; var px = tex.GetPixels();
            UnityEngine.Object.Destroy(tex); rt.Release(); flat.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(flat); return px;
        }

        IEnumerator Skin()
        {
            int w = int.Parse(ScenarioRunner.Arg("-hsWide", "1600")), h = w / 2; var spots = Spots().ToArray(); _cam.aspect = 2; var groups = (ScenarioRunner.Arg("-hsFaces") ?? "Alpha_2,Alpha_1,Undead_Groundsman").Split(';').Select(x => x.Split(',')).ToArray(); var looks = (ScenarioRunner.Arg("-hsLooks") ?? "now=").Split(';').Select(x => x.Split('=')).ToArray();
            var grey = Plain(new Color(0.18f, 0.18f, 0.18f)); var matt = Plain(new Color(0, 1, 0, 0.1f)); var files = new Dictionary<string, Texture2D>(); static string Say(Color c) => FormattableString.Invariant($"{c.r:0.0000} {c.g:0.0000} {c.b:0.0000}  R/G {c.r / Mathf.Max(c.g, 1e-6f):0.00} R/B {c.r / Mathf.Max(c.b, 1e-6f):0.00}");
            Texture Wear(string dir, string body, Texture own)
            {
                if (dir.Length == 0) return own; var f = new[] { "jpg", "png" }.Select(e => $"{dir}/T_{body}_BC.{e}").FirstOrDefault(File.Exists); if (f == null) return own;
                if (!files.TryGetValue(f, out var t)) { t = new Texture2D(2, 2, TextureFormat.RGBA32, true, false) { anisoLevel = 4 }; t.LoadImage(File.ReadAllBytes(f)); files[f] = t; } return t;
            }
            foreach (var (spot, at, yaw, back) in spots) for (var g = 0; g < (spot == spots[0].name ? groups.Length : 1); g++)
            {
                var names = groups[g]; var place = g == 0 ? spot : spot + g; _o = at; _face = Quaternion.Euler(0, yaw, 0); _o = At(0, 0); var faces = names.Select((n, i) => Face(n, (i - (names.Length - 1) * 0.5f) * 0.66f)).ToArray(); var heads = faces.Select(a => a.Soldier ? a.Soldier.Rig : ((UndeadBody)a.Undead).Rig).ToArray(); var own = heads.Select(r => r.Material.GetTexture("_BaseMap")).ToArray();
                var card = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.Object.Destroy(card.GetComponent<Collider>()); card.transform.SetPositionAndRotation(_o + _face * new Vector3(0.33f, 1.88f, 0), _face); card.transform.localScale = Vector3.one * 0.16f; var m = new Material(UnityEngine.Shader.Find("Hardscope/Character")); m.SetTexture("_BaseMap", grey); m.SetTexture("_MasMap", matt); card.GetComponent<Renderer>().sharedMaterial = m; _made.Add(card);
                yield return new WaitForSeconds(1.2f); Eye(0, 1.5f, -back, 0, 1.5f, 0, 2 * Mathf.Atan(0.5f / back) * Mathf.Rad2Deg);
                for (var i = 0; i < 6; i++) { Capture.Render(_cam, 400, 200, false); yield return null; }
                // The lower half of a face, from the cheeks to the chin: the middle value of every colour, so eyes, straps and blood do not count.
                Color Median(Color[] px, Vector3 p, float r) { var s = _cam.WorldToViewportPoint(p); var n = Mathf.RoundToInt(r * h); int cx = (int)(s.x * w), cy = (int)(s.y * h); var all = new List<Color>(); for (var y = -n; y <= n; y++) for (var x = -n; x <= n; x++) if (x * x + y * y <= n * n && cx + x >= 0 && cx + x < w && cy + y >= 0 && cy + y < h) all.Add(px[(cy + y) * w + cx + x]); float Mid(Func<Color, float> f) => all.Select(f).OrderBy(v => v).ElementAt(all.Count / 2); return new Color(Mid(c => c.r), Mid(c => c.g), Mid(c => c.b)); }
                Vector3 Mouth(BodyRig r) => r[Bone.Head].position + r[Bone.Head].rotation * new Vector3(0, 0.045f, 0.09f) * r.Root.localScale.x;
                foreach (var r in heads) r.Material.SetTexture("_BaseMap", grey); var light = Light(w, h); var lit = heads.Select(r => Median(light, Mouth(r), 0.035f)).ToArray(); _t.Log($"{_map} {place} at {_o} yaw {yaw:0}: card {Say(Median(light, card.transform.position, 0.05f))}");
                foreach (var look in looks)
                {
                    for (var i = 0; i < heads.Length; i++) heads[i].Material.SetTexture("_BaseMap", Wear(look.Length > 1 ? look[1] : "", names[i], own[i])); var px = Light(w, h); var shown = Capture.Take(_cam, w, h, false); File.WriteAllBytes($"{_t.OutDir}/{_map}_{place}_{look[0]}.png", shown.EncodeToPNG()); var screen = shown.GetPixels().Select(c => c.linear).ToArray(); UnityEngine.Object.Destroy(shown);
                    if (look == looks[0]) _t.Log($"    card in the picture {Say(Median(screen, card.transform.position, 0.05f))}");
                    for (var i = 0; i < heads.Length; i++) { var p = Mouth(heads[i]); var c = Median(px, p, 0.035f); var skin = new Color(c.r / lit[i].r * 0.18f, c.g / lit[i].g * 0.18f, c.b / lit[i].b * 0.18f); _t.Log($"    {look[0],-7} {names[i],-18} light {Say(lit[i])} | skin {Say(skin)} | picture {Say(Median(screen, p, 0.035f))}"); if (look == looks[^1] && Bare.Contains(names[i])) _t.Expect(skin.r / skin.g is > 1.35f and < 2.1f, $"{_map} {place}: {names[i]} has the colour of a man, red : green {skin.r / skin.g:0.00}"); }
                }
                Clear(); yield return null;
            }
            _cam.ResetAspect(); foreach (var t in files.Values) UnityEngine.Object.Destroy(t);
        }
    }
}
