// The open sea, and with _Flood = 1 the water inside the hold.
Shader "Ahoy/Sea"
{
    Properties
    {
        [Toggle] _Flood("Flood water in the hold", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Sea"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #define _SURFACE_TYPE_TRANSPARENT 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Flood;
            CBUFFER_END
            #include "Assets/Shaders/Include/AhoyWater.hlsl"
            float4 _AhoySeaCentre;  // where the mesh sits this frame, sea space x and z

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posSea : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 p = i.positionOS.xyz;
                if (_Flood > 0.5)
                {
                    p.y = _AhoySea.y;
                }
                else
                {
                    // positionOS.y holds the local grid spacing. Waves the grid can't carry fade out, far away only.
                    float cell = p.y;
                    p.xz += _AhoySeaCentre.xy;
                    float4 len = float4(length(_AhoyWaves[0].xy), length(_AhoyWaves[1].xy), length(_AhoyWaves[2].xy), length(_AhoyWaves[3].xy));
                    float4 perWave = 2.0 * AHOY_PI / max(len * cell, 1e-5);
                    p.y = _AhoySea.x + AhoyWaveHeight(p.xz, saturate((perWave - 2.0) * 0.5));
                }
                o.posSea = p;
                o.positionCS = TransformWorldToHClip(AhoyToShip(p));
                return o;
            }

            float3 LampGlints(float3 posWS, float3 n, float3 v, float2 suv, float rough)
            {
                float3 sum = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = posWS;
                inputData.normalizedScreenSpaceUV = suv;
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalLight(lightIndex, posWS, half4(1, 1, 1, 1));
                    float3 h = normalize(l.direction + v);
                    float fr = 0.02 + 0.98 * pow(1.0 - saturate(dot(v, h)), 5.0);
                    float a = l.distanceAttenuation / (1.0 + l.distanceAttenuation * 0.35) * l.shadowAttenuation;
                    float3 spec = min(AhoyGGX(saturate(dot(n, h)), rough) * fr, 10.0).xxx;
                    sum += l.color * a * (spec + float3(0.012, 0.030, 0.024)) * saturate(dot(n, l.direction) * 3.0);
                LIGHT_LOOP_END
                #endif
                return sum;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 posSea = i.posSea;
                float3 posWS = AhoyToShip(posSea);
                float hull = AhoyHullDistance(posWS);
                float inside = AhoyInsideHull(posWS);
                if (_Flood > 0.5)
                {
                    float3 e = min(posWS - (_AhoyBoxMin[2].xyz - float3(0.35, 0.6, 0.35)), _AhoyBoxMax[2].xyz + float3(0.35, 0.0, 0.35) - posWS);
                    clip(min(e.x, min(e.y, e.z)));
                }
                else clip(0.5 - inside);

                float3 toEye = GetCameraPositionWS() - posWS;
                float dist = length(toEye);
                float3 v = AhoyToSea(toEye / dist);
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float eyeHere = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                float rayPerDepth = dist / max(eyeHere, 1e-3);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float thick = max(sceneEye - eyeHere, 0.0) * rayPerDepth;
                // vertical gap to whatever is behind, for outlines where things break the surface
                float touch = thick * max(abs(v.y), 0.12);

                AhoySeaPoint s = (AhoySeaPoint)0;
                if (_Flood > 0.5) s.normal = AhoyFloodNormal(posSea.xz);
                else s = AhoySeaAt(posSea, hull, touch, dist);

                float3 nView = TransformWorldToViewDir(AhoyToShip(s.normal - float3(0, 1, 0) * dot(s.normal, float3(0, 1, 0))), false);
                float2 bend = nView.xy * float2(0.16, 0.22) * saturate(thick * 0.7) / (1.0 + eyeHere * 0.09);
                float2 ruv = clamp(suv + bend, 0.002, 0.998);
                float behindEye = LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams);
                if (behindEye < eyeHere) { ruv = suv; behindEye = sceneEye; }
                float3 behind = SampleSceneColor(ruv);
                float through = max(behindEye - eyeHere, 0.0) * rayPerDepth;

                float3 col;
                if (!front && _Flood < 0.5)
                {
                    // from underneath: a bright wobbling ceiling
                    float open = pow(saturate(abs(v.y)), 2.0);
                    col = lerp(float3(0.004, 0.10, 0.13), behind * float3(0.5, 1.0, 1.0) + float3(0.02, 0.18, 0.17), open);
                    return half4(col, 1);
                }
                float3 vShip = toEye / dist;
                float3 nShip = AhoyToShip(s.normal);
                if (_Flood > 0.5)
                {
                    float lampLevel = _AhoyLamps.z;
                    float3 room = lerp(float3(0.014, 0.040, 0.052), float3(0.160, 0.082, 0.032), lampLevel);
                    col = AhoyFloodShade(posSea, s.normal, v, behind, through, touch, LampGlints(posWS, nShip, vShip, suv, 0.16), room);
                    return half4(col, 1);
                }
                float shadow = 1.0;
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                Light sun = GetMainLight(TransformWorldToShadowCoord(posWS), posWS, half4(1, 1, 1, 1));
                shadow = sun.shadowAttenuation;
                #endif
                col = AhoySeaShade(s, posSea, v, dist, behind, through, shadow, LampGlints(posWS, nShip, vShip, suv, 0.24));
                col = AhoyHaze(col, -v, dist);
                return half4(col, 1);
            }
            ENDHLSL
        }

        // Written into the camera depth texture after the sea is drawn, only when depth of field needs it (SeaDepthPass.cs).
        Pass
        {
            Name "SeaDepth"
            Tags { "LightMode" = "AhoySeaDepth" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Flood;
            CBUFFER_END
            #include "Assets/Shaders/Include/AhoyGlobals.hlsl"
            float4 _AhoySeaCentre;
            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                float3 p = positionOS.xyz;
                p.xz += _AhoySeaCentre.xy;
                p.y = _AhoySea.x + AhoyWaveHeight(p.xz, 1.0);
                o.posWS = AhoyToShip(p);
                o.positionCS = TransformWorldToHClip(o.posWS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                clip(0.5 - AhoyInsideHull(i.posWS));
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
