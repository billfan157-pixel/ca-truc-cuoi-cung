Shader "CTCC/InspectPaperRaking"
{
    Properties
    {
        _BaseMap("Paper Albedo", 2D) = "white" {}
        _BaseColor("Base Tint", Color) = (0.84, 0.83, 0.80, 1)
        _IndentNormalMap("Indentation Normal", 2D) = "bump" {}
        _IndentMaskMap("Indentation Groove Mask", 2D) = "black" {}
        [Normal] _PaperFiber("Fine paper tooth", 2D) = "bump" {}
        _IndentScale("Indentation Relief Scale", Range(0, 3)) = 1.65
        _RakingReveal("Raking Grazing Reveal", Range(0, 1)) = 0
        _LightDirWS("Key Light Dir WS", Vector) = (0.45, 0.50, -0.74, 0)
        _LightColor("Key Light Color", Color) = (1.0, 0.95, 0.87, 1)
        _RimDirWS("Rim Light Dir WS", Vector) = (-0.52, -0.20, 0.83, 0)
        _RimColor("Rim Light Color", Color) = (0.72, 0.84, 0.90, 1)
        _Cull("Cull Mode", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_IndentNormalMap);
            SAMPLER(sampler_IndentNormalMap);
            TEXTURE2D(_IndentMaskMap);
            SAMPLER(sampler_IndentMaskMap);
            TEXTURE2D(_PaperFiber);
            SAMPLER(sampler_PaperFiber);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _IndentScale;
                half _RakingReveal;
                float4 _LightDirWS;
                half4 _LightColor;
                float4 _RimDirWS;
                half4 _RimColor;
            CBUFFER_END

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
                float3 posWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 tangentWS : TEXCOORD3;
                float3 bitangentWS : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS);
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = pos.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.posWS = pos.positionWS;
                output.normalWS = nrm.normalWS;
                output.tangentWS = nrm.tangentWS;
                output.bitangentWS = nrm.bitangentWS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half indentMask = SAMPLE_TEXTURE2D(_IndentMaskMap, sampler_IndentMaskMap, input.uv).r;

                // Blend indentation normal strength from subtle paper tooth when flat to crisp ballpoint relief at raking angle.
                half effectiveScale = lerp(0.20h, _IndentScale, saturate(_RakingReveal));
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_IndentNormalMap, sampler_IndentNormalMap, input.uv), effectiveScale);
                float3x3 tbn = float3x3(normalize(input.tangentWS), normalize(input.bitangentWS), normalize(input.normalWS));
                float3 N = normalize(mul(normalTS, tbn));
                // Dual-frequency fine cellulose paper tooth so close-up inspection (< 0.4m) reveals real woven rag paper!
                half3 fiber1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_PaperFiber, sampler_PaperFiber, input.uv * 2.4h), 0.18h);
                half3 fiber2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_PaperFiber, sampler_PaperFiber, input.uv * 7.2h + float2(0.37, 0.61)), 0.09h);
                half3 fiber = normalize(fiber1 + half3(fiber2.xy, 0.0h));
                float3 fiberN = normalize(mul(normalize(normalTS + half3(fiber.xy, 0)), tbn));
                float3 flatN = normalize(input.normalWS);

                float3 V = normalize(GetWorldSpaceViewDir(input.posWS));
                float3 Lkey = normalize(_LightDirWS.xyz);
                float3 Lrim = normalize(_RimDirWS.xyz);

                // Calibrated key + soft rim + gentle ambient keeping paper typography crisp in dark R with zero washout!
                half ndlKey = saturate(dot(N, Lkey));
                half flatNdl = saturate(dot(flatN, Lkey));
                half ndlRim = saturate(dot(fiberN, Lrim));
                half ndlPaper = saturate(dot(fiberN, Lkey));

                // Subtle ink specular contrast: dark ballpoint ink catches slight grazing sheen while bare paper stays matte
                half paperLuma = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
                half inkMask = saturate((0.52h - paperLuma) * 2.8h);

                // Grazing raking specular catch + directional groove shadow along depressed pen strokes
                float3 H = normalize(Lkey + V);
                half ndh = saturate(dot(N, H));
                half flatNdh = saturate(dot(flatN, H));
                half grazingDelta = saturate((ndh - flatNdh) * 7.4h + abs(ndlKey - flatNdl) * 4.4h);
                half grooveShadow = saturate((flatNdl - ndlKey) * 5.2h) * indentMask;
                half grooveRimSpec = pow(ndh, 28.0h) * indentMask * (0.52h + 1.55h * _RakingReveal);
                half inkSpec = pow(saturate(dot(fiberN, H)), 32.0h) * inkMask * 0.09h;

                half3 ambient = half3(0.50h, 0.49h, 0.46h);
                half3 diffuse = ambient + _LightColor.rgb * (ndlPaper * 0.62h) + _RimColor.rgb * (ndlRim * 0.22h);
                half3 lit = albedo * diffuse + _LightColor.rgb * inkSpec;

                // Under grazing light, ballpoint indentation troughs darken crisply while pressed ridge edges catch warm light!
                half reveal = saturate(_RakingReveal);
                half troughDarken = indentMask * reveal * (0.40h + 0.28h * grooveShadow);
                lit *= (1.0h - troughDarken);
                lit += _LightColor.rgb * (grooveRimSpec * 0.38h + grazingDelta * indentMask * reveal * 0.34h);

                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct DepthAttributes { float3 positionOS : POSITION; };
            struct DepthVaryings { float4 positionCS : SV_POSITION; };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                return output;
            }

            half DepthFrag(DepthVaryings input) : SV_TARGET { return input.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertDN
            #pragma fragment FragDN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings VertDN(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }
            half4 FragDN(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
