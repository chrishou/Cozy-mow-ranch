Shader "CozyMow/CozyOutline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.290, 0.188, 0.114, 1.0)
        _OutlineWidth ("Outline Width", Range(0, 0.08)) = 0.012
        _OutlineZBias ("Outline Depth Z-Bias", Range(0, 0.30)) = 0.09
        [Toggle] _UseSmoothNormalUV3 ("Use Smooth Normal UV3", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry+1"
        }

        Pass
        {
            Name "CozyOutline"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _OutlineZBias;
                half _UseSmoothNormalUV3;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float3 uv3        : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vertOutline(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 extrudeNormalOS = (_UseSmoothNormalUV3 > 0.5h && dot(input.uv3, input.uv3) > 0.01)
                    ? normalize(input.uv3)
                    : normalize(input.normalOS);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(extrudeNormalOS));

                float camDist = distance(_WorldSpaceCameraPos, posWS);
                float distFactor = clamp(camDist / 24.0, 0.72, 1.45);
                posWS += normalWS * (_OutlineWidth * distFactor);

                // View-space Z-Bias pushes backfaces slightly away from camera so interior creases never poke through
                float3 viewDirWS = normalize(_WorldSpaceCameraPos - posWS);
                posWS -= viewDirWS * (_OutlineZBias * distFactor);

                output.positionHCS = TransformWorldToHClip(posWS);
                return output;
            }

            half4 fragOutline(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return half4(_OutlineColor.rgb, 1.0h);
            }
            ENDHLSL
        }
    }
}
