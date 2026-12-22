Shader "CTCC/HospitalCurtain"
{
    Properties
    {
        _BaseMap("Fabric Albedo (sRGB)", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _BumpMap("Cloth Fold Normal", 2D) = "bump" {}
        _BumpScale("Normal Scale", Range(0.0, 2.0)) = 0.85
        _MetallicGlossMap("Mask (G=AO, A=Smoothness)", 2D) = "white" {}
        _OcclusionStrength("AO Strength", Range(0.0, 1.0)) = 0.86
        _Smoothness("Smoothness Multiplier", Range(0.0, 1.0)) = 0.24
        _WeaveScale("Cotton Micro-Weave Tiling", Float) = 320.0
        _WeaveStrength("Cotton Micro-Weave Strength", Range(0.0, 0.5)) = 0.09
        _SheenColor("Cotton Grazing Sheen", Color) = (0.86, 0.92, 0.90, 1.0)
        _SheenIntensity("Sheen Intensity", Range(0.0, 1.0)) = 0.24
        _Translucency("Backlit Fabric Translucency", Range(0.0, 1.0)) = 0.26
        _TransTint("Backlit Scatter Tint", Color) = (0.76, 0.86, 0.82, 1.0)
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
            half _OcclusionStrength;
            half _Smoothness;
            float _WeaveScale;
            half _WeaveStrength;
            half4 _SheenColor;
            half _SheenIntensity;
            half _Translucency;
            half4 _TransTint;
        CBUFFER_END

        // DEC-WORLD-20 P2-8: Real-time soft-cloth draft sway, curtain draw billow & player brush-past displacement
        float4 _CtccPlayerClothPos;    // xyz = player chest world pos, w = horizontal speed (m/s)
        float  _CtccClothDraftImpulse; // transient billow from sliding curtain track
        float  _CtccClothReduced;      // 1 when Options.ReducedMotion is active

        float3 ApplyCurtainClothWS(float3 posOS, float3 posWS)
        {
            // Lock aluminum rail (posOS.y >= 0) and brass grommets (posOS.y > -0.06) completely rigid!
            float hangPin = smoothstep(0.08, 0.58, -posOS.y);
            float motionEnable = 1.0 - saturate(_CtccClothReduced);
            if (hangPin * motionEnable <= 0.0001) return posWS;

            float t = _Time.y;
            float phase = posWS.x * 2.35 + posWS.z * 2.10;
            // Subtle dual-frequency corridor air-draft undulation
            float breeze = sin(t * 1.15 + phase + posOS.y * 1.45) * 0.011
                         + sin(t * 2.35 - phase * 1.6 + posOS.y * 2.8) * 0.0045;
            // Curtain draw-open track inertia billow
            float impulse = saturate(_CtccClothDraftImpulse) * sin(t * 6.5 + phase * 1.9 + posOS.y * 3.1) * 0.042;
            float3 disp = float3(0.35, 0.0, 0.94) * ((breeze + impulse) * hangPin);

            // Interactive soft shoulder brush-past when Minh walks right beside the curtain
            float2 toVert = posWS.xz - _CtccPlayerClothPos.xz;
            float distXZ = length(toVert);
            float dy = abs(posWS.y - _CtccPlayerClothPos.y);
            float nearMask = (1.0 - smoothstep(0.18, 0.88, distXZ)) * (1.0 - smoothstep(0.35, 1.15, dy));
            float pushAmp = (0.042 + min(_CtccPlayerClothPos.w, 3.0) * 0.024) * nearMask * hangPin;
            float2 pushDir = distXZ > 0.001 ? (toVert / distXZ) : float2(0.0, 1.0);
            disp.xz += pushDir * pushAmp;
            disp.y  += pushAmp * 0.14; // slight upward lift as cloth deflects out

            return posWS + disp * motionEnable;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);          SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);          SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);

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
                float3 posWS = ApplyCurtainClothWS(input.positionOS.xyz, TransformObjectToWorld(input.positionOS.xyz));
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = normInputs.normalWS;
                o.tangentWS = float4(normInputs.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.vertexSH = SampleSHVertex(normInputs.normalWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.shadowCoord = TransformWorldToShadowCoord(posWS);
                return o;
            }

            half3 EvalCurtainLight(Light light, half3 albedo, half3 N, half3 V, half ao, half isMetal, half smoothness)
            {
                half atten = light.distanceAttenuation * light.shadowAttenuation;
                if (atten <= 0.0001h) return 0.0h;

                half3 L = light.direction;
                // Soft highlight knee prevents close-range flashlight beams from blowing thin cotton into a flat neon strip
                // while keeping fold depth and adjacent Room 101 Bed-4 evidence (slippers, wall plaque) clearly legible!
                half3 rawRad = light.color * atten;
                half radLum = dot(rawRad, half3(0.2126h, 0.7152h, 0.0722h));
                half3 rad = rawRad / (1.0h + radLum * 0.42h);

                half NdotL = dot(N, L);
                half wrapFront = lerp(saturate((NdotL + 0.10h) / 1.10h), saturate(NdotL), isMetal);
                half NdotV = saturate(dot(N, V));

                half3 H = normalize(L + V);
                half NdotH = saturate(dot(N, H));

                // Soft microfiber cotton sheen on fabric vs crisp anisotropic metallic specular on aluminum track/hooks/grommets
                half grazing = pow(1.0h - NdotV, 2.8h);
                half cottonSheen = (0.18h + 0.82h * grazing) * pow(1.0h - NdotH * NdotH, 1.5h) * _SheenIntensity * saturate(NdotL + 0.12h);
                half specPow = lerp(22.0h, 96.0h, smoothness);
                half metalSpec = pow(NdotH, specPow) * (0.42h + 0.58h * smoothness) * saturate(NdotL * 1.4h) * (0.65h + 0.35h * grazing);

                // Strictly backlit fabric subsurface transmission (zero on metal hardware!)
                half backDot = saturate(dot(-L, V));
                half backFace = saturate(-NdotL * 1.35h);
                half trans = pow(backDot, 2.4h) * backFace * _Translucency * (1.0h - isMetal);
                half3 backRad = light.color * light.distanceAttenuation;
                half backLum = dot(backRad, half3(0.2126h, 0.7152h, 0.0722h));
                backRad = backRad / (1.0h + backLum * 0.45h);
                half3 transCol = albedo * _TransTint.rgb * trans * backRad * (0.40h + 0.60h * light.shadowAttenuation);

                half3 diffuseTerm = albedo * lerp(1.0h, 0.38h, isMetal) * wrapFront * ao;
                half3 specTerm = lerp(_SheenColor.rgb * cottonSheen, albedo * metalSpec * 1.85h, isMetal) * ao;
                return (diffuseTerm + specTerm) * rad + transCol;
            }

            half4 Frag(Varyings input, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 mask = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, input.uv);
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);

                half isMetal = smoothstep(0.25h, 0.60h, mask.r);
                half smoothness = saturate(mask.a);

                // Fine anti-aliased woven cotton warp/weft micro-normal (disabled on aluminum rail/hooks/grommets!)
                float2 wUV = input.uv * _WeaveScale;
                float2 wFw = fwidth(wUV);
                float nyquistFade = saturate(1.0 - max(wFw.x, wFw.y) * 2.2);
                float camDist = length(_WorldSpaceCameraPos - input.positionWS);
                float weaveVis = saturate(1.0 - (camDist - 1.2) / 2.2) * nyquistFade * _WeaveStrength * (1.0 - (float)isMetal);
                float warp = sin(wUV.x * 6.2831853);
                float weft = sin(wUV.y * 6.2831853);
                float weaveMod = warp * weft;
                nTS.xy += half2(cos(wUV.x * 6.2831853) * weft, warp * cos(wUV.y * 6.2831853)) * (half)(weaveVis * 0.45);
                nTS = normalize(nTS);

                float3 Ngeom = normalize(input.normalWS) * (frontFace ? 1.0 : -1.0);
                float3 T = normalize(input.tangentWS.xyz);
                float3 B = normalize(cross(Ngeom, T) * input.tangentWS.w);
                half3 N = normalize(mul(nTS, float3x3(T, B, Ngeom)));
                half3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Subtle cloth fold cavity darkening & thread micro-contrast (preserved clean on metal hardware)
                half ao = lerp(1.0h, mask.g, _OcclusionStrength) * (1.0h - (half)(weaveMod * 0.045 * weaveVis));
                half3 tint = lerp(_BaseColor.rgb, half3(1.0h, 1.0h, 1.0h), isMetal);
                half3 albedo = baseSample.rgb * tint * (1.0h + (half)(weaveMod * 0.035 * weaveVis));

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    inputData.shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                    inputData.shadowCoord = float4(0, 0, 0, 0);
                #endif

                half3 bakedGI = SampleSHPixel(input.vertexSH, N);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                    ao *= aoFactor.indirectAmbientOcclusion;
                #endif

                half3 color = bakedGI * albedo * lerp(1.0h, 0.88h, isMetal) * ao;
                Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, half4(1, 1, 1, 1));
                color += EvalCurtainLight(mainLight, albedo, N, V, ao, isMetal, smoothness);

                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                        color += EvalCurtainLight(addLight, albedo, N, V, ao, isMetal, smoothness);
                    LIGHT_LOOP_END
                #endif

                float fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                color = MixFog(color, fogCoord);
                return half4(color, 1.0h);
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
            Cull Off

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
                float3 posWS = ApplyCurtainClothWS(input.positionOS.xyz, TransformObjectToWorld(input.positionOS.xyz));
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
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertDepth
            #pragma fragment FragDepth

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings VertDepth(Attributes input)
            {
                Varyings o;
                float3 posWS = ApplyCurtainClothWS(input.positionOS.xyz, TransformObjectToWorld(input.positionOS.xyz));
                o.positionCS = TransformWorldToHClip(posWS);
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
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VertDN
            #pragma fragment FragDN

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings VertDN(Attributes input)
            {
                Varyings o;
                float3 posWS = ApplyCurtainClothWS(input.positionOS.xyz, TransformObjectToWorld(input.positionOS.xyz));
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }
            half4 FragDN(Varyings input, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float3 nWS = NormalizeNormalPerPixel(input.normalWS) * (frontFace ? 1.0 : -1.0);
                return half4(nWS, 0.0h);
            }
            ENDHLSL
        }
    }
}
