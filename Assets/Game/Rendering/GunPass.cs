using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Draws the gun and hands (layer Viewmodel) through the lens Local.Gun into the picture of the player's camera: after everything of the world, before post-processing, in the same render pass on the chip.
    /// Depth is wiped first, so the gun never sinks into a wall. Fog volumes, occlusion, decals and reflections belong to the world behind it and are switched off, as for a camera without renderer features.
    /// </summary>
    public sealed class GunPass : ScriptableRenderPass
    {
        static GunPass _me; static GunShade _shade; static readonly int Layer = 1 << Layers.Viewmodel;
        static readonly ShaderTagId[] Forward = { new("SRPDefaultUnlit"), new("UniversalForward"), new("UniversalForwardOnly") };
        static readonly GlobalKeyword[] World = { GlobalKeyword.Create("_SCREEN_SPACE_OCCLUSION"), GlobalKeyword.Create("_DBUFFER_MRT3"), GlobalKeyword.Create("_VOLUMETRIC_FOG"), GlobalKeyword.Create("_SCREEN_SPACE_REFLECTION"), GlobalKeyword.Create("_FOG_VOLUMETRIC") };
        static readonly GlobalKeyword Analytic = GlobalKeyword.Create("_FOG_ANALYTIC");
        static readonly int Planes = Shader.PropertyToID("_ProjectionParams"), ZBuffer = Shader.PropertyToID("_ZBufferParams"), PassData = Shader.PropertyToID("_DrawObjectPassData"), ToMask = Shader.PropertyToID("_AlphaToMaskAvailable");

        GunPass() { renderPassEvent = RenderPassEvent.AfterRenderingTransparents; profilingSampler = new ProfilingSampler("Gun"); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install() { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.beginCameraRendering += Begin; Application.quitting -= Free; Application.quitting += Free; }
        static void Free() { RenderPipelineManager.beginCameraRendering -= Begin; _shade?.Free(); }

        static void Begin(ScriptableRenderContext context, Camera c)
        {
            if (!GunPicture.Draws(c)) return;
            _me ??= new GunPass(); _shade ??= new GunShade();
            Local.Gun.aspect = c.aspect; var r = c.GetUniversalAdditionalCameraData().scriptableRenderer; r.EnqueuePass(_shade); r.EnqueuePass(_me);
        }

        /// <summary>What the gun camera would see, and nothing else: no lights, no probes, no shadows. The lists of the main camera hold for those.</summary>
        internal static bool See(ContextContainer frame, out CullingResults seen)
        {
            seen = default; if (!Local.Gun || !Local.Gun.TryGetCullingParameters(out var p)) return false;
            p.cullingMask &= (uint)Layer; p.cullingOptions = CullingOptions.None; p.shadowDistance = 0; p.maximumVisibleLights = 0; seen = frame.Get<CullContextData>().Cull(ref p); return true;
        }

        internal static RendererListHandle List(RenderGraph graph, in CullingResults seen, bool solid, PerObjectData data, params ShaderTagId[] tags)
        {
            var d = new DrawingSettings(tags[0], new SortingSettings(Local.Gun) { criteria = solid ? SortingCriteria.CommonOpaque : SortingCriteria.CommonTransparent }) { perObjectData = data, enableInstancing = true };
            for (var i = 1; i < tags.Length; i++) d.SetShaderPassName(i, tags[i]); return graph.CreateRendererList(new RendererListParams(seen, d, new FilteringSettings(solid ? RenderQueueRange.opaque : RenderQueueRange.transparent, Layer)));
        }

        class Data { public RendererListHandle Solid, Clear; public Matrix4x4 View, Lens, WorldView, WorldLens; public float Near, Far; public bool Flip, Samples; public GunShade Shade; public TextureHandle Map; public GraphicsBuffer Lamps, Lights; }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            if (!_shade.Ready) return; var to = frame.Get<UniversalResourceData>(); var cam = frame.Get<UniversalCameraData>(); var gun = Local.Gun; var data = frame.Get<UniversalRenderingData>().perObjectData;
            using var b = graph.AddRasterRenderPass<Data>("Gun", out var d, profilingSampler);
            b.SetRenderAttachment(to.activeColorTexture, 0, AccessFlags.ReadWrite); b.SetRenderAttachmentDepth(to.activeDepthTexture, AccessFlags.ReadWrite);
            d.Solid = List(graph, _shade.Seen, true, data, Forward); d.Clear = List(graph, _shade.Seen, false, data, Forward); b.UseRendererList(d.Solid); b.UseRendererList(d.Clear);
            if (to.mainShadowsTexture.IsValid()) b.UseTexture(to.mainShadowsTexture); if (to.additionalShadowsTexture.IsValid()) b.UseTexture(to.additionalShadowsTexture); d.Map = _shade.Map; if (d.Map.IsValid()) b.UseTexture(d.Map);
            d.View = gun.worldToCameraMatrix; d.Lens = gun.projectionMatrix; d.WorldView = cam.GetViewMatrix(); d.WorldLens = cam.GetProjectionMatrix(); d.Near = gun.nearClipPlane; d.Far = gun.farClipPlane; d.Flip = SystemInfo.graphicsUVStartsAtTop && (!to.isActiveTargetBackBuffer || cam.targetTexture); d.Samples = cam.cameraTargetDescriptor.msaaSamples > 1;
            d.Shade = _shade; d.Lamps = _shade.Lamps(frame); d.Lights = _shade.Lights(frame);
            b.AllowPassCulling(false); b.AllowGlobalStateModification(true); b.SetRenderFunc(static (Data d, RasterGraphContext c) => Draw(d, c.cmd));
        }

        static void Draw(Data d, RasterCommandBuffer cmd)
        {
            foreach (var k in World) cmd.SetKeyword(k, false); cmd.SetKeyword(Analytic, true);
            cmd.ClearRenderTarget(true, false, Color.clear);
            var x = SystemInfo.usesReversedZBuffer ? d.Far / d.Near - 1 : 1 - d.Far / d.Near; var y = SystemInfo.usesReversedZBuffer ? 1 : d.Far / d.Near;
            cmd.SetGlobalVector(Planes, new Vector4(d.Flip ? -1 : 1, d.Near, d.Far, 1 / d.Far)); cmd.SetGlobalVector(ZBuffer, new Vector4(x, y, x / d.Far, y / d.Far));
            RenderingUtils.SetViewAndProjectionMatrices(cmd, d.View, GL.GetGPUProjectionMatrix(d.Lens, d.Flip), true); if (d.Map.IsValid()) d.Shade.Use(cmd, d.Map); if (d.Lamps != null) GunShade.Use(cmd, d.Lamps); if (d.Lights != null) GunShade.UseLights(cmd, d.Lights);
            cmd.SetGlobalVector(PassData, new Vector4(0, 0, 0, 1)); cmd.SetGlobalFloat(ToMask, d.Samples ? 1 : 0); cmd.DrawRendererList(d.Solid);
            cmd.SetGlobalVector(PassData, Vector4.zero); cmd.SetGlobalFloat(ToMask, 0); cmd.DrawRendererList(d.Clear);
            RenderingUtils.SetViewAndProjectionMatrices(cmd, d.WorldView, GL.GetGPUProjectionMatrix(d.WorldLens, d.Flip), true);
        }
    }
}
