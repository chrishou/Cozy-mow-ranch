Shader "CozyMow/CozyLowPolyToon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1.0, 1.0, 1.0, 1.0)
        [HideInInspector] _Denim ("Denim", Color) = (1,1,1,1)
        [HideInInspector] _Hair ("Hair", Color) = (1,1,1,1)
        [HideInInspector] _Complexion ("Complexion", Color) = (1,1,1,1)
        _ShadowColor ("Shadow Color", Color) = (0.620, 0.651, 0.784, 1.0)
        _ShadowThreshold ("Shadow Threshold", Range(0, 1)) = 0.48
        _ShadowSmoothness ("Shadow Smoothness", Range(0.01, 0.5)) = 0.16
        _TopLightColor ("Top Sky Fill Color", Color) = (1.0, 0.978, 0.925, 1.0)
        _TopLightStrength ("Top Light Strength", Range(0, 0.5)) = 0.12
        _ContactAOStrength ("Fake Contact AO Strength", Range(0, 0.5)) = 0.26
        _ContactAOHeight ("Fake Contact AO Height", Range(0.1, 4.0)) = 0.45
        [Toggle] _EnableRim ("Enable Rim Light", Float) = 0
        _RimColor ("Rim Color", Color) = (1.0, 0.973, 0.910, 1.0)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 3.5
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.16
        _WindSway ("Wind Sway Strength (0=Rigid)", Range(0, 0.35)) = 0.0
        _WindSpeed ("Wind Speed", Range(0.2, 5.0)) = 1.65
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
            half4 _Denim;
            half4 _Hair;
            half4 _Complexion;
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
            half _WindSway;
            half _WindSpeed;
        CBUFFER_END
        float _DuskFactor;
        float _NightFactor;

        float3 Sway(float3 p)
        {
            if (_WindSway > 0.001h)
            {
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                float phase = _Time.y * _WindSpeed + dot(origin.xz, float2(0.41, 0.33));
                p.xz += float2(sin(phase), cos(phase * 0.78 + 1.2) * 0.65)
                      * (_WindSway * smoothstep(0.18, 1.85, p.y));
            }
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local_fragment _ _TOWN_OUTFIT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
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
                float4 shadowCoord : TEXCOORD3;
                float  fogFactor   : TEXCOORD4;
                half4  color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(Sway(input.positionOS.xyz));
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = half3(normInputs.normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.shadowCoord = GetShadowCoord(posInputs);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half3 normalWS = normalize(input.normalWS);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                    float4 shadowCoord = float4(0, 0, 0, 0);
                #endif
                Light mainLight = GetMainLight(shadowCoord);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                #if defined(_TOWN_OUTFIT)
                    // The shared character atlas has blue denim, warm skin and brown hair.
                    // Retain seams, shading and painted facial detail without copying the atlas.
                    half3 src = texCol.rgb;
                    #if defined(UNITY_COLORSPACE_GAMMA)
                        src = SRGBToLinear(src);
                    #endif
                    half cloth = smoothstep(0.006h,0.046h,src.b-src.r);
                    half skin = smoothstep(0.28h,0.62h,src.r);
                    half hair = (1.0h-smoothstep(0.14h,0.28h,src.r))*smoothstep(0.035h,0.078h,src.r-src.g)
                              * smoothstep(0.75h,0.87h,input.positionWS.y);
                    half3 dyed = lerp(texCol.rgb,texCol.rgb*_Complexion.rgb,skin);
                    dyed = lerp(dyed,_Hair.rgb * (0.28h + min(src.r,0.16h)*3.7h),hair);
                    texCol.rgb = lerp(dyed,_Denim.rgb*(0.10h+src.g*8.4h),cloth);
                #endif
                half3 albedo = texCol.rgb * _BaseColor.rgb * input.color.rgb;

                // Crisp sunlit-vs-lavender-blue toon ramp (warm lit face + airy #9EA6C8 cool shadow face, zero black crush)
                half ndotl = dot(normalWS, mainLight.direction);
                half halfLambert = ndotl * 0.5h + 0.5h;
                half ramp = smoothstep(_ShadowThreshold - _ShadowSmoothness, _ShadowThreshold + _ShadowSmoothness, halfLambert);
                // Keep the two broad tones, with modelling inside each band.
                half litBlend = saturate((0.68h * ramp + 0.32h * saturate(ndotl))
                                      * mainLight.shadowAttenuation);

                // Main light + Gradient Trilight ambient; scales smoothly into crisp luminous indigo moonlight at night
                half3 ambient = SampleSH(normalWS);
                half lightLum = saturate(dot(mainLight.color, half3(0.299h, 0.587h, 0.114h)));
                half nightF = saturate(half(_NightFactor));
                half duskF = saturate(half(_DuskFactor));
                half3 litCol = albedo * (mainLight.color * lerp(0.98h, 0.68h, nightF) + ambient * lerp(0.14h, 0.56h, nightF));
                half3 moodShadow = lerp(_ShadowColor.rgb, half3(0.54h, 0.56h, 0.82h), duskF * 0.58h);
                moodShadow = lerp(moodShadow, half3(0.34h, 0.48h, 0.78h), nightF * 0.85h);
                half3 shadowTint = moodShadow * lerp(0.93h, 0.56h, nightF) + ambient * 0.12h;
                half3 shadowCol = albedo * shadowTint * (0.86h + 0.22h * normalWS.y);
                half3 finalColor = lerp(shadowCol, litCol, litBlend);

                // Top sky fill light scaled by main light luminance
                half topMask = saturate(normalWS.y);
                finalColor += albedo * _TopLightColor.rgb * (topMask * _TopLightStrength * saturate(lightLum * 0.85h + 0.15h));

                // Visible zero-cost Ground Contact AO: 22%-30% over 0..0.45m tinted toward cool slate-blue / warm dark brown (never pure black!)
                half aoMask = smoothstep(0.0h, max(_ContactAOHeight, 0.10h), max(input.positionWS.y, 0.0h));
                half3 aoTint = half3(0.46h, 0.44h, 0.54h);
                half3 aoColor = lerp(aoTint, half3(1.0h, 1.0h, 1.0h), aoMask);
                finalColor *= lerp(half3(1.0h, 1.0h, 1.0h), aoColor, _ContactAOStrength);

                // Subtle light-facing warm white rim light to separate silhouettes cleanly
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half fresnel = pow(saturate(1.0h - saturate(dot(normalWS, viewDirWS))), _RimPower);
                half lightSide = saturate(ndotl * 1.25h);
                half rimGain = (0.19h + _RimStrength * _EnableRim) * lightSide;
                finalColor += _RimColor.rgb * mainLight.color * (fresnel * rimGain * mainLight.shadowAttenuation);
                // Soft sheen on curved surfaces, tinted by the object to preserve dark details.
                half spec = saturate(dot(normalWS, SafeNormalize(viewDirWS + mainLight.direction)));
                spec *= spec; spec *= spec; spec *= spec; spec *= spec;
                finalColor += (albedo + 0.09h) * (0.14h * spec * litBlend) * mainLight.color;
                finalColor = MixFog(finalColor, input.fogFactor);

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

                float3 positionWS = TransformObjectToWorld(Sway(input.positionOS.xyz));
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
                output.positionCS = TransformObjectToHClip(Sway(input.positionOS.xyz));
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
