// Water thrown up round something heavy that breaks the surface. The mesh is only a grid of (about, early, layer); AhoyCrown.hlsl says where each point is.
Shader "Ahoy/Crown"
{
    Properties
    {
        _Where("Middle x z, size, own number", Vector) = (0,0,1,0)
        _Push("Goes x z, -, age", Vector) = (0,0,0,9)
        _Ring("Long axis x z, half length, half width", Vector) = (1,0,1,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+9" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shaders/Include/AhoyLight.hlsl"
            #include "Assets/Shaders/Include/AhoyCrown.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Where;
            float4 _Push;
            float4 _Ring;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; float3 at : TEXCOORD1; float2 fly : TEXCOORD2; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.pos = AhoyToShip(AhoyCrownPoint(positionOS.x, positionOS.y, positionOS.z, _Where, _Push, _Ring, o.fly));
                o.positionCS = TransformWorldToHClip(o.pos);
                o.at = positionOS.xyz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(cross(ddx(i.pos), ddy(i.pos)) + float3(0, 1e-6, 0));
                float2 water = AhoyCrownWater(i.at.x, i.at.y, i.at.z, _Where, i.fly);
                clip(water.x - 0.01);
                return half4(AhoyCrownShade(i.pos, n, GetCameraPositionWS(), water.y) * water.x, water.x);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
