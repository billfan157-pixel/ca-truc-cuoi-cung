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

        private void ApplyGraphicsTierCameraSettings()
        {
            string tierName = QualitySettings.names[QualitySettings.GetQualityLevel()];
            bool isHigh = tierName == "High";
            bool isMedium = tierName == "Medium";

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
