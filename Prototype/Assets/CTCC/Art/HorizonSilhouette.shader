Shader "CTCC/HorizonSilhouette"
{
    Properties
    {
        _TreeColorR("Near Treeline Silhouette R", Color) = (0.014, 0.024, 0.028, 1)
        _TreeColorB("Near Treeline Silhouette B", Color) = (0.024, 0.038, 0.036, 1)
        _FarRidgeColor("Far Canopy / Town Haze", Color) = (0.030, 0.048, 0.060, 1)
        _WindowGlow("Distant Town Warm Pinprick", Color) = (0.95, 0.68, 0.34, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Geometry+5" }
        Pass
        {
            Name "OrganicHorizonRing"
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TreeColorR;
                half4 _TreeColorB;
                half4 _FarRidgeColor;
                half4 _WindowGlow;
            CBUFFER_END

            float _CTCCLayerB;
            float _CTCCLayerM;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float Hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            float Noise1D(float x)
            {
                float i = floor(x);
                float f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(Hash11(i), Hash11(i + 1.0), f);
            }

            // Rounded overlapping Vietnamese lowland tropical tree canopy domes (zero spiky mountain peaks!)
            float CanopyDomeLayer(float uWrap, float count, float seed, float baseH, float domeH)
            {
                float x = uWrap * count + seed;
                float cell = floor(x);
                float f = frac(x);
                float hCur = Hash11(cell + seed * 1.7);
                float hPrev = Hash11(cell - 1.0 + seed * 1.7);
                float hNext = Hash11(cell + 1.0 + seed * 1.7);

                // Smooth hemispherical tree crown silhouettes overlapping neighbors cleanly
                float d0 = saturate(1.0 - pow((f - 0.5) * 1.75, 2.0));
                float dL = saturate(1.0 - pow((f + 0.45) * 1.65, 2.0));
                float dR = saturate(1.0 - pow((f - 1.45) * 1.65, 2.0));

                float crown = max(sqrt(d0) * (0.52 + 0.48 * hCur),
                              max(sqrt(dL) * (0.48 + 0.42 * hPrev),
                                  sqrt(dR) * (0.48 + 0.42 * hNext)));
                float leafBreak = (Noise1D(uWrap * count * 4.5 + seed) - 0.5) * 0.032;
                return saturate(baseH + crown * domeH + leafBreak);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 rel = input.positionWS.xz - float2(8.0, 20.0);
                float angle = atan2(rel.y, rel.x); // -PI..PI seamless 360 wrap
                float uWrap = (angle + 3.14159265) / 6.2831853;
                float h = input.uv.y;

                // Realistic lowland height scale on 30.5m-tall ring (~6-13m real trees & 2-story roofs at 92m radius!)
                float farProfile = CanopyDomeLayer(uWrap, 28.0, 11.4, 0.16, 0.22);
                float nearProfile = CanopyDomeLayer(uWrap, 46.0, 47.2, 0.11, 0.18);

                // Subtle low-rise Vietnamese residential rooftops along South/West suburban road
                float blockCell = floor(uWrap * 58.0);
                float blockRand = Hash11(blockCell + 91.3);
                float isSouthWest = smoothstep(-0.15, 0.55, -rel.y / max(length(rel), 1.0));
                float roofHeight = (blockRand > 0.64 && isSouthWest > 0.20) ? (0.16 + frac(blockRand * 7.3) * 0.13) : 0.0;
                float buildMask = smoothstep(roofHeight + 0.008, roofHeight - 0.004, h) * step(0.05, roofHeight);

                float farMask = smoothstep(farProfile + 0.022, farProfile - 0.012, h);
                float nearMask = smoothstep(nearProfile + 0.016, nearProfile - 0.010, h);
                float finalMask = max(max(farMask, nearMask), buildMask);
                clip(finalMask - 0.08);

                float layerB = saturate(_CTCCLayerB);
                float layerM = saturate(_CTCCLayerM);

                // Deep atmospheric treeline colors seamlessly graded into night horizon (ZERO neon ridge rim!)
                half3 nearCol = lerp(_TreeColorR.rgb, _TreeColorB.rgb, (half)layerB);
                half3 farCol = _FarRidgeColor.rgb * lerp(0.88h, 1.08h, (half)layerB);
                nearCol = lerp(nearCol, half3(0.068, 0.062, 0.048), (half)layerM);
                farCol = lerp(farCol, half3(0.11, 0.098, 0.074), (half)layerM);

                // Gentle vertical ground-to-canopy mist gradient
                float baseMist = smoothstep(0.32, 0.0, h) * 0.28;
                half3 col = lerp(farCol, nearCol, (half)nearMask);
                col = lerp(col, nearCol * 0.88h, (half)(buildMask * (1.0 - nearMask)));
                col = lerp(col, farCol * 1.18h, (half)baseMist);

                // Sparse warm pinprick residential house/street lights in distant South/West suburban rooftops
                if (buildMask > 0.45 && nearMask < 0.45)
                {
                    float wx = frac(uWrap * 58.0 * 3.0);
                    float wy = frac(h * 28.0);
                    float wId = Hash11(floor(uWrap * 174.0) * 13.7 + floor(h * 28.0) * 31.1);
                    float pin = step(0.958, wId) * step(0.30, wx) * step(wx, 0.65) * step(0.32, wy) * step(wy, 0.68);
                    col += _WindowGlow.rgb * (half)(pin * 0.46);
                }

                // Softly blend top fringe into fog/sky so there is never a hard silhouette cutout
                col = MixFog(col, input.fogFactor);
                return half4(col, finalMask);
            }
            ENDHLSL
        }
    }
}
