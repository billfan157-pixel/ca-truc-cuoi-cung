#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#endif

TEXTURE2D(_BaseMap);          SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap);          SAMPLER(sampler_BumpMap);
TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);

float _CTCCReduceWeatherMotion;
float _CTCCMonsoonWetness;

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
    float a = Hash21(i);
    float b = Hash21(i + float2(1.0, 0.0));
    float c = Hash21(i + float2(0.0, 1.0));
    float d = Hash21(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float Fbm3(float2 p)
{
    return Noise2(p) * 0.56 + Noise2(p * 2.09 + 13.4) * 0.29 + Noise2(p * 4.21 - 6.7) * 0.15;
}

float2 RainRippleGrad(float2 worldXZ, float t, float scale, float seedOff)
{
    float2 g = worldXZ * scale;
    float2 cell = floor(g);
    float2 f = frac(g);
    float s = Hash21(cell + seedOff);
    float2 origin = 0.22 + 0.56 * float2(s, Hash21(cell + seedOff + 19.3));
    float age = frac(t * lerp(0.55, 1.12, s) + s);
    float2 delta = f - origin;
    float dist = length(delta) + 1e-4;
    float waveR = age * 0.34;
    float band = abs(dist - waveR);
    float fade = (1.0 - age) * (1.0 - age) * smoothstep(0.0, 0.07, age);
    float crest = exp(-band * band * 2100.0) * fade;
    float slope = crest * sin((dist - waveR) * 85.0);
    return (delta / dist) * slope;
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

    // World-space macro variation kills tile repetition across wide roads & plazas
    float macroA = Fbm3(posWS.xz * 0.14);
    float macroB = Fbm3(posWS.xz * 0.42 + float2(7.3, -4.1));
    half macroShade = 1.0h + (half)((macroA - 0.5) * _MacroBreakup + (macroB - 0.5) * (_MacroBreakup * 0.55));

    // Dry portico mask under LOC01 Entry Canopy & K-D Emergency Porte-Cochère with organic wind-blown rain-mist edge!
    float windMist = (Fbm3(posWS.xz * 0.68 + float2(3.1, -5.7)) - 0.5) * 0.44;
    float inCanopyX = smoothstep(_CanopyDryBox.x - 0.45, _CanopyDryBox.x + 0.20, posWS.x)
                    * (1.0 - smoothstep(_CanopyDryBox.y - 0.20, _CanopyDryBox.y + 0.45, posWS.x));
    float inCanopyZ = smoothstep(_CanopyDryBox.z - 0.45, _CanopyDryBox.z + 0.25, posWS.z)
                    * (1.0 - smoothstep(_CanopyDryBox.w - 0.20, _CanopyDryBox.w + 0.35, posWS.z));
    float canopyShelter1 = inCanopyX * inCanopyZ;

    float inCanopy2X = smoothstep(_CanopyDryBox2.x - 0.15, _CanopyDryBox2.x + 0.25, posWS.x)
                     * (1.0 - smoothstep(_CanopyDryBox2.y - 0.62 + windMist, _CanopyDryBox2.y + 0.28 + windMist, posWS.x));
    float inCanopy2Z = smoothstep(_CanopyDryBox2.z - 0.25 + windMist, _CanopyDryBox2.z + 0.62 + windMist, posWS.z)
                     * (1.0 - smoothstep(_CanopyDryBox2.w - 0.62 + windMist, _CanopyDryBox2.w + 0.25 + windMist, posWS.z));
    float canopyShelter2 = inCanopy2X * inCanopy2Z;
    float canopyShelter = max(canopyShelter1, canopyShelter2);

    // Subtle extra drip-line dampness right outside the K-D canopy eaves (x ~ 49.65m)
    float kdEaveBand = exp(-pow(posWS.x - (_CanopyDryBox2.y + 0.22), 2.0) * 5.2)
                     * smoothstep(_CanopyDryBox2.z - 0.6, _CanopyDryBox2.z + 0.4, posWS.z)
                     * (1.0 - smoothstep(_CanopyDryBox2.w - 0.4, _CanopyDryBox2.w + 0.6, posWS.z));

    // Only upward-facing surfaces accumulate puddles; global _CTCCMonsoonWetness = 1 in R, 0 in B!
    float upMask = saturate((Ngeom.y - 0.65) * 3.0);
    float globalWet = saturate(_CTCCMonsoonWetness * _WetnessScale) * (1.0 - canopyShelter * 0.92);

    // Organic drainage puddle field (slightly deeper along road gutters & courtyard edges)
    float puddleField = Fbm3(posWS.xz * 0.23 + float2(2.7, 5.1)) * 0.72 + macroB * 0.28;
    float drainBias = (exp(-pow(posWS.x - 1.95, 2.0) * 0.45) + exp(-pow(posWS.x - 6.05, 2.0) * 0.45)) * 0.16 * step(posWS.z, -10.5)
                    + kdEaveBand * 0.20;
    float puddleThresh = 1.0 - _PuddleCoverage;
    float dampMask = smoothstep(puddleThresh - 0.22, puddleThresh + 0.04, puddleField + drainBias) * globalWet * upMask;
    float puddleMask = smoothstep(puddleThresh + 0.02, puddleThresh + 0.22, puddleField + drainBias) * globalWet * upMask;

    // Physically accurate wet darkening (porous asphalt & concrete darken while keeping micro-aggregate readable!)
    half3 albedo = baseTex.rgb * _BaseColor.rgb * macroShade;
    half wetDarkFactor = lerp(1.0h, _WetDarken, saturate(globalWet * 0.66 + dampMask * 0.34));
    albedo *= wetDarkFactor;
    albedo = lerp(albedo, albedo * 0.68h, puddleMask);

    // Smoothness: damp asphalt & rain-soaked courtyard tiles gain grazing water-film sheen; standing puddles hit mirror 0.94!
    float3 viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);
    float wetGrazing = pow(1.0 - saturate(dot(Ngeom, viewDirWS)), 2.8) * globalWet * upMask;
    half baseSmooth = saturate(maskTex.a * _Smoothness + (half)((macroB - 0.5) * 0.12));
    half dampSmooth = max(baseSmooth, lerp(0.52h, 0.79h, dampMask) + (half)(wetGrazing * 0.14));
    half film = lerp(globalWet, dampMask, _WetFilmLocalization);
    half smoothness = lerp(baseSmooth, dampSmooth, film);
    smoothness = lerp(smoothness, _PuddleSmoothness, puddleMask);

    // Flatten surface bump inside deep puddles + add animated monsoon raindrop ring normals!
    float3 surfaceN = normalize(mul(normalTS, TBN));
    float3 waterN = Ngeom;

    float moving = 1.0 - saturate(_CTCCReduceWeatherMotion);
    float camDist = length(_WorldSpaceCameraPos - posWS);
    float rippleFade = saturate(1.0 - (camDist - 15.0) / 15.0) * saturate(puddleMask + dampMask * 0.22) * moving * _RippleStrength;
    UNITY_BRANCH if (rippleFade > 0.01)
    {
        float t = _Time.y;
        float2 g1 = RainRippleGrad(posWS.xz, t, 4.4, 3.1);
        float2 g2 = RainRippleGrad(posWS.xz + float2(0.41, 0.29), t * 0.88, 6.8, 29.7);
        float2 rip = (g1 + g2 * 0.65) * 0.30 * rippleFade;
        waterN = normalize(Ngeom + float3(rip.x, 0.0, rip.y));
    }

    float3 finalN = normalize(lerp(surfaceN, waterN, saturate(puddleMask * 0.94 + dampMask * 0.18)));

    SurfaceData surfaceData = (SurfaceData)0;
    surfaceData.albedo = albedo;
    surfaceData.metallic = saturate(maskTex.r);
    surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    surfaceData.smoothness = smoothness;
    surfaceData.normalTS = normalTS;
    surfaceData.occlusion = lerp(1.0h, maskTex.g, _OcclusionStrength);
    surfaceData.emission = half3(0.0h, 0.0h, 0.0h);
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
    inputData.shadowMask = half4(1, 1, 1, 1);

    #if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
        ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
    #endif

    half4 col = UniversalFragmentPBR(inputData, surfaceData);
    col.rgb = MixFog(col.rgb, inputData.fogCoord);
    return col;
    #endif
}
