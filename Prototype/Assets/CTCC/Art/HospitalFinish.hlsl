#ifndef CTCC_HOSPITAL_FINISH_INCLUDED
#define CTCC_HOSPITAL_FINISH_INCLUDED

// Linear, repeat, BC7. R/G = tool slopes, B = aggregate, A = wipe and scuff mask.
TEXTURE2D(_AnSinhFinish);
SAMPLER(sampler_AnSinhFinish);
// Linear, clamp, BC5. Grounding by storey, generated from the two saved arrangements.
TEXTURE2D(_AnSinhContacts);
float _AnSinhFinishEnabled;

half FloorContact(float3 p, float ny, float layerB)
{
    float2 dx = ddx(p.xz), dy = ddy(p.xz);
    // Only the structural floor plane. No projection on desktops, stairs or the floor above.
    float storey = p.y < -1.0 ? 3.0 : round(p.y * .25);
    float baseY = p.y < -1.0 ? -3.4 : storey * 4;
    float2 q = p.xz + float2(56,36);
    if (_AnSinhFinishEnabled < .5 || ny < .98 || p.y > 8.04 || abs(p.y - baseY) > .035 ||
        any(q < 0) || any(q >= 128)) return 0;
    // See ContactPage. Use the continuous world derivatives, not the page jump, for mip selection.
    float2 nearUV = p.xz + float2(16,12);
    bool central = storey == 0 && all(nearUV > .12) && all(nearUV < 31.88);
    float2 offset = float2(2048 + frac(storey*.5)*2048, floor(storey*.5)*1024);
    float2 texel = central ? nearUV*64 : offset + clamp(q*8, 3, 1021);
    float2 invSize = float2(1.0/4096,1.0/2048);
    float2 grad = invSize * (central ? 64 : 8);
    half2 occlusion = SAMPLE_TEXTURE2D_GRAD(_AnSinhContacts, sampler_LinearClamp, texel*invSize,
                                           dx*grad, dy*grad).rg;
    return lerp(occlusion.r, occlusion.g, (half)layerB);
}

// Grain follows a wall across mesh seams. A second, larger wipe pattern breaks up
// the periodic surface and modulates reflection independently of the base colour.
void MineralFinish(float2 plane, float distanceToEye, half grout, half damage, half floorTile,
                   half age, inout half3 albedo, inout half3 normal, inout half gloss, inout half ao)
{
    half detailWeight = (1.0h - (half)smoothstep(3.5, 11.0, distanceToEye)) * (half)_AnSinhFinishEnabled;
    float2 fine = plane * .84;
    float2 broad = float2(.316*plane.x - .138*plane.y, .138*plane.x + .316*plane.y);
    float2 dx = ddx(fine), dy = ddy(fine);
    float2 bx = ddx(broad), by = ddy(broad);
    UNITY_BRANCH if (detailWeight > .001h)
    {
        half4 a = SAMPLE_TEXTURE2D_GRAD(_AnSinhFinish, sampler_AnSinhFinish, fine, dx, dy);
        half4 b = SAMPLE_TEXTURE2D_GRAD(_AnSinhFinish, sampler_AnSinhFinish, broad, bx, by);
        half grit = a.b - .51h;
        half tooth = detailWeight * lerp(.54h, .27h, floorTile) * (.78h + .38h * age + damage);
        normal.xy += (a.rg - .5h) * tooth;
        half pits = saturate((.33h - a.b) * 4.5h) * tooth;
        half wiped = (b.a - .36h) + (a.a - .36h) * .48h;
        half chalk = saturate((.44h - b.b)*4.0h) * (damage + .38h*grout) * detailWeight;
        albedo *= 1.0h + detailWeight * (.32h*grit + .21h*(b.b-.51h)) - pits*.31h;
        albedo *= 1.0h - chalk * half3(.14h,.23h,.32h);
        gloss = saturate(gloss + detailWeight * (wiped * lerp(.21h,.46h,floorTile) + .10h*grit)
                         - .17h*pits - .16h*chalk);
        ao *= 1.0h - .26h*pits;
    }
}

// Use object UVs for movable props. Isotropic painted metal has a different
// reflection breakup from drawn steel. The paper/ink shader opts out.
void HardwareFinish(float2 uv, float repeats, float distanceToEye, half metallic, half age,
                    inout half3 albedo, inout half3 normal, inout half gloss)
{
    half detailWeight = (half)_AnSinhFinishEnabled * (1.0h - (half)smoothstep(1.7, 5.6, distanceToEye));
    float2 p = uv * clamp(repeats, 2.0, 16.0);
    float2 dx = ddx(p), dy = ddy(p);
    UNITY_BRANCH if (detailWeight > .001h)
    {
        half4 d = SAMPLE_TEXTURE2D_GRAD(_AnSinhFinish, sampler_AnSinhFinish, p, dx, dy);
        half scuff = saturate((d.a - .56h)*3.8h);
        half strength = detailWeight * (.63h + age*.37h);
        half brush = 0;
        UNITY_BRANCH if (metallic > .12h)
        {
            float2 grain = float2(.22,2.4);
            brush = SAMPLE_TEXTURE2D_GRAD(_AnSinhFinish, sampler_AnSinhFinish, p*grain, dx*grain, dy*grain).b - .51h;
        }
        normal.xy += (d.rg - .5h) * (strength*.19h);
        normal.y += brush * metallic * .29h * strength;
        gloss = saturate(gloss + strength * (.20h*(d.a-.36h) + .32h*brush*metallic - .20h*scuff));
        albedo *= 1.0h + strength * (.13h*(d.b-.51h) + metallic*.18h*brush - .08h*scuff);
    }
}

// Reduce sparkling along thin rails, chamfers and embossed hardware by broadening
// only the unresolved lobe. Preserve matte substrates and the underlying normal.
half FilterFinish(half gloss, float3 n)
{
    float3 dx = ddx(n), dy = ddy(n);
    half variance = (half)min(.085, .12 * (dot(dx, dx) + dot(dy, dy)));
    half rough = 1.0h - gloss;
    return 1.0h - sqrt(saturate(rough*rough + variance * gloss * (half)_AnSinhFinishEnabled));
}

// Driven zero-copy by HorrorExperienceDirector beat lighting modulation (strictly 0 at idle / QA!)
float _CtccBeatLightWarmth;
float _CtccBeatShadowDepth;

void IndirectFinish(inout InputData lighting, half layerB, half weight)
{
    // DEC-WORLD-20 P1-7: Physically grounded hemisphere bounce GI + deep chiaroscuro shadow preservation.
    // Modulates additive bounce by local lightmap luminance so deep occluded crevices under beds/cabinets
    // stay richly dark (no milky grey floor!) while lit walls & ceilings pick up directional warm-floor vs cool-sky bounce.
    half3 irradiance = max(0.0h, lighting.bakedGI);
    half luminance = dot(irradiance, half3(.2126h,.7152h,.0722h));
    half shade = rcp(1.0h + 16.0h * luminance);
    half crevicePreserve = saturate(luminance * 7.8h + lerp(0.18h, 0.34h, layerB));
    half sky = saturate(.52h + .48h * lighting.normalWS.y);
    half3 coolSkyR = half3(.0065h, .0115h, .0158h);
    half3 warmFloorR = half3(.0095h, .0090h, .0072h);
    half3 coolSkyB = half3(.0120h, .0142h, .0130h);
    half3 warmFloorB = half3(.0145h, .0138h, .0102h);
    half3 hemiBounce = lerp(lerp(warmFloorR, coolSkyR, sky), lerp(warmFloorB, coolSkyB, sky), layerB);
    // Subtle beat-driven narrative temperature shift (zero at idle/QA!)
    half beatWarm = clamp((half)_CtccBeatLightWarmth, -0.25h, 0.25h);
    hemiBounce *= half3(1.0h + beatWarm * 0.45h, 1.0h + beatWarm * 0.12h, 1.0h - beatWarm * 0.45h);
    half shadowCut = 1.0h - saturate((half)_CtccBeatShadowDepth) * (1.0h - crevicePreserve) * 0.45h;
    lighting.bakedGI = lighting.bakedGI * shadowCut
        + (half)_AnSinhFinishEnabled * weight * shade *
          (irradiance * lerp(.88h, .52h, layerB) + hemiBounce * crevicePreserve * (.42h + .58h * sky));
}

// DEC-WORLD-20 P1-7: Filmic luminance-preserving hotspot shoulder compression.
// Preserves RGB hue ratios and fine wall/steel/wood surface micro-detail right inside the flashlight hotspot
// without ever clipping to flat white (>249/255 sRGB). Leaves all emissive output and archival paper untouched.
void SoftenHotspot(inout half3 radiance, half3 emission, half weight)
{
    half3 reflected = max(0.0h, radiance - emission);
    half peak = max(reflected.r, max(reflected.g, reflected.b));
    half knee = 0.46h;
    half over = max(0.0h, peak - knee);
    half compressed = over / (1.0h + 1.85h * over);
    radiance -= reflected * ((over - compressed) / max(knee, peak)) * weight * (half)_AnSinhFinishEnabled;
}

#endif
