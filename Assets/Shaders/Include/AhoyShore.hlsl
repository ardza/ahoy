#ifndef AHOY_SHORE_INCLUDED
#define AHOY_SHORE_INCLUDED
// Where the sea meets the island. The ground and the water are drawn by different shaders, so both ask here how far the
// present wave has run up the sand. Include after AhoyGlobals.hlsl. For looks only: nothing in the game reads it.
float4 _AhoyShore;          // the island's middle in sea space x and z, 1 / width of its map in metres, 1 when there is an island
float4 _AhoyShoreTurn;      // cos and sin of which way the island is turned
TEXTURE2D(_AhoyShoreTex);   SAMPLER(sampler_AhoyShoreTex);     // R height of the ground in metres, G shade under plants and rocks

// Where a place in the sea is on the island's own map, 0..1.
float2 AhoyShoreUV(float2 xzSea)
{
    float2 d = xzSea - _AhoyShore.xy;
    return float2(d.x * _AhoyShoreTurn.x - d.y * _AhoyShoreTurn.y, d.x * _AhoyShoreTurn.y + d.y * _AhoyShoreTurn.x) * _AhoyShore.z + 0.5;
}

// Height averaged over a stride or so (r in map units).
float AhoyShoreSoft(TEXTURE2D_PARAM(map, samp), float2 uv, float r)
{
    float h = SAMPLE_TEXTURE2D_LOD(map, samp, uv, 0).r;
    h += SAMPLE_TEXTURE2D_LOD(map, samp, uv + float2(r, r * 0.4), 0).r + SAMPLE_TEXTURE2D_LOD(map, samp, uv - float2(r, r * 0.4), 0).r;
    h += SAMPLE_TEXTURE2D_LOD(map, samp, uv + float2(-r * 0.4, r), 0).r + SAMPLE_TEXTURE2D_LOD(map, samp, uv - float2(-r * 0.4, r), 0).r;
    return h * 0.2;
}

// Height of the ground there, or deep water when there is no island.
float AhoyShoreHeight(float2 xzSea)
{
    if (_AhoyShore.w < 0.5) return -20.0;
    float2 uv = AhoyShoreUV(xzSea);
    float2 e = abs(uv - 0.5);
    return max(e.x, e.y) < 0.495 ? AhoyShoreSoft(TEXTURE2D_ARGS(_AhoyShoreTex, sampler_AhoyShoreTex), uv, 0.9 * _AhoyShore.z) : -20.0;
}

// The same without the smoothing.
float AhoyShoreRough(float2 xzSea)
{
    float2 uv = AhoyShoreUV(xzSea);
    return _AhoyShore.w > 0.5 && max(abs(uv.x - 0.5), abs(uv.y - 0.5)) < 0.495 ? SAMPLE_TEXTURE2D_LOD(_AhoyShoreTex, sampler_AhoyShoreTex, uv, 0).r : -20.0;
}

// One wave after another: quickly up the sand, slowly back, each a little different, and not all along the beach at once.
// x: how far up it is now 0..1. y: where in its turn 0..1.  z: this wave's own strength.
float3 AhoySwash(float2 xzSea)
{
    float along = SAMPLE_TEXTURE2D_LOD(_AhoyCloudTex, sampler_AhoyCloudTex, xzSea / 90.0, 2.0).r;
    float ph = _AhoySea.w / 7.0 + along * 3.0;
    float u = frac(ph);
    float own = 0.62 + 0.38 * AhoyHash2(floor(ph).xx * float2(0.37, 0.71) + 3.0).x;
    float up = u < 0.28 ? sin(u / 0.28 * 1.5708) : cos((u - 0.28) / 0.72 * 1.5708);
    return float3(up * own, u, own);
}
// How high above the still water the strongest wave washes, in metres. On these beaches that is some two metres of sand.
#define AHOY_SWASH 0.36
#endif
