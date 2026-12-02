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

        [Range(0f, 0.08f)] public float fogDensityR = 0.0155f;
        [Range(0f, 0.05f)] public float fogDensityB = 0.0075f;
        [Range(0.1f, 1.5f)] public float heightFalloff = 0.52f;
        [Range(0f, 0.45f)] public float indoorFogStrength = 0.17f;
        [Range(0f, 1.5f)] public float haloStrength = 0.92f;
        [Range(0f, 0.85f)] public float contactShadowStrength = 0.48f;

        private AtmospherePass pass;
        private Material runtimeMaterial;

        private static readonly int IdAtmosQuality = Shader.PropertyToID("_CtccAtmosQuality");
        private static readonly int IdFogDensityR = Shader.PropertyToID("_FogDensityR");
        private static readonly int IdFogDensityB = Shader.PropertyToID("_FogDensityB");
        private static readonly int IdHeightFalloff = Shader.PropertyToID("_HeightFalloff");
        private static readonly int IdIndoorFog = Shader.PropertyToID("_IndoorFogStrength");
        private static readonly int IdHaloStrength = Shader.PropertyToID("_HaloStrength");
        private static readonly int IdContactShadow = Shader.PropertyToID("_ContactShadowStrength");

        public override void Create()
        {
            EnsureMaterial();
            pass ??= new AtmospherePass();
            pass.renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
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

            pass.Setup(runtimeMaterial);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(runtimeMaterial);
            runtimeMaterial = null;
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
