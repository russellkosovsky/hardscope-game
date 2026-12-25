using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Hardscope.EditorTools
{
    /// <summary>Builds Resources/Player.prefab and the assets it needs. Re-run after changing the player's parts; MovementTuning keeps its values.</summary>
    public static class PlayerBuilder
    {
        const string Dir = "Assets/Game/Player";

        [MenuItem("Hardscope/Player/Build Prefab")]
        public static void Build()
        {
            Directory.CreateDirectory(Dir + "/Resources"); var tuning = AssetDatabase.LoadAssetAtPath<MovementTuning>(Dir + "/MovementTuning.asset"); if (!tuning) { tuning = ScriptableObject.CreateInstance<MovementTuning>(); AssetDatabase.CreateAsset(tuning, Dir + "/MovementTuning.asset"); }
            var scopeMat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Shaders/M_Scope.mat"); if (!scopeMat) { scopeMat = new Material(Shader.Find("Hardscope/ScopeOverlay")); AssetDatabase.CreateAsset(scopeMat, Dir + "/Shaders/M_Scope.mat"); }

            var root = new GameObject("Player") { layer = Layers.Player }; var p = root.AddComponent<PlayerActor>(); p.Tuning = tuning; p.Body = root.AddComponent<CapsuleCollider>(); var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;

            var view = new GameObject("View"); view.transform.SetParent(root.transform, false); view.transform.localPosition = new Vector3(0, tuning.standEye, 0); p.View = view.AddComponent<PlayerView>();
            var world = new GameObject("WorldCamera") { tag = "MainCamera" }; world.transform.SetParent(view.transform, false); var cam = world.AddComponent<Camera>(); world.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.03f; cam.farClipPlane = 1200f; cam.cullingMask = ~(1 << Layers.Viewmodel); cam.fieldOfView = 50.5f; cam.allowHDR = true; cam.allowMSAA = true;
            var gun = new GameObject("GunCamera"); gun.transform.SetParent(view.transform, false); var gc = gun.AddComponent<Camera>(); gc.nearClipPlane = 0.01f; gc.farClipPlane = 4f; gc.fieldOfView = 54f; gc.enabled = false;
            // Never draws: it is the lens GunPass draws the gun with, into the picture of the world camera beside it.
            gc.cullingMask = 1 << Layers.Viewmodel;
            var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.SetRenderer(0); cd.renderShadows = true;
            var gd = gc.GetUniversalAdditionalCameraData(); gd.renderType = CameraRenderType.Overlay; gd.SetRenderer(1); gd.renderPostProcessing = false; gd.renderShadows = false; cd.volumeLayerMask = ~0;
            p.View.World = cam; p.View.Gun = gc; p.GunView = gun.AddComponent<GunView>();

            var canvas = new GameObject("Scope", typeof(RectTransform)); canvas.transform.SetParent(root.transform, false); canvas.layer = 5; var c = canvas.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 0;
            var img = new GameObject("Glass", typeof(RectTransform)) { layer = 5 }; img.transform.SetParent(canvas.transform, false); var rt = (RectTransform)img.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var raw = img.AddComponent<RawImage>(); raw.raycastTarget = false; raw.material = scopeMat; p.Scope = canvas.AddComponent<ScopeOverlay>(); p.Scope.Canvas = c; p.Scope.Image = raw; p.Scope.Look = scopeMat;

            p.Hitboxes = new[] { Box(root, "Hit_Head", HitZone.Head, 0.13f, 0.27f), Box(root, "Hit_Chest", HitZone.Chest, 0.2f, 0.44f), Box(root, "Hit_Stomach", HitZone.Stomach, 0.18f, 0.38f), Box(root, "Hit_Legs", HitZone.Leg, 0.17f, 0.88f) }; foreach (var h in p.Hitboxes) h.Owner = p;
            PrefabUtility.SaveAsPrefabAsset(root, Dir + "/Resources/Player.prefab"); Object.DestroyImmediate(root); AssetDatabase.SaveAssets(); Debug.Log("[HS] Player prefab built");
        }

        static Hitbox Box(GameObject root, string name, HitZone zone, float radius, float height)
        {
            var g = new GameObject(name) { layer = Layers.Hitbox }; g.transform.SetParent(root.transform, false); var c = g.AddComponent<CapsuleCollider>(); c.radius = radius; c.height = height; var h = g.AddComponent<Hitbox>(); h.Zone = zone; return h;
        }
    }
}
