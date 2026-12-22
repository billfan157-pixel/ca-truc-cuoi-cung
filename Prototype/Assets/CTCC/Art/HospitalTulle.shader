Shader "CTCC/HospitalTulle"
{
    Properties
    {
        _BaseColor("Tulle Cotton Tint", Color) = (0.94, 0.96, 0.93, 1.0)
        _SheenColor("Grazing Thread Sheen", Color) = (0.98, 1.0, 0.97, 1.0)
        _TransTint("Backlit Scatter Tint", Color) = (0.86, 0.92, 0.88, 1.0)
        _MeshScale("Tulle Mesh Threads / Meter", Float) = 195.0
        _BaseAlpha("Single-Layer Sheer Opacity", Range(0.05, 0.85)) = 0.28
        _EdgeAlpha("Grazing Fold Stack Opacity", Range(0.20, 0.95)) = 0.78
        _FresnelPower("Fold Stack Fresnel Power", Range(1.0, 5.0)) = 2.15
        _SheenIntensity("Cotton Sheen Intensity", Range(0.0, 1.0)) = 0.34
        _Translucency("Backlit Transmission", Range(0.0, 1.0)) = 0.42
        _DustStain("Age / Damp Dust Tint", Range(0.0, 1.0)) = 0.08
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+1"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _SheenColor;
                half4 _TransTint;
                float _MeshScale;
                half _BaseAlpha;
                half _EdgeAlpha;
                half _FresnelPower;
                half _SheenIntensity;
                half _Translucency;
                half _DustStain;
            CBUFFER_END

            // DEC-WORLD-20 P2-8: Soft mosquito-net tulle breathing draft + player brush-past displacement
            float4 _CtccPlayerClothPos;
            float  _CtccClothDraftImpulse;
            float  _CtccClothReduced;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half3 vertexSH : TEXCOORD3;
                float fogFactor : TEXCOORD4;
                float4 shadowCoord : TEXCOORD5;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                float motionEnable = 1.0 - saturate(_CtccClothReduced);
                // Top tie-off canopy (uv.y near 1) stays pinned; middle & lower tulle panels breathe in ceiling-fan drafts
                float hangPin = smoothstep(0.10, 0.45, 1.0 - input.uv.y) * smoothstep(0.0, 0.12, input.uv.y);
                if (hangPin * motionEnable > 0.0001)
                {
                    float t = _Time.y;
                    float ph = posWS.x * 2.8 + posWS.z * 2.4 + posWS.y * 1.9;
                    float billow = sin(t * 1.35 + ph) * 0.015 + sin(t * 2.7 - ph * 1.4) * 0.006;
                    billow += saturate(_CtccClothDraftImpulse) * sin(t * 5.2 + ph) * 0.018;
                    float3 disp = normWS * (billow * hangPin);

                    float2 toV = posWS.xz - _CtccPlayerClothPos.xz;
                    float dXZ = length(toV);
                    float dY = abs(posWS.y - _CtccPlayerClothPos.y);
                    float nearM = (1.0 - smoothstep(0.16, 0.85, dXZ)) * (1.0 - smoothstep(0.30, 1.10, dY));
                    float pushAmp = (0.036 + min(_CtccPlayerClothPos.w, 3.0) * 0.020) * nearM * hangPin;
                    float2 pushDir = dXZ > 0.001 ? (toV / dXZ) : float2(1.0, 0.0);
                    disp.xz += pushDir * pushAmp;
                    posWS += disp * motionEnable;
                }
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = normWS;
                o.uv = input.uv;
                o.vertexSH = SampleSHVertex(o.normalWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.shadowCoord = TransformWorldToShadowCoord(posWS);
                return o;
            }

            half3 EvalTulleLight(Light light, half3 albedo, half3 N, half3 V, half grazing)
            {
                half atten = light.distanceAttenuation * light.shadowAttenuation;
                if (atten <= 0.0001h) return 0.0h;

                half3 L = light.direction;
                half3 rawRad = light.color * atten;
                half radLum = dot(rawRad, half3(0.2126h, 0.7152h, 0.0722h));
                half3 rad = rawRad / (1.0h + radLum * 0.45h);

                half NdotL = dot(N, L);
                half wrapFront = saturate((NdotL + 0.24h) / 1.24h);
                half3 H = normalize(L + V);
                half NdotH = saturate(dot(N, H));

                // Fine soft cotton-nylon filament grazing halo
                half sheen = (0.20h + 0.80h * grazing) * pow(1.0h - NdotH * NdotH, 1.35h) * _SheenIntensity * saturate(NdotL + 0.25h);

                // Strong sheer backlit scattering when fluorescent or window light passes behind net
                half backDot = saturate(dot(-L, V));
                half backFace = saturate(-NdotL * 1.15h + 0.25h);
                half trans = (0.22h + 0.78h * pow(backDot, 1.8h)) * backFace * _Translucency;
                half3 backRad = light.color * light.distanceAttenuation;
                half backLum = dot(backRad, half3(0.2126h, 0.7152h, 0.0722h));
                backRad = backRad / (1.0h + backLum * 0.48h);

                return (albedo * wrapFront + _SheenColor.rgb * sheen) * rad
                     + albedo * _TransTint.rgb * trans * backRad;
            }

            half4 Frag(Varyings input, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(input.normalWS) * (frontFace ? 1.0 : -1.0);
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half ndv = saturate((half)dot(N, V));
                half grazing = pow(1.0h - ndv, _FresnelPower);

                // Physical hexagonal / diamond hospital tulle weave in world-metric + UV space
                float2 wUV = float2(input.positionWS.x + input.positionWS.z, input.positionWS.y) * _MeshScale;
                float2 dUV = float2(wUV.x + wUV.y, wUV.x - wUV.y) * 0.7071;
                float2 fw = fwidth(dUV);
                float nyquist = saturate(1.0 - max(fw.x, fw.y) * 1.65);

                // Crisp open micro-pores close up, smoothly filtered to uniform gauze translucency at distance
                float gx = abs(frac(dUV.x) - 0.5) * 2.0;
                float gy = abs(frac(dUV.y) - 0.5) * 2.0;
                float threadMask = max(smoothstep(0.68, 0.92, gx), smoothstep(0.68, 0.92, gy));
                float weavePattern = lerp(0.50, threadMask, nyquist);

                // Subtle macro fold density & bottom/hem gathering variation (prevents uniform slab look!)
                float foldRipple = 0.5 + 0.5 * sin(input.uv.x * 37.7 + input.uv.y * 6.28);
                float hemBand = smoothstep(0.0, 0.06, input.uv.y) * smoothstep(0.0, 0.06, 1.0 - input.uv.y);
                float hemBoost = (1.0 - hemBand) * 0.24;

                // Soft age/dust yellowing in gathered creases
                half3 dustCol = half3(0.76h, 0.73h, 0.64h);
                half3 albedo = lerp(_BaseColor.rgb, dustCol, _DustStain * (0.45h + 0.55h * (half)foldRipple));
                albedo *= (0.90h + 0.14h * (half)weavePattern);

                // Layered optical opacity: see-through in open panels, dense misty white at pleated folds & edges
                half layerOpacity = lerp(_BaseAlpha, _EdgeAlpha, saturate(grazing * 0.88h + (half)hemBoost));
                half alpha = saturate(layerOpacity * lerp(0.74h, 1.24h, (half)weavePattern) * (0.92h + 0.14h * (half)foldRipple));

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
                half3 color = bakedGI * albedo * (0.92h + 0.18h * grazing);

                Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, half4(1, 1, 1, 1));
                color += EvalTulleLight(mainLight, albedo, N, V, grazing);

                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                        color += EvalTulleLight(addLight, albedo, N, V, grazing);
                    LIGHT_LOOP_END
                #endif

                float fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                color = MixFog(color, fogCoord);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
