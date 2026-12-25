using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Hardscope.EditorTools
{
    /// <summary>The looks of the secret that code asks for by name (Resources/Zm): materials for flames, ash, paper and canvas, and the type of 1814 for every word. The pictures come from Tools/zombies/quest_art.py.</summary>
    public static class BuildZmQuest
    {
        const string Art = "Assets/Game/Zombies/Quest/Art", Out = "Assets/Game/Zombies/Resources/Zm";

        [MenuItem("Hardscope/Zombies/Build Secret")]
        public static void Build()
        {
            Directory.CreateDirectory(Out); AssetDatabase.Refresh(); foreach (var f in Directory.GetFiles(Art, "T_*.png")) Picture(f);
            Make("QuestFlame", "QuestFlame"); Make("QuestTrail", "QuestTrail"); Make("QuestAsh", "QuestAsh");
            Paper("QuestCanvas", null, 0.1f); Paper("QuestPhoto", null, 0.5f, m => m.SetFloat("_Sepia", 1f)); foreach (var n in new[] { "Letter", "Newspaper", "Card", "Photograph" }) Paper("Quest" + n, n, 0.55f); Paper("QuestPlates", "Plates", 0.25f, m => m.SetFloat("_Smoothness", 0.6f)); Paper("QuestMapPictures", "Map", 0f, m => m.SetFloat("_Shine", 1.6f));
            Font("Fell"); Font("FellItalic"); AssetDatabase.SaveAssets(); Debug.Log("[HS] looks of the secret built");
        }

        static void Picture(string path)
        {
            var i = (TextureImporter)AssetImporter.GetAtPath(path); if (!i) return; i.textureType = TextureImporterType.Default; i.sRGBTexture = true; i.alphaSource = TextureImporterAlphaSource.FromInput; i.alphaIsTransparency = true; i.mipmapEnabled = true; i.wrapMode = TextureWrapMode.Clamp; i.maxTextureSize = 1024; i.anisoLevel = 8; i.npotScale = TextureImporterNPOTScale.ToLarger; /* else it stays uncompressed */ i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport();
        }
        /// <summary>A clean material under its old guid.</summary>
        static Material Make(string name, string shader)
        {
            var s = Shader.Find("Hardscope/Zombies/" + shader); if (!s) throw new Exception("no shader " + shader); var path = $"{Out}/M_{name}.mat"; var fresh = new Material(s); var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { AssetDatabase.CreateAsset(fresh, path); return fresh; }
            fresh.name = m.name; EditorUtility.CopySerialized(fresh, m); UnityEngine.Object.DestroyImmediate(fresh); EditorUtility.SetDirty(m); return m;
        }
        static void Paper(string name, string picture, float floor, Action<Material> more = null)
        {
            var m = Make(name, "QuestPaper"); if (picture != null) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}/T_Quest{picture}_BC.png"); if (!t) throw new Exception("no picture " + picture); m.SetTexture("_BaseMap", t); } m.SetFloat("_Floor", floor); more?.Invoke(m); EditorUtility.SetDirty(m);
        }
        static void Font(string name)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>($"{Art}/{name}.ttf"); if (!font) throw new Exception("no font " + name); var path = $"{Out}/{name}.asset"; var a = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            a.TryAddCharacters(new string(Enumerable.Range(0x20, 0x5F).Select(i => (char)i).ToArray()) + "’‘“”—–…", out var missing); a.name = name; var face = a.faceInfo; face.familyName = "HS " + name; a.faceInfo = face; a.atlasPopulationMode = AtlasPopulationMode.Static; a.atlasTexture.name = name + " Atlas"; a.material.name = name + " Material";
            AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(a, path); AssetDatabase.AddObjectToAsset(a.atlasTexture, a); AssetDatabase.AddObjectToAsset(a.material, a); EditorUtility.SetDirty(a); Debug.Log($"[HS] type {name}: {a.characterTable.Count} letters{(string.IsNullOrEmpty(missing) ? "" : ", missing " + missing)}");
        }
    }
}
