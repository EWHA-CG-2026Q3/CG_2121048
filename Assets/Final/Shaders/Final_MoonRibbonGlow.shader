// 달빛 리본 산책로용 빛나는 띠 (조명 계산 없음, 채점 항목 아님)
// 가장자리로 갈수록 투명, 길 방향(uv.y = 거리 m)으로 빛 알갱이가 흘러감
Shader "CG/Final_MoonRibbonGlow"
{
    Properties
    {
        [HDR] _Color ("Glow Color", Color) = (0.55, 0.7, 1.8, 1)
        [HDR] _PulseColor ("Pulse Color", Color) = (1.6, 1.3, 0.7, 1)
        _EdgeSoftness ("Edge Softness", Range(0.05, 0.5)) = 0.35
        _PulseDensity ("Pulses per meter", Range(0.1, 4)) = 0.8
        _PulseSpeed ("Pulse Speed", Range(0, 4)) = 0.6
        _Opacity ("Opacity", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _PulseColor;
                float _EdgeSoftness, _PulseDensity, _PulseSpeed, _Opacity;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float edge = smoothstep(0.0, _EdgeSoftness, i.uv.x) * smoothstep(0.0, _EdgeSoftness, 1.0 - i.uv.x);
                float pulse = pow(frac(i.uv.y * _PulseDensity - _Time.y * _PulseSpeed), 10.0);
                float center = 1.0 - abs(i.uv.x - 0.5) * 2.0;
                float3 c = (_Color.rgb * edge + _PulseColor.rgb * pulse * center * edge) * _Opacity;
                c = MixFogColor(c, float3(0, 0, 0), i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
