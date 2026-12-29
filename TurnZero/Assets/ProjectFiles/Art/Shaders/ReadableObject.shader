Shader "TurnZero/Readable Object"
{
    Properties
    {
        _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal scale", Float) = 1
        _MetallicGlossMap("Metallic / smoothness", 2D) = "white" {}
        _Metallic("Metallic", Range(0, 1)) = 0
        _Smoothness("Smoothness", Range(0, 1)) = 0.35
        _OcclusionMap("Occlusion", 2D) = "white" {}
        _OcclusionStrength("Occlusion strength", Range(0, 1)) = 1
        _ArmMap("Occlusion / roughness / metallic", 2D) = "white" {}
        _Roughness("Roughness scale", Range(0, 2)) = 1
        _EmissionMap("Emission", 2D) = "black" {}
        [HDR] _EmissionColor("Emission color", Color) = (0, 0, 0, 1)
        _RimColor("Rim color", Color) = (0.55, 0.72, 0.82, 1)
        _RimStrength("Rim strength", Range(0, 1)) = 0.45
        _Readability("Observed effects", Range(0, 1)) = 1
        _Observation("Current / remembered / unknown", Range(0, 1)) = 1
        [HideInInspector] _MemorySilhouette("Remembered unit contrast", Range(0, 1)) = 0
        _SurfaceGain("Surface exposure", Range(0, 4)) = 1
        _UrbanSurface("Industrial ground variation", Range(0, 1)) = 0
        [HideInInspector] _UseFieldFog("Soft field fog", Float) = 0
        [HideInInspector] _FieldFogMask("Field display mask", 2D) = "white" {}
        [HideInInspector] _FieldFogOriginSize("Field mask bounds", Vector) = (0, 0, 1, 1)
        [HideInInspector] _FieldGrid("Grid origin / spacing / enabled", Vector) = (0, 0, 1, 0)
        _Cloak("Optical cloak", Range(0, 1)) = 0
        _HitFlash("Hit flash", Range(0, 1)) = 0
        _Visibility("Visibility transition", Range(0, 1)) = 1
        _Cutoff("Alpha cutoff", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _RimColor;
            half _BumpScale;
            half _Metallic;
            half _Smoothness;
            half _OcclusionStrength;
            half _Roughness;
            half _RimStrength;
            half _Readability;
            half _Observation;
            half _MemorySilhouette;
            half _SurfaceGain;
            half _UrbanSurface;
            half _UseFieldFog;
            float4 _FieldFogOriginSize;
            float4 _FieldGrid;
            half _Cloak;
            half _HitFlash;
            half _Visibility;
            half _Cutoff;
            half _Cull;
        CBUFFER_END
        #include "FieldFog.hlsl"
        void ClipCloak(float2 pixel)
        {
            float noise = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
            clip(_Visibility * (1 - _Cloak * 0.62) - noise - 0.0001);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _METALLICSPECGLOSSMAP
            #pragma shader_feature_local _ARM_MAP
            #pragma shader_feature_local_fragment _EMISSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MetallicGlossMap);
            SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_OcclusionMap);
            SAMPLER(sampler_OcclusionMap);
            TEXTURE2D(_ArmMap);
            SAMPLER(sampler_ArmMap);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half3 vertexLighting : TEXCOORD4;
                half fogFactor : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.tangentWS = half4(normal.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                if (_UrbanSurface > 0.5h)
                {
                    output.uv = position.positionWS.xz / 6;
                }
                output.vertexLighting = VertexLighting(position.positionWS, normal.normalWS);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ClipCloak(input.positionCS.xy);
                if (_UseFieldFog < 0.5h && _Observation < 0.25h)
                {
                    return half4(0.006h, 0.010h, 0.018h, 1);
                }

                half3 normalWS = normalize(input.normalWS);
                #if defined(_NORMALMAP)
                    half3 tangent = normalize(input.tangentWS.xyz);
                    half3 bitangent = input.tangentWS.w * cross(normalWS, tangent);
                    half3 normalTS = SampleNormal(input.uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);
                    normalWS = normalize(TransformTangentToWorld(normalTS, half3x3(tangent, bitangent, normalWS)));
                    if (_UrbanSurface > 0.5h)
                    {
                        normalWS = normalize(half3(normalTS.x, normalTS.z, normalTS.y));
                    }
                #endif

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = normalWS;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.vertexLighting = input.vertexLighting;
                lighting.bakedGI = SampleSH(normalWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    lighting.shadowCoord = float4(lighting.normalizedScreenSpaceUV, 0, 1);
                #endif
                lighting.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = SampleAlbedoAlpha(input.uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).rgb * _BaseColor.rgb;
                surface.albedo *= _SurfaceGain;
                if (_UrbanSurface > 0.5h)
                {
                    half repair = smoothstep(0.30h, 0.75h, FieldFogNoise(input.positionWS.xz * 0.09));
                    half wear = FieldFogNoise(input.positionWS.xz * 0.23 + float2(31, 17));
                    surface.albedo *= lerp(0.80h, 1.20h, repair) * lerp(0.88h, 1.06h, wear);
                }

                if (_UseFieldFog < 0.5h && _Observation < 0.75h)
                {
                    // Memory shading is independent of current lights, shadows and reflections.
                    half detail = saturate(dot(surface.albedo, half3(0.2126h, 0.7152h, 0.0722h)) * 6);
                    half3 memory = half3(0.045h, 0.062h, 0.090h) *
                        (0.75h + 0.25h * saturate(normalWS.y)) * lerp(0.85h, 1.05h, detail);
                    half rim = pow(1 - saturate(abs(dot(normalWS, lighting.viewDirectionWS))), 3);
                    half3 silhouette = half3(0.090h, 0.110h, 0.130h) *
                        (0.75h + 0.25h * saturate(normalWS.y)) + half3(0.180h, 0.210h, 0.240h) * rim;
                    return half4(lerp(memory, silhouette, _MemorySilhouette), 1);
                }
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                #if defined(_METALLICSPECGLOSSMAP)
                    half4 metal = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, input.uv);
                    surface.metallic = metal.r;
                    surface.smoothness *= metal.a;
                #endif
                surface.occlusion = lerp(1, SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, input.uv).g, _OcclusionStrength);
                #if defined(_ARM_MAP)
                    half3 arm = SAMPLE_TEXTURE2D(_ArmMap, sampler_ArmMap, input.uv).rgb;
                    surface.occlusion = lerp(1, arm.r, _OcclusionStrength);
                    surface.smoothness = 1 - clamp(arm.g * _Roughness, 0.12h, 1.0h);
                    surface.metallic = arm.b;
                #endif
                surface.metallic *= _Readability;
                surface.smoothness = lerp(0.05h, surface.smoothness, _Readability);
                half edge = pow(1 - saturate(dot(normalWS, lighting.viewDirectionWS)), 3);
                surface.emission = (SampleEmission(input.uv, _EmissionColor.rgb, TEXTURE2D_ARGS(_EmissionMap, sampler_EmissionMap))
                    + _RimColor.rgb * edge * _RimStrength) * _Readability;
                half4 color = UniversalFragmentPBR(lighting, surface);
                color.rgb = lerp(color.rgb, half3(1.5, 0.8, 0.55), _HitFlash * _Readability);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                if (_UseFieldFog > 0.5h)
                {
                    half2 visibility = FieldFogVisibility(input.positionWS, _FieldFogOriginSize);
                    color.rgb = ApplyFieldFog(color.rgb, surface.albedo, normalWS, visibility);
                    color.rgb = ApplyFieldGrid(color.rgb, normalWS, input.positionWS, _FieldGrid, visibility);
                }
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment CloakedShadow
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            half4 CloakedShadow(Varyings input) : SV_Target
            {
                ClipCloak(input.positionCS.xy);
                return ShadowPassFragment(input);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment CloakedDepth
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            half4 CloakedDepth(Varyings input) : SV_Target
            {
                ClipCloak(input.positionCS.xy);
                return DepthOnlyFragment(input);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment CloakedNormals
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            void CloakedNormals(Varyings input, out half4 normal : SV_Target0)
            {
                ClipCloak(input.positionCS.xy);
                DepthNormalsFragment(input, normal);
            }
            ENDHLSL
        }
    }
}
