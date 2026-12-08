// Carrot Drop 구간 배경 (URP, 빛 없음). 하늘 판 · 배경 그림 · 배경 소품이 같이 쓴다 — 값은 MaterialPropertyBlock.
// 그림 × _Color × 정점 색, 채도 낮추기, 하늘색으로 물들이기(안개), 위아래 가장자리 흐리기(_FadeY, 구간 경계에서 겹쳐 섞임).
// 깊이는 쓰지 않고 발판보다 먼저(불투명 다음, 다른 반투명보다 앞서) 그린다.
Shader "CarrotDrop/Backdrop"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Desaturate ("Desaturate", Range(0, 1)) = 0
        _HazeColor ("Haze Color", Color) = (0.6, 0.7, 0.8, 1)
        _Haze ("Haze", Range(0, 1)) = 0
        _FadeY ("Top/Bottom Fade (0-0.5 of height)", Range(0, 0.5)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Backdrop"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Desaturate;
                half4 _HazeColor;
                half _Haze;
                half _FadeY;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half3 rgb = c.rgb;
                half g = dot(rgb, half3(0.299, 0.587, 0.114));
                rgb = lerp(rgb, g.xxx, _Desaturate);
                rgb *= _Color.rgb * i.color.rgb;
                rgb = lerp(rgb, _HazeColor.rgb, _Haze);
                half a = c.a * _Color.a * i.color.a;
                if (_FadeY > 0.0001)
                    a *= saturate(min(i.uv.y, 1.0 - i.uv.y) / _FadeY);
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
}
