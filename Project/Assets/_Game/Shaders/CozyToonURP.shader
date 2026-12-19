Shader "CozyMow/CozyToonURP"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (0.48, 0.78, 0.34, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.62, 0.56, 0.54, 1)
        _RampThreshold ("Toon Threshold", Range(-1, 1)) = 0.10
        _RampSmooth ("Toon Smoothness", Range(0.001, 0.5)) = 0.18
        _RimColor ("Warm Rim Color", Color) = (1.0, 0.96, 0.82, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.08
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowTint;
                half _RampThreshold;
                half _RampSmooth;
                half4 _RimColor;
                half _RimStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3 normalWS     : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = half3(normInputs.normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half3 normalWS = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half rawNdotL = dot(normalWS, mainLight.direction);
                half directLit = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, rawNdotL);
                half topFacet = lerp(0.82h, 1.04h, saturate(rawNdotL));
                half shadowAtten = lerp(0.45h, 1.0h, mainLight.shadowAttenuation);
                half totalLit = directLit * shadowAtten;

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;
                half3 ambient = SampleSH(normalWS);

                half3 shadowColor = albedo * (_ShadowTint.rgb * 0.62h + ambient * 0.42h);
                half3 litColor = albedo * (mainLight.color * topFacet + ambient * 0.22h);

                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                half rim = pow(saturate(1.0h - dot(normalWS, viewDirWS)), 3.2h) * _RimStrength * saturate(normalWS.y * 0.5h + 0.5h) * totalLit;

                half3 finalColor = lerp(shadowColor, litColor, totalLit) + _RimColor.rgb * rim;
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
