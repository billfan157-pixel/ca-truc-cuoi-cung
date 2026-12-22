Shader "CTCC/Dressing Decal"
{
    Properties
    {
        _Atlas("Packed dressing atlas", 2D) = "white" {}
        _Tint("Tint", Color) = (1,1,1,1)
        _Cell("Mask cell", Float) = 0
        _Smoothness("Smoothness", Range(0,1)) = .4
        [HideInInspector] _DrawOrder("Draw order", Float) = 1
        [HideInInspector] _DecalMeshBiasType("Bias", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "DBufferProjector"
            Tags { "LightMode"="DBufferProjector" }
            Cull Front
            ZTest Greater
            ZWrite Off
            Blend 0 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            Blend 1 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            Blend 2 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            UNITY_INSTANCING_BUFFER_START(Decal)
                UNITY_DEFINE_INSTANCED_PROP(half4x4, _NormalToWorld)
            UNITY_INSTANCING_BUFFER_END(Decal)
            TEXTURE2D(_Atlas);
            SAMPLER(sampler_Atlas);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Cell;
                half _Smoothness;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct DBufferOut { half4 albedo : SV_Target0; half4 normal : SV_Target1; half4 maos : SV_Target2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                return o;
            }

            DBufferOut Frag(Varyings i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 screenUV = i.positionCS.xy / _ScaledScreenParams.xy;
                float depth = LoadSceneDepth(uint2(i.positionCS.xy));
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, depth);
                #endif
                float3 ws = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
                float3 ds = TransformWorldToObject(ws);
                clip(.5 - Max3(abs(ds.x), abs(ds.y), abs(ds.z)));
                float2 uv = ds.xz + .5;
                float cell = _Cell > 3.5 ? 1 : _Cell;
                float2 packedUV = (float2(cell, 3) + .036 + .928 * uv) * .25;
                half4 relief = SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, packedUV);
                half4x4 frame = UNITY_ACCESS_INSTANCED_PROP(Decal, _NormalToWorld);
                half mask = relief.a;
                if (_Cell > 3.5)
                {
                    float edge = max(abs(ds.x), abs(ds.z)) + (relief.b - .79) * .038;
                    mask = smoothstep(.41, .46, edge) * (1 - smoothstep(.46, .5, edge));
                }
                half3 axis = half3(frame[0].z, frame[1].z, frame[2].z);
                half3 receiver = LoadSceneNormals(uint2(i.positionCS.xy));
                half angleFade = smoothstep(.18h, .70h, dot(axis, receiver));
                half alpha = mask * saturate(frame[0][3]) * angleFade * _Tint.a;
                half3 worldNormal = normalize(mul((half3x3)frame, half3((relief.rg - .5) * 1.7, 1)));
                DBufferOut o;
                o.albedo = half4(_Tint.rgb * relief.b, alpha);
                o.normal = half4(worldNormal * .5 + .5, alpha);
                o.maos = half4(0, 1, _Smoothness, alpha);
                return o;
            }
            ENDHLSL
        }
    }
}
