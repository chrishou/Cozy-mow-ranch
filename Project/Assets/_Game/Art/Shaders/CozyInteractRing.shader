Shader "CozyMow/URP/InteractRing"
{
    Properties
    {
        _BaseColor("Progress Fill Color (Green)", Color) = (0.20, 0.80, 0.36, 0.98)
        _BgColor("Hollow Ring Color", Color) = (1.0, 0.98, 0.88, 0.92)
        _OutlineColor("Crisp Rim Outline Color", Color) = (0.29, 0.19, 0.11, 0.72)
        _FillAmount("Fill Amount (0-1)", Range(0.0, 1.0)) = 0.0
        _InnerRadius("Inner Radius", Range(0.20, 0.45)) = 0.355
        _OuterRadius("Outer Radius", Range(0.30, 0.49)) = 0.455
        _PulseSpeed("Idle Pulse Speed", Float) = 2.4
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "InteractRing"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _BgColor;
                half4 _OutlineColor;
                float _FillAmount;
                float _InnerRadius;
                float _OuterRadius;
                float _PulseSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv - float2(0.5, 0.5);
                float r = length(p);
                float aa = max(fwidth(r), 0.004);

                // 100% hollow center: strictly zero alpha inside (_InnerRadius - 0.02)
                float rimW = 0.018;
                float bandOuter = 1.0 - smoothstep(_OuterRadius - aa, _OuterRadius + aa, r);
                float bandInner = smoothstep(_InnerRadius - aa, _InnerRadius + aa, r);
                float coreRing = bandOuter * bandInner;

                float strokeOuter = (1.0 - smoothstep(_OuterRadius + rimW - aa, _OuterRadius + rimW + aa, r))
                                  * smoothstep(_InnerRadius - rimW - aa, _InnerRadius - rimW + aa, r);
                float outlineOnly = saturate(strokeOuter - coreRing);

                // 360-degree clockwise radial fill from top (+V)
                float angle = atan2(p.x, p.y);
                float normAngle = frac(angle / 6.2831853);
                float fillMask = step(normAngle, saturate(_FillAmount));

                float pulse = 0.88 + 0.12 * sin(_Time.y * _PulseSpeed);
                half4 trackCol = _BgColor;
                trackCol.a *= pulse;

                half4 ringCol = lerp(trackCol, _BaseColor, fillMask);
                half3 finalRGB = lerp(_OutlineColor.rgb, ringCol.rgb, coreRing / max(coreRing + outlineOnly, 0.0001));
                float finalAlpha = max(coreRing * ringCol.a, outlineOnly * _OutlineColor.a);

                clip(finalAlpha - 0.005);
                return half4(finalRGB, finalAlpha);
            }
            ENDHLSL
        }
    }
}
