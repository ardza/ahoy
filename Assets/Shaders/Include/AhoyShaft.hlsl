#ifndef AHOY_SHAFT_INCLUDED
#define AHOY_SHAFT_INCLUDED
// Lit air along a line of sight from the eye, as far as something solid: eight steps through the column under the crack.
float3 AhoyShaft(float3 eye, float3 dir, float solid)
{
    float3 a = _AhoyCaveCrack.xyz, b = _AhoyCaveBeam.xyz;
    float wide = (_AhoyCaveCrack.w + 0.055 * _AhoyCaveBeam.w) * 1.2;
    // where the line passes through a pipe about the column
    float3 q = eye - a, dn = dir - b * dot(dir, b), qn = q - b * dot(q, b);
    float A = max(dot(dn, dn), 1e-5), B = dot(dn, qn), C = dot(qn, qn) - wide * wide, D = B * B - A * C;
    float3 col = 0.0;
    [branch] if (D > 0.0)
    {
        float r = sqrt(D), from = max((-B - r) / A, 0.0), to = min(min((-B + r) / A, solid), from + 9.0);
        [branch] if (to > from)
        {
            float step1 = (to - from) / 8.0, sum = 0.0, t = _AhoySea.w;
            for (int i = 0; i < 8; i++)
            {
                float3 p = eye + dir * (from + (i + 0.5) * step1);
                float down = dot(p - a, b);
                float dust = SAMPLE_TEXTURE2D_LOD(_AhoyCloudTex, sampler_AhoyCloudTex, float2(p.x * 0.8 + p.z * 0.6 + t * 0.05, p.y - t * 0.03) / 3.7, 1.0).r;
                sum += AhoyCrackFalls(p) * smoothstep(_AhoyCaveBeam.w + 0.2, _AhoyCaveBeam.w - 1.6, down) * (0.45 + 1.1 * dust);
            }
            // motes, near ones only, each on its own slow way
            float3 c = eye + dir * (from + (to - from) * 0.5); float2 m = float2(dot(c.xz, normalize(float2(dir.z, -dir.x) + 1e-4)), c.y) * 9.0 + float2(t * 0.16, -t * 0.10);
            float2 h = AhoyHash2(floor(m)), e = frac(m) - 0.3 - 0.4 * h;
            float mote = step(0.86, h.x) * smoothstep(0.012, 0.002, dot(e, e)) * saturate(sin(t * (0.5 + h.y) + h.y * 40.0)) * smoothstep(9.0, 4.0, length(c - eye));
            sum *= step1;
            col = AhoyCrackColour() * (sum * 0.050 + mote * saturate(sum) * 0.35);
        }
    }
    return col;
}
#endif
