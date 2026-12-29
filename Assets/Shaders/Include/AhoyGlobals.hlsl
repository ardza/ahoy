#ifndef AHOY_GLOBALS_INCLUDED
#define AHOY_GLOBALS_INCLUDED
// Values shared by every Ahoy shader. LookGlobals.cs fills them once a frame.
// "Ship space" is Unity world space: the ship never moves. "Sea space" is the untilted world around it.
// Needs TEXTURE2D / SAMPLER / SAMPLE_TEXTURE2D* macros from the SRP core library.

float4x4 _AhoyToShip;       // rotation, sea space -> ship space
float4x4 _AhoyToSea;        // rotation, ship space -> sea space
float4 _AhoyWaves[4];       // k.x, k.z, amplitude (already scaled by violence), angular speed. From ShipMotion.Waves
float4 _AhoySea;            // sea level, hold water level, violence 0..1, Time.time
float4 _AhoyUp;             // real-world up in ship space, w = rain wetness 0..1
float4 _AhoySun;            // direction to the sun in ship space, w = unused
float4 _AhoySunSea;         // the same in sea space
float4 _AhoySunColor;       // linear, already multiplied by intensity
float4 _AhoyFlash;          // lightning: direction in sea space, w = strength
float4 _AhoyLamps;          // how lit the cabin, galley and hold are, 0..1
float4 _AhoyState;          // is the eye in a flooded room 0/1, water running over the deck 0..1, metres the eye is under water (0 = in air), sum of wave amplitudes
float4 _AhoyBoxMin[3];      // cabin, galley, below-deck interiors in ship space (dry, dark, lamp-lit)
float4 _AhoyBoxMax[3];
float4 _AhoyHull;           // half width amidships, z where the bow starts to curve in, bow tip z, stern z
float4 _AhoyRaft;           // raft centre in sea space, w = 1 when there is a raft
float4 _AhoyRaftAxis;       // raft right axis in sea space (x,z), half size (x,z)
float4 _AhoyDecks;          // main deck aft z, main deck fore z, quarterdeck height, foredeck height
float4 _AhoyHatch;          // x min, z min, x max, z max
float4 _AhoyAftHatch;
float4 _AhoyDoors;          // cabin front z, galley front z, half a door's width, its height
float4 _AhoyBulkheads;      // berth bulkhead z, half its opening; store bulkhead z, half its opening
float4 _AhoyBelow;          // top of the bulkhead openings, floor height
float4 _AhoyNight;          // 1 for the black storm behind the main menu; is the lightning a bolt 0/1; then the mood (LookMood.cs): colour drained from sky and sea 0..1, light taken from them 0..1
float4 _AhoySkyBlend;       // x = blend from _AhoySkyA to _AhoySkyB, y = last mip

TEXTURE2D(_AhoyWaterTex);  SAMPLER(sampler_AhoyWaterTex);
TEXTURE2D(_AhoyFoamTex);   SAMPLER(sampler_AhoyFoamTex);
TEXTURE2D(_AhoyCloudTex);  SAMPLER(sampler_AhoyCloudTex);
TEXTURE2D(_AhoySkyA);      SAMPLER(sampler_AhoySkyA);
TEXTURE2D(_AhoySkyB);

#define AHOY_PI 3.14159265

float3 AhoyToSea(float3 v)  { return mul((float3x3)_AhoyToSea, v); }
float3 AhoyToShip(float3 v) { return mul((float3x3)_AhoyToShip, v); }
float AhoySq(float x) { return x * x; }
float AhoyLuma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
float2 AhoyHash2(float2 p)
{
    float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.xx + q.yz) * q.zy);
}

// Outline of the hull model, following hw() in tools/art/ship/ship.py: half width at z for a height y.
// It bellies out below the wale, tucks in to the keel, and tucks in hard under the stern, which lifts clear as the bow sinks.
float AhoyHullHalfWidth(float z, float y)
{
    float d = clamp(-y, 0.0, 4.8);
    float b = 4.18370 + d * (0.32266 + d * (-0.24296 + d * (0.09859 + d * (-0.02649 + d * 0.00133))));
    b *= _AhoyHull.x / 4.2;
    float tip = _AhoyHull.z + min(y, 0.0) * 0.40;
    float bow = saturate((z - _AhoyHull.y) / (tip - _AhoyHull.y));
    float aft = (_AhoyHull.w - z);                       // negative forward of the sternpost
    float stern = saturate((aft + 8.2) / 8.0);
    float tuck = smoothstep(0.0, 1.0, saturate((aft + 9.7) / 9.0)) * saturate((-0.6 - y) / 4.0);
    return b * pow(max(1.0 - bow * bow, 0.0), 0.65 + 0.35 * saturate(d / 4.5)) * (1.0 - 0.04 * stern * stern) * (1.0 - 0.78 * tuck);
}

// Rough distance outside the hull (positive) at the height of the point.
float AhoyHullDistance(float3 posShip)
{
    float low = min(posShip.y, 0.0);
    float side = abs(posShip.x) - AhoyHullHalfWidth(posShip.z, posShip.y);
    float tip = _AhoyHull.z + low * 0.40;
    float ends = max(posShip.z - tip, _AhoyHull.w - low * 0.85 - posShip.z);
    // the bow narrows, so sideways distance over-reads there
    float slope = saturate((posShip.z - _AhoyHull.y) / (tip - _AhoyHull.y));
    return max(side * lerp(1.0, 0.6, slope), ends);
}

// 0 in the open, 1 well inside the cabin, galley or hold.
float AhoyIndoors(float3 posShip)
{
    float inside = 0;
    for (int i = 0; i < 3; i++)
    {
        float3 d = min(posShip - _AhoyBoxMin[i].xyz, _AhoyBoxMax[i].xyz - posShip);
        inside = max(inside, saturate(min(d.x, min(d.y, d.z)) * 4.0 + 0.5));
    }
    // the planking curves in inside the boxes: its outer face is outdoors
    return inside * saturate(-AhoyHullDistance(posShip) * 8.0 - 0.6);
}

// How lit the lamps are around this point (the open deck shares the cabin's).
float AhoyLampLevel(float3 posShip)
{
    return posShip.z > 6.85 && posShip.y > -0.2 ? _AhoyLamps.y : (posShip.y < -0.1 ? _AhoyLamps.z : _AhoyLamps.x);
}

// Which closed space a point is in: 0 open air, 1 cabin, 2 galley, 3 below deck.
int AhoyRoom(float3 p)
{
    if (AhoyHullDistance(p) > -0.1) return 0;
    if (p.y < -0.06) return 3;
    if (p.z < _AhoyDoors.x && p.y < _AhoyDecks.z - 0.1) return 1;
    if (p.z > _AhoyDoors.y && p.y < _AhoyDecks.w - 0.1) return 2;
    return 0;
}
float AhoySoft(float x) { return saturate(x * 6.0 + 0.5); }
float AhoyInRect(float2 p, float4 r) { return AhoySoft(min(min(p.x - r.x, r.z - p.x), min(p.y - r.y, r.w - p.y))); }

// How much of a small lamp's light gets from one point to another past the decks, cabin fronts and bulkheads.
// Most lamps cast no shadow map; this keeps each in its own room, and lets it fall through doors, windows and hatches.
float AhoyLampPath(float3 lamp, float3 pos)
{
    int a = AhoyRoom(lamp), b = AhoyRoom(pos);
    if (a == b && a != 3) return 1.0;
    float3 d = pos - lamp;
    float open = 1.0;
    if (a != b)
    {
        if (a == 3 || b == 3)
        {
            float t = (-0.06 - lamp.y) / (abs(d.y) < 1e-4 ? 1e-4 : d.y);
            float2 c = lamp.xz + d.xz * t;
            open *= step(0.0, t) * step(t, 1.0) * max(AhoyInRect(c, _AhoyHatch), AhoyInRect(c, _AhoyAftHatch));
        }
        for (int i = 1; i <= 2; i++)
        {
            if (a != i && b != i) continue;
            float wall = i == 1 ? _AhoyDoors.x : _AhoyDoors.y;
            float t = (wall - lamp.z) / (abs(d.z) < 1e-4 ? 1e-4 : d.z);
            float2 c = lamp.xy + d.xy * t;
            float hole = AhoySoft(min(_AhoyDoors.z - abs(c.x), _AhoyDoors.w - c.y));
            if (i == 1) hole = max(hole, 0.8 * AhoySoft(min(0.72 - abs(abs(c.x) - 2.35), 0.58 - abs(c.y - 1.42))));   // the cabin's two windows
            open *= step(0.0, t) * step(t, 1.0) * hole;
        }
        return open;
    }
    for (int k = 0; k < 2; k++)
    {
        float2 wall = k == 0 ? _AhoyBulkheads.xy : _AhoyBulkheads.zw;
        if ((lamp.z - wall.x) * (pos.z - wall.x) >= 0.0) continue;
        float2 c = lamp.xy + d.xy * ((wall.x - lamp.z) / d.z);
        open *= AhoySoft(min(wall.y - abs(c.x), _AhoyBelow.x - c.y));
    }
    return open;
}

float AhoyRaftDistance(float2 seaXZ)
{
    float2 d = seaXZ - _AhoyRaft.xz;
    float2 r = float2(dot(d, _AhoyRaftAxis.xy), dot(d, float2(-_AhoyRaftAxis.y, _AhoyRaftAxis.x)));
    float2 q = abs(r) - _AhoyRaftAxis.zw;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) + (1.0 - _AhoyRaft.w) * 1000.0;
}

// ---- Sea height. The one shader copy of ShipMotion.WaveHeight; its numbers arrive in _AhoyWaves.
// fade.x..w lets distant geometry drop waves its triangles are too big to carry.
float AhoyWaveHeight(float2 xz, float4 fade)
{
    float4 phase;
    phase.x = dot(_AhoyWaves[0].xy, xz) - _AhoyWaves[0].w * _AhoySea.w;
    phase.y = dot(_AhoyWaves[1].xy, xz) - _AhoyWaves[1].w * _AhoySea.w;
    phase.z = dot(_AhoyWaves[2].xy, xz) - _AhoyWaves[2].w * _AhoySea.w;
    phase.w = dot(_AhoyWaves[3].xy, xz) - _AhoyWaves[3].w * _AhoySea.w;
    float4 amp = float4(_AhoyWaves[0].z, _AhoyWaves[1].z, _AhoyWaves[2].z, _AhoyWaves[3].z);
    return dot(sin(phase) * fade, amp);
}

// xy = slope of the waves, z = height, w = curvature (positive on crests)
float4 AhoyWaveSlope(float2 xz)
{
    float4 r = 0;
    for (int i = 0; i < 4; i++)
    {
        float s, c;
        float4 w = _AhoyWaves[i];
        sincos(dot(w.xy, xz) - w.w * _AhoySea.w, s, c);
        r.xy += w.xy * (w.z * c);
        r.z += w.z * s;
        r.w += dot(w.xy, w.xy) * w.z * s;
    }
    return r;
}

// Is this point under the deck, inside the planking? The open sea must not show there.
float AhoyInsideHull(float3 posShip)
{
    return step(posShip.y, -0.05) * step(AhoyHullDistance(posShip), -0.2);   // a hair below the planks, so they count as outdoors
}

// Metres a ship-space point is under the sea (positive), or under the flood water if it is inside the hull.
float AhoyDepthUnder(float3 posShip)
{
    float3 p = AhoyToSea(posShip);
    float sea = _AhoySea.x + AhoyWaveHeight(p.xz, 1.0) - p.y;
    return lerp(sea, _AhoySea.y - p.y, AhoyInsideHull(posShip));
}

// ---- The storm sky, kept in a half-octahedral map in sea space (y up).
float2 AhoySkyUV(float3 d)
{
    d.y = max(d.y, 0.0);
    d /= abs(d.x) + abs(d.y) + abs(d.z);
    return float2(d.x + d.z, d.x - d.z) * 0.5 + 0.5;
}
float3 AhoySkyDir(float2 uv)
{
    float2 p = uv * 2.0 - 1.0;
    float3 d = float3((p.x + p.y) * 0.5, 0, (p.x - p.y) * 0.5);
    d.y = 1.0 - abs(d.x) - abs(d.z);
    return normalize(d);
}
// rgb = light, a = how clear the sky is (1 = no cloud)
float4 AhoySkySample(float3 dirSea, float mip)
{
    float2 uv = AhoySkyUV(dirSea);
    float4 a = SAMPLE_TEXTURE2D_LOD(_AhoySkyA, sampler_AhoySkyA, uv, mip);
    float4 b = SAMPLE_TEXTURE2D_LOD(_AhoySkyB, sampler_AhoySkyA, uv, mip);
    return lerp(a, b, _AhoySkyBlend.x);
}
#define AHOY_FLASH_COLOR lerp(float3(0.62, 0.86, 1.0), float3(0.95, 0.98, 1.0), max(_AhoyNight.x, saturate(_AhoyNight.z * 1.4)))
// Takes the teal out of a colour by the mood, towards a dirty grey-green, and all of it in the menu's night, where dim scales it too.
float3 AhoyGrey(float3 c) { return lerp(c, AhoyLuma(c) * float3(0.90, 1.02, 0.95), _AhoyNight.z); }
float3 AhoyDrain(float3 c, float dim) { return lerp(AhoyGrey(c) * (1.0 - _AhoyNight.w), AhoyLuma(c) * float3(0.97, 1.0, 1.01) * dim, _AhoyNight.x); }

float3 AhoySkyReflect(float3 dirSea, float rough)
{
    float4 s = AhoySkySample(dirSea, rough * _AhoySkyBlend.y);
    float closeness = saturate(dot(dirSea, _AhoyFlash.xyz) * 0.5 + 0.5);
    return s.rgb + AHOY_FLASH_COLOR * (_AhoyFlash.w * (1.0 - s.a * 0.7) * closeness * closeness * lerp(0.4, 0.13, _AhoyNight.x));
}

// Haze: things far off sink into the colour of the horizon behind them, so nothing ever ends in a hard line.
float3 AhoyHaze(float3 color, float3 dirSea, float dist)
{
    float storm = lerp(1.0, 1.5, _AhoySea.z);
    float amount = 1.0 - exp(-AhoySq(dist * 0.0038 * storm * (1.0 + 0.9 * _AhoyNight.x)));
    float3 h = normalize(float3(dirSea.x, 0.03, dirSea.z));
    return lerp(color, AhoySkyReflect(h, 0.4), amount);
}

// ---- With the eye under water. The colour the water itself has, looking along a direction in sea space.
float3 AhoyMurkColor(float3 dirSea)
{
    float up = saturate(dirSea.y * 0.5 + 0.5);
    float sunny = pow(saturate(dot(dirSea, _AhoySunSea.xyz) * 0.5 + 0.5), 6.0);
    float3 sea = lerp(float3(0.002, 0.034, 0.055), float3(0.012, 0.200, 0.220), up * up) + float3(0.022, 0.080, 0.060) * sunny;
    sea = sea * (0.35 + 0.65 * exp(-_AhoyState.z * 0.16)) + AHOY_FLASH_COLOR * _AhoyFlash.w * 0.05 * up;
    sea = lerp(sea, AhoyGrey(sea), 0.6);
    float3 flood = lerp(float3(0.002, 0.014, 0.018), float3(0.006, 0.066, 0.066), up * up) + float3(0.022, 0.017, 0.006) * _AhoyLamps.z;
    return lerp(sea, flood, _AhoyState.x);
}

// Everything seen through water fades into it, reds first. Only the wet part of the way counts, so what is above the
// surface stays clear, and nothing jumps as the eye goes under. Does nothing in air.
float3 AhoyMurk(float3 color, float3 dirSea, float dist)
{
    float depth = _AhoyState.z;
    if (depth <= 0.0) return color;
    float path = dirSea.y * dist > depth ? depth / dirSea.y : dist;
    float k = lerp(0.15, 0.17, _AhoyState.x);
    float3 clear = exp(-path * k * float3(2.4, 0.95, 0.80));
    return color * clear + AhoyMurkColor(dirSea) * (1.0 - exp(-path * k));
}

// Sunlight broken into moving ribbons on things below the surface.
float AhoyCaustics(float3 posShip)
{
    float depth = AhoyDepthUnder(posShip);
    float2 p = AhoyToSea(posShip).xz - _AhoySunSea.xz * max(depth, 0.0) / max(_AhoySunSea.y, 0.25);
    float t = _AhoySea.w;
    float a = SAMPLE_TEXTURE2D_LOD(_AhoyFoamTex, sampler_AhoyFoamTex, p / 5.2 + t * float2(0.030, 0.021), 1.0).r;
    float b = SAMPLE_TEXTURE2D_LOD(_AhoyFoamTex, sampler_AhoyFoamTex, p.yx / 4.3 - t * float2(0.026, 0.033), 1.0).a;
    return lerp(1.0, (0.45 + 2.4 * smoothstep(0.62, 0.98, max(a, b))) * exp(-max(depth, 0.0) * 0.22), saturate(depth * 3.0));
}
#endif
