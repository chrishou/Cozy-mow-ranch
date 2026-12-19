Shader "CozyMow/RanchTerrainBlend"
{
    Properties
    {
        [MainTexture] _MacroAlbedo ("Macro Albedo (9:16)", 2D) = "white" {}
        _SplatMask ("Splat Mask RGB (R=Dirt G=Grass B=Cobble, Linear)", 2D) = "black" {}
        _SplatST ("Splat UV Scale(XY) Offset(ZW)", Vector) = (1, 1, 0, 0)
        _DetailDirt ("Detail Dirt (512 Seamless)", 2D) = "gray" {}
        _DetailGrass ("Detail Grass (512 Seamless)", 2D) = "gray" {}
        _DetailCobble ("Detail Cobblestone (512 Seamless)", 2D) = "gray" {}
        _DetailTiling ("Detail Tiling (X, Y)", Vector) = (20.0, 35.56, 0, 0)
        _DetailStrength ("Detail Overlay Strength", Range(0, 0.7)) = 0.50
        _ShadowColor ("Sky-Blue Shadow Tint", Color) = (0.518, 0.659, 0.769, 1.0)
        _TerrainShadowStrength ("Terrain Shadow Strength", Range(0.1, 0.6)) = 0.32
        _Brightness ("Macro Brightness", Range(0.7, 1.3)) = 1.02
        _EdgeSkirtTint ("Outer Skirt Match Tint", Color) = (1.04, 0.90, 0.48, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _MacroAlbedo_ST;
            float4 _SplatST;
            float4 _DetailTiling;
            half _DetailStrength;
            half4 _ShadowColor;
            half _TerrainShadowStrength;
            half _Brightness;
            half4 _EdgeSkirtTint;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MacroAlbedo);  SAMPLER(sampler_MacroAlbedo);
            TEXTURE2D(_SplatMask);    SAMPLER(sampler_SplatMask);
            TEXTURE2D(_DetailDirt);   SAMPLER(sampler_DetailDirt);
            TEXTURE2D(_DetailGrass);  SAMPLER(sampler_DetailGrass);
            TEXTURE2D(_DetailCobble); SAMPLER(sampler_DetailCobble);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = half3(normInputs.normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _MacroAlbedo);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 1. Macro Albedo (UV 0..1, Clamp)
                half3 macroCol = SAMPLE_TEXTURE2D(_MacroAlbedo, sampler_MacroAlbedo, input.uv).rgb;

                // 2. Splat Mask (Linear RGB: R=Dirt, G=Grass, B=Cobble, Black=Asphalt/No Detail)
                float2 splatUV = input.uv * _SplatST.xy + _SplatST.zw;
                half3 splat = SAMPLE_TEXTURE2D(_SplatMask, sampler_SplatMask, splatUV).rgb;
                half wSum = splat.r + splat.g + splat.b;
                half detailMask = saturate(wSum);
                half3 wNorm = splat / max(wSum, 0.001h);

                // 3. High-frequency detail samples (square world tiling, 5 total texture samples)
                float2 dUV = input.uv * _DetailTiling.xy;
                half3 dDirt   = SAMPLE_TEXTURE2D(_DetailDirt,   sampler_DetailDirt,   dUV).rgb;
                half3 dGrass  = SAMPLE_TEXTURE2D(_DetailGrass,  sampler_DetailGrass,  dUV).rgb;
                half3 dCobble = SAMPLE_TEXTURE2D(_DetailCobble, sampler_DetailCobble, dUV).rgb;

                half3 detailCol = dDirt * wNorm.r + dGrass * wNorm.g + dCobble * wNorm.b;
                half detailLuma = dot(detailCol, half3(0.299h, 0.587h, 0.114h));
                // Center around ~0.50 so detail adds crisp micro-contrast without shifting macro hue/value
                half centered = saturate((detailLuma - 0.58h) * 1.45h + 0.50h);

                half3 overlayCol = (macroCol < 0.5h)
                    ? (2.0h * macroCol * centered)
                    : (1.0h - 2.0h * (1.0h - macroCol) * (1.0h - centered));

                half3 albedo = lerp(macroCol, overlayCol, _DetailStrength * detailMask) * _Brightness;

                // Soft 2.0m seamless edge feather on Left / Right / Top borders into OuterMeadowSkirt (keeps bottom street uv.y < 0.09 crisp!)
                half streetGuard = smoothstep(0.085h, 0.125h, input.uv.y);
                half edgeL = smoothstep(0.000h, 0.055h, input.uv.x);
                half edgeR = smoothstep(0.000h, 0.055h, 1.0h - input.uv.x);
                half edgeT = smoothstep(0.000h, 0.032h, 1.0h - input.uv.y);
                half insideMask = edgeL * edgeR * edgeT;
                half edgeFade = (1.0h - insideMask) * streetGuard;
                half3 skirtCol = dGrass * _EdgeSkirtTint.rgb;
                albedo = lerp(albedo, skirtCol, edgeFade);

                // 4. Translucent Cool Sky-Blue Shadow (#84A8C4, B > G > R, light strength 0.28-0.34 -> clean emerald grass & warm-gray dirt shadows!)
                half3 normalWS = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadowAtten = MainLightRealtimeShadow(shadowCoord);

                half3 ambient = SampleSH(normalWS);
                half3 litCol = albedo * (mainLight.color * half3(1.0h, 0.980h, 0.930h) * 0.92h + ambient * 0.16h);
                half3 shadowCol = litCol * _ShadowColor.rgb;
                half rawShadow = saturate((1.0h - shadowAtten) * 2.5h);
                half3 finalColor = lerp(litCol, shadowCol, rawShadow * saturate(_TerrainShadowStrength * 1.85h));
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
