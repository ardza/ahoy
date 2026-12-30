// The daylight standing in the cave under its crack: a soft column of lit air with a little dust drifting through it. Only ever adds light.
Shader "Ahoy/Shaft"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Assets/Shaders/Include/AhoyGlobals.hlsl"
            #include "Assets/Shaders/Include/AhoyCave.hlsl"
            #include "Assets/Shaders/Include/AhoyShaft.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.pos);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 eye = GetCameraPositionWS(), d = i.pos - eye;
                float far = length(d);
                float eyeHere = max(LinearEyeDepth(i.positionCS.z, _ZBufferParams), 1e-3);
                float solid = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams) * far / eyeHere;
                return half4(AhoyShaft(eye, d / far, min(solid, far)), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
