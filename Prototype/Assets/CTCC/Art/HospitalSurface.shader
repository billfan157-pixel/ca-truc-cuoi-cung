Shader "CTCC/HospitalSurface"
{
    Properties
    {
        _BaseMap("Albedo (sRGB)", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Range(0.0, 2.0)) = 0.50
        _MetallicGlossMap("Mask (R=Metal, G=AO, A=Smoothness)", 2D) = "white" {}
        _OcclusionStrength("AO Strength", Range(0.0, 1.0)) = 0.82
        _Smoothness("Smoothness Multiplier", Range(0.0, 1.5)) = 1.0
        _MacroStrength("World Macro Variation", Range(0.0, 0.55)) = 0.22
        _MacroScale("World Macro Frequency", Float) = 0.22
        _RisingDamp("Floor Rising-Damp Grime", Range(0.0, 0.65)) = 0.28
        _CeilingGrime("Ceiling Cornice Grime", Range(0.0, 0.50)) = 0.22
        _FloorWear("Floor Specular Wear Breakup", Range(0.0, 0.45)) = 0.0
        _MicroGrain("Near Micro-Grain Normal", Range(0.0, 0.30)) = 0.08
        _TileCells("Cement Tiles per UV Repeat", Float) = 0
        _DampTint("Damp/Grime Tint", Color) = (0.34, 0.37, 0.31, 1.0)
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
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BumpScale;
            half _OcclusionStrength;
            half _Smoothness;
            half _MacroStrength;
            float _MacroScale;
            half _RisingDamp;
            half _CeilingGrime;
            half _FloorWear;
            half _MicroGrain;
            float _TileCells;
            half4 _DampTint;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
            #endif

            TEXTURE2D(_BaseMap);          SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);          SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);

            float _CTCCLayerB;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
                half3 vertexSH : TEXCOORD4;
                float fogFactor : TEXCOORD5;
                float4 shadowCoord : TEXCOORD6;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = normInputs.normalWS;
                o.tangentWS = float4(normInputs.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.vertexSH = SampleSHVertex(normInputs.normalWS);
                o.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                o.shadowCoord = GetShadowCoord(posInputs);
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
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm2(float2 p)
            {
                return Noise2(p) * 0.64 + Noise2(p * 2.17 + float2(9.2, -5.4)) * 0.36;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 maskTex = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, input.uv);
                // Distance/grazing normal filtering on cement tiles prevents sub-pixel grout shimmer while moving
                half effBumpScale = _BumpScale;
                float tileCovMax = 0.0;
                if (_TileCells > 0.0)
                {
                    float2 tileGrad = fwidth(input.uv * _TileCells);
                    tileCovMax = max(tileGrad.x, tileGrad.y);
                    float groutMipFade = 1.0 - smoothstep(0.09, 0.38, tileCovMax);
                    effBumpScale *= (half)lerp(0.28, 1.0, groutMipFade);
                }
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), effBumpScale);

                float3 posWS = input.positionWS;
                float3 Ngeom = normalize(input.normalWS);
                float3 T = normalize(input.tangentWS.xyz);
                float3 B = normalize(cross(Ngeom, T) * input.tangentWS.w);
                float3x3 TBN = float3x3(T, B, Ngeom);

                // Tri-planar-like world projection coordinate (avoids vertical wall stretching!)
                float absNx = abs(Ngeom.x);
                float absNy = abs(Ngeom.y);
                float2 worldProj = absNy > 0.65 ? posWS.xz : (absNx > 0.65 ? posWS.zy : posWS.xy);

                // World-space macro breakup (5-12 m scale) eliminates visible tile repetition!
                float macro1 = Fbm2(worldProj * _MacroScale);
                float macro2 = Fbm2(worldProj * (_MacroScale * 2.65) + float2(4.7, -8.3));
                float macroCombined = macro1 * 0.65 + macro2 * 0.35;

                // Subtle cool-olive damp/patina shift + value modulation
                half macroDelta = (half)((macroCombined - 0.5) * _MacroStrength);
                half3 albedo = baseTex.rgb * _BaseColor.rgb * (1.0h + macroDelta);
                half patinaMask = saturate((0.46h - (half)macro1) * 2.2h) * _MacroStrength;
                albedo = lerp(albedo, albedo * _DampTint.rgb * 1.45h, patinaMask);

                // Vertical architectural grounding on walls (rising damp near y=0, shadow patina near ceiling y=3.6)
                float isWall = 1.0 - smoothstep(0.45, 0.72, absNy);
                float storeyY = posWS.y < -0.5 ? (posWS.y + 3.40) : frac(max(0.0, posWS.y) / 3.60) * 3.60;
                float dripWave = Noise2(float2(worldProj.x * 1.65, posWS.y * 0.35)) * 0.24;
                float risingDamp = (1.0 - smoothstep(0.02, 0.52 + dripWave, storeyY)) * isWall * _RisingDamp;
                float ceilGrime = smoothstep(3.12 - dripWave * 0.6, 3.58, storeyY) * isWall * _CeilingGrime;
                // Exterior multi-story rainwater streaks beneath floor slabs (y=3.6, 7.2, 10.6)
                float slabStreak = (1.0 - smoothstep(0.0, 0.42 + dripWave * 0.7, abs(storeyY - 3.55))) * isWall * _CeilingGrime * 0.75;
                half heightGrime = saturate((half)(risingDamp + ceilGrime + slabStreak));

                albedo = lerp(albedo, albedo * _DampTint.rgb, heightGrime * 0.78h);

                // Floor specular wear breakup: worn glossy terrazzo walkways vs dusty matte corners!
                float isFloor = smoothstep(0.65, 0.90, Ngeom.y);
                half smoothness = saturate(maskTex.a * _Smoothness);
                if (_TileCells > 0.0)
                {
                    // Restrained batch variation + selective world-space patina breakup (eliminates repetitive checkerboard
                    // rhythm and prevents grazing grout shimmer as joints approach subpixel density).
                    float2 tileUv = input.uv * _TileCells;
                    float paintBatch = Hash21(floor(tileUv) + float2(19.0, 11.0)) - 0.5;
                    half variation = (half)((1.0 - smoothstep(0.08, 0.42, tileCovMax)) * isFloor);
                    albedo *= 1.0h + (half)paintBatch * variation * 0.052h;
                    smoothness = saturate(smoothness + (half)paintBatch * variation * 0.060h * smoothstep(0.11h, 0.24h, maskTex.a));

                    // Selective world-space grout/wear rhythm breakup (broad swept paths vs dustier edges)
                    float tilePath = Fbm2(posWS.xz * 0.42 + float2(7.3, -3.1));
                    float groutMask = saturate((0.20 - (float)maskTex.a) * 6.0);
                    albedo *= (half)(1.0 + (tilePath - 0.5) * 0.075 * isFloor - groutMask * (0.5 - tilePath) * 0.06 * isFloor);
                }
                // Slight glossy film on damp wall streaks + mottled wear variation on floors
                smoothness = saturate(smoothness + (half)(risingDamp * 0.14) - (half)(ceilGrime * 0.10));
                if (_FloorWear > 0.001h)
                {
                    float wearNoise = Fbm2(posWS.xz * 0.34 + float2(-2.9, 6.1));
                    float trafficPolish = smoothstep(0.30, 0.74, wearNoise) * 2.0 - 1.0;
                    // Subtle damp sheen variation on R floors, gentle wax wear tracks on B floors
                    smoothness = saturate(smoothness + (half)(trafficPolish * _FloorWear * isFloor));
                    // Subtle darker dust buildup where smoothness drops
                    albedo *= lerp(1.0h, 0.89h, saturate((half)(-trafficPolish * _FloorWear * isFloor * 1.35)));
                }

                // Restrained grazing humid sheen on 2012 R corridors (reads wet-air humidity without blowing out under torch)
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);
                float ndotvGeom = saturate(dot(Ngeom, viewDirWS));
                float rDampLayer = 1.0 - saturate(_CTCCLayerB);
                float floorGrazing = pow(1.0 - ndotvGeom, 3.6) * isFloor * rDampLayer;
                smoothness = saturate(smoothness + (half)(floorGrazing * 0.055 * saturate(_FloorWear * 3.5 + 0.30)));
                // Pressed cement tiles remain fundamentally semi-matte even at grazing torch angles
                if (_TileCells > 0.0 && isFloor > 0.5)
                    smoothness = min(smoothness, 0.48h);

                // Normal-derived micro-cavity darkening (enhances grout joints, flaking plaster & bevel crevices cleanly!)
                float normalSteep = saturate(length(normalTS.xy) * 1.35);
                half microCavity = (half)lerp(1.0, 0.86, normalSteep * saturate(effBumpScale));

                // Close-range rotated dual-octave micro-grain (fine limewash/paint tooth without blocky square noise)
                float camDist = length(_WorldSpaceCameraPos - posWS);
                float microFade = saturate(1.0 - (camDist - 1.6) / 3.0) * _MicroGrain;
                if (microFade > 0.005)
                {
                    float2 gp = worldProj * 56.0;
                    float g0 = Noise2(gp);
                    float gx = Noise2(gp + float2(0.16, 0.0)) - g0;
                    float gy = Noise2(gp + float2(0.0, 0.16)) - g0;
                    // Rotated second octave breaks axis-aligned grid artifacts under close flashlight
                    float2 rotProj = float2(worldProj.x * 0.819 - worldProj.y * 0.574, worldProj.x * 0.574 + worldProj.y * 0.819);
                    float2 gp2 = rotProj * 154.0 + float2(5.3, -2.7);
                    float f0 = Noise2(gp2);
                    float fx = Noise2(gp2 + float2(0.22, 0.0)) - f0;
                    float fy = Noise2(gp2 + float2(0.0, 0.22)) - f0;
                    float nearBoost = saturate(1.0 - (camDist - 0.5) / 2.0);
                    normalTS.xy += half2(gx, gy) * (half)(microFade * 1.45) + half2(fx, fy) * (half)(microFade * nearBoost * 0.88);
                    normalTS = normalize(normalTS);
                }

                float3 finalN = normalize(mul(normalTS, TBN));

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo * lerp(1.0h, microCavity, 0.55h);
                surfaceData.metallic = saturate(maskTex.r);
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = normalTS;
                surfaceData.occlusion = lerp(1.0h, maskTex.g, _OcclusionStrength) * (1.0h - heightGrime * 0.28h) * microCavity;
                surfaceData.emission = half3(0.0h, 0.0h, 0.0h);
                surfaceData.alpha = 1.0h;

                InputData inputData = (InputData)0;
                inputData.positionWS = posWS;
                inputData.normalWS = finalN;
                inputData.viewDirectionWS = viewDirWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    inputData.shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    inputData.shadowCoord = TransformWorldToShadowCoord(posWS);
                #else
                    inputData.shadowCoord = float4(0, 0, 0, 0);
                #endif
                inputData.fogCoord = InitializeInputDataFog(float4(posWS, 1.0), input.fogFactor);
                inputData.bakedGI = SampleSHPixel(input.vertexSH, finalN);
                inputData.shadowMask = half4(1, 1, 1, 1);

                #if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
                    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
                #endif

                half4 col = UniversalFragmentPBR(inputData, surfaceData);
                col.rgb = MixFog(col.rgb, inputData.fogCoord);
                return col;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings VertShadow(Attributes input)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDir));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = posCS;
                return o;
            }
            half4 FragShadow(Varyings input) : SV_Target { return 0; }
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
            #pragma vertex VertDepth
            #pragma fragment FragDepth

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings VertDepth(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }
            half4 FragDepth(Varyings input) : SV_Target { return 0; }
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
}
