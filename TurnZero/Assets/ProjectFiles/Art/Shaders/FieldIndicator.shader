Shader "TurnZero/Field Indicator"
{
    Properties
    {
        _BaseColor("Semantic colour", Color) = (0.4, 0.88, 0.91, 1)
        _ReservedColor("Reserved diamond colour", Color) = (0.91, 0.72, 0.39, 1)
        _FocusColor("Focus accent", Color) = (0.88, 1, 0.97, 1)
        [Enum(TurnZero.FieldIndicatorKind)] _Pattern("Pattern", Float) = 0
        _Selected("Selected corners", Float) = 0
        _Reserved("Reserved diamond", Float) = 0
        _Targeted("Target reticle", Float) = 0
        [HideInInspector] _CentreFromMesh("Use per-cell centre flag", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth test", Float) = 4
        [HideInInspector] _VisibilityMask("Visible cells", 2D) = "white" {}
        [HideInInspector] _MaskEnabled("Use cell mask", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_VisibilityMask);
            SAMPLER(sampler_VisibilityMask);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ReservedColor;
                half4 _FocusColor;
                float _Pattern;
                float _Selected;
                float _Reserved;
                float _Targeted;
                float _CentreFromMesh;
                float _MaskEnabled;
                float4 _MaskOriginSize;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 centre : TEXCOORD1;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float centre : TEXCOORD2;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.centre = input.centre.x;
                return output;
            }
            float Band(float distance, float width, float aa)
            {
                return 1 - smoothstep(width, width + aa, abs(distance));
            }
            half4 Frag(Varyings input) : SV_Target
            {
                if (_MaskEnabled > 0.5)
                {
                    float2 maskUV = (input.positionWS.xz - _MaskOriginSize.xy) / _MaskOriginSize.zw;
                    clip(min(min(maskUV.x, maskUV.y), min(1 - maskUV.x, 1 - maskUV.y)));
                    clip(SAMPLE_TEXTURE2D(_VisibilityMask, sampler_VisibilityMask, maskUV).r - 0.5);
                }

                float2 p = input.uv - 0.5;
                float2 a = abs(p);
                float aa = max(0.002, max(fwidth(input.uv.x), fwidth(input.uv.y)));
                float edge = max(a.x, a.y);
                float frame = Band(edge - 0.465, 0.012, aa);
                float corners = frame * step(0.30, min(a.x, a.y));
                float diamond = Band(a.x + a.y - 0.18, 0.012, aa);
                float cross = max(Band(p.x, 0.013, aa) * step(a.y, 0.14),
                    Band(p.y, 0.013, aa) * step(a.x, 0.14));
                float reticle = max(Band(length(p) - 0.23, 0.012, aa), cross);
                float ink = 0;
                float fill = 0;

                if (_Pattern < 0.5)
                {
                    float dots = step(0.56, frac((input.uv.x + input.uv.y) * 16));
                    ink = max(frame * dots * 0.65, corners);
                    ink = max(ink, 1 - smoothstep(0.018, 0.018 + aa, length(p)));
                    fill = 0.035;
                }
                else if (_Pattern < 1.5)
                {
                    float stripe = Band(frac((input.uv.x + input.uv.y) * 6) - 0.5, 0.065, aa * 6);
                    ink = max(frame, stripe * 0.48 * step(edge, 0.44));
                    fill = 0.11;
                }
                else if (_Pattern < 2.5)
                {
                    ink = max(corners, cross);
                    fill = 0.035;
                }
                else if (_Pattern < 3.5)
                {
                    ink = max(corners, diamond);
                }
                else if (_Pattern < 4.5)
                {
                    ink = max(corners, Band(edge - 0.42, 0.008, aa) * step(0.34, min(a.x, a.y)));
                }
                else if (_Pattern < 5.5)
                {
                    ink = max(corners, reticle);
                    fill = 0.06;
                }
                else if (_Pattern < 6.5)
                {
                    float v = abs(input.uv.y - 0.5);
                    float rail = Band(v - 0.40, 0.04, aa);
                    float arrow = Band(frac(input.uv.x) - (0.68 - v * 0.7), 0.04, aa);
                    ink = max(rail, arrow * step(v, 0.27));
                    fill = 0.2 * step(v, 0.44);
                }
                else
                {
                    ink = step(abs(input.uv.y - 0.5), 0.32);
                }

                float selected = corners * _Selected;
                float reserved = diamond * _Reserved;
                float target = reticle * max(_Targeted, input.centre * _CentreFromMesh);
                half3 colour = _BaseColor.rgb;
                colour = lerp(colour, _ReservedColor.rgb, reserved);
                colour = lerp(colour, _FocusColor.rgb, max(selected, target));
                ink = max(ink, max(max(selected, reserved), target));
                float alpha = saturate(ink * 0.95 + fill) * _BaseColor.a;
                clip(alpha - 0.005);
                return half4(lerp(colour * 0.28, colour, saturate(ink * 1.5)), alpha);
            }
            ENDHLSL
        }
    }
}
