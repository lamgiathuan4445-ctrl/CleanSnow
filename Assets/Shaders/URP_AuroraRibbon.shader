Shader "CleanSnow/URP Aurora Ribbon"
{
    Properties
    {
        _PrimaryColor ("Primary Aurora Color", Color) = (0.22, 0.74, 0.97, 1)
        _SecondaryColor ("Secondary Aurora Color", Color) = (0.20, 0.83, 0.60, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.22
        _ShimmerSpeed ("Shimmer Speed", Range(0, 3)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "AuroraForward"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _PrimaryColor;
                half4 _SecondaryColor;
                half _Opacity;
                half _ShimmerSpeed;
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

                float u = input.uv.x;
                float v = input.uv.y;

                // Soft vertical fade at bottom & top and gentle horizontal fade at ribbon ends
                float verticalFade = smoothstep(0.0, 0.32, v) * (1.0 - smoothstep(0.45, 1.0, v));
                float horizontalFade = smoothstep(0.0, 0.14, u) * smoothstep(1.0, 0.86, u);

                float waveA = 0.5 + 0.5 * sin(u * 16.0 + _Time.y * _ShimmerSpeed);
                float waveB = 0.5 + 0.5 * cos(u * 9.0 - _Time.y * (_ShimmerSpeed * 0.7) + v * 2.5);
                float shimmer = 0.55 + 0.45 * (waveA * 0.6 + waveB * 0.4);

                half3 col = lerp(_PrimaryColor.rgb, _SecondaryColor.rgb, saturate(v * 1.15 + waveB * 0.25));
                half alpha = saturate(verticalFade * horizontalFade * shimmer * _Opacity);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
