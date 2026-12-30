#ifndef AHOY_CROWN_INCLUDED
#define AHOY_CROWN_INCLUDED
// The crown of water round something heavy that breaks the surface: a sheet thrown up out of a ring on the sea. Each point of it is
// water that left the ring a moment ago and has flown freely since, so it always stands on the sea, leaps, tears and drops back.
// where: x and z of its middle in sea space, z its size, w a number of its own. push: x and z of the way it all goes, metres a second; w its age in seconds.
// ring: x and z of its long axis, z and w half its length and width. Crown.cs throws the loose drops by the same sums.
#define AHOY_CROWN_POURS 0.12      // for so many seconds water leaves the ring
#define AHOY_CROWN_FALLS 18.0

// How far this part of the ring throws, 0..1: fingers, uneven, the same all the way up.
float AhoyCrownFinger(float a, float own)
{
    return saturate(0.46 + 0.20 * sin(a * 3.0 + own * 5.1) + 0.18 * sin(a * 7.0 + own * 9.7) + 0.12 * sin(a * 13.0 + own * 3.3) + 0.07 * sin(a * 23.0 + own * 7.9));
}

// about: once round, 0..1. early: 1 for the first water out, at the rim, 0 for the last, at the foot. layer: 0 the outer sheet, 1 one inside it.
// fly: seconds in the air, metres above the sea. Sea space.
float3 AhoyCrownPoint(float about, float early, float layer, float4 where, float4 push, float4 ring, out float2 fly)
{
    float a = about * 6.2831853, own = where.w + layer * 1.7, finger = AhoyCrownFinger(a, own), wide = sqrt(where.z);
    float2 foot = ring.xy * (cos(a) * ring.z) + float2(ring.y, -ring.x) * (sin(a) * ring.w), away = foot / max(length(foot), 1e-3);
    float going = length(push.xy), lead = going > 0.01 ? dot(away, push.xy / going) * saturate(going) : 0.0;
    float flown = max(push.w - (1.0 - early) * AHOY_CROWN_POURS, 0.0);
    float up = (1.9 + 2.1 * wide) * (0.50 + 0.70 * finger) * lerp(0.35, 1.0, early) * (1.0 + 0.35 * lead) * (1.0 - 0.30 * layer);
    float2 along = away * ((0.55 + 0.85 * finger) * wide * (1.0 - 0.45 * layer)) + push.xy;
    foot = where.xy + foot * (1.0 - 0.25 * layer); float2 xz = foot + along * flown;
    float y = _AhoySea.x + AhoyWaveHeight(foot, 1.0) + up * flown - 0.5 * AHOY_CROWN_FALLS * flown * flown;
    fly = float2(flown, y - _AhoySea.x - AhoyWaveHeight(xz, 1.0));
    return float3(xz.x, y, xz.y);
}

// How much water there is here (x) and how white it is (y).
float2 AhoyCrownWater(float about, float early, float layer, float4 where, float2 fly)
{
    // Cells drawn out along the way the water flies: whole at first, then holes open between the strings, then the strings break into beads.
    float2 at = float2(about * 5.0 + layer * 0.37 + where.w * 0.13, early * 0.22 + where.w * 0.31);
    float4 broad = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, at), fine = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, at * float2(3.0, 5.0) + 0.41);
    float strings = broad.a * 0.40 + broad.g * 0.22 + fine.a * 0.30 + fine.g * 0.20;
    float torn = saturate(fly.x / (0.24 + 0.08 * where.z)), ragged = early * early; ragged *= ragged;
    float need = lerp(0.12, 0.86, torn * (1.5 - 0.5 * torn)) + 0.45 * ragged;                // the rim is torn from the start
    float left = smoothstep(need, need + 0.20, strings) * smoothstep(-0.05, 0.04, fly.y) * smoothstep(1.0, 0.90, early);
    float white = saturate(1.15 - 1.6 * (strings - need)) * (0.55 + 0.45 * fine.g) + 0.25 * torn;       // where it is thickest it stays clear
    return float2(left * lerp(0.30, 0.88, saturate(white)), saturate(white));
}

// Thin water lets the sky through and shines; where it tears it is white. n either way round.
float3 AhoyCrownShade(float3 pos, float3 n, float3 eye, float white)
{
    float3 toEye = eye - pos; float dist = length(toEye); float3 v = toEye / dist;
    n = dot(n, v) < 0.0 ? -n : n;
    float through = pow(saturate(dot(-v, _AhoySun.xyz)), 6.0);
    float3 light = _AhoySunColor.rgb * saturate(_AhoySun.y + 0.25) * (0.45 + 0.10 * dot(n, _AhoySun.xyz) + 0.4 * through) + AhoySkyReflect(float3(0, 1, 0), 1.0) * 0.95;
    float3 r = AhoyToSea(reflect(-v, n)); r.y = max(r.y, 0.03);
    float3 thin = float3(0.10, 0.34, 0.31) * light + AhoySkyReflect(r, 0.3) * (0.08 + 0.92 * pow(1.0 - saturate(dot(n, v)), 5.0));
    return AhoyHaze(lerp(thin, float3(0.74, 0.92, 0.97) * light, white), AhoyToSea(-v), dist);
}
#endif
