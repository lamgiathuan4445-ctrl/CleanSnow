Shader "CleanSnow/URP Diegetic Bar"
{
    Properties
    {
        _Segments ("LED Segments", Range(2, 12)) = 6
        [PerRendererData] _FillAmount ("Fill Amount", Range(0.0, 1.0)) = 0.25
        [PerRendererData] [HDR] _FillColor ("Fill Color", Color) = (0.024, 0.714, 0.831, 1.0)
        _EmptyColor ("Empty Color", Color) = (0.059, 0.090, 0.165, 1.0)
        _BorderColor ("Bezel Border Color", Color) = (0.118, 0.161, 0.231, 1.0)
        _GlowStrength ("Glow Strength", Range(0.5, 5.0)) = 2.1
        [PerRendererData] _Pulse ("Pulse Boost", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "DiegeticLED"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Segments;
                float _FillAmount;
                half4 _FillColor;
                half4 _EmptyColor;
                half4 _BorderColor;
                half _GlowStrength;
                half _Pulse;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = saturate(input.uv);
                float edgeMask = step(0.08, uv.x) * step(uv.x, 0.92) * step(0.14, uv.y) * step(uv.y, 0.86);
                if (edgeMask < 0.5)
                    return half4(_BorderColor.rgb, 1.0h);

                float segCount = max(2.0, floor(_Segments + 0.5));
                float normX = (uv.x - 0.08) / 0.84;
                float segCoord = normX * segCount;
                float segIndex = floor(segCoord);
                float segLocal = frac(segCoord);

                if (segLocal < 0.14 || segLocal > 0.86)
                    return half4(_BorderColor.rgb * 0.7h, 1.0h);

                float threshold = (segIndex + 0.5) / segCount;
                bool lit = (_FillAmount >= threshold) || (_FillAmount > 0.01 && segIndex == 0.0);
                half3 activeGlow = _FillColor.rgb * (_GlowStrength + _Pulse * 0.75h);
                half3 col = lit ? activeGlow : _EmptyColor.rgb;
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
