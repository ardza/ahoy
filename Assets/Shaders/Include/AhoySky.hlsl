#ifndef AHOY_SKY_INCLUDED
#define AHOY_SKY_INCLUDED
#include "AhoyGlobals.hlsl"
// Paints the storm. Used by the sky baker (a strip a frame), never per screen pixel.

static const float CLOUD_BASE = 900.0;
static const float CLOUD_TOP = 2900.0;

float3 AhoyClearSky(float3 d, float3 sun)
{
    float2 az = normalize(d.xz + 1e-4);
    float toward = saturate(dot(az, normalize(sun.xz)) * 0.5 + 0.5);
    float y = saturate(d.y);
    float3 zenith = float3(0.022, 0.120, 0.165);
    float3 cool = lerp(float3(0.10, 0.31, 0.34), float3(0.20, 0.44, 0.43), toward);
    float3 amber = float3(1.15, 0.52, 0.15);
    float3 gold = float3(0.50, 0.42, 0.24);
    float3 low = lerp(cool, gold, pow(toward, 9.0) * 0.8);
    low = lerp(low, amber, pow(toward, 22.0) * exp(-y * 8.0));
    float3 c = lerp(low, zenith, 1.0 - exp(-y * 3.4));
    float g = saturate(dot(d, sun));
    c += float3(1.5, 0.74, 0.24) * (pow(g, 14.0) * 0.16 + pow(g, 90.0) * 0.7 + pow(g, 600.0) * 3.0);
    return c;
}

// Big rounded masses with soft edges: painted clouds, not photographed ones.
float AhoyCloudShape(float3 p, float open, float detail)
{
    float h = saturate((p.y - CLOUD_BASE) / (CLOUD_TOP - CLOUD_BASE));
    float2 q = p.xz + _AhoySea.w * float2(20.0, 13.0) + h * float2(1500.0, 900.0);
    float cover = SAMPLE_TEXTURE2D_LOD(_AhoyCloudTex, sampler_AhoyCloudTex, q / 13000.0, 0).r;
    float mass = SAMPLE_TEXTURE2D_LOD(_AhoyCloudTex, sampler_AhoyCloudTex, q.yx / 6100.0 + h * 0.05, 0).r;
    float d = cover * 0.60 + mass * 0.60 - 0.09 - open;
    // flat dark bottoms, heaped tops
    d -= 0.55 * h * h + (1.0 - smoothstep(0.0, 0.09, h)) * 0.35;
    if (detail > 0.0)
    {
        // two slices of the billow texture, blended by height, stand in for a 3D texture
        float s = h * 7.0;
        float i = floor(s);
        float2 u = q / 3600.0;
        float n0 = SAMPLE_TEXTURE2D_LOD(_AhoyCloudTex, sampler_AhoyCloudTex, u + AhoyHash2(float2(i, 3.7)), 0).g;
        float n1 = SAMPLE_TEXTURE2D_LOD(_AhoyCloudTex, sampler_AhoyCloudTex, u + AhoyHash2(float2(i + 1.0, 3.7)), 0).g;
        float n = lerp(n0, n1, smoothstep(0.0, 1.0, s - i));
        d -= (1.0 - n) * 0.46 * detail;
    }
    return saturate(d * 2.4);
}

float4 AhoyPaintSky(float3 d, float3 sun, float violence)
{
    float3 sky = AhoyClearSky(d, sun);
    float2 az = normalize(d.xz + 1e-4);
    float toward = saturate(dot(az, normalize(sun.xz)) * 0.5 + 0.5);
    // The warm break: cloud thins out low down on the sun's side.
    float open = smoothstep(0.34, 0.06, d.y) * smoothstep(0.5, 0.95, toward) * lerp(0.75, 0.55, violence);
    open += 0.10 - violence * 0.16;

    // Curved shell, so the deck of cloud comes down to the horizon.
    const float R = 260000.0;
    float b = d.y * R;
    float t0 = -b + sqrt(b * b + CLOUD_BASE * (2.0 * R + CLOUD_BASE));
    float t1 = -b + sqrt(b * b + CLOUD_TOP * (2.0 * R + CLOUD_TOP));
    t1 = min(t1, t0 + 9000.0);
    const int STEPS = 36;
    float dt = (t1 - t0) / STEPS;
    float t = t0 + dt * SAMPLE_TEXTURE2D_LOD(_AhoyCloudTex, sampler_AhoyCloudTex, AhoySkyUV(d) * 4.0, 0).a;
    float trans = 1.0;
    float3 sum = 0;
    float mu = dot(d, sun);
    float phase = 0.17 + 1.15 * pow(saturate(mu * 0.5 + 0.5), 7.0) + 2.0 * pow(saturate(mu), 40.0);
    float3 sunLight = float3(1.45, 0.70, 0.27);
    float3 topLight = float3(0.085, 0.33, 0.37);
    float3 baseLight = lerp(float3(0.018, 0.090, 0.115), float3(0.085, 0.100, 0.095), pow(toward, 6.0));
    float depth = 0, weight = 0;
    [loop] for (int i = 0; i < STEPS; i++)
    {
        float3 p = d * t;
        float h = length(float3(p.x, p.y + R, p.z)) - R;
        float3 q = float3(p.x, h, p.z);
        float dens = AhoyCloudShape(q, open, 1.0);
        if (dens > 0.002)
        {
            float shade = 0;
            for (int j = 1; j <= 3; j++)
                shade += AhoyCloudShape(q + sun * (130.0 * j * j) + float3(0, 40.0 * j, 0), open, 0.35) * (130.0 * j);
            float hh = saturate((h - CLOUD_BASE) / (CLOUD_TOP - CLOUD_BASE));
            float light = exp(-shade * 0.0065) + 0.22 * exp(-shade * 0.0013);
            float powder = 1.0 - exp(-dens * 5.0);
            float3 c = sunLight * (light * phase * powder);
            c += lerp(baseLight, topLight, hh) * (0.55 + 0.45 * (1.0 - dens));
            float a = 1.0 - exp(-dens * dt * 0.0046);
            sum += trans * a * c;
            weight += trans * a; depth += trans * a * t;
            trans *= 1.0 - a;
            if (trans < 0.01) break;
        }
        t += dt;
    }
    // Far cloud melts into the haze behind it.
    float fade = exp(-(weight > 1e-3 ? depth / weight : 30000.0) / 12500.0);
    float3 cloud = weight > 1e-3 ? sum / weight : 0;
    float3 hazy = lerp(sky * float3(0.80, 0.90, 0.90), cloud, fade);
    float3 col = lerp(sky, hazy, weight);
    // Rain curtains hanging from the dark side.
    float curtain = SAMPLE_TEXTURE2D_LOD(_AhoyCloudTex, sampler_AhoyCloudTex, float2(atan2(d.z, d.x) / AHOY_PI * 1.5, d.y * 0.25 + 0.1), 0).r;
    float veil = smoothstep(0.42, 0.85, curtain) * smoothstep(0.34, 0.02, d.y) * (1.0 - toward * 0.8);
    col = lerp(col, float3(0.055, 0.19, 0.22), veil * 0.55 * (0.6 + 0.4 * violence));
    return float4(col, 1.0 - weight);
}

// One forked bolt between cloud and sea. p.x along the horizon, p.y up, both roughly radians.
float AhoyBolt(float2 p, float seed)
{
    float glow = 0;
    float top = 0.34;
    for (int b = 0; b < 3; b++)
    {
        float start = b == 0 ? top : 0.12 + 0.09 * b;
        float lean = b == 0 ? 0.0 : (b == 1 ? 0.55 : -0.7);
        float y = clamp(p.y, b == 0 ? 0.0 : start - 0.12, start);
        float x = 0, a = 0.035, f = 9.0;
        for (int o = 0; o < 4; o++)
        {
            float k = (top - y) * f + seed * 7.13 + o * 3.1;
            float i = floor(k);
            x += a * (lerp(AhoyHash2(float2(i, seed)).x, AhoyHash2(float2(i + 1.0, seed)).x, frac(k)) - 0.5) * 2.0;
            a *= 0.5; f *= 2.1;
        }
        x += lean * (start - y);
        float d = length(p - float2(x, y));
        glow += (b == 0 ? 1.0 : 0.45) * (0.0009 / (d + 0.0006));
    }
    return glow;
}

// What the camera sees when it looks at the sky. dirSea is normalised.
float3 AhoySkyView(float3 d)
{
    float4 s = AhoySkySample(d, 0);
    float3 c = s.rgb;
    float g = dot(d, _AhoySunSea.xyz);
    // a big soft storybook sun
    c += float3(7.0, 4.4, 1.9) * smoothstep(0.9975, 0.9988, g) * s.a * s.a;
    if (_AhoyFlash.w > 0.001)
    {
        float3 f = _AhoyFlash.xyz;
        float closeness = saturate(dot(normalize(float3(d.x, d.y * 0.6, d.z)), f));
        c += AHOY_FLASH_COLOR * _AhoyFlash.w * ((1.0 - s.a) * (pow(closeness, 5.0) * 0.75 * (0.25 + AhoyLuma(s.rgb) * 3.0) + 0.03) + pow(closeness, 40.0) * 0.12);
        float side = dot(d.xz, normalize(float2(-f.z, f.x)));
        if (closeness > 0.5) c += float3(3.2, 4.2, 5.0) * AhoyBolt(float2(side, d.y), floor(f.x * 97.0)) * _AhoyFlash.w * step(0.0, d.y);
    }
    return c;
}
#endif
