using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// For runs that draw into a texture instead of a window: URP then takes the number of samples and the colour format of its working picture from that texture instead of from the quality tier,
    /// so without this the picture has no MSAA and half the bits, and looks far too cheap. The texture itself can stay as it is on the screen, 8 bits per channel.
    /// </summary>
    public class ScreenMsaa : ScriptableRendererFeature
    {
        /// <summary>Colour format the working picture has on the screen. None = leave it as it is.</summary>
        public static GraphicsFormat Working;
        /// <summary>The camera that gets the interface on top, drawn the way URP does it for a window (StandInScreen). Null = no interface.</summary>
        public static UnityEngine.Camera Interface;
        /// <summary>What the last picture was really drawn into, as the render graph knows it.</summary>
        public static RenderTargetInfo Seen { get; private set; }
        class Look : ScriptableRenderPass { public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame) => Seen = graph.GetRenderTargetInfo(frame.Get<UniversalResourceData>().activeColorTexture); }
        /// <summary>URP's own pass "Draw UIToolkit/uGUI Overlay", which it leaves out when a camera draws into a texture. It shares its targets with the last step of the picture, so the programs of that step get the same formats as on the screen too.</summary>
        class Overlay : ScriptableRenderPass
        {
            class Data { public RendererListHandle List; }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var to = frame.Get<UniversalResourceData>(); if (!to.isActiveTargetBackBuffer) return;
                using var b = graph.AddRasterRenderPass<Data>("Draw UIToolkit/uGUI Overlay", out var d); b.UseAllGlobalTextures(true); b.SetRenderAttachment(to.activeColorTexture, 0); b.SetRenderAttachmentDepth(to.activeDepthTexture, AccessFlags.ReadWrite);
                d.List = graph.CreateUIOverlayRendererList(frame.Get<UniversalCameraData>().camera, UISubset.UIToolkit_UGUI); b.UseRendererList(d.List); b.AllowPassCulling(false); b.SetRenderFunc(static (Data x, RasterGraphContext c) => c.cmd.DrawRendererList(x.List));
            }
        }
        readonly Look _look = new() { renderPassEvent = RenderPassEvent.AfterRenderingOpaques }; readonly Overlay _overlay = new() { renderPassEvent = RenderPassEvent.AfterRendering };

        public override void Create() { }
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            // Ask for the texture of the whole stack: the gun's camera has none of its own, and if the two disagree URP makes the shared working picture anew and the world is gone.
            var c = data.cameraData.camera; if (!data.cameraData.targetTexture) return;
            if (c.allowMSAA) data.cameraData.cameraTargetDescriptor.msaaSamples = UniversalRenderPipeline.asset.msaaSampleCount;
            if (c.allowHDR && Working != GraphicsFormat.None) { data.cameraData.cameraTargetDescriptor.graphicsFormat = Working; renderer.EnqueuePass(_look); }
            if (c == Interface) renderer.EnqueuePass(_overlay);
        }

        /// <summary>Puts this into every renderer of the running quality tier.</summary>
        public static void Install()
        {
            foreach (var d in UniversalRenderPipeline.asset.rendererDataList) { if (!d || d.rendererFeatures.Exists(f => f is ScreenMsaa)) continue; d.rendererFeatures.Insert(0, CreateInstance<ScreenMsaa>()); d.SetDirty(); }
            Working = UniversalRenderPipeline.asset.hdrColorBufferPrecision == HDRColorBufferPrecision._64Bits ? GraphicsFormat.R16G16B16A16_SFloat : GraphicsFormat.B10G11R11_UFloatPack32;
        }
    }
}
