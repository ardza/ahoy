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
half _Wind;
half _Stone;
half _FadeNear;
float _FadeFrom;
float _FadeTo;
float4 _SharkMarks;
CBUFFER_END

TEXTURE2D(_BaseMap);     SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap);     SAMPLER(sampler_BumpMap);
TEXTURE2D(_MaskMap);     SAMPLER(sampler_MaskMap);
TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

// Plants lean and shiver in the wind: the taller above their foot, the further. One wind for all of them, so a gust can be seen
// crossing a meadow. Every pass must call this, or shadows and depth part from what is drawn. _Wind 0 leaves things alone.
float3 AhoySway(float3 posWS)
{
    if (_Wind <= 0.0) return posWS;
    float3 foot = GetObjectToWorldMatrix()._m03_m13_m23;
    float up = max(posWS.y - foot.y, 0.0), t = _Time.y;
    float bend = up * saturate(up * 2.0) / (1.0 + 0.35 * up);
    float gust = 0.45 + 0.35 * sin(t * 0.9 - dot(foot.xz, float2(0.16, 0.09))) + 0.20 * sin(t * 1.7 - dot(foot.xz, float2(0.37, -0.23)));
    float shiver = sin(t * 5.3 + dot(posWS, float3(2.1, 1.7, 2.6))) * 0.22 * (0.4 + gust);
    float2 lean = float2(0.87, 0.49) * (gust + shiver) + float2(-0.49, 0.87) * shiver;
    posWS.xz += lean * (bend * _Wind * 0.22);
    posWS.y -= bend * _Wind * 0.05 * gust;
    return posWS;
}

// How much of a thing is left, 1 whole .. 0 gone: whole things thin out by a pattern of dots with distance (_FadeFrom to
// _FadeTo metres, 0 and 0 for never), and plants right in front of the camera make way (_FadeNear metres).
half AhoyLeft(float3 posWS, bool shadow)
{
    half left = 1;
    if (_FadeTo > 0.0) left = (half)(1.0 - smoothstep(_FadeFrom, _FadeTo, distance(GetObjectToWorldMatrix()._m03_m13_m23, _WorldSpaceCameraPos)));
    if (_FadeNear > 0.0 && !shadow) left = min(left, (half)smoothstep(_FadeNear * 0.45, _FadeNear, distance(posWS, _WorldSpaceCameraPos)));
    return left;
}
void AhoyThin(half left, float4 positionCS)
{
    clip(left - 0.996 * frac(52.9829189 * frac(dot(floor(positionCS.xy), float2(0.06711056, 0.00583715)))) - 0.002 * step(left, 0.0));
}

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
