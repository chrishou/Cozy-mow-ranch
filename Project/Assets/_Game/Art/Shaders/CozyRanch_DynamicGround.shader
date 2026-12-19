Shader "CozyRanch/URP/DynamicGround"
{
    Properties
    {
        [MainTexture] _BaseMap("Macro Albedo V2", 2D) = "white" {}
        _BaseColor("Base Color (Keep #FFFFFF)", Color) = (1, 1, 1, 1)
        _DirtTex("Pen Mud Detail Texture", 2D) = "white" {}
        _SouthStreetTex("South Street Albedo (4:1)", 2D) = "white" {}

        // 三座动物农场统一暖棕金黄泥地
        _ChickenDirtA("Pen Mud Main", Color) = (0.769, 0.561, 0.314, 1)          // #C48F50
        _ChickenDirtB("Pen Mud Mottled", Color) = (0.690, 0.475, 0.243, 1)       // #B0793E

        // 三个动物农场实时包围盒: (centerX, centerZ, halfWidth, halfHeight)
        _ChickenRect("Chicken Pen Rect (cx,cz,hw,hh)", Vector) = (-1.55, 4.8, 4, 2.5)
        _SheepRect("Sheep Pen Rect (cx,cz,hw,hh)", Vector)     = (-1.55, 12.5, 4, 2.5)
        _CowRect("Cow Pen Rect (cx,cz,hw,hh)", Vector)         = (-1.55, 20.2, 4, 2.5)

        _CornerRadius("Pen Corner Radius", Range(0.1, 2.5)) = 0.85
        _EdgeSoftness("Edge Softness", Range(0.05, 1.5)) = 0.12
        _EdgeNoiseAmp("Edge Noise Distortion", Range(0.0, 1.2)) = 0.22
        _NoiseScale("World Noise Scale", Range(0.05, 2.0)) = 0.65

        _ShadowTint("Cool Shadow Tint", Color) = (0.36, 0.48, 0.78, 1)
        _ShadowStrength("Shadow Strength", Range(0.0, 1.0)) = 0.68
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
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
                float3 normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);        SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DirtTex);        SAMPLER(sampler_DirtTex);
            TEXTURE2D(_SouthStreetTex); SAMPLER(sampler_SouthStreetTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _DirtTex_ST;
                float4 _SouthStreetTex_ST;
                half4 _BaseColor;
                half4 _ChickenDirtA;
                half4 _ChickenDirtB;
                float4 _ChickenRect;
                float4 _SheepRect;
                float4 _CowRect;
                float _CornerRadius;
                float _EdgeSoftness;
                float _EdgeNoiseAmp;
                float _NoiseScale;
                half4 _ShadowTint;
                half _ShadowStrength;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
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

            float sdRoundedBox(float2 p, float2 halfSize, float r)
            {
                float2 q = abs(p) - halfSize + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            float getPenMask(float2 xz, float4 rect, float noiseVal)
            {
                if (rect.z <= 0.01 || rect.w <= 0.01) return 0.0;
                float d = sdRoundedBox(xz - rect.xy, rect.zw, _CornerRadius);
                d += (noiseVal - 0.5) * _EdgeNoiseAmp;
                return 1.0 - smoothstep(-_EdgeSoftness, _EdgeSoftness, d);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionWS  = posInputs.positionWS;
                OUT.positionCS  = posInputs.positionCS;
                OUT.normalWS    = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.shadowCoord = GetShadowCoord(posInputs);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 xz = IN.positionWS.xz;

                // 0) 直接采样新版手绘宏观底图 T_Map_MacroAlbedo_V2 (#FFFFFF 不漂白)
                half3 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;

                // 1) 仅保留三座动物农场 (鸡/羊/牛) 的动态 SDF 暖色泥土混合
                float nBig   = vnoise(xz * _NoiseScale);
                float nSmall = vnoise(xz * (_NoiseScale * 2.7) + 13.7);
                float fbm    = nBig * 0.65 + nSmall * 0.35;

                float mChicken = getPenMask(xz, _ChickenRect, nBig);
                float mSheep   = getPenMask(xz, _SheepRect, nBig);
                float mCow     = getPenMask(xz, _CowRect, nBig);
                float mAllPens = max(mChicken, max(mSheep, mCow));
                if (mAllPens > 0.001)
                {
                    half3 dirtSample = SAMPLE_TEXTURE2D(_DirtTex, sampler_DirtTex, xz * 0.28).rgb;
                    half dirtLum = dot(dirtSample, half3(0.299, 0.587, 0.114));
                    half3 penMudBase = lerp(_ChickenDirtA.rgb, _ChickenDirtB.rgb, smoothstep(0.30, 0.78, fbm));
                    half3 penMudCol = penMudBase * lerp(0.84, 1.16, saturate(dirtLum * 1.15));
                    col = lerp(col, penMudCol, mAllPens);
                }

                // 2) 南侧街道与人行道底图 T_SouthStreet_Albedo (4:1 贴图，Z: -36.6 .. -27.6，X 对齐批发入口)
                if (xz.y <= -27.60)
                {
                    float2 stUV = float2(saturate((xz.x + 18.0) / 36.0 + 0.0261), saturate((xz.y + 36.6) / 9.0));
                    col = SAMPLE_TEXTURE2D(_SouthStreetTex, sampler_SouthStreetTex, stUV).rgb * _BaseColor.rgb;
                }

                // 3) 实时阴影接收与昼夜光照响应
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord = IN.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #else
                    float4 shadowCoord = float4(0, 0, 0, 0);
                #endif
                Light mainLight = GetMainLight(shadowCoord);
                half shadowAtten = mainLight.shadowAttenuation;
                half3 nWS = normalize(IN.normalWS);
                half halfLambert = saturate(dot(nWS, mainLight.direction)) * 0.5 + 0.5;
                half3 directLight  = mainLight.color * halfLambert;
                half3 ambientLight = SampleSH(nWS);

                half3 envLighting = min(directLight + ambientLight, half3(0.92, 0.92, 0.92));
                half3 litCol = col * envLighting;
                litCol = lerp(litCol * _ShadowTint.rgb, litCol, lerp(1.0, shadowAtten, _ShadowStrength));

                return half4(litCol, 1.0);
            }
            ENDHLSL
        }
    }
}
