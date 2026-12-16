Shader "CTCC/CloseUpHeroPBR"
{
    Properties
    {
        _BaseMap("Albedo (sRGB)", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Range(0.0, 2.0)) = 0.78
        _MetallicGlossMap("Mask (R=Metal, G=AO, A=Smoothness)", 2D) = "white" {}
        _Metallic("Metallic Multiplier", Range(0.0, 1.0)) = 1.0
        _OcclusionStrength("AO Strength", Range(0.0, 1.0)) = 0.90
        _Smoothness("Smoothness Multiplier", Range(0.0, 1.5)) = 1.0
        _EmissionMap("Emission Map", 2D) = "black" {}
        [HDR] _EmissionColor("Emission Tint", Color) = (0, 0, 0, 1)
        _MicroProfile("Micro Profile (0=Wood 1=Stone 2=Enamel 3=Metal 4=Paper)", Float) = 0.0
        _MicroStrength("Close-Up Micro Detail Strength", Range(0.0, 1.5)) = 0.36
        _MicroScale("Close-Up Micro Frequency", Float) = 68.0
        _MicroFadeStart("Micro Fade Start (m)", Float) = 1.35
        _MicroFadeEnd("Micro Fade End (m)", Float) = 2.65
        _CavityStrength("Micro Cavity Depth", Range(0.0, 0.5)) = 0.16
        _InkSpecBoost("Ink / Wear Grazing Specular", Range(0.0, 0.5)) = 0.18
        _Translucency("Thin Paper Backlit Translucency", Range(0.0, 1.0)) = 0.0
        _TranslucencyColor("Backlit Transmission Tint", Color) = (1.0, 0.80, 0.48, 1.0)
        _Cull("Cull Mode (2=Back, 0=Double)", Float) = 2.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BumpScale;
            half _Metallic;
            half _OcclusionStrength;
            half _Smoothness;
            half4 _EmissionColor;
            half _MicroProfile;
            half _MicroStrength;
            float _MicroScale;
            float _MicroFadeStart;
            float _MicroFadeEnd;
            half _CavityStrength;
            half _InkSpecBoost;
            half _Translucency;
            half4 _TranslucencyColor;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
            #endif

            TEXTURE2D(_BaseMap);          SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);          SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_EmissionMap);      SAMPLER(sampler_EmissionMap);

            // DEC-V48-AN01-AAA-01: Subtle slow organic ink/text wavering on 2012 archival paper during AS-05 onset (0 at idle!)
            float _CtccFirewallWarp;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
                half3 vertexSH : TEXCOORD4;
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
                o.vertexSH = SampleSHVertex(normInputs.normalWS);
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

            half4 Frag(Varyings input) : SV_Target
            {
                float2 sampleUv = input.uv;
                half4 baseTex;
                UNITY_BRANCH if (_CtccFirewallWarp > 0.001 && _MicroProfile > 3.5h)
                {
                    // Restrained non-strobe organic ink-drift & double-vision smear on 2012 ledger lines during AS-05 shock
                    float fw = saturate(_CtccFirewallWarp);
                    float tSlow = _Time.y * 1.15;
                    float wx = sin(input.uv.y * 26.0 + tSlow) * 0.0036 + cos(input.uv.x * 19.0 - tSlow * 0.72) * 0.0022;
                    float wy = cos(input.uv.x * 22.0 + tSlow * 0.85) * 0.0028;
                    float2 warpedUv = input.uv + float2(wx, wy) * fw;
                    half4 cMain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, warpedUv);
                    half4 cGhost = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, warpedUv + float2(0.0042, -0.0024) * fw);
                    baseTex = lerp(cMain, (cMain * 0.62h + cGhost * 0.38h), (half)(fw * 0.85));
                    sampleUv = warpedUv;
                }
                else
                {
                    baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, sampleUv);
                }
                half4 maskTex = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, sampleUv);
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, sampleUv), _BumpScale);

                float3 posWS = input.positionWS;
                float3 Ngeom = normalize(input.normalWS);
                float3 T = normalize(input.tangentWS.xyz);
                float3 B = normalize(cross(Ngeom, T) * input.tangentWS.w);
                float3x3 TBN = float3x3(T, B, Ngeom);

                half3 albedo = baseTex.rgb * _BaseColor.rgb;
                half metallic = saturate(maskTex.r * _Metallic);
                half smoothness = saturate(maskTex.a * _Smoothness);
                half ao = lerp(1.0h, maskTex.g, _OcclusionStrength);

                // Normal-derived micro-cavity grounding (highlights bevel creases, fasteners, joints)
                float normalSteep = saturate(length(normalTS.xy) * 1.45);
                half microCavity = (half)lerp(1.0, 1.0 - (float)_CavityStrength, normalSteep * saturate(_BumpScale));

                // Distance-attenuated close-interaction micro-detail (< 2.65 m) — zero distant GPU cost!
                float camDist = length(_WorldSpaceCameraPos - posWS);
                float microFade = saturate(1.0 - (camDist - _MicroFadeStart) / max(0.15, _MicroFadeEnd - _MicroFadeStart)) * (float)_MicroStrength;

                UNITY_BRANCH if (microFade > 0.005)
                {
                    float absNx = abs(Ngeom.x);
                    float absNy = abs(Ngeom.y);
                    float2 worldProj = absNy > 0.65 ? posWS.xz : (absNx > 0.65 ? posWS.zy : posWS.xy);

                    if (_MicroProfile < 0.5h)
                    {
                        // Profile 0: Varnished Wood (fine anisotropic timber pores + satin oil-varnish sheen, zero glare blow-out)
                        float2 wp = worldProj * float2(_MicroScale * 0.22, _MicroScale * 1.35);
                        float g0 = Noise2(wp) * 0.65 + Noise2(wp * 2.4 + float2(3.1, -7.2)) * 0.35;
                        float gx = (Noise2(wp + float2(0.16, 0.0)) - g0) * 0.72;
                        float gy = (Noise2(wp + float2(0.0, 0.16)) - g0) * 1.15;
                        normalTS.xy += half2(gx, gy) * (half)(microFade * 0.68);
                        albedo *= (half)(1.0 + (g0 - 0.5) * 0.07 * microFade);
                        smoothness = saturate(smoothness + (half)((g0 - 0.50) * 0.055 * microFade));
                    }
                    else if (_MicroProfile < 1.5h)
                    {
                        // Profile 1: Terrazzo / Mineral Stone (fine quartz flecks + matte cement binder micro-pitting)
                        float2 sp = worldProj * (_MicroScale * 0.72);
                        float m1 = Noise2(sp);
                        float m2 = Noise2(sp * 2.85 + float2(-4.3, 6.7));
                        float gx = (Noise2(sp + float2(0.18, 0.0)) - m1) * 0.95;
                        float gy = (Noise2(sp + float2(0.0, 0.18)) - m1) * 0.95;
                        normalTS.xy += half2(gx, gy) * (half)(microFade * 0.64);
                        float fleck = smoothstep(0.70, 0.90, m2);
                        albedo *= (half)(1.0 + (m1 - 0.5) * 0.06 * microFade);
                        smoothness = saturate(smoothness + (half)((fleck * 0.065 - 0.025) * microFade));
                    }
                    else if (_MicroProfile < 2.5h)
                    {
                        // Profile 2: Baked Enamel / Bakelite (subtle orange-peel undulation + restrained micro-scuff)
                        float2 ep = worldProj * (_MicroScale * 0.48);
                        float e0 = Noise2(ep);
                        float scuff = Noise2(worldProj * (_MicroScale * 1.9) + float2(9.1, -2.4));
                        float gx = Noise2(ep + float2(0.22, 0.0)) - e0;
                        float gy = Noise2(ep + float2(0.0, 0.22)) - e0;
                        normalTS.xy += half2(gx, gy) * (half)(microFade * 0.50);
                        smoothness = saturate(smoothness + (half)((scuff - 0.52) * 0.08 * microFade));
                    }
                    else if (_MicroProfile < 3.5h)
                    {
                        // Profile 3: Brushed Steel / Tarnished Brass (fine directional brush hairlines + micro-oxidation)
                        float2 mp = worldProj * float2(_MicroScale * 2.2, _MicroScale * 0.18);
                        float b0 = Noise2(mp);
                        float ox = Noise2(worldProj * (_MicroScale * 0.35) + float2(-5.2, 3.8));
                        float gx = Noise2(mp + float2(0.20, 0.0)) - b0;
                        float gy = (Noise2(mp + float2(0.0, 0.20)) - b0) * 0.35;
                        normalTS.xy += half2(gx, gy) * (half)(microFade * 0.72);
                        smoothness = saturate(smoothness + (half)((b0 - 0.5) * 0.10 * microFade - saturate(0.45 - ox) * 0.14 * microFade));
                    }
                    else
                    {
                        // Profile 4: Archival Paper & Ink (UV-locked matte cellulose fibers + subtle ballpoint ink contrast)
                        float2 pp = input.uv * _MicroScale;
                        float f0 = Noise2(pp) * 0.62 + Noise2(pp * 2.75 + float2(5.4, -3.9)) * 0.38;
                        float gx = Noise2(pp + float2(0.24, 0.0)) - f0;
                        float gy = Noise2(pp + float2(0.0, 0.24)) - f0;
                        normalTS.xy += half2(gx, gy) * (half)(microFade * 0.52);
                        albedo *= (half)(1.0 + (f0 - 0.5) * 0.04 * microFade);

                        // Keep unprinted archival paper matte under direct flashlight so cards/notices never glare out!
                        half luma = dot(baseTex.rgb, half3(0.299h, 0.587h, 0.114h));
                        half inkMask = saturate((0.54h - luma) * 2.6h);
                        smoothness = min(smoothness, 0.24h) + inkMask * _InkSpecBoost * 0.65h * (half)saturate(microFade * 1.8);
                    }

                    normalTS = normalize(normalTS);
                }

                // Keep unprinted paper strictly matte even beyond micro-detail fade range
                if (_MicroProfile > 3.5h && metallic < 0.25h)
                {
                    smoothness = min(smoothness, 0.30h);
                }

                float3 finalN = normalize(mul(normalTS, TBN));
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);

                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo * lerp(1.0h, microCavity, 0.52h);
                surfaceData.metallic = metallic;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = normalTS;
                surfaceData.occlusion = ao * microCavity;
                surfaceData.emission = emission;
                surfaceData.alpha = 1.0h;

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
                inputData.bakedGI = SampleSHPixel(input.vertexSH, finalN);
                inputData.shadowMask = half4(1, 1, 1, 1);

                #if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
                    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
                #endif

                half4 col = UniversalFragmentPBR(inputData, surfaceData);

                // Physical thin-paper subsurface backlighting (active ONLY on materials with _Translucency > 0!)
                UNITY_BRANCH if (_Translucency > 0.001h)
                {
                    half3 transLight = half3(0.0h, 0.0h, 0.0h);
                    Light mainL = GetMainLight();
                    half3 mainH = normalize(mainL.direction + finalN * 0.35);
                    half mainBack = pow(saturate(dot(viewDirWS, -mainH)), 2.2h) * saturate(0.45h + 0.55h * dot(-finalN, mainL.direction));
                    transLight += mainL.color * (mainL.distanceAttenuation * mainBack * 0.42h);
                    #if defined(_ADDITIONAL_LIGHTS)
                        uint transCount = GetAdditionalLightsCount();
                        #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                        {
                            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                            Light l = GetAdditionalLight(li, posWS, inputData.shadowMask);
                            half3 lh = normalize(l.direction + finalN * 0.35);
                            half lb = pow(saturate(dot(viewDirWS, -lh)), 2.0h) * saturate(0.42h + 0.58h * dot(-finalN, l.direction));
                            transLight += l.color * (l.distanceAttenuation * lb);
                        }
                        #endif
                        LIGHT_LOOP_BEGIN(transCount)
                            Light l = GetAdditionalLight(lightIndex, posWS, inputData.shadowMask);
                            half3 lh = normalize(l.direction + finalN * 0.35);
                            half lb = pow(saturate(dot(viewDirWS, -lh)), 2.0h) * saturate(0.42h + 0.58h * dot(-finalN, l.direction));
                            transLight += l.color * (l.distanceAttenuation * lb);
                        LIGHT_LOOP_END
                    #endif
                    // Dark printed ledger ink & stamps attenuate backlighting realistically while cotton fibers glow warm!
                    half paperLuma = saturate(dot(baseTex.rgb, half3(0.299h, 0.587h, 0.114h)));
                    half inkBlock = lerp(0.20h, 1.0h, smoothstep(0.18h, 0.72h, paperLuma));
                    col.rgb += albedo * transLight * _TranslucencyColor.rgb * (_Translucency * inkBlock * 0.95h);
                }

                col.rgb = MixFog(col.rgb, inputData.fogCoord);
                return col;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings VertShadow(Attributes input)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDir));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = posCS;
                return o;
            }
            half4 FragShadow(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertDepth
            #pragma fragment FragDepth

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings VertDepth(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }
            half4 FragDepth(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertDN
            #pragma fragment FragDN

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings VertDN(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }
            half4 FragDN(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0h);
            }
            ENDHLSL
        }
    }
}
