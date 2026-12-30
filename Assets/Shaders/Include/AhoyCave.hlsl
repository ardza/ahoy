#ifndef AHOY_CAVE_INCLUDED
#define AHOY_CAVE_INCLUDED
// Daylight under the ground. How deep in the cave a place is comes with the rock's mesh; for everybody and everything else it is on a small map
// (CaveLight.cs). 0 in the open, 1 where no daylight comes, 2 at the back of a pocket where not even the faint rest of it does.
// Include after AhoyGlobals.hlsl. Costs one comparison while there is no cave near.
float4 _AhoyCave;           // the island's middle in sea space x and z, cos and sin of which way it is turned
float4 _AhoyCaveBox;        // the map in the island's own space: x and z of its corner, 1 / its width and depth in metres (0 when there is no cave)
TEXTURE2D(_AhoyCaveTex); SAMPLER(sampler_AhoyCaveTex);    // its own sampler: a borrowed one breaks any shader that doesn't use the texture it is named after. R how deep, G height of the roof
float4 _AhoyCaveCrack;      // where daylight falls in: ship space, w its radius (0 when there is none)
float4 _AhoyCaveBeam;       // which way it falls, w metres to the floor

float AhoyCaveDeep(float3 posShip)
{
    float deep = 0.0;
    [branch] if (_AhoyCaveBox.z > 0.0)
    {
        float2 d = posShip.xz - _AhoyCave.xy;
        float2 uv = (float2(d.x * _AhoyCave.z - d.y * _AhoyCave.w, d.x * _AhoyCave.w + d.y * _AhoyCave.z) - _AhoyCaveBox.xy) * _AhoyCaveBox.zw;
        [branch] if (all(uv > 0.0) && all(uv < 1.0))
        {
            float2 t = SAMPLE_TEXTURE2D_LOD(_AhoyCaveTex, sampler_AhoyCaveTex, uv, 0).rg;
            deep = t.r * smoothstep(t.g + 0.9, t.g + 0.4, posShip.y);        // on top of the hill it is day
        }
    }
    return deep;
}

// What is left of the light of the sky. It falls off quickly behind the first bend.
float AhoyCaveDay(float deep) { float o = 1.0 - min(deep, 1.0); return o * o * (0.35 + 0.65 * o); }
// The sun itself comes only a step or two in.
float AhoyCaveSun(float deep) { return smoothstep(0.35, 0.05, deep); }

// The colour of the daylight that comes down the crack.
float3 AhoyCrackColour() { return _AhoySunColor.rgb * 0.62 + AhoySkySample(float3(0, 1, 0), _AhoySkyBlend.y - 1.0).rgb * 1.6 + AHOY_FLASH_COLOR * _AhoyFlash.w * 0.3; }

// How much of it falls straight on this place.
float AhoyCrackFalls(float3 pos)
{
    float3 q = pos - _AhoyCaveCrack.xyz; float down = dot(q, _AhoyCaveBeam.xyz);
    float r = _AhoyCaveCrack.w + 0.055 * max(down, 0.0), far = length(q - _AhoyCaveBeam.xyz * down);
    return (1.0 - smoothstep(r * 0.55, r * 1.15, far)) * smoothstep(-6.0, -3.0, down);
}

// The rest that finds its way in there, as light from all around: a cold breath of it wherever one can walk, and what the lit floor under the
// crack throws back at the walls.
float3 AhoyCaveRest(float3 pos, float3 n, float deep)
{
    float3 rest = float3(0.070, 0.094, 0.104) * (saturate(2.0 - deep) * saturate(deep * 2.0)) * (0.75 + 0.35 * n.y);
    [branch] if (_AhoyCaveCrack.w > 0.0)
    {
        float3 to = _AhoyCaveCrack.xyz + _AhoyCaveBeam.xyz * (_AhoyCaveBeam.w - 0.4) - pos; float d2 = dot(to, to);
        float faces = saturate(dot(n, to) / sqrt(d2 + 0.01) * 0.6 + 0.4);
        rest += AhoyCrackColour() * float3(1.0, 0.90, 0.76) * (0.95 * faces / (1.6 + d2)) * saturate(1.0 - d2 / 170.0) * saturate(2.0 - deep);
    }
    return rest;
}
#endif
