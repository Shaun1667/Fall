// Carrot Drop 바람 · 폭포 효과 (URP, 빛 없음, 반투명). LevelArtRuntime이 영역 상자 크기의 판에 입힌다.
// 줄무늬 텍스처(R)를 _Dir 쪽으로 두 겹 흘린다. uv2 = 판 크기(m), uv3 = 판 안 위치(m) — 가장자리를 _EdgeFade(m)만큼 흐린다.
// 색 · 방향 · 빠르기 · 채움은 MaterialPropertyBlock (영역마다 다름).
Shader "CarrotDrop/FlowFx"
{
    Properties
    {
        _MainTex ("Streaks (R)", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 0.5)
        _Dir ("Flow Direction (xy)", Vector) = (0, 1, 0, 0)
        _Speed ("Flow Speed (m/s)", Float) = 5
        _Tile ("Streak Tile (m)", Float) = 8
        _Fill ("Fill (base alpha)", Range(0, 1)) = 0.15
        _Streak ("Streak Amount", Range(0, 2)) = 1
        _EdgeFade ("Edge Fade (m)", Float) = 0.8
        _Sway ("Sway (m, 0 = straight)", Float) = 0
        _SwayFreq ("Sway Frequency (1/m)", Float) = 0.4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Flow"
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
                float4 _Dir;
                float _Speed;
                float _Tile;
                half _Fill;
                half _Streak;
                float _EdgeFade;
                float _Sway;
                float _SwayFreq;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 size : TEXCOORD0; float2 pos : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.size = v.uv1;
                o.pos = v.uv2;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 d = normalize(_Dir.xy + float2(1e-5, 0));
                float2 perp = float2(-d.y, d.x);
                float along = dot(i.pos, d), across = dot(i.pos, perp);
                // 휘어 오르는 바람: 줄기를 옆으로 S자로 흔들고(흐르는 방향 좌표에 따라) 살짝 말아 올린다. 폭포는 _Sway 0이라 곧게
                float sw = _Sway;
                float a0 = along, c0 = across;
                across += sw * (sin(a0 * _SwayFreq + _Time.y * 1.1 + c0 * 0.45) + 0.5 * sin(a0 * _SwayFreq * 2.3 - _Time.y * 0.7 + c0 * 1.3));
                along += sw * 0.6 * cos(c0 * _SwayFreq * 1.7 + a0 * _SwayFreq * 0.6 + _Time.y * 0.8);
                float t = _Time.y * _Speed;
                float tile = max(0.1, _Tile);
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(along - t, across) / tile).r;
                half b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(along - t * 0.6, across + 3.7) / (tile * 1.7)).r;
                half streak = saturate(a + b * 0.6) * _Streak;
                float2 edge = saturate((i.size * 0.5 - abs(i.pos)) / max(0.01, _EdgeFade));
                half alpha = _Color.a * saturate(_Fill + streak) * edge.x * edge.y;
                half3 col = lerp(_Color.rgb, half3(1, 1, 1), saturate(streak) * 0.6);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
