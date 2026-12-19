Shader "CozyMow/GrassParticleURP"
{
    Properties
    {
        _ShadowTint ("Shadow Tint", Color) = (0.68, 0.78, 0.72, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Cull Off

        Pass
        {
            Name "GrassParticleForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShadowTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3 normalWS     : TEXCOORD1;
                half4 color        : COLOR;
                half heightLerp    : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = half3(normInputs.normalWS);
                output.color = input.color;
                output.heightLerp = saturate(half(input.uv.y));
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Preserve root-to-tip gradient matching ground GrassInstancedURP
                half3 tipCol = input.color.rgb;
                half3 rootCol = tipCol * half3(0.45h, 0.56h, 0.48h);
                half3 albedo = lerp(rootCol, tipCol, input.heightLerp);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndotl = dot(normalize(input.normalWS), mainLight.direction) * 0.5h + 0.5h;
                half toon = smoothstep(0.32h, 0.52h, ndotl);
                half shadowFactor = lerp(0.65h, 1.0h, mainLight.shadowAttenuation);

                half3 lighting = lerp(_ShadowTint.rgb, half3(1.0h, 1.0h, 1.0h), toon * shadowFactor);
                half3 color = albedo * lighting * mainLight.color;
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
