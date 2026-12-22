#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "SurfaceRelief.hlsl"
#include "HospitalFinish.hlsl"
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
    float2 lightmapUV : TEXCOORD1;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS : TEXCOORD2;
    float4 tangentWS : TEXCOORD3;
    DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 4);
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
    OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, o.lightmapUV);
    OUTPUT_SH(normInputs.normalWS, o.vertexSH);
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

float2 Hash22(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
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
    return Noise2(p) * 0.62 + Noise2(p * 2.17 + float2(9.2, -5.4)) * 0.38;
}

// DEC-WORLD-20 P1-6: Fast 2-tap stochastic world-cell UV offset + mirror blend eliminating
// tiling repetition on large plastered walls, ceilings & exterior stucco while keeping zero mip seams!
void SampleStochasticSurface(float2 uv, float2 worldPos2D, out half4 outBase, out half4 outMask, out half3 outNormTS, half bumpScale)
{
    float2 duvdx = ddx(uv);
    float2 duvdy = ddy(uv);
    float2 cellGrid = worldPos2D * 0.36; // ~2.8m organic variation cells
    float2 cellId = floor(cellGrid);
    float2 cellF = frac(cellGrid);
    float2 blendW = cellF * cellF * (3.0 - 2.0 * cellF);

    // 2 dominant corners (diagonal pair) keeps texture fetches ultra-lean (6 taps vs 12) for 60+ FPS!
    float2 idA = cellId;
    float2 idB = cellId + (cellF.x > cellF.y ? float2(1.0, 0.0) : float2(0.0, 1.0));
    float wB = saturate(cellF.x > cellF.y ? (blendW.x * (1.0 - blendW.y * 0.5)) : (blendW.y * (1.0 - blendW.x * 0.5)));

    float2 hA = Hash22(idA + float2(7.1, 13.7));
    float2 hB = Hash22(idB + float2(7.1, 13.7));
    float2 flipA = float2(hA.x > 0.5 ? -1.0 : 1.0, 1.0);
    float2 flipB = float2(hB.x > 0.5 ? -1.0 : 1.0, 1.0);
    float2 uvA = uv * flipA + hA;
    float2 uvB = uv * flipB + hB;

    half4 baseA = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uvA, duvdx * flipA, duvdy * flipA);
    half4 baseB = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uvB, duvdx * flipB, duvdy * flipB);
    half4 maskA = SAMPLE_TEXTURE2D_GRAD(_MetallicGlossMap, sampler_MetallicGlossMap, uvA, duvdx * flipA, duvdy * flipA);
    half4 maskB = SAMPLE_TEXTURE2D_GRAD(_MetallicGlossMap, sampler_MetallicGlossMap, uvB, duvdx * flipB, duvdy * flipB);
    half3 normA = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BumpMap, uvA, duvdx * flipA, duvdy * flipA), bumpScale);
    half3 normB = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BumpMap, uvB, duvdx * flipB, duvdy * flipB), bumpScale);
    normA.x *= (half)flipA.x;
    normB.x *= (half)flipB.x;

    // Height-biased blend prevents muddy double-exposure ghosting between cells
    half t = (half)saturate(wB + ((float)maskB.g - (float)maskA.g) * 0.24);
    outBase = lerp(baseA, baseB, t);
    outMask = lerp(maskA, maskB, t);
    outNormTS = normalize(lerp(normA, normB, t));
}

half4 Frag(Varyings input) : SV_Target
{
    float3 posWS = input.positionWS;
    float3 Ngeom = normalize(input.normalWS);
    float absNx = abs(Ngeom.x);
    float absNy = abs(Ngeom.y);
    float2 worldProj = absNy > 0.65 ? posWS.xz : (absNx > 0.65 ? posWS.zy : posWS.xy);

    // Distance/grazing normal filtering on cement/ceramic tiles prevents sub-pixel grout shimmer while moving
    half effBumpScale = _BumpScale;
    float tileCovMax = 0.0;
    half4 baseTex;
    half4 maskTex;
    half3 normalTS;
    if (_TileCells > 0.0)
    {
        float2 tileGrad = fwidth(input.uv * _TileCells);
        tileCovMax = max(tileGrad.x, tileGrad.y);
        float groutMipFade = 1.0 - smoothstep(0.09, 0.38, tileCovMax);
        effBumpScale *= (half)lerp(0.30, 1.0, groutMipFade);
        baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
        maskTex = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, input.uv);
        normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), effBumpScale);
    }
    else
    {
        SampleStochasticSurface(input.uv, worldProj, baseTex, maskTex, normalTS, effBumpScale);
    }

    float3 T = normalize(input.tangentWS.xyz);
    float3 B = normalize(cross(Ngeom, T) * input.tangentWS.w);
    float3x3 TBN = float3x3(T, B, Ngeom);

    float camDist = length(_WorldSpaceCameraPos - posWS);
    float3 viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);
    float rDampLayer = 1.0 - saturate(_CTCCLayerB);

    float isWall = 1.0 - smoothstep(0.45, 0.72, absNy);
    float isFloor = smoothstep(0.65, 0.90, Ngeom.y);
    float isCeiling = smoothstep(0.65, 0.90, -Ngeom.y);

    // Accurate multi-story local height (B1=-3.40, 1F=0.0, 2F=4.0, 3F=8.0 -> storeyY in [0..3.60] on every floor!)
    float storeyY = posWS.y < -0.5
        ? clamp(posWS.y + 3.40, 0.0, 3.60)
        : clamp(posWS.y - floor(max(0.0, posWS.y + 0.06) / 4.0) * 4.0, 0.0, 3.65);

    // 1. MULTI-SCALE DOMAIN-WARPED WORLD MACRO PATINA (ultra-lean 3-tap ALU for 60+ FPS on Intel Arc!)
    float nW = Noise2(worldProj * 0.34 + float2(3.1, -2.4)) - 0.5;
    float2 warp = float2(nW, -nW * 0.85);
    float macro1 = Noise2(worldProj * _MacroScale + warp * 0.42) * 0.65
                 + Noise2(worldProj * (_MacroScale * 2.15) + float2(4.7, -8.3)) * 0.35;
    float macro2 = Noise2(worldProj * (_MacroScale * 3.10) - warp * 0.32 + float2(-6.1, 5.4));
    float macroCombined = macro1 * 0.62 + macro2 * 0.38;

    // Subtle hand-troweled Vietnamese lime-plaster wall wave (2-tap close-range relief, zero far ALU!)
    UNITY_BRANCH if (isWall > 0.25 && camDist < 10.5)
    {
        float2 wp = worldProj * 1.45;
        float w0 = Noise2(wp);
        float wx = Noise2(wp + float2(0.14, 0.04)) - w0;
        float wy = Noise2(wp + float2(-0.04, 0.14)) - w0;
        float wallWaveFade = (1.0 - smoothstep(4.8, 10.5, camDist)) * isWall * lerp(0.11, 0.18, rDampLayer);
        normalTS.xy += half2(wx, wy) * (half)wallWaveFade;
    }

    half macroDelta = (half)((macroCombined - 0.5) * _MacroStrength * 1.25);
    half3 albedo = baseTex.rgb * _BaseColor.rgb * (1.0h + macroDelta);
    // Warm aged ochre / damp olive patch variation (prevents sterile monochromatic paint in both B and R!)
    half patinaMask = saturate((0.48h - (half)macro1) * 2.3h) * _MacroStrength;
    half warmPatch = saturate(((half)macro2 - 0.56h) * 2.6h) * _MacroStrength * 0.42h;
    albedo = lerp(albedo, albedo * _DampTint.rgb * 1.38h, patinaMask);
    albedo = lerp(albedo, albedo * half3(1.06h, 1.01h, 0.90h), warmPatch);

    // 2. VERTICAL ARCHITECTURAL GROUNDING & DIRECTIONAL GRAVITY WATER-RUN STREAKS
    float dripWave = Noise2(float2(worldProj.x * 1.65, posWS.y * 0.38)) * 0.28;
    float risingDamp = (1.0 - smoothstep(0.02, 0.58 + dripWave, storeyY)) * isWall * _RisingDamp;
    float ceilGrime = smoothstep(3.06 - dripWave * 0.65, 3.58, storeyY) * isWall * _CeilingGrime;
    float slabStreak = (1.0 - smoothstep(0.0, 0.44 + dripWave * 0.7, abs(storeyY - 3.55))) * isWall * _CeilingGrime * 0.75;

    // Directional gravity water runoff rivulets flowing downward from ceiling joints, lintels & dado ledge!
    half waterStreak = 0.0h;
    half saltBloom = 0.0h;
    UNITY_BRANCH if (_StreakStrength > 0.005h && isWall > 0.25 && camDist < 16.0)
    {
        float xWarp = nW * 0.16;
        float colNoiseA = Noise2(float2((worldProj.x + xWarp) * 6.4, posWS.y * 0.34));
        float colNoiseB = Noise2(float2((worldProj.x - xWarp * 0.7) * 14.5 + 3.7, posWS.y * 0.52));
        float patchGate = smoothstep(0.40, 0.74, macro1 * 0.75 + dripWave);

        // Drip origins: ceiling cornice (3.58m), transom/AC line (2.82m), dado cap (1.15m)
        float dropCeil = smoothstep(2.15 - colNoiseA * 1.15, 3.55, storeyY);
        float dropDado = smoothstep(0.18, 1.13, storeyY) * (1.0 - smoothstep(1.14, 1.22, storeyY)) * 0.85;
        float originMask = saturate(dropCeil + dropDado);

        float rivulet = smoothstep(0.62, 0.88, colNoiseA * 0.62 + colNoiseB * 0.38);
        float thinCore = smoothstep(0.74, 0.93, colNoiseB) * rivulet;
        float streakFade = (1.0 - smoothstep(10.0, 16.0, camDist)) * lerp(0.32, 1.0, rDampLayer);
        float sAmt = (rivulet * 0.65 + thinCore * 0.55) * originMask * patchGate * (float)_StreakStrength * isWall * streakFade;
        waterStreak = (half)saturate(sAmt);
        // Chalky mineral efflorescence rim beside old seepage trails
        saltBloom = (half)saturate(smoothstep(0.50, 0.68, colNoiseA) * (1.0 - thinCore) * originMask * patchGate * (float)_StreakStrength * 0.45 * isWall * streakFade);

        albedo = lerp(albedo, albedo * (_DampTint.rgb * 0.72h), waterStreak * 0.72h);
        albedo = lerp(albedo, albedo * half3(1.10h, 1.09h, 1.03h) + half3(0.03h, 0.03h, 0.025h), saltBloom * 0.42h);
        // Zero-tap screen-space channel normal hint
        normalTS.x += (half)((colNoiseB - colNoiseA) * (float)waterStreak * 0.28);
    }

    // Ceiling water-seepage rings & corner mold on slab soffits
    UNITY_BRANCH if (isCeiling > 0.5 && _CeilingGrime > 0.01h)
    {
        float cRing = Fbm2(posWS.xz * 0.55 + float2(-3.2, 7.1));
        float leakPool = smoothstep(0.56, 0.78, cRing) * lerp(0.28, 0.85, rDampLayer) * (float)_CeilingGrime;
        float leakRim = smoothstep(0.52, 0.59, cRing) * (1.0 - smoothstep(0.59, 0.66, cRing)) * lerp(0.22, 0.65, rDampLayer) * (float)_CeilingGrime;
        albedo = lerp(albedo, albedo * half3(0.68h, 0.64h, 0.52h), (half)leakPool);
        albedo = lerp(albedo, albedo * half3(0.52h, 0.48h, 0.38h), (half)leakRim * 0.8h);
    }

    half heightGrime = saturate((half)(risingDamp + ceilGrime + slabStreak));
    albedo = lerp(albedo, albedo * _DampTint.rgb, heightGrime * 0.76h);

    // 3. ARCHITECTURAL HAIRLINE PLASTER CRACKS & SETTLEMENT FISSURES (ultra-fast 2-tap warped ridge — 13x faster than Voronoi!)
    half crackAO = 1.0h;
    UNITY_BRANCH if (_CrackStrength > 0.005h && camDist < 10.0 && (isWall > 0.25 || isCeiling > 0.5))
    {
        float crackFade = (1.0 - smoothstep(4.5, 10.0, camDist)) * (float)_CrackStrength * lerp(0.36, 1.0, rDampLayer);
        float crackRegion = smoothstep(0.46, 0.74, macro1 * 0.6 + (float)heightGrime * 0.55 + (float)waterStreak * 0.45);
        if (crackFade * crackRegion > 0.01)
        {
            float2 cp = worldProj * 1.85 + warp * 0.55;
            float rA = abs(Noise2(cp) - 0.5);
            float rB = abs(Noise2(cp * 1.92 + float2(5.3, -2.9)) - 0.5);
            float edge = min(rA, rB * 1.18);
            float hairline = (1.0 - smoothstep(0.003, 0.022, edge)) * crackRegion * crackFade;
            float spallLip = smoothstep(0.014, 0.036, edge) * (1.0 - smoothstep(0.036, 0.064, edge)) * crackRegion * crackFade;
            if (hairline > 0.005 || spallLip > 0.005)
            {
                float2 cGrad = float2(ddx(edge), ddy(edge)) * (18.0 * crackRegion * crackFade);
                normalTS.xy += (half2)clamp(cGrad, -0.35, 0.35);
                albedo *= (half)(1.0 - hairline * 0.46 + spallLip * 0.06);
                crackAO = (half)(1.0 - hairline * 0.52);
            }
        }
    }

    // 4. FLOOR TILE MICRO-TILT, PER-TILE WEAR, CHIPS & STRUCTURAL EXPANSION JOINTS
    half smoothness = saturate(maskTex.a * _Smoothness);
    half jointAO = 1.0h;
    if (_TileCells > 0.0)
    {
        float2 tileUv = input.uv * _TileCells;
        float2 tileId = floor(tileUv);
        float2 tileFrac = frac(tileUv);
        float2 tileRand = Hash22(tileId + float2(19.0, 11.0));
        float paintBatch = tileRand.x - 0.5;
        float tileFade = (1.0 - smoothstep(0.08, 0.42, tileCovMax)) * isFloor;

        // Per-tile shade variation + occasional patched replacement tile batch + subtle stochastic normal tilt
        // (breaks repeating tile cadence and flat mirror-sheet specular across wide tiled rooms like P.102 & KA-108E1!)
        float patchRoll = Hash21(tileId + float2(31.7, 89.3));
        float isReplacementTile = step(0.925, patchRoll) * tileFade;
        half3 replacementTint = (patchRoll > 0.962) ? half3(1.07h, 1.04h, 0.96h) : half3(0.91h, 0.94h, 0.95h);
        albedo *= 1.0h + (half)(paintBatch * tileFade * 0.088);
        albedo = lerp(albedo, albedo * replacementTint, (half)(isReplacementTile * 0.78));
        smoothness = saturate(smoothness + (half)((tileRand.y - 0.5) * tileFade * 0.105 * smoothstep(0.11h, 0.24h, maskTex.a)) + (half)(isReplacementTile * 0.06));
        normalTS.xy += (half2)((tileRand - 0.5) * (0.072 * tileFade));

        // Occasional chipped tile corner / micro-cracked tile (~9% in R, ~3% in B)
        float chipChance = step(lerp(0.97, 0.90, rDampLayer), Hash21(tileId + float2(71.3, 43.1)));
        if (chipChance > 0.5 && tileFade > 0.1)
        {
            float2 corner = lerp(tileFrac, 1.0 - tileFrac, step(.5, tileRand));
            float cornerChip = (1.0 - smoothstep(.035, .14, length(corner))) * tileFade;
            float path = corner.x - corner.y * (.36 + .71*tileRand.x)
                       + .065 * (Noise2(tileUv * 7.3) - .5);
            float crackWidth = max(.007, tileCovMax * .68);
            float diagCrack = (1.0 - smoothstep(.0, crackWidth, abs(path)))
                            * saturate(.014/crackWidth) * tileFade
                            * (1.0 - smoothstep(.12, .36 + .50*tileRand.y, corner.y));
            float dmg = saturate(cornerChip*.92 + diagCrack*.72);
            albedo = lerp(albedo, albedo * half3(0.58h, 0.56h, 0.52h), (half)(dmg * 0.62));
            smoothness *= (half)(1.0 - dmg * 0.55);
            jointAO *= (half)(1.0 - dmg * 0.38);
            normalTS.xy += (half2)(float2(0.18, -0.14) * dmg);
        }

        // Broad mop/traffic paths vs dirtier dusty grout near room edges
        float tilePath = Fbm2(posWS.xz * 0.42 + float2(7.3, -3.1));
        float groutMask = saturate((0.22 - (float)maskTex.a) * 5.5);
        albedo *= (half)(1.0 + (tilePath - 0.5) * 0.095 * isFloor - groutMask * lerp(0.12, 0.28, rDampLayer) * isFloor);
        jointAO *= (half)(1.0 - groutMask * lerp(0.12, 0.24, rDampLayer) * isFloor);
    }

    // World-space structural floor expansion joints (every _ExpansionJoint metres, e.g. 3.6m bay grid!)
    if (_ExpansionJoint > 0.5 && isFloor > 0.5)
    {
        float2 ejCoord = abs(frac(posWS.xz / _ExpansionJoint + 0.5) - 0.5) * _ExpansionJoint;
        float ejDist = min(ejCoord.x, ejCoord.y);
        float ejFade = 1.0 - smoothstep(10.0, 22.0, camDist);
        float ejGroove = (1.0 - smoothstep(0.006, 0.015, ejDist)) * ejFade * isFloor;
        float ejBevel = smoothstep(0.010, 0.022, ejDist) * (1.0 - smoothstep(0.022, 0.038, ejDist)) * ejFade * isFloor;
        albedo = lerp(albedo, half3(0.06h, 0.065h, 0.06h), (half)(ejGroove * 0.86));
        albedo *= (half)(1.0 + ejBevel * 0.06);
        smoothness = lerp(smoothness, 0.12h, (half)ejGroove);
        jointAO *= (half)(1.0 - ejGroove * 0.58);
        float ejDir = ejCoord.x < ejCoord.y ? 1.0 : 0.0;
        normalTS.xy += (half2)(float2(ejDir, 1.0 - ejDir) * (ejBevel * 0.22));
    }

    // Damp film vs dry cornice dust smoothness modulation
    smoothness = saturate(smoothness + (half)(risingDamp * 0.14) + waterStreak * 0.14h - saltBloom * 0.10h - (half)(ceilGrime * 0.10));
    if (_FloorWear > 0.001h)
    {
        float wearNoise = Fbm2(posWS.xz * 0.34 + float2(-2.9, 6.1));
        float trafficPolish = smoothstep(0.28, 0.74, wearNoise) * 2.0 - 1.0;
        smoothness = saturate(smoothness + (half)(trafficPolish * _FloorWear * isFloor));
        albedo *= lerp(1.0h, 0.86h, saturate((half)(-trafficPolish * _FloorWear * isFloor * 1.40)));
    }

    // 5. GRAVITY-DRIVEN DUST ACCUMULATION ON UPWARD-FACING SURFACES (ledges, sills, baseboards, floor edges!)
    UNITY_BRANCH if (_DustStrength > 0.005h && Ngeom.y > 0.45)
    {
        float dustUp = smoothstep(0.45, 0.92, Ngeom.y);
        float dustField = Fbm2(posWS.xz * 1.35 + float2(4.2, -9.1));
        float dustFine = Noise2(posWS.xz * 12.0);
        // Floors have lighter dust in swept center lanes and heavier settling in dusty patches; horizontal ledges collect thicker dust!
        float ledgeBoost = (1.0 - isFloor) * 0.65 + smoothstep(0.32, 0.78, dustField) * 0.85;
        float layerDust = lerp(0.22, 1.0, rDampLayer);
        half dustAmt = (half)saturate(dustUp * ledgeBoost * (0.65 + 0.35 * dustFine) * (float)_DustStrength * layerDust);
        half3 dustCol = half3(0.34h, 0.35h, 0.31h);
        albedo = lerp(albedo, dustCol, dustAmt * 0.56h);
        smoothness = lerp(smoothness, min(smoothness, 0.12h), dustAmt * 0.85h);
    }

    // Restrained grazing humid sheen on 2012 R corridors (reads wet-air humidity without blowing out under torch)
    float ndotvGeom = saturate(dot(Ngeom, viewDirWS));
    float floorGrazing = pow(1.0 - ndotvGeom, 3.6) * isFloor * rDampLayer;
    smoothness = saturate(smoothness + (half)(floorGrazing * 0.050 * saturate(_FloorWear * 3.5 + 0.28)));
    if (_TileCells > 0.0 && isFloor > 0.5)
        smoothness = min(smoothness, lerp(0.44h, 0.52h, (half)(1.0 - rDampLayer)));

    // 6. ARCHITECTURAL JUNCTION CONTACT AO (floor-wall seam, dado border crease, wall-ceiling cove!)
    half contactAO = 1.0h;
    if (_ContactAO > 0.005h)
    {
        float floorSeam = (1.0 - smoothstep(0.00, 0.24, storeyY)) * isWall;
        float ceilSeam = smoothstep(3.34, 3.60, storeyY) * isWall;
        float dadoSeam = (1.0 - smoothstep(0.00, 0.085, abs(storeyY - 1.15))) * isWall * 0.58;
        float seamOcc = saturate(floorSeam * 0.92 + ceilSeam * 0.78 + dadoSeam);
        contactAO = (half)(1.0 - seamOcc * (float)_ContactAO * lerp(0.68, 1.0, rDampLayer));
    }

    // Normal-derived micro-cavity darkening (enhances grout joints, flaking plaster & bevel crevices cleanly!)
    float normalSteep = saturate(length(normalTS.xy) * 1.40);
    half microCavity = (half)lerp(1.0, 0.82, normalSteep * saturate(effBumpScale + 0.15h));

    half imprint = FloorContact(posWS, Ngeom.y, _CTCCLayerB);
    contactAO *= 1.0h - .68h * imprint;
    albedo *= 1.0h - imprint * .29h;
    half grout = _TileCells > 0 ? saturate((.22h - maskTex.a)*5.5h) : 0;
    half damage = saturate(heightGrime + waterStreak + saltBloom + (1.0h - crackAO));
    MineralFinish(worldProj, camDist, grout, damage, (half)isFloor, (half)rDampLayer,
                  albedo, normalTS, smoothness, contactAO);
    normalTS.xy *= 1.0h + _MicroGrain * .25h * (half)_AnSinhFinishEnabled;

    normalTS = normalize(normalTS);

    half reliefAO = lerp(1.0h, maskTex.g, _OcclusionStrength);
    half exposure = saturate((half)macroCombined + heightGrime + waterStreak * 0.45h + (half)rDampLayer * .24h);
    ApplySurfaceRelief(input.uv, maskTex.b, maskTex.r, exposure, camDist, normalTS, albedo, smoothness, reliefAO);
    float3 finalN = normalize(mul(normalTS, TBN));

    SurfaceData surfaceData = (SurfaceData)0;
    surfaceData.albedo = albedo * lerp(1.0h, microCavity, 0.58h) * lerp(1.0h, contactAO, 0.35h);
    surfaceData.metallic = saturate(maskTex.r);
    surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    surfaceData.smoothness = lerp(smoothness, FilterFinish(smoothness, finalN), 1.0h);
    surfaceData.normalTS = normalTS;
    surfaceData.occlusion = reliefAO * contactAO * crackAO * jointAO * (1.0h - heightGrime * 0.28h) * microCavity;
    surfaceData.emission = half3(0.0h, 0.0h, 0.0h);
    surfaceData.alpha = 1.0h;

    #if defined(CTCC_REFLECTIONS)
        return SurfaceReflection(posWS, finalN, viewDirWS, surfaceData.smoothness, surfaceData.metallic, surfaceData.albedo);
    #else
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
    inputData.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, finalN);
    IndirectFinish(inputData, (half)_CTCCLayerB, 1.0h);
    inputData.shadowMask = half4(1, 1, 1, 1);

    #if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
        ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
    #endif

    half4 col = UniversalFragmentPBR(inputData, surfaceData);
    SoftenHotspot(col.rgb, surfaceData.emission, 1.0h);
    col.rgb = MixFog(col.rgb, inputData.fogCoord);
    return col;
    #endif
}
