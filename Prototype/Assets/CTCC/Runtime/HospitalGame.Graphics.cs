using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    // Per-tier camera, atmospheric RenderGraph quality, lens flare, probe resolution & frame-pacing settings.
    // High enables full SMAA High + dithering + HDR atmospheric height-fog + HQ Bloom + subtle optical lens flare + 256px probes.
    // Medium runs lightweight height-fog (0.55) + fast bloom + 128px probes to preserve TASK031-D <=16.6ms headroom.
    public sealed partial class HospitalGame
    {
        private bool tierBaselineCaptured;
        private AntialiasingMode tierBaselineAntialiasing;
        private AntialiasingQuality tierBaselineAntialiasingQuality;
        private bool tierBaselineDithering;

        // Unity charges non-streaming textures to the same budget. With all
        // hospital wings loaded they alone can exceed the streaming allowance.
        // Track that floor separately, leaving headroom for buffers and meshes.
        private float[] mipAllowances;
        private int mipTier = -1, mipCeiling;
        private float nextMipUpdate;

        private void ConfigureMaterialStreaming(bool enabled)
        {
            if (Application.isEditor || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            int tier = QualitySettings.GetQualityLevel();
            mipAllowances ??= new float[QualitySettings.names.Length];
            if (mipAllowances[tier] <= 0f)
                mipAllowances[tier] = QualitySettings.streamingMipmapsMemoryBudget;
            mipTier = enabled && QualitySettings.streamingMipmapsActive ? tier : -1;
            if (mipTier < 0) return;
            mipCeiling = Mathf.Min(3072, Mathf.Min(SystemInfo.graphicsMemorySize * 3 / 8,
                SystemInfo.systemMemorySize / 6));
            nextMipUpdate = 0f;
            RefreshMaterialStreaming();
        }

        private void RefreshMaterialStreaming()
        {
            if (mipTier < 0 || Time.unscaledTime < nextMipUpdate) return;
            nextMipUpdate = Time.unscaledTime + 1f;
            if (mipTier != QualitySettings.GetQualityLevel() || !QualitySettings.streamingMipmapsActive) return;
            float allowance = mipAllowances[mipTier];
            int fixedMiB = (int)(Texture.nonStreamingTextureMemory >> 20);
            float target = Mathf.Max(allowance, Mathf.Min(mipCeiling, fixedMiB + allowance));
            if (Mathf.Abs(target - QualitySettings.streamingMipmapsMemoryBudget) >= 32f)
                QualitySettings.streamingMipmapsMemoryBudget = target;
        }

        private void ApplyGraphicsTierCameraSettings()
        {
            string tierName = QualitySettings.names[QualitySettings.GetQualityLevel()];
            bool isHigh = tierName == "High";
            bool isMedium = tierName == "Medium";
            ConfigureMaterialStreaming(isHigh || isMedium);

            Shader.SetGlobalFloat("_CtccAtmosQuality", isHigh ? 1.0f : (isMedium ? 0.55f : 0.0f));
            scene?.ApplyProbeQualityTier(isHigh);

            void SyncVolumeTier(Volume vol)
            {
                if (vol == null || vol.sharedProfile == null) return;
                if (vol.sharedProfile.TryGet<ScreenSpaceLensFlare>(out var flare))
                    flare.active = isHigh;
                if (vol.sharedProfile.TryGet<Bloom>(out var bloom))
                    bloom.highQualityFiltering.Override(isHigh);
            }
            SyncVolumeTier(scene?.realGrade);
            SyncVolumeTier(scene?.reportGrade);

            var eye = player != null ? player.Eye : null;
            if (eye == null) return;
            var data = eye.GetUniversalAdditionalCameraData();
            if (data == null) return;
            if (!tierBaselineCaptured)
            {
                tierBaselineAntialiasing = data.antialiasing;
                tierBaselineAntialiasingQuality = data.antialiasingQuality;
                tierBaselineDithering = data.dithering;
                tierBaselineCaptured = true;
            }
            if (isHigh)
            {
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.dithering = true;
            }
            else
            {
                data.antialiasing = tierBaselineAntialiasing;
                data.antialiasingQuality = tierBaselineAntialiasingQuality;
                data.dithering = tierBaselineDithering;
            }

            // Smooth interactive frame pacing (untouched during benchmark/QA/shot capture which override vSyncCount themselves).
            bool automatedRun = qaFolder != null
                || Argument("-ctcc-benchmark") != null
                || Argument("-ctcc-input-qa") != null;
            if (!automatedRun)
            {
                double refreshHz = Screen.currentResolution.refreshRateRatio.value;
                // Synchronize strictly with Windows DWM VBlank (never unsynced vSyncCount=0 + targetFrameRate=60 sleep jitter!)
                QualitySettings.vSyncCount = refreshHz >= 100.0 ? 2 : 1;
                Application.targetFrameRate = -1;
            }
        }
    }
}
