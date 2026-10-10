Shader "CryingSnow/Farming Island/Simple Textured Water"
{
    Properties
    {
        [MainTexture][NoScaleOffset] _WaveMap ("Wave pattern", 2D) = "black" {}
        [MainColor] _BaseColor ("Water color", Color) = (0, 0.65, 0.9, 1)
        _WaveColor ("Wave color", Color) = (0, 0.8, 0.97, 1)
        _TileSize ("Pattern size (world units)", Float) = 10
        _ScrollSpeed ("Pattern scroll (tiles per second)", Vector) = (0.013, 0.008, 0, 0)
        _Opacity ("Opacity", Range(0, 1)) = 0.92
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_WaveMap);
            SAMPLER(sampler_WaveMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _WaveColor;
                float4 _ScrollSpeed;
                float _TileSize;
                half _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = positionWS.xz / max(0.01, _TileSize)
                    + frac(_Time.y * _ScrollSpeed.xy);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half waves = SAMPLE_TEXTURE2D(_WaveMap, sampler_WaveMap, input.uv).r;
                half3 color = lerp(_BaseColor.rgb, _WaveColor.rgb, waves);
                return half4(MixFog(color, input.fogFactor), _Opacity);
            }
            ENDHLSL
        }
    }
}
