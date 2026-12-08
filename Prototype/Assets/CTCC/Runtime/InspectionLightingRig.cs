using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC
{
    /// <summary>
    /// Shared physically-calibrated inspection lighting helper (Issue 02).
    /// Compensates close-up inspection/inventory point lights for:
    ///   1) Perspective-invariant stage pull-in scaling (inverse-square scale*scale), preventing close-wall blowout.
    ///   2) Ambient room illumination (baked LightProbes + RenderSettings ambient + Layer B fluorescent overhead),
    ///      so papers, kraft envelopes, and 3D props preserve crisp ink contrast and material detail in both Layer R and B.
    /// </summary>
    internal static class InspectionLightingRig
    {
        public static float EstimateRoomLuminance(Vector3 worldPos)
        {
            float lum = ColorLuminance(RenderSettings.ambientEquatorColor) * 0.45f
                      + ColorLuminance(RenderSettings.ambientSkyColor) * 0.35f
                      + ColorLuminance(RenderSettings.ambientGroundColor) * 0.20f;

            if (LightmapSettings.lightProbes != null && LightmapSettings.lightProbes.count > 0)
            {
                LightProbes.GetInterpolatedProbe(worldPos, null, out SphericalHarmonicsL2 sh);
                // L0 DC band gives average diffuse irradiance across all directions
                float r = Mathf.Max(0f, sh[0, 0] * 0.886227f);
                float g = Mathf.Max(0f, sh[1, 0] * 0.886227f);
                float b = Mathf.Max(0f, sh[2, 0] * 0.886227f);
                float probeLum = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                lum = Mathf.Max(lum, probeLum);
            }

            return Mathf.Clamp(lum, 0.02f, 2.5f);
        }

        /// <summary>
        /// Returns a multiplier in [0.34..1.48]: pitch-dark Layer R rooms (lum &lt; 0.14) receive an adaptive
        /// scotopic reading lift so aged paper ink, kraft envelopes, and oxidized 3D props read effortlessly
        /// with crisp contrast; bright Layer B fluorescent rooms pull local lights down to prevent washout.
        /// </summary>
        public static float AmbientCompensation(Vector3 worldPos)
        {
            float lum = EstimateRoomLuminance(worldPos);
            if (lum < 0.16f)
            {
                float darkT = 1f - Mathf.InverseLerp(0.03f, 0.16f, lum);
                return Mathf.Lerp(1.04f, 1.26f, darkT);
            }
            float brightT = Mathf.InverseLerp(0.16f, 0.78f, lum);
            return Mathf.Lerp(1.04f, 0.34f, brightT);
        }

        public static void ApplyPointRig(
            Light keyLight,
            Light rimLight,
            Vector3 stageWorldPos,
            float baseKeyIntensity,
            float baseRimIntensity,
            float stageScale = 1f)
        {
            float clampedScale = Mathf.Clamp(stageScale, 0.22f, 1.35f);
            float invSqScale = clampedScale * clampedScale;
            float ambientFactor = AmbientCompensation(stageWorldPos);
            float factor = invSqScale * ambientFactor;
            // Subtle cool-sky grazing rim boost in dark R cleanly separates dark props & paper edges from shadow!
            float rimBoost = ambientFactor > 1.08f ? Mathf.Lerp(1.0f, 1.32f, (ambientFactor - 1.08f) / 0.40f) : 1.0f;

            if (keyLight != null)
            {
                keyLight.intensity = baseKeyIntensity * factor;
                keyLight.range = Mathf.Max(0.45f, 1.55f * clampedScale);
            }
            if (rimLight != null)
            {
                rimLight.intensity = baseRimIntensity * factor * rimBoost;
                rimLight.range = Mathf.Max(0.40f, 1.35f * clampedScale);
            }
        }

        private static float ColorLuminance(Color c) =>
            0.2126f * c.linear.r + 0.7152f * c.linear.g + 0.0722f * c.linear.b;
    }
}
