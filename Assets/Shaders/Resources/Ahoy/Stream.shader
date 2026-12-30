// A brook of fresh water on an island: a clear ribbon laid just above its bed. UV x 0..1 from bank to bank, UV y metres downhill.
// Fresh water shows its bed, mirrors the sky at a slant, runs quicker in the middle and turns white only at the edges and over stones.
Shader "Ahoy/Stream"
{
    Properties
    {
        _Speed("Metres a second", Float) = 0.7
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-140" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Stream"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Assets/Shaders/Include/AhoyLight.hlsl"
            // metres of water in front of whatever is behind this point
            float Behind(float4 positionCS, float3 posWS)
            {
                float here = LinearEyeDepth(positionCS.z, _ZBufferParams);
                return max(LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(positionCS)), _ZBufferParams) - here, 0.0) * distance(posWS, GetCameraPositionWS()) / max(here, 1e-3);
            }
            CBUFFER_START(UnityPerMaterial)
            float _Speed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float3 normal : TEXCOORD2; float2 from : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.pos = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.pos);
                o.normal = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                o.from = i.positionOS.xz;       // in a pool: from where the trickle lands
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // UV x: 0..1 from bank to bank of running water, -1 the still water of a pool, 2..3 once round a falling trickle.
                bool still = i.uv.x < -0.5, falls = i.uv.x > 1.5;
                float t = _AhoySea.w * _Speed, across = still || falls ? 0.0 : i.uv.x * 2.0 - 1.0, mid = 1.0 - across * across;
                float2 q = still ? i.from + float2(0.0, t * 0.85) : float2(i.uv.x * 1.5, i.uv.y);      // the pattern of still water hardly moves
                // two layers sliding down at their own pace
                float4 a = SAMPLE_TEXTURE2D(_AhoyWaterTex, sampler_AhoyWaterTex, float2(q.x / 1.1, q.y / 1.9 - t / 1.9));
                float4 b = SAMPLE_TEXTURE2D(_AhoyWaterTex, sampler_AhoyWaterTex, float2(q.x / 0.7 + 0.3, q.y / 0.9 - t * 1.35 / 0.9));
                float4 f = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, float2(q.x / 1.6, q.y / 2.2 - t * 0.8 / 2.2));
                float3 n0 = normalize(i.normal);
                float2 slope = (a.xy + b.xy - 1.0) * 0.30 * (0.35 + 0.65 * mid);
                float lands = 0.0;
                [branch] if (still)
                {
                    // rings run out from where the trickle lands, uneven and soon lost
                    float r = max(length(i.from), 1e-3); float2 go = TransformObjectToWorldDir(float3(i.from.x, 0, i.from.y) / r, false).xz;
                    float live = 0.5 + 0.5 * sin(t * 3.1) * sin(t * 1.9 + 1.0);
                    slope = slope * 0.28 + go * (cos(r * 44.0 + (f.b - 0.5) * 2.0 - t * 11.0) * 0.42 * exp(-r * 2.2) * smoothstep(0.02, 0.10, r) * (0.65 + 0.35 * live));
                    float4 s0 = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, i.from / 0.42 + float2(0.0, t * 0.13));
                    lands = smoothstep(0.50, 0.72, s0.a * 0.5 + s0.g * 0.5 + 0.30 - r * (3.4 - live));
                }
                float3 n = normalize(n0 + float3(slope.x, 0, slope.y));
                float3 toEye = GetCameraPositionWS() - i.pos;
                float dist = length(toEye);
                float3 v = toEye / dist;
                n = dot(n, v) < 0.02 ? normalize(n + v * (0.02 - dot(n, v))) : n;

                float fresnel = 0.05 + 0.95 * pow(1.0 - saturate(dot(n, v)), 5.0);
                fresnel *= falls ? 0.5 : 1.0;
                float3 r = AhoyToSea(reflect(-v, n));
                r.y = max(r.y, 0.03);
                float cave = AhoyCaveDeep(i.pos), day = AhoyCaveDay(cave);
                float shadow = AhoyCaveSun(cave) * MainLightRealtimeShadow(TransformWorldToShadowCoord(i.pos));
                float3 h = normalize(_AhoySun.xyz + v);
                float glint = min(AhoyGGX(saturate(dot(n, h)), 0.13) * 0.05, 9.0) * shadow;
                float3 light = _AhoySunColor.rgb * shadow * saturate(_AhoySun.y + 0.25) * 0.55 + AhoySkyReflect(float3(0, 1, 0), 1.0) * 0.9 * day;
                float3 rest = 0.0;
                [branch] if (cave > 0.0) { rest = AhoyCaveRest(i.pos, n, cave); light += rest * 1.5 + AhoyCrackColour() * (AhoyCrackFalls(i.pos) * 0.5 * step(0.01, _AhoyCaveCrack.w)); }

                float deep = Behind(i.positionCS, i.pos) * max(v.y, 0.15);                       // the ribbon runs on under the banks, so its edge is where it gets shallow
                float edge = 1.0 - smoothstep(0.02, 0.10, deep + (f.b - 0.5) * 0.08);
                float steep = still || falls ? 0.0 : saturate((0.97 - n0.y) * 9.0);                                    // it breaks where it falls
                float white = saturate(edge * smoothstep(0.45, 0.62, f.g * 0.5 + f.b * 0.5) * 0.45 + steep * smoothstep(0.42, 0.60, f.g * 0.6 + a.x * 0.4));
                float strand = 0.0;
                [branch] if (falls)
                {
                    // thin clear water: threads of light sliding down it, faster than any creek
                    float4 s1 = SAMPLE_TEXTURE2D(_AhoyFoamTex, sampler_AhoyFoamTex, float2(i.uv.x * 0.5, i.uv.y * 0.55 - t * 1.9));
                    strand = smoothstep(0.52, 0.80, s1.g * 0.6 + s1.b * 0.4) * 0.55;
                }
                white = still ? max(white * 0.20, lands * 0.75) : falls ? strand : white;
                float tint = falls ? 0.10 : 0.42 * smoothstep(0.0, still ? 0.24 : 0.35, deep);                                                       // only a breath of green in the deep middle
                float soft = (falls ? 1.0 : smoothstep(0.0, 0.03, deep)) * smoothstep(1.0, 0.96, abs(across));                                 // no hard line on the bank

                float3 col = (AhoySkyReflect(r, 0.15) * day + rest) * fresnel + _AhoySunColor.rgb * glint + float3(0.030, 0.075, 0.060) * light * tint * 4.0;
                float alpha = saturate(fresnel + tint);
                col = lerp(col, float3(0.72, 0.78, 0.76) * light, white);
                alpha = lerp(alpha, 0.85, white);
                float3 dirSea = AhoyToSea(-v);
                col = AhoyHaze(col, dirSea, dist) * step(0.0, alpha);
                return half4(col * soft, alpha * soft);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
