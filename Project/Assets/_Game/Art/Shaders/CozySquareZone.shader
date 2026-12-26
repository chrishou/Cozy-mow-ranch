Shader "CozyMow/URP/SquareZone"
{
    Properties
    {
        _BaseColor("Border Color", Color) = (1.0, 1.0, 1.0, 0.92)
        _FillTint("Inner Fill Color", Color) = (1.0, 1.0, 1.0, 0.08)
        _OutlineColor("Outer Rim Color", Color) = (0.29, 0.19, 0.11, 0.45)
        _CornerRadius("Corner Radius", Range(0.02, 0.25)) = 0.11
        _BorderWidth("Border Width", Range(0.02, 0.12)) = 0.056
        _Progress("Progress (0-1)", Range(0.0, 1.0)) = 0.0
        _ShowProgress("Show Progress", Float) = 0.0
        _ProgressColor("Progress Fill Color", Color) = (0.18, 0.90, 0.34, 1.0)
        _Alpha("Overall Alpha", Range(0.0, 1.0)) = 0.5
        _Aspect("Rect Aspect (Width / Depth)", Float) = 1.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+8" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "SquareZone"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _FillTint)
                UNITY_DEFINE_INSTANCED_PROP(half4, _OutlineColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _CornerRadius)
                UNITY_DEFINE_INSTANCED_PROP(float, _BorderWidth)
                UNITY_DEFINE_INSTANCED_PROP(float, _Progress)
                UNITY_DEFINE_INSTANCED_PROP(float, _ShowProgress)
                UNITY_DEFINE_INSTANCED_PROP(half4, _ProgressColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _Alpha)
                UNITY_DEFINE_INSTANCED_PROP(float, _Aspect)
            UNITY_INSTANCING_BUFFER_END(Props)

            float sdRoundBox(float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 baseCol = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                half4 fillTint = UNITY_ACCESS_INSTANCED_PROP(Props, _FillTint);
                half4 outCol = UNITY_ACCESS_INSTANCED_PROP(Props, _OutlineColor);
                float r = UNITY_ACCESS_INSTANCED_PROP(Props, _CornerRadius);
                float bw = UNITY_ACCESS_INSTANCED_PROP(Props, _BorderWidth);
                float prog = saturate(UNITY_ACCESS_INSTANCED_PROP(Props, _Progress));
                float showProg = UNITY_ACCESS_INSTANCED_PROP(Props, _ShowProgress);
                half4 progCol = UNITY_ACCESS_INSTANCED_PROP(Props, _ProgressColor);
                float alphaMul = UNITY_ACCESS_INSTANCED_PROP(Props, _Alpha);
                float aspect = max(UNITY_ACCESS_INSTANCED_PROP(Props, _Aspect), 0.1);

                // Aspect-corrected SDF coordinates so stretched rectangles keep uniform border width & round corners!
                float2 p = IN.uv - 0.5;
                float2 scaleAxis = (aspect >= 1.0) ? float2(aspect, 1.0) : float2(1.0, 1.0 / aspect);
                float2 pCorr = p * scaleAxis;
                float2 bCorr = float2(0.465, 0.465) * scaleAxis;
                float maxR = min(bCorr.x, bCorr.y) * 0.48;
                float rCorr = min(r, maxR);
                float d = sdRoundBox(pCorr, bCorr, rCorr);
                float aa = max(fwidth(d), 0.004);

                float outerEdge = 1.0 - smoothstep(-aa, aa, d);
                float innerEdge = 1.0 - smoothstep(-bw - aa, -bw + aa, d);
                float borderMask = saturate(outerEdge - innerEdge);
                float rimMask = saturate((1.0 - smoothstep(0.016 - aa, 0.016 + aa, d)) - outerEdge);

                // 360-degree clockwise perimeter fill around the rounded-square border (matches circular InteractRing!)
                float ang = atan2(p.x, p.y);
                float normAngle = frac(ang / 6.2831853);
                float progMask = (showProg > 0.5) ? step(normAngle, prog) : 0.0;

                half3 activeBorderRgb = lerp(baseCol.rgb, progCol.rgb, progMask);
                float activeBorderA = lerp(baseCol.a, progCol.a, progMask);

                half4 col = half4(fillTint.rgb, fillTint.a * innerEdge);
                col.rgb = lerp(col.rgb, activeBorderRgb, borderMask);
                col.a = max(col.a, borderMask * activeBorderA);
                col.rgb = lerp(col.rgb, outCol.rgb, rimMask);
                col.a = max(col.a, rimMask * outCol.a);

                col.a *= alphaMul;
                clip(col.a - 0.01);
                return col;
            }
            ENDHLSL
        }
    }
}
