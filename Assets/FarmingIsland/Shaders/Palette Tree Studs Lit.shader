Shader "CryingSnow/Farming Island/Palette Tree Studs Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette / Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)

        [Normal] _StudNormalMap("Stud Normal Map", 2D) = "bump" {}
        _StudPatternSize("Stud Pattern Size", Float) = 2
        _StudStrength("Stud Strength", Range(0, 2)) = 1

        _Metallic("Metallic", Range(0, 1)) = 0
        _Smoothness("Smoothness", Range(0, 1)) = 0.18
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
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_StudNormalMap);
            SAMPLER(sampler_StudNormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _StudPatternSize;
                half _StudStrength;
                half _Metallic;
                half _Smoothness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half3 normalOS : TEXCOORD3;
                float2 uv : TEXCOORD4;
                half fogFactor : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.positionOS = input.positionOS.xyz;
                output.normalWS = NormalizeNormalPerVertex(normalInputs.normalWS);
                output.normalOS = normalize(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);

                return output;
            }

            // The generated trees consist of axis-aligned blocks. Selecting the
            // dominant face axis gives every surface a stable planar projection,
            // while sampling the normal map exactly once per pixel.
            half3 GetStudNormalWS(
                float3 positionOS,
                half3 geometricNormalOS,
                out half studShade)
            {
                half3 absoluteNormal = abs(geometricNormalOS);
                half3 tangentOS;
                half3 bitangentOS;
                half3 faceNormalOS;

                if (absoluteNormal.y >= absoluteNormal.x && absoluteNormal.y >= absoluteNormal.z)
                {
                    half direction = geometricNormalOS.y >= 0 ? 1 : -1;
                    faceNormalOS = half3(0, direction, 0);
                    tangentOS = half3(1, 0, 0);
                    bitangentOS = half3(0, 0, -direction);
                }
                else if (absoluteNormal.z >= absoluteNormal.x)
                {
                    half direction = geometricNormalOS.z >= 0 ? 1 : -1;
                    faceNormalOS = half3(0, 0, direction);
                    tangentOS = half3(direction, 0, 0);
                    bitangentOS = half3(0, 1, 0);
                }
                else
                {
                    half direction = geometricNormalOS.x >= 0 ? 1 : -1;
                    faceNormalOS = half3(direction, 0, 0);
                    tangentOS = half3(0, 0, -direction);
                    bitangentOS = half3(0, 1, 0);
                }

                float patternSize = max(_StudPatternSize, 0.001);
                float2 studUV = float2(
                    dot(positionOS, tangentOS),
                    dot(positionOS, bitangentOS)
                ) / patternSize;

                half3 studNormalTS = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_StudNormalMap, sampler_StudNormalMap, studUV),
                    _StudStrength
                );
                half2 detailLightDirection = normalize(half2(-0.55, 0.83));
                half directionalLight = dot(studNormalTS.xy, detailLightDirection);
                half bevelDepth = 1 - saturate(studNormalTS.z);
                studShade = clamp(
                    1 + directionalLight * 0.34 - bevelDepth * 0.14,
                    0.68,
                    1.24
                );
                half3 studNormalOS = normalize(
                    tangentOS * studNormalTS.x +
                    bitangentOS * studNormalTS.y +
                    faceNormalOS * studNormalTS.z
                );

                return TransformObjectToWorldNormal(studNormalOS);
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half studShade;
                half3 normalWS = normalize(GetStudNormalWS(
                    input.positionOS,
                    normalize(input.normalOS),
                    studShade
                ));
                baseSample.rgb *= studShade;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = baseSample.rgb;
                surfaceData.alpha = 1;
                surfaceData.metallic = _Metallic;
                surfaceData.smoothness = _Smoothness;
                surfaceData.occlusion = 1;
                surfaceData.emission = half3(0, 0, 0);
                surfaceData.specular = half3(0.2, 0.2, 0.2);
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }

    FallBack "Universal Render Pipeline/Lit"
}
