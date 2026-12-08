Shader "CTCC/PerceptualEcho"
{
    Properties
    {
        _BaseMap("Diegetic Ink Stain Map", 2D) = "white" {}
        _OrderMap("Sequential Stroke Order Mask", 2D) = "gray" {}
        _BaseColor("Ink Pigment Tint", Color) = (0.78, 0.72, 0.68, 1)
        _RimColor("Wet Specular Sheen", Color) = (0.55, 0.14, 0.12, 1)
        _Alpha("Visibility Alpha", Range(0.0, 1.0)) = 0.0
        _InkBleed("Capillary Ink Bleed Progress", Range(0.0, 1.0)) = 1.0
        _RimPower("Wet Sheen Power", Range(2.0, 64.0)) = 28.0
        _PulseSpeed("Unused Legacy Speed", Range(0.0, 4.0)) = 0.0
        _DriftAmp("Unused Legacy Drift", Range(0.0, 0.03)) = 0.0
        _EdgeFeather("Paper Margin Feather", Range(0.02, 0.45)) = 0.06
        _ReduceMotion("Reduce Motion", Range(0.0, 1.0)) = 0.0
    }
    SubShader
    {
        // 100% Diegetic Physical Ink Bleed seated flush atop real Duty Ledger paper (ZERO Sci-Fi neon hologram!)
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" }
        Pass
        {
            Name "DiegeticInkForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Offset -2, -2
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_OrderMap);
            SAMPLER(sampler_OrderMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _RimColor;
                half _Alpha;
                half _InkBleed;
                half _RimPower;
                half _PulseSpeed;
                half _DriftAmp;
                half _EdgeFeather;
                half _ReduceMotion;
            CBUFFER_END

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
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                half3 vertexSH : TEXCOORD4;
            };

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
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                            lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // Strictly stationary on the paper surface (zero floating hologram bobbing!)
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS);
                output.positionCS = pos.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(pos.positionWS);
                output.positionWS = pos.positionWS;
                output.vertexSH = SampleSHVertex(output.normalWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half orderVal = SAMPLE_TEXTURE2D(_OrderMap, sampler_OrderMap, input.uv).r;
                half3 N = normalize(input.normalWS);
                half3 V = normalize(input.viewDirWS);
                if (dot(N, V) < 0.0h) N = -N;

                // Sequential asymmetric stroke-order reveal with organic cellulose-fiber capillary soak!
                // As _InkBleed advances 0 -> 1, Stroke 1 literally writes across '0', pauses, then Stroke 2 slashes
                // sequentially down into the unsigned KÝ NHẬN box with wet sheen trailing the phantom nib tip!
                float fiber = Noise2(input.uv * 32.0) * 0.65 + Noise2(input.uv * 72.0) * 0.35;
                half bleed = saturate(_InkBleed);
                float advFront = (float)bleed * 1.12 - 0.03;
                float soakJitter = (fiber - 0.5) * 0.075 * (1.0 - (float)bleed * 0.60);
                half bleedMask = smoothstep((half)(orderVal + soakJitter - 0.025), (half)(orderVal + soakJitter + 0.055), (half)advFront);
                half freshWet = saturate(1.0h - abs((half)advFront - orderVal) * 7.5h) * step(0.05h, bleed) * (1.0h - smoothstep(0.92h, 1.0h, bleed));

                // Clean paper border safety fade
                half2 edge = min(input.uv, 1.0h - input.uv);
                half edgeMask = smoothstep(0.0h, max(0.02h, _EdgeFeather), min(edge.x, edge.y));

                // Physically lit by real scene lights & Minh's flashlight (ZERO self-glowing hologram!)
                half3 diffuseLight = SampleSHPixel(input.vertexSH, N) * 0.75h + half3(0.05h, 0.055h, 0.06h);
                half wetSpec = 0.0h;

                Light mainL = GetMainLight();
                half mainNdl = saturate(dot(N, mainL.direction));
                diffuseLight += mainL.color * (mainNdl * mainL.distanceAttenuation * 0.65h);

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalWS = N;
                    inputData.viewDirectionWS = V;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    half4 shadowMask = half4(1, 1, 1, 1);
                    uint lightCount = GetAdditionalLightsCount();
                    #if USE_CLUSTER_LIGHT_LOOP
                    [loop] for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                    {
                        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                        Light l = GetAdditionalLight(li, input.positionWS, shadowMask);
                        half atten = l.distanceAttenuation * l.shadowAttenuation;
                        half ndl = saturate(dot(N, l.direction));
                        diffuseLight += l.color * (ndl * atten * 0.85h);
                        half3 H = normalize(l.direction + V);
                        wetSpec += pow(saturate(dot(N, H)), max(12.0h, _RimPower)) * atten * 0.28h;
                    }
                    #endif
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light l = GetAdditionalLight(lightIndex, input.positionWS, shadowMask);
                        half atten = l.distanceAttenuation * l.shadowAttenuation;
                        half ndl = saturate(dot(N, l.direction));
                        diffuseLight += l.color * (ndl * atten * 0.85h);
                        half3 H = normalize(l.direction + V);
                        wetSpec += pow(saturate(dot(N, H)), max(12.0h, _RimPower)) * atten * 0.28h;
                    LIGHT_LOOP_END
                #endif

                half3 inkPigment = tex.rgb * _BaseColor.rgb;
                // Freshly drawn crimson/iron ink glistens right behind the invisible nib under flashlight!
                half wetBoost = 1.0h + freshWet * 1.65h;
                half3 litInk = inkPigment * min(diffuseLight, half3(2.2h, 2.2h, 2.2h)) + _RimColor.rgb * wetSpec * wetBoost * saturate(tex.a * 1.4h);
                half alpha = saturate(tex.a * _BaseColor.a * _Alpha * bleedMask * edgeMask * 0.96h);
                clip(alpha - 0.008h);
                return half4(litInk, alpha);
            }
            ENDHLSL
        }
    }
}
