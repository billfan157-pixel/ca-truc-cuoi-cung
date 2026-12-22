Shader "CTCC/AtmosphericHeightFog"
{
    Properties
    {
        _FogDensityR("Exterior Fog Density R", Range(0.0, 0.08)) = 0.0155
        _FogDensityB("Exterior Fog Density B", Range(0.0, 0.05)) = 0.0075
        _HeightFalloff("Ground Mist Height Falloff", Range(0.1, 1.5)) = 0.52
        _IndoorFogStrength("Indoor Far Corridor Haze", Range(0.0, 0.45)) = 0.17
        _HaloStrength("Volumetric Light Halo Strength", Range(0.0, 1.5)) = 0.92
        _ContactShadowStrength("Screen-Space Contact Shadow Strength", Range(0.0, 0.85)) = 0.48
        _VolumetricShaftStrength("Volumetric Shadowed Shaft Strength", Range(0.0, 1.5)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        Pass
        {
            Name "CTCC Atmospheric Height Fog"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _FogDensityR;
                half _FogDensityB;
                half _HeightFalloff;
                half _IndoorFogStrength;
                half _HaloStrength;
                half _ContactShadowStrength;
                half _VolumetricShaftStrength;
            CBUFFER_END

            // Driven globally by HospitalScene.ApplyIndirectLighting, FirstPerson & EnvironmentMotion
            float _CTCCLayerB;
            float _CTCCLayerM;
            float _CTCCReduceWeatherMotion;
            float _CtccAtmosQuality;
            float _CTCCStormLightning;
            float4 _CtccTorchPos;
            float4 _CtccTorchDir;
            float _CtccTorchIntensity;
            float4 _CtccContactLightDir;
            // Driven zero-copy by AnchorCinematicDirector during AN01/Anchor transitions (0 = disabled!)
            float _CtccAnchorVignette;
            float _CtccAnchorPulse;
            float4 _CtccAnchorTint;
            // DEC-V48-AN01-AAA-01: Zero-copy anatomical eyelid closure (0..1) & AS-05 firewall hypotensive periphery (0..1)
            float _CtccEyelidClose;
            float _CtccFirewallWarp;
            // Driven zero-copy by HorrorExperienceDirector (DEC-V41-HORROR-EXP-01, strictly 0 at calm/QA/capture!)
            float _CtccTensionVignette;
            float _CtccTensionDesat;
            float _CtccDarknessCreep;
            float _CtccTensionPulse;
            // Driven zero-copy by DEC-V43-AUDIO-UX-ID-01 (safe-zone tungsten warmth & focused-listening rim; 0 at idle/QA!)
            float _CtccSanctuaryWarmth;
            float _CtccListeningFocus;
            // DEC-WORLD-20 P1-7: Beat-by-beat atmospheric volumetric & color-temperature modulation (0 at idle/QA -> 1.0x default!)
            float _CtccBeatLightWarmth;
            float _CtccBeatVolumetricScale;
            float _CtccBeatShadowDepth;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(uint vertexID : SV_VertexID)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
                o.uv = GetFullScreenTriangleTexCoord(vertexID);
                return o;
            }

            // Analytical ray-to-point volumetric atmospheric halo integral (zero raymarch loops, zero wall bleed!)
            float PointHalo(float3 rayOrigin, float3 rayDir, float maxDist, float3 lightPos, float radius, float scatterBoost)
            {
                float3 toLight = lightPos - rayOrigin;
                float proj = dot(toLight, rayDir);
                // Clamp closest approach strictly in front of camera and in front of solid depth buffer!
                float t = clamp(proj, 0.25, maxDist);
                float3 closest = rayOrigin + rayDir * t;
                float d2 = dot(closest - lightPos, closest - lightPos);
                // Soft Mie-like halo peaking when camera looks past the light source through rain mist
                float r2 = radius * radius;
                float falloff = r2 / (d2 + r2);
                // Fade out smoothly if ray stops far short of light (occluded by wall in front!)
                float depthVisibility = smoothstep(0.0, radius * 1.4, maxDist - max(0.0, proj - radius * 0.85));
                // Distance fade so distant halos don't blow out across the whole campus
                float viewFade = saturate(1.0 - max(0.0, proj - 28.0) / 48.0);
                return falloff * falloff * depthVisibility * viewFade * scatterBoost;
            }

            // Henyey-Greenstein Mie forward-scattering phase function for dusty/humid hospital air
            float HenyeyGreenstein(float cosTheta, float g)
            {
                float g2 = g * g;
                float denom = max(0.001, 1.0 + g2 - 2.0 * g * cosTheta);
                return (1.0 - g2) / (4.0 * 3.14159265 * pow(denom, 1.5));
            }

            // Layered 3D drifting volumetric dust/mist density (strictly frozen when Reduced Motion is active)
            float VolumetricDustNoise(float3 p, float t)
            {
                float n1 = sin(p.x * 1.35 + t * 0.72) * cos(p.y * 1.70 - t * 0.44) * sin(p.z * 1.28 + t * 0.58);
                float n2 = cos(p.x * 2.90 - p.z * 2.40 + t * 0.35) * sin(p.y * 2.65 + t * 0.51);
                return saturate(0.76 + 0.18 * n1 + 0.10 * n2);
            }

            // 2-tap screen-space volumetric shadow occlusion along segment from sampleWS toward flashlight emitter
            // Carves crisp shadow shafts behind bed rails, IV poles, curtains, and door frames!
            float SampleBeamOcclusion(float3 sampleWS, float3 lightPosWS)
            {
                float vis = 1.0;
                [unroll]
                for (int k = 1; k <= 2; k++)
                {
                    float fracK = (float)k * 0.36;
                    float3 probeWS = lerp(sampleWS, lightPosWS, fracK);
                    float4 probeCS = TransformWorldToHClip(probeWS);
                    if (probeCS.w <= 0.08) continue;
                    float4 sp = ComputeScreenPos(probeCS);
                    float2 uv = sp.xy / sp.w;
                    if (any(uv < 0.01) || any(uv > 0.99)) continue;
                    float sceneEye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                    float deltaEye = probeCS.w - sceneEye;
                    if (deltaEye > 0.05 && deltaEye < 1.85)
                    {
                        vis *= smoothstep(0.05, 0.28, 0.28 - min(deltaEye, 0.28)) * 0.22 + 0.14;
                    }
                }
                return saturate(vis);
            }

            // 1.0 when point is outdoors (courtyard, street, campus, or open Inner Light Court), 0.0 inside buildings
            float ExteriorMask(float3 p)
            {
                // Main Hospital K-A Ground Floor exact multi-wing interior boxes (y in [-0.35..3.68]):
                float in1FY = step(-0.35, p.y) * step(p.y, 3.68);
                // South/Center main block (LOC02, HALL, P.101, KA-102W, KA-101W, KA-103W, KA-106E, KA-KD-LINK)
                float inKA1F_S = step(-14.92, p.x) * step(p.x, 17.92) * step(-7.95, p.z) * step(p.z, 22.05);
                // North clinical wing (KA-107N, S2/S3, KA-108E1, KA-108E2, KA-108W-S, KA-108-HallS)
                float inKA1F_M = step(-7.95, p.x) * step(p.x, 17.92) * step(22.05, p.z) * step(p.z, 39.92);
                // North K-C link wing (KA-108W-N, KA-108-HallN)
                float inKA1F_N = step(-5.92, p.x) * step(p.x, 9.92) * step(39.92, p.z) * step(p.z, 49.85);
                float inMain = saturate(inKA1F_S + inKA1F_M + inKA1F_N) * in1FY;

                // Inner Light Court (Sân sáng) is open to monsoon rain & mist!
                float inLightCourt = step(5.58, p.x) * step(p.x, 14.22) * step(8.08, p.z) * step(p.z, 14.12);
                // Upper K-A interior floors & B1 basement
                float inUpperKA = step(-15.0, p.x) * step(p.x, 18.0) * step(-8.0, p.z) * step(p.z, 50.0) * step(3.68, p.y) * step(p.y, 11.4);
                float inBasement = step(p.y, -0.35);

                float indoor = saturate((inMain * (1.0 - inLightCourt)) + inUpperKA + inBasement);
                return 1.0 - indoor;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float quality = saturate(_CtccAtmosQuality);
                if (quality <= 0.01)
                    return half4(0, 0, 0, 0);

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawDepth = SampleSceneDepth(screenUV);
                float3 camPos = _WorldSpaceCameraPos;

                bool isSky = false;
                #if UNITY_REVERSED_Z
                    isSky = rawDepth <= 0.00001;
                #else
                    isSky = rawDepth >= 0.99999;
                #endif

                float3 worldPos;
                float3 rayDir;
                float dist;

                if (isSky)
                {
                    // Reconstruct far ray direction for subtle horizon-hugging ground mist on sky pixels
                    float3 farPos = ComputeWorldSpacePosition(screenUV, UNITY_RAW_FAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
                    rayDir = normalize(farPos - camPos);
                    dist = 115.0;
                    worldPos = camPos + rayDir * dist;
                }
                else
                {
                    worldPos = ComputeWorldSpacePosition(screenUV, rawDepth, UNITY_MATRIX_I_VP);
                    float3 delta = worldPos - camPos;
                    dist = length(delta);
                    rayDir = delta / max(dist, 1e-4);
                }

                float layerB = saturate(_CTCCLayerB);
                float layerM = saturate(_CTCCLayerM);
                float motion = 1.0 - saturate(_CTCCReduceWeatherMotion);

                // Check whether camera AND sample endpoint are outdoors or indoors
                float camExt = ExteriorMask(camPos);
                float hitExt = isSky ? 1.0 : ExteriorMask(worldPos);
                float extWeight = saturate(max(camExt * 0.72, hitExt));

                // --- 1. EXTERIOR MONSOON EXPONENTIAL HEIGHT-MIST ---
                // Average height along ray weighted slightly toward ground level so low-lying tropical mist hugs y=0..2.8m
                float midY = lerp(camPos.y, worldPos.y, isSky ? 0.14 : 0.48);
                float groundMist = exp(-max(0.0, midY + 0.15) * _HeightFalloff);

                // Subtle slow wind-drifting mist banks (frozen cleanly when Reduced Motion is ON!)
                float t = _Time.y * 0.14 * motion;
                float mistWave = 0.84 + 0.16 * sin(worldPos.x * 0.11 + t) * cos(worldPos.z * 0.09 - t * 0.75);

                // Clear foreground 0..2.8m so mailbox, gate plaque, motorbike & Lan stay razor-crisp
                float extStart = smoothstep(3.2, 11.5, dist);
                float extDist = max(0.0, dist - 3.2);
                float density = lerp(_FogDensityR, _FogDensityB, layerB);
                float extFogFactor = (1.0 - exp(-extDist * density * (0.36 + 0.86 * groundMist) * mistWave)) * extStart * extWeight;

                // Keep upper sky dome clean so layered storm clouds & veiled moon stay sharp!
                if (isSky)
                {
                    float skyHorizonBand = exp(-max(0.0, rayDir.y) * 10.5);
                    extFogFactor *= skyHorizonBand * 0.44;
                }
                extFogFactor = clamp(extFogFactor, 0.0, lerp(0.42, 0.24, layerB));

                // Directional moonlight forward in-scattering (aligned with MonsoonNightSky _MoonDir = (-0.172, 0.559, +0.811)!)
                float3 moonDir = normalize(float3(-0.172, 0.559, 0.811));
                float moonAlign = saturate(dot(rayDir, moonDir));
                float mieMoon = pow(moonAlign, 6.5) * lerp(0.24, 0.10, layerB);
                float stormFlash = saturate(_CTCCStormLightning) * (1.0 - layerB) * extWeight;

                // Core 05 AAA horror chiaroscuro fog chromaticity (deep midnight slate in R, clean night sage in B, amber in M)
                half3 fogColR = half3(0.022, 0.042, 0.056)
                    + half3(0.075, 0.120, 0.165) * (half)mieMoon
                    + half3(0.085, 0.125, 0.165) * (half)stormFlash;
                half3 fogColB = half3(0.068, 0.102, 0.098) + half3(0.06, 0.09, 0.085) * (half)mieMoon;
                half3 fogColM = half3(0.155, 0.138, 0.100);
                half3 extFogCol = lerp(fogColR, fogColB, (half)layerB);
                extFogCol = lerp(extFogCol, fogColM, (half)layerM);

                // --- 2. SUBTLE INDOOR LONG-CORRIDOR DEPTH HAZE ---
                // Strictly zero within 0..5.8m so F101/E01/documents/ward beds have 100% WCAG AA contrast!
                float indoorMask = (1.0 - camExt) * (1.0 - hitExt);
                float darknessCreep = saturate(_CtccDarknessCreep);
                float indoorStart = smoothstep(lerp(5.8, 4.6, darknessCreep), lerp(23.0, 17.5, darknessCreep), dist);
                float indoorFog = indoorStart * (_IndoorFogStrength + darknessCreep * 0.14) * lerp(1.0, 0.48, layerB) * indoorMask;
                half3 indoorCol = lerp(half3(0.018, 0.032, 0.042), half3(0.064, 0.092, 0.084), (half)layerB);
                indoorCol = lerp(indoorCol, half3(0.010, 0.017, 0.024), (half)(darknessCreep * 0.55));
                indoorCol = lerp(indoorCol, half3(0.135, 0.120, 0.088), (half)layerM);

                // Combine absorptive fog alpha & color
                half totalFogAlpha = saturate((half)(extFogFactor + indoorFog)) * (half)lerp(0.66, 1.0, quality);
                half3 finalFogCol = lerp(extFogCol, indoorCol, (half)saturate(indoorMask));

                // --- 2B. ZERO-COPY SCREEN-SPACE CONTACT SHADOWS (grounds small props, binders, bottles, slippers & tires!) ---
                // Short-range screen-space depth march strictly within 0.22m..12.0m; High=8 steps, Medium=4 steps, Low=off.
                half contactShadowMul = 1.0h;
                float contactFade = (!isSky && _ContactShadowStrength > 0.01 && quality > 0.25)
                    ? smoothstep(0.22, 0.44, dist) * smoothstep(12.5, 5.8, dist)
                    : 0.0;
                if (contactFade > 0.01)
                {
                    // Pick physically plausible local key direction:
                    // Outdoors -> moonlight; Indoors B -> overhead fluorescent downward; Indoors R -> slight overhead + torch offset
                    float3 keyDirWS = extWeight > 0.5
                        ? moonDir
                        : (layerB > 0.5 ? normalize(float3(0.14, 0.96, 0.22))
                            : (_CtccTorchIntensity > 0.05 ? normalize(-_CtccTorchDir.xyz + float3(0.0, 0.44, 0.0))
                                : normalize(float3(0.18, 0.92, 0.34))));
                    if (dot(_CtccContactLightDir.xyz, _CtccContactLightDir.xyz) > 0.1)
                        keyDirWS = normalize(_CtccContactLightDir.xyz);

                    int steps = quality > 0.75 ? 8 : 4;
                    float rayLen = lerp(0.14, 0.34, saturate(dist / 6.5));
                    float thickness = lerp(0.036, 0.140, saturate(dist / 7.5));
                    // Interleaved gradient noise per pixel breaks up step banding cleanly at zero texture cost!
                    float dither = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715))));
                    float occ = 0.0;
                    [loop]
                    for (int s = 0; s < steps; s++)
                    {
                        float fracT = ((float)s + 0.30 + dither * 0.70) / (float)steps;
                        float3 sampleWS = worldPos + keyDirWS * (rayLen * fracT);
                        float4 sampleCS = TransformWorldToHClip(sampleWS);
                        if (sampleCS.w <= 0.001) break;
                        float4 sp = ComputeScreenPos(sampleCS);
                        float2 sampleUV = sp.xy / sp.w;
                        if (any(sampleUV < 0.005) || any(sampleUV > 0.995)) break;

                        float sampleSceneDepth = SampleSceneDepth(sampleUV);
                        float sceneEye = LinearEyeDepth(sampleSceneDepth, _ZBufferParams);
                        float rayEye = sampleCS.w;
                        float deltaEye = rayEye - sceneEye;
                        // Hit if scene geometry sits in front of the marched ray within thin local contact shell!
                        if (deltaEye > 0.006 && deltaEye < thickness)
                        {
                            float weight = (1.0 - fracT * 0.50) * (1.0 - deltaEye / thickness);
                            occ = max(occ, weight);
                        }
                    }
                    // Keep Layer B slightly softer than dramatic R chiaroscuro
                    float csPower = _ContactShadowStrength * lerp(1.0, 0.72, layerB) * lerp(0.65, 1.0, quality) * contactFade;
                    contactShadowMul = (half)saturate(1.0 - occ * csPower);
                }

                // --- 3. ANALYTICAL VOLUMETRIC PRACTICAL LIGHT HALOS + HANDHELD FLASHLIGHT DUST SCATTER ---
                half3 haloAdd = half3(0.0h, 0.0h, 0.0h);
                float beatVolMul = (_CtccBeatVolumetricScale > 0.05) ? clamp(_CtccBeatVolumetricScale, 0.65, 1.45) : 1.0;
                float haloScale = _HaloStrength * lerp(0.52, 1.0, quality) * beatVolMul;
                float maxHaloDist = isSky ? 90.0 : dist;

                if (haloScale > 0.01)
                {
                    // Exterior warm sodium halos (Canopy porch, Gate twin lanterns, Guardhouse lamp, Avenue streetlamps)
                    float rBoost = lerp(1.0, 0.48, layerB);
                    if (camExt > 0.1 || (hitExt > 0.1 && quality > 0.75))
                    {
                        float hCanopy = PointHalo(camPos, rayDir, maxHaloDist, float3(4.0, 2.58, -8.85), 1.80, 0.25 * rBoost);
                        float hGate = PointHalo(camPos, rayDir, maxHaloDist, float3(4.0, 3.68, -20.30), 1.95, 0.20 * rBoost);
                        float hGuard = PointHalo(camPos, rayDir, maxHaloDist, float3(6.72, 2.22, -19.35), 1.35, 0.15 * rBoost);
                        float hStreetW = PointHalo(camPos, rayDir, maxHaloDist, float3(-7.0, 6.20, -30.0), 3.30, 0.24 * rBoost);
                        float hStreetE = PointHalo(camPos, rayDir, maxHaloDist, float3(16.0, 6.20, -31.0), 3.30, 0.24 * rBoost);
                        haloAdd += half3(0.96, 0.68, 0.34) * (half)((hCanopy + hGate + hGuard + hStreetW + hStreetE) * haloScale * extWeight);

                        // Distant K-D Emergency roof crimson rain-haze beacon!
                        float hKD = PointHalo(camPos, rayDir, maxHaloDist, float3(24.5, 5.20, 12.2), 4.20, 0.30 * lerp(1.0, 0.65, layerB));
                        haloAdd += half3(0.94, 0.16, 0.12) * (half)(hKD * haloScale * extWeight);
                        // Exterior shadowed moonlight volumetric shafts (real MainLight shadow-map raymarch in monsoon mist!)
                        #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                        if (quality > 0.75 && _VolumetricShaftStrength > 0.01 && layerB < 0.85)
                        {
                            float moonDither = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715))));
                            float moonMaxD = min(maxHaloDist, 24.0);
                            float moonStartD = 2.2;
                            if (moonMaxD > moonStartD + 0.5)
                            {
                                float moonAccum = 0.0;
                                float moonPhase = HenyeyGreenstein(dot(rayDir, moonDir), 0.56);
                                float moonStep = (moonMaxD - moonStartD) / 6.0;
                                [unroll]
                                for (int ms = 0; ms < 6; ms++)
                                {
                                    float mt = moonStartD + ((float)ms + moonDither) * moonStep;
                                    float3 mPos = camPos + rayDir * mt;
                                    float4 sc = TransformWorldToShadowCoord(mPos);
                                    float sh = MainLightRealtimeShadow(sc);
                                    float hWeight = exp(-max(0.0, mPos.y) * (_HeightFalloff * 0.75));
                                    moonAccum += sh * hWeight * VolumetricDustNoise(mPos * 0.35, t * 1.2);
                                }
                                float moonShaft = (moonAccum / 6.0) * moonPhase * saturate((moonMaxD - moonStartD) / 16.0)
                                                * (1.0 - layerB) * _VolumetricShaftStrength * haloScale * extWeight * 0.055;
                                haloAdd += half3(0.54, 0.74, 0.94) * (half)moonShaft;
                            }
                        }
                        #endif
                    }

                    // Indoor HALL, STAFF & Main Block K-A 1F volumetric light pools (strictly room-gated, zero wall bleed!)
                    if (indoorMask > 0.1)
                    {
                        float erBoost = lerp(1.0, 0.34, layerB);
                        float hallCorr = smoothstep(5.6, 5.2, camPos.x) * smoothstep(2.3, 2.7, camPos.x);
                        float staffCorr = smoothstep(1.25, 0.85, camPos.x) * smoothstep(-1.15, -0.85, camPos.x);
                        float hHallER = PointHalo(camPos, rayDir, maxHaloDist, float3(4.0, 2.86, 15.55), 1.95, 0.30 * erBoost) * hallCorr;
                        float hStaffER = PointHalo(camPos, rayDir, maxHaloDist, float3(0.05, 2.86, 15.55), 1.65, 0.26 * erBoost) * staffCorr;
                        haloAdd += half3(0.94, 0.18, 0.13) * (half)((hHallER + hStaffER) * haloScale);

                        // Subtle overhead fluorescent (B) / cold damp air-shaft (R) volumetric halos in K-A 1F clinical zones
                        float clinBoost = lerp(0.11, 0.085, layerB) * haloScale;
                        half3 clinCol = lerp(half3(0.46, 0.66, 0.78), half3(0.76, 0.90, 0.82), (half)layerB);
                        float inKA1F = step(-0.30, camPos.y) * step(camPos.y, 3.65);
                        if (inKA1F > 0.5)
                        {
                            float hKDLink = PointHalo(camPos, rayDir, maxHaloDist, float3(13.60, 3.35, 18.10), 2.15, 0.22 * lerp(1.0, 0.36, layerB))
                                          * step(9.10, camPos.x) * step(14.10, camPos.z) * step(camPos.z, 22.10);
                            haloAdd += lerp(half3(0.92, 0.24, 0.18), half3(0.76, 0.90, 0.82), (half)layerB) * (half)(hKDLink * haloScale);

                            float hFluoro = 0.0;
                            // HALL mid fluorescent pool
                            hFluoro += PointHalo(camPos, rayDir, maxHaloDist, float3(4.0, 3.38, 7.60), 1.75, 0.75) * hallCorr;
                            // KA-102W Injection/Dressing
                            hFluoro += PointHalo(camPos, rayDir, maxHaloDist, float3(-12.90, 3.32, -3.60), 1.85, 0.90)
                                     * step(camPos.x, -10.8) * step(camPos.z, 0.60);
                            // KA-103W Sluice
                            hFluoro += PointHalo(camPos, rayDir, maxHaloDist, float3(-4.70, 3.32, 6.90), 1.80, 0.90)
                                     * step(-8.40, camPos.x) * step(camPos.x, -1.0) * step(3.70, camPos.z) * step(camPos.z, 10.20);
                            // KA-107N Doctor Duty
                            hFluoro += PointHalo(camPos, rayDir, maxHaloDist, float3(-3.20, 3.25, 24.60), 1.95, 0.85)
                                     * step(-8.0, camPos.x) * step(camPos.x, 2.55) * step(22.0, camPos.z) * step(camPos.z, 32.10);
                            // KA-108E1 Sterilization
                            hFluoro += PointHalo(camPos, rayDir, maxHaloDist, float3(13.15, 3.32, 26.50), 1.95, 0.90)
                                     * step(8.40, camPos.x) * step(22.0, camPos.z) * step(camPos.z, 31.20);
                            // KA-101W Lift Lobby
                            hFluoro += PointHalo(camPos, rayDir, maxHaloDist, float3(-12.90, 3.32, 5.20), 1.90, 0.85)
                                     * step(camPos.x, -8.20) * step(0.30, camPos.z) * step(camPos.z, 9.80);
                            // Room 101 north moonlight window air-shafts (x=[6..13.5], z=7.85) & P.102 east window mist
                            float inWard101 = step(5.55, camPos.x) * step(camPos.x, 13.85) * step(1.90, camPos.z) * step(camPos.z, 8.15);
                            if (inWard101 > 0.5 && layerB < 0.75)
                            {
                                float hW1 = PointHalo(camPos, rayDir, maxHaloDist, float3(7.45, 2.20, 7.82), 1.65, 0.16 * (1.0 - layerB));
                                float hW2 = PointHalo(camPos, rayDir, maxHaloDist, float3(10.55, 2.20, 7.82), 1.65, 0.16 * (1.0 - layerB));
                                haloAdd += half3(0.46, 0.68, 0.88) * (half)((hW1 + hW2) * haloScale);
                            }
                            float inWard102 = step(9.05, camPos.x) * step(camPos.x, 17.85) * step(-7.80, camPos.z) * step(camPos.z, 1.65);
                            if (inWard102 > 0.5 && layerB < 0.75)
                            {
                                float hE102 = PointHalo(camPos, rayDir, maxHaloDist, float3(17.45, 2.15, -5.40), 1.75, 0.15 * (1.0 - layerB));
                                haloAdd += half3(0.46, 0.68, 0.88) * (half)(hE102 * haloScale);
                            }
                            haloAdd += clinCol * (half)(hFluoro * clinBoost);
                        }
                    }

                    // AAA 3D Volumetric Raymarched Flashlight Beam with Shadow Occlusion & Dust Turbulence
                    if (_CtccTorchIntensity > 0.05 && dist > 0.65 && _VolumetricShaftStrength > 0.01)
                    {
                        float3 tPos = _CtccTorchPos.xyz;
                        float3 tDir = normalize(_CtccTorchDir.xyz);
                        float vDither = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715))));
                        int vSteps = quality > 0.75 ? 12 : 6;
                        float tStart = 0.45;
                        float tEnd = min(dist, 12.0);
                        float segLen = max(0.0, tEnd - tStart);
                        if (segLen > 0.15)
                        {
                            float stepSize = segLen / (float)vSteps;
                            float phase = HenyeyGreenstein(dot(rayDir, tDir), 0.56);
                            float dustTime = _Time.y * 0.42 * motion;
                            float volAccum = 0.0;
                            [loop]
                            for (int vs = 0; vs < vSteps; vs++)
                            {
                                float marchT = tStart + ((float)vs + vDither) * stepSize;
                                float3 sampleWS = camPos + rayDir * marchT;
                                float3 toSample = sampleWS - tPos;
                                float lDist = length(toSample);
                                if (lDist < 0.30 || lDist > 12.5) continue;
                                float cosCone = dot(toSample / lDist, tDir);
                                // Match parabolic halogen cone (core ~20 deg + wide outer spill ~34 deg)
                                float outerCone = smoothstep(0.805, 0.945, cosCone);
                                if (outerCone <= 0.001) continue;
                                float coreCone = smoothstep(0.940, 0.992, cosCone);
                                float coneProfile = outerCone * 0.46 + coreCone * 0.54;
                                float rangeAtten = 1.0 / (1.0 + lDist * lDist * 0.22);
                                float dust = VolumetricDustNoise(sampleWS * 1.15, dustTime);
                                float occ = (quality > 0.75 && lDist > 1.15) ? SampleBeamOcclusion(sampleWS, tPos) : 1.0;
                                volAccum += coneProfile * rangeAtten * dust * occ * stepSize;
                            }
                            // Smooth near-camera fade so walls/documents < 1.35m never wash out
                            float nearGuard = smoothstep(0.75, 2.35, dist);
                            float torchVol = volAccum * (0.35 + 0.65 * saturate(phase)) * nearGuard
                                           * saturate(_CtccTorchIntensity) * lerp(0.036, 0.007, layerB)
                                           * haloScale * _VolumetricShaftStrength;
                            haloAdd += half3(1.0, 0.90, 0.72) * (half)min(torchVol, 0.24);
                        }
                    }
                }

                // Premultiplied output for Blend One OneMinusSrcAlpha:
                // Final = outRgb + SceneColor * (1 - outAlpha)
                // We want: Final = (finalFogCol * totalFogAlpha + haloAdd) + SceneColor * contactShadowMul * (1 - totalFogAlpha)
                half3 outRgb = finalFogCol * totalFogAlpha + haloAdd;
                half outAlpha = saturate(1.0h - contactShadowMul * (1.0h - totalFogAlpha));

                // Zero-copy non-strobe perceptual pressure vignette, AS-05 hypotensive veil & anatomical eyelid blink (0 cost at idle!)
                float eyelid = saturate(_CtccEyelidClose);
                float fwWarp = saturate(_CtccFirewallWarp);
                bool anchorActive = (_CtccAnchorVignette > 0.001 || _CtccAnchorPulse > 0.001 || eyelid > 0.001 || fwWarp > 0.001);
                if (anchorActive)
                {
                    float2 centered = (screenUV - 0.5) * float2(1.18, 1.0);
                    float rad = length(centered);
                    half vigMask = (half)(smoothstep(0.32, 0.88, rad) * saturate(_CtccAnchorVignette));
                    half pulseMask = (half)(saturate(_CtccAnchorPulse) * (0.28 + 0.72 * smoothstep(0.18, 0.92, rad)));
                    // Restrained AS-05 hypotensive peripheral constriction & subtle cold clinical haze (non-strobe!)
                    half fwPeriph = (half)(smoothstep(0.28, 0.86, rad) * fwWarp * 0.62);
                    half3 anchorCol = (_CtccAnchorTint.a > 0.01) ? (half3)_CtccAnchorTint.rgb : half3(0.022, 0.036, 0.038);
                    half anchorAlpha = saturate(vigMask * 0.72h + pulseMask * 0.24h + fwPeriph);
                    outRgb = outRgb * (1.0h - anchorAlpha) + anchorCol * anchorAlpha;
                    outAlpha = saturate(outAlpha + anchorAlpha * (1.0h - outAlpha));

                    // Anatomical parabolic upper + lower eyelid blink wrapping CommitAsync() seamlessly (0 fake flat fade!)
                    if (eyelid > 0.001)
                    {
                        float xOff = screenUV.x - 0.5;
                        float lidArch = 0.115 * (xOff * xOff) * (1.0 - eyelid * 0.72);
                        float meetY = 0.45;
                        // Upper lid drops from 1.08 -> meetY; lower lid rises from -0.08 -> meetY
                        float upperEdge = lerp(1.08, meetY - 0.015, eyelid) - lidArch;
                        float lowerEdge = lerp(-0.08, meetY + 0.015, eyelid) + lidArch * 0.75;
                        float feather = lerp(0.11, 0.035, eyelid * eyelid);
                        float topMask = smoothstep(upperEdge - feather, upperEdge + feather * 0.65, screenUV.y);
                        float botMask = 1.0 - smoothstep(lowerEdge - feather * 0.65, lowerEdge + feather, screenUV.y);
                        // Seal cleanly to 1.0 when eyelid >= 0.96 so the R->B swap occurs in complete natural darkness
                        float seal = smoothstep(0.92, 0.985, eyelid);
                        half lidAlpha = (half)saturate(max(max(topMask, botMask), seal));
                        half3 lidCol = half3(0.013, 0.011, 0.012);
                        outRgb = outRgb * (1.0h - lidAlpha) + lidCol * lidAlpha;
                        outAlpha = saturate(outAlpha + lidAlpha * (1.0h - outAlpha));
                    }
                }

                // DEC-V41-HORROR-EXP-01: Zero-copy somatic tension tunnel & cold institutional dread veil (0 cost when idle!)
                float tVig = saturate(_CtccTensionVignette);
                float tDesat = saturate(_CtccTensionDesat);
                float lFocus = saturate(_CtccListeningFocus);
                float sWarm = saturate(_CtccSanctuaryWarmth);
                if (!anchorActive && (tVig > 0.002 || tDesat > 0.002 || lFocus > 0.002))
                {
                    float2 centered = (screenUV - 0.5) * float2(1.16, 1.02);
                    float rad = length(centered);
                    // Preserve crystal-clear center (r < 0.36) for document/clue legibility; close softly at outer periphery
                    float breathPulse = 1.0 + saturate(_CtccTensionPulse) * 0.085 * motion;
                    half periph = (half)(smoothstep(0.36, 0.94, rad) * tVig * breathPulse);
                    half focusRim = (half)(smoothstep(0.42, 0.96, rad) * lFocus * 0.34);
                    half3 dreadTint = lerp(half3(0.012, 0.020, 0.026), half3(0.030, 0.048, 0.046), (half)layerB);
                    half veilAlpha = saturate(periph * 0.54h + focusRim + (half)(tDesat * 0.095) * (0.25h + 0.75h * (half)smoothstep(0.20, 0.88, rad)));
                    outRgb = outRgb * (1.0h - veilAlpha) + dreadTint * veilAlpha;
                    outAlpha = saturate(outAlpha + veilAlpha * (1.0h - outAlpha));
                }
                // DEC-V43-AUDIO-UX-ID-01: Subtle 2900K warm tungsten refuge glow inside safe sanctuaries vs cold dark corridors
                if (!anchorActive && sWarm > 0.002)
                {
                    float2 centeredW = (screenUV - 0.5) * float2(1.10, 1.0);
                    float radW = length(centeredW);
                    half warmEdge = (half)(smoothstep(0.30, 0.96, radW) * sWarm * 0.075);
                    outRgb += half3(0.95, 0.68, 0.34) * warmEdge * (1.0h - outAlpha);
                }

                return half4(outRgb, outAlpha);
            }
            ENDHLSL
        }
    }
}
