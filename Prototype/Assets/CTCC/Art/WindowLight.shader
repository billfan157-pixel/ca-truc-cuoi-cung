Shader "CTCC/Window Light"
{
    Properties
    {
        _Tint("Air scatter", Color) = (0.42, 0.58, 0.68, 0.13)
        _MoteStrength("Dust Mote Shimmer", Range(0, 1)) = 0.45
        [Toggle(_CTCC_ROUND_BEAM)] _RoundBeam("Rounded Cone", Float) = 0
        [HideInInspector] _ConeTop("Cone Top (World)", Vector) = (0,0,0,0)
        [HideInInspector] _ConeBottom("Cone Bottom (World)", Vector) = (0,0,0,0)
        [HideInInspector] _Cull("Cull Mode", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+6" }
        Pass
        {
            Cull [_Cull]
            ZWrite Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _CTCC_ROUND_BEAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _MoteStrength;
                float4 _ConeTop;
                float4 _ConeBottom;
            CBUFFER_END
            float _CTCCReduceWeatherMotion;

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
                float eyeDepth : TEXCOORD1;
                float3 posWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                output.positionCS = position.positionCS;
                output.uv = input.uv;
                output.eyeDepth = -position.positionVS.z;
                output.posWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float solidDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float3 towardEye = GetWorldSpaceNormalizeViewDir(input.posWS);
                half edges = pow(saturate(sin(input.uv.x * PI)), 2.2);
                #if defined(_CTCC_ROUND_BEAM)
                float3 axis = lerp(_ConeTop.xyz, _ConeBottom.xyz, input.uv.y);
                float3 coneDir = SafeNormalize(_ConeBottom.xyz - _ConeTop.xyz);
                float3 radialVec = input.posWS - axis;
                radialVec -= coneDir * dot(radialVec, coneDir);
                float3 radial = SafeNormalize(radialVec);
                edges = pow(max(0.0, smoothstep(0.14, 0.88, abs(dot(radial, towardEye)))), 1.85);
                #else
                // Grazing-angle fade prevents hard glowing slivers on crossed window shaft planes
                float3 nWS = SafeNormalize(input.normalWS);
                edges *= pow(max(0.0, smoothstep(0.14, 0.66, abs(dot(nWS, towardEye)))), 1.35);
                #endif
                half decay = pow(max(0.0, 1.0 - smoothstep(0.02, 0.96, input.uv.y)), 1.55) * smoothstep(0.01, 0.18, input.uv.y);
                half proximity = smoothstep(0.28, 1.05, input.eyeDepth) * saturate((solidDepth - input.eyeDepth) / 0.65);
                // Multi-frequency drifting dust-mist bands inside volumetric light beams (respects Reduced Motion!)
                float t = _Time.y * (1.0 - saturate(_CTCCReduceWeatherMotion));
                float drift1 = sin(input.posWS.x * 3.6 + input.posWS.y * 2.2 + t * 0.26) * 0.5 + 0.5;
                float drift2 = sin(input.posWS.z * 4.4 - input.posWS.y * 2.9 - t * 0.19) * 0.5 + 0.5;
                float drift3 = sin((input.posWS.x - input.posWS.z) * 7.2 + input.posWS.y * 4.1 + t * 0.34) * 0.5 + 0.5;
                float cloud = drift1 * 0.48 + drift2 * 0.34 + drift3 * 0.18;
                half mist = lerp(1.0, 0.62 + 0.72 * cloud, _MoteStrength);
                return half4(_Tint.rgb, _Tint.a * edges * decay * proximity * mist);
            }
            ENDHLSL
        }
    }
}
