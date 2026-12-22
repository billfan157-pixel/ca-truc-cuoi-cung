Shader "CTCC/TropicalFoliage"
{
    Properties
    {
        _BaseMap("Leaf Atlas RGBA", 2D) = "white" {}
        _BumpMap("Leaf Normal Map", 2D) = "bump" {}
        _MaskMap("Mask (G:AO B:SSS A:Smooth)", 2D) = "white" {}
        _BaseColor("Tint", Color) = (0.76, 0.86, 0.72, 1.0)
        _BumpScale("Normal Strength", Range(0.0, 2.0)) = 0.88
        _Cutoff("Alpha Cutoff", Range(0.1, 0.9)) = 0.38
        _WindSpeed("Monsoon Wind Speed", Float) = 1.65
        _WindAmp("Wind Sway Amplitude", Float) = 0.065
        _Wetness("Rain Sheen", Range(0, 1)) = 0.65
        _SSSStrength("Backlight Translucency", Range(0, 1.5)) = 0.58
        _SSSColor("SSS Tint", Color) = (0.48, 0.82, 0.42, 1.0)
        _CanopyAO("Interior Canopy AO", Range(0, 1)) = 0.52
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MaskMap);
            SAMPLER(sampler_MaskMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _BumpScale;
                half _Cutoff;
                half _WindSpeed;
                half _WindAmp;
                half _Wetness;
                half _SSSStrength;
                half4 _SSSColor;
                half _CanopyAO;
            CBUFFER_END
            float _CTCCReduceWeatherMotion;
            float _CTCCMonsoonWetness;

            float FoliageHash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float3 ApplyMonsoonWind(float3 posWS, float2 uv)
            {
                float wetScale = lerp(0.55, 1.0, saturate(_CTCCMonsoonWetness));
                float motion = (1.0 - saturate(_CTCCReduceWeatherMotion)) * wetScale;
                // Dual-frequency monsoon wind: slow trunk/bough gust + high-frequency leaf-tip rain flutter
                float gust = 0.65 + 0.35 * sin(_Time.y * 0.42 + posWS.x * 0.17 + posWS.z * 0.13);
                float swayPhase = _Time.y * _WindSpeed + posWS.x * 1.15 + posWS.z * 0.92;
                float flutter = sin(_Time.y * (_WindSpeed * 3.1) + posWS.x * 4.7 + posWS.z * 3.9);
                float tipMask = saturate(uv.y * 1.12) * saturate((posWS.y + 0.6) * 0.28) * motion;
                float amp = _WindAmp * gust;
                posWS.x += (sin(swayPhase) * amp + flutter * amp * 0.16) * tipMask;
                posWS.z += (cos(swayPhase * 1.37) * (amp * 0.68) + flutter * amp * 0.12) * tipMask;
                posWS.y += sin(swayPhase * 2.15) * (amp * 0.24) * tipMask;
                return posWS;
            }

            struct Attributes
            {
                float3 positionOS : POSITION;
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
                float fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS);
                posWS = ApplyMonsoonWind(posWS, input.uv);

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 tanWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.tangentWS = float4(tanWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(tex.a - _Cutoff);

                half4 maskSample = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, input.uv);
                half texAO = lerp(1.0h, maskSample.g, 0.85h);
                half texSSS = maskSample.b;
                half texSmooth = maskSample.a;

                float3 geoN = normalize(isFrontFace ? input.normalWS : -input.normalWS);
                float3 T = normalize(input.tangentWS.xyz - geoN * dot(input.tangentWS.xyz, geoN));
                float3 B = cross(geoN, T) * input.tangentWS.w;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                float3 N = normalize(normalTS.x * T + normalTS.y * B + normalTS.z * geoN);
                // Guard degenerate tangent frames gracefully
                if (!all(isfinite(N))) N = geoN;

                float3 V = normalize(_WorldSpaceCameraPos - input.positionWS);
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);

                float wetActive = saturate(_Wetness * lerp(0.45, 1.0, saturate(_CTCCMonsoonWetness)));
                float motion = 1.0 - saturate(_CTCCReduceWeatherMotion);

                // Organic wet rain-droplet micro-glint along rain-slicked leaf veins
                float2 dropCell = floor(input.uv * 28.0);
                float dropSeed = FoliageHash21(dropCell + floor(input.positionWS.xz * 2.0));
                float dropPulse = 0.5 + 0.5 * sin(_Time.y * (1.8 + dropSeed * 2.2) * motion + dropSeed * 19.0);
                float dropGlint = smoothstep(0.74, 0.96, dropSeed) * (0.45 + 0.55 * dropPulse) * wetActive;

                // World-space macro botanical tint variation so adjacent palms/shrubs/vines never look cloned
                float macroHue = sin(input.positionWS.x * 0.27 + input.positionWS.z * 0.21 + input.positionWS.y * 0.14) * 0.5 + 0.5;
                half3 botanicalVar = lerp(half3(0.86, 0.97, 0.88), half3(1.08, 1.01, 0.84), (half)macroHue);

                float ndl = saturate(dot(N, L) * 0.58 + 0.32);
                // View-dependent backlit subsurface scattering modulated by leaf thickness mask (veins block SSS!)
                float backLight = pow(saturate(dot(V, -L)), 2.6) * _SSSStrength * texSSS;
                float3 H = normalize(L + V);
                float leafCuticle = saturate(texSmooth * 1.15);
                float specPower = lerp(24.0, 76.0, saturate(texSmooth * 0.65 + wetActive * 0.45));
                float spec = pow(saturate(dot(N, H)), specPower) * (wetActive * 0.36 * leafCuticle + dropGlint * 0.44);
                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.4);
                float rim = fresnel * wetActive * leafCuticle * 0.24;

                // Natural 3D canopy self-shading deeper toward frond stem & interior bough
                float stemAO = lerp(1.0 - _CanopyAO, 1.04, saturate(frac(input.uv.y * 2.0) * 0.72 + 0.28));
                float totalAO = saturate(texAO * stemAO);

                half3 ambient = max(SampleSH(N) * 0.90h, half3(0.032, 0.048, 0.044)) * (half)totalAO;
                half3 albedo = tex.rgb * _BaseColor.rgb * botanicalVar;
                // Wet leaves darken slightly while boosting crisp cuticle specular
                albedo *= lerp(1.0h, 0.86h, (half)(wetActive * leafCuticle));
                half3 sssTint = _SSSColor.rgb;
                half3 direct = mainLight.color * (ndl * (half)totalAO + backLight * sssTint);
                half3 specTotal = mainLight.color * (spec + rim) * lerp(half3(0.62, 0.86, 0.72), half3(1.0, 1.0, 1.0), 0.56);

                // URP 17 Forward+ Additional Lights (streetlamps, moonlight raking fills, guardhouse lamp & flashlight!)
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                        float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        float aNdl = saturate(dot(N, addLight.direction) * 0.60 + 0.30);
                        float aBack = pow(saturate(dot(V, -addLight.direction)), 2.5) * (_SSSStrength * 0.72) * texSSS;
                        float3 aH = normalize(addLight.direction + V);
                        float aSpec = pow(saturate(dot(N, aH)), specPower * 0.82) * (wetActive * 0.38 * leafCuticle + dropGlint * 0.36);
                        direct += addLight.color * ((aNdl * (half)totalAO + aBack * sssTint) * atten);
                        specTotal += addLight.color * ((aSpec + fresnel * wetActive * 0.14) * atten);
                    LIGHT_LOOP_END
                #endif

                half3 lit = albedo * (ambient + direct) + specTotal;
                lit = MixFog(lit, input.fogFactor);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull Off
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _BumpScale;
                half _Cutoff;
                half _WindSpeed;
                half _WindAmp;
                half _Wetness;
                half _SSSStrength;
                half4 _SSSColor;
                half _CanopyAO;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings VertShadow(Attributes input)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(input.positionOS);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _MainLightPosition.xyz));
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 FragShadow(Varyings input) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
