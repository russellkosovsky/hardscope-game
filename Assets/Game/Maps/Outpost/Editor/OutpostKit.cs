using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Hardscope.EditorTools.OutpostGround;
using Object = UnityEngine.Object;

namespace Hardscope.EditorTools
{
    /// <summary>Outpost's own materials, models (made by Tools/maps/outpost/*.py) and decals.</summary>
    public static partial class BuildOutpost
    {
        const string Home = "Assets/Game/Maps/Outpost", Shared = "Assets/Game/Environment/Surfaces";
        static readonly Dictionary<string, Material> _mat = new(); static readonly Dictionary<string, GameObject> _model = new();
        static T Load<T>(string p) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(p); if (!a) Debug.LogError("[HS] missing " + p); return a; }
        static Texture2D Noise => Load<Texture2D>("Assets/Game/Rendering/Textures/T_WorldNoise.png");
        static string SurfaceDir(string n) => Directory.Exists($"{Home}/Surfaces/{n}") ? $"{Home}/Surfaces/{n}" : $"{Shared}/{n}";

        // ---------------------------------------------------------------- materials
        static Material Desert(string name, string fourth, Vector4 metres, Vector4 bump, Color fourthTint, Color tint)
        {
            var m = PropBuilder.Load(Home + "/Materials", name, "Hardscope/Outpost/DesertGround"); void Set(string slot, string s) { var p = $"{SurfaceDir(s)}/T_{s}"; m.SetTexture(slot, Load<Texture2D>(p + "_BC.jpg")); m.SetTexture(slot + "N", Load<Texture2D>(p + "_N.png")); m.SetTexture(slot + "M", Load<Texture2D>(p + "_MAS.png")); }
            Set("_Sand", "SandFine"); Set("_Road", "DirtPacked"); Set("_Stone", "SandStony"); Set("_Burn", fourth); m.SetVector("_Metres", metres); m.SetVector("_Bump", bump); m.SetColor("_TintFourth", fourthTint); m.SetColor("_Tint", tint); m.SetTexture("_WorldNoise", Noise); EditorUtility.SetDirty(m); return m;
        }
        static Material Cloth(string name, Color tint, Vector4 through, Vector4 lights) { var m = PropBuilder.Load(Home + "/Materials", name, "Hardscope/Outpost/Canvas"); m.SetTexture("_BaseMap", Load<Texture2D>(Home + "/Surfaces/Canvas/T_Canvas_BC.jpg")); m.SetTexture("_BumpMap", Load<Texture2D>(Home + "/Surfaces/Canvas/T_Canvas_N.png")); m.SetColor("_BaseColor", tint); m.SetVector("_Through", through); m.SetVector("_Lights", lights); m.SetVector("_Around", new Vector4(0.95f, 1, 1.05f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; m.SetTexture("_WorldNoise", Noise); m.doubleSidedGI = true; EditorUtility.SetDirty(m); return m; }
        /// <summary>A shared surface as it looks here: tinted, with wind-blown sand lying on everything that faces up and gathering in patches.</summary>
        static Material Dusty(string name, string surface, SurfaceType phys, Color tint, float up = 0.5f, float patches = 0.5f, float bias = -0.35f, float smooth = 1f)
        {
            var m = WorldMaterials.Make($"{Home}/Materials/M_{name}.mat", k.Surface(surface), WorldMaterials.Mapping.UV, 2, k.Surface("SandFine"), x => { x.SetColor("_BaseColor", tint); x.SetColor("_BaseColor2", new Color(0.84f, 0.85f, 0.88f)); x.SetFloat("_BlendUp", up); x.SetFloat("_BlendNoise", patches); x.SetFloat("_BlendNoiseMeters", 1.6f); x.SetFloat("_BlendBias", bias); x.SetFloat("_Smoothness", smooth); x.SetFloat("_Macro", 0.4f); });
            k.SetPhysics(m, phys); return _mat[name] = m;
        }
        static Material Plain(string name, Color c, float metallic, float smooth, Texture2D tex = null) { var m = PropBuilder.Load(Home + "/Materials", "M_" + name); m.SetColor("_BaseColor", c); m.SetTexture("_BaseMap", tex); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smooth); m.enableInstancing = true; EditorUtility.SetDirty(m); return _mat[name] = m; }
        static void Texture(string path, bool normal, bool srgb, int max, bool repeat = true, bool alpha = false)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path); if (!ti) { Debug.LogError("[HS] missing " + path); return; }
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; if (ti.textureType == type && ti.maxTextureSize == max && ti.wrapMode == wrap && ti.anisoLevel == 8 && (normal || ti.sRGBTexture == srgb)) return;
            ti.textureType = type; if (!normal) ti.sRGBTexture = srgb; ti.maxTextureSize = max; ti.wrapMode = wrap; ti.anisoLevel = 8; ti.streamingMipmaps = true; ti.alphaIsTransparency = alpha; ti.mipMapsPreserveCoverage = alpha && repeat; var s = ti.GetPlatformTextureSettings("Standalone"); s.overridden = true; s.format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7; s.maxTextureSize = max; ti.SetPlatformTextureSettings(s); ti.SaveAndReimport();
        }
        static void Materials()
        {
            Directory.CreateDirectory(Home + "/Materials"); _mat.Clear(); _model.Clear();
            _ground = Desert("M_DesertGround", "GroundBurnt", new Vector4(2, 5, 2.5f, 2.2f), new Vector4(1, 1.1f, 1.2f, 1), new Color(0.40f, 0.37f, 0.35f), new Color(0.86f, 0.84f, 0.83f));
            _concrete = Dusty("ConcreteBunker", "ConcreteBunker", SurfaceType.Concrete, new Color(0.98f, 0.95f, 0.9f), 0.55f, 0.5f, -0.5f); _cast = Dusty("ConcreteCast", "ConcreteCast", SurfaceType.Concrete, new Color(1f, 0.97f, 0.91f), 0.6f, 0.45f, -0.5f); _floor = Dusty("ConcreteWorn", "ConcreteWorn", SurfaceType.Concrete, Color.white, 0.12f, 1.1f, -0.16f, 0.6f); _floor.SetFloat("_BlendSharp", 11f); _floor.SetFloat("_BlendNoiseMeters", 2.6f);
            _planks = Dusty("PlanksOld", "WoodWeathered", SurfaceType.Wood, new Color(1f, 0.95f, 0.88f), 0.4f, 0.35f, -0.45f); _ply = Dusty("Plywood", "Plywood", SurfaceType.Wood, new Color(0.88f, 0.96f, 1f), 0.5f, 0.6f, -0.35f); _green = Dusty("MetalGreen", "MetalGreen", SurfaceType.Metal, new Color(0.86f, 0.8f, 0.74f), 0.5f, 0.5f, -0.4f, 0.55f);
            _rust = Dusty("MetalRusty", "MetalRusty", SurfaceType.Metal, new Color(0.42f, 0.33f, 0.26f), 0.4f, 0.4f, -0.5f, 0.5f); _iron = Dusty("CorrugatedIron", "CorrugatedIron", SurfaceType.Metal, new Color(1f, 0.95f, 0.88f), 0.35f, 0.35f, -0.35f, 0.7f); _iron.SetFloat("_Cull", 0); _iron.doubleSidedGI = true; _iron.SetFloat("_BlendSharp", 2.5f); Dusty("PaintTan", "MetalGreen", SurfaceType.Metal, Color.white, 0.4f, 0.4f, -0.5f, 0.5f).SetColor("_BaseColor", new Color(2.5f, 1.72f, 1.85f));
            _burlap = Dusty("Burlap", "Burlap", SurfaceType.Sand, Color.white); _canvas = _tent = _mat["TentTan"] = Cloth("M_TentTan", new Color(1f, 1f, 0.98f), new Vector4(0.05f, 0.044f, 0.034f), new Vector4(0.29f, 0.262f, 0.221f)); k.SetPhysics(_tent, SurfaceType.Fabric); _sand = k.Surface("SandFine");
            Dusty("WallPaint", "PlasterPainted", SurfaceType.Concrete, new Color(0.74f, 0.76f, 0.66f), 0, 0.8f, -0.45f); Plain("LampTube", Color.white, 0, 0.3f).Glow(new Color(1f, 0.93f, 0.8f) * 5, null, true);
            Plain("Rope", new Color(0.45f, 0.38f, 0.27f), 0, 0.1f); Plain("Rubber", new Color(0.045f, 0.043f, 0.04f), 0, 0.3f); Plain("RazorSteel", new Color(0.52f, 0.50f, 0.47f), 0.85f, 0.45f);
            Texture(Home + "/Textures/T_PaintBarrier_BC.png", false, true, 256); Plain("PaintBarrier", Color.white, 0, 0.25f, Load<Texture2D>(Home + "/Textures/T_PaintBarrier_BC.png")).SetTextureScale("_BaseMap", new Vector2(1, 1));
            Texture(Home + "/Textures/T_CamoNet_BC.png", false, true, 1024, true, true); Texture(Home + "/Textures/T_CamoNet_N.png", true, false, 1024); var net = WorldMaterials.Cutout(Home + "/Materials/M_CamoNet.mat", Load<Texture2D>(Home + "/Textures/T_CamoNet_BC.png"), Load<Texture2D>(Home + "/Textures/T_CamoNet_N.png"), 0, 0.35f); net.SetTextureScale("_BaseMap", Vector2.one / 2.2f); net.SetFloat("_Smoothness", 0.1f); _mat["CamoNet"] = net;
            const string w = Home + "/Models/T_Wreck"; Texture(w + "_BC.jpg", false, true, 4096); Texture(w + "_N.png", true, false, 4096); Texture(w + "_MAS.png", false, false, 4096); var h = Plain("Wreck", Color.white, 1, 1, Load<Texture2D>(w + "_BC.jpg")); h.SetTexture("_BumpMap", Load<Texture2D>(w + "_N.png")); h.EnableKeyword("_NORMALMAP"); h.SetTexture("_MetallicGlossMap", Load<Texture2D>(w + "_MAS.png")); h.EnableKeyword("_METALLICSPECGLOSSMAP"); h.SetFloat("_Cull", 0); h.doubleSidedGI = true; k.SetPhysics(h, SurfaceType.Metal);
            foreach (var d in new[] { "Paint", "Weave" }) { Texture($"{Home}/Textures/T_Detail{d}.png", false, false, 512); Texture($"{Home}/Textures/T_Detail{d}_N.png", true, false, 512); }
            Grain(h, 34, 0.5f, "Paint"); foreach (var (n, t) in new[] { ("BTR", 14f), ("TruckUral", 15f), ("TruckBox", 13f), ("AmbulanceOld", 13f), ("VanRusty", 16f), ("CarBurnt", 12f), ("PickupArmed", 14f), ("FuelTanks", 9f), ("GeneratorTrailer", 9f), ("LightTower", 9f), ("PortaToilet", 7f), ("JerseyBarrier", 8f), ("Boulder02", 7f), ("Boulder03", 7f), ("Boulder04", 7f) }) Detail(n, t); HescoSkin();
            var lamp = Load<Material>($"{Home}/Props/DeskLamp/M_DeskLamp_0.mat"); lamp.SetColor("_BaseColor", new Color(0.62f, 0.60f, 0.58f)); EditorUtility.SetDirty(lamp); // fresh orange paint under the ceiling tube looks as if the whole lamp glowed
            foreach (var f in Directory.GetFiles(Home + "/Models", "*.fbx")) ImportModel(f.Replace('\\', '/'));
        }

        /// <summary>The one material of all earth walls (textures: Tools/maps/outpost/hesco_tex.py). The Hesco props share it, so it must exist before PropBuilder runs.</summary>
        static void HescoSkin()
        {
            const string d = Home + "/Props/Hesco/", felt = Home + "/Textures/T_DetailFelt.png"; AssetDatabase.Refresh(); Texture(d + "T_Hesco_BC.jpg", false, true, 2048); Texture(d + "T_Hesco_N.png", true, false, 2048); Texture(d + "T_Hesco_MAS.png", false, false, 1024); Texture(felt, false, false, 512);
            var m = PropBuilder.Load(Home + "/Props/Hesco", "M_Hesco", "Hardscope/Outpost/Hesco"); m.SetTexture("_BaseMap", Load<Texture2D>(d + "T_Hesco_BC.jpg")); m.SetTexture("_BumpMap", Load<Texture2D>(d + "T_Hesco_N.png")); m.SetTexture("_MetallicGlossMap", Load<Texture2D>(d + "T_Hesco_MAS.png")); m.SetTexture("_Detail", Load<Texture2D>(felt)); m.SetTexture("_WorldNoise", Noise); m.enableInstancing = true; EditorUtility.SetDirty(m);
        }

        // ---------------------------------------------------------------- models
        static void ImportModel(string path)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(path); if (!mi) return; var remap = mi.GetExternalObjectMap(); var stamp = File.GetLastWriteTimeUtc(path).Ticks.ToString();
            if (mi.userData == stamp && remap.Count > 0) return;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.generateSecondaryUV = true; mi.secondaryUVMarginMethod = ModelImporterSecondaryUVMarginMethod.Calculate; mi.secondaryUVMinLightmapResolution = 12; mi.secondaryUVMinObjectScale = 1; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.addCollider = false; mi.importCameras = mi.importLights = false; mi.isReadable = true;
            foreach (var n in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Select(m => m.name).Distinct()) { if (_mat.TryGetValue(n.StartsWith("M_") ? n[2..] : n, out var m)) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), m); else Debug.LogError($"[HS] {path} wants unknown material {n}"); }
            mi.userData = stamp; mi.SaveAndReimport();
        }
        /// <summary>Places Models/&lt;fbx&gt;, or only the objects in it whose name matches 'part'.</summary>
        static GameObject Model(string fbx, Vector3 pos, Quaternion rot, string part = null, float lm = 0.6f, SurfaceType? collide = null)
        {
            if (!_model.TryGetValue(fbx, out var pf)) _model[fbx] = pf = Load<GameObject>($"{Home}/Models/{fbx}.fbx"); if (!pf) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, _at); PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); go.name = part ?? fbx; go.transform.SetPositionAndRotation(pos, rot * go.transform.localRotation);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                if (part != null && !Regex.IsMatch(r.name, part)) { if (r.transform == go.transform) { Object.DestroyImmediate(r.GetComponent<MeshFilter>()); Object.DestroyImmediate(r); } else Object.DestroyImmediate(r.gameObject); continue; }
                r.receiveGI = ReceiveGI.Lightmaps; r.scaleInLightmap = lm; GameObjectUtility.SetStaticEditorFlags(r.gameObject, (StaticEditorFlags)~0);
                if (collide is { } s) { var c = r.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; c.sharedMaterial = CalibrationScene.Phys("S_" + s); }
            }
            // Small things vanish when they are only a few pixels tall; detailed ones hand over to their simple version.
            Object.DestroyImmediate(go.GetComponent<LODGroup>()); var rs = go.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) return go; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); var second = rs.Where(r => r.name.EndsWith("_LOD1")).ToArray();
            if (second.Length > 0 || b.size.magnitude < 5) { var l = go.AddComponent<LODGroup>(); l.SetLODs(second.Length > 0 ? new[] { new LOD(0.16f, rs.Except(second).ToArray<Renderer>()), new LOD(0.01f, second) } : new[] { new LOD(0.014f, rs) }); l.RecalculateBounds(); }
            return go;
        }
        static GameObject Model(string fbx, Vector3 pos, float yaw = 0, string part = null, float lm = 0.6f, SurfaceType? collide = null) => Model(fbx, pos, Yaw(yaw), part, lm, collide);
        static Transform _at;
        static void Group(string name) => _at = k.Group(name);
        /// <summary>Collision without a picture, for things whose model is too detailed to collide with.</summary>
        static void Solid(Vector3 centre, Vector3 size, SurfaceType s, Quaternion? rot = null) { var g = new GameObject("Solid_" + s); g.transform.SetParent(_at, false); g.transform.SetPositionAndRotation(centre, rot ?? Quaternion.identity); var b = g.AddComponent<BoxCollider>(); b.size = size; b.sharedMaterial = CalibrationScene.Phys("S_" + s); g.isStatic = true; }

        // ---------------------------------------------------------------- decals
        static Material DecalMat(string name)
        {
            if (_mat.TryGetValue("D:" + name, out var m)) return m; var t = $"{Home}/Decals/{name}"; var bc = File.Exists(t + "_BC.png") ? t + "_BC.png" : t + ".png"; Texture(bc, false, true, 1024, false, true); m = PropBuilder.Load(Home + "/Decals", "M_" + name, "Shader Graphs/Decal"); m.SetTexture("Base_Map", Load<Texture2D>(bc)); var n = File.Exists(t + "_N.png");
            if (n) { Texture(t + "_N.png", true, false, 1024, false); m.SetTexture("Normal_Map", Load<Texture2D>(t + "_N.png")); } m.SetFloat("Normal_Blend", n ? 0.8f : 0); m.enableInstancing = true; EditorUtility.SetDirty(m); return _mat["D:" + name] = m;
        }
        static void OnGround(string name, float x, float z, float yaw, float w, float l, float strength = 1, float y = float.NaN, float draw = 60) { var g = float.IsNaN(y) ? At(x, z) : new Vector3(x, y, z); var d = k.Decal(DecalMat(name), g + Vector3.up * 0.5f, Vector3.down, yaw, w, l, 1.6f); d.pivot = new Vector3(0, 0, 0.5f); d.fadeFactor = strength; d.drawDistance = draw; }
        /// <summary>On a wall: 'into' points at the wall.</summary>
        static void OnWall(string name, Vector3 p, Vector3 into, float w, float h, float strength = 1, float roll = 0) { var d = k.Decal(DecalMat(name), p - into.normalized * 0.15f, into, roll, w, h, 0.3f); d.pivot = new Vector3(0, 0, 0.15f); d.fadeFactor = strength; d.drawDistance = 50; d.startAngleFade = 90; d.endAngleFade = 110; }

        /// <summary>Paint on one side of a thin sheet, where a projected decal shows mirrored on the other: the faces of the model that look towards the reader once more, 4 mm in front of themselves.</summary>
        static void Stencil(string name, string model, Vector3 pos, Vector3 into, float w, float h, float strength)
        {
            var path = $"{Home}/Decals/{name}.png"; Texture(path, false, true, 1024, false, true); var m = WorldMaterials.Cutout($"{Home}/Materials/M_Paint_{name}.mat", Load<Texture2D>(path)); m.SetColor("_BaseColor", new Color(strength, strength, strength)); m.SetFloat("_Smoothness", 0.2f);
            var on = k.Root.GetComponentsInChildren<Transform>().Where(t => t.name == model).OrderBy(t => (t.position - pos).sqrMagnitude).First(); var right = Vector3.Cross(Vector3.up, into); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            foreach (var f in on.GetComponentsInChildren<MeshFilter>())
            {
                var p = f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray(); var t = f.sharedMesh.triangles;
                for (var i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = p[t[i]], b = p[t[i + 1]], c = p[t[i + 2]], face = Vector3.Cross(b - a, c - a).normalized; if (Vector3.Dot(face, into) > -0.15f) continue;
                    var cut = new[] { a, b, c }.Select(q => new Vector3(Vector3.Dot(q - pos, right) / w + 0.5f, (q.y - pos.y) / h + 0.5f, Vector3.Dot(q - pos, into))).ToList(); if (cut.Min(q => q.z) > 0.15f || cut.Max(q => q.z) < -0.15f) continue; // now x and y are the place in the picture
                    for (var side = 0; side < 4; side++) { float In(Vector3 q) => side switch { 0 => q.x, 1 => 1 - q.x, 2 => q.y, _ => 1 - q.y }; var kept = new List<Vector3>(); for (var j = 0; j < cut.Count; j++) { var q = cut[j]; var o = cut[(j + 1) % cut.Count]; float d = In(q), e = In(o); if (d >= 0) kept.Add(q); if (d >= 0 != e >= 0) kept.Add(Vector3.Lerp(q, o, d / (d - e))); } cut = kept; }
                    for (var j = 1; j < cut.Count - 1; j++) foreach (var q in new[] { cut[0], cut[j], cut[j + 1] }) { v.Add(right * ((q.x - 0.5f) * w) + Vector3.up * ((q.y - 0.5f) * h) + into * (q.z - 0.004f)); n.Add(face); uv.Add(q); }
                }
            }
            if (v.Count == 0) { Debug.LogError($"[HS] {name} finds no wall on {model}"); return; } var mesh = new Mesh { vertices = v.ToArray(), normals = n.ToArray(), uv = uv.ToArray(), triangles = Enumerable.Range(0, v.Count).ToArray() }; mesh.RecalculateTangents(); mesh.RecalculateBounds(); k.Raw("Paint_" + name, mesh, new[] { m }, pos).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>A painted board. pos = centre, facing +Z of rot.</summary>
        static void Board(string name, Vector3 pos, Quaternion rot, float w, float h)
        {
            if (!_mat.TryGetValue("B:" + name, out var m)) { var t = $"{Home}/Decals/{name}.png"; Texture(t, false, true, 1024, false); _mat["B:" + name] = m = Plain("Board_" + name, Color.white, 0, 0.2f, Load<Texture2D>(t)); }
            var x = rot * Vector3.right * w / 2; var y = rot * Vector3.up * h / 2; var mesh = new Mesh { vertices = new[] { x - y, -x - y, -x + y, x + y }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; mesh.RecalculateNormals(); mesh.RecalculateTangents(); k.Raw("Board_" + name, mesh, new[] { m }, pos);
        }

        /// <summary>Models and props are too finely cut for a lightmap: they still cast and bounce light in the bake, but take theirs from the probe volume.</summary>
        static void Economy()
        {
            foreach (var r in k.Root.GetComponentsInChildren<MeshRenderer>(true)) { var f = r.GetComponent<MeshFilter>(); if (r.name.StartsWith("Shack") || r.name == "Backing" || f && AssetDatabase.GetAssetPath(f.sharedMesh).EndsWith(".fbx")) r.receiveGI = ReceiveGI.LightProbes; else if (r.name.StartsWith("Ground")) r.scaleInLightmap = 0.7f; } // thin boards bake black in a lightmap, like props; the backing, seen only through joints, took half of all texels; the ground carries only soft sky light, the sun is live
            // Hand over to the simpler version sooner than the shared props do (this map shows hundreds of them at once), and let only what is worth it cast a shadow.
            foreach (var g in k.Root.GetComponentsInChildren<LODGroup>(true))
            {
                var l = g.GetLODs(); if (l.Length == 3) { l[0].screenRelativeTransitionHeight = 0.46f; l[1].screenRelativeTransitionHeight = 0.19f; l[2].screenRelativeTransitionHeight = 0.016f; g.SetLODs(l); } else if (l.Length == 2 && !g.name.StartsWith("Razor")) { l[0].screenRelativeTransitionHeight = 0.4f; l[1].screenRelativeTransitionHeight = 0.016f; g.SetLODs(l); }
                var h = 0f; foreach (var r in l[0].renderers) if (r) h = Mathf.Max(h, r.bounds.size.y); for (var i = 0; i < l.Length; i++) foreach (var r in l[i].renderers) if (r && (h < 0.14f || h < 0.5f && i > 0 || g.name.StartsWith("Razor"))) r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        /// <summary>Fine grain over a borrowed prop's 1K texture, so it holds up from half a metre. tile = repeats over the prop's UV square.</summary>
        static void Detail(string prop, float tile, float bump = 0.6f, string kind = "Paint")
        {
            foreach (var f in Directory.GetFiles($"{Home}/Props/{prop}", "M_*.mat")) Grain(Load<Material>(f.Replace('\\', '/')), tile, bump, kind);
        }
        static void Grain(Material m, float tile, float bump, string kind) { m.SetTexture("_DetailAlbedoMap", Load<Texture2D>($"{Home}/Textures/T_Detail{kind}.png")); m.SetTexture("_DetailNormalMap", Load<Texture2D>($"{Home}/Textures/T_Detail{kind}_N.png")); m.SetTextureScale("_DetailAlbedoMap", Vector2.one * tile); m.SetFloat("_DetailAlbedoMapScale", 1); m.SetFloat("_DetailNormalMapScale", bump); m.EnableKeyword("_DETAIL_MULX2"); EditorUtility.SetDirty(m); }

        static void Sky(float exposure, float rotation)
        {
            const string exr = Home + "/Sky/OutpostSky.exr"; var ti = (TextureImporter)AssetImporter.GetAtPath(exr); if (ti.textureShape != TextureImporterShape.TextureCube || ti.maxTextureSize != 4096) { ti.textureShape = TextureImporterShape.TextureCube; ti.maxTextureSize = 4096; ti.sRGBTexture = false; ti.SaveAndReimport(); }
            k.Sky(exr, rotation, exposure);
        }
    }
}
