#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "SurfaceRelief.hlsl"
#include "HospitalFinish.hlsl"
#if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#endif

TEXTURE2D(_BaseMap);          SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap);          SAMPLER(sampler_BumpMap);
TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
TEXTURE2D(_EmissionMap);      SAMPLER(sampler_EmissionMap);

float _CTCCLayerB;

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 uv : TEXCOORD0;
    float2 lightmapUV : TEXCOORD1;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS : TEXCOORD2;
    float4 tangentWS : TEXCOORD3;
    DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 4);
    float fogFactor : TEXCOORD5;
    float4 shadowCoord : TEXCOORD6;
};

Varyings Vert(Attributes input)
{
    Varyings o;
    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    o.positionCS = posInputs.positionCS;
    o.positionWS = posInputs.positionWS;
    o.normalWS = normInputs.normalWS;
    o.tangentWS = float4(normInputs.tangentWS, input.tangentOS.w * GetOddNegativeScale());
    o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, o.lightmapUV);
    OUTPUT_SH(normInputs.normalWS, o.vertexSH);
    o.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
    o.shadowCoord = GetShadowCoord(posInputs);
    return o;
}

float Hash21(float2 p)
{
    p = frac(p * float2(127.1, 311.7));
    p += dot(p, p + 34.5);
    return frac(p.x * p.y);
}

float Noise2(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(
        lerp(Hash21(i), Hash21(i + float2(1.0, 0.0)), f.x),
        lerp(Hash21(i + float2(0.0, 1.0)), Hash21(i + float2(1.0, 1.0)), f.x),
        f.y);
}

half4 Frag(Varyings input) : SV_Target
{
    half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
    half4 maskTex = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, input.uv);
    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);

    float3 posWS = input.positionWS;
    float3 Ngeom = normalize(input.normalWS);
    float3 T = normalize(input.tangentWS.xyz);
    float3 B = normalize(cross(Ngeom, T) * input.tangentWS.w);
    float3x3 TBN = float3x3(T, B, Ngeom);

    half3 albedo = baseTex.rgb * _BaseColor.rgb;
    half metallic = saturate(maskTex.r * _Metallic);
    half smoothness = saturate(maskTex.a * _Smoothness);
    half ao = lerp(1.0h, maskTex.g, _OcclusionStrength);
    half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;

    // DEC-WORLD-20 P1-6: Per-instance world-pivot micro-variation so adjacent beds, chairs, doors & cabinets never look cloned!
    float3 objPivot = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
    float instSeedA = Hash21(objPivot.xz * 1.73 + objPivot.y * 3.11);
    float instSeedB = Hash21(objPivot.zx * 2.41 + float2(11.3, 5.7));
    float emMaskPre = saturate(1.0 - dot(emission, half3(1.0h, 1.0h, 1.0h)) * 4.0);
    half3 instTint = lerp(half3(0.955h, 0.968h, 0.975h), half3(1.042h, 1.022h, 0.965h), (half)instSeedA);
    albedo *= lerp(half3(1.0h, 1.0h, 1.0h), instTint, (half)(emMaskPre * 0.85));
    smoothness = saturate(smoothness + (half)((instSeedB - 0.5) * 0.075 * emMaskPre));

    // Normal-derived micro-cavity grounding (highlights bevels, louvers, rivets, caster forks & panel seams)
    float normalSteep = saturate(length(normalTS.xy) * 1.45);
    half microCavity = (half)lerp(1.0, 1.0 - (float)_CavityStrength, normalSteep * saturate(_BumpScale));

    float absNx = abs(Ngeom.x);
    float absNy = abs(Ngeom.y);
    float2 worldProj = absNy > 0.65 ? posWS.xz : (absNx > 0.65 ? posWS.zy : posWS.xy);

    // Near-field high-frequency tactile surface breakup (< 3.8 m) so 1024/2048 atlases stay razor-sharp up close
    float camDist = length(_WorldSpaceCameraPos - posWS);
    float microFade = saturate(1.0 - (camDist - 1.6) / 2.4) * (float)_MicroGrain;
    HardwareFinish(input.uv, _ReliefParams.x, camDist, metallic, 1.0h - (half)_CTCCLayerB,
                   albedo, normalTS, smoothness);
    normalTS = normalize(half3(normalTS.xy * (1.0h + (half)microFade*.35h), normalTS.z));

    // Physical settling: upward gravity dust veil on top ledges + floor contact grime (gated to skip mid-height vertical faces!)
    float rWeight = 1.0 - saturate(_CTCCLayerB);
    float emMask = saturate(1.0 - dot(emission, half3(1.0h, 1.0h, 1.0h)) * 4.0);
    float storeyY = posWS.y < -0.5 ? clamp(posWS.y + 3.40, 0.0, 3.60) : clamp(posWS.y - floor(max(0.0, posWS.y + 0.06) / 4.0) * 4.0, 0.0, 3.65);
    UNITY_BRANCH if (emMask > 0.05 && (Ngeom.y > 0.40 || storeyY < 0.45))
    {
        float dustNoise = Noise2(worldProj * 2.8) * 0.65 + Noise2(worldProj * 11.5) * 0.35;
        if (Ngeom.y > 0.40)
        {
            float upMask = smoothstep(0.42, 0.92, Ngeom.y) * smoothstep(0.22, 0.80, dustNoise);
            float dustLayer = lerp(0.24, 1.0, rWeight);
            half dustAmt = (half)(upMask * (float)_DustStrength * dustLayer * emMask);
            albedo = lerp(albedo, half3(0.32h, 0.34h, 0.30h), dustAmt * 0.68h);
            smoothness = lerp(smoothness, min(smoothness, 0.14h), dustAmt * 0.88h);
            metallic *= (1.0h - dustAmt * 0.55h);
        }
        if (storeyY < 0.45)
        {
            float floorSkirt = (1.0 - smoothstep(0.02, 0.28 + dustNoise * 0.14, storeyY)) * (float)_BaseGrime * lerp(0.30, 1.0, rWeight) * emMask;
            albedo = lerp(albedo, albedo * half3(0.46h, 0.49h, 0.43h), (half)floorSkirt);
            ao *= (half)(1.0 - floorSkirt * 0.42);
        }
    }

    ApplySurfaceRelief(input.uv, maskTex.b, metallic, 1.0h, camDist, normalTS, albedo, smoothness, ao);
    float3 finalN = normalize(mul(normalTS, TBN));
    float3 viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);

    // DEC-WORLD-20 P2-8: Tactile leather/vinyl/soft-fabric grazing velvet-sheen & crease cavity
    // Targets non-metallic mid-smoothness upholstery (vinyl exam couches, wheelchair leather, mattresses, cushions)
    half softLeatherMask = (1.0h - smoothstep(0.06h, 0.22h, metallic))
                         * smoothstep(0.24h, 0.40h, smoothness)
                         * (1.0h - smoothstep(0.58h, 0.78h, smoothness))
                         * (half)emMask;
    half softNdotV = saturate((half)dot(finalN, viewDirWS));
    half softGrazing = pow(1.0h - softNdotV, 3.1h);
    albedo = lerp(albedo, saturate(albedo * 1.16h + half3(0.026h, 0.028h, 0.025h)), softLeatherMask * softGrazing * 0.44h);
    smoothness = saturate(smoothness + softLeatherMask * softGrazing * 0.08h);
    microCavity *= lerp(1.0h, 0.86h, softLeatherMask * (half)normalSteep * 0.65h);

    SurfaceData surfaceData = (SurfaceData)0;
    surfaceData.albedo = albedo * lerp(1.0h, microCavity, 0.58h);
    surfaceData.metallic = metallic;
    surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    surfaceData.smoothness = lerp(smoothness, FilterFinish(smoothness, finalN), 1.0h);
    surfaceData.normalTS = normalTS;
    surfaceData.occlusion = ao * microCavity;
    surfaceData.emission = emission;
    surfaceData.alpha = 1.0h;

    #if defined(CTCC_REFLECTIONS)
        return SurfaceReflection(posWS, finalN, viewDirWS, surfaceData.smoothness, surfaceData.metallic, surfaceData.albedo);
    #else
    InputData inputData = (InputData)0;
    inputData.positionWS = posWS;
    inputData.normalWS = finalN;
    inputData.viewDirectionWS = viewDirWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
        inputData.shadowCoord = input.shadowCoord;
    #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        inputData.shadowCoord = TransformWorldToShadowCoord(posWS);
    #else
        inputData.shadowCoord = float4(0, 0, 0, 0);
    #endif
    inputData.fogCoord = InitializeInputDataFog(float4(posWS, 1.0), input.fogFactor);
    inputData.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, finalN);
    IndirectFinish(inputData, (half)_CTCCLayerB, 1.0h);
    inputData.shadowMask = half4(1, 1, 1, 1);

    #if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
        ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
    #endif

    half4 col = UniversalFragmentPBR(inputData, surfaceData);
    SoftenHotspot(col.rgb, surfaceData.emission, 1.0h);
    col.rgb = MixFog(col.rgb, inputData.fogCoord);
    return col;
    #endif
}
