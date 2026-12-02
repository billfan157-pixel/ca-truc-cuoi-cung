Shader "CTCC/ReceptionGlazing"
{
    Properties
    {
        _Tint("Transmission tint", Color) = (0.28, 0.39, 0.35, 0.05)
        _EdgeSoil("Local cleaning residue", Range(0,1)) = 0.15
        _BroadGlint("Soft reflected light", Range(0,1)) = 0.24
        _ReflectionStrength("Probe reflection strength", Range(0,2)) = 0.78
        _DustRoughness("Dust roughness", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+2" }
        Pass
        {
            Name "Reception Glass"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _EdgeSoil;
                half _BroadGlint;
                half _ReflectionStrength;
                half _DustRoughness;
            CBUFFER_END

            // Driven cleanly by AnchorCinematicDirector during AN01 transitions (0 = native material state!)
            float _CtccGlassOverrideWeight;
            float _CtccGlassSoilTarget;
            float _CtccGlassDustTarget;
            float _CtccGlassFrost;
            float _CtccGlassHandprint;
            float _CtccGlassHandSlide;
            float _CtccGlassMist;
            float _CtccGlassRefractionOn;
            TEXTURE2D(_CtccGlassHandprintTex);
            SAMPLER(sampler_CtccGlassHandprintTex);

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
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int k = 0; k < 3; k++)
                {
                    v += a * Noise2(p);
                    p = p * 2.07 + float2(13.1, 7.7);
                    a *= 0.5;
                }
                return v;
            }

            half3 SampleFrostedScene(float2 screenUV, float blurRadius, float2 refractOffset)
            {
                // 9-tap circular Poisson kernel for smooth real optical frosted glass blur
                static const float2 kOffsets[8] = {
                    float2( 1.00,  0.00), float2(-1.00,  0.00),
                    float2( 0.00,  1.00), float2( 0.00, -1.00),
                    float2( 0.71,  0.71), float2(-0.71,  0.71),
                    float2( 0.71, -0.71), float2(-0.71, -0.71)
                };
                float2 aspect = float2(_ScreenParams.y / max(1.0, _ScreenParams.x), 1.0);
                float2 baseUv = clamp(screenUV + refractOffset, float2(0.002, 0.002), float2(0.998, 0.998));
                half3 acc = SampleSceneColor(baseUv) * 0.24h;
                [unroll]
                for (int i = 0; i < 8; i++)
                {
                    float ring = (i < 4) ? 0.58 : 1.0;
                    float2 suv = clamp(baseUv + kOffsets[i] * aspect * (blurRadius * ring), float2(0.002, 0.002), float2(0.998, 0.998));
                    acc += SampleSceneColor(suv) * 0.095h;
                }
                return acc;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - input.positionWS);
                half3 N = normalize(input.normalWS);
                if (dot(N, V) < 0.0) N = -N;

                float2 pane = input.positionWS.zy; // pane.x = world Z (-4.5..-2.0), pane.y = world Y (1.18..2.22)
                float wave1 = sin(pane.x * 11.0 + pane.y * 4.5) * 0.008;
                float wave2 = (Fbm(pane * 4.5) - 0.5) * 0.022;
                half3 Nw = normalize(N + half3(0.0, wave1 + wave2, wave2 * 0.8));

                half ndotv = saturate(dot(Nw, V));
                half fresnel = pow(1.0 - ndotv, 3.6);
                half schlick = 0.04 + 0.96 * fresnel;

                float2 wipeCenter = (pane - float2(-3.24, 1.48)) * float2(0.75, 1.45);
                float wipe = 0.5 + 0.5 * sin(length(wipeCenter) * 72.0 + 0.45 * sin(pane.x * 24.0));
                float fineDust = Fbm(pane * 6.5);
                float microBeads = Fbm(pane * 38.0);
                float dripNoise = Fbm(float2(pane.x * 30.0, pane.y * 2.2));

                float sillSoil = exp(-(pane.y - 1.38) * (pane.y - 1.38) * 18.0);
                float topSoil = exp(-(pane.y - 2.20) * (pane.y - 2.20) * 32.0);
                float mullionDist = min(min(abs(pane.x + 3.66), abs(pane.x + 2.82)), min(abs(pane.x + 4.46), abs(pane.x + 2.02)));
                float mullionSoil = exp(-mullionDist * 14.0);
                float streaks = smoothstep(0.56, 0.85, dripNoise) * 0.46;

                half overrideW = saturate((half)_CtccGlassOverrideWeight);
                half effEdgeSoil = lerp(_EdgeSoil, (half)_CtccGlassSoilTarget, overrideW);
                half effDustRough = lerp(_DustRoughness, (half)_CtccGlassDustTarget, overrideW);

                half deposits = saturate(0.48 * sillSoil + 0.34 * topSoil + 0.44 * mullionSoil +
                                         0.26 * fineDust + 0.16 * wipe * sillSoil + streaks * effEdgeSoil);

                half3 R = reflect(-V, Nw);
                half mip = saturate(0.06 + deposits * effDustRough * 0.72) * 5.0;
                half4 encodedIrradiance = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, R, mip);
                half3 envRefl = DecodeHDREnvironment(encodedIrradiance, unity_SpecCube0_HDR);

                half3 L_overhead = normalize(half3(0.45, 0.82, -0.35));
                half3 H = normalize(L_overhead + V);
                half specSharp = pow(saturate(dot(Nw, H)), lerp(96.0, 20.0, deposits * effEdgeSoil));
                half3 glintCol = half3(0.84, 0.90, 0.85) * (_BroadGlint * (0.14 + specSharp * 0.65));

                // Warm 3200K desk-lamp backlit scatter through dusty/condensation glass (frames Lan in Act 1 Shot 3!)
                float lampDist = length(pane - float2(-3.88, 1.52));
                half lampScatter = (half)(exp(-lampDist * lampDist * 2.4) * (0.18 + deposits * 0.36));
                glintCol += half3(1.0, 0.78, 0.44) * lampScatter;

                half3 dustColor = half3(0.24, 0.28, 0.26) * (0.65 + 0.55 * fineDust);
                half3 glassColor = _Tint.rgb + envRefl * (_ReflectionStrength * (0.16 + schlick * 0.95)) + glintCol;
                half3 finalRgb = lerp(glassColor, dustColor + envRefl * 0.18 + half3(1.0, 0.78, 0.44) * lampScatter * 0.50h, saturate(effEdgeSoil * deposits * 0.55));
                half opacity = saturate(_Tint.a + schlick * 0.26 + effEdgeSoil * deposits * 0.44 + specSharp * 0.10);

                // =========================================================================
                // AAA OPTICAL FROSTED REFRACTION + 3D HAND CONTACT CLEARING + LAN RAIN MIST
                // =========================================================================
                half frostDrive = saturate((half)_CtccGlassFrost);
                half handDrive = saturate((half)_CtccGlassHandprint);
                half mistDrive = saturate((half)_CtccGlassMist);

                if (frostDrive > 0.001h || handDrive > 0.001h || mistDrive > 0.001h)
                {
                    float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    // Tight life-size contact zone aligned 1:1 with 3D CTCC_PROP_An01GlassHand at Z=-3.24, Y=1.74 -> slides down 0.12m!
                    float slideMeters = saturate(_CtccGlassHandSlide) * 0.12;
                    float2 handCenter = float2(-3.24, 1.74 - slideMeters);
                    float2 handUv = (pane - (handCenter - float2(0.18, 0.18))) / 0.36;
                    half inHand = (half)(step(0.0, handUv.x) * step(handUv.x, 1.0) * step(0.0, handUv.y) * step(handUv.y, 1.0));

                    // Wide pane condensation & vertical drip trails across entire center glass window
                    float2 paneUv = float2((pane.x - (-3.68)) / 0.88, (pane.y - 1.38) / 0.86);
                    half inPane = (half)(step(0.0, paneUv.x) * step(paneUv.x, 1.0) * step(0.0, paneUv.y) * step(paneUv.y, 1.0));

                    half4 paneTex = SAMPLE_TEXTURE2D(_CtccGlassHandprintTex, sampler_CtccGlassHandprintTex, saturate(paneUv));
                    half4 handTex = SAMPLE_TEXTURE2D(_CtccGlassHandprintTex, sampler_CtccGlassHandprintTex, saturate(handUv));

                    // 5 distinct vertical gravity water-drip streams flowing straight down from the 5 3D fingertips!
                    // Matches 3D finger world Z offsets around -3.24: pinky(-0.053), ring(-0.024), middle(+0.010), index(+0.043), thumb(+0.083)
                    float dripTrack = 0.0;
                    static const float kFingerZ[5] = { -0.053, -0.024, 0.010, 0.043, 0.083 };
                    static const float kFingerTopY[5] = { 0.081, 0.106, 0.115, 0.100, 0.022 };
                    [unroll]
                    for (int fi = 0; fi < 5; fi++)
                    {
                        float fz = -3.24 + kFingerZ[fi] + sin(pane.y * 26.0 + fi * 1.9) * 0.0022;
                        float dz = abs(pane.x - fz);
                        float tipStartY = 1.74 + kFingerTopY[fi];
                        float tipNowY = handCenter.y + kFingerTopY[fi];
                        // Wet drip trail extends below starting fingertip downward with meandering bead thickness!
                        float yBelowStart = step(pane.y, tipStartY + 0.008) * smoothstep(tipNowY - 0.24 - slideMeters * 1.2, tipNowY - 0.02, pane.y);
                        float dragCut = step(pane.y, tipStartY + 0.004) * step(tipNowY - 0.010, pane.y);
                        float lineWidth = lerp(0.0038, 0.0068, dragCut);
                        float track = exp(-(dz * dz) / max(1e-6, lineWidth * lineWidth)) * max(dragCut * saturate(_CtccGlassHandSlide * 2.2), yBelowStart * 0.72);
                        dripTrack = max(dripTrack, track);
                    }
                    half wetTracks = saturate((half)dripTrack * handDrive);

                    // Organic condensation frost thickness across pane (thickest around edges & cold breath cloud,
                    // CLEARED sharply where the warm 3D palm & fingertips press directly against the glass!)
                    half edgeCondense = saturate(0.38h + 0.62h * (half)fineDust) * saturate(0.45h + 0.55h * max((half)mullionSoil, (half)sillSoil));
                    half breathCloud = saturate(edgeCondense * 0.72h + paneTex.r * inPane * 0.78h + (half)microBeads * 0.26h) * frostDrive;

                    // Vertical mist streaks for Act 1 Shot 3 Lan 3/4 view (img_1.png aesthetic!)
                    float verticalRun = smoothstep(0.46, 0.84, Fbm(float2(pane.x * 28.0, pane.y * 1.85)));
                    float upperMist = smoothstep(1.38, 2.08, pane.y) * 0.62 + mullionSoil * 0.55;
                    half lanMist = saturate((half)(verticalRun * 0.58 + upperMist * 0.52 + microBeads * 0.22)) * mistDrive;

                    // Dynamic frost clearing directly under the pressed 3D palm/fingertips + 5 sliding drip streams!
                    half contactClear = saturate(handTex.g * inHand * handDrive * 0.88h + wetTracks * 0.92h);
                    half totalFrost = saturate(max(breathCloud, lanMist) * (1.0h - contactClear * 0.82h));

                    // TRUE OPTICAL REFRACTION & FROSTED GLASS BLUR via URP _CameraOpaqueTexture!
                    if (_CtccGlassRefractionOn > 0.5)
                    {
                        float2 dropRefract = float2(
                            (microBeads - 0.5) * 0.010 + (dripNoise - 0.5) * 0.006,
                            (verticalRun - 0.5) * 0.012 - (float)wetTracks * 0.014
                        ) * max(frostDrive, mistDrive);

                        // Heavy frosted blur away from fingers (blurs 3D forearm/head silhouette behind glass like img_2.png!),
                        // razor-sharp wet contact right where 3D palm & fingertips touch the pane!
                        float blurRad = (float)totalFrost * 0.0185 + (float)lanMist * 0.0045;
                        blurRad *= (1.0 - (float)contactClear * 0.88);
                        half3 refractedScene = SampleFrostedScene(screenUV, blurRad, dropRefract);

                        // Cold icy mist scatter tint vs warm 3200K tungsten scatter near the desk lamp
                        half3 coldFrostTint = half3(0.52, 0.66, 0.72) * (0.36h + 0.44h * (half)microBeads) + envRefl * 0.24;
                        half3 warmMistTint = half3(0.84, 0.68, 0.46) * lampScatter * 0.68h;
                        half3 dropletSpec = half3(0.92, 0.98, 1.0) * (wetTracks * (0.58h + specSharp * 0.95h) + paneTex.b * inPane * max(frostDrive, mistDrive) * 0.30h);

                        // Blend refracted blurred background + icy/warm mist + wet glistening drip rim!
                        half3 frostedComposite = lerp(refractedScene, refractedScene * 0.74h + coldFrostTint + warmMistTint, saturate(totalFrost * 0.66h));
                        frostedComposite += dropletSpec + glintCol * 0.48h;
                        // Subtle dark wet-contact condensation meniscus framing the 3D palm & 5 vertical water trails!
                        frostedComposite *= (1.0h - wetTracks * 0.14h);

                        half refrBlend = saturate(max(frostDrive * 0.94h, mistDrive * 0.72h) + wetTracks * 0.35h);
                        finalRgb = lerp(finalRgb, frostedComposite, refrBlend);
                        opacity = saturate(max(opacity, refrBlend));
                    }
                    else
                    {
                        // Low-tier fallback (without opaque texture): subtle frosted veil + wet streaks, ZERO opaque white sticker!
                        half3 frostCol = half3(0.32, 0.44, 0.48) + half3(0.45, 0.36, 0.24) * lampScatter + envRefl * 0.18;
                        finalRgb = lerp(finalRgb, frostCol, saturate(totalFrost * 0.52h));
                        finalRgb = lerp(finalRgb, half3(0.14, 0.20, 0.24) + envRefl * 0.35h, saturate(wetTracks * 0.55h));
                        opacity = saturate(opacity + totalFrost * 0.36h + wetTracks * 0.14h);
                    }
                }

                return half4(finalRgb, opacity);
            }
            ENDHLSL
        }
    }
}
