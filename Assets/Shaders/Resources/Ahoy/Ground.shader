// The ground of an island: sand, turf, trodden earth and rock, and the wash of the sea on the beach. The look is in AhoyGround.hlsl.
// Points carry how much of each (third UV: sand, turf, rock, path), growth (1 - colour alpha) and how deep in a cave and how wet from fresh water (fourth UV x and y).
Shader "Ahoy/Ground"
{
    Properties
    {
        _IsleTex("Height and close shade of this island", 2D) = "black" {}
        _IslePer("1 / width of that map in metres, 0 without", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry+10" }

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        // Identical in every pass, so the SRP Batcher can keep the material on the GPU.
        CBUFFER_START(UnityPerMaterial)
        float _IslePer;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shaders/Include/AhoyGround.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float4 cover : TEXCOORD2;
                float2 cave : TEXCOORD3;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 local : TEXCOORD1;
                float3 normalOS : TEXCOORD2;
                float4 cover : TEXCOORD3;
                float3 extra : TEXCOORD4;      // growth, how deep in a cave, wet from a stream
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.local = i.positionOS.xyz;    // small numbers near the island's middle, so fine detail never swims
                o.normalOS = i.normalOS;
                o.cover = i.cover;
                o.extra = float3(1.0 - i.color.a, i.cave);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                AhoySurf s = (AhoySurf)0;
                s.pos = i.positionWS;
                s.geoNormal = normalize(TransformObjectToWorldNormal(i.normalOS));
                float3 toEye = GetCameraPositionWS() - s.pos;
                float dist = length(toEye);
                float3 v = toEye / dist;

                AhoyGroundIn g;
                g.local = i.local; g.normal = i.normalOS; g.cover = i.cover; g.growth = i.extra.x; g.enclosed = saturate(i.extra.y); g.damp = saturate(i.extra.z); g.dist = dist; g.per = _IslePer;
                float3 nLocal;
                AhoyGround(s, g, nLocal);
                s.normal = TransformObjectToWorldNormal(nLocal);
                s.albedo = lerp(s.albedo, AhoyLuma(s.albedo).xxx, 0.72 * _AhoyNight.x);
                AhoyCalmSparkle(s);

                InputData inputData = (InputData)0;
                inputData.positionWS = s.pos;
                inputData.normalWS = s.normal;
                inputData.viewDirectionWS = v;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(s.pos);
                #endif
                half4 shadowMask = half4(1, 1, 1, 1);
                AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData.normalizedScreenSpaceUV, s.occlusion);

                Light sun = GetMainLight(inputData, shadowMask, ao);
                [branch] if (_AhoyState.z > 0.0) sun.color *= AhoyCaustics(s.pos);
                float3 col = AhoyDirect(s, v, sun.direction, sun.color, sun.distanceAttenuation * sun.shadowAttenuation);

                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                {
                    Light dl = GetAdditionalLight(dirIndex, inputData, shadowMask, ao);
                    col += AhoyDirect(s, v, dl.direction, dl.color, dl.distanceAttenuation * dl.shadowAttenuation);
                }
                #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light al = GetAdditionalLight(lightIndex, inputData, shadowMask, ao);
                    float att = al.distanceAttenuation / (1.0 + al.distanceAttenuation * 0.35);
                    col += AhoyDirect(s, v, al.direction, al.color, att * al.shadowAttenuation);
                LIGHT_LOOP_END
                #endif

                col += AhoyAmbient(s, v, ao.indirectAmbientOcclusion);
                float3 dirSea = AhoyToSea(-v);
                col = AhoyMurk(AhoyHaze(col, dirSea, dist), dirSea, dist);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 Vert(Attributes i) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(i.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(i.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(i.positionOS.xyz));
                return o;
            }
            half Frag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(i.positionOS.xyz));
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5)), 0);
                #else
                return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
