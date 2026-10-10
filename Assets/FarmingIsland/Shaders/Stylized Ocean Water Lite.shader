Shader "CryingSnow/Farming Island/Stylized Ocean Water Lite"
{
    Properties
    {
        [NoScaleOffset] _NoiseMap ("Highlight noise", 2D) = "gray" {}
        [NoScaleOffset] _FoamMap ("Foam pattern", 2D) = "black" {}
        [MainColor][HDR] _BaseColor ("Deep water color", Color) = (0, 0.571508, 0.70566, 1)
        [HDR] _ShallowColor ("Shallow water color", Color) = (0, 0.628659, 0.776226, 1)
        _DepthDistance ("Shallow color depth (world units)", Float) = 10
        _Opacity ("Opacity", Range(0, 1)) = 1

        _NoiseSize ("Highlight layer sizes (world units)", Vector) = (16.1, 11.27, 0, 0)
        _NoiseScrollA ("Highlight A: scroll XY, offset ZW", Vector) = (0.016, 0.01, 0, 0)
        _NoiseScrollB ("Highlight B: scroll XY, offset ZW", Vector) = (-0.011, 0.018, 0.37, 0.61)
        _NormalStrength ("Highlight ripple strength", Range(0, 2)) = 1.71
        [HDR] _SpecularColor ("Highlight color and strength (alpha)", Color) = (1, 1, 1, 0.317647)
        _SpecularPower ("Highlight sharpness", Range(8, 128)) = 64
        [HDR] _FresnelColor ("Grazing tint", Color) = (2.670157, 2.670157, 2.670157, 1)
        _FresnelStrength ("Grazing tint strength", Range(0, 0.2)) = 0.025

        _FoamSize ("Foam layer sizes (world units)", Vector) = (18.8679, 23.5849, 0, 0)
        _FoamScrollA ("Foam A: scroll XY, offset ZW", Vector) = (0.006, 0.003, 1, 1)
        _FoamScrollB ("Foam B: scroll XY, offset ZW", Vector) = (-0.003, 0.005, 0.28, 0.43)
        _FoamDistortion ("Foam shape distortion (tiles)", Range(0, 0.3)) = 0
        [HDR] _FoamColor ("Foam A color", Color) = (1.712931, 1.712931, 1.712931, 1)
        [HDR] _SecondaryFoamColor ("Foam B color", Color) = (0, 0.002903, 0.192453, 1)
        _FoamStrength ("Foam A strength", Range(0, 1)) = 0.33
        _SecondaryFoamStrength ("Foam B strength", Range(0, 1)) = 0.08
        [HDR] _ShoreColor ("Shore foam color", Color) = (1.148698, 1.148698, 1.148698, 1)
        _ShoreWidth ("Shore foam width (world units)", Float) = 0.8
        _ShoreStrength ("Shore foam strength", Range(0, 1)) = 0.7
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

            TEXTURE2D(_NoiseMap);
            SAMPLER(sampler_NoiseMap);
            TEXTURE2D(_FoamMap);
            SAMPLER(sampler_FoamMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShallowColor;
                half4 _SpecularColor;
                half4 _FresnelColor;
                half4 _FoamColor;
                half4 _SecondaryFoamColor;
                half4 _ShoreColor;
                float4 _NoiseSize;
                float4 _NoiseScrollA;
                float4 _NoiseScrollB;
                float4 _FoamSize;
                float4 _FoamScrollA;
                float4 _FoamScrollB;
                float _DepthDistance;
                float _ShoreWidth;
                half _Opacity;
                half _NormalStrength;
                half _SpecularPower;
                half _FresnelStrength;
                half _FoamStrength;
                half _SecondaryFoamStrength;
                half _ShoreStrength;
                half _FoamDistortion;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 noiseUV : TEXCOORD0;
                float4 foamUV : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float eyeDepth : TEXCOORD3;
                half fogFactor : TEXCOORD4;
            };

            float2 ScrollUV(float2 positionXZ, float size, float4 scroll)
            {
                // All animation happens in UVs; the mesh remains completely flat.
                return -positionXZ / max(0.01, size)
                    + frac(_Time.y * scroll.xy + scroll.zw);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.noiseUV.xy = ScrollUV(output.positionWS.xz, _NoiseSize.x, _NoiseScrollA);
                output.noiseUV.zw = ScrollUV(output.positionWS.xz, _NoiseSize.y, _NoiseScrollB);
                output.foamUV.xy = ScrollUV(output.positionWS.xz, _FoamSize.x, _FoamScrollA);
                output.foamUV.zw = ScrollUV(output.positionWS.xz, _FoamSize.y, _FoamScrollB);
                output.eyeDepth = -TransformWorldToView(output.positionWS).z;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half noiseA = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, input.noiseUV.xy).r;
                half noiseB = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, input.noiseUV.zw).r;
                // Reuse the moving highlight noise to stretch/compress the foam locally.
                // Opposite offsets keep the two layers from deforming in lockstep.
                float2 distortion = (float2(noiseA, noiseB) - 0.5) * _FoamDistortion;
                half foamA = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, input.foamUV.xy + distortion).r;
                half foamB = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, input.foamUV.zw - distortion.yx).r;

                // One depth read supplies both the shallow tint and the shore foam.
                float rawDepth = SampleSceneDepth(input.positionCS.xy / _ScaledScreenParams.xy);
                float sceneDepth = unity_OrthoParams.w > 0.5
                    ? LinearDepthToEyeDepth(rawDepth)
                    : LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterDepth = max(0.0, sceneDepth - input.eyeDepth);
                half deepBlend = saturate(waterDepth / max(0.01, _DepthDistance));
                half3 color = lerp(_ShallowColor.rgb, _BaseColor.rgb, deepBlend);

                // Two scalar noise layers approximate surface normals without moving vertices.
                half3 normalWS = normalize(half3((noiseA - 0.5h) * _NormalStrength,
                    1.0h, (noiseB - 0.5h) * _NormalStrength));
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                half3 halfway = SafeNormalize(sun.direction + viewWS);
                half highlight = pow(saturate(dot(normalWS, halfway)), _SpecularPower);
                color += sun.color * _SpecularColor.rgb * (highlight * _SpecularColor.a);

                half grazing = 1.0h - saturate(abs(viewWS.y));
                color += _FresnelColor.rgb * (grazing * grazing * _FresnelStrength);
                color = lerp(color, _SecondaryFoamColor.rgb, foamB * _SecondaryFoamStrength);
                color = lerp(color, _FoamColor.rgb, foamA * _FoamStrength);

                half shore = 1.0h - saturate(waterDepth / max(0.01, _ShoreWidth));
                shore = smoothstep(0.1h, 0.85h, shore + (noiseA - 0.5h) * 0.3h);
                color = lerp(color, _ShoreColor.rgb, shore * _ShoreStrength);
                return half4(MixFog(color, input.fogFactor), _Opacity);
            }
            ENDHLSL
        }
    }
}
