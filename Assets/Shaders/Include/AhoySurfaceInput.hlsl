#ifndef AHOY_SURFACE_INPUT_INCLUDED
#define AHOY_SURFACE_INPUT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Identical in every pass, so the SRP Batcher can keep the material on the GPU.
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
half4 _BaseColor;
half4 _EmissionColor;
half _BumpScale;
half _Metallic;
half _Smoothness;
half _OcclusionStrength;
half _MaskOn;
half _LampDriven;
half _MaskGlow;
half _VertexTint;
half _Skin;
half _Cloth;
half _Through;
half _Rim;
half _Porous;
half _WetResponse;
half _Painted;
half _Cutoff;
half _FlipBack;
CBUFFER_END

TEXTURE2D(_BaseMap);     SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap);     SAMPLER(sampler_BumpMap);
TEXTURE2D(_MaskMap);     SAMPLER(sampler_MaskMap);
TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

half4 AhoyBase(float2 uv)
{
    half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
    clip(c.a - _Cutoff);
    return c;
}

float3 AhoyMappedNormal(float2 uv, float3 normalWS, float4 tangentWS, bool front)
{
    float3 n = normalize(normalWS);
    // models exported without tangents still light correctly, just without the map
    if (dot(tangentWS.xyz, tangentWS.xyz) > 0.01)
    {
        half3 t = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
        float3 b = tangentWS.w * cross(n, tangentWS.xyz);
        n = normalize(t.x * tangentWS.xyz + t.y * b + t.z * n);
    }
    return (front || _FlipBack < 0.5) ? n : -n;
}
#endif
