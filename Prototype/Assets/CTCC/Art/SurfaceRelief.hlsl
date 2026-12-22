#ifndef CTCC_SURFACE_RELIEF_INCLUDED
#define CTCC_SURFACE_RELIEF_INCLUDED

// Linear repeat map. RG = signed slopes, B = height, A = signed curvature.
// Params = repeats per base UV, strength, atlas height present, wear.
// UV space keeps grain attached to moving doors, drawer fronts and carts.
TEXTURE2D(_ReliefTex);
SAMPLER(sampler_ReliefTex);

void ApplySurfaceRelief(float2 uv, half height, half metal, half exposure, float cameraDistance,
                        inout half3 normalTS, inout half3 color, inout half gloss, inout half ao)
{
    half strength = _ReliefParams.y;
    float2 detailUV = uv * _ReliefParams.x;
    float2 dx = ddx(detailUV);
    float2 dy = ddy(detailUV);
    half fade = 1.0h - (half)smoothstep(2.0, 9.0, cameraDistance);
    UNITY_BRANCH if (strength * fade > .001h)
    {
        half4 d = SAMPLE_TEXTURE2D_GRAD(_ReliefTex, sampler_ReliefTex, detailUV, dx, dy);
        half relief = lerp(d.b, height, .68h * _ReliefParams.z);
        half valley = saturate((.51h - relief) * 2.6h);
        half crest = saturate((relief - .52h) * 2.4h);
        half curve = (d.a - .5h) * 2.0h;
        half wear = saturate(_ReliefParams.w * exposure);
        half film = wear * valley;
        half weight = strength * fade * (1.0h - .34h * metal);

        // Reoriented normal mapping. Preserve the Cycles normal when the
        // filtered detail approaches a flat tangent plane.
        half3 t = normalize(normalTS) + half3(0,0,1);
        half2 slope = (d.rg - .5h) * weight * (1.0h - .52h * film);
        half3 u = normalize(half3(-slope,1));
        normalTS = normalize(t * dot(t, u) - u * t.z);

        // Cavity moisture and polished high spots break the gloss lobe under a
        // moving light. Filter very small specular peaks with the mip footprint.
        half roughening = saturate((half)(max(dot(dx,dx), dot(dy,dy)) * 8192.0));
        gloss = saturate(gloss + weight * (.16h * curve + .10h * crest + .14h * film
                        - .036h * roughening * gloss));
        ao *= 1.0h - weight * (.13h * saturate(-curve) + .10h * valley);
        color *= 1.0h + weight * (.064h * curve - .19h * film);
    }
}

#endif
