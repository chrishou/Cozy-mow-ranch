Shader "CozyMow/CozyLowPolyToon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _ShadowColor ("Shadow Color", Color) = (0.620, 0.651, 0.784, 1.0)
        _ShadowThreshold ("Shadow Threshold", Range(0, 1)) = 0.48
        _ShadowSmoothness ("Shadow Smoothness", Range(0.01, 0.5)) = 0.16
        _TopLightColor ("Top Sky Fill Color", Color) = (1.0, 0.978, 0.925, 1.0)
        _TopLightStrength ("Top Light Strength", Range(0, 0.5)) = 0.12
        _ContactAOStrength ("Fake Contact AO Strength", Range(0, 0.4)) = 0.09
        _ContactAOHeight ("Fake Contact AO Height", Range(0.1, 4.0)) = 0.25
        [Toggle] _EnableRim ("Enable Rim Light", Float) = 0
        _RimColor ("Rim Color", Color) = (1.0, 0.973, 0.910, 1.0)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 3.5
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.16
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        // Unified UnityPerMaterial CBUFFER shared across ALL passes -> 100% SRP Batcher Compatible!
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowColor;
            half _ShadowThreshold;
            half _ShadowSmoothness;
            half4 _TopLightColor;
            half _TopLightStrength;
            half _ContactAOStrength;
            half _ContactAOHeight;
            half _EnableRim;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
        CBUFFER_END
        ENDHLSL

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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                half4  color       : COLOR;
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
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half3 normalWS = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb * input.color.rgb;

                // Half-Lambert soft 2-step toon ramp lifted to 0.58-1.0 airy floor (ZERO crushed black backfaces!)
                half ndotl = dot(normalWS, mainLight.direction);
                half halfLambert = ndotl * 0.5h + 0.5h;
                half ramp = smoothstep(_ShadowThreshold - _ShadowSmoothness, _ShadowThreshold + _ShadowSmoothness, halfLambert);
                half shadowMix = saturate(lerp(0.58h, 1.0h, mainLight.shadowAttenuation));
                half litFactor = lerp(0.58h, 1.0h, ramp * shadowMix);

                // Main light + Gradient Trilight ambient; shadow side scales naturally into deep cool indigo at night
                half3 ambient = SampleSH(normalWS);
                half lightLum = saturate(dot(mainLight.color, half3(0.299h, 0.587h, 0.114h)));
                half3 litCol = albedo * (mainLight.color * half3(1.0h, 0.978h, 0.925h) * 0.92h + ambient * 0.25h);
                half3 shadowFloor = half3(0.58h, 0.60h, 0.72h) * saturate(lightLum * 0.85h + 0.18h);
                half3 shadowTint = _ShadowColor.rgb * saturate(lightLum * 0.75h + 0.22h) + ambient * 0.42h;
                half3 shadowCol = albedo * max(shadowTint, shadowFloor);
                half3 finalColor = lerp(shadowCol, litCol, (litFactor - 0.58h) / 0.42h);

                // Top sky fill light scaled by main light luminance so night doesn't over-brighten white cows/sheep
                half topMask = saturate(normalWS.y);
                finalColor += albedo * _TopLightColor.rgb * (topMask * _TopLightStrength * saturate(lightLum * 0.85h + 0.15h));

                // Ultra-light Fake Contact AO: 8%-10% subtle ground hug on 0..0.25m (never causes dark bases!)
                half aoMask = smoothstep(0.0h, max(_ContactAOHeight, 0.05h), max(input.positionWS.y, 0.0h));
                half contactAO = lerp(1.0h - _ContactAOStrength, 1.0h, aoMask);
                finalColor *= contactAO;

                // Subtle light-facing warm white rim light (0.14 on lit side) to pop foreground forms off the meadow
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = pow(saturate(1.0h - saturate(dot(normalWS, viewDirWS))), _RimPower);
                half lightSide = saturate(ndotl * 1.25h);
                half rimGain = (0.14h + _RimStrength * _EnableRim) * lightSide;
                finalColor += _RimColor.rgb * (fresnel * rimGain);

                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        // Custom ShadowCaster using the EXACT same UnityPerMaterial CBUFFER (preserves SRP Batcher compatibility!)
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct AttributesShadow
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsShadow
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            VaryingsShadow ShadowPassVertex(AttributesShadow input)
            {
                VaryingsShadow output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(VaryingsShadow input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }

        // Custom DepthOnly using the EXACT same UnityPerMaterial CBUFFER (preserves SRP Batcher compatibility!)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            struct AttributesDepth
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsDepth
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            VaryingsDepth DepthOnlyVertex(AttributesDepth input)
            {
                VaryingsDepth output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthOnlyFragment(VaryingsDepth input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }
    }
}
