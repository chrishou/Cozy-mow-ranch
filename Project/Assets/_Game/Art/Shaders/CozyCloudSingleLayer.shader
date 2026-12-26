Shader "CozyMow/URP/CloudSingleLayer"
{
    Properties
    {
        _BaseColor("Cloud Color", Color) = (1.0, 0.99, 0.96, 0.56)
        _ShadowColor("Underside Tint", Color) = (0.78, 0.86, 0.96, 1.0)
        _TopTint("Top Sun Tint", Color) = (1.0, 1.0, 0.98, 1.0)
    }

    SubShader
    {
        // Transparent+100 (3100): draws cleanly above ground, zones, and entities as ONE single seamless translucent silhouette.
        Tags { "RenderType"="Transparent" "Queue"="Transparent+100" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        // Pass 1: Depth Prepass on combined single-mesh cloud writes closest outer front surface ONLY.
        Pass
        {
            Name "CloudDepthPrepass"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // Pass 2: Single-layer soft semi-transparent shading ONLY at the closest front depth (zero internal seams or double-blending).
        Pass
        {
            Name "CloudSurface"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _TopTint;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 n = normalize(IN.normalWS);
                Light mainLight = GetMainLight();
                float ndl = saturate(dot(n, mainLight.direction) * 0.5 + 0.5);
                float upMask = saturate(n.y * 0.5 + 0.5);
                float shade = saturate(ndl * 0.45 + upMask * 0.55);

                half3 tint = lerp(_ShadowColor.rgb, _TopTint.rgb, smoothstep(0.18, 0.92, shade));
                half3 rgb = _BaseColor.rgb * tint;
                return half4(rgb, _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
