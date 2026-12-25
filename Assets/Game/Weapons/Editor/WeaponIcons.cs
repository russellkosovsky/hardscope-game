using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>White side-view silhouettes on transparent, 512 x 128, muzzle to the right.</summary>
    public static class WeaponIcons
    {
        const string Dir = "Assets/Game/Weapons/Icons"; const int W = 512, H = 128, Over = 4;
        public static string PathOf(string id) => $"{Dir}/I_{id}.png";

        public static void Draw(string id, GameObject worldPrefab)
        {
            Directory.CreateDirectory(Dir); var go = Object.Instantiate(worldPrefab, new Vector3(0, -900, 0), Quaternion.identity); var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Cull", 0);
            var lod = go.GetComponent<LODGroup>(); if (lod) lod.ForceLOD(0); var b = new Bounds(); var first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!r.enabled || r.name.Contains("LOD1") || r.name.Contains("LOD2")) { r.enabled = false; continue; } r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            var cam = new GameObject("IconCam").AddComponent<Camera>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.nearClipPlane = 0.01f; cam.farClipPlane = 10; cam.allowMSAA = false; cam.allowHDR = false; var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.renderShadows = false;
            cam.transform.SetPositionAndRotation(b.center + Vector3.right * 3, Quaternion.LookRotation(Vector3.left, Vector3.up)); // from the gun's right side, muzzle to the right
            cam.orthographicSize = Mathf.Max(b.size.y / 2, b.size.z / 2 * H / W) * 1.04f; cam.aspect = (float)W / H;
            var rt = new RenderTexture(W * Over, H * Over, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); cam.targetTexture = rt; cam.Render(); cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt; var big = new Texture2D(W * Over, H * Over, TextureFormat.RGBA32, false); big.ReadPixels(new Rect(0, 0, W * Over, H * Over), 0, 0); RenderTexture.active = prev;
            var src = big.GetPixels32(); var dst = new Color32[W * H];
            for (var y = 0; y < H; y++) for (var x = 0; x < W; x++) { var n = 0; for (var j = 0; j < Over; j++) for (var i = 0; i < Over; i++) if (src[(y * Over + j) * W * Over + x * Over + i].r > 127) n++; dst[y * W + x] = new Color32(255, 255, 255, (byte)(n * 255 / (Over * Over))); }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false); tex.SetPixels32(dst); File.WriteAllBytes(PathOf(id), tex.EncodeToPNG());
            cam.targetTexture = null; Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(go); Object.DestroyImmediate(big); Object.DestroyImmediate(tex); Object.DestroyImmediate(mat); rt.Release(); Object.DestroyImmediate(rt);
            AssetDatabase.ImportAsset(PathOf(id)); var t = (TextureImporter)AssetImporter.GetAtPath(PathOf(id)); t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.alphaIsTransparency = true; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.Uncompressed; t.SaveAndReimport();
        }
    }
}
