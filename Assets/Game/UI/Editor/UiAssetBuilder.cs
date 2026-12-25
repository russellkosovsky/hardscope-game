using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Hardscope.EditorTools
{
    /// <summary>Turns the output of Tools/ui into the assets the interface loads. Re-runnable; existing assets are updated in place so references survive.</summary>
    public static class UiAssetBuilder
    {
        const string Dir = "Assets/Game/UI", Res = Dir + "/Resources";

        [MenuItem("Hardscope/UI/Build Assets")]
        public static void Build()
        {
            foreach (var t in new[] { "T_Icons", "T_Medals", "T_Blood" }) Import(t, true); foreach (var t in new[] { "T_Tally", "T_Grain" }) Import(t, false);
            Icons(); Settings(null);
            var chars = Characters(); var display = FontAsset("HS-Display", 88, 9, 2048, 1024, chars); var text = FontAsset("HS-Text", 64, 8, 1024, 2048, chars); var num = FontAsset("HS-Numerals", 160, 18, 1024, 512, " 0123456789+-−×/.,:%$xsm");
            display.fallbackFontAssetTable = new List<TMP_FontAsset> { text }; num.fallbackFontAssetTable = new List<TMP_FontAsset> { display }; EditorUtility.SetDirty(display); EditorUtility.SetDirty(num);
            var grain = Tex("T_Grain"); var th = Asset<UiTheme>(Res + "/UiTheme.asset"); th.display = display; th.text = text; th.numerals = num;
            th.displayWorld = TextMaterial("Display_World", display, 0.75f, 0); th.textWorld = TextMaterial("Text_World", text, 0.92f, 0); th.numeralsWorld = TextMaterial("Numerals_World", num, 0.7f, 0);
            th.displayWorn = TextMaterial("Display_Worn", display, 0.7f, 0.85f, grain); th.numeralsWorn = TextMaterial("Numerals_Worn", num, 0.7f, 0.9f, grain);
            th.shape = Mat("Shape", "Hardscope/UI/Shape"); th.medal = Mat("Medal", "Hardscope/UI/Medal"); th.tally = Mat("Tally", "Hardscope/UI/Tally"); th.hurt = Mat("Hurt", "Hardscope/UI/Hurt"); th.map = Mat("Map", "Hardscope/UI/Map"); th.strokes = Tex("T_Tally"); th.blood = Tex("T_Blood"); th.hurt.mainTexture = th.blood; th.tally.mainTexture = th.strokes;
            EditorUtility.SetDirty(th); Settings(text); AssetDatabase.SaveAssets(); Debug.Log("[HS] interface assets built");
        }

        static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Art/{n}.png");
        static T Asset<T>(string path) where T : ScriptableObject { Directory.CreateDirectory(Path.GetDirectoryName(path)); var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); } return a; }
        static void Import(string name, bool colour)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{Dir}/Art/{name}.png"); if (!ti) throw new Exception($"{name}.png is missing: run Tools/ui/art.py and textures.py");
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = colour && name != "T_Blood"; ti.alphaIsTransparency = false; ti.alphaSource = name is "T_Icons" or "T_Medals" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.mipmapEnabled = true; ti.streamingMipmaps = false; ti.mipMapBias = -0.4f; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 1; ti.maxTextureSize = 2048;
            ti.wrapMode = name == "T_Grain" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; ti.npotScale = TextureImporterNPOTScale.None; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
        }
        static Material Mat(string name, string shader)
        {
            var path = $"{Dir}/Materials/M_UI_{name}.mat"; Directory.CreateDirectory(Path.GetDirectoryName(path)); var s = Shader.Find(shader); if (!s) throw new Exception("no shader " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } else m.shader = s; EditorUtility.SetDirty(m); return m;
        }
        static Material TextMaterial(string name, TMP_FontAsset font, float shadow, float wear, Texture grain = null)
        {
            var m = Mat(name, "TextMeshPro/Mobile/Distance Field"); m.CopyPropertiesFromMaterial(font.material); m.EnableKeyword("UNDERLAY_ON"); m.SetColor("_UnderlayColor", new Color(0, 0, 0, shadow)); m.SetFloat("_UnderlayDilate", 0.42f); m.SetFloat("_UnderlaySoftness", 0.62f); m.SetFloat("_UnderlayOffsetY", -0.18f); m.SetFloat("_Wear", wear); if (grain) m.SetTexture("_GrainTex", grain);
            ShaderUtilities.UpdateShaderRatios(m); EditorUtility.SetDirty(m); return m;
        }

        [Serializable] class Sheet { public Cell[] sprites; }
        [Serializable] class Cell { public string name; public int x, y, w, h; }
        static void Icons()
        {
            var set = Asset<IconSet>(Res + "/IconSet.asset"); var path = AssetDatabase.GetAssetPath(set); foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite) UnityEngine.Object.DestroyImmediate(o, true); var all = new List<Sprite>();
            foreach (var sheet in new[] { "T_Icons", "T_Medals" })
                foreach (var c in JsonUtility.FromJson<Sheet>(File.ReadAllText($"{Dir}/Art/{sheet}.json")).sprites) { var s = Sprite.Create(Tex(sheet), new Rect(c.x, c.y, c.w, c.h), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect); s.name = c.name; AssetDatabase.AddObjectToAsset(s, set); all.Add(s); }
            set.sprites = all.ToArray(); EditorUtility.SetDirty(set); AssetDatabase.SaveAssets(); Debug.Log($"[HS] {all.Count} icons");
        }

        /// <summary>Latin, plus whatever the credits need.</summary>
        static string Characters()
        {
            var s = new SortedSet<char>(Enumerable.Range(0x20, 0x5F).Concat(Enumerable.Range(0xA1, 0x17F - 0xA1)).Select(i => (char)i)); foreach (var c in "–—‘’“”•…′″−×€™") s.Add(c);
            foreach (var c in File.ReadAllText("Tools/assets/credits.json")) if (c >= ' ') s.Add(c); return new string(s.ToArray());
        }
        static TMP_FontAsset FontAsset(string name, int size, int padding, int w, int h, string chars)
        {
            var path = $"{Dir}/Fonts/{name}.asset"; var font = AssetDatabase.LoadAssetAtPath<Font>($"{Dir}/Fonts/{name}.ttf"); if (!font) throw new Exception("no font " + name);
            var a = TMP_FontAsset.CreateFontAsset(font, size, padding, GlyphRenderMode.SDFAA, w, h, AtlasPopulationMode.Dynamic, false); if (!a) throw new Exception("font asset failed " + name);
            a.TryAddCharacters(chars, out var missing); var fi = a.faceInfo; var tall = a.characterLookupTable.TryGetValue('H', out var ch) || a.characterLookupTable.TryGetValue('0', out ch) ? ch.glyph.metrics.horizontalBearingY : fi.capLine; fi.capLine = tall; a.faceInfo = fi; // the numerals have no capitals to measure
            a.name = name; a.atlasPopulationMode = AtlasPopulationMode.Static; a.atlasTexture.name = name + " Atlas"; a.material.name = name + " Material";
            var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (!old) { AssetDatabase.CreateAsset(a, path); AssetDatabase.AddObjectToAsset(a.atlasTexture, a); AssetDatabase.AddObjectToAsset(a.material, a); old = a; }
            else
            {
                // Keep the guid and the sub-asset ids: only the contents change.
                var tex = old.atlasTexture; var mat = old.material; EditorUtility.CopySerialized(a.atlasTexture, tex); var ft = a.atlasTexture; mat.CopyPropertiesFromMaterial(a.material); EditorUtility.CopySerialized(a, old); old.atlasTextures = new[] { tex }; old.material = mat; mat.mainTexture = tex; UnityEngine.Object.DestroyImmediate(ft); EditorUtility.SetDirty(tex); EditorUtility.SetDirty(mat);
            }
            EditorUtility.SetDirty(old); AssetDatabase.SaveAssets(); Debug.Log($"[HS] font {name}: {old.characterTable.Count} characters in {w}x{h}{(string.IsNullOrEmpty(missing) ? "" : ", not in the font: " + missing)}"); return old;
        }

        /// <summary>TextMeshPro insists on this asset. Ours has no sprites, no emoji and our own font, so nothing falls back to the stock look.</summary>
        static void Settings(TMP_FontAsset font)
        {
            var s = Asset<TMP_Settings>(Res + "/TMP Settings.asset"); var so = new SerializedObject(s);
            void Set(string p, Action<SerializedProperty> f) { var x = so.FindProperty(p); if (x != null) f(x); else Debug.LogWarning("[HS] TMP settings has no " + p); }
            Set("assetVersion", x => { if (x.propertyType == SerializedPropertyType.String) x.stringValue = "2"; else x.intValue = 2; }); Set("m_TextWrappingMode", x => x.intValue = 0); Set("m_EnableRaycastTarget", x => x.boolValue = false); Set("m_warningsDisabled", x => x.boolValue = false); Set("m_defaultFontSize", x => x.floatValue = 24); Set("m_UseOSFontFallbacks", x => x.boolValue = false);
            Set("m_defaultAutoSizeMinRatio", x => x.floatValue = 0.5f); Set("m_defaultAutoSizeMaxRatio", x => x.floatValue = 2); Set("m_defaultTextMeshProUITextContainerSize", x => x.vector2Value = new Vector2(200, 50)); Set("m_enableEmojiSupport", x => x.boolValue = false); Set("m_GetFontFeaturesAtRuntime", x => x.boolValue = false); Set("m_ActiveFontFeatures", x => { x.arraySize = 1; x.GetArrayElementAtIndex(0).intValue = 'k' << 24 | 'e' << 16 | 'r' << 8 | 'n'; });
            if (font) Set("m_defaultFontAsset", x => x.objectReferenceValue = font); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(s); AssetDatabase.SaveAssets();
        }
    }
}
