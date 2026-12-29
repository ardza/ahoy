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
float4 _AhoyState;          // unused, water running over the deck 0..1, camera under water 0..1, sum of wave amplitudes
float4 _AhoyBoxMin[3];      // cabin, galley, below-deck interiors in ship space (dry, dark, lamp-lit)
float4 _AhoyBoxMax[3];
float4 _AhoyHull;           // half width amidships, z where the bow starts to curve in, bow tip z, stern z
float4 _AhoyRaft;           // raft centre in sea space, w = 1 when there is a raft
float4 _AhoyRaftAxis;       // raft right axis in sea space (x,z), half size (x,z)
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

// Outline of the hull model: half width at z for a height y (it tucks in towards the keel, bow and stern).
float AhoyHullHalfWidth(float z, float y)
{
    float tip = _AhoyHull.z + min(y, 0.0) * 0.40;
    float bow = saturate((z - _AhoyHull.y) / (tip - _AhoyHull.y));
    float stern = saturate((_AhoyHull.w + 8.2 - z) / 8.0);
    float keel = saturate((-2.6 - y) / 2.2);
    return _AhoyHull.x * pow(max(1.0 - bow * bow, 0.0), 0.65) * (1.0 - 0.04 * stern * stern) * (1.0 - 0.95 * pow(keel, 1.7));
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
    return step(posShip.y, 0.0) * step(AhoyHullDistance(posShip), -0.2);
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
static const float3 AHOY_FLASH_COLOR = float3(0.62, 0.86, 1.0);

float3 AhoySkyReflect(float3 dirSea, float rough)
{
    float4 s = AhoySkySample(dirSea, rough * _AhoySkyBlend.y);
    float closeness = saturate(dot(dirSea, _AhoyFlash.xyz) * 0.5 + 0.5);
    return s.rgb + AHOY_FLASH_COLOR * (_AhoyFlash.w * (1.0 - s.a * 0.7) * closeness * closeness * 0.4);
}

// Haze: things far off sink into the colour of the horizon behind them, so nothing ever ends in a hard line.
float3 AhoyHaze(float3 color, float3 dirSea, float dist)
{
    float storm = lerp(1.0, 1.5, _AhoySea.z);
    float amount = 1.0 - exp(-AhoySq(dist * 0.0038 * storm));
    float under = _AhoyState.z;
    amount = max(amount, under * (1.0 - exp(-dist * 0.16)));
    float3 h = normalize(float3(dirSea.x, 0.03, dirSea.z));
    float3 away = AhoySkyReflect(h, 0.4);
    away = lerp(away, float3(0.01, 0.17, 0.20), under);
    return lerp(color, away, amount);
}
#endif
