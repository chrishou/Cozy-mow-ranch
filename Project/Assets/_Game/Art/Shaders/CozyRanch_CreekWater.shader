Shader "CozyRanch/URP/CreekWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.42, 0.78, 0.90, 1.0)
        _DeepColor    ("Deep Cerulean", Color)     = (0.26, 0.62, 0.84, 1.0)
        _FoamColor    ("Bank & Ripple Foam", Color)= (0.90, 0.98, 1.00, 1.0)
        _FlowSpeed    ("Flow Speed", Range(0.05, 2.0)) = 0.35
        _RippleScale  ("Ripple Scale", Range(1.0, 20.0)) = 5.5
        _BankFoam     ("Bank Foam Width", Range(0.02, 0.30)) = 0.09
        _ShadowTint   ("Cool Shadow Tint", Color) = (0.45, 0.58, 0.82, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry+1"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _FoamColor;
            half  _FlowSpeed;
            half  _RippleScale;
            half  _BankFoam;
            half4 _ShadowTint;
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
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS  = posInputs.positionCS;
                OUT.positionWS  = posInputs.positionWS;
                OUT.uv          = IN.uv;
                OUT.shadowCoord = GetShadowCoord(posInputs);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _FlowSpeed;
                float u = IN.uv.x;
                float v = saturate(IN.uv.y); // 0 = south bank, 0.5 = mid stream, 1 = north bank

                float edgeDist = min(v, 1.0 - v); // 0..0.5
                half depthMask = smoothstep(0.04, 0.36, edgeDist);
                half3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthMask);

                // Stylized flowing elongated water ripples across entire river width
                float2 uv1 = float2(u * _RippleScale - t * 2.0, v * 7.0 + sin(u * 2.4 + t) * 0.18);
                float2 uv2 = float2(u * (_RippleScale * 1.8) - t * 2.8 + 5.1, v * 11.0);
                float n1 = vnoise(uv1);
                float n2 = vnoise(uv2);
                half streak = smoothstep(0.68, 0.80, n1 * 0.65 + n2 * 0.35);

                // Delicate animated foam edge hugging both banks evenly
                float bankWave = (n1 - 0.5) * 0.035;
                half foam = 1.0 - smoothstep(_BankFoam * 0.25, _BankFoam, edgeDist + bankWave);

                half3 col = lerp(waterCol, _FoamColor.rgb, saturate(foam * 0.58 + streak * 0.42));

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord = IN.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #else
                    float4 shadowCoord = float4(0, 0, 0, 0);
                #endif
                Light mainLight = GetMainLight(shadowCoord);
                half3 env = min(mainLight.color * 0.85h + SampleSH(half3(0, 1, 0)) * 0.42h, half3(1.02h, 1.02h, 1.02h));
                half3 lit = col * env;
                lit = lerp(lit * _ShadowTint.rgb, lit, lerp(0.62h, 1.0h, mainLight.shadowAttenuation));
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
