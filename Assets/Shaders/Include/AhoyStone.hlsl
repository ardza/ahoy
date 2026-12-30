#ifndef AHOY_STONE_INCLUDED
#define AHOY_STONE_INCLUDED
// The island's stone, on its hills and on its loose rocks alike. Include after AhoyGlobals.hlsl. Seen from the side it faces, so
// nothing is stretched on a cliff. Two sizes: blocks one could step on, and great ledges that carry it from afar, where the
// small ones would only show that they repeat.
TEXTURE2D(_AhoyRockTex);    // RG slope, B height, A tone

float3 AhoyRgb(uint c) { float3 s = float3(c >> 16 & 255, c >> 8 & 255, c & 255) / 255.0; return s * (s * (s * 0.305306011 + 0.682171111) + 0.012522878); }

struct AhoyStoneAt { float3 colour, slope; float height, tone; };

float4 AhoyStoneTaps(float3 q, float3 b, out float3 slope)
{
    float4 rx = SAMPLE_TEXTURE2D(_AhoyRockTex, sampler_AhoyCloudTex, q.zy), ry = SAMPLE_TEXTURE2D(_AhoyRockTex, sampler_AhoyCloudTex, q.xz), rz = SAMPLE_TEXTURE2D(_AhoyRockTex, sampler_AhoyCloudTex, q.xy);
    slope = float3(0, rx.g - 0.5, rx.r - 0.5) * b.x + float3(ry.r - 0.5, 0, ry.g - 0.5) * b.y + float3(rz.r - 0.5, rz.g - 0.5, 0) * b.z;
    return rx * b.x + ry * b.y + rz * b.z;
}

// p, n: place in metres and normal in the thing's own space. size: metres one tile of the smaller blocks spans.
AhoyStoneAt AhoyStone(float3 p, float3 n, float size, float dist)
{
    float3 b = pow(abs(n), 5.0);
    b /= b.x + b.y + b.z;
    float3 s1, s2;
    float4 wander = SAMPLE_TEXTURE2D(_AhoyCloudTex, sampler_AhoyCloudTex, float2(p.x + p.z * 0.6, p.y * 1.7 - p.z * 0.8) / (size * 3.1));
    float4 r = AhoyStoneTaps(p * float3(1.0, 1.75, 1.0) / size, b, s1);
    // turned and stretched, so its lines never fall in with the small one's
    float3 q = float3(p.x * 0.83 + p.z * 0.56, p.y * 2.3 + (p.x - p.z) * 0.16, p.z * 0.83 - p.x * 0.56) / (size * 3.7) + wander.x * 0.10;
    float4 R = AhoyStoneTaps(q, b, s2);
    float far = saturate(dist / (size * 11.0));
    float fine = lerp(1.0, 0.35, far), broad = lerp(0.55, 1.0, far);
    AhoyStoneAt o;
    o.height = saturate(0.5 + (r.b - 0.5) * fine * 0.8 + (R.b - 0.5) * broad * 0.9);
    o.tone = saturate(0.5 + (r.a - 0.5) * fine + (R.a - 0.5) * broad + (wander.y - 0.5) * 0.5);
    o.slope = s1 * fine + float3(s2.x * 0.83 - s2.z * 0.56, s2.y, s2.z * 0.83 + s2.x * 0.56) * broad * 0.9;
    float bed = sin(p.y * 13.7 / size + wander.x * 5.0 + p.x * 0.6 / size) * 0.5 + 0.5;     // layers, not quite level
    o.colour = lerp(AhoyRgb(0x4E4742), AhoyRgb(0x8F7E6B), saturate(bed * 0.38 + o.tone * 1.0 - 0.12 + (wander.z - 0.5) * 0.7));
    o.colour *= 0.50 + 0.72 * o.height;
    return o;
}
#endif
