// A footprint in the sand: darkens and lightens what is already drawn, so it takes the colour and light of the sand it is in.
// Points: UV 0..1 over the foot (Y towards the toes), second UV: when it was made, how many seconds it lasts, 1 left or -1 right.
Shader "Ahoy/Print"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-150" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Print"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor SrcColor, Zero One
            ZWrite Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/Include/AhoyGlobals.hlsl"
            #include "Assets/Shaders/Include/AhoyShore.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 forwardOS : NORMAL; float2 uv : TEXCOORD0; float3 life : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float2 sun : TEXCOORD2; float2 left : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.pos = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.pos + normalize(GetCameraPositionWS() - o.pos) * 0.03);    // a hair nearer, so the ground it lies on never cuts it
                o.uv = i.uv;
                float3 f = TransformObjectToWorldDir(i.forwardOS), r = normalize(cross(float3(0, 1, 0), f));
                o.sun = float2(dot(_AhoySun.xyz, r), dot(_AhoySun.xyz, f));       // which side of the hollow is lit
                float age = (_Time.y - i.life.x) / max(i.life.y, 0.01);
                o.left = float2(age < 0.0 ? 0.0 : saturate((1.0 - age) * 2.5), i.life.z);
                return o;
            }

            // Depth of a boot in the sand: a broad ball, a waist and a heel.
            float Boot(float2 uv, float side)
            {
                float2 p = (uv - 0.5) * float2(1.0, 2.0) * 1.15;      // a quad twice as long as wide
                p.x += side * 0.05 * p.y;
                float ball = length((p - float2(0, 0.30)) / float2(0.27, 0.46)), heel = length((p - float2(0, -0.55)) / float2(0.21, 0.27));
                float a = smoothstep(1.12, 0.80, ball), b = smoothstep(1.15, 0.75, heel);
                return 1.0 - (1.0 - a) * (1.0 - b);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float side = i.left.y, e = 0.045;
                float d = Boot(i.uv, side);
                float2 g = float2(Boot(i.uv + float2(e, 0), side) - Boot(i.uv - float2(e, 0), side), Boot(i.uv + float2(0, e * 0.5), side) - Boot(i.uv - float2(0, e * 0.5), side));
                float2 xz = AhoyToSea(i.pos).xz;
                float level = AhoyToSea(i.pos).y - _AhoySea.x - AhoyWaveHeight(xz, 1.0);
                float dry = smoothstep(0.0, 0.03, level - AHOY_SWASH * AhoySwash(xz).x);     // nothing shows through the wash
                float shade = 0.5 + dot(g, i.sun) * 0.42 - d * 0.13;                           // the wall towards the sun is dark, the far one bright
                return half4(lerp(0.5, clamp(shade, 0.20, 0.74), i.left.x * dry).xxx, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
