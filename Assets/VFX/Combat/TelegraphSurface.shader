Shader "AshenTrial/TelegraphSurface"
{
    Properties
    {
        _BaseColor ("Warning Color", Color) = (1, 0.25, 0.04, 1)
        _Shape ("Circle (1) or Rectangle (0)", Range(0, 1)) = 0
        _BorderWidth ("Border Width", Range(0.005, 0.2)) = 0.055
        _FillAlpha ("Fill Opacity", Range(0, 1)) = 0.18
        _BorderAlpha ("Border Opacity", Range(0, 1)) = 0.9
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Telegraph"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Shape;
                half _BorderWidth;
                half _FillAlpha;
                half _BorderAlpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 localXZ : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.localXZ = input.positionOS.xz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = abs(input.localXZ);
                float rectangleDistance = 0.5 - max(p.x, p.y);
                float circleDistance = 0.5 - length(p);
                float edgeDistance = lerp(rectangleDistance, circleDistance, _Shape);
                float edge = 1.0 - smoothstep(0.0, max(0.001, _BorderWidth), edgeDistance);
                float feather = smoothstep(-fwidth(edgeDistance), fwidth(edgeDistance), edgeDistance);
                half3 color = lerp(_BaseColor.rgb, saturate(_BaseColor.rgb + 0.28), edge);
                half alpha = lerp(_FillAlpha, _BorderAlpha, edge) * _BaseColor.a * feather;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
