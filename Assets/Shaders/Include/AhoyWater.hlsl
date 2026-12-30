#ifndef AHOY_WATER_INCLUDED
#define AHOY_WATER_INCLUDED
#include "AhoyGlobals.hlsl"
#include "AhoyShore.hlsl"
#include "AhoyShark.hlsl"
// Sea shading, in sea space (y is real up). Big smooth translucent rollers with ribbon foam.

struct AhoySeaPoint
{
    float3 normal;     // with fine detail
    float3 swell;      // waves only
    float crest;       // 0 trough .. 1 top of the tallest wave
    float foam;        // hard-edged foam cover
    float soft;        // milky water under and around the foam
    float edge;         // 1 nearly everywhere .. 0 where it thins out to nothing on a beach
    float2 shape;      // the shark's dark shape on this line of sight, set by the sea shader
    float calm;        // how smooth it has gone where the shark went down
};

// Two crossing layers of rounded ripples. Never geometry, so the water stays where gameplay thinks it is.
float2 AhoyRipples(float2 xz, float dist)
{
    float t = _AhoySea.w;
    float2 a = SAMPLE_TEXTURE2D(_AhoyWaterTex, sampler_AhoyWaterTex, float2(dot(xz, float2(0.8, 0.6)), dot(xz, float2(-0.6, 0.8))) / 13.0 - float2(t * 0.075, 0.01 * t)).xy * 2.0 - 1.0;
    float2 b = SAMPLE_TEXTURE2D(_AhoyWaterTex, sampler_AhoyWaterTex, float2(dot(xz, float2(0.2, 0.98)), dot(xz, float2(-0.98, 0.2))) / 5.6 - float2(t * 0.11, -0.016 * t)).xy * 2.0 - 1.0;
    float2 s = float2(a.x * 0.8 - a.y * 0.6, a.x * 0.6 + a.y * 0.8) * 0.15;
    s += float2(b.x * 0.2 - b.y * 0.98, b.x * 0.98 + b.y * 0.2) * 0.085 * saturate(1.3 - dist / 60.0);
    return s * lerp(0.75, 1.25, _AhoySea.z) * lerp(1.0, 0.35, saturate(dist / 260.0));
}

// Froth: how white a patch of foam is where there is "much" of it (0..1). Plenty is solid; less opens up into bubbles and
// lets the water through, then nothing. So no foam ends in a clean drawn line. skin: the bubble walls (0..1).
float AhoyFroth(float much, float skin, float blur)
{
    float need = 1.0 - much;
    return smoothstep(need - 0.22 - blur, need + 0.24 + blur, 0.14 + skin * 0.72) * smoothstep(0.02, 0.50, much);
}

// Loose bubbles, a few centimetres across, each in its own place in a grid (0..1). They fade out before they get too small
// to draw.
float AhoyBubbles(float2 xz, float dist)
{
    float2 g = float2(xz.x * 0.88 + xz.y * 0.47, xz.y * 0.88 - xz.x * 0.47) / 0.13, id = floor(g);
    float2 h = frac(sin(float2(dot(id, float2(127.1, 311.7)), dot(id, float2(269.5, 183.3)))) * 43758.5453);
    float size = 0.07 + 0.24 * h.x * h.y;
    float away = length(frac(g) - 0.5 - (h - 0.5) * 0.62);
    float aa = 0.05 + dist * 0.016;
    return (1.0 - smoothstep(size - aa, size + aa, away)) * step(0.45, frac(h.x * 7.3 + h.y * 3.1)) * saturate(1.3 - dist / 16.0);
}

// Ribbon foam: torn strings that thicken towards the crests. Their width swells and shrinks along the way, long pieces are
// missing, and the ends go to bubbles. clot: noise of a metre or so, for the swelling.
float AhoyRibbons(float2 xz, float4 wave, float crest, float dist, float skin, float clot)
{
    float t = _AhoySea.w;
    // foam is dragged up the faces, which bends the lines along each roller
    float2 p = xz - wave.xy * 1.6 + float2(t * 0.42, t * 0.30);
    float3 big = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, p / 17.0).rgb;
    float fine = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, p / 19.0 + float2(0.31, 0.63) - t * 0.004).a;
    float3 broken = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, p / 41.0 + t * 0.003).rgb;
    float w = saturate(crest * 1.25 - 0.18) * (0.35 + 0.65 * _AhoySea.z);
    float far = saturate(dist / 90.0);
    float vary = smoothstep(0.40, 0.66, big.g * 0.65 + broken.g * 0.35) * lerp(0.15, 1.35, smoothstep(0.34, 0.66, clot));
    float wideA = lerp(0.05, 0.20, w) * smoothstep(0.42, 0.72, broken.b) * vary;
    float wideB = lerp(0.02, 0.17, w) * smoothstep(0.52, 0.80, 1.0 - broken.b) * vary;
    float muchA = saturate(1.0 - (1.0 - big.r) / max(wideA, 0.001)) * smoothstep(0.0, 0.07, wideA);
    float muchB = saturate(1.0 - (1.0 - fine) / max(wideB, 0.001)) * smoothstep(0.0, 0.07, wideB);
    float f = AhoyFroth(max(muchA, muchB * 0.9) * lerp(0.70, 0.95, clot), skin, far * 0.25);
    return f * smoothstep(0.02, 0.30, w) * saturate(1.15 - dist / 420.0) * 0.9;
}

AhoySeaPoint AhoySeaAt(float3 posSea, float hullDist, float touch, float dist)
{
    AhoySeaPoint o;
    float2 xz = posSea.xz;
    float4 w = AhoyWaveSlope(xz);
    float total = max(_AhoyState.w, 0.01);
    float crest = saturate(w.z / total * 0.62 + 0.5);
    o.swell = normalize(float3(-w.x, 1.0, -w.y));
    float2 r = AhoyRipples(xz, dist);
    o.crest = crest;
    o.shape = 0.0;

    float t = _AhoySea.w;
    float3 n = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, xz / 9.0 + float2(t * 0.03, -t * 0.02)).rgb;
    float2 skins = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, xz / 1.7 + (n.gb - 0.5) * 0.16 + float2(-t * 0.012, t * 0.017)).ra;
    float skin = max(skins.y, skins.x * 0.8);                    // walls of small bubbles, some big ones among them
    float foam = AhoyRibbons(xz, w, crest, dist, skin, n.g);
    float soft = 0;
    o.calm = _AhoySlick.w > 0.0 ? AhoyCalm(xz, n.b - 0.5) : 0.0;
    r *= 1.0 - 0.85 * o.calm;

    // Rounded white lip where a big wave is about to topple.
    float lip = smoothstep(0.86, 0.98, crest + (n.b - 0.5) * 0.12) * (0.25 + 0.75 * _AhoySea.z);
    foam = max(foam, smoothstep(0.42, 0.60, lip * (0.45 + n.g * 0.75)));
    soft = max(soft, lip * 0.55);
    // A gale: no neat lines. Breaking crests go solid white with ragged edges, and their spume is dragged out in long broken
    // streaks down the wind that die away in the troughs.
    float gale = max(_AhoyNight.x, saturate(_AhoyNight.z * 1.3 - 0.4) * 0.75);
    [branch] if (gale > 0.0)
    {
        float2 q = float2(dot(xz, float2(0.83, 0.55)), dot(xz, float2(-0.55, 0.83)));
        q.y += (n.b - 0.5) * 1.1;                                  // so the streaks waver
        float clump = SAMPLE_TEXTURE2D(_AhoyCloudTex, sampler_AhoyCloudTex, float2(q.x / 34.0 - t * 0.030, q.y / 15.0)).r;
        float drag = SAMPLE_TEXTURE2D(_AhoyCloudTex, sampler_AhoyCloudTex, float2(q.x / 30.0 - t * 0.055, q.y / 3.6)).g;
        float shred = SAMPLE_TEXTURE2D(_AhoyCloudTex, sampler_AhoyCloudTex, float2(q.x / 7.5 - t * 0.14, q.y / 1.7)).g;
        float top = smoothstep(0.70, 1.0, crest + (clump - 0.5) * 0.60);
        float white = smoothstep(0.40, 0.66, top * (0.12 + shred * 0.72 + drag * 0.45)) * lerp(0.45, 1.0, smoothstep(0.35, 0.65, shred));
        float tail = smoothstep(0.34, 0.80, crest + (clump - 0.5) * 0.4) * smoothstep(1.02, 1.30, drag + shred * 0.62) * 0.62;
        tail *= saturate(1.2 - dist / 160.0);
        foam *= 1.0 - gale;
        foam = max(foam, max(white, tail) * gale);
        soft = max(soft * (1.0 - gale * 0.85), top * 0.25 * gale);
    }

    foam *= 1.0 - 0.9 * o.calm;
    [branch] if (_AhoyShark.w > 0.0)
    {
        float2 slope = 0.0;
        float2 wake = AhoySharkWake(xz, n, SAMPLE_TEXTURE2D_LOD(_AhoyFoamTex, sampler_AhoyFoamTex, xz / 3.1, 0).a, slope) * _AhoyShark.w;
        r += slope * _AhoyShark.w;
        o.swell = normalize(o.swell - float3(slope.x, 0.0, slope.y) * _AhoyShark.w);
        foam = max(foam, wake.x); soft = max(soft, wake.y);
        [branch] if (_AhoyRings[0].w + _AhoyRings[1].w > 0.0) { float2 left = AhoyLeft(xz, n) * _AhoyShark.w; foam = max(foam, AhoyFroth(left.x, skin, 0.03)); soft = max(soft, left.y); }
    }
    o.normal = normalize(float3(-w.x - r.x, 1.0, -w.y - r.y));

    // Around the hull and the raft: a ragged brim of froth, and now and then a torn patch of it that drifts off and dissolves.
    // (water that has come over the rail counts its distance inwards, so the deck gets a foam edge, not a white sheet)
    float d = min(max(hullDist, -3.0 * (hullDist + 0.36)), AhoyRaftDistance(xz) + 0.1);
    // In a calm there is only a narrow lace about the raft, so that one can see down into the water beside it.
    float rough = saturate(_AhoySea.z * 1.6 + _AhoyNight.x);
    float wob = d + ((n.b - 0.5) * 1.5 + (n.g - 0.5) * 0.45) * lerp(0.5, 1.0, rough) + sin(t * 1.4 + xz.x * 0.5) * 0.12;
    // Broad noise that says where along the side there is foam at all: about half of the way round has next to none.
    float2 place = xz / 23.0 + float2(t * 0.006, t * 0.004);
    float along = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, place).g;
    float brim = lerp(0.10, 0.30, rough) + lerp(0.62, 0.45, rough) * smoothstep(0.42, 0.68, along);
    float edge = AhoyFroth(saturate(1.05 - max(wob, 0.0) / brim) * lerp(0.74, 0.95, rough) * lerp(smoothstep(0.30, 0.52, along), 1.0, rough * 0.7), skin, 0.0);
    // water that has come aboard is mostly clear, with broken ribbons
    edge *= lerp(1.0, smoothstep(0.56, 0.68, n.g), step(hullDist, -0.05));
    // One patch at a time drifts outwards: it is thrown off at another place each time, spreads, thins and falls to bubbles.
    float turn = t * 0.11, ring = frac(turn);
    float lot = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, xz / 19.0 + floor(turn) * float2(0.37, 0.61)).b;
    float gone = abs(d + (n.b - 0.5) * 2.2 + (n.g - 0.5) * 0.9 - lerp(0.4, 2.5, ring)) / (lerp(0.22, 0.60, ring) * (0.3 + 1.4 * n.g));
    float shed = saturate(1.0 - gone) * smoothstep(0.53, 0.74, lot) * smoothstep(0.0, 0.12, ring) * (1.0 - ring) * 1.1;
    foam = max(foam, max(edge, AhoyFroth(saturate(shed), skin, 0.05)));
    [branch] if (d < 3.4 && dist < 21.0)
    {
        // bubbles that have come loose lie thickest just outside the froth
        float strew = max(saturate(1.25 - max(wob, 0.0) / (brim * 1.9)) * smoothstep(0.34, 0.56, along), saturate(1.5 - gone * 0.8) * smoothstep(0.48, 0.66, lot) * smoothstep(0.0, 0.12, ring) * (1.0 - ring));
        foam = max(foam, AhoyBubbles(xz + (n.gb - 0.5) * 0.9 + float2(-t * 0.05, t * 0.04), dist) * smoothstep(0.15, 0.55, strew * (0.5 + n.g)) * 0.55);
    }
    soft = max(soft, 0.75 * (1.0 - smoothstep(0.2, 3.2, d + (n.b - 0.5))));
    o.edge = 1.0;
    // Anything else that breaks the surface gets a thin outline.
    float aboard = step(hullDist, -0.36);
    float outline = 1.0 - smoothstep(0.10, 0.22, touch + (n.g - 0.5) * 0.12 + aboard * 0.05);
    outline *= lerp(1.0, smoothstep(0.48, 0.60, n.g), aboard);
    outline *= lerp(smoothstep(0.42, 0.78, skin * 0.45 + n.g * 0.75), 1.0, rough);     // in a calm it is broken too
    // The beach: no hard outline where the sea thins out over sand, because the ground shader draws the wash there. Instead
    // low rollers come in over the shallows, steepen, turn white and run out just as that wash starts up the sand.
    float bed = _AhoySea.x + w.z - AhoyShoreHeight(xz);          // metres of water here, by the island's map
    [branch] if (bed < 2.2)
    {
        outline *= smoothstep(0.10, 0.30, bed - touch);          // a stone or a leg still gets one
        float3 wash = AhoySwash(xz);
        float come = saturate((wash.y - 0.30) / 0.70);
        float at = lerp(0.95, 0.02, come) + (n.b - 0.5) * 0.13;   // depth where the roller is now
        float behind = bed - at;                                  // positive out to sea of it
        float4 lace = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, xz / 2.9 + float2(t * 0.02, -t * 0.015));
        float grown = smoothstep(0.15, 0.65, come);
        float thick = lerp(0.015, 0.055, grown) * (0.35 + 1.3 * n.g);
        float crestLine = smoothstep(-0.02, 0.015, behind) * (1.0 - smoothstep(thick * 0.6, thick, behind + (n.g - 0.5) * 0.06)) * smoothstep(0.34, 0.58, n.b * 0.45 + lace.g * 0.55 + grown * 0.16);
        float torn = smoothstep(0.86, 0.97, max(lace.r, lace.a) - (n.g - 0.5) * 0.16 + grown * 0.04) * smoothstep(0.55, 0.05, behind) * step(0.0, behind) * grown * smoothstep(0.38, 0.62, n.b * 0.5 + lace.g * 0.5) * 0.75;
        // what the last one left lies on the shallows for a while
        float left = smoothstep(0.88, 0.98, max(lace.r, lace.a) - (n.b - 0.5) * 0.2) * smoothstep(0.55, 0.10, bed) * (1.0 - smoothstep(0.0, 0.55, wash.y)) * smoothstep(0.40, 0.65, n.b);
        float ends = smoothstep(0.0, 0.05, bed);
        o.edge = smoothstep(0.0, 0.25, bed);
        foam = max(foam * smoothstep(0.3, 1.8, bed), max(max(crestLine * grown, torn), left * 0.7) * ends);
        soft = max(soft * smoothstep(0.2, 1.5, bed), 0.35 * grown * exp(-behind * behind * 14.0));
    }
    foam = max(foam, outline);
    o.foam = saturate(foam);
    o.soft = saturate(soft);
    return o;
}

float AhoyGGX(float ndh, float rough)
{
    float a = rough * rough; float a2 = a * a;
    float d = ndh * ndh * (a2 - 1.0) + 1.0;
    return a2 / (AHOY_PI * d * d);
}

// v: from the surface to the eye. behind: what is seen through the water, thick: metres of water in front of it.
float3 AhoySeaShade(AhoySeaPoint s, float3 posSea, float3 v, float dist, float3 behind, float thick, float shadow, float3 lamps)
{
    float3 sun = _AhoySunSea.xyz;
    float3 sunCol = _AhoySunColor.rgb;
    float3 n = s.normal;
    // never let a normal face away from the eye
    n = normalize(n + v * max(0.0, 0.02 - dot(n, v)));
    float ndv = saturate(dot(n, v));

    // Water body: deep teal-blue in the troughs, jewel teal where the wave is thin.
    float3 deep = float3(0.0015, 0.040, 0.075);
    float3 mid = float3(0.0030, 0.150, 0.195);
    float3 thin = float3(0.022, 0.560, 0.500);
    float up = s.crest * s.crest;
    float3 ambient = AhoySkySample(float3(n.x, 1.0, n.z) * float3(0.4, 1.0, 0.4), _AhoySkyBlend.y - 1.5).rgb;
    float ambientL = AhoyLuma(ambient) * 3.6 + lerp(0.30, 0.02, _AhoyNight.x);
    float3 body = lerp(deep, mid, smoothstep(0.15, 0.85, s.crest)) * ambientL;
    // light through the crest, strongest looking towards the sun, and on faces turned to the eye
    float back = pow(saturate(dot(-v, normalize(float3(sun.x, 0.05, sun.z))) * 0.5 + 0.5), 3.0);
    float face = saturate(1.0 - s.swell.y) * 2.2 + 0.25;
    float glow = smoothstep(0.42, 1.0, s.crest) * (0.30 + 1.5 * back * lerp(0.45, 1.0, shadow)) * face;
    body += thin * glow * (0.55 * ambientL + AhoyLuma(sunCol) * 0.20);
    body += thin * s.soft * 0.42 * ambientL;
    body += AHOY_FLASH_COLOR * _AhoyFlash.w * (0.02 + 0.10 * up) * float3(0.3, 1.0, 1.0);
    body = AhoyDrain(body, 0.75);

    // The shark: no light comes up out of the sea where it swims. And its cloud, once it is dead.
    body = (body + thin * (s.shape.y * 0.13 * ambientL)) * (1.0 - 0.92 * s.shape.x);
    [branch] if (_AhoySlickDark.y > 0.0)
    {
        float cloud = length(posSea.xz - _AhoySlick.xy - v.xz / max(v.y, 0.2) * 0.6) / max(_AhoySlickDark.x, 0.01) + (SAMPLE_TEXTURE2D_LOD(_AhoyFoamTex, sampler_AhoyFoamTex, posSea.xz / 7.0 + _AhoySea.w * 0.01, 0).b - 0.5) * 0.9;
        body *= 1.0 - 0.75 * _AhoySlickDark.y * (1.0 - smoothstep(0.35, 1.05, cloud));
    }

    // Looking down into it: things close under the surface show, tinted, then sink into the body colour.
    float3 trans = exp(-max(thick, 0.0) * float3(1.55, 0.36, 0.30) * (1.0 + s.soft * 2.0));
    float3 col = lerp(body, behind * lerp(lerp(float3(0.70, 0.98, 1.0), 0.88, _AhoyNight.z), 0.8, _AhoyNight.x), trans);

    float f = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);
    f *= lerp(1.0, 0.62, saturate(dist / 220.0));      // rough distant water never becomes a mirror
    float3 r = reflect(-v, n);
    r.y = abs(r.y) + 0.02;
    float3 sky = AhoySkyReflect(normalize(r), 0.22 + 0.3 * saturate(dist / 150.0));
    sky /= 1.0 + AhoyLuma(sky) * 0.45;                 // the sun's glow must not bleach a whole wave face
    // the sun itself comes from the highlight below, which stays smooth where the map would show its texels
    sky *= lerp(1.0, 0.22, smoothstep(0.90, 0.985, dot(normalize(r), sun)));
    col = lerp(col, sky * lerp(float3(0.86, 0.97, 1.0), 1.0, _AhoyNight.x), f * (1.0 - 0.75 * s.shape.x));   // some of the mirror goes too, or a bright sky would hide the shape at a flat angle

    float3 h = normalize(sun + v);
    float rough = lerp(0.125, 0.32, saturate(dist / 120.0));
    float spec = lerp(0.22, 0.55, saturate(dist / 14.0)) * AhoyGGX(saturate(dot(n, h)), rough) * (0.02 + 0.98 * pow(1.0 - saturate(dot(v, h)), 5.0)) * saturate(dot(n, sun) * 4.0);
    spec *= lerp(0.12, 1.0, smoothstep(0.2, 3.0, thick));   // over a pale bed in the shallows it would be one white glare
    col += sunCol * (spec / (1.0 + spec * 0.75)) * shadow;
    col += lamps;

    col = lerp(behind, col, s.edge);                   // no line where it meets the wet sand

    // Foam is a matt, slightly rounded skin lit by sun and sky.
    float wrap = saturate(dot(s.normal, sun) * 0.7 + 0.35);
    float3 foamCol = lerp(lerp(float3(0.80, 0.93, 0.92), 0.88, _AhoyNight.z), 0.92, _AhoyNight.x) * (ambient * 1.7 + lerp(0.10, 0.035, _AhoyNight.x) + sunCol * 0.26 * wrap * lerp(0.35, 1.0, shadow)) + AHOY_FLASH_COLOR * _AhoyFlash.w * lerp(0.35, 0.12, _AhoyNight.x);
    foamCol += lamps * 0.6;
    col = lerp(col, foamCol, s.foam * 0.92);
    return col;
}

// ---- Flood water below decks: murky green, lit by lamps, nearly still.
float3 AhoyFloodNormal(float2 xz)
{
    float t = _AhoySea.w;
    float2 a = SAMPLE_TEXTURE2D(_AhoyWaterTex, sampler_AhoyWaterTex, xz / 5.5 + float2(t * 0.04, t * 0.017)).xy * 2.0 - 1.0;
    float2 b = SAMPLE_TEXTURE2D(_AhoyWaterTex, sampler_AhoyWaterTex, xz.yx / 3.4 + float2(-t * 0.03, t * 0.045)).xy * 2.0 - 1.0;
    float2 s = a * 0.13 + b.yx * 0.10;
    return normalize(float3(-s.x, 1.0, -s.y));
}

float3 AhoyFloodShade(float3 posSea, float3 n, float3 v, float3 behind, float thick, float touch, float3 lamps, float3 room)
{
    float2 xz = posSea.xz;
    float t = _AhoySea.w;
    float3 trans = exp(-max(thick, 0.0) * float3(1.9, 0.62, 0.70));
    float3 body = float3(0.008, 0.095, 0.115) * (0.25 + AhoyLuma(room) * 2.5);
    float3 col = lerp(body, behind * float3(0.75, 1.0, 0.95), trans);
    float f = 0.02 + 0.98 * pow(1.0 - saturate(dot(n, v)), 5.0);
    col = lerp(col, room * 1.4, f * 0.8);
    col += lamps;
    float3 fm = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, xz / 4.0 + float2(t * 0.02, -t * 0.03)).rgb;
    float foam = 1.0 - smoothstep(0.07, 0.16, touch + (fm.g - 0.5) * 0.12);
    foam = max(foam, smoothstep(0.93, 0.97, fm.r) * smoothstep(0.5, 0.75, fm.b) * 0.6);
    return lerp(col, float3(0.78, 0.92, 0.88) * (room * 1.6 + lamps * 0.5 + 0.03), foam * 0.85);
}
#endif
