Shader "CTCC/TropicalFoliage"
{
    Properties
    {
        _BaseMap("Leaf Atlas RGBA", 2D) = "white" {}
        _BaseColor("Tint", Color) = (0.76, 0.86, 0.72, 1.0)
        _Cutoff("Alpha Cutoff", Range(0.1, 0.9)) = 0.40
        _WindSpeed("Monsoon Wind Speed", Float) = 1.65
        _WindAmp("Wind Sway Amplitude", Float) = 0.065
        _Wetness("Rain Sheen", Range(0, 1)) = 0.62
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

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff;
                half _WindSpeed;
                half _WindAmp;
                half _Wetness;
            CBUFFER_END
            float _CTCCReduceWeatherMotion;
            float _CTCCMonsoonWetness;

            float FoliageHash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS);
                // Organic monsoon wind flutter stronger toward leaf tips (uv.y) and higher canopy
                float swayPhase = _Time.y * _WindSpeed + posWS.x * 1.15 + posWS.z * 0.92;
                swayPhase += 0.65 * sin(_Time.y * 0.37 + posWS.z * 0.44);
                float wetScale = lerp(0.55, 1.0, saturate(_CTCCMonsoonWetness));
                float tipMask = saturate(input.uv.y * 1.15) * saturate((posWS.y + 0.5) * 0.25)
                    * (1.0 - saturate(_CTCCReduceWeatherMotion)) * wetScale;
                posWS.x += sin(swayPhase) * _WindAmp * tipMask;
                posWS.z += cos(swayPhase * 1.37) * (_WindAmp * 0.65) * tipMask;
                posWS.y += sin(swayPhase * 2.1) * (_WindAmp * 0.22) * tipMask;

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(tex.a - _Cutoff);

                float3 N = normalize(isFrontFace ? input.normalWS : -input.normalWS);
                float3 V = normalize(_WorldSpaceCameraPos - input.positionWS);
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);

                float wetActive = saturate(_Wetness * lerp(0.42, 1.0, saturate(_CTCCMonsoonWetness)));
                float motion = 1.0 - saturate(_CTCCReduceWeatherMotion);

                // Subtle organic wet droplet micro-glint along rain-slicked tropical fronds
                float2 dropCell = floor(input.uv * 22.0);
                float dropSeed = FoliageHash21(dropCell + floor(input.positionWS.xz * 2.0));
                float dropPulse = 0.5 + 0.5 * sin(_Time.y * (1.8 + dropSeed * 2.2) * motion + dropSeed * 19.0);
                float dropGlint = smoothstep(0.76, 0.96, dropSeed) * (0.45 + 0.55 * dropPulse) * wetActive;

                // World-space macro botanical tint variation so adjacent palms/shrubs never look cloned
                float macroHue = sin(input.positionWS.x * 0.23 + input.positionWS.z * 0.19) * 0.5 + 0.5;
                half3 botanicalVar = lerp(half3(0.88, 0.96, 0.90), half3(1.06, 1.00, 0.86), (half)macroHue);

                float ndl = saturate(dot(N, L) * 0.55 + 0.35);
                // Translucent moonlight & streetlamp subsurface transmission through wet tropical foliage
                float backLight = pow(saturate(dot(V, -L)), 2.5) * 0.36;
                float3 H = normalize(L + V);
                float leafMask = saturate(dot(tex.rgb, float3(0.3, 0.6, 0.1)) * 2.4);
                float specPower = lerp(34.0, 64.0, wetActive);
                float spec = pow(saturate(dot(N, H)), specPower) * (wetActive * 0.34 + dropGlint * 0.42) * leafMask;
                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.2);
                float rim = fresnel * wetActive * 0.22;
                // Natural 3D canopy self-shading deeper toward frond base
                float canopyShade = lerp(0.56, 1.06, saturate(input.uv.y * 0.88 + 0.16));

                half3 ambient = max(SampleSH(N) * 0.92h, half3(0.045, 0.065, 0.058));
                half3 albedo = tex.rgb * _BaseColor.rgb * botanicalVar * canopyShade;
                // Rain darkens porous underside slightly while boosting waxy top glint
                albedo *= lerp(1.0h, 0.88h, (half)wetActive);
                half3 sssTint = half3(0.52, 0.82, 0.50);
                half3 direct = mainLight.color * (ndl + backLight * sssTint);
                half3 specTotal = mainLight.color * (spec + rim) * lerp(half3(0.62, 0.84, 0.72), half3(1.0, 1.0, 1.0), 0.52);

                // URP 17 Forward+ Additional Lights (streetlamps, guardhouse porch, canopy warm spill & flashlight!)
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                        float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        float aNdl = saturate(dot(N, addLight.direction) * 0.58 + 0.34);
                        float aBack = pow(saturate(dot(V, -addLight.direction)), 2.4) * 0.32;
                        float3 aH = normalize(addLight.direction + V);
                        float aSpec = pow(saturate(dot(N, aH)), specPower * 0.85) * (wetActive * 0.36 + dropGlint * 0.38) * leafMask;
                        direct += addLight.color * ((aNdl + aBack * sssTint) * atten);
                        specTotal += addLight.color * ((aSpec + fresnel * wetActive * 0.12) * atten);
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
                half _Cutoff;
                half _WindSpeed;
                half _WindAmp;
                half _Wetness;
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
