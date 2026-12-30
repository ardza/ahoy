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
            #include "Assets/Shaders/Include/AhoyLamps.hlsl"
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
                    p.y = _AhoySea.x + AhoyWaveHeight(p.xz, saturate((perWave - 2.0) * 0.5)) + AhoySharkLift(p.xz) * _AhoyShark.w;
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
                    float a = l.distanceAttenuation / (1.0 + l.distanceAttenuation * 0.35) * l.shadowAttenuation * AhoyLampReach(lightIndex, posWS);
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
                    float3 e = min(posWS - (_AhoyBoxMin[2].xyz - float3(0.35, 0.6, 0.35)), _AhoyBoxMax[2].xyz + float3(0.35, 0.08, 0.35) - posWS);
                    // it stops at the planking, and brims up through the open hatches to the level of the deck
                    float room = min(min(e.x, min(e.y, e.z)), -hull - 0.12);
                    float hatch = max(AhoyInRect(posWS.xz, _AhoyHatch), AhoyInRect(posWS.xz, _AhoyAftHatch)) - 0.5;
                    clip(max(room, min(hatch, min(posWS.y + 0.3, 0.12 - posWS.y))));
                }
                else
                {
                    clip(0.5 - inside);
                    // well inland the ground hides it, except from someone in the cave underneath, who has a pool of his own
                    clip(_AhoySea.x + 1.0 - AhoyShoreRough(posSea.xz));
                }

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
                else
                {
                    s = AhoySeaAt(posSea, hull, touch, dist);
                    [branch] if (_AhoyShark.w * _AhoySharkDo.z > 0.0 && v.y > 0.0) s.shape = AhoySharkShape(posSea.xz, v, s.normal.xz, thick) * _AhoyShark.w;
                }

                float3 nView = TransformWorldToViewDir(AhoyToShip(s.normal - float3(0, 1, 0) * dot(s.normal, float3(0, 1, 0))), false);
                float2 bend = nView.xy * float2(0.16, 0.22) * saturate(thick * 0.7) / (1.0 + eyeHere * 0.09);
                float2 ruv = clamp(suv + bend, 0.002, 0.998);
                float behindEye = LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams);
                if (behindEye < eyeHere) { ruv = suv; behindEye = sceneEye; }
                float3 behind = SampleSceneColor(ruv);
                float through = max(behindEye - eyeHere, 0.0) * rayPerDepth;

                float3 col;
                if (!front)
                {
                    // From underneath: overhead a wobbling window on the world above, further out a mirror of the deep.
                    float3 down = -s.normal;
                    float window = smoothstep(0.58, 0.76, dot(v, down));
                    float3 mirror = AhoyMurkColor(reflect(-v, down)) * 1.15;
                    float3 day = AhoySkySample(float3(0, 1, 0), _AhoySkyBlend.y - 1.0).rgb * float3(0.35, 0.95, 0.90);
                    mirror += day * (s.foam * 0.55 + s.soft * 0.20) * (1.0 - _Flood);
                    // what is behind already went through the water on its own way to the eye
                    float3 above = behind * float3(0.70, 0.96, 0.96) + float3(0.002, 0.016, 0.016);
                    col = lerp(AhoyMurk(mirror, -v, dist), above, window * (1.0 - 0.7 * s.foam));
                    return half4(col, 1);
                }
                float3 vShip = toEye / dist;
                float3 nShip = AhoyToShip(s.normal);
                if (_Flood > 0.5)
                {
                    float lampLevel = _AhoyLamps.z;
                    float3 room = lerp(AhoyGrey(float3(0.014, 0.040, 0.052)), float3(0.160, 0.082, 0.032), lampLevel);
                    col = AhoyFloodShade(posSea, s.normal, v, behind, through, touch, LampGlints(posWS, nShip, vShip, suv, 0.16), room);
                    return half4(AhoyMurk(col, -v, dist), 1);
                }
                float shadow = 1.0;
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                Light sun = GetMainLight(TransformWorldToShadowCoord(posWS), posWS, half4(1, 1, 1, 1));
                shadow = sun.shadowAttenuation;
                #endif
                float3 glints = LampGlints(posWS, nShip, vShip, suv, 0.24);
                col = AhoyHaze(AhoySeaShade(s, posSea, v, dist, behind, through, shadow, glints), -v, dist);
                // sea that has come in over the sill of the cabin or galley is lit like the room, not like the open sea
                float room = AhoyIndoors(posWS);
                [branch] if (room > 0.0)
                {
                    float3 n = normalize(AhoyFloodNormal(posSea.xz) + s.swell * 0.6);
                    float3 tone = lerp(AhoyGrey(float3(0.014, 0.040, 0.052)), float3(0.160, 0.082, 0.032), AhoyLampLevel(posWS));
                    col = lerp(col, AhoyFloodShade(posSea, n, v, behind, through, touch, glints, tone), room);
                }
                col = AhoyMurk(col, -v, dist);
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
