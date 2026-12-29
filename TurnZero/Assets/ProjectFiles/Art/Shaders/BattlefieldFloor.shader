Shader "TurnZero/Battlefield Floor"
{
    Properties
    {
        _BaseMap("Deck atlas", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _TextureContrast("Pattern contrast", Range(0, 1)) = 0.55
        _Saturation("Pattern saturation", Range(0, 1)) = 0.6
        [HideInInspector] _UseFieldFog("Soft field fog", Float) = 0
        [HideInInspector] _FieldFogMask("Field display mask", 2D) = "white" {}
        [HideInInspector] _FieldFogOriginSize("Field mask bounds", Vector) = (0, 0, 1, 1)
        [HideInInspector] _FieldGrid("Grid origin / spacing / enabled", Vector) = (0, 0, 1, 0)
        [HideInInspector] _Observation("Current / remembered / unknown", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _TextureContrast;
                half _Saturation;
                half _UseFieldFog;
                float4 _FieldFogOriginSize;
                float4 _FieldGrid;
                half _Observation;
            CBUFFER_END
            #include "FieldFog.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 pattern = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half gray = dot(pattern, half3(0.2126, 0.7152, 0.0722));
                pattern = lerp(gray.xxx, pattern, _Saturation);
                pattern = lerp(half3(0.38, 0.38, 0.38), pattern, _TextureContrast);
                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = normalize(input.normalWS);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    lighting.shadowCoord = float4(lighting.normalizedScreenSpaceUV, 0, 1);
                #endif
                lighting.shadowMask = half4(1, 1, 1, 1);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = pattern * _BaseColor.rgb;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.smoothness = 0.18h;
                surface.occlusion = 1;
                half4 color = UniversalFragmentPBR(lighting, surface);
                if (_UseFieldFog > 0.5h)
                {
                    half2 visibility = FieldFogVisibility(input.positionWS, _FieldFogOriginSize);
                    color.rgb = ApplyFieldFog(color.rgb, surface.albedo, lighting.normalWS, visibility);
                    color.rgb = ApplyFieldGrid(color.rgb, lighting.normalWS, input.positionWS, _FieldGrid, visibility);
                }
                return color;
            }
            ENDHLSL
        }
    }
}
