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
        private static Light[] cachedSceneLights;
        private static float nextLightRefreshAt = -1f;

        public static float EstimateRoomLuminance(Vector3 worldPos, Light ignoreA = null, Light ignoreB = null)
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

            // Account for nearby active realtime Point/Spot practicals (e.g. Mailbox warm rim R, desk lamps, barred rakes)
            // so inspecting white paper beside a bright night lamp never blows out handwriting!
            float now = Time.unscaledTime;
            if (cachedSceneLights == null || now >= nextLightRefreshAt)
            {
                cachedSceneLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                nextLightRefreshAt = now + 0.35f;
            }
            float localPracticalLum = 0f;
            for (int i = 0; i < cachedSceneLights.Length; i++)
            {
                var l = cachedSceneLights[i];
                if (l == null || l == ignoreA || l == ignoreB || !l.isActiveAndEnabled || l.intensity <= 0.01f) continue;
                if (l.type == LightType.Directional)
                {
                    localPracticalLum += ColorLuminance(l.color) * l.intensity * 0.35f;
                    continue;
                }
                float range = Mathf.Max(0.1f, l.range);
                Vector3 toStage = worldPos - l.transform.position;
                float d2 = toStage.sqrMagnitude;
                if (d2 >= range * range) continue;
                float dist = Mathf.Sqrt(d2);
                float norm = dist / range;
                float window = Mathf.Max(0f, 1f - norm * norm);
                float atten = (window * window) / Mathf.Max(0.18f, d2);
                if (l.type == LightType.Spot && dist > 0.001f)
                {
                    float cosAngle = Vector3.Dot(l.transform.forward, toStage / dist);
                    float outerCos = Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad);
                    if (cosAngle <= outerCos) continue;
                    float innerCos = Mathf.Cos(Mathf.Min(l.spotAngle * 0.5f - 1f, l.innerSpotAngle * 0.5f) * Mathf.Deg2Rad);
                    atten *= Mathf.Clamp01((cosAngle - outerCos) / Mathf.Max(0.001f, innerCos - outerCos));
                }
                localPracticalLum += ColorLuminance(l.color) * l.intensity * atten * 0.14f;
            }
            lum += Mathf.Min(1.65f, localPracticalLum);

            return Mathf.Clamp(lum, 0.02f, 2.5f);
        }

        /// <summary>
        /// Returns a multiplier in [0.22..1.24]: pitch-dark Layer R rooms (lum &lt; 0.14) receive an adaptive
        /// scotopic reading lift so aged paper ink, kraft envelopes, and oxidized 3D props read effortlessly
        /// with crisp contrast; bright Layer B rooms or bright outdoor practicals pull local lights down to prevent washout.
        /// </summary>
        public static float AmbientCompensation(Vector3 worldPos, Light ignoreA = null, Light ignoreB = null)
        {
            float lum = EstimateRoomLuminance(worldPos, ignoreA, ignoreB);
            if (lum < 0.16f)
            {
                float darkT = 1f - Mathf.InverseLerp(0.03f, 0.16f, lum);
                return Mathf.Lerp(1.00f, 1.22f, darkT);
            }
            float brightT = Mathf.InverseLerp(0.16f, 0.92f, lum);
            return Mathf.Lerp(1.00f, 0.22f, brightT);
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
            float ambientFactor = AmbientCompensation(stageWorldPos, keyLight, rimLight);
            float factor = invSqScale * ambientFactor;
            // Subtle cool-sky grazing rim boost in dark R cleanly separates dark props & paper edges from shadow!
            float rimBoost = ambientFactor > 1.06f ? Mathf.Lerp(1.0f, 1.28f, (ambientFactor - 1.06f) / 0.40f) : 1.0f;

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
