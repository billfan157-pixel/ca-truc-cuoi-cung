Shader "CTCC/ReceptionSilhouette"
{
    Properties
    {
        _BaseMap("Optional Alpha Mask (Hair Cards)", 2D) = "white" {}
        _Cutoff("Alpha Cutoff (0 = Solid, >0 = Hair Cards)", Range(0.0, 0.85)) = 0.0
        [Enum(UnityEngine.Rendering.CullMode)] _CullMode("Cull Mode", Float) = 2
        _CoreColor("Void Core Color", Color) = (0.004, 0.006, 0.008, 1.0)
        _WarmRimColor("Backlight Warm Rim", Color) = (0.86, 0.72, 0.48, 1.0)
        _CoolRimColor("Booth Spill Cool Rim", Color) = (0.54, 0.70, 0.66, 1.0)
        _BacklightPosWS("Backlight World Pos", Vector) = (-0.32, 2.02, -0.58, 0.0)
        _LampPosWS("Desk Lamp World Pos", Vector) = (1.56, 1.50, -3.94, 0.0)
        _RimPower("Rim Exponent", Range(1.0, 6.0)) = 3.85
        _WarmRimStrength("Warm Rim Strength", Range(0.0, 1.5)) = 0.24
        _CoolRimStrength("Cool Rim Strength", Range(0.0, 1.5)) = 0.14
        _EdgeFeather("Optical Edge Softness", Range(0.02, 0.65)) = 0.11
        _Presence("Presence Opacity", Range(0.0, 1.0)) = 1.0
        _Dissolve("Shadow Mist Dissolve", Range(0.0, 1.0)) = 0.0
        _CounterCutY("Counter Shadow Cut Y", Range(0.5, 1.4)) = 1.02
        _ReducedMotion("Reduced Motion", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-10"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half _Cutoff;
            half4 _CoreColor;
            half4 _WarmRimColor;
            half4 _CoolRimColor;
            float4 _BacklightPosWS;
            float4 _LampPosWS;
            half _RimPower;
            half _WarmRimStrength;
            half _CoolRimStrength;
            half _EdgeFeather;
            half _Presence;
            half _Dissolve;
            float _CounterCutY;
            half _ReducedMotion;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        ENDHLSL

        // Pass 1: Depth prepass ensures one cohesive human shadow shell with ZERO overlapping inner-limb X-ray!
        // In URP transparent DrawObjectsPass, SRPDefaultUnlit executes before UniversalForward.
        Pass
        {
            Name "SilhouetteDepthPrepass"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull [_CullMode]
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertPre
            #pragma fragment FragPre

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings VertPre(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 FragPre(Varyings input) : SV_Target
            {
                clip(_Presence * (1.0h - _Dissolve * 0.995h) - 0.01h);
                if (_Cutoff > 0.005h)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - max(0.14h, _Cutoff));
                return 0;
            }
            ENDHLSL
        }

        // Pass 2: Pure absorptive night-void silhouette sculpted solely by subtle backlit grazing rim
        // and organic 3D shadow-mist dissolution. Renders strictly BEFORE ReceptionGlazing (Queue 2990 < 3002).
        Pass
        {
            Name "SilhouetteForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_CullMode]
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            float Hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0, 0, 0));
                float n100 = Hash31(i + float3(1, 0, 0));
                float n010 = Hash31(i + float3(0, 1, 0));
                float n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1));
                float n101 = Hash31(i + float3(1, 0, 1));
                float n011 = Hash31(i + float3(0, 1, 1));
                float n111 = Hash31(i + float3(1, 1, 1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            float Fbm3(float3 p)
            {
                float v = 0.0;
                float a = 0.55;
                v += a * Noise3(p);
                p = p * 2.09 + float3(7.1, 13.7, 3.3);
                a *= 0.5;
                v += a * Noise3(p);
                p = p * 2.03 + float3(11.3, 5.9, 17.1);
                a *= 0.5;
                v += a * Noise3(p);
                return v;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half presence = saturate(_Presence);
                half dissolve = saturate(_Dissolve);
                clip(presence * (1.0h - dissolve * 0.995h) - 0.01h);

                half strandAlpha = 1.0h;
                bool isHairCards = _Cutoff > 0.005h;
                if (isHairCards)
                {
                    half texA = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a;
                    clip(texA - _Cutoff);
                    strandAlpha = saturate((texA - _Cutoff) / max(0.05h, 1.0h - _Cutoff) * 2.85h);
                }

                half3 N = normalize(input.normalWS);
                half3 V = normalize((half3)(_WorldSpaceCameraPos - input.positionWS));
                if (dot(N, V) < 0.0h) N = -N;
                half ndotv = saturate(dot(N, V));

                // Tight, glass-diffused solid human contour (keep full dense hair silhouette at grazing angles!)
                half feather = lerp(_EdgeFeather, 0.52h, dissolve);
                half contourSoft = isHairCards
                    ? strandAlpha
                    : smoothstep(0.0h, feather, ndotv);

                // Subtle nocturnal shadow-mist drift for organic dissolution (zero flicker in ReducedMotion)
                float drift = (_ReducedMotion > 0.5h) ? 0.0 : (_Time.y * 0.22);
                float wisp = Fbm3(input.positionWS * 3.1 + float3(0.0, -drift, drift * 0.45));

                // Strictly directional, whisper-thin rim: catches shoulders/collar & top crown, cloaks head/ears in shadow!
                half3 toBack = normalize((half3)(_BacklightPosWS.xyz - input.positionWS));
                half3 toLamp = normalize((half3)(_LampPosWS.xyz - input.positionWS));
                half aboveCounter = smoothstep(_CounterCutY - 0.14, _CounterCutY + 0.16, input.positionWS.y);
                half headShroud = lerp(1.0h, 0.44h, smoothstep(1.56, 1.72, input.positionWS.y));
                half crownTop = smoothstep(1.66, 1.84, input.positionWS.y) * saturate(N.y * 0.85h + 0.15h);

                half rimBand = pow(1.0h - ndotv, _RimPower) * smoothstep(0.04h, 0.24h, ndotv);
                half backSide = saturate(dot(N, toBack) * 0.72h + 0.12h);
                half lampSide = saturate(dot(N, toLamp) * 0.78h + 0.06h) * aboveCounter;

                half rimFade = saturate(1.0h - dissolve * 1.40h) * (0.92h + 0.08h * (half)wisp);
                half3 warmRim = _WarmRimColor.rgb * (_WarmRimStrength * rimBand * lampSide * headShroud);
                half3 coolRim = _CoolRimColor.rgb * (_CoolRimStrength * rimBand * (0.68h * backSide * headShroud + 0.55h * crownTop));
                half3 finalCol = _CoreColor.rgb + (warmRim + coolRim) * rimFade;

                // Organic dissolution: lower torso & edges peel into mist first; dark shoulders/head afterimage fades last
                half dissolveMask;
                if (_ReducedMotion > 0.5h)
                {
                    dissolveMask = 1.0h - dissolve;
                }
                else
                {
                    half headAnchor = smoothstep(1.22, 1.80, input.positionWS.y) * 0.26h;
                    half coreDensity = ndotv * 0.40h + (half)wisp * 0.52h + headAnchor;
                    half cut = dissolve * 1.24h;
                    dissolveMask = smoothstep(cut - 0.26h, cut + 0.12h, coreDensity) * (1.0h - smoothstep(0.84h, 1.0h, dissolve));
                }

                // Pitch-dark, light-absorbing solid silhouette core (never a pale translucent hologram!)
                half coreAlpha = isHairCards
                    ? 0.97h
                    : lerp(0.94h, 0.99h, ndotv) * (0.68h + 0.32h * aboveCounter);
                half outAlpha = saturate(presence * contourSoft * dissolveMask * coreAlpha);
                clip(outAlpha - 0.008h);

                finalCol = MixFog(finalCol, input.fogFactor);
                return half4(finalCol, outAlpha);
            }
            ENDHLSL
        }
    }
}
