#ifndef AHOY_MARKS_INCLUDED
#define AHOY_MARKS_INCLUDED
// The shark's scars, laid into its hide. The picture says which mark a point belongs to (R, (number + 0.5) / 8), how much of it
// shows there (G) and where the line in its middle runs (B). _SharkMarks says which it has and which are fresh, a bit each: 0 the slash, 1 to 6 scrapes.
TEXTURE2D(_MarksTex);      // read with _BaseMap's sampler, which every program with this in it reads too

// How high it stands, in metres: a fresh one is a groove with a swollen edge, a healed one a low ridge with a crease.
float AhoyMarkHeight(float2 m, float fresh) { return lerp(m.x * 0.0022 - m.y * 0.0026, m.x * (1.0 - m.x) * 0.0040 - m.x * 0.0030 - m.y * 0.0060, fresh); }

void AhoyMarks(float2 uv, inout AhoySurf s)
{
    float2 dx = ddx(uv), dy = ddy(uv); float3 px = ddx(s.pos), py = ddy(s.pos);
    float2 m = SAMPLE_TEXTURE2D(_MarksTex, sampler_BaseMap, uv).gb;
    [branch] if (m.x > 0.004 && _SharkMarks.x > 0.0)
    {
        // which one is a number, not a shade: read from one point of the full picture, never blended
        uint w, h1; _MarksTex.GetDimensions(w, h1);
        float number = _MarksTex.Load(int3(frac(uv) * float2(w, h1), 0)).r * 8.0 - 0.5; uint which = (uint)max(number + 0.5, 0.0);
        if (abs(number - which) < 0.2 && ((uint)(_SharkMarks.x + 0.5) >> which & 1u) != 0u)
        {
            float fresh = (float)((uint)(_SharkMarks.y + 0.5) >> which & 1u), slash = which == 0u ? 1.0 : 0.0;
            float h = AhoyMarkHeight(m, fresh);
            float hx = AhoyMarkHeight(SAMPLE_TEXTURE2D_GRAD(_MarksTex, sampler_BaseMap, uv + dx, dx, dy).gb, fresh) - h;
            float hy = AhoyMarkHeight(SAMPLE_TEXTURE2D_GRAD(_MarksTex, sampler_BaseMap, uv + dy, dx, dy).gb, fresh) - h;
            float3 rx = cross(py, s.normal), ry = cross(s.normal, px); float det = dot(px, rx), most = 1.2 * abs(det);
            s.normal = normalize(max(abs(det), 1e-9) * s.normal - clamp((rx * hx + ry * hy) * (det < 0.0 ? -1.0 : 1.0), -most, most));

            float edge = smoothstep(0.02, 0.60, m.x), show = smoothstep(0.30, 0.95, m.x * lerp(1.2, 1.0, slash)), groove = smoothstep(0.10, 0.75, m.y);
            // healed: pale, thinning out into the hide it has closed with; a crease only in the slash
            float3 old = lerp(lerp(float3(0.36, 0.42, 0.41), float3(0.58, 0.54, 0.44), slash), float3(0.25, 0.20, 0.17), groove * 0.50 * slash);
            // fresh: the hide bruised dark about it, a dull red, nearly black in the groove, and wet
            float3 raw = lerp(float3(0.200, 0.046, 0.042), float3(0.050, 0.010, 0.012), groove * 0.90);
            float3 hide = s.albedo * lerp(1.0, lerp(1.10, 0.62, fresh), edge);
            s.albedo = lerp(hide, lerp(old, raw, fresh), show * lerp(lerp(0.62, 0.80, slash), 0.92, fresh));
            s.rough = lerp(s.rough, lerp(min(s.rough + 0.06, 1.0), 0.20, fresh), edge);
            s.skin = max(s.skin, show * fresh * 0.4);
        }
    }
}
#endif
