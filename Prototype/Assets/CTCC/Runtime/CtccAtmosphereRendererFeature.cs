using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    /// <summary>
    /// URP 17.3 RenderGraph zero-copy atmospheric height-fog & analytical volumetric halo pass.
    /// Runs BeforeRenderingTransparents directly on activeColorTexture with Blend One OneMinusSrcAlpha,
    /// skipping non-MainCamera views (ReflectionProbes, Diegetic UI inspector cameras) and Low quality tier.
    /// </summary>
    public sealed class CtccAtmosphereRendererFeature : ScriptableRendererFeature
    {
        public Shader atmosphereShader;
#if !CTCC_SHIPPING_BUILD
        internal static bool BypassGlossForQA;
        internal static int ReflectionDrawsForQA;
#endif

        [Range(0f, 0.08f)] public float fogDensityR = 0.0165f;
        [Range(0f, 0.05f)] public float fogDensityB = 0.0072f;
        [Range(0.1f, 1.5f)] public float heightFalloff = 0.50f;
        [Range(0f, 0.45f)] public float indoorFogStrength = 0.18f;
        [Range(0f, 1.5f)] public float haloStrength = 0.96f;
        [Range(0f, 0.85f)] public float contactShadowStrength = 0.58f;
        [Range(0f, 1.5f)] public float volumetricShaftStrength = 1.0f;

        private AtmospherePass pass;
        private ReflectionPass reflections;
        private Material runtimeMaterial;

        private static readonly int IdAtmosQuality = Shader.PropertyToID("_CtccAtmosQuality");
        private static readonly int IdFogDensityR = Shader.PropertyToID("_FogDensityR");
        private static readonly int IdFogDensityB = Shader.PropertyToID("_FogDensityB");
        private static readonly int IdHeightFalloff = Shader.PropertyToID("_HeightFalloff");
        private static readonly int IdIndoorFog = Shader.PropertyToID("_IndoorFogStrength");
        private static readonly int IdHaloStrength = Shader.PropertyToID("_HaloStrength");
        private static readonly int IdContactShadow = Shader.PropertyToID("_ContactShadowStrength");
        private static readonly int IdVolumetricShaft = Shader.PropertyToID("_VolumetricShaftStrength");

        public override void Create()
        {
            EnsureMaterial();
            pass ??= new AtmospherePass();
            pass.renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
            reflections ??= new ReflectionPass();
        }

        private bool EnsureMaterial()
        {
            if (runtimeMaterial != null) return true;
            var shader = atmosphereShader != null ? atmosphereShader : Shader.Find("CTCC/AtmosphericHeightFog");
            if (shader == null) return false;
            runtimeMaterial = CoreUtils.CreateEngineMaterial(shader);
            return runtimeMaterial != null;
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var cam = renderingData.cameraData.camera;
            if (cam == null || renderingData.cameraData.cameraType != CameraType.Game || renderingData.cameraData.isPreviewCamera)
                return;
            if (!cam.CompareTag("MainCamera"))
                return;
            if (Shader.GetGlobalFloat(IdAtmosQuality) <= 0.01f)
                return;
            if (!EnsureMaterial())
                return;

            runtimeMaterial.SetFloat(IdFogDensityR, fogDensityR);
            runtimeMaterial.SetFloat(IdFogDensityB, fogDensityB);
            runtimeMaterial.SetFloat(IdHeightFalloff, heightFalloff);
            runtimeMaterial.SetFloat(IdIndoorFog, indoorFogStrength);
            runtimeMaterial.SetFloat(IdHaloStrength, haloStrength);
            runtimeMaterial.SetFloat(IdContactShadow, contactShadowStrength);
            runtimeMaterial.SetFloat(IdVolumetricShaft, volumetricShaftStrength);

            pass.Setup(runtimeMaterial);
            bool gloss = Shader.GetGlobalFloat(IdAtmosQuality) > .95f && renderingData.cameraData.requiresOpaqueTexture;
#if !CTCC_SHIPPING_BUILD
            gloss &= !BypassGlossForQA;
#endif
            if (gloss)
                renderer.EnqueuePass(reflections);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(runtimeMaterial);
            runtimeMaterial = null;
        }

        // Draw only visible fragments of materials with an explicit gloss pass.
        // The opaque copy is read-only. The destination receives a signed HDR
        // specular correction before fog, glass, particles and post processing.
        private sealed class ReflectionPass : ScriptableRenderPass
        {
            private static readonly ShaderTagId Tag = new("CTCCReflections");
            private sealed class PassData
            {
                public RendererListHandle surfaces;
            }

            public ReflectionPass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Color);
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var buffers = frame.Get<UniversalResourceData>();
                if (buffers.isActiveTargetBackBuffer || !buffers.cameraOpaqueTexture.IsValid() ||
                    !buffers.cameraDepthTexture.IsValid()) return;
                var scene = frame.Get<UniversalRenderingData>();
                var camera = frame.Get<UniversalCameraData>();
                var draw = RenderingUtils.CreateDrawingSettings(Tag, scene, camera,
                    frame.Get<UniversalLightData>(), camera.defaultOpaqueSortFlags);
                var filter = new FilteringSettings(RenderQueueRange.opaque);
                using var builder = graph.AddRasterRenderPass<PassData>("CTCC Local reflections", out var data);
                data.surfaces = graph.CreateRendererList(new RendererListParams(scene.cullResults, draw, filter));
                builder.UseRendererList(data.surfaces);
                builder.UseTexture(buffers.cameraOpaqueTexture, AccessFlags.Read);
                builder.UseTexture(buffers.cameraDepthTexture, AccessFlags.Read);
                builder.SetRenderAttachmentDepth(buffers.activeDepthTexture, AccessFlags.Read);
                builder.SetRenderAttachment(buffers.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                {
                    ctx.cmd.DrawRendererList(d.surfaces);
#if !CTCC_SHIPPING_BUILD
                    ++ReflectionDrawsForQA;
#endif
                });
            }
        }

        private sealed class AtmospherePass : ScriptableRenderPass
        {
            private Material material;
            private readonly ProfilingSampler sampler = new("CTCC Atmospheric Height Fog");

            private sealed class PassData
            {
                public Material material;
            }

            public AtmospherePass()
            {
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public void Setup(Material mat)
            {
                material = mat;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (material == null) return;
                var resourcesData = frameData.Get<UniversalResourceData>();
                if (resourcesData.isActiveTargetBackBuffer) return;

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("CTCC Atmospheric Height Fog", out var passData, sampler))
                {
                    passData.material = material;
                    builder.UseTexture(resourcesData.cameraDepthTexture, AccessFlags.Read);
                    if (resourcesData.mainShadowsTexture.IsValid())
                        builder.UseTexture(resourcesData.mainShadowsTexture, AccessFlags.Read);
                    builder.SetRenderAttachment(resourcesData.activeColorTexture, 0, AccessFlags.Write);
                    builder.AllowGlobalStateModification(false);
                    builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                    {
                        context.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3, 1);
                    });
                }
            }
        }
    }
}
