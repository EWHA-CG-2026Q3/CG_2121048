// [기말] ⑤ 조명 2: 달빛 진주 꽃잎 (수업 S20_Rim_Finish를 바탕으로 빛 계산을 바꾸고 더함)
// 수업 셰이더: Lambert + Phong(R·V) + 림 pow(1 - N·V)를 그대로 더함, 주 광원 하나만 계산
// 바꾼 점
//  1) 확산: Half-Lambert 제곱 ((N·L)·0.5 + 0.5)^2 — 그릇 안쪽 그늘도 부드럽게 밝음
//  2) 반사: Blinn-Phong(N·H)에 에너지 보존 계수 (n + 8) / 8π 를 곱해 광택도를 바꿔도 밝기가 유지됨
//  3) Fresnel(Schlick): F = F0 + (1 - F0)(1 - N·V)^5 로 비스듬히 볼수록 Reflection Probe의 반사가 강해짐
//  4) 달 역광 림: 림에 dot(V, -L)을 곱해 달을 등지고 볼 때 꽃잎 테두리가 더 빛남
//  5) 진주빛(무지개) 색: N·V에 따라 cos 위상을 RGB마다 다르게 주어 각도에 따라 색이 바뀜
//  6) 추가 광원(분수 불빛)도 같은 Half-Lambert² + Blinn-Phong으로 계산, 양면 렌더링
Shader "CG/Final_MoonPetalSheen"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Petal Color (가장자리)", Color) = (0.95, 0.86, 0.92, 1)
        _InnerColor ("Inner Color (안쪽)", Color) = (0.32, 0.36, 0.62, 1)
        _SpecColor ("Specular Color", Color) = (1, 1, 1, 1)
        _Gloss ("Gloss (Blinn exponent)", Range(4, 512)) = 96
        _F0 ("Fresnel F0", Range(0, 1)) = 0.06
        _ReflectionStrength ("Reflection Strength", Range(0, 2)) = 0.9
        _Smoothness ("Smoothness (반사 흐림)", Range(0, 1)) = 0.82
        [HDR] _RimColor ("Moon Rim Color", Color) = (0.55, 0.75, 1.6, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.5
        _MoonBacklight ("Moon Backlight", Range(0, 1)) = 0.7
        _Iridescence ("Iridescence", Range(0, 1)) = 0.35
        _IridScale ("Iridescence Scale", Range(0.2, 4)) = 1.6
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.4
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor, _InnerColor, _SpecColor, _RimColor, _EmissionColor;
                float _Gloss, _F0, _ReflectionStrength, _Smoothness, _RimPower, _MoonBacklight, _Iridescence, _IridScale, _Ambient;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fog        : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float HalfLambertSq(float3 N, float3 L) { float h = dot(N, L) * 0.5 + 0.5; return h * h; }               // 1)
            float BlinnNormalized(float3 N, float3 L, float3 V)                                                       // 2)
            {
                float3 H = normalize(L + V);
                return (_Gloss + 8.0) / (8.0 * PI) * pow(saturate(dot(N, H)), _Gloss) * saturate(dot(N, L));
            }

            half4 frag(Varyings i, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                if (!isFront) N = -N;
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float NdotV = saturate(dot(N, V));

                float3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(i.uv, _BaseMap)).rgb;
                float3 albedo = lerp(_InnerColor.rgb, _BaseColor.rgb, smoothstep(0.15, 0.85, i.uv.y)) * tex;   // 안쪽→가장자리

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 L = mainLight.direction;
                float3 lightCol = mainLight.color * mainLight.shadowAttenuation;

                float3 irid = 0.5 + 0.5 * cos(6.2831853 * (NdotV * _IridScale + float3(0.0, 0.33, 0.67)));     // 5)
                float3 specTint = lerp(_SpecColor.rgb, irid, _Iridescence);

                float3 color = albedo * (HalfLambertSq(N, L) * lightCol + SampleSH(N) * _Ambient)
                             + specTint * BlinnNormalized(N, L, V) * lightCol;

                // 3) Fresnel + Reflection Probe
                float F = _F0 + (1.0 - _F0) * pow(1.0 - NdotV, 5.0);
                float2 screenUV = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 env = GlossyEnvironmentReflection(reflect(-V, N), i.positionWS, 1.0 - _Smoothness, 1.0, screenUV);
                color += env * F * _ReflectionStrength * lerp(float3(1, 1, 1), irid, _Iridescence * 0.5);

                // 4) 달 역광 림
                float rim = pow(1.0 - NdotV, _RimPower) * lerp(1.0, saturate(dot(V, -L)) * 1.6, _MoonBacklight);
                color += _RimColor.rgb * rim;

                // 6) 추가 광원
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = screenUV;
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light add = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    float3 c = add.color * add.distanceAttenuation * add.shadowAttenuation;
                    color += albedo * HalfLambertSq(N, add.direction) * c + specTint * BlinnNormalized(N, add.direction, V) * c;
                LIGHT_LOOP_END
                #endif

                color += _EmissionColor.rgb;
                color = MixFog(color, i.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
    FallBack "Universal Render Pipeline/Lit"
}
