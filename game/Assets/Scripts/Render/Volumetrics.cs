using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Kit.Bttb
{
    /// <summary>
    /// Air you can see. Two things: a walk through the haze at half size that asks the shadow map and the clouds where the sun gets to (Fog.shader), and beams smeared from the bright sky round the sun, which reach further than any shadow map (Post.shader).
    /// In the namespace Kit so that the project setup adds it to every pipeline by itself. Look switches it.
    /// </summary>
    public sealed class Air : ScriptableRendererFeature
    {
        /// <summary>Set by Look each frame.</summary>
        public static bool Fog = true, Rays = true;
        public Shader FogShade, RayShade; Material fog, rays; Walk pass; bool sought; static readonly int Ray = Shader.PropertyToID("_BRay");

        /// <summary>Called by the project setup for each tier.</summary>
        public void OnKitSetup(string tier) { FogShade = Shader.Find("Hidden/Bttb/Fog"); RayShade = Shader.Find("Hidden/Bttb/Post"); SetActive(tier != "Low"); }
        public override void Create() { pass = new Walk { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; }
        protected override void Dispose(bool d) { CoreUtils.Destroy(fog); CoreUtils.Destroy(rays); fog = rays = null; }
        public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d)
        {
            if ((!Fog && !Rays) || pass == null || !d.cameraData.postProcessEnabled || d.cameraData.cameraType != CameraType.Game || !SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormatUsage.Render)) return;
            if (!sought) { sought = true; /* once: a missing shader must not be looked for in every frame */ if (!FogShade) FogShade = global::Bttb.Refs.Find("Hidden/Bttb/Fog"); if (!RayShade) RayShade = global::Bttb.Refs.Find("Hidden/Bttb/Post"); } if (!fog && FogShade) fog = CoreUtils.CreateEngineMaterial(FogShade); if (!rays && RayShade) rays = CoreUtils.CreateEngineMaterial(RayShade);
            pass.Fog = Fog ? fog : null; pass.Rays = null;
            if (Rays && rays)
            {
                var c = d.cameraData.camera; var t = c.transform; Vector3 sun = global::Bttb.Look.SunDir; float ahead = Vector3.Dot(t.forward, sun); if (ahead > .12f)
                {
                    Vector3 v = c.WorldToViewportPoint(t.position + sun * Mathf.Max(10, c.nearClipPlane * 20)); float off = Mathf.Max(Mathf.Abs(v.x - .5f), Mathf.Abs(v.y - .5f)); var q = global::Bttb.Look.SunColour; float k = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.62f, 1.25f, off)) * Mathf.InverseLerp(.12f, .4f, ahead) * Mathf.Clamp01(Mathf.Max(q.r, q.b) * .4f) * .30f;
                    if (k > .004f) { rays.SetVector(Ray, new Vector4(v.x, v.y, k, c.aspect)); pass.Rays = rays; }
                }
            }
            if (!pass.Fog && !pass.Rays) return; pass.ConfigureInput(ScriptableRenderPassInput.Depth); r.EnqueuePass(pass);
        }

        sealed class Walk : ScriptableRenderPass
        {
            public Material Fog, Rays; sealed class Data { public Material M; public TextureHandle Src; public int Pass; } static readonly Vector4 whole = new(1, 1, 0, 0);
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var res = f.Get<UniversalResourceData>(); var cam = f.Get<UniversalCameraData>(); if (!res.cameraDepthTexture.IsValid() || res.isActiveTargetBackBuffer) return; int w = cam.cameraTargetDescriptor.width, h = cam.cameraTargetDescriptor.height;
                if (Fog)
                {
                    var d = new TextureDesc(Mathf.Max(1, w / 2), Mathf.Max(1, h / 2)) { format = GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Air" }; var a = g.CreateTexture(d); d.name = "Air soft"; var b = g.CreateTexture(d);
                    Step(g, "Air walk", Fog, TextureHandle.nullHandle, a, 0, res, true); Step(g, "Air soften", Fog, a, b, 1, res, false); Step(g, "Air lay", Fog, b, res.activeColorTexture, 2, res, false, true);
                }
                if (Rays)
                {
                    var d = new TextureDesc(Mathf.Max(1, w / 4), Mathf.Max(1, h / 4)) { format = SystemInfo.IsFormatSupported(GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormatUsage.Render) ? GraphicsFormat.B10G11R11_UFloatPack32 : GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Rays" }; var a = g.CreateTexture(d); d.name = "Rays long"; var b = g.CreateTexture(d); d.name = "Rays smooth"; var c = g.CreateTexture(d);
                    Step(g, "Rays bright", Rays, res.activeColorTexture, a, 0, res, false); Step(g, "Rays smear", Rays, a, b, 1, res, false); Step(g, "Rays smooth", Rays, b, c, 2, res, false); Step(g, "Rays add", Rays, c, res.activeColorTexture, 3, res, false, true);
                }
            }
            static void Step(RenderGraph g, string n, Material m, TextureHandle src, TextureHandle to, int p, UniversalResourceData res, bool shadow, bool over = false)
            {
                using var b = g.AddRasterRenderPass<Data>(n, out var d); d.M = m; d.Src = src; d.Pass = p; if (src.IsValid()) b.UseTexture(src); b.UseTexture(res.cameraDepthTexture); if (shadow && res.mainShadowsTexture.IsValid()) b.UseTexture(res.mainShadowsTexture); b.UseAllGlobalTextures(true); b.SetRenderAttachment(to, 0, over ? AccessFlags.ReadWrite : AccessFlags.Write);
                b.SetRenderFunc(static (Data q, RasterGraphContext x) => { if (q.Src.IsValid()) Blitter.BlitTexture(x.cmd, q.Src, whole, q.M, q.Pass); else Blitter.BlitTexture(x.cmd, whole, q.M, q.Pass); });
            }
        }
    }
}
