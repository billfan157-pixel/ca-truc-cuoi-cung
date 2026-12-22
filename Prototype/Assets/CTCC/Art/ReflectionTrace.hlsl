#ifndef CTCC_REFLECTION_TRACE
#define CTCC_REFLECTION_TRACE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

// Return incident radiance and confidence separately. Never clamp a missed
// ray to the border or reuse a previous frame after a reality switch.
bool ProjectReflection(float3 posWS, out float2 uv, out float gap)
{
    float4 clipPos = TransformWorldToHClip(posWS);
    uv = ComputeScreenPos(clipPos).xy / max(clipPos.w, 0.0001);
    gap = 0;
    if (clipPos.w < _ProjectionParams.y || any(uv <= 0.002) || any(uv >= 0.998)) return false;
    gap = clipPos.w - LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
    return true;
}

half4 TraceHospitalReflection(float3 p, float3 n, float3 v, half smoothness)
{
    float3 dir = reflect(-v, n);
    float3 start = p + n * 0.026;
    float2 uv;
    float gap;
    float lo = 0.0;
    bool inFront = false;
    [loop] for (int i = 1; i <= 22; ++i)
    {
        float hi = i * (0.043 + 0.026 * i);
        if (!ProjectReflection(start + dir * hi, uv, gap)) break;
        if (gap < -0.008)
        {
            inFront = true;
            lo = hi;
            continue;
        }
        if (!inFront || gap < 0) continue;
        // A sign change can also be a foreground edge. Reject it after
        // refinement if the two depths never actually meet.
        float2 hitUV = uv;
        float error = gap;
        [unroll] for (int j = 0; j < 4; ++j)
        {
            float mid = (lo + hi) * 0.5;
            ProjectReflection(start + dir * mid, uv, gap);
            if (gap < 0) lo = mid;
            else { hi = mid; hitUV = uv; error = gap; }
        }
        float2 edge = min(hitUV, 1.0 - hitUV);
        float confidence = smoothstep(0.01, 0.10, min(edge.x, edge.y))
            * (1.0 - smoothstep(0.045, 0.13, error))
            * (1.0 - smoothstep(8.0, 13.0, hi)) * smoothstep(0.12, 0.42, hi);
        if (confidence < 0.01) break;
        float2 blur = _CameraOpaqueTexture_TexelSize.xy * (0.45 + (1 - smoothness) * min(10.0, hi * 2.4));
        half3 reflected = SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, hitUV + float2(blur.x, 0), 0).rgb
            + SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, hitUV - float2(blur.x, 0), 0).rgb
            + SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, hitUV + float2(0, blur.y), 0).rgb
            + SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, hitUV - float2(0, blur.y), 0).rgb;
        return half4(min(4.0h, reflected * 0.25h), confidence);
    }
    return 0;
}

half4 SurfaceReflection(float3 p, float3 n, float3 v, half smoothness, half metallic, half3 tint)
{
    float distanceFade = 1 - smoothstep(10.0, 19.0, distance(p, _WorldSpaceCameraPos));
    half gloss = smoothstep(0.32h, 0.86h, smoothness);
    if (gloss * distanceFade < 0.025) return 0;
    half4 hit = TraceHospitalReflection(p, n, v, smoothness);
    float facing = saturate(dot(v, n));
    half3 f0 = lerp(0.036h, tint, metallic);
    half3 fresnel = f0 + (1.0h - f0) * pow(1 - facing, 5);
    // Replace the fraction of the probe lobe for which a local hit exists.
    // Signed delta, HDR additive blending, no extra diffuse or direct light.
    if (hit.a <= 0) return 0;
    float4 screen = ComputeScreenPos(TransformWorldToHClip(p));
    half3 probe = GlossyEnvironmentReflection(reflect(-v, n), p, 1.0h - smoothness, 1.0h, screen.xy / screen.w);
    return half4((hit.rgb - probe) * fresnel * (hit.a * gloss * distanceFade * 0.78h), 0);
}
#endif
