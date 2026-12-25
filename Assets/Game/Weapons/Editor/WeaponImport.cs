using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Import settings for weapon models and textures: scale 1, Generic rig, one clip per move, tight compression so fingers and sights hold still.</summary>
    public static class WeaponImport
    {
        public const string Models = "Assets/Game/Weapons/Models";
        static readonly string[] Loops = { "Idle", "IdleEmpty" };

        public static void Apply(IEnumerable<string> ids)
        {
            AssetDatabase.Refresh();
            foreach (var id in ids)
            {
                foreach (var t in Directory.GetFiles($"{Models}/{id}").Where(f => Path.GetFileName(f).StartsWith("T_") && !f.EndsWith(".meta"))) Texture(t.Replace('\\', '/'));
                if (File.Exists($"{Models}/{id}/SK_{id}_vm.fbx")) Viewmodel($"{Models}/{id}/SK_{id}_vm.fbx", RigData.Load(id));
                foreach (var g in Directory.GetFiles($"{Models}/{id}", "SM_*.fbx").Where(f => !f.EndsWith("_w.fbx"))) World(g.Replace('\\', '/'));
                if (File.Exists($"{Models}/{id}/SM_{id}_w.fbx")) World($"{Models}/{id}/SM_{id}_w.fbx");
            }
        }

        static ModelImporter Base(string path)
        {
            var m = (ModelImporter)AssetImporter.GetAtPath(path);
            m.globalScale = 1; m.useFileScale = true; m.bakeAxisConversion = false; m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = false; m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.isReadable = false; m.preserveHierarchy = true; m.meshCompression = ModelImporterMeshCompression.Off; return m;
        }

        static void World(string path) { var m = Base(path); m.animationType = ModelImporterAnimationType.None; m.importAnimation = false; m.isReadable = true; m.SaveAndReimport(); }

        static void Viewmodel(string path, RigData r)
        {
            var m = Base(path); m.animationType = ModelImporterAnimationType.Generic; m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; m.motionNodeName = ""; m.optimizeGameObjects = false; m.isReadable = true; m.importAnimation = true; m.resampleCurves = true;
            m.animationCompression = ModelImporterAnimationCompression.Optimal; m.animationPositionError = 0.02f; m.animationRotationError = 0.02f; m.animationScaleError = 0.5f; m.importConstraints = false; m.importAnimatedCustomProperties = false;
            m.clipAnimations = r.clips.Select(c =>
            {
                var loop = Loops.Contains(c.name) || c.name == "ReloadLoop" || r.id == "inferno" && c.name == "Fire";
                return new ModelImporterClipAnimation { name = c.name, takeName = "Rig|Take", firstFrame = c.first, lastFrame = c.last, loopTime = loop, loopPose = false, lockRootRotation = true, lockRootHeightY = true, lockRootPositionXZ = true, keepOriginalOrientation = true, keepOriginalPositionY = true, keepOriginalPositionXZ = true, wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever };
            }).ToArray();
            m.SaveAndReimport();
        }

        static void Texture(string path)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path); var n = Path.GetFileNameWithoutExtension(path); var normal = n.EndsWith("_N"); var colour = n.EndsWith("_BC");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = colour; t.alphaSource = n.EndsWith("_MAS") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; t.alphaIsTransparency = false;
            t.mipmapEnabled = true; t.streamingMipmaps = true; t.anisoLevel = 8; t.maxTextureSize = 2048; t.wrapMode = TextureWrapMode.Repeat;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 2048, format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7, compressionQuality = 50 });
            t.SaveAndReimport();
        }
    }
}
