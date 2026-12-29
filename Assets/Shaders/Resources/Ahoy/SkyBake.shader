// Paints the storm sky into a half-octahedral map, one strip a frame (SkySystem.cs).
Shader "Hidden/Ahoy/SkyBake"
{
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Assets/Shaders/Include/AhoySky.hlsl"
            float4 _AhoySkySize; // width, height, 1/w, 1/h
            float4 Vert(uint id : SV_VertexID) : SV_POSITION
            {
                return float4(id == 1 ? 3.0 : -1.0, id == 2 ? 3.0 : -1.0, 0.5, 1.0);
            }
            float4 Frag(float4 p : SV_POSITION) : SV_Target
            {
                return AhoyPaintSky(AhoySkyDir(p.xy * _AhoySkySize.zw), _AhoySunSea.xyz, _AhoySea.z);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
