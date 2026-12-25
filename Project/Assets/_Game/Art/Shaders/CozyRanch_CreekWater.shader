Shader "CozyRanch/URP/CreekWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.36, 0.82, 0.92, 1.0)
        _DeepColor    ("Deep Cerulean", Color)     = (0.18, 0.56, 0.82, 1.0)
        _FoamColor    ("Bank & Current Foam", Color)= (0.94, 0.99, 1.00, 1.0)
        _GlintColor   ("Water Caustic Glint", Color)= (0.64, 0.92, 0.99, 1.0)
        _FlowSpeed    ("Flow Speed", Range(0.05, 3.0)) = 0.72
        _RippleScale  ("Current Scale", Range(0.5, 16.0)) = 1.65
        _BankFoam     ("Bank Foam Width", Range(0.02, 0.30)) = 0.11
        _WaveAmp      ("Vertex Wave Amplitude", Range(0.0, 0.08)) = 0.018
        _WheelPos     ("Waterwheel Splash (x,y,z,radius)", Vector) = (3.6, 0.0, -1.55, 1.95)
        _ShadowTint   ("Cool Shadow Tint", Color) = (0.44, 0.58, 0.82, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry+2"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4  _ShallowColor;
            half4  _DeepColor;
            half4  _FoamColor;
            half4  _GlintColor;
            half   _FlowSpeed;
            half   _RippleScale;
            half   _BankFoam;
            half   _WaveAmp;
            float4 _WheelPos;
            half4  _ShadowTint;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float2 uv          : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Gentle animated surface wave in center of creek (pinned at banks v=0 / v=1)
                float v = saturate(IN.uv.y);
                float centerMask = sin(v * 3.14159265);
                float wave = sin(IN.uv.x * 3.2 - _Time.y * (_FlowSpeed * 4.5) + v * 4.0) * _WaveAmp * centerMask;

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                float3 posWS = posInputs.positionWS;
                posWS.y += wave;
                OUT.positionWS  = posWS;
                OUT.positionCS  = TransformWorldToHClip(posWS);
                OUT.uv          = IN.uv;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    OUT.shadowCoord = TransformWorldToShadowCoord(posWS);
                #else
                    OUT.shadowCoord = float4(0, 0, 0, 0);
                #endif
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Always animate vividly in play mode; at t=0 (edit/screenshot) phase offset shows clear flowing ribbons
                float t = _Time.y * _FlowSpeed + 1.35;
                float u = IN.uv.x;
                float v = saturate(IN.uv.y); // 0 = south bank, 0.5 = mid stream, 1 = north bank

                float edgeDist = min(v, 1.0 - v); // 0..0.5

                // 1. Shallow-to-deep stylized turquoise/cerulean water body with gentle depth ripple
                float depthNoise = vnoise(float2(u * 1.15 - t * 0.9, v * 3.5));
                half depthMask = smoothstep(0.05, 0.36, edgeDist + (depthNoise - 0.5) * 0.06);
                half3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthMask);

                // 2. Flowing translucent caustic shimmer bands moving downstream
                float c1 = vnoise(float2(u * 1.8 - t * 1.45, v * 5.2 + sin(u * 1.4 - t) * 0.25));
                float c2 = vnoise(float2(u * 3.1 - t * 2.15 + 4.3, v * 7.8 - sin(u * 1.9 + t * 0.8) * 0.2));
                half caustic = smoothstep(0.56, 0.78, c1 * 0.6 + c2 * 0.4) * smoothstep(0.04, 0.16, edgeDist);
                waterCol = lerp(waterCol, _GlintColor.rgb, caustic * 0.42h);

                // 3. Crisp stylized flowing white current ribbons (graceful elongated GDD Fig.1 streamlines!)
                float laneWave = sin(u * 1.55 - t * 1.65) * 0.042;
                float laneA = abs((v + laneWave) - 0.32);
                float laneB = abs((v - laneWave * 0.85) - 0.68);
                float laneC = abs((v + sin(u * 1.25 - t * 2.0 + 2.0) * 0.048) - 0.50);

                float dashA = smoothstep(0.46, 0.64, vnoise(float2(u * (_RippleScale * 0.75) - t * 2.2, 1.7)));
                float dashB = smoothstep(0.48, 0.66, vnoise(float2(u * (_RippleScale * 0.82) - t * 2.5 + 7.2, 4.3)));
                float dashC = smoothstep(0.50, 0.68, vnoise(float2(u * (_RippleScale * 0.95) - t * 2.8 + 13.5, 8.9)));

                half ribbonA = (1.0 - smoothstep(0.006, 0.028, laneA)) * dashA;
                half ribbonB = (1.0 - smoothstep(0.006, 0.028, laneB)) * dashB;
                half ribbonC = (1.0 - smoothstep(0.005, 0.024, laneC)) * dashC;

                // Secondary subtle elongated noise streaks across full river width
                float nStreak = vnoise(float2(u * (_RippleScale * 0.9) - t * 2.6, v * 11.0 + sin(u * 1.8 - t) * 0.20));
                half fineStreak = smoothstep(0.75, 0.87, nStreak) * smoothstep(0.06, 0.18, edgeDist);

                half currentMask = saturate(max(max(ribbonA, ribbonB), ribbonC * 0.88h) * 0.78h + fineStreak * 0.42h);

                // 4. Scalloped animated shoreline foam hugging BOTH North & South banks continuously
                float bankRipple = (sin(u * 6.5 - t * 3.0) * 0.5 + (c1 - 0.5)) * 0.038;
                half bankFoamOuter = 1.0 - smoothstep(_BankFoam * 0.20, _BankFoam * 0.88, edgeDist + bankRipple);
                half bankFoamInner = (1.0 - smoothstep(0.0, 0.032, abs(edgeDist - (_BankFoam * 1.28) + bankRipple * 0.75)))
                                   * smoothstep(0.35, 0.65, c2);
                half bankFoam = saturate(bankFoamOuter * 0.78h + bankFoamInner * 0.42h);

                // 5. Churning animated Waterwheel splash foam & downstream whitewater wake!
                float2 dWheel = IN.positionWS.xz - _WheelPos.xz;
                // Elongate slightly downstream (-X or +X wake)
                float wheelDist = length(float2(dWheel.x * 0.78, dWheel.y * 1.15));
                float wheelRad = max(0.2, _WheelPos.w);
                float wheelNorm = saturate(1.0 - wheelDist / wheelRad);
                float splashRing = sin(wheelDist * 9.5 - _Time.y * (_FlowSpeed * 11.0)) * 0.5 + 0.5;
                float splashNoise = vnoise(IN.positionWS.xz * 3.8 - float2(t * 3.2, 0.0));
                half wheelFoam = smoothstep(0.18, 0.78, wheelNorm * (0.65 + splashRing * 0.35) + (splashNoise - 0.38) * wheelNorm);

                half totalFoam = saturate(max(max(bankFoam, currentMask), wheelFoam * 0.92h));
                half3 col = lerp(waterCol, _FoamColor.rgb, totalFoam);

                // 6. Crisp sunlit shading & soft bridge/waterwheel shadows
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord = IN.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #else
                    float4 shadowCoord = float4(0, 0, 0, 0);
                #endif
                Light mainLight = GetMainLight(shadowCoord);
                half3 env = min(mainLight.color * 0.84h + SampleSH(half3(0, 1, 0)) * 0.42h, half3(1.02h, 1.02h, 1.02h));
                half3 lit = col * env;
                lit = lerp(lit * _ShadowTint.rgb, lit, lerp(0.64h, 1.0h, mainLight.shadowAttenuation));
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
