// The one material for everything solid in the game. See docs in AhoyLight.hlsl for the look.
Shader "Ahoy/Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0,2)) = 1
        _MaskMap("Mask (R metal, G occlusion, B glow, A smoothness)", 2D) = "white" {}
        [Toggle] _MaskOn("Use mask", Float) = 0
        _Metallic("Metallic", Range(0,1)) = 0
        _Smoothness("Smoothness", Range(0,1)) = 0.35
        _OcclusionStrength("Occlusion", Range(0,1)) = 1
        [HDR] _EmissionColor("Glow", Color) = (0,0,0,1)
        _EmissionMap("Glow map", 2D) = "white" {}
        _MaskGlow("Glow from mask B", Float) = 2.6
        [HideInInspector] _VertexTint("Vertex colours: RGB tint, A occlusion (set on import)", Float) = 0
        [Toggle] _LampDriven("Glow follows the ship's lamps", Float) = 0
        _Skin("Skin", Range(0,1)) = 0
        _Cloth("Cloth", Range(0,1)) = 0
        _Through("Light through", Range(0,1)) = 0
        _Rim("Rim", Range(0,2)) = 0.6
        _Porous("Darkens when wet", Range(0,1)) = 0.8
        _WetResponse("Gets wet", Range(0,1)) = 1
        _Painted("Painted variation", Range(0,1)) = 0.35
        _Cutoff("Alpha cutoff", Range(0,1)) = 0
        [Toggle] _FlipBack("Light back faces", Float) = 1
        _Stone("Stone of the islands laid over it", Range(0,1)) = 0
        [NoScaleOffset] _MarksTex("Scars (R which, G where it shows, B the line in its middle)", 2D) = "black" {}
        _SharkMarks("Scars it has (x) and those still fresh (y), a bit each", Vector) = (0,0,0,0)
        _Wind("Moves in the wind (grass 1, bushes 0.5, palms 0.3)", Range(0,1)) = 0
        _FadeNear("Makes way within metres of the camera (0 never)", Float) = 0
        _FadeFrom("Thins out from metres", Float) = 0
        _FadeTo("Gone at metres (0 never)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ _MARKS

            #include "Assets/Shaders/Include/AhoySurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shaders/Include/AhoyLight.hlsl"
            #if defined(_MARKS)
            #include "Assets/Shaders/Include/AhoyMarks.hlsl"
            #endif
            #include "Assets/Shaders/Include/AhoyLamps.hlsl"
            #include "Assets/Shaders/Include/AhoyStone.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
                float3 local : TEXCOORD4;
                half4 tint : TEXCOORD5;
                half left : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = AhoySway(TransformObjectToWorld(i.positionOS.xyz));
                o.left = AhoyLeft(o.positionWS, false);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                VertexNormalInputs n = GetVertexNormalInputs(i.normalOS, i.tangentOS);
                o.normalWS = n.normalWS;
                o.tangentWS = float4(n.tangentWS, i.tangentOS.w * GetOddNegativeScale());
                if (dot(i.tangentOS.xyz, i.tangentOS.xyz) < 0.01) o.tangentWS = 0;
                // object space at real scale, so painted strokes stay put on things that move
                float3x3 m = (float3x3)GetObjectToWorldMatrix();
                o.local = i.positionOS.xyz * float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
                // painted per plank by the exporter, in linear light; ignored unless the import rules found colours
                o.tint = _VertexTint > 0.5 ? half4((half3)i.color.rgb * 2, (half)i.color.a) : half4(1, 1, 1, 1);
                o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                AhoyThin(i.left, i.positionCS);
                half4 base = AhoyBase(i.uv);
                half4 mask = lerp(half4(_Metallic, 1, 0, _Smoothness), SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv), _MaskOn);

                AhoySurf s = (AhoySurf)0;
                s.pos = i.positionWS;
                s.normal = AhoyMappedNormal(i.uv, i.normalWS, i.tangentWS, front);
                s.geoNormal = normalize(i.normalWS) * ((front || _FlipBack < 0.5) ? 1.0 : -1.0);
                s.albedo = base.rgb * i.tint.rgb;
                s.metallic = mask.r;
                s.rough = 1.0 - mask.a;
                s.occlusion = lerp(1.0, mask.g * i.tint.a, _OcclusionStrength);
                s.skin = _Skin; s.cloth = _Cloth; s.through = _Through * (_Wind > 0.0 ? saturate((base.g - base.r) * 6.0 + 0.1) : 1.0);   // on a plant only the green lets light through
                s.rim = _Rim;
                s.indoors = AhoyIndoors(s.pos + s.geoNormal * 0.12);   // which side of the wall is this face on?

                // Broad brushy variation in value and warmth, along the longest streaks of the object.
                if (_Painted > 0.0)
                {
                    float3 a = abs(s.geoNormal);
                    float2 p = a.y > a.x && a.y > a.z ? i.local.xz : (a.x > a.z ? i.local.zy : i.local.xy);
                    float2 st = SAMPLE_TEXTURE2D(_AhoyCloudTex, sampler_AhoyCloudTex, p * float2(0.55, 0.16)).rb;
                    float k = (st.x * 0.6 + st.y * 0.4 - 0.5) * _Painted;
                    s.albedo = saturate(s.albedo * (1.0 + k * float3(0.75, 0.62, 0.45)));
                    s.rough = saturate(s.rough - k * 0.25);
                }

                #if defined(_MARKS)
                AhoyMarks(i.uv, s);      // only the shark's own material has these
                #endif
                float3 toEye = GetCameraPositionWS() - s.pos;
                float dist = length(toEye);
                // Loose rocks are the same stone as the hills: broken faces, moss only where the model has it.
                [branch] if (_Stone > 0.0)
                {
                    float3 nOwn = normalize(mul((float3x3)GetWorldToObjectMatrix(), s.geoNormal));
                    AhoyStoneAt r = AhoyStone(i.local + GetObjectToWorldMatrix()._m03_m13_m23 * float3(0.31, 0.0, 0.17), nOwn, 2.2, dist);
                    float moss = saturate((base.g - base.r) * 8.0);
                    s.albedo = lerp(s.albedo, lerp(r.colour * 1.1, s.albedo * (0.55 + 0.75 * r.height), max(moss, 0.12)), _Stone);
                    s.normal = normalize(s.normal - TransformObjectToWorldDir(r.slope, false) * (1.5 * _Stone));
                    s.occlusion *= lerp(1.0, 0.6 + 0.4 * r.height, _Stone);
                }
                float3 v = toEye / dist;
                s.albedo = lerp(s.albedo, AhoyLuma(s.albedo).xxx, 0.72 * _AhoyNight.x);   // paint loses its colour at night
                s.cave = AhoyCaveDeep(s.pos);
                AhoyWeather(s, _Porous, _WetResponse, dist);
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
                [branch] if (_AhoyState.z > 0.0 && _AhoyState.x < 0.5) sun.color *= AhoyCaustics(s.pos);
                float3 col = AhoySunlight(s, v, sun.direction, sun.color, sun.distanceAttenuation * sun.shadowAttenuation);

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
                    // soften the inverse-square spike right next to a lamp
                    float att = al.distanceAttenuation / (1.0 + al.distanceAttenuation * 0.35);
                    [branch] if (att > 0.001) att *= AhoyLampReach(lightIndex, s.pos);
                    col += AhoyDirect(s, v, al.direction, al.color, att * al.shadowAttenuation);
                LIGHT_LOOP_END
                #endif

                col += AhoyAmbient(s, v, ao.indirectAmbientOcclusion);
                float3 glow = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
                glow += base.rgb * (mask.b * _MaskOn * _MaskGlow);
                col += glow * lerp(1.0, AhoyLampLevel(s.pos), _LampDriven);

                float3 dirSea = AhoyToSea(-v);
                col = lerp(AhoyHaze(col, dirSea, dist), AhoyRoomGlow(col, s.pos, GetCameraPositionWS()), s.indoors);
                col = AhoyMurk(col, dirSea, dist);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Assets/Shaders/Include/AhoySurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half left : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                float3 p = AhoySway(TransformObjectToWorld(i.positionOS.xyz));
                o.left = AhoyLeft(p, true);
                float3 n = TransformObjectToWorldNormal(i.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
                o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                AhoyThin(i.left, i.positionCS);
                AhoyBase(i.uv);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Assets/Shaders/Include/AhoySurfaceInput.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half left : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = AhoySway(TransformObjectToWorld(i.positionOS.xyz));
                o.left = AhoyLeft(p, false);
                o.positionCS = TransformWorldToHClip(p);
                o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return o;
            }
            half Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                AhoyThin(i.left, i.positionCS);
                AhoyBase(i.uv);
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Assets/Shaders/Include/AhoySurfaceInput.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 tangentWS : TEXCOORD2; half left : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = AhoySway(TransformObjectToWorld(i.positionOS.xyz));
                o.left = AhoyLeft(p, false);
                o.positionCS = TransformWorldToHClip(p);
                VertexNormalInputs n = GetVertexNormalInputs(i.normalOS, i.tangentOS);
                o.normalWS = n.normalWS;
                o.tangentWS = float4(n.tangentWS, i.tangentOS.w * GetOddNegativeScale());
                if (dot(i.tangentOS.xyz, i.tangentOS.xyz) < 0.01) o.tangentWS = 0;
                o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return o;
            }
            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                AhoyThin(i.left, i.positionCS);
                AhoyBase(i.uv);
                float3 n = AhoyMappedNormal(i.uv, i.normalWS, i.tangentWS, front);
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
