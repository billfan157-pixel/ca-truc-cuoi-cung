using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    // Per-tier camera & frame-pacing settings that cannot live in the RP asset (docs/graphics/graphics-upgrade-research-v1.md, G3/G4).
    // Only the High tier changes AA/dithering: SMAA High + dithering. Low and Medium restore the authored scene values.
    // On high-refresh (>=100 Hz) windowed/borderless displays, smooth 60 FPS DWM pacing prevents 120Hz vSync 60<->40<->30 FPS cliffs.
    public sealed partial class HospitalGame
    {
        private bool tierBaselineCaptured;
        private AntialiasingMode tierBaselineAntialiasing;
        private AntialiasingQuality tierBaselineAntialiasingQuality;
        private bool tierBaselineDithering;

        private void ApplyGraphicsTierCameraSettings()
        {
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
            if (QualitySettings.names[QualitySettings.GetQualityLevel()] == "High")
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
