Shader "CTCC/TarnishedMirror"
{
    Properties
    {
        _SilverTint("Aged Silver Glass Tint", Color) = (0.74, 0.80, 0.77, 1.0)
        _TarnishColor("Desilvered Edge Patina", Color) = (0.11, 0.13, 0.11, 1.0)
        _TarnishAmount("Edge Tarnish / Foxing", Range(0.0, 1.0)) = 0.58
        _FogMist("Condensation Mist", Range(0.0, 1.0)) = 0.24
        _ReflectionBoost("Reflection Intensity", Range(0.5, 2.5)) = 1.38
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
            half4 _SilverTint;
            half4 _TarnishColor;
            half _TarnishAmount;
            half _FogMist;
            half _ReflectionBoost;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half3 vertexSH : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                o.vertexSH = SampleSHVertex(o.normalWS);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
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
                return lerp(
                    lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                    lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x),
                    f.y
                );
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float2 uv = input.uv;

                // Subtle vintage glass undulation + aged silver edge oxidation (black/brown desilvering spots)
                float n1 = Noise2(uv * 9.5 + 2.3);
                float n2 = Noise2(uv * 24.0 - 4.1);
                float n3 = Noise2(uv * 48.0 + 7.7);
                float foxingNoise = n1 * 0.55 + n2 * 0.30 + n3 * 0.15;

                float edgeDist = max(abs(uv.x - 0.5) * 2.0, abs(uv.y - 0.5) * 2.0);
                float bottomMoisture = smoothstep(0.45, 0.0, uv.y) * 0.25;
                float tarnish = smoothstep(0.54, 0.96, edgeDist + (foxingNoise - 0.5) * 0.42 + bottomMoisture) * _TarnishAmount;
                float speckles = smoothstep(0.76, 0.90, n3 * 0.6 + n2 * 0.4) * smoothstep(0.35, 0.85, edgeDist) * _TarnishAmount;
                tarnish = saturate(tarnish + speckles * 0.65);

                // Subtle wipe-smudge & humidity haze in lower half
                float mist = saturate((n1 * 0.6 + n2 * 0.4 - 0.25) * _FogMist * (0.65 + 0.55 * (1.0 - uv.y)));

                float3 wavyN = normalize(N + float3(0.0, (n1 - 0.5) * 0.018, (n2 - 0.5) * 0.018));
                float3 R = reflect(-V, wavyN);
                half roughness = saturate(0.035h + (half)mist * 0.34h + (half)tarnish * 0.62h);

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if USE_CLUSTER_LIGHT_LOOP
                    half3 envRefl = GlossyEnvironmentReflection(R, input.positionWS, roughness, 1.0h, screenUV);
                #else
                    half3 envRefl = GlossyEnvironmentReflection(R, input.positionWS, roughness, 1.0h);
                #endif

                // Ensure subtle room bounce is visible even in dark R ward so mirror never collapses to pure void black
                half3 shBounce = SampleSHPixel(input.vertexSH, N);
                half3 mirrorCol = (envRefl * _ReflectionBoost + shBounce * 0.32h + half3(0.022, 0.032, 0.036)) * _SilverTint.rgb;

                // Specular catch from flashlight, ward tubes, and moonlight
                half3 directSpec = half3(0.0h, 0.0h, 0.0h);
                Light mainLight = GetMainLight();
                float3 Hm = normalize(mainLight.direction + V);
                directSpec += mainLight.color * pow(saturate(dot(wavyN, Hm)), lerp(140.0, 22.0, roughness)) * 0.35h;

                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light l = GetAdditionalLight(lightIndex, input.positionWS);
                        float atten = l.distanceAttenuation * l.shadowAttenuation;
                        float3 H = normalize(l.direction + V);
                        float sp = pow(saturate(dot(wavyN, H)), lerp(128.0, 18.0, roughness));
                        directSpec += l.color * (sp * atten * 0.65h);
                    LIGHT_LOOP_END
                #endif

                half ndv = saturate(dot(wavyN, V));
                half fresnel = 0.22h + 0.78h * pow(1.0h - ndv, 3.0h);
                half3 cleanSurface = mirrorCol * lerp(0.76h, 1.15h, fresnel) + directSpec * (1.0h - (half)tarnish * 0.75h);
                half3 mistTint = (shBounce * 0.55h + half3(0.10, 0.14, 0.13)) * (half)mist;
                half3 finalCol = lerp(cleanSurface + mistTint * 0.45h, _TarnishColor.rgb * (shBounce + 0.12h), (half)tarnish);

                finalCol = MixFog(finalCol, input.fogFactor);
                return half4(finalCol, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertD
            #pragma fragment FragD
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings VertD(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half4 FragD(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertDN
            #pragma fragment FragDN
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings VertDN(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 FragDN(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0.0h); }
            ENDHLSL
        }
    }
}
