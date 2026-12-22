Shader "CTCC/Layered Wear"
{
    Properties
    {
        [NoScaleOffset] Base_Map("Pigment and coverage", 2D) = "white" {}
        [NoScaleOffset] Normal_Map("Relief", 2D) = "bump" {}
        [NoScaleOffset] _Finish("Metal, AO, height, smoothness", 2D) = "white" {}
        Normal_Blend("Normal opacity", Range(0,1)) = .82
        _Pigment("Pigment opacity", Range(0,1)) = .85
        _ParallaxDepth("Height relief parallax", Range(0,0.03)) = .012
        [HideInInspector] _DrawOrder("Draw order", Float) = 0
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
            TEXTURE2D(Base_Map); SAMPLER(samplerBase_Map);
            TEXTURE2D(Normal_Map);
            TEXTURE2D(_Finish);
            CBUFFER_START(UnityPerMaterial)
                half Normal_Blend;
                half _Pigment;
                half _ParallaxDepth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float mirror : TEXCOORD0;
                float instanceSeed : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct DBufferOut { half4 color : SV_Target0; half4 normal : SV_Target1; half4 maos : SV_Target2; };

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                float3 pivot = TransformObjectToWorld(float3(0,0,0));
                float h = frac(dot(pivot, float3(.7549,.5698,.3682)));
                o.mirror = step(.5, h);
                o.instanceSeed = frac(dot(pivot, float3(.3173,.8419,.1927)));
                return o;
            }

            DBufferOut Frag(Varyings i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float depth = LoadSceneDepth(uint2(i.positionCS.xy));
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, depth);
                #endif
                float3 ws = ComputeWorldSpacePosition(i.positionCS.xy / _ScaledScreenParams.xy, depth, UNITY_MATRIX_I_VP);
                float3 ds = TransformWorldToObject(ws);
                clip(.5 - Max3(abs(ds.x),abs(ds.y),abs(ds.z)));
                half4x4 frame = UNITY_ACCESS_INSTANCED_PROP(Decal, _NormalToWorld);
                float2 uv = (ds.xz + .5) * frame[3].xy + frame[3].zw;
                // Mirror across horizontal axis only so gravity drips always flow downward
                uv.x = lerp(uv.x, 1 - uv.x, i.mirror);

                // Close-range height-driven parallax offset gives peeling paint lips & exposed brick real 3D recess depth!
                float camDist = length(_WorldSpaceCameraPos - ws);
                float3 viewWS = normalize(_WorldSpaceCameraPos - ws);
                float3x3 fMat = (float3x3)frame;
                float3 viewTS = mul(viewWS, fMat);
                half4 finish0 = SAMPLE_TEXTURE2D(_Finish, samplerBase_Map, uv);
                float parallaxFade = saturate(1.0 - (camDist - 2.2) / 5.0);
                float2 pOff = (viewTS.xy / max(0.35, abs(viewTS.z) + 0.25)) * ((finish0.b - 0.5) * (float)_ParallaxDepth * parallaxFade);
                pOff.x *= 1.0 - 2.0 * i.mirror;
                float2 puv = saturate(uv - pOff);

                half4 pigment = SAMPLE_TEXTURE2D(Base_Map, samplerBase_Map, puv);
                half4 finish = SAMPLE_TEXTURE2D(_Finish, samplerBase_Map, puv);
                half3 slope = UnpackNormal(SAMPLE_TEXTURE2D(Normal_Map, samplerBase_Map, puv));
                slope.x *= 1 - 2*i.mirror;
                half3 normal = normalize(mul((half3x3)frame, slope));
                half3 axis = half3(frame[0].z, frame[1].z, frame[2].z);
                half3 receiver = LoadSceneNormals(uint2(i.positionCS.xy));
                half facing = dot(axis, receiver);
                half fade = saturate(frame[0][3]) * smoothstep(.18h, .70h, facing);

                // Subtle per-instance edge variation so repeated wear decals never read as identical stamps
                float edgeBreak = 0.90 + 0.20 * Hash21(floor(ws.xz * 7.5 + ws.y * 5.2) + i.instanceSeed * 19.0);
                half cover = saturate(pigment.a * fade * (half)lerp(1.0, edgeBreak, 1.0 - pigment.a));

                // Architectural seam respect on vertical wall decals: taper slightly across hard dado cap y=1.15m
                float storeyY = ws.y < -0.5 ? (ws.y + 3.40) : (ws.y - floor(max(0.0, ws.y + 0.06) / 4.0) * 4.0);
                float isWallDecal = 1.0 - smoothstep(0.45, 0.72, abs(axis.y));
                float dadoNotch = 1.0 - (1.0 - smoothstep(0.008, 0.032, abs(storeyY - 1.152))) * isWallDecal * 0.45;
                cover *= (half)dadoNotch;

                // Height-driven lip highlight & recessed spall crevice AO (Brookhaven chipped-paint pop!)
                half lipCrest = saturate((finish.b - 0.55h) * 3.8h);
                half deepRecess = saturate((0.46h - finish.b) * 3.2h);
                half3 colMod = pigment.rgb * (1.0h + lipCrest * 0.12h - deepRecess * 0.14h);
                half aoOut = saturate(finish.g * (1.0h - deepRecess * 0.24h));

                // Give wet/oily films their own roughness weight without painting over the substrate.
                half film = smoothstep(.48h, .80h, finish.a);
                half raised = saturate(abs(finish.b - .5h) * 2.4h);
                DBufferOut o;
                o.color = half4(colMod, cover * _Pigment * (1.0h - .32h * film));
                o.normal = half4(normal * .5h + .5h, saturate(cover * Normal_Blend * (.60h + .40h * raised)));
                o.maos = half4(finish.r, aoOut, finish.a, saturate(cover * (.86h + .68h * film)));
                return o;
            }
            ENDHLSL
        }
    }
}
