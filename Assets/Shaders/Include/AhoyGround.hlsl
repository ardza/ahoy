#ifndef AHOY_GROUND_INCLUDED
#define AHOY_GROUND_INCLUDED
#include "AhoyLight.hlsl"
#include "AhoyShore.hlsl"
#include "AhoyStone.hlsl"
// The island underfoot: sand, turf, trodden earth and rock, which meet along broken edges, and the wash of the sea on the beach.
// How much of each comes with the mesh (IslandShape.Paint); everything finer than a stride is made here.

// They share the noise's sampler: a pixel shader has only sixteen, and the engine wants many of them.
TEXTURE2D(_AhoySandTex);    // RG slope, B slope across wind ripples, A tone
TEXTURE2D(_AhoyTurfTex);    // RG slope, B height, A tone

TEXTURE2D(_IsleTex); SAMPLER(sampler_IsleTex);            // this island's own: R height, G shade under plants and rocks (GroundLook)

struct AhoyGroundIn
{
    float3 local;       // the island's own space
    float3 normal;      // the same
    float4 cover;       // sand, turf, rock, path
    float growth;       // 0 open .. 1 floor of thick growth
    float enclosed;     // 0 open sky .. 1 deep in a cave .. 2 where no light comes at all
    float damp;         // 0 .. 1 soaked by a stream
    float dist;
    float per;          // 1 / width of the island's map in metres, or 0 when it has none
};

// Fills albedo, roughness, occlusion and the two normals of s. s.pos and s.geoNormal must be set. nLocal: the finished normal in island space.
void AhoyGround(inout AhoySurf s, AhoyGroundIn g, out float3 nLocal)
{
    float2 p = g.local.xz;
    float3 n0 = normalize(g.normal);
    g.enclosed = max(g.enclosed, 0.6 * smoothstep(0.1, -0.4, n0.y));     // the underside of a cave's roof
    float shut = saturate(g.enclosed);
    float near = saturate(1.35 - g.dist / 26.0), mid = saturate(1.4 - g.dist / 75.0);

    // Broad patches: 27, 9 and 3 metres.
    float3 wide = SAMPLE_TEXTURE2D(_AhoyCloudTex, sampler_AhoyCloudTex, p / 27.0).rgb - 0.5;
    float3 patchy = SAMPLE_TEXTURE2D(_AhoyCloudTex, sampler_AhoyCloudTex, p.yx / 8.3 + 0.37).rgb - 0.5;

    float shade = 0.0;
    if (g.per > 0.0) shade = SAMPLE_TEXTURE2D(_IsleTex, sampler_IsleTex, p * g.per + 0.5).g * saturate(1.0 - shut * 4.0);   // what grows on the hill doesn't shade the cave under it

    // ---- how much of each, with edges broken up at three sizes
    float4 sand = SAMPLE_TEXTURE2D(_AhoySandTex, sampler_AhoyCloudTex, p / 2.6);
    float4 turf = SAMPLE_TEXTURE2D(_AhoyTurfTex, sampler_AhoyCloudTex, p / 2.4);
    float4 w = saturate(g.cover);
    float ragged = patchy.x * 0.55 + patchy.y * 0.40 + (turf.b - 0.5) * 0.55 * smoothstep(0.72, 0.93, n0.y);   // on a steep bank the blades would smear into flakes
    float turfy = smoothstep(0.40, 0.58, w.y + (ragged + wide.x * 0.25) * (1.0 - abs(w.y * 2.0 - 1.0)) * 1.25);
    turfy *= 1.0 - smoothstep(0.50, 0.72, g.damp + ragged * 0.25);      // no turf on the bed of a stream
    float path = smoothstep(0.38, 0.62, w.w + ragged * (1.0 - abs(w.w * 2.0 - 1.0)) * 0.9);

    // ---- sand
    // Dry on top it is pale and warm; a hand deep and near the sea it is darker and greyer.
    float level = AhoyToSea(s.pos).y - _AhoySea.x;
    float tone = sand.a - 0.5;
    float3 dry = lerp(AhoyRgb(0xAD9C82), AhoyRgb(0xC9BDA6), saturate(0.5 + wide.x * 1.5 + patchy.x * 0.9));
    dry = lerp(dry, AhoyRgb(0x94806A), saturate(patchy.z * 1.1 + wide.z * 0.9));
    float3 sandCol = dry * (1.0 + tone * 0.62 * mid);
    // Ripples in patches where nobody walks: along the upper beach by the wind, and under water by the waves.
    float2 across = normalize(float2(0.32, 0.95));
    float ripple = smoothstep(-0.02, 0.22, wide.y + patchy.x * 0.5) * smoothstep(0.55, 0.95, level) * (1.0 - turfy) * (1.0 - path);
    ripple = max(ripple, smoothstep(0.10, -0.25, level) * 0.9);
    float rs = SAMPLE_TEXTURE2D(_AhoySandTex, sampler_AhoyCloudTex, float2(p.x * across.y - p.y * across.x, dot(p, across)) / 3.1).b - 0.5;
    float2 slope = (sand.rg - 0.5) * 0.62 * near + across * (rs * 0.95 * ripple * mid);
    sandCol *= 1.0 + rs * ripple * 0.28;

    // ---- earth, where people and boars have walked, and under thick growth
    float3 earth = lerp(AhoyRgb(0x9A7650), AhoyRgb(0xB8946A), saturate(0.5 + patchy.x * 1.6)) * (1.0 + tone * 0.9 * mid);
    float3 litter = lerp(AhoyRgb(0x4A3A24), AhoyRgb(0x6E5A2E), turf.a) * (0.55 + 0.75 * turf.b);
    earth = lerp(earth, litter, saturate(g.growth * 1.2 - 0.1 + ragged * 0.6 * step(0.05, g.growth)));

    // ---- turf: tufts with dark between them, drier and yellower high up and in patches
    float high = saturate(0.30 + g.local.y / 26.0 + wide.x * 1.3 + patchy.z * 0.8);
    float3 blade = lerp(AhoyRgb(0x3F6B2C), AhoyRgb(0x8E9A45), high);
    blade = lerp(blade, AhoyRgb(0xB2A25C), saturate(turf.a * 1.5 - 1.02 + high * 0.35) * 0.65);
    float deepIn = lerp(1.0, 0.36 + 0.86 * turf.b, mid);
    float3 turfCol = blade * deepIn * (1.0 + (turf.a - 0.5) * 0.55 * mid);
    turfCol = lerp(turfCol, litter, saturate(g.growth * 1.3 - 0.35 + patchy.y * 0.8 * g.growth));
    float2 turfSlope = (turf.rg - 0.5) * 1.15 * near;

    // ---- rock, from the side it faces, so that nothing is stretched on a cliff
    float steep = 1.0 - n0.y;
    float rocky = 0.0;
    float3 rockCol = 0, rockSlope = 0;
    float rockHeight = 0.5;
    [branch] if (w.z > 0.02)
    {
        AhoyStoneAt r = AhoyStone(g.local, n0, 6.5, g.dist);
        rockSlope = r.slope;
        rockHeight = r.height;
        rocky = smoothstep(0.36, 0.60, w.z + (ragged * 0.7 + (r.height - 0.5) * 0.7) * (1.0 - abs(w.z * 2.0 - 1.0)) * 1.2);
        rockCol = r.colour;
        // moss on what faces up and in the shade, never by the sea
        float facing = n0.y + rockSlope.y * 0.5;
        float moss = smoothstep(0.42, 0.72, facing + patchy.y * 0.7 + (0.5 - r.height) * 0.35) * smoothstep(1.0, 2.6, level) * 0.85 * (1.0 - smoothstep(0.25, 0.8, shut));
        rockCol = lerp(rockCol, lerp(AhoyRgb(0x3E5426), AhoyRgb(0x76803A), turf.a) * (0.5 + 0.7 * turf.b), moss);
        // green slime and a dark band where the tide stands
        rockCol = lerp(rockCol, AhoyRgb(0x34382A) * (0.6 + 0.6 * r.height), smoothstep(0.95, 0.35, level + patchy.x * 0.3) * 0.8);
        s.rough = lerp(0.80, 0.93, moss);
    }

    // ---- laid over one another
    float3 col = lerp(sandCol, earth, saturate(path * 0.85 * smoothstep(0.9, 1.8, level)));
    // roots and trampled bits where the turf gives out
    float fringe = turfy * (1.0 - turfy) * 4.0;
    col = lerp(col, col * AhoyRgb(0xC9B59A), saturate(smoothstep(0.02, 0.30, w.y) * (1.0 - turfy) * 0.8));
    float cover = turfy * (1.0 - path);
    col = lerp(col, turfCol * (1.0 - 0.22 * fringe), cover);
    slope = lerp(slope, turfSlope, cover);
    float rough = lerp(0.90, 0.86, cover);

    // ---- the sea on the sand
    float film = 0.0, foam = 0.0;
    [branch] if (level < 1.35 && shut < 0.1)
    {
        float2 xz = AhoyToSea(s.pos).xz;
        float3 wash = AhoySwash(xz);
        float still = AhoyWaveHeight(xz, 1.0);
        // The front of a wave runs smooth and round over the flat facets the ground is made of.
        float flat = level;
        [branch] if (g.per > 0.0 && rocky < 0.99)
            flat = lerp(level, AhoyShoreSoft(TEXTURE2D_ARGS(_IsleTex, sampler_IsleTex), p * g.per + 0.5, 0.9 * g.per) + s.pos.y - g.local.y - _AhoySea.x, 0.85);
        float4 f0 = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, p / 5.2 + 0.13);
        float uneven = (SAMPLE_TEXTURE2D_LOD(_AhoyCloudTex, sampler_AhoyCloudTex, p / 21.0 + 0.6, 2.0).r - 0.5) * 0.16 + (f0.g - 0.5) * 0.025;   // long round tongues, not corners
        float reach = still + AHOY_SWASH * wash.x + uneven * (0.35 + wash.x);
        float highest = AHOY_SWASH + uneven * 1.5;                    // where the last strong ones got to
        // Wet as far as they reach, darkest where one has just been; a crust that has half dried above it.
        float open = 1.0 - rocky * 0.35;
        float damp = smoothstep(0.34, -0.02, flat - highest + patchy.x * 0.10);
        float wet = smoothstep(0.05, -0.05, flat - highest);
        float fresh = wet * smoothstep(0.10, -0.03, flat - reach);
        float luma = AhoyLuma(col);
        col = lerp(col, lerp(luma.xxx, col, 1.12) * AhoyRgb(0xDDD0C4), damp * open * 0.85);
        col = lerp(col, lerp(luma.xxx, col, 0.96) * float3(0.34, 0.375, 0.42), wet * open);
        slope *= 1.0 - 0.72 * wet * (1.0 - cover);                    // the wash smooths it
        rough = lerp(rough, 0.46, wet);
        rough = lerp(lerp(rough, 0.28, fresh), 0.75, smoothstep(0.0, 0.15, still - flat));
        // The tide line: what earlier, bigger waves left. A thin broken ribbon of weed and crumbs, and a fainter older one.
        float l1 = flat - highest - 0.10 - patchy.y * 0.16, l2 = flat - highest - 0.34 - patchy.x * 0.22;
        float bits = f0.g * 0.55 + sand.a * 0.45;
        float weed = smoothstep(0.055, 0.0, abs(l1)) * smoothstep(0.42, 0.60, bits + patchy.z * 0.5) + smoothstep(0.045, 0.0, abs(l2)) * smoothstep(0.52, 0.66, bits + wide.y * 0.6) * 0.65;
        col = lerp(col, lerp(AhoyRgb(0x3A2E1C), AhoyRgb(0x5D4A2A), sand.a), saturate(weed) * (1.0 - rocky) * 0.34);

        // The sheet of water itself.
        float deep = reach - flat;
        film = smoothstep(0.0, 0.035, deep) * (1.0 - rocky * 0.6) * (1.0 - smoothstep(0.02, 0.22, still - flat));   // under the sea itself the bed does not shine
        float4 f1 = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, xz / 2.7 + float2(_AhoySea.w * 0.03, 0.02 * _AhoySea.w));
        float back = saturate((wash.y - 0.28) / 0.72);
        // a crisp lip while it runs up, that thins and tears as it slides back, and lace behind it
        float lip = smoothstep(0.0, 0.012, deep) * (1.0 - smoothstep(lerp(0.045, 0.018, back), lerp(0.085, 0.035, back), deep + (f1.g - 0.5) * 0.05));
        lip *= lerp(1.0, smoothstep(0.30, 0.55, f1.b + 0.35 * (1.0 - back)), back) * (1.0 - smoothstep(0.75, 1.0, back));
        float lace = smoothstep(0.80, 0.93, max(f1.r, f1.a) + (1.0 - back) * 0.10) * smoothstep(0.26, 0.03, deep) * step(0.0, deep) * (1.0 - back) * smoothstep(0.35, 0.60, f1.b * 0.5 + f0.b * 0.5);
        // and the thin line each one leaves where it turned
        float turned = still + AHOY_SWASH * wash.z + uneven * 1.35;
        float mark = smoothstep(0.009, 0.001, abs(flat - turned)) * smoothstep(0.0, 0.15, back) * (1.0 - back) * smoothstep(0.42, 0.66, f1.b) * 0.5;
        foam = saturate(max(max(lip, lace * 0.75), mark)) * (1.0 - rocky * 0.4);
        // light net on the bed of the shallows
        float under = still - level;
        [branch] if (under > 0.02)
        {
            float a = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, xz / 3.4 + _AhoySea.w * float2(0.030, 0.021)).a;
            float b = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, xz.yx / 4.6 - _AhoySea.w * float2(0.026, 0.033)).r;
            col *= 1.0 + (1.5 * smoothstep(0.55, 0.98, max(a, b)) - 0.18) * smoothstep(0.02, 0.35, under) * exp(-under * 0.45);
        }
    }

    col = lerp(col, rockCol, rocky);
    rough = lerp(rough, s.rough, rocky);
    nLocal = normalize(n0 - lerp(float3(slope.x, 0, slope.y), rockSlope * float3(1.5, 1.5, 1.5), rocky) * (1.0 - film * 0.85));

    // Close shade under plants and stones, softer than a shadow and always there.
    s.occlusion = (1.0 - 0.78 * shade) * (1.0 - 0.30 * cover * (1.0 - turf.b) * mid) * lerp(1.0, 0.55 + 0.45 * rockHeight, rocky) * (1.0 - 0.35 * g.growth) * (1.0 - 0.25 * shut);
    col *= 1.0 - 0.30 * shade - 0.18 * g.growth;

    // Beside a stream: dark mud and wet stones, with a broken edge.
    float soak = smoothstep(0.30, 0.62, g.damp + ragged * 0.35 * step(0.01, g.damp));
    [branch] if (g.damp > 0.5)
    {
        float4 stones = SAMPLE_TEXTURE2D(_AhoyRockTex, sampler_AhoyCloudTex, p / 1.15);      // rounded stones among the silt
        col = lerp(col, lerp(AhoyRgb(0x6B5C48), AhoyRgb(0xA4957C), stones.a) * (0.45 + 0.85 * stones.b), smoothstep(0.55, 0.85, g.damp + (stones.b - 0.5) * 0.5) * 0.85);
        slope = lerp(slope, (stones.rg - 0.5) * 1.1 * near, smoothstep(0.55, 0.85, g.damp));
    }
    col *= lerp(1.0, 0.52, soak);
    rough = lerp(rough, 0.38, soak);

    // Rock that never dries: a dark skin that catches the lantern, in tongues where it seeps down the walls, and puddles on the floor.
    [branch] if (shut > 0.05)
    {
        float3 q = g.local;
        float seep = SAMPLE_TEXTURE2D(_AhoyCloudTex, sampler_AhoyCloudTex, float2((q.x + q.z * 0.8) / 3.4, q.y / 13.0 + 0.2)).r;
        float lies = smoothstep(0.80, 0.97, n0.y), pud = smoothstep(0.54, 0.66, patchy.x * 0.6 + 0.5 + (0.5 - rockHeight) * 0.5) * lies;
        float moist = shut * max(max(smoothstep(0.42, 0.62, seep) * (1.0 - lies), pud), 0.35 * lies + 0.25);
        col *= lerp(1.0, 0.50, moist);
        rough = lerp(rough, lerp(0.52, 0.10, pud), saturate(moist * 1.15));
        nLocal = normalize(lerp(nLocal, n0, pud * 0.9));
    }

    // Rain, when there is any: dark all over and dimpled.
    float rain = _AhoyUp.w * (1.0 - shut);
    [branch] if (rain > 0.01)
    {
        col *= lerp(1.0, 0.62, rain * (1.0 - film));
        rough = lerp(rough, 0.42, rain);
        [branch] if (g.dist < 22.0)
        {
            float2 ring = AhoyRainRings(AhoyToSea(s.pos).xz, _AhoySea.w) * 0.16 * rain * saturate(1.4 - g.dist / 16.0);
            nLocal = normalize(nLocal + float3(ring.x, 0, ring.y));
        }
    }

    s.albedo = lerp(col, float3(0.80, 0.84, 0.83), foam * 0.92);
    s.rough = lerp(lerp(rough, 0.07, film), 0.7, foam);
    s.metallic = 0;
    s.wet = film;
    s.cave = g.enclosed;
    s.rim = 0.12 * cover;
    s.indoors = 0;
    s.cloth = 0;
    s.through = 0.12 * cover;
}
#endif
