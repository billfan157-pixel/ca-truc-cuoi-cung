// The lightmapper sees the same tiled base UVs as the forward pass. Keep
// camera-dependent grime and wet specular out of diffuse transport.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
#ifdef CTCC_PROP_EMISSION
TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
#endif

half4 CtccMeta(Varyings input) : SV_Target
{
    MetaInput data = (MetaInput)0;
    half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
    half metal = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, input.uv).r;
    #ifdef CTCC_PROP_EMISSION
        metal *= _Metallic;
        data.Emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
    #endif
    data.Albedo = base * (0.96h * (1.0h - saturate(metal)));
    return UniversalFragmentMeta(input, data);
}
