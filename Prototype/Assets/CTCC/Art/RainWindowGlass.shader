Shader "CTCC/RainWindowGlass"
{
    Properties
    {
        _BaseColor("Glass Tint", Color) = (0.16, 0.24, 0.25, 0.14)
        _RainIntensity("Rain Intensity", Range(0, 1)) = 0.85
        _GrimeAmount("Edge Condensation / Grime", Range(0, 1)) = 0.42
        _StreakSpeed("Rain Speed", Float) = 0.24
        _SpecularColor("Moonlight Specular", Color) = (0.58, 0.76, 0.88, 1.0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+2" }
        Pass
        {
            Name "ForwardLit"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ReflectionTrace.hlsl"
            float _CtccGlassTrace;

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _SpecularColor;
                half _RainIntensity;
                half _GrimeAmount;
                half _StreakSpeed;
            CBUFFER_END
            float _CTCCReduceWeatherMotion;
            float _CTCCMonsoonWetness;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float RainStreakLayer(float2 uv, float t, float2 gridScale)
            {
                float2 st = uv * gridScale;
                float col = floor(st.x);
                float colShift = Hash21(float2(col, 3.7));
                // Only ~42% of columns carry an active rain rivulet at any moment
                float active = step(0.58, Hash21(float2(col, 11.3)));
                st.y += t * (0.65 + 0.75 * colShift) + colShift * 12.0;
                float2 id = floor(st);
                float2 gv = frac(st) - 0.5;
                float n = Hash21(id);
                float x = (n - 0.5) * 0.58;
                x += sin(uv.y * 28.0 + n * 24.0) * 0.055;
                float y = -0.34 + frac(t * (0.25 + 0.35 * n) + n) * 0.68;
                // Elongated micro-droplet head (~3-4 mm real scale) + thin specular water rivulet trail
                float2 dHead = (gv - float2(x, -y)) * float2(1.0, 2.8);
                float head = smoothstep(0.11, 0.02, length(dHead));
                float trail = smoothstep(0.042, 0.006, abs(gv.x - x)) *
                              smoothstep(-y, 0.48, gv.y) * smoothstep(0.50, -y + 0.04, gv.y);
                return active * saturate(head * 0.90 + trail * 0.52);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 viewDir = normalize(_WorldSpaceCameraPos - input.positionWS);
                float3 normalWS = normalize(input.normalWS);
                if (dot(normalWS, viewDir) < 0.0) normalWS = -normalWS;
                float ndv = saturate(dot(normalWS, viewDir));
                float fresnel = pow(1.0 - ndv, 3.4);

                // Fine physically scaled monsoon rain rivulets (grid cells ~3.5 cm wide x 18 cm tall!)
                float2 wUV = abs(normalWS.x) > 0.6 ? float2(input.positionWS.z, input.positionWS.y) : float2(input.positionWS.x, input.positionWS.y);
                float t = _Time.y * _StreakSpeed * (1.0 - saturate(_CTCCReduceWeatherMotion));
                float wetScale = saturate(_RainIntensity * lerp(0.18, 1.0, saturate(_CTCCMonsoonWetness)));

                float r1 = RainStreakLayer(wUV, t, float2(26.0, 5.2));
                float r2 = RainStreakLayer(wUV + float2(0.17, 0.09), t * 0.78, float2(44.0, 9.5));
                // Fine static clinging condensation micro-beads across the lower/outer panes
                float2 beadCell = floor(wUV * 68.0);
                float2 beadF = frac(wUV * 68.0) - 0.5;
                float beadRand = Hash21(beadCell);
                float bead = smoothstep(0.28, 0.06, length(beadF - (beadRand - 0.5) * 0.35)) * step(0.62, beadRand);
                float rain = saturate(r1 * 0.85 + r2 * 0.54 + bead * 0.32) * wetScale;

                // Perturbed droplet normal for physical reflection refraction glint
                float3 dropN = normalize(normalWS + float3((r1 - r2) * 0.14, (bead - r1) * 0.10, 0.0));
                float3 reflDir = reflect(-viewDir, dropN);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if USE_CLUSTER_LIGHT_LOOP
                    half3 envRefl = GlossyEnvironmentReflection(reflDir, input.positionWS, lerp(0.08h, 0.32h, _GrimeAmount), 1.0h, screenUV);
                #else
                    half3 envRefl = GlossyEnvironmentReflection(reflDir, input.positionWS, lerp(0.08h, 0.32h, _GrimeAmount), 1.0h);
                #endif

                if (_CtccGlassTrace > .5 && distance(input.positionWS, _WorldSpaceCameraPos) < 9)
                {
                    half4 hit = TraceHospitalReflection(input.positionWS, dropN, viewDir, .9h - _GrimeAmount * .3h);
                    envRefl = lerp(envRefl, hit.rgb, hit.a * .62h * (1 - _GrimeAmount * .5h));
                }

                // Subtle grime & moisture condensation around sash corners
                float edgeX = abs(input.uv.x - 0.5) * 2.0;
                float edgeY = abs(input.uv.y - 0.5) * 2.0;
                float edgeMask = saturate(pow(max(edgeX, edgeY), 2.5)) * _GrimeAmount;

                // Moonlight grazing catch on sliding raindrops
                Light mainLight = GetMainLight();
                float3 H = normalize(mainLight.direction + viewDir);
                float dropSpec = pow(saturate(dot(dropN, H)), 64.0) * (0.28 + rain * 1.45);

                half3 glassCol = _BaseColor.rgb * (0.72 + edgeMask * 0.52) + envRefl * (0.18h + (half)fresnel * 0.58h);
                half3 glint = _SpecularColor.rgb * (rain * 0.62h + (half)fresnel * 0.32h) + mainLight.color * (half)dropSpec * 0.55h;
                half alpha = saturate(_BaseColor.a + (half)fresnel * 0.22h + (half)edgeMask * 0.26h + (half)rain * 0.18h);
                return half4(glassCol + glint, alpha);
            }
            ENDHLSL
        }
    }
}
