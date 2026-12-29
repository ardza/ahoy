// Rain and the little splashes it makes, moved entirely on the graphics card. One mesh, one draw call.
Shader "Ahoy/Rain"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/Include/AhoyGlobals.hlsl"
            float4 _AhoyRainAmount;   // x = share of drops falling, y = share of splashes
            float4 _AhoyWind;         // sea space velocity of the rain, metres a second

            // Where a drop at p came through the plane of the main deck: is that an open hatch?
            bool ThroughHatch(float3 p, float3 velShip)
            {
                float2 c = p.xz - velShip.xz * (p.y / min(velShip.y, -1.0));
                return max(AhoyInRect(c, _AhoyHatch), AhoyInRect(c, _AhoyAftHatch)) > 0.5;
            }
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 uvAge : TEXCOORD0; float2 look : TEXCOORD1; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                o.positionCS = float4(0, 0, -10, 1);   // off screen unless something below places it
                if (_AhoyState.z > 0.0) return o;      // no rain under water
                float3 seed = i.positionOS.xyz;
                float order = i.kind.y;
                float3 cam = AhoyToSea(GetCameraPositionWS());
                float t = _AhoySea.w;
                float3 world;
                if (i.kind.x < 0.5)
                {
                    if (order > _AhoyRainAmount.x) return o;
                    float3 size = float3(24, 15, 24);
                    float3 vel = _AhoyWind.xyz * (0.85 + 0.3 * seed.x);
                    float3 p = cam + (frac(seed + (vel * t - cam) / size) - 0.5) * size;
                    float3 ps = AhoyToShip(p);
                    if (AhoyIndoors(ps) > 0.3 && !(ps.y < 0.0 && ThroughHatch(ps, AhoyToShip(vel)))) return o;
                    float3 dir = normalize(vel);
                    float3 eye = cam - p;
                    float d = length(eye);
                    float3 side = normalize(cross(dir, eye));
                    float width = max(0.0042, d * 0.00072);
                    world = p + side * (i.uv.x - 0.5) * 2.0 * width + dir * (i.uv.y - 0.5) * (0.42 + 0.25 * seed.z) * (1.0 + 0.9 * _AhoyNight.x);
                    o.look = float2(0, 0.0042 / width * saturate((d - 0.7) * 0.8) * saturate(2.2 - d / 6.0));
                }
                else
                {
                    if (order > _AhoyRainAmount.y) return o;
                    float clock = t * 2.6 + seed.x * 7.0;
                    float age = frac(clock);
                    float2 h = AhoyHash2(float2(floor(clock), seed.y * 911.0)) - 0.5;
                    float3 camShip = GetCameraPositionWS();
                    float3 p = float3(camShip.x + h.x * 18.0, 0, camShip.z + h.y * 18.0);
                    float w = AhoyHullHalfWidth(p.z, 0.0) - 0.25;
                    if (abs(p.x) < w && p.z > _AhoyHull.w && p.z < _AhoyHull.z - 1.0)
                    {
                        p.y = p.z < _AhoyDecks.x ? _AhoyDecks.z : (p.z > _AhoyDecks.y ? _AhoyDecks.w : 0.0);
                        world = AhoyToSea(p);
                        if (p.y == 0.0 && max(AhoyInRect(p.xz, _AhoyHatch), AhoyInRect(p.xz, _AhoyAftHatch)) > 0.5)
                        {
                            // through the hatch to the floor below, or the flood if that comes first
                            float3 vs = AhoyToShip(_AhoyWind.xyz);
                            float fall = max(0.0, min((_AhoyBelow.y - p.y) / min(vs.y, -1.0), (_AhoySea.y - world.y) / _AhoyWind.y));
                            world += _AhoyWind.xyz * fall;
                        }
                        else world.y = max(world.y, _AhoySea.x + AhoyWaveHeight(world.xz, 1.0));   // on the water where the deck is awash
                    }
                    else
                    {
                        world = AhoyToSea(p);
                        world.y = _AhoySea.x + AhoyWaveHeight(world.xz, 1.0);
                    }
                    float3 eye = normalize(cam - world);
                    float3 side = normalize(cross(float3(0, 1, 0), eye));
                    float s = (0.07 + 0.08 * seed.z) * (0.45 + age * 0.8);
                    world += side * (i.uv.x - 0.5) * 2.0 * s + float3(0, 1, 0) * i.uv.y * s * 1.2;
                    o.look = float2(1, (1.0 - age) * 0.55);
                }
                o.uvAge = float3(i.uv, frac(t * 2.6 + seed.x * 7.0));
                o.positionCS = TransformWorldToHClip(AhoyToShip(world));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uvAge.xy;
                float a;
                if (i.look.x < 0.5)
                {
                    a = (1.0 - AhoySq(uv.x * 2.0 - 1.0)) * smoothstep(0.0, 0.25, uv.y) * smoothstep(1.0, 0.6, uv.y) * 0.34;
                }
                else
                {
                    // a tiny crown: two curling lips that open as it ages
                    float x = abs(uv.x * 2.0 - 1.0), age = i.uvAge.z;
                    float lip = 0.25 + 0.55 * age;
                    float height = saturate(x / lip) * (1.0 - 0.6 * age) * 0.9;
                    a = (1.0 - smoothstep(0.05, 0.16, abs(uv.y - height))) * step(x, lip + 0.12);
                    a = max(a, (1.0 - smoothstep(0.03, 0.10, length(float2(x - lip * 0.7, uv.y - 0.85 * (1.0 - age * age))))) * 0.9);
                }
                a *= i.look.y;
                float3 c = lerp(AhoyGrey(float3(0.58, 0.80, 0.82)) * (1.0 - 0.7 * _AhoyNight.w), 0.78, _AhoyNight.x) * 0.75 * lerp(1.0, 0.28, _AhoyNight.x) + _AhoySunColor.rgb * 0.05 + AHOY_FLASH_COLOR * _AhoyFlash.w;
                return half4(c * a, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
