Shader "CTCC/MonsoonNightSky"
{
    Properties
    {
        _ZenithColorR("Zenith Color (2012 Storm)", Color) = (0.016, 0.028, 0.044, 1)
        _HorizonColorR("Horizon Color (2012 Storm)", Color) = (0.068, 0.108, 0.142, 1)
        _CloudDarkR("Cloud Base Dark (R)", Color) = (0.024, 0.040, 0.058, 1)
        _CloudLitR("Cloud Rim Silver (R)", Color) = (0.19, 0.28, 0.36, 1)
        _ZenithColorB("Zenith Color (2005 Night)", Color) = (0.020, 0.036, 0.046, 1)
        _HorizonColorB("Horizon Color (2005 Night)", Color) = (0.088, 0.132, 0.138, 1)
        _CloudDarkB("Cloud Base Dark (B)", Color) = (0.036, 0.058, 0.064, 1)
        _CloudLitB("Cloud Rim Silver (B)", Color) = (0.20, 0.27, 0.28, 1)
        _TownGlowColor("Distant Town Sodium Glow", Color) = (0.28, 0.17, 0.085, 1)
        _MoonDir("Moon Direction (World)", Vector) = (-0.172, 0.559, 0.811, 0)
        _CloudSpeed("Monsoon Drift Speed", Float) = 0.012
        _CloudCoverage("Cloud Coverage", Range(0.2, 0.95)) = 0.68
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "MonsoonNightSky"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColorR;
                half4 _HorizonColorR;
                half4 _CloudDarkR;
                half4 _CloudLitR;
                half4 _ZenithColorB;
                half4 _HorizonColorB;
                half4 _CloudDarkB;
                half4 _CloudLitB;
                half4 _TownGlowColor;
                float4 _MoonDir;
                float _CloudSpeed;
                float _CloudCoverage;
            CBUFFER_END

            float _CTCCReduceWeatherMotion;
            float _CTCCLayerB;
            float _CTCCLayerM;
            float _CTCCStormLightning;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dirWS = input.positionOS.xyz;
                return o;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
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

            float FbmCloud(float2 p)
            {
                float v = 0.0;
                float a = 0.52;
                float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);
                for (int i = 0; i < 4; i++)
                {
                    v += a * Noise2D(p);
                    p = mul(rot, p) * 2.04 + float2(17.3, 9.1);
                    a *= 0.50;
                }
                return v;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dirWS);
                float y = d.y;
                float up = saturate(y);

                float layerB = saturate(_CTCCLayerB);
                float layerM = saturate(_CTCCLayerM);
                float motion = 1.0 - saturate(_CTCCReduceWeatherMotion);
                float t = _Time.y * _CloudSpeed * motion;

                half3 zenith = lerp(_ZenithColorR.rgb, _ZenithColorB.rgb, layerB);
                half3 horizon = lerp(_HorizonColorR.rgb, _HorizonColorB.rgb, layerB);
                half3 cDark = lerp(_CloudDarkR.rgb, _CloudDarkB.rgb, layerB);
                half3 cLit = lerp(_CloudLitR.rgb, _CloudLitB.rgb, layerB);

                // Warm amber memory tint if ever visible in M
                zenith = lerp(zenith, half3(0.055, 0.042, 0.028), layerM);
                horizon = lerp(horizon, half3(0.16, 0.12, 0.075), layerM);

                // Rich humid monsoon horizon -> zenith sky gradient
                float horizonCurve = pow(1.0 - up, 3.2);
                half3 sky = lerp(zenith, horizon, horizonCurve);

                // Subtle distant Vietnamese provincial town sodium light-pollution along South/West horizon
                float townAzimuth = saturate(dot(normalize(float2(d.x, d.z) + 1e-5), normalize(float2(-0.22, -0.97))) * 0.5 + 0.5);
                float townBand = exp(-abs(y - 0.015) * 14.0) * smoothstep(-0.08, 0.02, y);
                sky += _TownGlowColor.rgb * (townBand * lerp(0.32, 0.82, townAzimuth) * lerp(1.0, 1.35, layerB));

                // Directional veiled moonlight glow behind monsoon cloud deck (matches directional moon light!)
                float3 moonDir = normalize(_MoonDir.xyz);
                float moonDot = saturate(dot(d, moonDir));
                float moonHalo = pow(moonDot, 10.0) * 0.28 + pow(moonDot, 64.0) * 0.42;
                float moonDisc = smoothstep(0.9965, 0.9994, moonDot) * 0.55;
                half3 moonTint = lerp(half3(0.46, 0.64, 0.80), half3(0.58, 0.68, 0.66), layerB);

                // Layered volumetric monsoon stratus clouds projected onto dome plane
                if (y > -0.02)
                {
                    float projY = max(y, 0.045);
                    float2 cloudUV = d.xz / (projY + 0.14);
                    float2 drift1 = float2(t * 1.15, -t * 0.48);
                    float2 drift2 = float2(t * 1.95, -t * 0.82);

                    float c1 = FbmCloud(cloudUV * 0.52 + drift1);
                    float c2 = FbmCloud(cloudUV * 1.18 + drift2 + float2(c1 * 0.45, -c1 * 0.30));
                    float density = saturate((c1 * 0.64 + c2 * 0.36 - (1.0 - _CloudCoverage)) * 2.45);
                    // Slightly lighter cloud cover in Layer B (2005 operational night) vs thick storm deck in R (2012)
                    density *= lerp(1.0, 0.78, layerB);

                    // Cloud thickness gradient toward moon (silver lining on thinner edges!)
                    float edgeThin = saturate(1.0 - density * 1.15);
                    float silverLining = (pow(moonDot, 4.0) * 0.55 + pow(moonDot, 22.0) * 0.85) * (0.25 + 0.75 * edgeThin);

                    // Synchronized non-strobe distant monsoon sheet lightning swell (driven by EnvironmentMotion + subtle background cycle; 0 in B or ReducedMotion!)
                    float cycle = frac(_Time.y * 0.026);
                    float slowSwell = exp(-pow((cycle - 0.52) / 0.032, 2.0)) * 0.14 * (1.0 - layerB) * motion;
                    float syncedFlash = saturate(_CTCCStormLightning) * (1.0 - layerB) * motion;
                    float stormPatch = smoothstep(0.38, 0.76, c1) * saturate(dot(normalize(float2(d.x, d.z) + 1e-5), float2(0.35, 0.94)) * 0.5 + 0.5);
                    half3 distantSheet = half3(0.42, 0.62, 0.84) * ((slowSwell + syncedFlash * 0.85) * (0.28 + 0.72 * stormPatch) * density);

                    // Cloud shading: dark rain-heavy underbelly, backlit silver rim toward moon, horizon mist blend
                    half3 cloudCol = lerp(cLit, cDark, smoothstep(0.18, 0.84, density))
                        + moonTint * silverLining * 0.55
                        + _TownGlowColor.rgb * (townBand * 0.24)
                        + distantSheet;

                    // Horizon fade prevents aliasing at y ~ 0
                    float horizonMask = smoothstep(-0.01, 0.16, y);
                    sky += moonTint * (moonHalo * (1.0 - density * 0.62) + moonDisc * (1.0 - density * 0.88));
                    sky = lerp(sky, cloudCol, density * horizonMask * 0.90);
                }

                // Ground hemisphere below horizon blends seamlessly into dark humid mist floor
                if (y < 0.0)
                {
                    half3 below = horizon * 0.38;
                    sky = lerp(sky, below, smoothstep(0.0, -0.18, y));
                }

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
