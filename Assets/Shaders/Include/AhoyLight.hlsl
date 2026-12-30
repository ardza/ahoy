#ifndef AHOY_LIGHT_INCLUDED
#define AHOY_LIGHT_INCLUDED
#include "AhoyWater.hlsl"
#include "AhoyCave.hlsl"
// The painted-film look for everything solid: soft wrapped light, warm bounce, clean rim, rain-wet surfaces.

struct AhoySurf
{
    float3 pos;         // ship space
    float3 albedo;
    float3 normal;
    float3 geoNormal;
    float metallic;
    float rough;        // perceptual
    float occlusion;
    float skin;
    float cloth;
    float through;      // light leaking through thin things (sails, hair)
    float rim;
    float indoors;
    float wet;
    float cave;         // 0 in the open .. 1 no daylight .. 2 none at all
};

// Rings from raindrops on a flat wet surface: returns a slope.
float2 AhoyRainRings(float2 p, float t)
{
    float2 s = 0;
    for (int i = 0; i < 2; i++)
    {
        float2 q = p * (i == 0 ? 3.1 : 4.7) + i * 17.3;
        float2 cell = floor(q);
        float2 h = AhoyHash2(cell + i * 31.0);
        float age = frac(t * (0.9 + h.x * 0.6) + h.y);
        float2 d = frac(q) - 0.5 - (h - 0.5) * 0.4;
        float l = length(d) + 1e-4;
        float ring = l - age * 0.42;
        s += d / l * sin(ring * 42.0) * exp(-ring * ring * 260.0) * (1.0 - age) * step(l, 0.48);
    }
    return s;
}

// Rain, spray and the waterline: darker, glossier, with a film that runs downhill when the sea comes aboard.
void AhoyWeather(inout AhoySurf s, float porous, float response, float dist)
{
    float3 up = _AhoyUp.xyz;
    float facing = dot(s.geoNormal, up);
    float level = smoothstep(0.55, 0.9, facing);
    float open = (1.0 - s.indoors) * saturate(1.0 - s.cave * 3.0);
    float rain = _AhoyUp.w * open * lerp(0.45, 1.0, saturate(facing * 0.6 + 0.4));
    float under = AhoyDepthUnder(s.pos);
    float dry = saturate(1.0 - under * 6.0);      // no rain rings or running water on what is already under
    rain *= lerp(1.0, dry, step(0.0, under));
    // Soaked below the waterline and for a hand's breadth above it, with a soft uneven edge.
    float blotch = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, (s.pos.xz + s.pos.y * 0.7) / 2.3).b;
    float soak = smoothstep(-0.55, -0.05, under + (blotch - 0.5) * 0.4);
    float wet = saturate(max(rain, soak)) * response;

    float3 sea = AhoyToSea(s.pos);
    float puddle = SAMPLE_TEXTURE2D(_AhoyCloudTex, sampler_AhoyCloudTex, sea.xz / 7.0).r;
    puddle = smoothstep(0.52, 0.66, puddle + _AhoyState.y * 0.45) * level * rain;

    if (dist < 22.0 && level * rain > 0.01)
    {
        float2 ring = AhoyRainRings(sea.xz, _AhoySea.w) * (0.10 + 0.22 * puddle) * rain * saturate(1.4 - dist / 16.0);
        s.normal = normalize(lerp(s.normal, up, puddle * 0.85) + AhoyToShip(float3(ring.x, 0, ring.y)) * level);
    }
    // Sheets of water sliding across the deck with the heel of the ship.
    float foam = 0;
    float sheet = _AhoyState.y * level * open * step(s.pos.y, 0.4) * step(-0.6, s.pos.y) * dry;
    if (sheet > 0.01)
    {
        float3 down = -up + s.geoNormal * dot(up, s.geoNormal);
        float2 dir = normalize(down.xz + 1e-4);
        float2 q = float2(dot(s.pos.xz, dir), dot(s.pos.xz, float2(-dir.y, dir.x)));
        float t = _AhoySea.w;
        float4 a = SAMPLE_TEXTURE2D(_AhoyWaterTex, sampler_AhoyWaterTex, float2(q.x / 4.2 - t * 0.62, q.y / 2.6));
        float3 f = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, float2(q.x / 7.5 - t * 0.36, q.y / 3.6)).rgb;
        float film = smoothstep(0.35, 0.75, f.b + sheet * 0.55 - 0.15);
        float2 sl = (a.xy * 2.0 - 1.0) * 0.22;
        float3 side = float3(-dir.y, 0, dir.x);
        s.normal = normalize(lerp(s.normal, s.geoNormal - float3(dir.x, 0, dir.y) * sl.x - side * sl.y, film * 0.9));
        puddle = max(puddle, film);
        foam = smoothstep(0.90, 0.95, f.r) * film * smoothstep(0.35, 0.8, sheet);
    }
    wet = max(wet, puddle * response);
    float luma = AhoyLuma(s.albedo);
    float3 soaked = lerp(luma.xxx, s.albedo, 1.22) * lerp(1.0, 0.60, porous);
    s.albedo = lerp(s.albedo, max(soaked, 0.0), wet * (1.0 - s.metallic * 0.7));
    s.albedo = lerp(s.albedo, float3(0.70, 0.84, 0.84), foam * 0.8);
    s.rough = lerp(s.rough, min(s.rough, lerp(0.42, 0.28, level)), wet * 0.85);
    s.rough = lerp(s.rough, 0.10, puddle * response * (1.0 - foam));
    s.wet = wet;
}

// Bevels thinner than a pixel sparkle as the camera moves. Where the normal changes a lot within a pixel, spread the
// highlight instead (after Tokuyoshi and Kaplanyan). Pixel shaders only, outside any branch.
void AhoyCalmSparkle(inout AhoySurf s)
{
    float3 dx = ddx(s.normal), dy = ddy(s.normal);
    float kernel = min(0.5 * (dot(dx, dx) + dot(dy, dy)), 0.22);
    float a = s.rough * s.rough;
    s.rough = sqrt(sqrt(saturate(a * a + kernel)));
}

float3 AhoyF0(AhoySurf s) { return lerp(0.04, s.albedo, s.metallic); }

// One light. atten carries distance and shadow.
float3 AhoyDirect(AhoySurf s, float3 v, float3 l, float3 color, float atten)
{
    float raw = dot(s.normal, l);
    float w = 0.18 + 0.27 * s.skin + 0.20 * s.cloth;
    float ndl = saturate((raw + w) / (1.0 + w));
    ndl *= lerp(1.0, ndl, 0.35);
    // The terminator warms up instead of greying out; on skin it goes red, as if light crept in under it.
    float edge = saturate(1.0 - abs(raw - 0.05) * 2.6);
    float3 tint = lerp(float3(1.06, 0.98, 0.92), float3(1.55, 0.70, 0.52), s.skin);
    float3 dif = s.albedo * (1.0 - s.metallic) * ndl * lerp(1.0, tint, edge * (0.5 + 0.5 * s.skin));
    float back = saturate(-dot(s.geoNormal, l) * 0.8 + 0.2) * s.through;
    dif += s.albedo * s.albedo * back * 0.9;

    float3 h = normalize(l + v);
    float ndh = saturate(dot(s.normal, h)), ldh = saturate(dot(l, h)), ndv = saturate(dot(s.normal, v)) + 0.05;
    float a = max(s.rough * s.rough, 0.012);
    float3 f0 = AhoyF0(s);
    float3 f = f0 + (1.0 - f0) * pow(1.0 - ldh, 5.0);
    float vis = 0.25 / lerp(max(ldh * ldh, 0.05), 1.0, a);
    float3 spec = f * min(AhoyGGX(ndh, max(s.rough, 0.11)) * vis, 24.0) * saturate(raw * 3.0);
    // cloth: soft fuzz instead of shine
    float sheen = pow(1.0 - ndv, 3.0) * s.cloth * (1.0 - s.wet * 0.7);
    spec = lerp(spec, spec * 0.35 + s.albedo * sheen * ndl * 0.7, s.cloth);
    return (dif + spec) * color * atten;
}

// The sun, which stays outside a cave, and the daylight that falls down its crack instead.
float3 AhoySunlight(AhoySurf s, float3 v, float3 l, float3 color, float atten)
{
    [branch] if (s.cave <= 0.0) return AhoyDirect(s, v, l, color, atten);
    float3 col = AhoyDirect(s, v, l, color, atten * AhoyCaveSun(s.cave));
    [branch] if (_AhoyCaveCrack.w > 0.0 && s.cave > 0.3)
    {
        float falls = AhoyCrackFalls(s.pos);
        [branch] if (falls > 0.0) col += AhoyDirect(s, v, -_AhoyCaveBeam.xyz, AhoyCrackColour(), falls);
    }
    return col;
}

// Light from everywhere else: the storm sky, the sea below it, warm bounce, and lamplit rooms.
float3 AhoyAmbient(AhoySurf s, float3 v, float ao)
{
    float3 n = AhoyToSea(s.normal);
    float top = n.y * 0.5 + 0.5;
    float lod = _AhoySkyBlend.y;
    float3 sky = AhoySkySample(float3(n.x, abs(n.y) + 0.25, n.z), lod - 1.2).rgb;
    float3 zen = AhoySkySample(float3(0, 1, 0), lod - 1.0).rgb;
    float3 sea = AhoyDrain(float3(0.012, 0.085, 0.100), 0.16);
    float3 outside = lerp(sea, lerp(sky, zen, 0.35) * 1.25, smoothstep(0.05, 0.95, top));
    // sun-warmed deck and sails throwing light back up
    outside += _AhoySunColor.rgb * float3(0.055, 0.034, 0.020) * (1.0 - top) + _AhoySunColor.rgb * 0.018;
    float close = saturate(dot(n, _AhoyFlash.xyz) * 0.5 + 0.5);
    outside += AHOY_FLASH_COLOR * _AhoyFlash.w * close * lerp(0.28, 0.10, _AhoyNight.x);
    float lamp = AhoyLampLevel(s.pos);
    float3 room = lerp(lerp(AhoyGrey(float3(0.014, 0.040, 0.052)) * (1.0 + 1.0 * _AhoyNight.z), 0.018, _AhoyNight.x), float3(0.160, 0.082, 0.032), lamp) * (0.7 + 0.5 * top);
    float3 amb = lerp(outside, room, s.indoors);
    float day = 1.0;
    [branch] if (s.cave > 0.0) { day = AhoyCaveDay(s.cave); amb = amb * day + AhoyCaveRest(s.pos, s.normal, s.cave); }
    // creases go warm and dark, not grey
    float o = saturate(ao);
    float3 aoTint = pow(float3(o, o, o), float3(0.85, 1.0, 1.08));
    float3 col = s.albedo * (1.0 - s.metallic) * amb * aoTint;

    float3 r = reflect(-v, s.normal);
    float3 rs = AhoyToSea(r);
    float ndv = saturate(dot(s.normal, v));
    float3 env = rs.y < 0 ? lerp(AhoySkyReflect(float3(rs.x, 0.02, rs.z), 0.6), sea * 1.5, saturate(-rs.y * 2.5)) : AhoySkyReflect(rs, saturate(s.rough * 1.1));
    env = lerp(env, room * 1.5, s.indoors);
    env = env * day + (1.0 - day) * amb * 0.8;                       // wet rock in the dark mirrors only what there is
    float3 f0 = AhoyF0(s);
    float gloss = 1.0 - s.rough;
    float3 fr = f0 + (max(gloss.xxx, f0) - f0) * pow(1.0 - ndv, 5.0);
    col += env * fr * lerp(1.0, o, 0.8) * lerp(1.0, 0.4, s.cloth);

    // Rim: a clean teal edge from the sky behind, so figures pop off the background.
    float rim = pow(1.0 - ndv, 3.5) * s.rim * smoothstep(-0.3, 0.5, n.y) * o;
    col += rim * lerp(sky * 1.7 + _AhoySunColor.rgb * 0.05, room, s.indoors) * (0.03 + 0.97 * day) * lerp(0.35, 1.0, 1.0 - s.metallic);
    return col;
}

// Lamplit air: rooms seen from outside glow, the way a lit doorway does in a dark street.
float3 AhoyRoomGlow(float3 col, float3 pos, float3 eye)
{
    float outside = 1.0 - AhoyIndoors(eye);
    float cabin = saturate((_AhoyBoxMax[0].z - pos.z) * 4.0) * (1.0 - exp((pos.z - _AhoyBoxMax[0].z) * 0.42));
    float galley = saturate((pos.z - _AhoyBoxMin[1].z) * 4.0) * (1.0 - exp((_AhoyBoxMin[1].z - pos.z) * 0.42));
    float amount = (pos.y > lerp(0.0, 0.25, _AhoyNight.x) ? max(cabin * _AhoyLamps.x, galley * _AhoyLamps.y * (1.0 - 0.85 * step(0.9, _AhoyNight.x))) : 0.0) * outside;
    return lerp(col, float3(1.75, 0.92, 0.30), amount * 0.75);
}
#endif
