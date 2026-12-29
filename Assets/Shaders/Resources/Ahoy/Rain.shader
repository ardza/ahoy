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
            float4 _AhoyDecks;        // main deck aft z, main deck fore z, quarterdeck height, foredeck height
            float4 _AhoyHatch;        // x min, z min, x max, z max
            float4 _AhoyAftHatch;
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 uvAge : TEXCOORD0; float2 look : TEXCOORD1; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                o.positionCS = float4(0, 0, -10, 1);   // off screen unless something below places it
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
                    if (AhoyIndoors(AhoyToShip(p)) > 0.3) return o;
                    float3 dir = normalize(vel);
                    float3 eye = cam - p;
                    float d = length(eye);
                    float3 side = normalize(cross(dir, eye));
                    float width = max(0.0042, d * 0.00072);
                    world = p + side * (i.uv.x - 0.5) * 2.0 * width + dir * (i.uv.y - 0.5) * (0.42 + 0.25 * seed.z);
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
                        if (p.y == 0.0 && p.x > _AhoyHatch.x && p.x < _AhoyHatch.z && p.z > _AhoyHatch.y && p.z < _AhoyHatch.w) return o;
                        if (p.y == 0.0 && p.x > _AhoyAftHatch.x && p.x < _AhoyAftHatch.z && p.z > _AhoyAftHatch.y && p.z < _AhoyAftHatch.w) return o;
                        world = AhoyToSea(p);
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
                float3 c = float3(0.58, 0.80, 0.82) * 0.75 + _AhoySunColor.rgb * 0.05 + AHOY_FLASH_COLOR * _AhoyFlash.w;
                return half4(c * a, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
