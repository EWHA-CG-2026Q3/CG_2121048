// [기말] ⑤ 조명 1: 초롱 툰 셰이딩 (수업 S20_Toon_Finish를 바탕으로 빛 계산을 바꾸고 더함)
// 수업 셰이더: Lambert max(0, N·L)을 floor로 끊고, Phong(R·V) 반사, 주 광원 하나만 계산
// 바꾼 점
//  1) Wrap(Half) Lambert: (N·L + w) / (1 + w) 로 어두운 면에도 빛이 감싸 들어오게 함
//  2) 단계 수 _Bands로 끊되, 경계를 fwidth로 부드럽게 (계단 테두리의 깨짐 방지)
//  3) 단계 값을 _ShadowColor(차가운 남보라) ↔ _LitColor(따뜻한 빛) 사이 색으로 바꿈: 밝은 면/어두운 면에 다른 색
//  4) 그림자(shadowAttenuation)와 추가 광원(초롱 안 Point Light)을 같은 툰 단계로 계산
//  5) 투과광: 초롱 안의 빛이 한지를 뚫고 나오는 느낌 — dot(V, -(L + N·distortion))^power
//  6) Blinn-Phong(N·H) 반사를 smoothstep으로 끊은 툰 하이라이트 + 어두운 면에서 강해지는 림
Shader "CG/Final_LanternToonGlow"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _LitColor ("Lit Color (밝은 면)", Color) = (1, 0.92, 0.78, 1)
        _ShadowColor ("Shadow Color (어두운 면)", Color) = (0.22, 0.2, 0.42, 1)
        _Wrap ("Wrap (0=Lambert, 1=Half Lambert)", Range(0, 1)) = 0.5
        _Bands ("Toon Bands", Range(2, 6)) = 3
        _BandSoftness ("Band Softness", Range(0.001, 0.2)) = 0.04
        _SpecColor ("Specular Color", Color) = (1, 0.95, 0.85, 1)
        _Shininess ("Shininess", Range(4, 256)) = 48
        [HDR] _RimColor ("Rim Color", Color) = (0.45, 0.55, 1.2, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        [HDR] _TransColor ("Translucency Color", Color) = (2.2, 1.2, 0.45, 1)
        _TransDistortion ("Translucency Distortion", Range(0, 1)) = 0.35
        _TransPower ("Translucency Power", Range(1, 16)) = 3
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.35
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor, _LitColor, _ShadowColor, _SpecColor, _RimColor, _TransColor, _EmissionColor;
                float _Wrap, _Bands, _BandSoftness, _Shininess, _RimPower, _TransDistortion, _TransPower, _Ambient, _Cull;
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
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // 1) Wrap Lambert  2) 부드러운 경계로 단계 끊기
            float ToonBand(float NdotL, float atten)
            {
                float d = saturate((NdotL + _Wrap) / (1.0 + _Wrap)) * atten;
                float f = d * _Bands;
                float aa = max(fwidth(f), _BandSoftness * _Bands);
                float stepped = floor(f) + smoothstep(1.0 - aa, 1.0, frac(f));
                return saturate(stepped / max(_Bands - 1.0, 1.0));
            }

            half4 frag(Varyings i, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                if (!isFront) N = -N;                                 // 양면일 때 뒷면은 법선을 뒤집음
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;

                // 주 광원 (달빛)
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 L = mainLight.direction;
                float band = ToonBand(dot(N, L), mainLight.shadowAttenuation);
                float3 tone = lerp(_ShadowColor.rgb, _LitColor.rgb * mainLight.color, band);     // 3) 두 색 사이
                float3 H = normalize(L + V);
                float spec = smoothstep(0.45, 0.55, pow(saturate(dot(N, H)), _Shininess)) * band; // 6) 툰 Blinn-Phong
                float rim = pow(saturate(1.0 - dot(N, V)), _RimPower) * (1.0 - 0.6 * band);       // 6) 어두운 쪽 림
                float3 color = albedo * (tone + SampleSH(N) * _Ambient)
                             + _SpecColor.rgb * spec * mainLight.color
                             + _RimColor.rgb * rim;

                // 4) 추가 광원도 같은 툰 단계 + 5) 투과광
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light add = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    float b = ToonBand(dot(N, add.direction), add.shadowAttenuation) * saturate(add.distanceAttenuation * 4.0);
                    color += albedo * add.color * b;
                    float3 tl = add.direction + N * _TransDistortion;
                    float trans = pow(saturate(dot(V, -tl)), _TransPower) * add.distanceAttenuation;
                    color += _TransColor.rgb * add.color * trans;
                LIGHT_LOOP_END
                #endif

                color += _EmissionColor.rgb * albedo;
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
