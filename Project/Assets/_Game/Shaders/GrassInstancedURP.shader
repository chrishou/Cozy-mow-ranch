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

            // Global atmosphere uniforms updated by RanchGameManager.UpdateSunLighting
            float _DayCloudShadowAmt;
            float _NightFactor;
            float _DuskFactor;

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
                float3 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3 normalWS     : TEXCOORD1;
                half3 pigment      : TEXCOORD2;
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

                float3 rootWS = TransformObjectToWorld(float3(0,0,0));
                float windStandMask = smoothstep(0.18,0.52,heightScale);
                float swayFactor = input.uv.y * input.uv.y * heightScale * windStandMask;
                // Fold flower heads back into the stem after cutting.
                half head = step(1.5, input.uv.x);
                posOS *= 1.0 - head * (1.0 - smoothstep(0.35,0.83,heightScale));
                float3 posWS = TransformObjectToWorld(posOS);
                // Coherent gusts travel across the whole field, independent of each tuft's yaw.
                float phase = dot(rootWS.xz, float2(1.13,0.62)) - _Time.y * _WindSpeed;
                float gust = sin(phase) + 0.36 * sin(phase * 1.72 + windPhase);
                posWS.xz += float2(gust,0.45 * sin(phase*0.79)) * _WindStrength * swayFactor;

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
                        float delta = (bDist - waveRadius) / max(0.28, bladeRad * 0.34);
                        float band = exp(-delta * delta);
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

                output.positionWS = posWS;
                output.positionHCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                half3 baseCol = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor).rgb;
                half3 tipCol = UNITY_ACCESS_INSTANCED_PROP(Props, _TipColor).rgb;
                half blend = saturate(input.uv.x - 2.0 * head);
                // Old whitebox blades use UV.x for width and UV.y for their pigment.
                half isCrop = input.uv.z;
                blend = lerp(input.uv.y, blend, isCrop);
                half3 leaf = lerp(baseCol, tipCol, blend * lerp(1.0h, 0.58h + 0.42h*blend, isCrop));
                half3 flower = lerp(tipCol * half3(0.54,0.36,0.57), tipCol + half3(0.17,0.12,0.075), blend);
                output.pigment = lerp(leaf, flower, head) * lerp(0.60h,1.06h,input.uv.y)
                               * (1.0h + 0.09h * gust * swayFactor);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half n = dot(normalize(input.normalWS), sun.direction);
                half lit = (0.48h + 0.52h * smoothstep(-0.22h,0.85h,n)) * sun.shadowAttenuation;
                half3 tint = lerp(_ShadowTint.rgb, half3(0.47,0.40,0.88), _DuskFactor);
                tint = lerp(tint, half3(0.12,0.27,0.65), _NightFactor);
                half3 color = input.pigment * lerp(tint * half3(0.80,0.89,1.15),sun.color,lit);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
