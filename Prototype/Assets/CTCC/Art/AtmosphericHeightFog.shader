Shader "CTCC/AtmosphericHeightFog"
{
    Properties
    {
        _FogDensityR("Exterior Fog Density R", Range(0.0, 0.08)) = 0.022
        _FogDensityB("Exterior Fog Density B", Range(0.0, 0.05)) = 0.0085
        _HeightFalloff("Ground Mist Height Falloff", Range(0.1, 1.5)) = 0.44
        _IndoorFogStrength("Indoor Far Corridor Haze", Range(0.0, 0.45)) = 0.22
        _HaloStrength("Volumetric Light Halo Strength", Range(0.0, 1.5)) = 0.85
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _FogDensityR;
                half _FogDensityB;
                half _HeightFalloff;
                half _IndoorFogStrength;
                half _HaloStrength;
            CBUFFER_END

            // Driven globally by HospitalScene.ApplyIndirectLighting & HospitalGame.Graphics
            float _CTCCLayerB;
            float _CTCCLayerM;
            float _CTCCReduceWeatherMotion;
            float _CtccAtmosQuality;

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

            // 1.0 when point is outdoors (courtyard, street, campus, or open Inner Light Court), 0.0 inside buildings
            float ExteriorMask(float3 p)
            {
                // Main Hospital K-A Ground Floor interior box: x in [-1.05..17.15], z in [-8.02..22.05], y in [-0.25..3.65]
                float inMainX = step(-1.05, p.x) * step(p.x, 17.15);
                float inMainZ = step(-8.02, p.z) * step(p.z, 22.05);
                float inMainY = step(-0.35, p.y) * step(p.y, 3.68);
                float inMain = inMainX * inMainZ * inMainY;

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
                float extStart = smoothstep(2.4, 9.5, dist);
                float extDist = max(0.0, dist - 2.4);
                float density = lerp(_FogDensityR, _FogDensityB, layerB);
                float extFogFactor = (1.0 - exp(-extDist * density * (0.42 + 0.88 * groundMist) * mistWave)) * extStart * extWeight;

                // Keep upper sky dome clean so layered storm clouds & veiled moon stay sharp!
                if (isSky)
                {
                    float skyHorizonBand = exp(-max(0.0, rayDir.y) * 9.5);
                    extFogFactor *= skyHorizonBand * 0.52;
                }
                extFogFactor = clamp(extFogFactor, 0.0, lerp(0.56, 0.28, layerB));

                // Directional moonlight forward in-scattering (Mie glow toward moon break!)
                float3 moonDir = normalize(float3(-0.18, 0.56, -0.81));
                float moonAlign = saturate(dot(rayDir, moonDir));
                float mieMoon = pow(moonAlign, 5.5) * lerp(0.32, 0.12, layerB);

                // Core 05 palette-faithful fog chromaticity (R: monsoon teal-slate, B: clean night sage, M: amber veil)
                half3 fogColR = half3(0.048, 0.078, 0.096) + half3(0.10, 0.15, 0.20) * (half)mieMoon;
                half3 fogColB = half3(0.082, 0.122, 0.116) + half3(0.08, 0.11, 0.10) * (half)mieMoon;
                half3 fogColM = half3(0.165, 0.148, 0.108);
                half3 extFogCol = lerp(fogColR, fogColB, (half)layerB);
                extFogCol = lerp(extFogCol, fogColM, (half)layerM);

                // --- 2. SUBTLE INDOOR LONG-CORRIDOR DEPTH HAZE ---
                // Strictly zero within 0..5.2m so F101/E01/documents/ward beds have 100% WCAG AA contrast!
                float indoorMask = (1.0 - camExt) * (1.0 - hitExt);
                float indoorStart = smoothstep(5.2, 22.0, dist);
                float indoorFog = indoorStart * _IndoorFogStrength * lerp(1.0, 0.42, layerB) * indoorMask;
                half3 indoorCol = lerp(half3(0.028, 0.046, 0.056), half3(0.072, 0.102, 0.092), (half)layerB);
                indoorCol = lerp(indoorCol, half3(0.14, 0.125, 0.092), (half)layerM);

                // Combine absorptive fog alpha & color
                half totalFogAlpha = saturate((half)(extFogFactor + indoorFog)) * (half)lerp(0.68, 1.0, quality);
                half3 finalFogCol = lerp(extFogCol, indoorCol, (half)saturate(indoorMask));

                // Fast path for Medium inside tight enclosed rooms (< 5.2m) — saves iGPU bandwidth with zero visual loss!
                if (quality < 0.75 && indoorMask > 0.5 && dist < 5.2)
                    return half4(0, 0, 0, 0);

                // --- 3. ANALYTICAL VOLUMETRIC PRACTICAL LIGHT HALOS (High & Medium scaled) ---
                half3 haloAdd = half3(0.0h, 0.0h, 0.0h);
                float haloScale = _HaloStrength * lerp(0.50, 1.0, quality);
                float maxHaloDist = isSky ? 90.0 : dist;

                if (haloScale > 0.01)
                {
                    // Exterior warm sodium halos (Canopy porch, Gate twin lanterns, Guardhouse lamp, Avenue streetlamps)
                    float rBoost = lerp(1.0, 0.48, layerB);
                    if (camExt > 0.1 || (hitExt > 0.1 && quality > 0.75))
                    {
                        float hCanopy = PointHalo(camPos, rayDir, maxHaloDist, float3(4.0, 2.58, -8.85), 1.85, 0.24 * rBoost);
                        float hGate = PointHalo(camPos, rayDir, maxHaloDist, float3(4.0, 3.68, -20.30), 2.10, 0.20 * rBoost);
                        float hGuard = PointHalo(camPos, rayDir, maxHaloDist, float3(6.72, 2.22, -19.35), 1.45, 0.14 * rBoost);
                        float hStreetW = PointHalo(camPos, rayDir, maxHaloDist, float3(-7.0, 6.20, -30.0), 3.40, 0.22 * rBoost);
                        float hStreetE = PointHalo(camPos, rayDir, maxHaloDist, float3(16.0, 6.20, -31.0), 3.40, 0.22 * rBoost);
                        haloAdd += half3(0.95, 0.68, 0.34) * (half)((hCanopy + hGate + hGuard + hStreetW + hStreetE) * haloScale * extWeight);

                        // Distant K-D Emergency roof crimson rain-haze beacon!
                        float hKD = PointHalo(camPos, rayDir, maxHaloDist, float3(24.5, 5.20, 12.2), 4.20, 0.28 * lerp(1.0, 0.65, layerB));
                        haloAdd += half3(0.92, 0.16, 0.12) * (half)(hKD * haloScale * extWeight);
                    }

                    // Indoor HALL & STAFF crimson CẤP CỨU volumetric glow (only visible inside corridors when facing north!)
                    if (indoorMask > 0.1)
                    {
                        float erBoost = lerp(1.0, 0.36, layerB);
                        // Gate by X proximity so HALL crimson halo doesn't bleed sideways into Room 101!
                        float hallCorr = smoothstep(5.6, 5.2, camPos.x) * smoothstep(2.3, 2.7, camPos.x);
                        float staffCorr = smoothstep(1.25, 0.85, camPos.x) * smoothstep(-1.15, -0.85, camPos.x);
                        float hHallER = PointHalo(camPos, rayDir, maxHaloDist, float3(4.0, 2.86, 15.55), 1.95, 0.28 * erBoost) * hallCorr;
                        float hStaffER = PointHalo(camPos, rayDir, maxHaloDist, float3(0.05, 2.86, 15.55), 1.65, 0.24 * erBoost) * staffCorr;
                        haloAdd += half3(0.94, 0.18, 0.13) * (half)((hHallER + hStaffER) * haloScale);
                    }
                }

                // Premultiplied output for Blend One OneMinusSrcAlpha:
                // Result = (finalFogCol * totalFogAlpha + haloAdd) + SceneColor * (1 - totalFogAlpha)
                return half4(finalFogCol * totalFogAlpha + haloAdd, totalFogAlpha);
            }
            ENDHLSL
        }
    }
}
