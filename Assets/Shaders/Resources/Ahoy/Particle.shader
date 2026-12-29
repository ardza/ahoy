// Spray, smoke, droplets and embers. _Mode: 0 soft puff from the atlas, 1 soft round droplet, 2 glowing ember.
Shader "Ahoy/Particle"
{
    Properties
    {
        _MainTex("Puffs (normal xy, density, wisps)", 2D) = "white" {}
        _Mode("Mode", Float) = 0
        _SunThrough("Glow against the sun", Range(0,2)) = 1
        _Softness("Fade where it meets things (m)", Float) = 0.6
        [HDR] _Tint("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Assets/Shaders/Include/AhoyGlobals.hlsl"
            #include "Assets/Shaders/Include/AhoyLamps.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Tint;
            float _Mode;
            float _SunThrough;
            float _Softness;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 toEye = GetCameraPositionWS() - i.positionWS;
                float dist = length(toEye);
                float3 v = toEye / dist;
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float eye = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                float gap = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams) - eye;
                float fade = saturate(gap / max(_Softness, 0.01)) * saturate((eye - 0.25) * 1.6);
                float2 c = i.uv * 2.0 - 1.0;
                float r2 = dot(c, c);
                if (_Mode > 1.5)
                {
                    float g = exp(-r2 * 5.0) - 0.0067;
                    return half4(i.color.rgb * _Tint.rgb * (max(g, 0.0) * i.color.a * fade), 0);
                }
                float a; float3 n;
                if (_Mode > 0.5)
                {
                    a = smoothstep(1.0, 0.35, r2) * i.color.a;
                    n = float3(c, sqrt(saturate(1.0 - r2)));
                }
                else
                {
                    a = lerp(t.b, t.a, 0.6) * i.color.a;
                    n = float3(t.xy * 2.0 - 1.0, 0.5);
                }
                a *= fade * _Tint.a;
                clip(a - 0.002);
                float3 nW = normalize(mul(n, (float3x3)UNITY_MATRIX_V));
                float3 nSea = AhoyToSea(nW);
                float indoors = AhoyIndoors(i.positionWS);
                float3 sky = AhoySkySample(float3(nSea.x * 0.5, 1.0, nSea.z * 0.5), _AhoySkyBlend.y - 1.5).rgb;
                float3 light = lerp(sky * (2.1 + nSea.y * 0.9) + 0.03, float3(0.16, 0.085, 0.035) * AhoyLampLevel(i.positionWS) + 0.02, indoors);
                float back = pow(saturate(dot(-v, _AhoySun.xyz)), 4.0) * _SunThrough;
                light += _AhoySunColor.rgb * (saturate(dot(nW, _AhoySun.xyz) * 0.6 + 0.4) * 0.30 + back * 0.6 * (1.0 - a * 0.5)) * (1.0 - indoors) * (1.0 - 0.6 * _AhoyNight.x);
                light += 0.05 * _AhoyNight.x * (1.0 - indoors);
                light += AHOY_FLASH_COLOR * _AhoyFlash.w * lerp(0.6, 0.25, _AhoyNight.x) * (1.0 - indoors);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = suv;
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    light += l.color * (l.distanceAttenuation / (1.0 + l.distanceAttenuation * 0.35)) * 0.22 * AhoyLampReach(lightIndex, i.positionWS);
                LIGHT_LOOP_END
                #endif
                float3 col = i.color.rgb * _Tint.rgb * light;
                col = AhoyMurk(AhoyHaze(col, AhoyToSea(-v), dist), AhoyToSea(-v), dist);
                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
