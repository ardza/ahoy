#ifndef AHOY_SHARK_INCLUDED
#define AHOY_SHARK_INCLUDED
// What the shark does to the sea: the dark shape seen through it, the water it pushes up in the rush, the wake of its fin and
// the smooth patch it leaves behind. Filled by SharkWater.cs. Everything here costs one comparison while there is no shark.
float4 _AhoyShark;          // middle of its body in sea space x and z, metres from the surface down to its back, 1 = it is there
float4 _AhoySharkGo;        // the way it swims (x, z), how its path bends (1 / metres, positive to the right), phase of the tail
float4 _AhoySharkDo;        // metres of water it pushes up, wake 0..1, dark shape 0..1, white water at its head 0..1
float4 _AhoyRings[2];       // foam where something heavy broke the surface: x, z, radius, how fresh 0..1. Filled by Crown.cs.
float4 _AhoySlick;          // the smooth patch: x, z, radius, strength 0..1
float4 _AhoySlickDark;      // the dark cloud in the middle of it: radius, strength 0..1; z: how much larger the deep shape is drawn far from the raft, so that one can still follow it; w: how far it is up out of the water, 0..1

// x: forwards from the middle of its body, y: to its right
float2 AhoySharkLocal(float2 xz) { float2 q = xz - _AhoyShark.xy, d = _AhoySharkGo.xy; return float2(dot(q, d), q.x * d.y - q.y * d.x); }
float2 AhoySharkWorld(float2 fr) { float2 d = _AhoySharkGo.xy; return d * fr.x + float2(d.y, -d.x) * fr.y; }

// The hump running ahead of it: steep in front, long behind, its flanks trailing away.
float AhoySharkHump(float2 q)
{
    float ahead = q.x - 1.5;
    float along = ahead > 0.0 ? ahead / 0.85 : ahead / 2.5;
    float wide = 1.05 + 0.26 * max(-ahead, 0.0);
    return exp(-along * along - AhoySq(q.y / wide));
}
float AhoySharkLift(float2 xz)
{
    float2 q = AhoySharkLocal(xz);
    return _AhoySharkDo.x > 0.0 && dot(q, q) < 120.0 ? _AhoySharkDo.x * AhoySharkHump(q) : 0.0;
}

// Distance to its outline from above, in metres, negative inside. The tail swings. up: 1 for a slice through the back, 0 lower down, with the side fins.
float AhoySharkOutline(float2 q, float up)
{
    float z = q.x, back = saturate((0.9 - z) / 3.2);
    float x = q.y - sin(_AhoySharkGo.w - z * 1.1) * 0.30 * back * back;
    float bow = max(z - 0.8, 0.0) / 1.5, aft = max(0.8 - z, 0.0) / 3.0;
    float broad = 0.79 * sqrt(saturate(1.0 - bow * bow)) * (1.0 - pow(min(aft, 1.0), 1.5)) * lerp(1.0, 0.72, up);
    float d = max(abs(x) - broad, max(z - 2.3, -z - 2.15));
    // side fins, swept back, and the tail
    float2 a = float2(abs(x) - 0.45, z - 0.62), b = float2(1.03, -0.66);
    float h = saturate(dot(a, b) / dot(b, b));
    d = min(d, length(a - b * h) - lerp(0.30, 0.07, h) + up);
    float2 t = float2(x, z + 1.75); float k = saturate(-t.y / 0.75);
    return min(d, length(float2(t.x, t.y + 0.75 * k)) - lerp(0.10, 0.07, k));
}

// How much of the dark shape lies on this line of sight (x), and of the paler water it stirs about itself (y), without which it would be lost
// in the dark of a trough. v: from the surface to the eye; thick: metres of water before anything solid.
float2 AhoySharkShape(float2 xz, float3 v, float2 ripple, float thick)
{
    float back = max(_AhoyShark.z, 0.0), shape = 0.0, stirred = 0.0;
    // Near the surface its model shows through as well, so the shape lies on the straight line of sight with it. Further down the
    // model is lost in the murk, and the line bends downwards as it really does, which brings the shape nearer and makes it clearer.
    float up = max(v.y, 0.10), wet = sqrt(1.0 - (1.0 - min(up * up, 1.0)) * 0.5625);
    float2 flat = v.xz / max(length(v.xz), 1e-3) * lerp(sqrt(saturate(1.0 - up * up)) / up, sqrt(saturate(1.0 - wet * wet)) / wet, smoothstep(0.5, 1.4, back));
    up = 1.0 / sqrt(1.0 + dot(flat, flat));
    float big = lerp(1.0, 1.2 * _AhoySlickDark.z, smoothstep(0.5, 1.4, back));       // water makes things in it look larger
    float2 q0 = AhoySharkLocal(xz - flat * (back + 0.5));
    [branch] if (dot(q0, q0) < 36.0)
    {
        for (int i = 0; i < 2; i++)
        {
            float deep = back + (i ? 0.75 : 0.22), way = deep / up;
            float2 q = AhoySharkLocal(xz - flat * deep + ripple * min(way, 4.0) * 0.55) / big;
            float d = AhoySharkOutline(q, i ? 0.0 : 1.0);
            float blur = 0.05 + 0.06 * min(way, 7.0);
            d = max(d, lerp(-3.0, q.x + 0.15, _AhoySlickDark.w));        // up on the boards, only its tail end is in the sea
            // the further down the line of sight, the more lit water lies in front of it
            shape = max(shape, (1.0 - smoothstep(-blur, blur * 0.8, d)) * exp(-way * 0.05) * smoothstep(way * 0.35, way * 0.65, thick));
            stirred = max(stirred, (1.0 - smoothstep(0.0, 1.5, d)) * exp(-way * 0.12));
        }
    }
    return float2(shape, stirred * smoothstep(0.3, 1.4, back)) * _AhoySharkDo.z;
}

// How smooth the sea lies here, 0..1
float AhoyCalm(float2 xz, float wander)
{
    float2 q = xz - _AhoySlick.xy; float far = length(q) + wander * min(_AhoySlick.z * 0.35, 1.6);
    return _AhoySlick.w * (1.0 - smoothstep(_AhoySlick.z * 0.72, max(_AhoySlick.z, 0.01), far));
}

// Foam left where something heavy broke the surface: a ring that runs outwards, opens and is gone, with a little froth inside it. How thick, and milky water.
float2 AhoyLeft(float2 xz, float3 n)
{
    float thick = 0.0, soft = 0.0;
    for (int i = 0; i < 2; i++)
    {
        float4 ring = _AhoyRings[i]; float fresh = ring.w, r = length(xz - ring.xy) + (n.b - 0.5) * 1.0 + (n.g - 0.5) * 0.7, band = 0.24 + 0.36 * (1.0 - fresh);
        float here = max(1.0 - smoothstep(band * 0.25, band, abs(r - ring.z)), 0.42 * fresh * smoothstep(ring.z, ring.z * 0.4, r));
        thick = max(thick, here * fresh * smoothstep(0.24, 0.66, n.g * 0.7 + n.r * 0.3) * 1.05);
        soft = max(soft, 0.35 * fresh * (1.0 - smoothstep(ring.z * 0.6, ring.z * 1.3 + 0.01, r)));
    }
    return float2(saturate(thick), soft);
}

// The wake. n: foam noise in place, lace: fine foam lines in place. Returns foam and milky water; adds to the slope of the surface.
float2 AhoySharkWake(float2 xz, float3 n, float lace, inout float2 slope)
{
    float2 q = AhoySharkLocal(xz);
    float foam = 0.0, soft = 0.0;
    [branch] if (dot(q, q) < 400.0)
    {
        float hump = _AhoySharkDo.x;
        [branch] if (hump > 0.0)
        {
            const float E = 0.12; float h = AhoySharkHump(q);
            float2 g = float2(AhoySharkHump(q + float2(E, 0)) - h, AhoySharkHump(q + float2(0, E)) - h) / E * hump;
            slope += AhoySharkWorld(g);
            // stretched thin over its back it lets the light through, and tears white along the front
            soft = h * h * saturate(hump * 3.0) * 0.5;
            float front = q.x + 0.34 * q.y * q.y + (n.g - 0.5) * 0.7;             // a bow wave, bent back on both sides
            float lip = smoothstep(1.55, 1.80, front) * (1.0 - smoothstep(2.05, 2.45, front)) * (1.0 - smoothstep(1.3, 2.2, abs(q.y)));
            foam = smoothstep(0.38, 0.56, lip * (0.34 + 0.72 * lace)) * smoothstep(0.20, 0.42, n.b * 0.45 + n.g * 0.25 + _AhoySharkDo.w * 0.5 - max(front - 1.95, 0.0) * 0.6) * saturate(hump * 4.0);
        }
        // behind it, along the bend it has swum
        float bend = _AhoySharkGo.z; bend = abs(bend) < 0.004 ? 0.004 : bend;
        float turn = bend > 0.0 ? 1.0 : -1.0;
        float2 c = float2(q.x + 0.1, q.y - 1.0 / bend); float far = length(c);
        float side = 1.0 / bend - far * turn, along = atan2(-c.x, abs(c.y)) / abs(bend);
        [branch] if (along > -0.6 && along < 16.0)
        {
            float rush = saturate(hump * 3.0), start = 0.07 + 0.55 * rush, run = max(along, 0.0);
            float arm = start + run * lerp(0.24, 0.34, rush), off = abs(side) - arm, grown = _AhoySharkDo.y * smoothstep(-0.6, 0.15, along);
            float ridge = exp(-off * off / (0.035 + 0.02 * run)) * exp(-run / 6.0) * grown;
            float2 outward = c / max(far, 1e-3) * (side > 0.0 ? -turn : turn);
            slope += AhoySharkWorld(outward) * ridge * -off * lerp(1.6, 3.0, rush);
            float torn = n.g * 0.55 + n.b * 0.45;
            float white = 1.0 - smoothstep(0.03 + 0.02 * run, 0.06 + 0.035 * run, abs(off) + (torn - 0.5) * 0.10);
            white *= smoothstep(0.36 + run * 0.045, 0.50 + run * 0.045, torn);
            float churn = 1.0 - smoothstep(0.05 + 0.035 * run, 0.13 + 0.05 * run, abs(side) + (n.b - 0.5) * 0.22);
            churn *= smoothstep(0.50 + run * 0.030, 0.62 + run * 0.030, torn + lace * 0.10) * step(0.0, along);
            foam = max(foam, max(white * exp(-run / 7.0), churn) * grown);
            soft = max(soft, (1.0 - smoothstep(0.1, 0.35 + 0.10 * run, abs(side))) * exp(-run / 5.0) * step(0.0, along) * grown * 0.55);
        }
        // white water about its head while it has hold of the raft
        float boil = _AhoySharkDo.w;
        [branch] if (boil > 0.0)
        {
            // at its head, or round the body where it goes into the sea, and beating while it shakes itself
            float up = _AhoySlickDark.w; boil *= 1.0 + up * (0.45 + 0.10 * sin(_AhoySea.w * 15.0));
            float r = length((q - float2(lerp(1.3, -0.35, up), 0.0)) * float2(lerp(0.8, 0.7, up), 1.0)) + (n.b - 0.5) * 1.3 + (n.g - 0.5) * 0.5;
            // thick in the middle, and torn into strings and bubbles towards its rim
            float rim = smoothstep(0.35 * boil, 1.35 * boil, r);
            foam = max(foam, smoothstep(0.40, 0.62, n.g * 0.42 + lace * 0.42 + min(boil, 1.0) * 0.28 - rim * 0.62));
            soft = max(soft, min(boil, 1.0) * 0.8 * (1.0 - smoothstep(0.6, 2.4, r)));
        }
    }
    return float2(foam, soft);
}
#endif
