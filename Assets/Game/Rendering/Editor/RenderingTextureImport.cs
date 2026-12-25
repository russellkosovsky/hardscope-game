using UnityEditor;

namespace Hardscope.EditorTools
{
    /// <summary>Data textures of the rendering and effects modules are linear; names say what they are.</summary>
    class RenderingTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var world = assetPath.StartsWith("Assets/Game/Rendering/Textures/"); var fx = assetPath.StartsWith("Assets/Game/Vfx/Textures/"); if (!world && !fx) return;
            var t = (TextureImporter)assetImporter; var n = System.IO.Path.GetFileNameWithoutExtension(assetPath); t.maxTextureSize = 2048; t.mipmapEnabled = true; t.anisoLevel = world ? 8 : 1;
            if (world && n.EndsWith("_N")) { t.textureType = TextureImporterType.NormalMap; return; }
            if (n == "T_Grain") { var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = s.flipbookRows = 2; t.SetTextureSettings(s); } // four tiles, see HsGrain.hlsl
            t.sRGBTexture = n.StartsWith("T_Decal") && n.EndsWith("_BC"); t.wrapMode = world || n == "T_FxNoise" ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp; t.alphaIsTransparency = false; t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (fx) t.npotScale = TextureImporterNPOTScale.ToLarger; // with mips Unity only compresses powers of two: the blasts' sheets (2040 x 2048, 2048 x 1700 ...) lay in the app raw, three times as large. Their shaders count in shares of the sheet, so stretching it changes nothing
            if (n.StartsWith("T_Decal")) { t.anisoLevel = 4; t.mipMapsPreserveCoverage = false; }
        }
    }
}
