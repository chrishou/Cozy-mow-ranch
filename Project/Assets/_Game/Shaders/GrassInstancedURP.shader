Shader "CozyMow/GrassInstancedURP"
{
    Properties
    {
        _BaseColor ("Fallback Base Color", Color) = (0.30, 0.66, 0.22, 1)
        _TipColor ("Fallback Tip Color", Color) = (0.62, 0.90, 0.28, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.68, 0.78, 0.72, 1)
        _WindSpeed ("Wind Speed", Float) = 2.1
        _WindStrength ("Wind Strength", Float) = 0.09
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
            Name "GrassInstancedForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 _ShadowTint;
            float _WindSpeed;
            float _WindStrength;

            // Global uniforms updated per-frame by MowerController / RanchGrassSystem (0 GC)
            // _MowerPos.xyz = mower body center world pos, _MowerPos.w = 1 when cargo full
            // _MowerBendParams.x = trample radius, _MowerBendParams.y = bend strength
            // _MowerBladePos.xyz = front spinning blade center, _MowerBladePos.w = expanding cut wave phase (0..1)
            // _MowerBladeParams.x = blade cut radius, _MowerBladeParams.y = wave bend strength
            float4 _MowerPos;
            float4 _MowerBendParams;
            float4 _MowerBladePos;
            float4 _MowerBladeParams;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _TipColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _HeightScale)
                UNITY_DEFINE_INSTANCED_PROP(float, _WindPhase)
            UNITY_INSTANCING_BUFFER_END(Props)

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
                half heightLerp    : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float heightScale = max(0.05, UNITY_ACCESS_INSTANCED_PROP(Props, _HeightScale));
                float windPhase = UNITY_ACCESS_INSTANCED_PROP(Props, _WindPhase);

                float3 posOS = input.positionOS.xyz;
                posOS.y *= heightScale;

                // Gentle breeze only affects standing grass (short cut stubble stays crisp and calm for strong contrast!)
                float windStandMask = smoothstep(0.18, 0.42, heightScale);
                float swayFactor = input.uv.y * input.uv.y * heightScale * windStandMask;
                float wave = sin(_Time.y * _WindSpeed + windPhase);
                posOS.x += wave * _WindStrength * swayFactor;
                posOS.z += cos(_Time.y * _WindSpeed * 0.8 + windPhase) * (_WindStrength * 0.6) * swayFactor;

                float3 posWS = TransformObjectToWorld(posOS);
                float3 rootWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));

                // Radial trampling / collision bend outward from mower center
                float bendRadius = _MowerBendParams.x;
                float bendStrength = _MowerBendParams.y;
                if (bendRadius > 0.01 && bendStrength > 0.001)
                {
                    float2 fromMower = rootWS.xz - _MowerPos.xz;
                    float dist = length(fromMower);
                    float t = saturate(1.0 - dist / bendRadius);
                    // Smooth radial falloff (strongest under mower, flares outward)
                    float radial = t * t * (3.0 - 2.0 * t);
                    // Only bend standing grass; short cut stubble stays crisp and upright
                    float standMask = smoothstep(0.19, 0.42, heightScale);
                    float tipFactor = input.uv.y;
                    float push = radial * standMask * bendStrength;
                    float2 pushDir = dist > 0.001 ? (fromMower / dist) : float2(1.0, 0.0);

                    posWS.xz += pushDir * (push * 0.82 * tipFactor * heightScale);
                    posWS.y = max(rootWS.y + 0.03, posWS.y - push * 0.68 * tipFactor * heightScale);
                }

                // Expanding ripple imprint + tangential rotary blade vortex shear around front spinning mower blade
                float bladeRad = _MowerBladeParams.x;
                float waveStrength = _MowerBladeParams.y;
                float swirlStrength = _MowerBladeParams.z;
                if (bladeRad > 0.01 && (waveStrength > 0.001 || swirlStrength > 0.001))
                {
                    float2 fromBlade = rootWS.xz - _MowerBladePos.xz;
                    float bDist = length(fromBlade);
                    float standMask = smoothstep(0.18, 0.40, heightScale);
                    float2 bDir = bDist > 0.001 ? (fromBlade / bDist) : float2(1.0, 0.0);

                    if (waveStrength > 0.001)
                    {
                        float phase = saturate(_MowerBladePos.w);
                        float waveRadius = lerp(bladeRad * 0.25, bladeRad * 1.65, phase);
                        float band = exp(-pow((bDist - waveRadius) / max(0.28, bladeRad * 0.34), 2.0));
                        float fade = (1.0 - phase);
                        float wavePush = band * fade * waveStrength * standMask;
                        posWS.xz += bDir * (wavePush * 0.90 * input.uv.y * heightScale);
                        posWS.y = max(rootWS.y + 0.03, posWS.y - wavePush * 0.55 * input.uv.y * heightScale);
                    }

                    if (swirlStrength > 0.001)
                    {
                        float swirlReach = bladeRad * 1.48;
                        float st = saturate(1.0 - bDist / swirlReach);
                        float swirlMask = st * st * standMask * swirlStrength * input.uv.y;
                        // Tangential clockwise shear + slight outward flare around the spinning cutter deck
                        float2 tangent = float2(bDir.y, -bDir.x);
                        float flutter = 0.82 + 0.18 * sin(_MowerBladeParams.w * 2.0 + windPhase);
                        posWS.xz += (tangent * 0.72 + bDir * 0.38) * (swirlMask * flutter * heightScale);
                        posWS.y = max(rootWS.y + 0.03, posWS.y - swirlMask * 0.34 * heightScale);
                    }
                }

                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionWS = posWS;
                output.positionHCS = TransformWorldToHClip(posWS);
                output.normalWS = half3(normInputs.normalWS);
                output.heightLerp = saturate(half(input.uv.y));
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 baseCol = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                half4 tipCol = UNITY_ACCESS_INSTANCED_PROP(Props, _TipColor);
                half3 albedo = lerp(baseCol.rgb, tipCol.rgb, input.heightLerp);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half3 normalWS = normalize(input.normalWS);
                half rawNdotL = dot(normalWS, mainLight.direction);
                half toon = smoothstep(-0.15h, 0.35h, rawNdotL);
                half shadowFactor = lerp(0.55h, 1.0h, mainLight.shadowAttenuation);
                half totalLit = toon * shadowFactor;

                half3 ambient = SampleSH(normalWS);
                half tipGlow = lerp(0.86h, 1.08h, input.heightLerp);
                half3 shadowColor = albedo * (_ShadowTint.rgb * 0.58h + ambient * 0.42h);
                half3 litColor = albedo * (mainLight.color * tipGlow + ambient * 0.20h);

                half3 color = lerp(shadowColor, litColor, totalLit);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
