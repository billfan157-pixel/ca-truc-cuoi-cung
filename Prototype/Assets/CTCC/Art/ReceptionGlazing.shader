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
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "ReflectionTrace.hlsl"
            float _CtccGlassTrace;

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
            // Subtle B02 Reception Silhouette glass veil & flashlight backscatter (0 outside CH01 B02!)
            float _CtccB02SilhouetteMist;
            float4 _CtccB02SilhouetteGlassPos; // xy = pane (Z, Y) projection, z = flashlight glare (0..1)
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
                half rough = saturate(0.06 + deposits * effDustRough * 0.72);
                half3 envRefl = GlossyEnvironmentReflection(R, input.positionWS, rough, 1.0h, GetNormalizedScreenSpaceUV(input.positionCS));
                if (_CtccGlassTrace > .5 && overrideW < .01 && _CtccB02SilhouetteMist < .01)
                {
                    half4 hit = TraceHospitalReflection(input.positionWS, Nw, V, 1 - rough);
                    envRefl = lerp(envRefl, hit.rgb, hit.a * (1 - rough) * .65h);
                }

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
                // SUBTLE B02 RECEPTION SILHOUETTE GLASS VEIL & FLASHLIGHT GLARE (CH01 R ONLY)
                // Zero-cost early-out outside CH01 B02 or during AN01 cutscenes!
                // =========================================================================
                half b02Mist = saturate((half)_CtccB02SilhouetteMist);
                if (b02Mist > 0.001h && _CtccGlassFrost <= 0.001)
                {
                    // Broad, irregular grime-modulated humid veil (zero circular fog blob!)
                    float2 silDelta = (pane - _CtccB02SilhouetteGlassPos.xy) / float2(0.98, 0.76);
                    half silHalo = (half)exp(-dot(silDelta, silDelta) * 0.85);
                    half organicGrime = saturate(0.18h + 0.52h * (half)fineDust + 0.30h * (half)streaks);
                    half dampVeil = saturate(organicGrime * silHalo * b02Mist);
                    half3 veilTint = half3(0.32, 0.38, 0.36) * (0.45h + 0.55h * (half)fineDust) + envRefl * 0.14h;
                    finalRgb = lerp(finalRgb, finalRgb + veilTint * 0.13h, dampVeil);
                    opacity = saturate(opacity + dampVeil * 0.055h);

                    // Direct flashlight glare on dirty 2012 reception glass naturally obscures direct scrutiny!
                    half torchGlare = saturate((half)_CtccB02SilhouetteGlassPos.z) * b02Mist;
                    if (torchGlare > 0.005h)
                    {
                        half dustGlint = (0.30h + 0.44h * (half)fineDust + 0.26h * (half)microBeads) * (0.42h + 0.58h * silHalo);
                        half glareAmount = saturate(torchGlare * dustGlint * 0.80h);
                        finalRgb += half3(0.74, 0.80, 0.78) * (glareAmount * 0.44h);
                        opacity = saturate(opacity + glareAmount * 0.28h);
                    }
                }

                // =========================================================================
                // AAA OPTICAL FROSTED REFRACTION + 3D HAND CONTACT CLEARING + LAN RAIN MIST
                // =========================================================================
                half frostDrive = saturate((half)_CtccGlassFrost);
                half handDrive = saturate((half)_CtccGlassHandprint);
                half mistDrive = saturate((half)_CtccGlassMist);

                if (frostDrive > 0.001h || handDrive > 0.001h || mistDrive > 0.001h)
                {
                    float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    // Exact world alignment with 3D CTCC_PROP_An01GlassHand at Z=-3.24, Y=1.74 -> slides down 0.13m!
                    float slideMeters = saturate(_CtccGlassHandSlide) * 0.13;
                    float2 handCenter = float2(-3.24, 1.74 - slideMeters);

                    // 5 tapered soft-tip + 2D UV curl-noise optical frost-clearing drag streaks!
                    // Sign-verified 1:1 with Unity FBX world Z (Thumb on -Z left, Pinky on +Z right):
                    //   pinky(+0.053), ring(+0.024), middle(-0.010), index(-0.043), thumb(-0.083)
                    float fingerClear = 0.0;
                    float dripEdgeAccent = 0.0;
                    static const float kFingerZ[5] = { 0.053, 0.024, -0.010, -0.043, -0.083 };
                    static const float kFingerTopY[5] = { 0.081, 0.106, 0.115, 0.100, 0.022 };
                    [unroll]
                    for (int fi = 0; fi < 5; fi++)
                    {
                        float tipStartY = 1.74 + kFingerTopY[fi];
                        float tipNowY = handCenter.y + kFingerTopY[fi];
                        // Organic 2D UV curl-noise path wavering (zero stiff vertical bars!)
                        float curlX = (Fbm(float2(pane.y * 12.5 + fi * 4.1, pane.x * 17.0 - fi * 2.3)) - 0.5) * 0.0082;
                        float fz = -3.24 + kFingerZ[fi] + curlX;
                        float dz = pane.x - fz;

                        // Rounded tapered capsule between starting fingertip & live pressed fingertip (ZERO square step() cuts!)
                        float segLen = max(0.012, tipStartY - tipNowY);
                        float closestY = clamp(pane.y, tipNowY, tipStartY);
                        float uDrag = saturate((tipStartY - closestY) / segLen);
                        float edgeNoise = 0.82 + 0.36 * Fbm(float2(pane.x * 52.0 + fi * 3.1, pane.y * 38.0));
                        float fingerRad = lerp(0.0044, 0.0078, smoothstep(0.0, 0.88, uDrag)) * edgeNoise;
                        float capDist = length(float2(dz, pane.y - closestY));
                        float recondense = lerp(0.56, 1.0, smoothstep(0.0, 0.68, uDrag));
                        float dragMask = (1.0 - smoothstep(fingerRad * 0.42, fingerRad * 1.18, capDist)) * recondense * smoothstep(0.002, 0.024, slideMeters);

                        // Soft elliptical fingertip skin-pad contact clearing right at tipNowY (soft mist wipe, never pitch-black!)
                        float2 tipDelta = (pane - float2(fz, tipNowY)) / float2(0.0125, 0.0175);
                        float tipPad = exp(-dot(tipDelta, tipDelta) * 1.45) * 0.68;

                        // Delicate meandering gravity runoff trickle below the wet fingertip pad (broken beads, NOT opaque tubes!)
                        float dripCurl = (Fbm(float2(pane.y * 16.5, fi * 7.3 + 2.1)) - 0.5) * 0.010;
                        float dripDz = abs(pane.x - (-3.24 + kFingerZ[fi] + dripCurl));
                        float dripBelow = smoothstep(tipNowY + 0.004, tipNowY - 0.012, pane.y) * smoothstep(tipNowY - 0.15 - slideMeters * 0.85, tipNowY - 0.016, pane.y);
                        float beadBreak = smoothstep(0.28, 0.72, Fbm(float2(pane.y * 28.0 + fi * 5.0, pane.x * 14.0)));
                        float thinDrip = exp(-(dripDz * dripDz) / (0.0019 * 0.0019)) * dripBelow * (0.38 + 0.62 * beadBreak) * 0.52;

                        float fTotal = max(max(dragMask * 0.82, tipPad), thinDrip);
                        fingerClear = max(fingerClear, fTotal);
                        dripEdgeAccent = max(dripEdgeAccent, thinDrip * beadBreak);
                    }

                    // Soft curl-warped palm-contact frost clearing (zero circular/oval hard cutout!)
                    float2 palmWarp = float2(Fbm(pane * 14.0) - 0.5, Fbm(pane * 14.0 + 7.3) - 0.5) * 0.026;
                    float2 palmD = (pane + palmWarp - (handCenter + float2(0.0, -0.020))) / float2(0.058, 0.066);
                    float palmClear = exp(-dot(palmD, palmD) * 1.40) * 0.66;

                    half wetClear = saturate((half)max(fingerClear, palmClear) * handDrive);
                    // Razor-thin translucent water meniscus ONLY along the outer rim of cleared tracks!
                    half meniscus = saturate(wetClear * (1.0h - wetClear) * 3.6h + (half)dripEdgeAccent * handDrive * 0.32h);

                    // Seamless full-pane organic condensation frost (ZERO circular/oval mask texture cutout!)
                    float broadCondense = Fbm(pane * 3.4 + float2(1.7, 2.9));
                    float midCondense = Fbm(pane * 11.0 + float2(-3.4, 5.1));
                    half edgeCondense = saturate(0.42h + 0.58h * max((half)mullionSoil, max((half)sillSoil, (half)topSoil)));
                    half breathCloud = saturate(edgeCondense * 0.56h + (half)(broadCondense * 0.52 + midCondense * 0.24 + microBeads * 0.16)) * frostDrive;

                    // Vertical mist streaks for Act 1 Shot 3 Lan 3/4 view (img_1.png aesthetic!)
                    float verticalRun = smoothstep(0.46, 0.84, Fbm(float2(pane.x * 28.0, pane.y * 1.85)));
                    float upperMist = smoothstep(1.38, 2.08, pane.y) * 0.58 + mullionSoil * 0.52;
                    half lanMist = saturate((half)(verticalRun * 0.54 + upperMist * 0.48 + microBeads * 0.20)) * mistDrive;

                    // Cleared finger & palm trails optically wipe frost away (retains soft damp sheen so tips NEVER look black!)
                    half totalFrost = saturate(max(breathCloud, lanMist) * (1.0h - wetClear * 0.58h));

                    // TRUE OPTICAL REFRACTION & FROSTED GLASS BLUR via URP _CameraOpaqueTexture!
                    if (_CtccGlassRefractionOn > 0.5)
                    {
                        // Subtle optical glass-water refraction shift concentrated at the wet meniscus boundary
                        float2 dropRefract = float2(
                            (microBeads - 0.5) * 0.0085 + (dripNoise - 0.5) * 0.005 + (float)meniscus * (fineDust - 0.5) * 0.012,
                            (verticalRun - 0.5) * 0.010 - (float)meniscus * 0.009
                        ) * max(frostDrive, mistDrive);

                        // Heavy frosted blur away from fingers (softly diffusing the dark silhouette behind glass),
                        // clean refracted clarity inside the 5 wiped finger tracks & pressed palm!
                        float blurRad = (float)totalFrost * 0.0195 + (float)lanMist * 0.0038;
                        blurRad *= (1.0 - (float)wetClear * 0.78);
                        half3 refractedScene = SampleFrostedScene(screenUV, blurRad, dropRefract);

                        // Cold icy mist scatter tint vs warm 3200K tungsten scatter near the desk lamp
                        half3 coldFrostTint = half3(0.48, 0.62, 0.68) * (0.34h + 0.42h * (half)microBeads) + envRefl * 0.22;
                        half3 warmMistTint = half3(0.86, 0.68, 0.42) * lampScatter * 0.65h;
                        // Subtle translucent meniscus specular glint ONLY along wet edges (ZERO opaque white streak fill!)
                        half3 dropletSpec = half3(0.86, 0.94, 0.98) * (meniscus * (0.14h + specSharp * 0.52h));

                        half3 frostedComposite = lerp(refractedScene, refractedScene * 0.78h + coldFrostTint + warmMistTint, saturate(totalFrost * 0.62h));
                        frostedComposite += dropletSpec + glintCol * 0.44h;

                        half refrBlend = saturate(max(frostDrive * 0.94h, mistDrive * 0.68h) + wetClear * 0.22h);
                        finalRgb = lerp(finalRgb, frostedComposite, refrBlend);
                        opacity = saturate(max(opacity, refrBlend));
                    }
                    else
                    {
                        // Low-tier fallback (without opaque texture): subtle frosted veil + clear dark wet tracks
                        half3 frostCol = half3(0.30, 0.42, 0.46) + half3(0.45, 0.36, 0.24) * lampScatter + envRefl * 0.16;
                        finalRgb = lerp(finalRgb, frostCol, saturate(totalFrost * 0.50h));
                        finalRgb = lerp(finalRgb, finalRgb * 0.75h + envRefl * 0.28h, saturate(meniscus * 0.45h));
                        opacity = saturate(opacity + totalFrost * 0.34h);
                    }
                }

                return half4(finalRgb, opacity);
            }
            ENDHLSL
        }
    }
}
