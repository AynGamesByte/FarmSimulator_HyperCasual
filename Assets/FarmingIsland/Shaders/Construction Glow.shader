Shader "CryingSnow/Farming Island/Construction Glow"
{
    Properties
    {
        [MainTexture] _BaseMap ("Glow texture", 2D) = "white" {}
        [MainColor][HDR] _BaseColor ("Glow color", Color) = (1, 0.85, 0.2, 1)
        _Intensity ("Intensity", Range(0, 4)) = 1
        _SoftEdge ("Soft ribbon edges", Range(0, 1)) = 0
        _PulseAmplitude ("Pulse amplitude", Range(0, 0.5)) = 0
        _PulsePeriod ("Pulse period (seconds)", Float) = 2.8
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Intensity;
                half _SoftEdge;
                half _PulseAmplitude;
                float _PulsePeriod;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color * _BaseColor;
                float phase = frac((unity_ObjectToWorld._m03 * 0.37 + unity_ObjectToWorld._m23 * 0.19) / 10) * 10;
                half pulse = 1 + sin((_Time.y + phase) * 6.2831853 / max(0.1, _PulsePeriod)) * _PulseAmplitude;
                output.color.rgb *= pulse;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half edge = saturate(1 - abs(input.uv.y * 2 - 1));
                half fade = lerp(1, edge * edge, _SoftEdge);
                return half4(tex.rgb * input.color.rgb * _Intensity, tex.a * input.color.a * fade);
            }
            ENDHLSL
        }
    }
}
