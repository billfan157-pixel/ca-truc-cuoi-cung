Shader "CTCC/TarnishedMirror"
{
    Properties
    {
        _BaseColor ("Tarnished Silver Tint", Color) = (0.46, 0.52, 0.54, 1)
        _EdgeTarnish ("Edge Tarnish Color", Color) = (0.11, 0.12, 0.10, 1)
        _FirewallGlow ("AS-05 Firewall Glow", Color) = (0.86, 0.54, 0.22, 1)
        _CrackGlow ("Fracture Core Glow", Color) = (0.82, 0.92, 0.96, 1)
        _CrackLevel ("Crack Level (0..5)", Range(0, 5)) = 0
        _Distortion ("Firewall Distortion", Range(0, 1)) = 0.25
        _ReflectionEcho ("Gatekeeper Silhouette Echo", Range(0, 1)) = 0.65
        _ReducedMotion ("Reduced Motion", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 viewDirWS  : TEXCOORD2;
                float3 posWS      : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EdgeTarnish;
                half4 _FirewallGlow;
                half4 _CrackGlow;
                half _CrackLevel;
                half _Distortion;
                half _ReflectionEcho;
                half _ReducedMotion;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Procedural radial fracture line from center (0.5, 0.54)
            float crackRay(float2 uv, float angleRad, float maxLen, float seed)
            {
                float2 center = float2(0.50, 0.54);
                float2 rel = uv - center;
                float2 dir = float2(cos(angleRad), sin(angleRad));
                float2 perp = float2(-dir.y, dir.x);
                float along = dot(rel, dir);
                if (along < 0.0 || along > maxLen) return 0.0;
                float jag = (noise2(float2(along * 18.0 + seed, seed * 3.1)) - 0.5) * 0.028;
                float dist = abs(dot(rel, perp) - jag);
                float width = lerp(0.0055, 0.0018, along / max(0.001, maxLen));
                return smoothstep(width, width * 0.25, dist);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.uv = IN.uv;
                OUT.normalWS = normInputs.normalWS;
                OUT.viewDirWS = GetWorldSpaceViewDir(posInputs.positionWS);
                OUT.posWS = posInputs.positionWS;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float motionScale = 1.0 - saturate(_ReducedMotion);
                float t = _Time.y * motionScale;
                float2 uv = IN.uv;

                // Subtle AS-05 firewall shimmer wave on glass surface
                float wave = sin(uv.y * 26.0 + t * 2.4) * 0.004 * _Distortion * motionScale;
                float2 dUv = uv + float2(wave, 0.0);

                // Tarnished silver base + heavy damp corrosion around frame edges
                float2 edgeD = abs(dUv - 0.5) * 2.0;
                float edgeMask = smoothstep(0.55, 1.0, max(edgeD.x, edgeD.y));
                float spotNoise = noise2(dUv * 9.0) * 0.6 + noise2(dUv * 23.0) * 0.4;
                float tarnish = saturate(edgeMask * 0.85 + smoothstep(0.62, 0.92, spotNoise) * 0.48);

                float3 n = normalize(IN.normalWS);
                float3 v = normalize(IN.viewDirWS);
                float fresnel = pow(1.0 - saturate(dot(n, v)), 2.6);

                // Cold hospital corridor reflection gradient
                float3 col = lerp(_BaseColor.rgb * (0.68 + 0.35 * dUv.y), _EdgeTarnish.rgb, tarnish);
                col += fresnel * half3(0.24, 0.30, 0.33);

                // Gatekeeper / 2005 Minh silhouette echo inside the glass (natural head + neck + draped coat shoulders)
                float2 headRel = (dUv - float2(0.50, 0.70)) / float2(0.095, 0.125);
                float headSdf = length(headRel) - 1.0;
                float2 neckRel = abs(dUv - float2(0.50, 0.56)) - float2(0.036, 0.055);
                float neckSdf = length(max(neckRel, 0.0)) + min(max(neckRel.x, neckRel.y), 0.0);
                // Draped doctor coat shoulders (trapezoidal rounded upper body)
                float shoulderWidth = lerp(0.32, 0.20, saturate((dUv.y - 0.05) / 0.48));
                float2 bodyRel = abs(dUv - float2(0.50, 0.24)) - float2(shoulderWidth, 0.27);
                float bodySdf = length(max(bodyRel, 0.0)) + min(max(bodyRel.x, bodyRel.y), 0.0) - 0.035;
                // Smooth union (smin) for organic head-neck-shoulders profile
                float k = 0.06;
                float h1 = saturate(0.5 + 0.5 * (neckSdf - headSdf) / k);
                float headNeck = lerp(neckSdf, headSdf, h1) - k * h1 * (1.0 - h1);
                float h2 = saturate(0.5 + 0.5 * (bodySdf - headNeck) / k);
                float figureSdf = lerp(bodySdf, headNeck, h2) - k * h2 * (1.0 - h2);

                float silhouette = (1.0 - smoothstep(-0.04, 0.035, figureSdf)) * _ReflectionEcho;
                float rim = smoothstep(0.025, 0.002, abs(figureSdf)) * _ReflectionEcho;
                float crackNorm = saturate(_CrackLevel / 5.0);
                col = lerp(col, col * 0.18 + half3(0.02, 0.028, 0.036), silhouette * (1.0 - crackNorm * 0.35));
                // Subtle collar V-line hint on coat chest
                float collarV = smoothstep(0.014, 0.003, abs(abs(dUv.x - 0.50) - (dUv.y - 0.36) * 0.42)) *
                    step(0.36, dUv.y) * step(dUv.y, 0.52) * silhouette;
                col += collarV * half3(0.14, 0.16, 0.18) * (1.0 - crackNorm * 0.6);
                col += rim * _FirewallGlow.rgb * (0.38 + 0.22 * sin(t * 3.1) * motionScale) * (1.0 - crackNorm * 0.55);

                // 5 progressive fracture clusters corresponding to PZ10 rounds R1..R5
                float cracks = 0.0;
                if (_CrackLevel >= 0.5)
                {
                    cracks = max(cracks, crackRay(dUv, 0.42, 0.42, 1.1));
                    cracks = max(cracks, crackRay(dUv, 0.85, 0.24, 1.7));
                }
                if (_CrackLevel >= 1.5)
                {
                    cracks = max(cracks, crackRay(dUv, 2.35, 0.48, 2.3));
                    cracks = max(cracks, crackRay(dUv, 1.92, 0.28, 2.9));
                }
                if (_CrackLevel >= 2.5)
                {
                    cracks = max(cracks, crackRay(dUv, 3.72, 0.50, 3.5));
                    cracks = max(cracks, crackRay(dUv, 4.18, 0.32, 4.1));
                }
                if (_CrackLevel >= 3.5)
                {
                    cracks = max(cracks, crackRay(dUv, 5.25, 0.52, 4.7));
                    cracks = max(cracks, crackRay(dUv, 5.82, 0.36, 5.3));
                }
                if (_CrackLevel >= 4.5)
                {
                    cracks = max(cracks, crackRay(dUv, 1.38, 0.58, 6.1));
                    cracks = max(cracks, crackRay(dUv, 3.05, 0.56, 6.7));
                    cracks = max(cracks, crackRay(dUv, 4.78, 0.55, 7.3));
                    // Shatter core glow at round 5 breakthrough
                    float core = 1.0 - smoothstep(0.0, 0.14, length(dUv - float2(0.50, 0.54)));
                    col += core * _CrackGlow.rgb * 0.55;
                }

                // Bright cold-amber split specular along fracture lines
                float3 crackColor = lerp(_FirewallGlow.rgb, _CrackGlow.rgb, crackNorm);
                col = lerp(col, crackColor * 1.35, saturate(cracks));

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
